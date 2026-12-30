using System.Diagnostics;
using System.Globalization;
using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.BugReport;

/// <summary>
/// [REMAKE] Bericht nach einem Absturz: Jede nicht gefangene Ausnahme, gleich auf welchem Thread, legt einen Bericht wie bei F12 an. Danach
/// endet das Programm wie ohne ihn mit der ursprünglichen Ausnahme.
/// </summary>
/// <remarks>
/// Der Prozess ist beschädigt, deshalb zuerst das Wichtigste: ein vorläufiger <c>bericht.md</c> nur mit der Ausnahme, dann jeder Teil für sich
/// auf einem eigenen Thread mit Zeitgrenze (der abgestürzte kann Sperren halten oder keinen Stapel mehr haben), zuletzt der ganze
/// <c>bericht.md</c>. Nicht abfangbar sind Stapelüberlauf, <see cref="Environment.FailFast(string)"/> und Abstürze in Bibliotheken des Systems.
/// </remarks>
public sealed class CrashReport
{
    /// <summary>Zeitgrenze je Teil; alle Teile zusammen dürfen dreimal so lange dauern, der ganze Bericht fünfmal.</summary>
    public static readonly TimeSpan DefaultPartLimit = TimeSpan.FromSeconds(10);

    /// <summary>Platz für Bild, Eingaben und drei Spielstände mit Reserve.</summary>
    private const long ExpectedSize = 16 * 1024 * 1024;

    private const string Description = "Dieser Bericht entstand automatisch nach einem Absturz. Die Beschreibung wird im Chat ergänzt.";

    private readonly BugReportControl _control;
    private readonly Action<string> _notify;
    private readonly TimeSpan _partLimit;
    private readonly Func<string, Func<byte[]?>, byte[]?> _make;
    private readonly Func<string?> _screenName;
    private readonly Func<TimeSpan>? _elapsed;
    private readonly Func<string, Thread, TimeSpan, bool> _wait;
    private readonly ManualResetEventSlim _done = new();
    private int _started;
    private volatile string? _directory;
    private volatile string? _problem;

    /// <param name="notify">Zeigt dem Nutzer die Meldung mit dem Ablageort; muss von selbst zurückkehren.</param>
    /// <param name="make">Erzeugt den Inhalt der genannten Datei (für Tests); Standard: ohne Umweg.</param>
    /// <param name="screenName">Liefert den Namen des Bildschirms (für Tests); Standard: der laufende.</param>
    /// <param name="elapsed">Bisherige Dauer des Berichts (für Tests); Standard: gemessen.</param>
    /// <param name="wait">Wartet höchstens die genannte Zeit auf den Thread eines Teils (für Tests); Standard: <see cref="Thread.Join(TimeSpan)"/>.</param>
    public CrashReport(BugReportControl control, Action<string> notify, TimeSpan? partLimit = null, Func<string, Func<byte[]?>, byte[]?>? make = null,
        Func<string?>? screenName = null, Func<TimeSpan>? elapsed = null,
        Func<string, Thread, TimeSpan, bool>? wait = null)
    {
        _control = control;
        _notify = notify;
        _partLimit = partLimit ?? DefaultPartLimit;
        _screenName = screenName ?? (() => control.RunningScreen);
        _elapsed = elapsed;
        _wait = wait ?? ((_, thread, limit) => thread.Join(limit));
        _make = make ?? ((_, create) => create());
    }

    /// <summary>Meldet sich für alle nicht gefangenen Ausnahmen des Programms an.</summary>
    public void Install() => AppDomain.CurrentDomain.UnhandledException += (_, e) => Handle(e.ExceptionObject);

    /// <summary>
    /// Legt den Bericht an und zeigt die Meldung; wirft nie. Nur der erste Aufruf wirkt, weitere warten auf dessen Ende: Kehrten sie früher
    /// zurück, beendete die Laufzeit das Programm mitten im Bericht.
    /// </summary>
    public void Handle(object error)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
        {
            _done.Wait(_partLimit * 5 + TimeSpan.FromMinutes(2));
            return;
        }
        try
        {
            _control.Halt(_partLimit / 5);
            Start(() => Write(error), e => _problem = BriefReason(e)).Join(_partLimit * 5);
            _notify("Das Spiel ist abgestürzt.\n\n" + (_directory is { } directory
                ? "Ein Bericht liegt im Ordner\n" + directory + (_problem is { } gap ? "\nEr ist unvollständig: " + gap : "")
                : "Ein Bericht ließ sich nicht anlegen: " + (_problem ?? "Zeit abgelaufen")));
        }
        catch (Exception)
        {
            // die ursprüngliche Ausnahme zählt; sie meldet die Laufzeit
        }
        finally
        {
            _done.Set();
        }
    }

    /// <summary>Hintergrundthread, der nie eine Ausnahme durchlässt: Sie wäre der nächste Absturz.</summary>
    private static Thread Start(Action action, Action<Exception> failed)
    {
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                failed(e);
            }
        })
        { IsBackground = true, Name = "Absturzbericht" };
        thread.Start();
        return thread;
    }

    private void Write(object error)
    {
        var clock = Stopwatch.StartNew();
        var elapsed = _elapsed ?? (() => clock.Elapsed);
        var expired = false; // die Zeit aller Teile ist abgewartet; Join kürzt auf ganze Millisekunden, die Uhr allein zeigt noch einen Rest
        var problems = new List<string>();
        var time = _control.Now;
        var trace = Try("Ausnahme", () => BugReportText.AnonymizeHere(Text(error))) ?? error.GetType().FullName ?? "unbekannt";
        var name = Try("Name des Bildschirms", _screenName);
        var part = BugReportScreens.FolderPart(name);
        var head = "# Absturz\n\n" + Description + "\n\n";
        var cause = "## Ausnahme\n\n" + BugReportText.Fenced(trace) + "\n";
        var stamp = string.Create(CultureInfo.InvariantCulture, $"- Zeit: {time:yyyy-MM-dd HH:mm:ss}\n");
        var directory = _control.Writer.Write(time, [Markdown(head + cause + "## Umstände\n\n" + stamp
            + "- Der Bericht ist unvollständig: Das Programm endete vorher, oder der Datenträger ist voll.\n")], ExpectedSize, part.Length > 0 ? "Absturz_" + part : "Absturz");
        _directory = directory;

        var scene = Try("Oberfläche", () => _control.Scene?.Invoke()) ?? default;
        var host = scene.Host;
        var window = _control.LastWindow with { StartProblem = scene.StartProblem ?? "" };
        var screen = host is not null || window.StartProblem.Length > 0 ? BugReportCapture.ScreenName(host) : "Programmstart";
        var recorder = _control.Recorder;
        var sameGame = Try("Protokoll", () =>
        {
            recorder.DropOtherGame(host);
            return "";
        }) is not null;
        var game = Try("Spiel", () => host?.View.GameOrNull);

        // Die Laufzeit meldet den Absturz vor den finally-Blöcken: Die Session zählt eine gescheiterte Aktion dann noch, hat ihren Rückfallpunkt
        // aber schon geladen.
        var crash = WithInner(error as Exception);
        var rolledBack = host?.Session?.LastRollbackCause is { } rollback && crash.Contains(rollback);
        var inTransaction = !rolledBack && host?.Session?.InTransaction == true;

        var facts = Try("Umstände", () => Facts(scene.Input, host, game, BugReportScreens.Line(screen, name), window, rolledBack)) ?? "";
        var files = new StringBuilder();
        var image = Part("bild.png", "letztes gezeigtes Bild", "noch kein Bild gezeigt", () => _control.LastShown is { } shown ? Png(shown) : null);
        Part("eingaben.txt", "letzte Eingaben, älteste zuerst", "",
            () => Encoding.UTF8.GetBytes(recorder.Format(screen, game, scene.Input?.MouseX ?? -1, scene.Input?.MouseY ?? -1, "Absturz")));
        var today = sameGame ? recorder.Today : null;
        var yesterday = sameGame ? recorder.Yesterday : null;
        var save = Part("spielstand.ems", "Stand beim Absturz" + (inTransaction
                ? ", mitten im Tageswechsel" : "; eine gescheiterte Aktion ist zurückgenommen"), "kein Spiel geladen",
            () => game is null ? null : SaveGame.Save(game), Loadable);
        var afterSave = files.Length;
        var hasToday = Part("tagesanfang.ems", "Anfang des laufenden Tages" + Date(today), "nicht vorhanden", () => today?.Save);
        if (!save && hasToday)
            files.Insert(afterSave, "  Stattdessen `tagesanfang.ems` verwenden.\n");
        Part("vortag.ems", "Anfang des vorigen Tages" + Date(yesterday), "nicht vorhanden", () => yesterday?.Save);
        var earlier = Try("Frühere Ausnahmen", () => Earlier(host, window, crash)) ?? "";

        var text = new StringBuilder(head);
        if (image)
            text.Append("![Letztes gezeigtes Bild](bild.png)\n\n");
        text.Append(cause).Append("## Umstände\n\n").Append(stamp).Append(facts).Append(earlier);
        if (problems.Count > 0)
            text.Append("\n## Nicht gelungen\n\n").Append(BugReportText.Fenced(string.Join("\n\n", problems)));
        text.Append("\n## Dateien\n\n").Append(files);
        if (save || hasToday)
        {
            text.Append("\n## Nachstellen\n\n");
            text.Append("1. Commit von oben bauen; die `.ems` mit kurzem Namen (höchstens 8 Zeichen, z. B. `TAG.ems`) in den Ordner der Spielstände kopieren.\n");
            text.Append(hasToday
                ? "2. `tagesanfang.ems` laden und in `eingaben.txt` ab der Zeile `= Tagesanfang (tagesanfang.ems)` alles der Reihe nach eingeben; die Bildnummern geben den Abstand an, die letzte Zeile das Bild beim Absturz.\n"
                : "2. `spielstand.ems` laden.\n");
            if (hasToday && !recorder.CoversToday)
                text.Append("   Achtung: Seit dem Tagesanfang gab es mehr Eingaben, als gemerkt werden; der Anfang fehlt.\n");
        }
        _control.Writer.Replace(directory, Markdown(text.ToString()));

        // Ein Teil des Berichts als Datei; true, wenn sie geschrieben ist.
        bool Part(string name, string what, string missing, Func<byte[]?> create, Action<byte[]>? check = null)
        {
            var count = problems.Count;
            var done = Try(name, () =>
            {
                if (_make(name, create) is not { } data)
                    return "";
                check?.Invoke(data);
                _control.Writer.Add(directory, new BugReportFile(name, data));
                return name;
            });
            files.Append(done == name ? $"- `{name}`: {what}\n" : $"- kein `{name}`: {(problems.Count > count ? "nicht gelungen, siehe oben" : missing)}\n");
            return done == name;
        }

        // Ein Schritt mit Zeitgrenze; scheitert er, steht der Grund im Bericht.
        T? Try<T>(string name, Func<T> step)
        {
            var remaining = _partLimit * 3 - elapsed();
            if (expired || remaining <= TimeSpan.Zero)
            {
                problems.Add(name + ": nicht versucht, Zeit abgelaufen");
                return default;
            }
            var result = default(T);
            string? reason = null;
            var finished = _wait(name, Start(() => result = step(), e => reason = Reason(e)), remaining < _partLimit ? remaining : _partLimit);
            if (finished && reason is null)
                return result;
            expired = !finished && remaining <= _partLimit;
            problems.Add($"{name}: {(finished ? reason : "Zeit abgelaufen")}");
            return default;
        }
    }

    private static string Facts(InputState? input, ScreenHost? host, GameState? game, string screen, BugReportWindowInfo window,
        bool rolledBack)
    {
        var text = new StringBuilder();
        foreach (var (name, value) in BugReportCapture.Circumstances(input, host, game, screen, window, rolledBack))
        {
            string line;
            try
            {
                line = value();
            }
            catch (Exception e)
            {
                line = "nicht lesbar (" + e.GetType().Name + ")";
            }
            text.Append("- ").Append(name).Append(": ").Append(line).Append('\n');
        }
        return text.ToString();
    }

    private string Earlier(ScreenHost? host, BugReportWindowInfo window, IReadOnlySet<Exception> crash)
    {
        var problems = BugReportCapture.EarlierProblems(host, window, crash);
        if (_control.Recorder.SaveError is { } dayError)
            problems.Insert(0, "Tagesanfang nicht sicherbar: " + dayError);
        return problems.Count == 0
            ? "- Frühere Ausnahmen: keine\n"
            : "- Frühere Ausnahmen:\n\n" + BugReportText.Fenced(BugReportText.AnonymizeHere(string.Join("\n\n", problems)));
    }

    /// <summary>Die Ausnahme des Absturzes mit allen inneren.</summary>
    private static HashSet<Exception> WithInner(Exception? error)
    {
        var known = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        Collect(error);
        return known;

        void Collect(Exception? e)
        {
            if (e is null || !known.Add(e))
                return;
            Collect(e.InnerException);
            foreach (var inner in (e as AggregateException)?.InnerExceptions ?? [])
                Collect(inner);
        }
    }

    private static byte[] Png(Surface shown)
    {
        using var png = new MemoryStream();
        IndexedPngWriter.Write(png, shown.ToImage(), shown.Palette);
        return png.ToArray();
    }

    private static void Loadable(byte[] save)
    {
        var loaded = SaveGame.Load(save);
        if (loaded.Game is null)
            throw new InvalidDataException("Der Spielstand lässt sich nicht wieder laden: " + loaded.Error);
    }

    private static BugReportFile Markdown(string text) => new("bericht.md", Encoding.UTF8.GetBytes(text));

    private static string Date(DayStart? start) =>
        start is null ? "" : string.Create(CultureInfo.InvariantCulture, $" (Saison {start.Season}, Tag {start.Day})");

    /// <summary>Ausnahme mit inneren Ausnahmen und Aufrufliste; auch wenn deren eigene Texte scheitern.</summary>
    private static string Text(object error)
    {
        try
        {
            return error.ToString() ?? error.GetType().FullName!;
        }
        catch (Exception)
        {
            var text = new StringBuilder();
            for (var e = error as Exception; e is not null; e = e.InnerException)
                text.Append(e.GetType().FullName).Append('\n').Append(e.StackTrace).Append('\n');
            return text.Length > 0 ? text.ToString() : error.GetType().FullName!;
        }
    }

    private static string Reason(Exception e)
    {
        try
        {
            return BugReportText.AnonymizeHere(Text(e));
        }
        catch (Exception)
        {
            return e.GetType().Name;
        }
    }

    /// <summary>Ursache in einer Zeile für das Meldungsfenster.</summary>
    private static string BriefReason(Exception e)
    {
        try
        {
            return BugReportText.WriteProblem(e);
        }
        catch (Exception)
        {
            return e.GetType().Name;
        }
    }
}
