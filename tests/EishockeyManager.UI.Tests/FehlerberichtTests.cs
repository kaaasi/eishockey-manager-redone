using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>[REMAKE] Fehler im laufenden Spiel melden (F12): Bedienung, Ablage, Inhalt, keine Wirkung auf das Spiel, Nachstellen.</summary>
public sealed class FehlerberichtTests : IDisposable
{
    private static readonly DateTime Time = new(2026, 12, 24, 15, 30, 7);
    private static readonly BugReportKeys F12 = new(Open: true, Any: true);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "em-bericht-" + Guid.NewGuid().ToString("N"));
    private string Program => Path.Combine(_root, "programm");
    private string Profile => Path.Combine(_root, "profil");

    public FehlerberichtTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Bildschleife des Desktop-Programms ohne Fenster.</summary>
    private sealed class Loop(FehlerberichtTests test, ScreenHost? host)
    {
        public BugReportControl Report { get; } = new(new BugReportWriter(test.Program, test.Profile), () => Time);
        public Surface Surface { get; } = new();
        public string StartProblem { get; init; } = "";

        /// <summary>Kam das letzte Bild beim Bildschirm an, und mit welcher Eingabe?</summary>
        public InputState? Delivered { get; private set; }

        public void Frame(Action<InputState>? setup = null, BugReportKeys keys = default)
        {
            var input = new InputState();
            setup?.Invoke(input);
            Delivered = null;
            if (!Report.Update(input, keys, Surface, host, new BugReportWindowInfo(960, 720, StartProblem)))
            {
                Delivered = input;
                host?.Update(input);
                if (host is not null)
                    Report.AfterScreen(host);
            }
            if (Report.Window is { } window)
                window.Draw(Surface);
            else
                host?.Draw(Surface);
        }

        public void Click(int x, int y) => Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftClick = i.LeftDown = true; });
        public void Press(Key key) => Frame(i => i.Keys.Add(key), new BugReportKeys(Any: true));
        public void Type(string text) => Frame(i => i.Text = text, new BugReportKeys(Any: true));
        public void Paste(string text) => Frame(keys: new BugReportKeys(Any: true, Paste: text));
        public void Open() => Frame(keys: F12);
        public void Send() => Frame(i => i.Keys.Add(Key.Enter), new BugReportKeys(Control: true, Any: true));

        public string Submit(string text = "Etwas stimmt nicht.")
        {
            Open();
            Type(text);
            Send();
            return Report.Window!.SavedTo ?? throw new InvalidOperationException(Report.Window.Message);
        }
    }

    private string[] AllFiles() => Directory.GetFileSystemEntries(_root, "*", SearchOption.AllDirectories);

    private static string Read(string directory, string name) => File.ReadAllText(Path.Combine(directory, name));

    // ---- Bedienung ohne Originaldaten (Meldung „Spielordner fehlt“) --------------------------------

    [Fact]
    public void Tippen_ZeilenRuecktasteUmlauteUndSperre()
    {
        var loop = new Loop(this, null);
        loop.Frame();
        Assert.NotNull(loop.Delivered);
        loop.Open();
        Assert.Null(loop.Delivered);
        var window = loop.Report.Window!;
        loop.Type("Äpfel ß");
        loop.Press(Key.Enter);
        loop.Type("zweite\t!!");
        loop.Press(Key.Backspace);
        Assert.Null(loop.Delivered);
        Assert.Equal("Äpfel ß\nzweite!", window.Text);
        Assert.Equal(["Äpfel ß", "zweite!"], window.Lines());
        loop.Type("\ud83c\udfd2");
        loop.Press(Key.Backspace); // ein Zeichen aus zwei Hälften
        Assert.Equal("Äpfel ß\nzweite!", window.Text);
        loop.Open(); // F12 im Fenster ändert nichts
        Assert.Same(window, loop.Report.Window);
        Assert.Empty(AllFiles());
    }

    [Fact]
    public void Einfuegen_AmEndeMitZeilenUndUmlauten()
    {
        var loop = new Loop(this, null);
        loop.Open();
        loop.Type("Text: ");
        loop.Paste("Äöü ß\r\nzwei\tdrei\rvier\u0007");
        Assert.Null(loop.Delivered);
        Assert.Equal("Text: Äöü ß\nzwei drei\nvier", loop.Report.Window!.Text);
        Assert.Null(loop.Report.Window.Message);
        loop.Paste("");
        Assert.Equal("Text: Äöü ß\nzwei drei\nvier", loop.Report.Window.Text);
    }

    [Fact]
    public void Einfuegen_ZuLangWirdGekuerztUndGemeldet()
    {
        var loop = new Loop(this, null);
        loop.Open();
        loop.Paste(new string('x', BugReportWindow.MaxLength - 1) + "\ud83c\udfd2"); // das letzte Zeichen passt nur halb
        var window = loop.Report.Window!;
        Assert.Equal(new string('x', BugReportWindow.MaxLength - 1), window.Text);
        Assert.Equal(BugReportWindow.PasteCut, window.Message);
        Assert.Contains(BugReportWindow.MaxLength.ToString(CultureInfo.InvariantCulture), BugReportWindow.PasteCut);
        loop.Type("y");
        loop.Paste("z");
        Assert.Equal(BugReportWindow.MaxLength, window.Text.Length);
        Assert.Equal(BugReportWindow.PasteCut, window.Message);
    }

    /// <summary>Der Bericht wird nur abgelegt; die Beschriftung darf nichts anderes versprechen.</summary>
    [Fact]
    public void Beschriftung_SagtSpeichernStattAbsenden()
    {
        Assert.DoesNotContain(BugReportWindow.KeyHints, h => h.Contains("senden", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Strg+Enter: Speichern", BugReportWindow.KeyHints);
        Assert.Contains("Strg+V: Einfügen", BugReportWindow.KeyHints);
        Assert.Contains("auf diesem Rechner", BugReportWindow.LocalHint);
    }

    [Fact]
    public void RuecktasteGehalten_Wiederholt()
    {
        var loop = new Loop(this, null);
        loop.Open();
        loop.Type(new string('x', 50));
        loop.Frame(i => i.Keys.Add(Key.Backspace), new BugReportKeys(Backspace: true, Any: true));
        Assert.Equal(49, loop.Report.Window!.Text.Length);
        for (var i = 0; i < 60; i++)
            loop.Frame(keys: new BugReportKeys(Backspace: true, Any: true));
        Assert.InRange(loop.Report.Window.Text.Length, 30, 45);
    }

    [Fact]
    public void LangerText_RolltUndBleibtBegrenzt()
    {
        var loop = new Loop(this, null);
        loop.Open();
        var window = loop.Report.Window!;
        for (var i = 0; i < 30; i++)
        {
            loop.Type("Zeile " + i);
            loop.Press(Key.Enter);
        }
        var bottom = window.Lines().Count - window.VisibleLines;
        Assert.Equal(bottom, window.FirstVisibleLine);
        loop.Press(Key.Up);
        Assert.Equal(bottom - 1, window.FirstVisibleLine);
        for (var i = 0; i < 10; i++)
            loop.Press(Key.PageUp);
        Assert.Equal(0, window.FirstVisibleLine);
        loop.Frame(i => i.Wheel = -1);
        Assert.Equal(2, window.FirstVisibleLine);
        loop.Type("x"); // Tippen springt ans Ende
        Assert.Equal(bottom, window.FirstVisibleLine);
        loop.Type(new string('y', 2 * BugReportWindow.MaxLength));
        Assert.Equal(BugReportWindow.MaxLength, window.Text.Length);
    }

    [Fact]
    public void Umbruch_NachWoertern()
    {
        Assert.Equal(["ab ", "cde f", "", "ghijk", "lm"], BugReportText.Wrap("ab cde f\n\nghijklm", 5, t => t.Length));
        Assert.Equal([""], BugReportText.Wrap("", 5, t => t.Length));
        Assert.Equal(@"C:\ab\|cdefgh|ij\k", string.Join('|', BugReportText.WrapPath(@"C:\ab\cdefghij\k", 6)));
    }

    [Fact]
    public void Tasten_StehenImFenster()
    {
        Assert.Contains(BugReportWindow.KeyHints, h => h.Contains("Strg+Enter"));
        Assert.Contains(BugReportWindow.KeyHints, h => h.Contains("ESC"));
        var loop = new Loop(this, null);
        loop.Open();
        var expected = new Surface();
        EmergencyFont.Draw(expected, 0, 0, BugReportWindow.KeyHints[0], Colors.White);
        for (var y = 0; y < EmergencyFont.GlyphHeight; y++)
            for (var x = 0; x < EmergencyFont.Measure(BugReportWindow.KeyHints[0]); x++)
                if (expected.Pixels[y * Surface.Width + x] == Colors.White)
                    Assert.Equal(Colors.White, loop.Surface.Pixels[(183 + y) * Surface.Width + 29 + x]);
    }

    [Fact]
    public void Abbruch_OhneDatei_UndSchliessendeTasteWirktNicht()
    {
        var loop = new Loop(this, null);
        loop.Open();
        loop.Type("verworfen");
        loop.Frame(i => { i.Keys.Add(Key.Escape); i.LeftDown = true; }, new BugReportKeys(Any: true));
        Assert.Null(loop.Report.Window);
        Assert.Null(loop.Delivered);
        Assert.Empty(AllFiles());

        // Noch gedrückt: Tastenwiederholung und gehaltene Maustaste bleiben gesperrt, bis losgelassen wird.
        loop.Frame(i => { i.Text = "d"; i.LeftDown = true; }, new BugReportKeys(Any: true));
        Assert.Equal(("", false), (loop.Delivered!.Text, loop.Delivered.LeftDown));
        loop.Frame();
        loop.Frame(i => { i.Text = "e"; i.LeftClick = i.LeftDown = true; }, new BugReportKeys(Any: true));
        Assert.Equal(("e", true, true), (loop.Delivered!.Text, loop.Delivered.LeftDown, loop.Delivered.LeftClick));
    }

    [Fact]
    public void GehalteneRechteMaustaste_WirktErstNachDemLoslassen()
    {
        var loop = new Loop(this, null);
        loop.Submit();
        loop.Frame(i => i.RightClick = i.RightDown = true); // schließt die Meldung
        Assert.Null(loop.Report.Window);
        Assert.Null(loop.Delivered);
        loop.Frame(i => i.RightDown = true);
        Assert.False(loop.Delivered!.RightDown);
        loop.Frame();
        loop.Frame(i => i.RightClick = i.RightDown = true);
        Assert.Equal((true, true), (loop.Delivered!.RightDown, loop.Delivered.RightClick));
    }

    [Fact]
    public void LeererText_WirdNichtGesendet()
    {
        var loop = new Loop(this, null);
        loop.Open();
        loop.Type("   ");
        loop.Press(Key.Enter);
        loop.Send();
        Assert.Equal(BugReportWindow.EmptyHint, loop.Report.Window!.Message);
        Assert.Null(loop.Report.Window.SavedTo);
        Assert.Empty(AllFiles());
    }

    [Fact]
    public void OhneSpielordner_BerichtOhneSpielstand()
    {
        var problem = $"In '{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Mein Spiel", "x")}' fehlt kb.";
        var loop = new Loop(this, null) { StartProblem = problem };
        var directory = loop.Submit("Ordner fehlt ```\nzweite Zeile");
        Assert.Equal(Path.Combine(Program, "Fehlerberichte", "2026-12-24_153007_Spielordner-fehlt"), directory);
        Assert.Equal(["bericht.md", "bild.png", "eingaben.txt"], Directory.GetFiles(directory).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        var report = Read(directory, "bericht.md");
        Assert.Contains("Ordner fehlt ```\nzweite Zeile", report);
        Assert.Contains("- Bildschirm: GameFolderNotice (Spielordner fehlt)\n", report);
        Assert.Contains("fehlt kb.", report);
        Assert.DoesNotContain("Mein Spiel", report);
        Assert.DoesNotContain(_root, report);

        // Meldung mit dem Ablageort; jede Taste schließt sie und erreicht den Bildschirm nicht.
        loop.Press(Key.Escape);
        Assert.Null(loop.Report.Window);
        Assert.Null(loop.Delivered);
    }

    [Fact]
    public void MeldungMitAblageort_SchliesstVonSelbst()
    {
        var loop = new Loop(this, null);
        loop.Submit();
        for (var i = 1; i < BugReportWindow.ConfirmationFrames; i++)
            loop.Frame();
        Assert.NotNull(loop.Report.Window);
        loop.Frame();
        Assert.Null(loop.Report.Window);
    }

    /// <summary>„Weiter mit einer Taste“ gilt auch für Buchstaben, aber nicht für das noch gehaltene Strg+Enter.</summary>
    [Fact]
    public void MeldungMitAblageort_SchliesstMitJederTaste()
    {
        var loop = new Loop(this, null);
        loop.Submit();
        for (var i = 0; i < 40; i++)
            loop.Frame(keys: new BugReportKeys(Control: true, Any: true)); // noch gehalten
        Assert.NotNull(loop.Report.Window);
        loop.Frame();
        Assert.NotNull(loop.Report.Window);
        loop.Frame(keys: new BugReportKeys(Any: true)); // z. B. F5: weder Text noch bekannte Taste
        Assert.Null(loop.Report.Window);
        Assert.Null(loop.Delivered);

        loop.Frame();
        loop.Submit();
        loop.Type("q"); // Buchstabe, noch bevor alle Tasten losgelassen sind
        Assert.Null(loop.Report.Window);
        Assert.Null(loop.Delivered);
    }

    // ---- Ablage ------------------------------------------------------------------------------------

    [Fact]
    public void GleicheSekunde_UeberschreibtNicht()
    {
        var loop = new Loop(this, null);
        var first = loop.Submit("eins");
        loop.Press(Key.Escape);
        var second = loop.Submit("zwei");
        loop.Press(Key.Escape);
        var third = loop.Submit("drei");
        Assert.Equal([first + "_2", first + "_3"], new[] { second, third });
        Assert.Contains("eins", Read(first, "bericht.md"));
        Assert.Contains("zwei", Read(second, "bericht.md"));
        Assert.Contains("drei", Read(third, "bericht.md"));
    }

    [Fact]
    public void ProgrammordnerNichtBeschreibbar_Benutzerprofil()
    {
        File.WriteAllText(Program, "Datei statt Ordner"); // wirkt auch mit Verwalterrechten
        var directory = new Loop(this, null).Submit();
        Assert.Equal(Path.Combine(Profile, "Fehlerberichte", "2026-12-24_153007_Spielordner-fehlt"), directory);
        Assert.True(File.Exists(Path.Combine(directory, "bericht.md")));
    }

    [Fact]
    public void Schreibfehler_MeldungUndTextBleibt()
    {
        File.WriteAllText(Program, "Datei statt Ordner");
        File.WriteAllText(Profile, "Datei statt Ordner");
        var loop = new Loop(this, null);
        loop.Open();
        loop.Type("wichtig");
        loop.Send();
        var window = loop.Report.Window!;
        Assert.StartsWith("Nicht gespeichert: ", window.Message);
        Assert.Equal("wichtig", window.Text);

        File.Delete(Program); // Ursache behoben: derselbe Text lässt sich noch absenden
        loop.Send();
        Assert.Contains("wichtig", Read(window.SavedTo!, "bericht.md"));
    }

    /// <summary>Die Meldung nennt die Ursache und passt in die zwei Zeilen unter dem Textfeld, auch bei langen Ordnern.</summary>
    [Theory]
    [InlineData(typeof(UnauthorizedAccessException), 0, @"Access to the path 'C:\Program Files\Eishockey Manager Redone\Fehlerberichte\2026-12-24_153007' is denied.", "kein Schreibrecht")]
    [InlineData(typeof(IOException), unchecked((int)0x80070070), @"There is not enough space on the disk. : 'C:\Program Files\Eishockey Manager Redone\Fehlerberichte\x\bild.png'", "Datenträger voll")]
    [InlineData(typeof(IOException), 28, "No space left on device : '/home/max/spiele/Fehlerberichte/x/bild.png'", "Datenträger voll")]
    [InlineData(typeof(PathTooLongException), 0, @"The path 'C:\a\b' is too long.", "Pfad zu lang")]
    [InlineData(typeof(IOException), 5, @"Der Vorgang ist gescheitert: 'C:\Program Files\Eishockey Manager Redone\Fehlerberichte\x.png'", "Der Vorgang ist gescheitert: '.../x.png'")]
    public void Schreibfehler_NenntUrsacheKurz(Type type, int code, string message, string cause)
    {
        var error = (Exception)Activator.CreateInstance(type, message)!;
        if (code != 0)
            error.HResult = code;
        var window = new BugReportWindow(new Surface(), null);
        window.Update(new InputState { Text = "wichtig" }, default, _ => "");
        var send = new InputState();
        send.Keys.Add(Key.Enter);
        window.Update(send, new BugReportKeys(Control: true), _ => throw new IOException(message, error));
        Assert.StartsWith("Nicht gespeichert: " + cause, window.Message);
        Assert.DoesNotContain("Program Files", window.Message);
        Assert.InRange(BugReportText.Wrap(window.Message!, 260, EmergencyFont.Measure).Count, 1, 2);
    }

    [Fact]
    public void AbbruchMittenImSchreiben_LaesstNichtsZurueck()
    {
        var files = new BugReportFile[] { new("a.txt", [1]), new(Path.Combine("fehlt", "b.txt"), [2]) };
        Assert.ThrowsAny<IOException>(() => new BugReportWriter(Program, Profile).Write(Time, files));
        Assert.DoesNotContain(AllFiles(), f => f.Contains("Fehlerberichte"));
    }

    // ---- Persönliche Angaben -----------------------------------------------------------------------

    [Theory]
    [InlineData(@"Access to the path 'C:\Users\Max Muster\AppData\AUTOSAVE.ems' is denied.", "Access to the path '.../AUTOSAVE.ems' is denied.")]
    [InlineData(@"   at A.B() in /home/max/quelle/src/Spiel.cs:line 12", "   at A.B() in .../Spiel.cs:line 12")]
    [InlineData(@"\\NAS01\max\spiel\em.exe fehlt", ".../em.exe fehlt")]
    [InlineData(@"Could not find 'D:\Spiele\Max's Ordner\em.exe'.", "Could not find '.../em.exe'.")]
    [InlineData(@"Could not find 'D:\Hans' Spiele\Max's\em.exe'.", "Could not find '.../em.exe'.")]
    [InlineData(@"'C:\a\eins.ems' nach 'D:\b\zwei.ems'", "'.../eins.ems' nach '.../zwei.ems'")]
    [InlineData(@"file:///data/spiele/max/em.exe fehlt", ".../em.exe fehlt")]
    [InlineData(@"file://nas/spiele/em.exe fehlt", ".../em.exe fehlt")]
    [InlineData(@"file:///C:/Users/Max Muster/em.exe fehlt", "file:///.../em.exe fehlt")]
    [InlineData(@"Could not find '/Max Muster/a.b'.", "Could not find '.../a.b'.")]
    [InlineData(@"'/a' oder '/b' und 'x/y'", "'/a' oder '/b' und 'x/y'")]
    [InlineData(@"Rechner NAS01, Nutzer max: 3/4, und/oder", "Rechner ..., Nutzer ...: 3/4, und/oder")]
    public void Anonymisieren_PfadeUndNamen(string text, string expected) =>
        Assert.Equal(expected, BugReportText.Anonymize(text, "max", "NAS01"));

    // ---- Protokoll ---------------------------------------------------------------------------------

    [Fact]
    public void Protokoll_Letzte200_AeltesteZuerst_OhneBerichtstext()
    {
        var loop = new Loop(this, null);
        for (var i = 0; i < 205; i++)
        {
            var x = i;
            loop.Frame(f => { f.MouseX = x; f.MouseY = 7; f.LeftClick = f.LeftDown = true; });
        }
        loop.Frame(f => { f.MouseX = 210; f.MouseY = 9; f.LeftDown = true; });
        loop.Frame(f => f.Text = "a\"b");
        loop.Open();
        loop.Type("geheim");
        loop.Press(Key.Escape);
        loop.Press(Key.Down);
        var lines = Read(loop.Submit(), "eingaben.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => l[0] != '#').ToList();
        Assert.Equal(InputRecorder.Capacity + 1, lines.Count);
        Assert.Equal("8\t-\t-\tGameFolderNotice\t7\t7\tlinks", lines[0]);
        Assert.Equal("205\t-\t-\tGameFolderNotice\t204\t7\tlinks gehalten 2 1:210,9 2:-1,-1", lines[^4]);
        Assert.Equal("207\t-\t-\tGameFolderNotice\t-1\t-1\ttext \"a\\\"b\"", lines[^3]);
        Assert.Equal("208\t-\t-\tGameFolderNotice\t-1\t-1\ttaste Down", lines[^2]);
        Assert.EndsWith("= Bericht geöffnet", lines[^1]);
        Assert.DoesNotContain(lines, l => l.Contains("geheim") || l.Contains("Escape"));
    }

    // ---- Mit Originaldaten -------------------------------------------------------------------------

    private static ScreenHost NewGame(int matchSpeed = 0)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.Options.MatchSpeed = matchSpeed;
        return d.Host;
    }

    private static void NextDay(Loop loop)
    {
        var logo = MainMenuScreen.ContinueLogo;
        loop.Click(logo.X + logo.W / 2, logo.Y + logo.H / 2);
        loop.Frame();
    }

    private static void ToLive(Loop loop, ScreenHost host)
    {
        NextDay(loop);
        for (var guard = 0; host.Current is not LiveMatchScreen; guard++)
        {
            Assert.True(guard < 2000, host.Current?.GetType().Name);
            loop.Frame();
        }
    }

    private static void ToMenu(Loop loop, ScreenHost host)
    {
        for (var guard = 0; host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 3000, host.Current?.GetType().Name);
            if (host.Current is LiveMatchScreen { WaitingForClick: true })
                loop.Click(160, 120);
            else if (host.Current is TableScreen { AfterMatchDay: true })
                loop.Frame(i => { i.MouseX = 160; i.MouseY = 120; i.RightClick = i.RightDown = true; });
            else
                loop.Press(Key.Enter);
            loop.Frame();
        }
    }

    [GameDataFact]
    public void Bericht_InhaltUndSpielstandBytegleich()
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        var start = SaveGame.Save(host.View.Game);
        var firstDay = host.View.Game.Day;
        ToLive(loop, host);
        ToMenu(loop, host);
        var game = host.View.Game;
        Assert.NotEqual(firstDay, game.Day);
        var today = SaveGame.Save(game);
        host.Actions.Do(g => g.ActiveManager.SetMoney(g.ActiveManager.Money + 5));
        loop.Click(123, 45);
        loop.Frame();
        var shown = (byte[])loop.Surface.Pixels.Clone();
        var palette = loop.Surface.Palette.Rgb.ToArray();
        var direct = SaveGame.Save(game);
        var directory = loop.Submit("Konto stimmt nicht");

        Assert.Equal(["bericht.md", "bild.png", "eingaben.txt", "spielstand.ems", "tagesanfang.ems", "vortag.ems"],
            Directory.GetFiles(directory).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Equal(direct, File.ReadAllBytes(Path.Combine(directory, "spielstand.ems")));
        Assert.Equal(today, File.ReadAllBytes(Path.Combine(directory, "tagesanfang.ems")));
        Assert.Equal(start, File.ReadAllBytes(Path.Combine(directory, "vortag.ems")));
        foreach (var name in new[] { "spielstand.ems", "tagesanfang.ems", "vortag.ems" })
        {
            var data = File.ReadAllBytes(Path.Combine(directory, name));
            var loaded = SaveGame.Load(data);
            Assert.Null(loaded.Error);
            Assert.Equal(data, SaveGame.Save(loaded.Game!));
        }

        var (width, height, colors, pixels) = ReadPng(Path.Combine(directory, "bild.png"));
        Assert.Equal((320, 240), (width, height));
        Assert.Equal(shown, pixels);
        Assert.Equal(palette, colors);

        var (version, commit) = BugReportCapture.Build();
        Assert.NotEqual("", version);
        var report = Read(directory, "bericht.md");
        var club = game.Clubs[game.ActiveManager.ClubIndex].Name;
        foreach (var line in new[]
                 {
                     "Konto stimmt nicht", "- Zeit: 2026-12-24 15:30:07", $"- Version: {version}", $"- Commit: {commit}", "- Betriebssystem: ",
                     "- Fenster: 960 x 720, Vollbild nein", "- Bildschirm: MainMenuScreen", $"- Saison: {game.Season}",
                     $"- Datum: {game.DateText.Trim()} (Tag {game.Day})", $"- Modus: {game.Setup.Mode}", $"- Manager am Zug: 1 von 1 ({club})",
                     "- Maus: -1 | -1", "- Einstellungen: ", "- Letzte Ausnahme: keine", "](bild.png)", "`eingaben.txt`", "`spielstand.ems`",
                     $"`tagesanfang.ems`: Anfang des laufenden Tages (Saison {game.Season}, Tag {game.Day})", "`vortag.ems`", "## Nachstellen",
                 })
            Assert.Contains(line, report);
        Assert.DoesNotContain(Environment.MachineName, report);
        Assert.DoesNotContain(game.ActiveManager.Name, report); // oft der eigene Name des Nutzers
        Assert.DoesNotContain(_root, report);
    }

    [GameDataFact]
    public void Bericht_NenntLetzteAusnahmeOhnePfade()
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        Assert.Throws<IOException>(() => host.Actions.Do(_ => throw new IOException(@"Zugriff auf 'C:\Users\Max Muster\TAG.ems' verweigert")));
        var report = Read(loop.Submit(), "bericht.md");
        Assert.Contains("System.IO.IOException: Zugriff auf '.../TAG.ems' verweigert", report);
        Assert.DoesNotContain("Muster", report);
    }

    /// <summary>
    /// Mitten im Live-Spiel: Öffnen, Tippen, Abbrechen und Absenden ändern weder Abdruck noch Zufallsfolge; das Spiel steht, und der weitere
    /// Verlauf ist derselbe wie ohne Fenster.
    /// </summary>
    [GameDataFact]
    public void LiveSpiel_StehtUndVerlaufUnveraendert()
    {
        var hosts = new[] { NewGame(), NewGame() };
        var loops = hosts.Select(h => new Loop(this, h)).ToArray();
        for (var i = 0; i < 2; i++)
        {
            loops[i].Frame();
            ToLive(loops[i], hosts[i]);
            for (var f = 0; f < 400; f++)
                loops[i].Frame();
        }
        var host = hosts[0];
        var loop = loops[0];
        var live = Assert.IsType<LiveMatchScreen>(host.Current);
        Assert.True(host.Session!.InTransaction);
        Assert.True(live.DisplayMinute > 0);
        var minute = live.DisplayMinute;
        var state = StateFingerprint.Of(host.View.Game);
        var direct = SaveGame.Save(host.View.Game);

        loop.Open();
        for (var i = 0; i < 500; i++)
            loop.Frame();
        loop.Click(160, 120);
        loop.Type("abgebrochen");
        loop.Press(Key.Escape);
        Unchanged();
        var directory = loop.Submit("abgesendet");
        loop.Press(Key.Enter);
        Assert.Null(loop.Report.Window);
        Unchanged();
        Assert.Equal(direct, File.ReadAllBytes(Path.Combine(directory, "spielstand.ems")));
        Assert.NotNull(SaveGame.Load(direct).Game);
        Assert.Contains("- Tageswechsel läuft: ja", Read(directory, "bericht.md"));

        for (var i = 0; i < 2; i++)
        {
            ToMenu(loops[i], hosts[i]);
            ToLive(loops[i], hosts[i]);
            ToMenu(loops[i], hosts[i]);
        }
        Assert.Null(StateFingerprint.FirstDifference(StateFingerprint.Of(hosts[1].View.Game), StateFingerprint.Of(host.View.Game)));

        void Unchanged()
        {
            Assert.Same(live, host.Current);
            Assert.Equal(minute, live.DisplayMinute);
            Assert.Null(StateFingerprint.FirstDifference(state, StateFingerprint.Of(host.View.Game)));
        }
    }

    /// <summary>
    /// Zeichen, die der Zeichensatz des Spiels nicht kennt, erscheinen im Textfeld lesbar statt als „?“ oder Lücke; der Text selbst bleibt,
    /// wie er getippt wurde. Ein Emoji (zwei halbe Zeichen) darf das Spiel nicht abstürzen lassen.
    /// </summary>
    [GameDataTheory]
    [InlineData("\\")]
    [InlineData("[")]
    [InlineData("]")]
    [InlineData("_")]
    [InlineData("%")]
    [InlineData("€")]
    [InlineData("„")]
    [InlineData("“")]
    [InlineData("–")]
    [InlineData("é")]
    [InlineData("\ud83c\udfd2")]
    public void FehlendeZeichen_SindSichtbar(string character)
    {
        var assets = new Assets(TestGameData.Load());
        var typed = Field(character);
        Assert.NotEqual(Field(""), typed);
        Assert.NotEqual(Field("?"), typed);

        byte[] Field(string text)
        {
            var window = new BugReportWindow(new Surface(), assets);
            window.Update(new InputState { Text = text }, default, _ => "");
            for (var i = 0; i < 30; i++) // Schreibmarke aus
                window.Update(new InputState(), default, _ => "");
            Assert.Equal(text, window.Text);
            var surface = new Surface();
            window.Draw(surface);
            return [.. surface.Pixels.Where((_, i) => i / Surface.Width is >= 56 and < 176 && i % Surface.Width is >= 29 and < 289)];
        }
    }

    /// <summary>
    /// Der Bericht enthält nur Tagesanfänge des laufenden Spiels: nicht die des vorigen Spiels, solange das neue noch kein Hauptmenü hatte,
    /// und gar keine ohne geladenes Spiel.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AltesSpiel_KommtNichtInDenBericht(bool ended)
    {
        var d = FlowTests.CreateDriver();
        var loop = new Loop(this, d.Host);
        d.StartNewGame("Altspiel");
        d.Game.Options.MatchSpeed = 0;
        loop.Frame();
        ToLive(loop, d.Host);
        ToMenu(loop, d.Host);
        Assert.NotNull(loop.Report.Recorder.Yesterday);
        if (ended)
        {
            d.Host.EndGame();
            d.Host.Show(new TitleScreen(d.Host));
        }
        else
        {
            d.StopAtDebCupDraw = true;
            d.StartNewGame("Neuspiel");
        }
        loop.Frame();
        Assert.IsNotType<MainMenuScreen>(d.Host.Current);
        var directory = loop.Submit();
        Assert.Equal(!ended, File.Exists(Path.Combine(directory, "spielstand.ems")));
        Assert.False(File.Exists(Path.Combine(directory, "tagesanfang.ems")));
        Assert.False(File.Exists(Path.Combine(directory, "vortag.ems")));
        var report = Read(directory, "bericht.md");
        Assert.Contains("- kein `tagesanfang.ems`", report);
        Assert.Contains("- kein `vortag.ems`", report);
        Assert.DoesNotContain(".ems)", Read(directory, "eingaben.txt"));
    }

    /// <summary>
    /// Nachstellen an einem Tag mit Nachrichtenleiste: Das geladene Hauptmenü zeigt sie wieder, ein Klick darauf öffnet denselben Bildschirm.
    /// </summary>
    [GameDataFact]
    public void Nachstellen_MitNachrichtenleiste()
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        do
        {
            NextDay(loop);
            ToMenu(loop, host);
            loop.Frame();
        }
        while (!((MainMenuScreen)host.Current!).NewsBarVisible);
        for (var x = 10; x < 310 && host.Current is MainMenuScreen; x += 20)
        {
            loop.Click(x, 220);
            loop.Frame();
        }
        Assert.IsNotType<MainMenuScreen>(host.Current);
        var directory = loop.Submit();

        var replay = LoadToMenu(File.ReadAllBytes(Path.Combine(directory, "tagesanfang.ems")));
        Assert.True(((MainMenuScreen)replay.Current!).NewsBarVisible);
        var surface = Replay(replay, Read(directory, "eingaben.txt"));
        Assert.Equal(host.Current!.GetType(), replay.Current!.GetType());
        Assert.Equal(ReadPng(Path.Combine(directory, "bild.png")).Pixels, surface.Pixels);
        Assert.Equal(File.ReadAllBytes(Path.Combine(directory, "spielstand.ems")), SaveGame.Save(replay.View.Game));
    }

    /// <summary>Jeder Tagesanfang ergibt geladen dasselbe Hauptmenü und denselben Stand, mit und ohne Nachrichtenleiste.</summary>
    [GameDataFact]
    public void Tagesanfang_GeladenGleichesHauptmenue()
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        var (with, without) = (0, 0);
        for (var day = 0; day < 60 && (with < 1 || without < 3); day++)
        {
            NextDay(loop);
            ToMenu(loop, host);
            loop.Frame();
            if (((MainMenuScreen)host.Current!).NewsBarVisible)
                with++;
            else
                without++;
            var replay = LoadToMenu(loop.Report.Recorder.Today!.Save);
            var surface = new Surface();
            replay.Update(new InputState());
            replay.Draw(surface);
            Assert.Equal(loop.Surface.Pixels, surface.Pixels);
            Assert.Equal(SaveGame.Save(host.View.Game), SaveGame.Save(replay.View.Game));
        }
        Assert.True(with >= 1 && without >= 3, $"{with} mit, {without} ohne Leiste");
    }

    private static ScreenHost LoadToMenu(byte[] save)
    {
        var host = new ScreenHost(new Assets(TestGameData.Load()));
        host.Start(SaveGame.Load(save).Game!);
        host.Show(new MainMenuScreen(host));
        return host;
    }

    [GameDataFact]
    public void AnderesSpiel_BeginntOhneVortag()
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        var today = loop.Report.Recorder.Today;
        Assert.NotNull(today);
        loop.Frame();
        Assert.Same(today, loop.Report.Recorder.Today); // je Tag nur einmal
        ToLive(loop, host);
        Assert.Same(today, loop.Report.Recorder.Today); // bis zum nächsten Hauptmenü läuft der alte Tag
        ToMenu(loop, host);
        Assert.Same(today, loop.Report.Recorder.Yesterday);

        host.Start(SaveGame.Load(today.Save).Game!);
        host.Show(new MainMenuScreen(host));
        loop.Frame();
        Assert.Null(loop.Report.Recorder.Yesterday);
        Assert.Equal(today.Day, loop.Report.Recorder.Today!.Day);
    }

    /// <summary>
    /// Nachstellprobe: <c>tagesanfang.ems</c> laden und <c>eingaben.txt</c> abspielen führt zum selben Bildschirm, Bild und Spielstand – in
    /// einem Unterbildschirm mit gehaltener Maustaste und mitten im Live-Spiel.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nachstellen_AusTagesanfangUndEingaben(bool live)
    {
        var host = NewGame();
        var loop = new Loop(this, host);
        loop.Frame();
        ToLive(loop, host);
        ToMenu(loop, host);
        OpenTile(loop, "Training");
        var training = Assert.IsType<UI.Screens.Team.TrainingScreen>(host.Current);
        TrainingKind[] Units() => [.. Enumerable.Range(0, TrainingPlan.Days * TrainingPlan.UnitsPerDay)
            .Select(i => training.Plan[i / TrainingPlan.UnitsPerDay, i % TrainingPlan.UnitsPerDay])];
        var before = Units();
        for (var row = 0; row < 16; row++) // gehaltene Maustaste überstreicht Zeile für Zeile den ganzen Plan
            for (var i = 0; i < 64; i++)
            {
                var (x, y, first) = (5 * i, 80 + 10 * row, row + i == 0);
                loop.Frame(f => { f.MouseX = x; f.MouseY = y; f.LeftDown = true; f.LeftClick = first; });
            }
        Assert.NotEqual(before, Units());
        if (live)
        {
            loop.Frame(i => i.RightClick = i.RightDown = true);
            loop.Frame();
            Assert.IsType<MainMenuScreen>(host.Current);
            ToLive(loop, host);
            for (var i = 0; i < 333; i++)
                loop.Frame();
            loop.Click(LiveMatchScreen.BoardX(0) + 44, 22);
            for (var i = 0; i < 55; i++)
                loop.Frame();
            Assert.IsType<LiveMatchScreen>(host.Current);
        }
        var screen = host.Current!.GetType();
        var directory = loop.Submit();

        var replay = LoadToMenu(File.ReadAllBytes(Path.Combine(directory, "tagesanfang.ems")));
        var surface = Replay(replay, Read(directory, "eingaben.txt"));
        Assert.Equal(screen, replay.Current!.GetType());
        Assert.Equal(File.ReadAllBytes(Path.Combine(directory, "spielstand.ems")), SaveGame.Save(replay.View.Game));
        Assert.Equal(ReadPng(Path.Combine(directory, "bild.png")).Pixels, surface.Pixels);
        if (replay.Session!.CurrentLive is { Completed: false } run)
            run.Abort();
        if (host.Session!.CurrentLive is { Completed: false } original)
            original.Abort();
    }

    private static void OpenTile(Loop loop, string name)
    {
        var big = Array.FindIndex(MenuTiles.Small, tiles => tiles.Any(t => t.Name == name));
        var b = MainMenuScreen.BigTile(big);
        loop.Click(b.X + 10, b.Y + 10);
        loop.Frame();
        var s = MainMenuScreen.SmallTile(Array.FindIndex(MenuTiles.Small[big], t => t.Name == name));
        loop.Click(s.X + 10, s.Y + 10);
        loop.Frame();
    }

    /// <summary>Spielt das Protokoll ab der Zeile des Tagesanfangs Bild für Bild ab.</summary>
    private static Surface Replay(ScreenHost host, string log)
    {
        var lines = log.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => l[0] != '#').Select(l => l.Split('\t')).ToList();
        var start = lines.FindIndex(l => l[6] == "= Tagesanfang (tagesanfang.ems)");
        Assert.True(start >= 0);
        var frame = long.Parse(lines[start][0], CultureInfo.InvariantCulture);
        var end = long.Parse(lines[^1][0], CultureInfo.InvariantCulture);
        Assert.Equal("= Bericht geöffnet", lines[^1][6]);
        var inputs = lines.Skip(start + 1).SkipLast(1).ToLookup(l => long.Parse(l[0], CultureInfo.InvariantCulture));
        var surface = new Surface();
        long held = 0;
        var path = new Dictionary<long, (int X, int Y)>();
        var mouse = (X: -1, Y: -1);
        for (frame++; frame <= end; frame++)
        {
            var input = new InputState();
            if (frame <= held) // im letzten Bild ist die Taste losgelassen
            {
                input.LeftDown = frame < held;
                mouse = path.GetValueOrDefault(frame, mouse);
                (input.MouseX, input.MouseY) = mouse;
            }
            foreach (var line in inputs[frame])
            {
                input.MouseX = int.Parse(line[4], CultureInfo.InvariantCulture);
                input.MouseY = int.Parse(line[5], CultureInfo.InvariantCulture);
                var what = line[6].Split(' ', 2);
                switch (what[0])
                {
                    case "links":
                        input.LeftClick = input.LeftDown = true;
                        (held, mouse, path) = (frame + 1, (input.MouseX, input.MouseY), []);
                        if (what.Length > 1)
                        {
                            var n = what[1].Split(' ');
                            held = frame + int.Parse(n[1], CultureInfo.InvariantCulture);
                            path = n.Skip(2).Select(p => p.Split(':', ',').Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray())
                                .ToDictionary(p => frame + p[0], p => (p[1], p[2]));
                        }
                        break;
                    case "rechts": input.RightClick = input.RightDown = true; break;
                    case "rad": input.Wheel = int.Parse(what[1], CultureInfo.InvariantCulture); break;
                    case "taste": input.Keys.Add(Enum.Parse<Key>(what[1])); break;
                    case "text": input.Text = JsonSerializer.Deserialize<string>(what[1])!; break;
                    default: Assert.Fail(line[6]); break;
                }
            }
            host.Update(input);
            host.Draw(surface);
        }
        return surface;
    }

    /// <summary>Liest ein PNG, wie <see cref="IndexedPngWriter"/> es schreibt (8 Bit, Palette, Filter 0).</summary>
    internal static (int Width, int Height, byte[] Colors, byte[] Pixels) ReadPng(string path)
    {
        var data = File.ReadAllBytes(path);
        int width = 0, height = 0;
        byte[] colors = [], pixels = [];
        for (var at = 8; at < data.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(at));
            var type = Encoding.ASCII.GetString(data, at + 4, 4);
            var body = data[(at + 8)..(at + 8 + length)];
            if (type == "IHDR")
                (width, height) = (BinaryPrimitives.ReadInt32BigEndian(body), BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(4)));
            else if (type == "PLTE")
                colors = body;
            else if (type == "IDAT")
            {
                using var zlib = new System.IO.Compression.ZLibStream(new MemoryStream(body), System.IO.Compression.CompressionMode.Decompress);
                using var raw = new MemoryStream();
                zlib.CopyTo(raw);
                pixels = raw.ToArray().Where((_, i) => i % (width + 1) != 0).ToArray();
            }
            at += 12 + length;
        }
        return (width, height, colors, pixels);
    }
}
