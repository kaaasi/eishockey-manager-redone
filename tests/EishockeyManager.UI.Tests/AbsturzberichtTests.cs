using System.Diagnostics;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;

namespace EishockeyManager.UI.Tests;

/// <summary>[REMAKE] Bericht nach einem Absturz: Auslöser, Inhalt, gescheiterte Teile, Ablage, kein Hänger.</summary>
public sealed class AbsturzberichtTests : IDisposable
{
    private const string Folder = "2026-12-25_101112";
    private static readonly DateTime Time = new(2026, 12, 25, 10, 11, 12);
    private static readonly string[] AllParts = ["bericht.md", "bild.png", "eingaben.txt", "spielstand.ems", "tagesanfang.ems", "vortag.ems"];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "em-absturz-" + Guid.NewGuid().ToString("N"));
    private string Program => Path.Combine(_root, "programm");
    private string Profile => Path.Combine(_root, "profil");
    private string Reports => Path.Combine(Program, "Fehlerberichte");

    /// <summary>Der einzige Bericht (Ordnername mit Bildschirm: <see cref="BerichtBildschirmnameTests"/>).</summary>
    private string Report => Directory.Exists(Reports) && Directory.GetDirectories(Reports, Folder + "_Absturz*") is [var only]
        ? only : Path.Combine(Reports, Folder + "_Absturz");

    public AbsturzberichtTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Bildschleife des Desktop-Programms ohne Fenster, mit dem Bericht nach einem Absturz.</summary>
    private sealed class Loop
    {
        private readonly InputState _input = new();
        private readonly ScreenHost? _host;

        public Loop(BugReportWriter writer, ScreenHost? host, Func<string, Func<byte[]?>, byte[]?>? make = null, TimeSpan? limit = null,
            Func<string, Thread, TimeSpan, bool>? wait = null)
        {
            _host = host;
            Control = new BugReportControl(writer, () => Time) { Scene = () => (_input, _host, "") };
            Crash = new CrashReport(Control, Messages.Add, limit, make, wait: wait);
        }

        public BugReportControl Control { get; }
        public CrashReport Crash { get; }
        public List<string> Messages { get; } = [];
        public Surface Surface { get; } = new();

        public void Update(Action<InputState>? setup = null)
        {
            _input.Reset();
            setup?.Invoke(_input);
            if (Control.Update(_input, default, Surface, _host, new BugReportWindowInfo(960, 720)))
                return;
            _host?.Update(_input);
            if (_host is not null)
                Control.AfterScreen(_host);
        }

        public void Draw()
        {
            _host?.Draw(Surface);
            Control.AfterDraw(Surface);
        }

        public void Frame(Action<InputState>? setup = null)
        {
            Update(setup);
            Draw();
        }

        public void Click(int x, int y) => Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftClick = i.LeftDown = true; });
    }

    private Loop NewLoop(ScreenHost? host = null, Func<string, Func<byte[]?>, byte[]?>? make = null, TimeSpan? limit = null,
        Func<string, Thread, TimeSpan, bool>? wait = null) => new(new BugReportWriter(Program, Profile), host, make, limit, wait);

    private string Read(string name) => File.ReadAllText(Path.Combine(Report, name));

    private string[] Names() => [.. Directory.GetFiles(Report).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];

    private static Exception Thrown(Action action) => Record.Exception(action) ?? throw new InvalidOperationException("Keine Ausnahme.");

    // ---- Auslöser: ein echter Absturz in einem eigenen Prozess --------------------------------------

    /// <summary>
    /// Der Prozess stürzt wirklich ab: ein Bericht, die ursprüngliche Ausnahme auf der Konsole, Rückgabe ≠ 0. Er lädt diese Testassembly und
    /// läuft über <see cref="AbsturzProbe"/>.
    /// </summary>
    [Theory]
    [InlineData("start", "Programmstart", "", false)]
    [InlineData("update", "GameFolderNotice (Spielordner fehlt)", "_Spielordner-fehlt", true)]
    [InlineData("draw", "GameFolderNotice (Spielordner fehlt)", "_Spielordner-fehlt", true)]
    [InlineData("ton", "GameFolderNotice (Spielordner fehlt)", "_Spielordner-fehlt", true)]
    [InlineData("thread", "GameFolderNotice (Spielordner fehlt)", "_Spielordner-fehlt", true)]
    [InlineData("mehrere", "GameFolderNotice (Spielordner fehlt)", "_Spielordner-fehlt", true)]
    public void Ausloeser_EinBerichtUndFehlerRueckgabe(string kind, string screen, string name, bool image)
    {
        var (exit, output) = RunProbe(kind);
        Assert.NotEqual(0, exit);
        Assert.Contains("Unhandled exception", output);
        Assert.Contains("Absturzprobe " + kind, output);
        Assert.Contains("Ein Bericht liegt im Ordner", output);
        Assert.Equal([Path.Combine(Reports, Folder + "_Absturz" + name)], Directory.GetDirectories(Reports));
        Assert.Equal(image ? ["bericht.md", "bild.png", "eingaben.txt"] : ["bericht.md", "eingaben.txt"], Names());
        var report = Read("bericht.md");
        Assert.StartsWith("# Absturz\n", report);
        Assert.Contains("System.InvalidOperationException: Absturzprobe " + kind, report);
        Assert.Contains("- Bildschirm: " + screen + "\n", report);
        Assert.DoesNotContain("## Nicht gelungen", report);
        if (image) // zwei ganze Bilder in Farbe 1 und 2; ein halb gezeichnetes drittes zählt nicht
            Assert.All(FehlerberichtTests.ReadPng(Path.Combine(Report, "bild.png")).Pixels, p => Assert.Equal(2, p));
    }

    [Theory]
    [InlineData("ende")]
    [InlineData("gefangen")]
    public void KeinAbsturz_KeinBericht(string kind)
    {
        var (exit, output) = RunProbe(kind);
        Assert.True(exit == 0, output);
        Assert.Contains("Probe beendet", output);
        Assert.False(Directory.Exists(Program));
    }

    private (int Exit, string Output) RunProbe(string kind)
    {
        var assembly = typeof(AbsturzProbe).Assembly.Location;
        var current = Environment.ProcessPath;
        var host = Path.GetFileNameWithoutExtension(current) == "dotnet" ? current! : "dotnet";
        var start = new ProcessStartInfo(host, ["exec", assembly]) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        start.Environment["DOTNET_STARTUP_HOOKS"] = assembly;
        start.Environment[AbsturzProbe.KindVariable] = kind;
        start.Environment[AbsturzProbe.FolderVariable] = Program;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromMinutes(2)))
        {
            process.Kill();
            Assert.Fail("Die Absturzprobe hängt.");
        }
        return (process.ExitCode, output.Result + error.Result);
    }

    // ---- Ohne Originaldaten ------------------------------------------------------------------------

    [Fact]
    public void Ausnahme_MitInnerenUndAufruflisteOhnePersoenliches()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var error = Thrown(() =>
        {
            try
            {
                throw new IOException($"'{Path.Combine(home, "Mein Spiel", "TAG.ems")}' fehlt auf {Environment.MachineName} ```");
            }
            catch (IOException e)
            {
                throw new AggregateException("außen", e, new FormatException(@"'C:\Users\Max Muster\em.exe'"));
            }
        });
        NewLoop().Crash.Handle(error);
        var report = Read("bericht.md");
        Assert.Contains("System.AggregateException: außen", report);
        Assert.Contains("System.IO.IOException: '.../TAG.ems' fehlt", report);
        Assert.Contains("System.FormatException: '.../em.exe'", report);
        Assert.Contains(nameof(Ausnahme_MitInnerenUndAufruflisteOhnePersoenliches), report);
        Assert.Contains("````text\n", report); // der Zaun im Text beendet den Block nicht
        foreach (var hidden in new[] { "Mein Spiel", "Muster", Environment.MachineName, _root, AppContext.BaseDirectory.TrimEnd('/', '\\') })
            if (hidden.Length > 2) // kürzere Rechnernamen bleiben stehen (BugReportText.Anonymize)
                Assert.DoesNotContain(hidden, report);
    }

    /// <summary>Endet der Prozess mitten im Bericht, steht die Ausnahme trotzdem schon in der Datei.</summary>
    [Fact]
    public void VorlaeufigerBericht_NenntDieAusnahme()
    {
        var early = "";
        NewLoop(make: (_, create) =>
        {
            if (early.Length == 0)
                early = Read("bericht.md");
            return create();
        }).Crash.Handle(Thrown(() => throw new InvalidOperationException("eins")));
        Assert.Contains("System.InvalidOperationException: eins", early);
        Assert.Contains(nameof(VorlaeufigerBericht_NenntDieAusnahme), early);
        Assert.Contains("- Der Bericht ist unvollständig", early);
        Assert.DoesNotContain("unvollständig", Read("bericht.md"));
    }

    [Fact]
    public void Bild_HatDiePaletteDesLetztenBilds()
    {
        var loop = NewLoop();
        loop.Surface.Palette = Palette.Grayscale().WithColor(3, 200, 100, 40);
        loop.Frame();
        loop.Crash.Handle(new InvalidOperationException());
        Assert.Equal(loop.Surface.Palette.Rgb.ToArray(), FehlerberichtTests.ReadPng(Path.Combine(Report, "bild.png")).Colors);
    }

    private sealed class BrokenException : Exception
    {
        public override string Message => throw new InvalidOperationException("auch das noch");
    }

    [Fact]
    public void Ausnahme_DerenTextScheitert_WirdTrotzdemBenannt()
    {
        NewLoop().Crash.Handle(Thrown(() => throw new BrokenException()));
        Assert.Contains(nameof(BrokenException), Read("bericht.md"));
        Assert.Contains(nameof(Ausnahme_DerenTextScheitert_WirdTrotzdemBenannt), Read("bericht.md"));
    }

    [Fact]
    public void ZweiteAusnahme_KeinZweiterBericht()
    {
        var loop = NewLoop();
        loop.Crash.Handle(new InvalidOperationException("eins"));
        loop.Crash.Handle(new InvalidOperationException("zwei"));
        Assert.Equal([Report], Directory.GetDirectories(Path.Combine(Program, "Fehlerberichte")));
        Assert.Contains("eins", Read("bericht.md"));
        Assert.Contains(Report, Assert.Single(loop.Messages));
    }

    /// <summary>Kehrte der zweite Absturz sofort zurück, beendete die Laufzeit das Programm mitten im ersten Bericht.</summary>
    [Fact]
    public void ZweiteAusnahme_WartetAufDenBericht()
    {
        using var inside = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var loop = NewLoop(make: (name, create) =>
        {
            inside.Set();
            release.Wait();
            return create();
        });
        var first = Crash("eins");
        inside.Wait();
        var second = Crash("zwei");
        Assert.False(second.Join(200));
        release.Set();
        Assert.True(first.Join(30_000) && second.Join(30_000));
        Assert.Contains("## Dateien", Read("bericht.md"));

        Thread Crash(string message)
        {
            var thread = new Thread(() => loop.Crash.Handle(new InvalidOperationException(message))) { IsBackground = true };
            thread.Start();
            return thread;
        }
    }

    [Fact]
    public void AndererThread_BildschleifeStehtWaehrendDesBerichts()
    {
        var loop = NewLoop();
        var frames = 0;
        var game = new Thread(() =>
        {
            while (true)
            {
                loop.Frame();
                Interlocked.Increment(ref frames);
            }
        }) { IsBackground = true };
        game.Start();
        Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref frames) > 3, 10_000));
        loop.Crash.Handle(new InvalidOperationException());
        var standing = Volatile.Read(ref frames);
        Thread.Sleep(100);
        Assert.Equal(standing, Volatile.Read(ref frames));
        Assert.Equal(["bericht.md", "bild.png", "eingaben.txt"], Names());
    }

    /// <summary>Der Bericht beginnt erst, wenn die Bildschleife mit ihrem Bild fertig ist: Sie ändert sonst den Stand, der gerade gesichert wird.</summary>
    [Fact]
    public void AndererThread_BerichtWartetAufDasEndeDesBilds()
    {
        var loop = NewLoop();
        using var inFrame = new ManualResetEventSlim();
        var finished = false;
        var game = new Thread(() =>
        {
            loop.Update();
            inFrame.Set();
            Thread.Sleep(500);
            Volatile.Write(ref finished, true);
            loop.Update();
        }) { IsBackground = true };
        bool? seen = null;
        loop.Control.Scene = () =>
        {
            seen = Volatile.Read(ref finished);
            return (new InputState(), null, "");
        };
        game.Start();
        Assert.True(inFrame.Wait(10_000));
        loop.Crash.Handle(new InvalidOperationException());
        Assert.True(seen);
    }

    /// <summary>Datei auf einem vollen Datenträger: Der Inhalt passt nicht mehr, und das Schließen scheitert beim erneuten Leeren des Puffers.</summary>
    private sealed class FullDisk(string path) : FileStream(path, FileMode.CreateNew, FileAccess.Write)
    {
        public static IOException Error() => new("No space left on device : '/data/max/bild.png'", 28);

        public override void Write(ReadOnlySpan<byte> buffer) => throw Error();

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                throw Error();
        }
    }

    private Loop NewLoop(Func<string, long, Stream?> create)
    {
        Stream Create(string path, long reserve) => create(path, reserve) ?? BugReportWriter.CreateFile(path, 0);
        return new Loop(new BugReportWriter(Program, Profile) { Create = Create }, null);
    }

    [Fact]
    public void DatentraegerVoll_KeinRestDerDatei()
    {
        NewLoop((path, _) => path.EndsWith("eingaben.txt", StringComparison.Ordinal) ? new FullDisk(path) : null)
            .Crash.Handle(new InvalidOperationException());
        Assert.Equal(["bericht.md"], Names());
        Assert.Contains("- kein `eingaben.txt`: nicht gelungen", Read("bericht.md"));
        Assert.Contains("eingaben.txt: System.IO.IOException: No space left on device", Read("bericht.md"));
    }

    /// <summary>Passt nur noch der vorläufige Bericht, nennt die Meldung den Grund, und der Bericht behauptet kein vorzeitiges Ende.</summary>
    [Fact]
    public void DatentraegerVoll_VorlaeufigerBerichtUndMeldungMitGrund()
    {
        var loop = NewLoop((path, _) => path.EndsWith("bericht.md", StringComparison.Ordinal) ? null : new FullDisk(path));
        loop.Crash.Handle(new InvalidOperationException("eins"));
        Assert.Equal(["bericht.md"], Names());
        Assert.Contains("eins", Read("bericht.md"));
        Assert.Contains("- Der Bericht ist unvollständig: Das Programm endete vorher, oder der Datenträger ist voll.", Read("bericht.md"));
        Assert.EndsWith(Report + "\nEr ist unvollständig: Datenträger voll (.../Fehlerberichte)", Assert.Single(loop.Messages));
    }

    /// <summary>Hat der Programmordner zu wenig Platz für die Spielstände, der Ausweichordner aber genug, entsteht der Bericht dort.</summary>
    [Fact]
    public void WenigPlatz_BerichtImAusweichordner()
    {
        NewLoop((path, reserve) => reserve > 0 && path.StartsWith(Program, StringComparison.Ordinal) ? throw FullDisk.Error() : null)
            .Crash.Handle(new InvalidOperationException("eins"));
        Assert.False(Directory.Exists(Report));
        var directory = Path.Combine(Profile, "Fehlerberichte", Folder + "_Absturz");
        Assert.Contains("eins", File.ReadAllText(Path.Combine(directory, "bericht.md")));
        Assert.Equal(["bericht.md", "eingaben.txt"], Directory.GetFiles(directory).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void UeberallWenigPlatz_BerichtImProgrammordner()
    {
        NewLoop((_, reserve) => reserve > 0 ? throw FullDisk.Error() : null).Crash.Handle(new InvalidOperationException("eins"));
        Assert.Equal(["bericht.md", "eingaben.txt"], Names());
        Assert.False(Directory.Exists(Path.Combine(Profile, "Fehlerberichte")));
    }

    /// <summary>Der wirkliche Platzhalter: angelegt, wenn Platz ist, sonst abgelehnt; in beiden Fällen bleibt nichts liegen.</summary>
    [Fact]
    public void Platzhalter_BleibtNichtLiegen()
    {
        var writer = new BugReportWriter(Program);
        var files = new[] { new BugReportFile("bericht.md", [1]) };
        Assert.Equal(["bericht.md"], Directory.GetFiles(writer.Write(Time, files, 100_000)).Select(f => Path.GetFileName(f)));
        Assert.Equal(["bericht.md"], Directory.GetFiles(writer.Write(Time, files, 1L << 50)).Select(f => Path.GetFileName(f)));
        Assert.Equal([Path.Combine(Reports, Folder), Path.Combine(Reports, Folder + "_2")], Directory.GetDirectories(Reports).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Ablage_AusweichordnerUndGleicheSekunde()
    {
        File.WriteAllText(Program, "Datei statt Ordner");
        NewLoop().Crash.Handle(new InvalidOperationException("eins"));
        NewLoop().Crash.Handle(new InvalidOperationException("zwei"));
        var parent = Path.Combine(Profile, "Fehlerberichte");
        Assert.Contains("eins", File.ReadAllText(Path.Combine(parent, Folder + "_Absturz", "bericht.md")));
        Assert.Contains("zwei", File.ReadAllText(Path.Combine(parent, Folder + "_Absturz_2", "bericht.md")));
    }

    [Fact]
    public void KeinOrtBeschreibbar_MeldungOhneAusnahme()
    {
        File.WriteAllText(Program, "Datei statt Ordner");
        File.WriteAllText(Profile, "Datei statt Ordner");
        var loop = NewLoop();
        loop.Crash.Handle(new InvalidOperationException());
        var message = Assert.Single(loop.Messages);
        Assert.StartsWith("Das Spiel ist abgestürzt.\n\nEin Bericht ließ sich nicht anlegen: ", message);
        Assert.Equal(3, message.Split('\n').Length); // nur die Ursache, keine Aufrufliste
        Assert.DoesNotContain(nameof(IOException), message);
        Assert.DoesNotContain(_root, message);
    }

    [Fact]
    public void KeinOrtBeschreibbar_MeldungNenntVollenDatentraeger()
    {
        var loop = NewLoop((_, _) => throw FullDisk.Error());
        loop.Crash.Handle(new InvalidOperationException());
        Assert.EndsWith("nicht anlegen: Datenträger voll (.../Fehlerberichte)", Assert.Single(loop.Messages));
    }

    [Fact]
    public void MeldungScheitert_VerdecktNichts()
    {
        var control = new BugReportControl(new BugReportWriter(Program), () => Time);
        new CrashReport(control, _ => throw new InvalidOperationException()).Handle(new InvalidOperationException("eins"));
        Assert.Contains("eins", Read("bericht.md"));
        Assert.Contains("- Bildschirm: Programmstart", Read("bericht.md"));
    }

    [Fact]
    public void OberflaecheNichtLesbar_BerichtMitAusnahme()
    {
        var loop = NewLoop();
        loop.Control.Scene = () => throw new InvalidOperationException("Szene");
        loop.Crash.Handle(new InvalidOperationException("eins"));
        var report = Read("bericht.md");
        Assert.Contains("eins", report);
        Assert.Contains("Oberfläche: System.InvalidOperationException: Szene", report);
        Assert.Contains("eingaben.txt", Names());
    }

    /// <summary>Hängt jeder Teil, endet der Bericht trotzdem in der Zeitgrenze und nennt es.</summary>
    [Fact]
    public void AllesHaengt_EndetMitVorhandenemBericht()
    {
        var loop = NewLoop(make: (_, _) =>
        {
            Thread.Sleep(Timeout.Infinite);
            return null;
        }, limit: TimeSpan.FromMilliseconds(1500));
        var clock = Stopwatch.StartNew();
        loop.Crash.Handle(new InvalidOperationException("eins"));
        Assert.InRange(clock.Elapsed.TotalSeconds, 0, 20);
        Assert.Equal(["bericht.md"], Names());
        Assert.Contains("eins", Read("bericht.md"));
        Assert.Contains("bild.png: Zeit abgelaufen", Read("bericht.md"));
        Assert.Contains("vortag.ems: nicht versucht, Zeit abgelaufen", Read("bericht.md"));
    }

    /// <summary>
    /// <see cref="Thread.Join(TimeSpan)"/> wartet nur ganze Millisekunden, danach kann ein Bruchteil der Zeitgrenze übrig sein. Ist die
    /// Zeit aller Teile einmal abgewartet, wird trotzdem kein weiterer versucht.
    /// </summary>
    [Fact]
    public void AllesHaengt_RestUnterEinerMillisekunde_KeinWeitererTeil()
    {
        var limit = TimeSpan.FromMilliseconds(1000.4);
        var elapsed = TimeSpan.Zero;
        var tried = new List<string>();
        var control = new BugReportControl(new BugReportWriter(Program, Profile), () => Time) { Scene = () => default };
        var crash = new CrashReport(control, _ => { }, limit, (name, _) =>
        {
            tried.Add(name);
            var remaining = limit * 3 - elapsed;
            elapsed += TimeSpan.FromMilliseconds(Math.Floor((remaining < limit ? remaining : limit).TotalMilliseconds));
            Thread.Sleep(Timeout.Infinite);
            return null;
        }, elapsed: () => elapsed);
        crash.Handle(new InvalidOperationException("eins"));
        Assert.Equal(["bild.png", "eingaben.txt", "spielstand.ems", "tagesanfang.ems"], tried); // 3 · 1000 ms, dann der Rest von 1,2 ms
        Assert.Contains("vortag.ems: nicht versucht, Zeit abgelaufen", Read("bericht.md"));
    }

    // ---- Mit Originaldaten -------------------------------------------------------------------------

    /// <summary>Spiel am zweiten Hauptmenü (mit Vortag).</summary>
    private static ScreenHost Started(out Action<Loop> play)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.Options.MatchSpeed = 0;
        var host = d.Host;
        play = loop =>
        {
            loop.Frame();
            ToLive(loop, host);
            for (var guard = 0; host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 3000, host.Current?.GetType().Name);
                if (host.Current is LiveMatchScreen { WaitingForClick: true })
                    loop.Click(160, 120);
                else if (host.Current is TableScreen { AfterMatchDay: true })
                    loop.Frame(i => { i.MouseX = 160; i.MouseY = 120; i.RightClick = i.RightDown = true; });
                else
                    loop.Frame(i => i.Keys.Add(Key.Enter));
                loop.Frame();
            }
        };
        return host;
    }

    private static void ToLive(Loop loop, ScreenHost host)
    {
        var logo = MainMenuScreen.ContinueLogo;
        loop.Click(logo.X + logo.W / 2, logo.Y + logo.H / 2);
        for (var guard = 0; host.Current is not LiveMatchScreen; guard++)
        {
            Assert.True(guard < 2000, host.Current?.GetType().Name);
            loop.Frame();
        }
    }

    /// <summary>Bildschirm, der beim nächsten Bild eine Aktion beginnt und darin wirft, bzw. beim Zeichnen mitten im Bild.</summary>
    private sealed class CrashScreen(ScreenHost host, bool draw) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions)
        {
            if (!draw)
                actions.Do(g =>
                {
                    g.ActiveManager.SetMoney(g.ActiveManager.Money + 5);
                    throw new InvalidOperationException("mitten in der Aktion");
                });
        }

        public override void Draw(Surface surface, GameView view)
        {
            surface.Fill(new Rect(0, 0, 320, 100), 77);
            throw new InvalidOperationException("mitten im Bild");
        }
    }

    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ImSpiel_AlleTeile(bool draw)
    {
        var host = Started(out var play);
        var loop = NewLoop(host);
        play(loop);
        loop.Click(123, 45);
        loop.Frame();
        var shown = (byte[])loop.Surface.Pixels.Clone();
        var before = SaveGame.Save(host.View.Game);
        var (today, yesterday) = (loop.Control.Recorder.Today!, loop.Control.Recorder.Yesterday!);
        host.Show(new CrashScreen(host, draw));
        loop.Crash.Handle(Thrown(() => loop.Frame(i => i.Keys.Add(Key.Down))));

        Assert.Equal(AllParts, Names());
        Assert.Equal(before, File.ReadAllBytes(Path.Combine(Report, "spielstand.ems"))); // die Aktion ist zurückgenommen
        Assert.Equal(today.Save, File.ReadAllBytes(Path.Combine(Report, "tagesanfang.ems")));
        Assert.Equal(yesterday.Save, File.ReadAllBytes(Path.Combine(Report, "vortag.ems")));
        Assert.Equal(shown, FehlerberichtTests.ReadPng(Path.Combine(Report, "bild.png")).Pixels); // ohne das halbe Bild
        var lines = Read("eingaben.txt").TrimEnd('\n').Split('\n');
        Assert.EndsWith("\tCrashScreen\t123\t45\ttaste Down", lines[^2]); // die Eingabe, die abstürzen ließ
        Assert.EndsWith("= Absturz", lines[^1]);
        var game = host.View.Game;
        var report = Read("bericht.md");
        foreach (var line in new[]
                 {
                     "# Absturz\n", "automatisch nach einem Absturz", "im Chat ergänzt", draw ? "mitten im Bild" : "mitten in der Aktion",
                     "- Zeit: 2026-12-25 10:11:12", "- Fenster: 960 x 720", "- Bildschirm: CrashScreen", $"- Saison: {game.Season}",
                     $"(Tag {game.Day})", "- Frühere Ausnahmen: keine", "](bild.png)", $"(Saison {yesterday.Season}, Tag {yesterday.Day})",
                     "## Nachstellen",
                 })
            Assert.Contains(line, report);
        Assert.DoesNotContain("F12", report);
        Assert.DoesNotContain("## Nicht gelungen", report);
        Assert.DoesNotContain(game.ActiveManager.Name, report);
        Assert.DoesNotContain(_root, report);
    }

    /// <summary>
    /// Die Laufzeit meldet den Absturz, bevor sie die <c>finally</c>-Blöcke ausführt (hier wie dort im Ausnahmefilter): Die Session zählt die
    /// gescheiterte Aktion noch, ihr Stand ist aber schon zurückgenommen.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AbsturzInAktion_StandIstZurueckgenommen(bool nested)
    {
        var host = Started(out _);
        var loop = NewLoop(host);
        loop.Frame();
        var before = SaveGame.Save(host.View.Game);
        var crashed = false;
        try
        {
            host.Actions.Do(g =>
            {
                g.ActiveManager.SetMoney(g.ActiveManager.Money + 5);
                if (nested)
                    host.Actions.Do(_ => throw new InvalidOperationException("innen"));
                throw new InvalidOperationException("außen");
            });
        }
        catch (InvalidOperationException e) when (Handled(e))
        {
            crashed = true;
        }
        Assert.True(crashed);
        Assert.Equal(before, File.ReadAllBytes(Path.Combine(Report, "spielstand.ems")));
        var report = Read("bericht.md");
        Assert.DoesNotContain("mitten im Tageswechsel", report);
        Assert.Contains("eine gescheiterte Aktion ist zurückgenommen", report);
        Assert.Contains("- Tageswechsel läuft: nein", report);
        Assert.Contains("- Frühere Ausnahmen: keine", report);

        bool Handled(Exception e)
        {
            Assert.True(host.Session!.InTransaction);
            loop.Crash.Handle(e);
            return true;
        }
    }

    /// <summary>Ein früherer Rücksprung sagt nichts über den Absturz mitten im Tageswechsel.</summary>
    [GameDataFact]
    public void FruehererRuecksprung_StandBleibtMittenImTageswechsel()
    {
        var host = Started(out _);
        var loop = NewLoop(host);
        loop.Frame();
        Assert.Throws<IOException>(() => host.Actions.Do(_ => throw new IOException("alt")));
        ToLive(loop, host);
        loop.Crash.Handle(new InvalidOperationException("Ton"));
        Assert.Contains("mitten im Tageswechsel", Read("bericht.md"));
        Assert.Contains("- Tageswechsel läuft: ja", Read("bericht.md"));
        host.Session!.CurrentLive!.Abort();
    }

    /// <summary>Tagesanfang und Vortag eines beendeten Spiels gehören nicht in den Bericht des neuen.</summary>
    [GameDataFact]
    public void AltesSpiel_KommtNichtInDenBericht()
    {
        var d = FlowTests.CreateDriver();
        var loop = NewLoop(d.Host);
        d.StartNewGame("Altspiel");
        loop.Frame();
        Assert.NotNull(loop.Control.Recorder.Today);
        d.StopAtDebCupDraw = true;
        d.StartNewGame("Neuspiel");
        loop.Frame();
        Assert.IsNotType<MainMenuScreen>(d.Host.Current);
        loop.Crash.Handle(new InvalidOperationException());
        Assert.Equal(["bericht.md", "bild.png", "eingaben.txt", "spielstand.ems"], Names());
        Assert.Contains("- kein `tagesanfang.ems`: nicht vorhanden", Read("bericht.md"));
        Assert.DoesNotContain(".ems)", Read("eingaben.txt"));
    }

    /// <summary>Ein beschädigter Stand macht einzelne Umstände unlesbar; die übrigen stehen im Bericht.</summary>
    [GameDataFact]
    public void UmstandNichtLesbar_UebrigeBleiben()
    {
        var host = Started(out _);
        var loop = NewLoop(host);
        loop.Frame();
        host.View.Game.ActiveManager.SetClubIndex(999);
        loop.Crash.Handle(new InvalidOperationException());
        var report = Read("bericht.md");
        Assert.Contains("- Manager am Zug: nicht lesbar (", report);
        Assert.Contains("- Bildschirm: MainMenuScreen (Hauptmenü)\n", report);
        Assert.Contains("- Einstellungen: ", report);
    }

    [GameDataTheory]
    [InlineData(InputRecorder.Capacity, false)]
    [InlineData(InputRecorder.Capacity + 1, true)]
    public void MehrEingabenAlsGemerkt_BerichtWarnt(int inputs, bool warns)
    {
        var host = Started(out _);
        var loop = NewLoop(host);
        loop.Frame();
        for (var i = 0; i < inputs; i++)
            loop.Frame(f => f.Wheel = 1);
        loop.Crash.Handle(new InvalidOperationException());
        Assert.Equal(warns, Read("bericht.md").Contains("Achtung: Seit dem Tagesanfang gab es mehr Eingaben"));
    }

    /// <summary>Fehlen beide Spielstände, verweist der Bericht nicht vom einen auf den anderen.</summary>
    [GameDataFact]
    public void BeideSpielstaendeFehlen_KeinVerweisAufTagesanfang()
    {
        var host = Started(out _);
        var loop = NewLoop(host, (name, create) => name.EndsWith(".ems", StringComparison.Ordinal) ? throw FullDisk.Error() : create());
        loop.Frame();
        loop.Crash.Handle(new InvalidOperationException());
        Assert.Contains("- kein `tagesanfang.ems`: nicht gelungen", Read("bericht.md"));
        Assert.DoesNotContain("Stattdessen", Read("bericht.md"));
        Assert.DoesNotContain("## Nachstellen", Read("bericht.md"));
    }

    /// <summary>Absturz außerhalb des Bildschirms, während das Live-Spiel wartet: Der Stand entsteht mitten im Tageswechsel und lädt.</summary>
    [GameDataFact]
    public void ImLiveSpiel_AlleTeile()
    {
        var host = Started(out var play);
        var loop = NewLoop(host);
        play(loop);
        ToLive(loop, host);
        for (var i = 0; i < 200; i++)
            loop.Frame();
        Assert.True(host.Session!.InTransaction);
        loop.Crash.Handle(new InvalidOperationException("Ton"));
        Assert.Equal(AllParts, Names());
        Assert.NotNull(SaveGame.Load(File.ReadAllBytes(Path.Combine(Report, "spielstand.ems"))).Game);
        Assert.Contains("- Tageswechsel läuft: ja", Read("bericht.md"));
        Assert.Contains("mitten im Tageswechsel", Read("bericht.md"));
        host.Session.CurrentLive!.Abort();
    }

    /// <summary>Jeder Teil kann für sich scheitern (Ausnahme, Zeitgrenze, Schreibfehler); alle anderen entstehen, der Bericht nennt den Grund.</summary>
    /// <remarks>
    /// Nur auf den hängenden Teil wird kurz gewartet, auf alle anderen, bis sie fertig sind: Wie lange sie unter Last brauchen, ist hier ohne
    /// Bedeutung. Die eine Zeitgrenze für alle Teile prüft <see cref="AllesHaengt_EndetMitVorhandenemBericht"/>.
    /// </remarks>
    [GameDataTheory]
    [InlineData("bild.png")]
    [InlineData("eingaben.txt")]
    [InlineData("spielstand.ems")]
    [InlineData("tagesanfang.ems")]
    [InlineData("vortag.ems")]
    public void EinTeilScheitert_UebrigeEntstehen(string part)
    {
        var host = Started(out var play);
        foreach (var how in new[] { "Ausnahme", "Zeit", "Schreiben" })
        {
            var loop = NewLoop(host, (name, create) =>
            {
                if (name != part)
                    return create();
                if (how == "Ausnahme")
                    throw new InvalidOperationException("Teil kaputt");
                if (how == "Zeit")
                    Thread.Sleep(Timeout.Infinite);
                Directory.CreateDirectory(Path.Combine(Report, name)); // belegt den Dateinamen
                return create();
            }, TimeSpan.FromHours(1), (name, thread, limit) => thread.Join(how == "Zeit" && name == part ? TimeSpan.FromMilliseconds(50) : limit));
            play(loop);
            loop.Crash.Handle(new InvalidOperationException("eins"));
            Assert.Equal(AllParts.Where(n => n != part), Names());
            var report = Read("bericht.md");
            Assert.Contains("eins", report);
            Assert.Contains($"- kein `{part}`: nicht gelungen", report);
            Assert.Contains(part + ": " + how switch { "Ausnahme" => "System.InvalidOperationException: Teil kaputt", "Zeit" => "Zeit abgelaufen", _ => "System." }, report);
            Assert.Equal(part == "spielstand.ems", report.Contains("Stattdessen `tagesanfang.ems`"));
            Assert.DoesNotContain(_root, report);
            Directory.Delete(Program, recursive: true);
        }
    }

    [GameDataFact]
    public void SpielstandNichtLadbar_StattdessenTagesanfang()
    {
        var host = Started(out var play);
        var loop = NewLoop(host, (name, create) => name == "spielstand.ems" ? create()![..^100] : create());
        play(loop);
        loop.Crash.Handle(new InvalidOperationException());
        Assert.Equal(AllParts.Where(n => n != "spielstand.ems"), Names());
        Assert.Contains("lässt sich nicht wieder laden", Read("bericht.md"));
        Assert.Contains("- kein `spielstand.ems`: nicht gelungen, siehe oben\n  Stattdessen `tagesanfang.ems` verwenden.\n", Read("bericht.md"));
    }

    [GameDataFact]
    public void FruehereAusnahme_StehtGetrennt()
    {
        var host = Started(out _);
        var loop = NewLoop(host);
        loop.Frame();
        Assert.Throws<IOException>(() => host.Actions.Do(_ => throw new IOException(@"'C:\Users\Max Muster\ALT.ems'")));
        loop.Crash.Handle(new InvalidOperationException("neu"));
        var report = Read("bericht.md");
        Assert.Contains("- Frühere Ausnahmen:\n\n```text\nSystem.IO.IOException: '.../ALT.ems'", report);
        Assert.Contains("- kein `vortag.ems`: nicht vorhanden", report);
        Assert.DoesNotContain("Muster", report);
    }
}
