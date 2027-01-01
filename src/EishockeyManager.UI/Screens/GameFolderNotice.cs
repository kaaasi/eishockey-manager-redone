using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Meldung beim Start, wenn der Spielordner fehlt (statt stummem Ende ohne Konsole): erklärt, was fehlt, und lässt den Ordner
/// wählen (Knopf bzw. Enter, Ordner auf das Fenster ziehen). Der gewählte Pfad wird nach erfolgreichem Aufbau gemerkt (<see cref="Remember"/>, <see cref="GameFolderSearch"/>).
/// [REMAKE] Remake-Erweiterung, kein Bildschirm des Originals; im Stil der Meldungsfenster (Rahmen, Titelzeile, Knopf), aber
/// mit der eingebauten <see cref="EmergencyFont"/> und eigener Palette, weil Schriften und Grafiken des Spiels fehlen.
/// Kein Spielzustand: reine Startlogik, ohne <see cref="Assets"/>.
/// </summary>
public sealed class GameFolderNotice : IDisposable
{
    private const byte Black = 0, Frame = 1, Text = 2, Title = 3, Warning = 4, Button = 5, ButtonHot = 6;
    private const int Left = 16, Right = 304, TextWidth = (Right - Left - 16) / EmergencyFont.GlyphWidth;

    /// <summary>Abstand zwischen Absätzen; Text endet über den Knöpfen (<see cref="TextBottom"/>).</summary>
    private const int ParagraphGap = 6, TextBottom = 186;

    private static readonly Rect ChooseRect = new(24, 188, 130, 20), QuitRect = new(166, 188, 130, 20);

    private static readonly Palette ColorTable = Palette.FromBytes(
    [
        0, 0, 0,        // 0 Hintergrund
        10, 14, 40,     // 1 Fensterfläche
        60, 60, 60,     // 2 Text (weiß)
        63, 55, 8,      // 3 Titel (gelb)
        63, 24, 20,     // 4 Fehler (rot)
        24, 28, 48,     // 5 Knopf
        36, 42, 63,     // 6 Knopf unter der Maus
    ]);

    private readonly string _problem;
    private readonly Func<CancellationToken, string?>? _picker;
    private readonly string? _rememberedFile;
    private readonly Func<string, GameFolderReport> _inspect;
    private readonly Action? _raisePicker;
    private Task<string?>? _picking;
    private readonly CancellationTokenSource _cancel = new();

    /// <param name="problem">Meldung aus <see cref="GameData.TryLocate"/>.</param>
    /// <param name="picker">Ordnerwahl des Betriebssystems (null = nur Ablegen per Ziehen); gibt den Pfad oder null (Abbruch).
    /// Das Token wird abgebrochen, wenn der Nutzer beendet, während die Wahl offen ist; die Wahl schließt dann ihren Dialog.</param>
    /// <param name="rememberedFile">Datei für den gemerkten Pfad (null = Standardort; Tests geben eine eigene an).</param>
    /// <param name="inspect">Prüfung des gewählten Ordners (null = <see cref="GameFolderCheck.Inspect"/>).</param>
    /// <param name="raisePicker">Holt die offene Ordnerwahl nach vorn (null = geht auf diesem System nicht).</param>
    public GameFolderNotice(string problem, Func<CancellationToken, string?>? picker, string? rememberedFile = null,
        Func<string, GameFolderReport>? inspect = null, Action? raisePicker = null)
    {
        _raisePicker = raisePicker;
        _problem = problem;
        _picker = picker;
        _rememberedFile = rememberedFile;
        _inspect = inspect ?? GameFolderCheck.Inspect;
    }

    /// <summary>Der gewählte, geprüfte Spielordner; nach dem Setzen startet das Spiel.</summary>
    public GameData? Chosen { get; private set; }

    /// <summary>Der Nutzer will beenden (Esc oder Knopf).</summary>
    public bool ExitRequested { get; private set; }

    /// <summary>Hinweis zur letzten Wahl (z. B. „kein Unterverzeichnis kb“); null = keiner.</summary>
    public string? Error { get; private set; }

    /// <summary>Die Ordnerwahl des Betriebssystems ist offen; das Fenster bleibt bedienbar (Beenden), die Wahl läuft nebenher.</summary>
    public bool Picking => _picking is not null;

    public void Update(InputState input)
    {
        if (Chosen is not null || ExitRequested)
            return;
        if (_picking is { IsCompleted: true } done)
        {
            _picking = null;
            Offer(done.IsCompletedSuccessfully ? done.Result : null);
            return;
        }
        if (input.Pressed(Key.Escape) || input.Clicked(QuitRect))
        {
            ExitRequested = true;
            _cancel.Cancel(); // eine offene Wahl schließt ihren Dialog, statt ohne Fenster weiterzulaufen
        }
        else if (_picker is not null && _picking is null && (input.Pressed(Key.Enter) || input.Clicked(ChooseRect)))
        {
            var token = _cancel.Token;
            _picking = Task.Run(() => _picker(token), token); // Dialog und Prüfung blockieren den Fensterthread nicht
        }
        else if (_picking is not null && (input.LeftClick || input.Pressed(Key.Enter)))
            _raisePicker?.Invoke(); // der Klick ins Spielfenster hat die Wahl verdeckt
    }

    /// <summary>Bricht eine offene Ordnerwahl ab (Fenster geschlossen oder Meldung ersetzt).</summary>
    public void Dispose()
    {
        _cancel.Cancel(); // ohne Timer: Dispose der Quelle ist nicht nötig, ein späteres Update bleibt gefahrlos
    }

    /// <summary>Prüft einen vom Nutzer gewählten oder auf das Fenster gezogenen Pfad (null = Wahl abgebrochen).</summary>
    public void Offer(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;
        var folder = GameFolderSearch.FindGameFolder(path);
        if (folder is null)
        {
            Error = $"In '{Shorten(path)}' fehlt das Unterverzeichnis 'kb'.";
            return;
        }
        if (_inspect(folder) is { IsComplete: false } report)
        {
            Error = report.Describe(Shorten(folder));
            return;
        }
        try
        {
            Chosen = new GameData(folder);
        }
        catch (DirectoryNotFoundException)
        {
            Error = $"In '{Shorten(folder)}' fehlt das Unterverzeichnis 'kb'.";
            return;
        }
        Error = null;
    }

    /// <summary>
    /// Merkt den gewählten Ordner für spätere Starts. Erst aufrufen, nachdem die Oberfläche mit ihm aufgebaut werden konnte,
    /// damit kein unlesbarer Ordner gemerkt wird. Ohne <see cref="Chosen"/> geschieht nichts.
    /// </summary>
    public void Remember()
    {
        if (Chosen is not null)
            GameFolderSearch.Remember(Chosen.RootDirectory, _rememberedFile);
    }

    public void Draw(Surface surface, int mouseX = -1, int mouseY = -1)
    {
        surface.Palette = ColorTable;
        surface.Clear(Black);
        surface.Fill(new Rect(Left, 12, Right - Left, 216), Frame);
        surface.Outline(new Rect(Left, 12, Right - Left, 216), Text);
        surface.Outline(new Rect(Left + 2, 14, Right - Left - 4, 212), Button);

        var y = 24;
        foreach (var (lines, color) in Paragraphs())
        {
            foreach (var line in lines)
                Line(surface, line, ref y, color);
            y += ParagraphGap;
        }

        if (_picker is not null)
            DrawButton(surface, ChooseRect, Picking ? "Wahl läuft ..." : "Ordner wählen", mouseX, mouseY);
        DrawButton(surface, QuitRect, "Beenden", mouseX, mouseY);
        EmergencyFont.Draw(surface, Left + 8, 214, AlternativeHint, Title);
    }

    /// <summary>
    /// Absätze der Meldung, gekürzt auf die Höhe über den Knöpfen: zuerst entfällt die allgemeine Erklärung, dann wird die
    /// Problemmeldung mit „...“ gekürzt. Titel, Handlungsanweisung und der Hinweis zur letzten Wahl bleiben immer ganz.
    /// </summary>
    private List<(IReadOnlyList<string> Lines, byte Color)> Paragraphs()
    {
        var title = (IReadOnlyList<string>)["Spielordner fehlt oder ist unvollständig"];
        var problem = Wrap(_problem);
        var explanation = Wrap("Der Eishockey Manager braucht eine eigene Kopie der DOS-Version (Ordner mit KB und EM.EXE).");
        var action = Wrap(_picker is null
            ? "Den Ordner mit den Originaldateien auf dieses Fenster ziehen."
            : "Den Ordner wählen (Knopf oder Enter) oder auf dieses Fenster ziehen.");
        var error = Error is null ? [] : Wrap(Error);

        static int Height(IEnumerable<IReadOnlyList<string>> paragraphs) =>
            paragraphs.Where(p => p.Count > 0).Sum(p => p.Count * EmergencyFont.LineHeight + ParagraphGap) - ParagraphGap;

        const int available = TextBottom - 24;
        var keepExplanation = Height([title, problem, explanation, action, error]) <= available;
        var fixedHeight = Height(keepExplanation ? [title, explanation, action, error] : [title, action, error]) + ParagraphGap;
        var problemLines = Math.Max(1, (available - fixedHeight) / EmergencyFont.LineHeight);
        if (problem.Count > problemLines)
        {
            var cut = problem.Take(problemLines).ToList();
            var last = cut[^1];
            cut[^1] = (last.Length > TextWidth - Ellipsis.Length ? last[..(TextWidth - Ellipsis.Length)] : last).TrimEnd('.', ' ') + Ellipsis;
            problem = cut;
        }

        var result = new List<(IReadOnlyList<string>, byte)> { (title, Title), (problem, Text) };
        if (keepExplanation)
            result.Add((explanation, Text));
        result.Add((action, Text));
        if (error.Count > 0)
            result.Add((error, Warning));
        return result;
    }

    /// <summary>Letzte Zeile des Fensters; höchstens <see cref="TextWidth"/> Zeichen, sonst stößt sie an den Rahmen.</summary>
    public const string AlternativeHint = $"Hilfe: {GameData.HelpFileName} neben dem Programm";

    private static void Line(Surface surface, string text, ref int y, byte color)
    {
        EmergencyFont.Draw(surface, Left + 8, y, text, color);
        y += EmergencyFont.LineHeight;
    }

    private static void DrawButton(Surface surface, Rect r, string label, int mouseX, int mouseY)
    {
        surface.Fill(r, r.Contains(mouseX, mouseY) ? ButtonHot : Button);
        surface.Outline(r, Text);
        EmergencyFont.Draw(surface, r.X + (r.W - EmergencyFont.Measure(label)) / 2, r.Y + 5, label, Text);
    }

    /// <summary>Bricht nach Wörtern auf <see cref="TextWidth"/> Zeichen um; zu lange Wörter (Pfade) werden zerteilt.</summary>
    public static IReadOnlyList<string> Wrap(string text)
    {
        var lines = new List<string>();
        var current = "";
        foreach (var raw in GameText.Simplify(text, EmergencyFont.Has).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var word = raw;
            while (word.Length > TextWidth)
            {
                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = "";
                }
                lines.Add(word[..TextWidth]);
                word = word[TextWidth..];
            }
            if (current.Length + word.Length + (current.Length > 0 ? 1 : 0) > TextWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
                current = current.Length > 0 ? current + " " + word : word;
        }
        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    /// <summary>Auslassung in ASCII; die <see cref="EmergencyFont"/> hat kein „…“.</summary>
    private const string Ellipsis = "...";

    private static string Shorten(string path) => path.Length <= 30 ? path : Ellipsis + path[^(30 - Ellipsis.Length)..];
}
