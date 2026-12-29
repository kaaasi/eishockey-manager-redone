using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.BugReport;

/// <summary>Angaben des Fensters, die nur das Desktop-Programm kennt.</summary>
/// <param name="StartProblem">Meldung, warum das Spiel nicht starten konnte („Spielordner fehlt“); sonst leer.</param>
public readonly record struct BugReportWindowInfo(int Width, int Height, string StartProblem = "");

/// <summary>
/// [REMAKE] Alles, was beim Öffnen des Berichtsfensters festgehalten wird: Bild, Spielstand, Tagesanfänge, Eingaben und Umstände. Danach hängt
/// der Bericht nicht mehr am laufenden Spiel.
/// </summary>
public sealed class BugReportCapture
{
    private readonly VgaImage _image;
    private readonly Palette _palette;
    private readonly DateTime _time;
    private readonly string _facts;
    private readonly string _inputs;
    private readonly bool _coversToday;
    private readonly byte[]? _save;
    private readonly DayStart? _today, _yesterday;

    /// <summary>Name des Bildschirms für den Ordner des Berichts.</summary>
    public string FolderPart { get; }

    /// <param name="shown">Zuletzt gezeichnetes Bild.</param>
    /// <param name="host">Oberfläche oder null, solange der Spielordner fehlt.</param>
    public BugReportCapture(Surface shown, InputState input, ScreenHost? host, InputRecorder recorder, BugReportWindowInfo window, DateTime time)
    {
        _image = shown.ToImage();
        _palette = shown.Palette;
        _time = time;
        FolderPart = BugReportScreens.FolderPart(BugReportScreens.NameOf(host));
        _coversToday = recorder.CoversToday;
        _today = recorder.Today;
        _yesterday = recorder.Yesterday;
        var problems = new List<string>();
        if (recorder.SaveError is { } dayError)
            problems.Add("Tagesanfang nicht sicherbar: " + dayError);
        var game = host?.View.GameOrNull;
        _inputs = recorder.Format(ScreenName(host), game, input.MouseX, input.MouseY);
        if (game is not null)
        {
            try
            {
                _save = SaveGame.Save(game);
            }
            catch (Exception e) // gerade ein beschädigter Stand soll sich melden lassen
            {
                problems.Add("Spielstand nicht sicherbar: " + e);
            }
        }
        _facts = Facts(input, host, game, window, problems);
    }

    /// <summary>Die Dateien des Berichts mit der Beschreibung des Nutzers.</summary>
    public IReadOnlyList<BugReportFile> Files(string description)
    {
        using var png = new MemoryStream();
        IndexedPngWriter.Write(png, _image, _palette);
        var files = new List<BugReportFile> { new("bild.png", png.ToArray()), new("eingaben.txt", Encoding.UTF8.GetBytes(_inputs)) };
        if (_save is not null)
            files.Add(new("spielstand.ems", _save));
        if (_today is not null)
            files.Add(new("tagesanfang.ems", _today.Save));
        if (_yesterday is not null)
            files.Add(new("vortag.ems", _yesterday.Save));
        files.Insert(0, new("bericht.md", Encoding.UTF8.GetBytes(Report(description))));
        return files;
    }

    /// <summary>Version und Commit, wie sie der Build einträgt („0.9+Kennung“).</summary>
    public static (string Version, string Commit) Build()
    {
        var text = typeof(BugReportCapture).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var plus = text.IndexOf('+');
        return plus < 0 ? (text, "unbekannt") : (text[..plus], text[(plus + 1)..]);
    }

    private string Report(string description)
    {
        var text = new StringBuilder();
        text.Append("# Fehlerbericht\n\n").Append(BugReportText.Fenced(description.Trim())).Append('\n');
        text.Append("![Bild beim Öffnen des Berichts](bild.png)\n\n## Umstände\n\n");
        text.Append(CultureInfo.InvariantCulture, $"- Zeit: {_time:yyyy-MM-dd HH:mm:ss}\n").Append(_facts);
        text.Append("\n## Dateien\n\n- `bild.png`: Bild beim Druck auf F12\n- `eingaben.txt`: letzte Eingaben, älteste zuerst\n");
        text.Append(_save is not null ? "- `spielstand.ems`: Stand beim Druck auf F12\n" : "- kein `spielstand.ems`\n");
        Start("tagesanfang.ems", "Anfang des laufenden Tages", _today);
        Start("vortag.ems", "Anfang des vorigen Tages", _yesterday);
        text.Append("\nEin Tag beginnt mit seinem ersten Hauptmenü; gesichert ist der Stand unmittelbar davor.\n");
        if (_save is not null || _today is not null)
        {
            text.Append("\n## Nachstellen\n\n");
            text.Append("1. Commit von oben bauen; die `.ems` mit kurzem Namen (höchstens 8 Zeichen, z. B. `TAG.ems`) in den Ordner der Spielstände kopieren.\n");
            text.Append(_today is not null
                ? "2. `tagesanfang.ems` laden und in `eingaben.txt` ab der Zeile `= Tagesanfang (tagesanfang.ems)` alles der Reihe nach eingeben; die Bildnummern geben den Abstand an, die letzte Zeile das Bild beim Druck auf F12.\n"
                : "2. `spielstand.ems` laden.\n");
            if (_today is not null && !_coversToday)
                text.Append("   Achtung: Seit dem Tagesanfang gab es mehr Eingaben, als gemerkt werden; der Anfang fehlt.\n");
            text.Append("3. `spielstand.ems` zeigt den Stand direkt vor dem Bericht. Entstand er mitten in einem Live-Spiel, führt nur Schritt 2 dorthin zurück.\n");
        }
        return text.ToString();

        void Start(string name, string what, DayStart? start) => text.Append(start is null
            ? $"- kein `{name}`\n"
            : string.Create(CultureInfo.InvariantCulture, $"- `{name}`: {what} (Saison {start.Season}, Tag {start.Day})\n"));
    }

    private static string Facts(InputState input, ScreenHost? host, GameState? game, BugReportWindowInfo window, List<string> problems)
    {
        var text = new StringBuilder();
        foreach (var (name, value) in Circumstances(input, host, game, BugReportScreens.Line(ScreenName(host), BugReportScreens.NameOf(host)), window))
            Line(name, value());
        problems.AddRange(EarlierProblems(host, window));
        if (problems.Count == 0)
            Line("Letzte Ausnahme", "keine");
        else
            text.Append("- Letzte Ausnahme:\n\n```text\n").Append(BugReportText.AnonymizeHere(string.Join("\n\n", problems))).Append("\n```\n");
        return text.ToString();

        void Line(string name, string value) => text.Append("- ").Append(name).Append(": ").Append(value).Append('\n');
    }

    /// <summary>Umstände in der Reihenfolge des Berichts; jeder Wert wird erst beim Abruf gelesen und kann bei beschädigtem Stand werfen.</summary>
    /// <param name="rolledBack">Die gezählte Transaktion ist schon zurückgenommen und endet nur noch.</param>
    internal static List<(string Name, Func<string> Value)> Circumstances(InputState? input, ScreenHost? host, GameState? game, string screen,
        BugReportWindowInfo window, bool rolledBack = false)
    {
        var lines = new List<(string, Func<string>)>();
        var settings = GameSettings.Current;
        Line("Version", () => Build().Version);
        Line("Commit", () => Build().Commit);
        Line("Betriebssystem", () => $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture}), {RuntimeInformation.FrameworkDescription}");
        Line("Fenster", () => string.Create(CultureInfo.InvariantCulture, $"{window.Width} x {window.Height}, Vollbild {YesNo(settings.Fullscreen)}"));
        Line("Bildschirm", () => screen);
        if (game is not null)
        {
            Line("Saison", () => game.Season.ToString(CultureInfo.InvariantCulture));
            Line("Datum", () => string.Create(CultureInfo.InvariantCulture, $"{game.DateText.Trim()} (Tag {game.Day})"));
            Line("Modus", () => game.Setup.Mode?.ToString() ?? "unbekannt");
            Line("Manager am Zug", () => string.Create(CultureInfo.InvariantCulture,
                $"{game.CurrentManager + 1} von {game.Managers.Count} ({game.Clubs[game.National.WorldOnly ? NationalTeams.Germany : game.ActiveManager.ClubIndex].Name})"));
            Line("Tageswechsel läuft", () => YesNo(!rolledBack && host!.Session!.InTransaction) + " (ja: Live-Spiel)");
        }
        else
            Line("Spiel", () => "keines geladen");
        if (input is not null)
            Line("Maus", () => string.Create(CultureInfo.InvariantCulture, $"{input.MouseX} | {input.MouseY}"));
        Line("Einstellungen", () => string.Create(CultureInfo.InvariantCulture,
            $"Effektlautstärke {settings.EffectsVolume} von {GameSettings.MaxVolume}, automatisch speichern {YesNo(settings.AutoSave)}"));
        return lines;

        void Line(string name, Func<string> value) => lines.Add((name, value));
    }

    /// <summary>Gefangene Ausnahmen und Meldungen aus der Zeit vor dem Bericht.</summary>
    /// <param name="reported">Ausnahmen, die der Bericht schon an anderer Stelle nennt.</param>
    internal static List<string> EarlierProblems(ScreenHost? host, BugReportWindowInfo window, IReadOnlySet<Exception>? reported = null)
    {
        var problems = new List<string>();
        if (window.StartProblem.Length > 0)
            problems.Add("Start: " + window.StartProblem);
        if (host is not null && Screens.SaveLoad.SaveContext.For(host).LastAutoSaveError is { } autoSave)
            problems.Add("Automatisches Speichern: " + autoSave);
        if (host?.Session?.LastRollbackCause is { } cause && reported?.Contains(cause) != true)
            problems.Add(cause.ToString());
        return problems;
    }

    private static string YesNo(bool value) => value ? "ja" : "nein";

    /// <summary>Klassenname des aktiven Bildschirms.</summary>
    public static string ScreenName(ScreenHost? host) => host is null ? nameof(GameFolderNotice) : host.Current?.GetType().Name ?? "-";
}
