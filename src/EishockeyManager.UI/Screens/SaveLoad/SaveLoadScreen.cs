using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Screens.SaveLoad;

/// <summary>Was der Dialog tut: einen Spielstand laden oder den laufenden sichern.</summary>
public enum SaveLoadMode
{
    Load,
    Save,
}

/// <summary>
/// Dialog „Laden“ und „Speichern“ (Kacheln „Laden“ und „Sichern“ unter „Gemischtes“, Notizbuch in der Spielvorbereitung).
/// </summary>
/// <remarks>
/// <para>
/// <b>Bild [ORIGINAL]:</b> Referenzbilder Video „Oberfläche“ 1:00–1:10 (<c>oberflaeche_0100</c>–<c>_0103</c>): Titelfeld
/// (Rahmen kb\2 orange, Schrift newbold), Dateiliste in drei Spalten zu je 16 Zeilen mit Trennbalken und Seitenpfeilen,
/// darunter „VERZEICHNIS:“, „FILENAME :“, Laufwerksknöpfe „A:“–„G:“ und „LÖSCHEN“. Verzeichnisse dunkel, Spielstände gelb, andere Dateien hell.
/// Texte aus em.exe: „Laden“ (DGROUP 0x3787), „Speichern“ (0x377D), „VERZEICHNIS: “ (0x26EE), „FILENAME      :“ (0x26FC),
/// „LÖSCHEN“ (0x2714), „Die Datei … kann nicht geladen werden.“ (0x40CD), „Achtung ! Fehler beim
/// Diskettenzugriff ! Vorgang abgebrochen.“ (0x3EB0), die Rückfragen stehen bei <see cref="AskOverwrite"/> und
/// <see cref="AskDelete"/>.
/// </para>
/// <para>
/// <b>Bedienung [ORIGINAL]</b> (em.exe 0x5DBE5, A338/A339, <c>docs/archiv/analyse/re-runde-14.md</c> Sitzung 6):
/// Linksklick auf eine Datei übernimmt den Namen, bei gleichem Namen führt er aus. Blättern (mehr als 48 Einträge) nur über das
/// Pfeilpaar <see cref="ArrowPair"/> (150 | 169)/(174 | 169), Halten = 1 (Wirkung beim Loslassen), Schritt 48, an den Enden ohne
/// Wirkung (Datei 0x5E3B5, 0x5E386–0x5E42B); es gibt <b>kein „SEITE:“</b> (DGROUP 0xBC0 liest em.exe nirgends), kein Mausrad und
/// keine Tasten zum Blättern (die Dialogschleife 0x38:0x878 liest nur Mausereignisse). Unter der Maus zeichnet das Original links
/// neben dem Eintrag einen roten Marker (Datei 0x5E2C7–0x5E329). Rechtsklick auf eine Datei zeigt die Spielstand-Info 0x5B661
/// (<see cref="SaveInfo"/>) nur, solange die rechte Taste gehalten wird, und lässt Namensfeld, Auswahl und Dialog unverändert;
/// Rechtsklick sonst bricht ab. Links- oder Rechtsklick auf ein Verzeichnis, auch „.“ und „..“, wechselt dorthin und liest die Liste neu
/// (Datei 0x5E59A–0x5E5DF); das Namensfeld bleibt. Der Dialog öffnet wieder im zuletzt gezeigten Verzeichnis
/// (<see cref="SaveContext.DialogDirectory"/>). Linksklick auf <see cref="DirectoryLine"/> nimmt ein getipptes Verzeichnis an, Linksklick auf
/// <see cref="FileNameLine"/> beginnt einen neuen Namen; Rechtsklick auf eine der beiden Zeilen führt aus, ohne Namen geschieht nichts
/// (Datei 0x5E42E–0x5E594).
/// </para>
/// <para>
/// <b>Tastatur [ORIGINAL]:</b> Esc in der Namenszeile leert den Namen, der Dialog bleibt offen (Datei 0x0BBEF, 0x5E53B, 0x5E594). [REMAKE] Tippen geht
/// ohne Klick in die Zeile; Esc außerhalb einer Eingabe bricht ab (das Original liest dort keine Tasten).
/// </para>
/// <para>
/// <b>Abweichungen [APPROX]:</b> Das Video zeigt nur das Laden-Bild; das Bild des Speichern-Dialogs ist erst durch <c>a338_*</c>
/// belegt (gleicher Aufbau, Titel „Speichern“). Klick wählt den Spielstand und trägt seinen Namen ein, Enter führt aus
/// (Laden; Sichern überschreibt erst nach Rückfrage).
/// </para>
/// <para>
/// <b>Laufwerke und Vorbelegung [ORIGINAL]:</b> „A:“ bis „G:“ wechseln das Laufwerk und lesen die Liste neu (Datei 0x5E786–0x5E793); das
/// Namensfeld bleibt. „FILENAME“ ist mit dem zuletzt benutzten Namen vorbelegt (<see cref="SaveContext.LastFileName"/>); wer tippt,
/// beginnt einen neuen Namen (0x0BAFB leert das Feld zu Beginn der Eingabe).
/// </para>
/// <para>
/// <b>Original-Spielstände:</b> Der Dialog listet auch <c>*.HOK</c>, in beiden Modi gelb, anklickbar und löschbar ([ORIGINAL] Datei
/// 0x5E66A–0x5E6AA und 0x5E720–0x5E783 fragen keinen Modus ab). Beim Laden werden sie importiert (<see cref="OriginalImport.TryImport"/>); eine
/// falsche Prüfsumme zeigt „Der kleine Mogelguru“ und lädt nichts. [REMAKE] Sichern schreibt unter dem Namen eines angeklickten <c>NAME.HOK</c>
/// die Datei <c>NAME.ems</c>: Das Remake schreibt kein HOK und überschreibt keins.
/// </para>
/// <para>
/// Das Öffnen und Abbrechen ändert den Spielzustand nicht (Test <c>OpenAndCancel_ChangesNoGameState</c>); ein Fehler beim
/// Laden lässt den laufenden Spielstand unberührt.
/// </para>
/// </remarks>
public sealed class SaveLoadScreen : Screen
{
    // ---- Lage (320 × 240), aus Referenzbild oberflaeche_0102 vermessen -----------------------------

    public static readonly Rect TitleFrame = new(92, 4, 144, 38);
    public static readonly Rect ListFrame = new(33, 48, 264, 133); // [ORIGINAL] 11 × 7 Kacheln zu 24 × 19, an a338_1 Pixel für Pixel gemessen (vorher nach dem Video 266 × 134)
    public static readonly Rect Panel = new(24, 182, 288, 57); // [ORIGINAL] 12 × 3 Kacheln zu 24 × 19, an a338_1 gemessen (vorher nach dem Video 289 × 58)

    public const int Columns = 3;
    public const int RowsPerColumn = 16;
    public const int EntriesPerPage = Columns * RowsPerColumn;

    private const int FirstBarX = 41;
    private const int BarPitch = 80;
    private const int BarTop = 54;
    private const int FirstHitX = 43;
    private const int FirstHitY = 54;
    private const int BarHeight = 113;
    private const int FirstRowY = 56;
    private const int RowPitch = 7;

    /// <summary>
    /// Fläche eines Eintrags (Spalte 0–2, Zeile 0–15) für Marker, Links- und Rechtsklick. [ORIGINAL] Trefferfeld 42 &lt; x &lt; 266,
    /// 53 &lt; y &lt; 166, Zeile (y − 54) / 7 (Datei 0x5E221–0x5E250); die Spalte zählt hoch, solange 0x7A + 80 · Spalte &lt; x
    /// (0x5E252–0x5E264): x = 122 ist noch Spalte 0, x = 202 noch Spalte 1. Der Klick gilt der Zeile des Markers (0x5E5AB–0x5E5C0).
    /// </summary>
    public static Rect EntryRect(int column, int row) =>
        new(FirstHitX + column * BarPitch, FirstHitY + row * RowPitch, column < Columns - 1 ? BarPitch : 63, RowPitch);

    /// <summary>Spalte und Zeile unter der Maus oder <c>null</c> neben der Liste.</summary>
    private static (int Column, int Row)? CellAt(int x, int y)
    {
        for (var column = 0; column < Columns; column++)
            for (var row = 0; row < RowsPerColumn; row++)
                if (EntryRect(column, row).Contains(x, y))
                    return (column, row);
        return null;
    }

    /// <summary>[ORIGINAL] Pfeilpaar zum Blättern: Aufruf 0x4BA58 mit (150, 169, 174, 169, 1), Datei 0x5E3B5.</summary>
    public static readonly Rect PageUpRect = new(150, 169, ArrowPair.HitWidth, ArrowPair.HitHeight);
    public static readonly Rect PageDownRect = new(174, 169, ArrowPair.HitWidth, ArrowPair.HitHeight);

    /// <summary>
    /// Füllfarbe des Markers unter der Maus. [ORIGINAL] Fläche (43 + 80 · Spalte | 55 + 7 · Zeile)–(45 + 80 · Spalte | 60 + 7 · Zeile),
    /// Datei 0x5E2C7–0x5E329; Löschen mit Farbe 3 (0x5E334–0x5E377). [APPROX] Die Abschrägung (hell 18 oben und links, dunkel 16
    /// rechts und unten) und die Indizes sind am Bild <c>a338_3</c> gemessen, nicht im Code gelesen.
    /// </summary>
    public const byte MarkerColor = 17;
    private const byte MarkerLight = 18;
    private const byte MarkerDark = 16;

    /// <summary>Spielstand-Info 0x5B661: Fenster (71 | 71), 8 × 3 Kacheln = 192 × 57 Pixel (Datei 0x5B73C–0x5B764).</summary>
    public static readonly Rect InfoFrame = new(71, 71, 192, 57);

    /// <summary>[ORIGINAL] Klickfeld der Verzeichniszeile: 42 &lt; x &lt; 266, 183 &lt; y ≤ 193 (Datei 0x5E43F–0x5E471).</summary>
    public static readonly Rect DirectoryLine = new(43, 184, 223, 10);

    /// <summary>[ORIGINAL] Klickfeld der Namenszeile: 42 &lt; x &lt; 266, 193 &lt; y &lt; 203 (Datei 0x5E43F–0x5E471).</summary>
    public static readonly Rect FileNameLine = new(43, 194, 223, 9);

    /// <summary>[ORIGINAL] Eingabe des Verzeichnisses: höchstens 60 Zeichen, Breite unter 140 Pixel (Datei 0x5E4D3/0x5E4D7, Prüfung 0x0BCAD–0x0BCFC).</summary>
    public const int MaxDirectoryInput = 60;
    /// <inheritdoc cref="MaxDirectoryInput"/>
    public const int MaxDirectoryInputWidth = 140;

    private const int LabelX = 35;
    private const int DirectoryY = 188;
    private const int FileNameY = 198;
    private const int FileNameX = 88; // [ORIGINAL] 0x58, Datei 0x5E0B3

    /// <summary>Knöpfe unten: Reihe 0 = A: bis D:, Reihe 1 = E: bis G: und LÖSCHEN.</summary>
    public static Rect ButtonRect(int row, int column) => new(53 + column * 59, 207 + row * 13, Widgets.ButtonWidth, Widgets.ButtonHeight);

    public static Rect DeleteButton => ButtonRect(1, 3);

    /// <summary>Zahl der Laufwerksknöpfe: „A:“ bis „G:“ ([ORIGINAL] DGROUP 0x55CA).</summary>
    public const int DriveCount = 7;

    public static Rect DriveButton(int index) => ButtonRect(index / 4, index % 4);

    // ---- Farben der Standardpalette (aus den Referenzbildern zugeordnet) --------------------------

    private const byte Fill = 4;
    private const byte DirectoryColor = 6; // [ORIGINAL] Datei 0x5E0E1
    private const byte OtherFileColor = 1; // [ORIGINAL] Datei 0x5E151; Spielstände 0x18 (0x5E194)
    private const byte LabelColor = 1; // [ORIGINAL] Datei 0x5E032–0x5E051, 0x5E07A–0x5E096, 0x5E0A7–0x5E0C5: Farbe 1 ohne Schatten

    private enum Pending
    {
        None,
        Overwrite,
        Delete,
    }

    private readonly Screen _back;
    private readonly ArrowPair _pageArrows = new(PageUpRect.X, PageUpRect.Y, PageDownRect.X, PageDownRect.Y, waitForRelease: true);
    private SaveInfo? _info;
    private string _infoPath = "";
    private int _mouseX = -1;
    private int _mouseY = -1;
    private readonly MessageBox _message;
    private IReadOnlyList<SaveEntry> _entries = [];
    private int _page;
    private int _selected = -1;
    private string _name = "";
    private string _extension = ""; // Endung eines vorbelegten oder angeklickten Namens; ein getippter Name hat keine
    private string _file = ""; // vorbelegte oder angeklickte Datei in der Schreibweise der Platte; gilt nur mit _extension
    private bool _typingName;
    private string? _directoryInput;
    private Pending _pending;
    private string _pendingPath = ""; // genau diese Datei wird überschrieben oder gelöscht
    private OriginalDialog? _question;

    public SaveLoadScreen(ScreenHost host, Screen back, SaveLoadMode mode) : base(host)
    {
        _back = back;
        _message = new(() => ManagerName);
        Mode = mode;
        var last = Context.LastFileName;
        // [REMAKE] Beim Sichern ist nach dem Laden eines Original-Spielstands die eigene Datei vorbelegt: Das Remake schreibt kein HOK.
        if (mode == SaveLoadMode.Save && SaveFiles.IsOriginalFileName(last))
        {
            var name = SaveFiles.NormalizeName(Path.GetFileNameWithoutExtension(last))!;
            last = Directory is { } directory ? Path.GetFileName(SaveFiles.PathOf(directory, name)) : SaveFiles.FileNameOf(name);
        }
        SetFile(last);
    }

    private string ManagerName => Host.View.GameOrNull?.ActiveManager.Name ?? "";

    public SaveLoadMode Mode { get; }

    /// <summary>Eingetippter bzw. gewählter Name (für Tests).</summary>
    public string FileName => _name;

    /// <summary>Text hinter „FILENAME“: vorbelegte und angeklickte Namen mit Endung wie im Original.</summary>
    public string ShownFileName => _name + _extension;

    /// <summary>Verzeichnis, das gerade getippt wird, oder <c>null</c> (für Tests).</summary>
    public string? DirectoryInput => _directoryInput;

    /// <summary>Gerade angezeigte Meldung oder leer (für Tests).</summary>
    public IReadOnlyList<string> MessageLines => _message.Lines;

    /// <summary>Fragt der Dialog gerade nach, ob überschrieben oder gelöscht werden soll (für Tests)?</summary>
    public bool IsConfirming => _pending != Pending.None;

    /// <summary>Dateiname mit Endung in der offenen Rückfrage oder <c>null</c> (für Tests).</summary>
    public string? ConfirmFileName => _pending == Pending.None ? null : Path.GetFileName(_pendingPath).ToUpperInvariant();

    /// <summary>Offene Rückfrage vor dem Überschreiben oder Löschen oder <c>null</c> (für Tests).</summary>
    public OriginalDialog? Question => _question;

    public IReadOnlyList<SaveEntry> Entries => _entries;

    /// <summary>Markierte Datei der Liste oder <c>null</c> (für Tests).</summary>
    public string? SelectedFileName => _selected >= 0 && _selected < _entries.Count ? _entries[_selected].FileName : null;

    /// <summary>Angezeigte Seite (0-basiert; für Tests).</summary>
    public int Page => _page;

    /// <summary>
    /// Zeilen der Spielstand-Info, solange sie steht (sonst leer; für Tests): „SPIELSTAND:Pfad“, „Jahr …, n.Spieltag“ und je
    /// Manager „Name  Verein  Liga“.
    /// </summary>
    public IReadOnlyList<string> InfoLines => _info is null ? [] :
    [
        _infoPath,
        _info.DateLine,
        .. _info.Managers.Select(m => string.Join("  ", new[] { m.Name, m.Club, m.League }.Where(x => x is not null))),
    ];

    public int PageCount => Math.Max(1, (_entries.Count + EntriesPerPage - 1) / EntriesPerPage);

    private SaveContext Context => SaveContext.For(Host);

    /// <summary>Angezeigtes Verzeichnis (für Tests öffentlich).</summary>
    public string? Directory => Context.DialogDirectory;

    public override void Enter()
    {
        // [REMAKE] Gibt es das zuletzt gezeigte Verzeichnis nicht mehr (Datenträger entfernt, Ordner gelöscht), gilt wieder der Spielstandordner.
        // Der Name im Feld gehört zum verschwundenen Ordner: Bliebe er stehen, lüde der erste Klick eine gleichnamige andere Datei.
        if (Directory is { } directory && directory != Context.Directory && SaveFiles.TryList(directory) is null)
        {
            Context.DialogDirectory = null;
            SetFile("");
        }
        Refresh();
    }

    /// <summary>
    /// Liest die Dateiliste neu (nur lesend). Die Markierung bleibt bei ihrer Datei, auch wenn andere dazugekommen oder verschwunden sind; gibt es
    /// sie nicht mehr, ist keine markiert.
    /// </summary>
    private void Refresh()
    {
        var selected = SelectedFileName;
        _entries = Directory is { } directory ? SaveFiles.List(directory) : [];
        _page = Math.Clamp(_page, 0, PageCount - 1);
        _selected = selected is null ? -1 : _entries.ToList().FindIndex(e => e.FileName == selected && IsSelectable(e));
    }

    /// <summary>
    /// Wechselt in ein Verzeichnis der Liste: erste Seite, keine Auswahl, das Namensfeld bleibt ([ORIGINAL] Datei 0x5E5C8–0x5E5DF, Rücksprung
    /// nach 0x5DDD9). [ABWEICHUNG] Das Original wertet einen Fehler des Wechsels nicht aus und liest die Liste desselben Verzeichnisses neu;
    /// das Remake bleibt ebenso dort, nennt aber den Grund (Wurzel erreicht, Ordner fehlt oder ist gesperrt).
    /// </summary>
    private void ChangeDirectory(SaveEntry entry)
    {
        if (Directory is not { } directory)
            return;
        if (entry.FileName != SaveFiles.CurrentEntry)
        {
            var target = SaveFiles.PathOfDirectory(directory, entry.FileName);
            // [REMAKE] Der Spielstandordner entsteht erst beim ersten Sichern: Fehlt er noch, führt „..“ zum nächsten vorhandenen Ordner.
            if (entry.FileName == SaveFiles.ParentEntry && !System.IO.Directory.Exists(directory))
                while (target is not null && !System.IO.Directory.Exists(target))
                    target = SaveFiles.PathOfDirectory(target, SaveFiles.ParentEntry);
            if (target is null)
            {
                WarnOwn("Achtung !", "Es gibt kein Verzeichnis darüber.", "Vorgang abgebrochen.");
                return;
            }
            if (SaveFiles.TryList(target) is null)
            {
                WarnOwn("Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen.");
                return;
            }
            Context.DialogDirectory = target;
        }
        else if (!IsAvailable(directory))
            WarnOwn("Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen.");
        ShowFromStart();
    }

    /// <summary>
    /// Eingabe der Verzeichniszeile. [ORIGINAL] Wie jede Texteingabe (Datei 0x0BAFB) liest sie nur die Tastatur: Enter wechselt, Esc leert den
    /// Text; die Liste wird in beiden Fällen neu gelesen (Datei 0x5E4F9 → 0x5E5D8). [REMAKE] Alle druckbaren Zeichen sind erlaubt, weil
    /// heutige Ordner sie benutzen; das Original kennt Buchstaben, Ziffern, Leerzeichen und <c>. , ' : _ \</c> (0x0BE71).
    /// </summary>
    private void UpdateDirectoryInput(string typed, InputState input)
    {
        if (input.Pressed(Key.Escape))
        {
            _directoryInput = null;
            ShowFromStart();
            return;
        }
        foreach (var ch in input.Text)
        {
            var next = typed + ch;
            if (!char.IsControl(ch) && SaveFiles.Printable(next) == next && typed.Length < MaxDirectoryInput
                && Assets.Mini.Measure(SaveFiles.Glyphs(next)) < MaxDirectoryInputWidth)
                typed = next;
        }
        if (input.Pressed(Key.Backspace) && typed.Length > 0)
            typed = typed[..^1];
        _directoryInput = typed;
        if (!input.Pressed(Key.Enter))
            return;
        _directoryInput = null;
        EnterDirectory(typed.Trim());
        ShowFromStart();
    }

    /// <summary>
    /// Wechselt in ein getipptes Verzeichnis. [ORIGINAL] INT 21h/3Bh (Datei 0x020F7): relativ zum gezeigten Verzeichnis bzw. zu dem, das sich das
    /// genannte Laufwerk gemerkt hat. [ABWEICHUNG] Ein Pfad mit einem anderen Laufwerk wird sofort gezeigt; im Original ändert er nur dessen
    /// Verzeichnis, das erst der Laufwerksknopf zeigt – der Spieler sähe zunächst nichts, und ab „H:“ gibt es keinen Knopf. [ABWEICHUNG] Einen
    /// Fehler meldet das Remake wie in <see cref="ChangeDirectory"/>.
    /// </summary>
    private void EnterDirectory(string typed)
    {
        if (Directory is not { } directory || typed.Length == 0)
            return;
        var context = Context;
        var current = DriveOf(directory);
        var rest = typed.Replace('\\', Path.DirectorySeparatorChar);
        var letter = rest.Length >= 2 && rest[1] == ':' && char.IsAsciiLetter(rest[0]) ? char.ToUpperInvariant(rest[0]) : (char?)null;
        var root = Path.GetPathRoot(Path.GetFullPath(directory))!;
        if ((letter ?? current) is { } drive)
        {
            if (context.DriveRoot(drive) is not { } driveRoot)
            {
                WarnDrive(drive);
                return;
            }
            root = driveRoot;
        }
        if (letter is not null)
            rest = rest[2..];
        var other = letter is not null && letter != current;
        var start = other ? context.DriveDirectories.GetValueOrDefault(letter!.Value, root) : directory;
        if (other && rest.Length == 0 && !IsAvailable(start))
            start = root; // gemerktes Verzeichnis gelöscht, wie beim Laufwerksknopf
        var network = false;
        string target;
        try
        {
            network = letter is null && OperatingSystem.IsWindows() && rest.StartsWith(@"\\", StringComparison.Ordinal);
            target = network ? rest
                : rest.StartsWith(Path.DirectorySeparatorChar) ? Path.Combine(root, rest.TrimStart(Path.DirectorySeparatorChar))
                : Path.Combine(start, rest);
            target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException)
        {
            WarnOwn("Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen.");
            return;
        }
        if (!IsAvailable(target))
        {
            WarnOwn("Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen.");
            return;
        }
        if ((other || network) && current is { } old)
            context.DriveDirectories[old] = directory;
        context.DialogDirectory = target;
    }

    private void ShowFromStart()
    {
        _page = 0;
        _selected = -1;
        Refresh();
    }

    /// <summary>
    /// Lässt sich das Verzeichnis lesen? [REMAKE] Der eigene Spielstandordner gilt auch als vorhanden, solange er noch nicht angelegt ist (erstes
    /// Sichern).
    /// </summary>
    private bool IsAvailable(string directory) =>
        SaveFiles.TryList(directory) is not null || (directory == Context.Directory && !System.IO.Directory.Exists(directory));

    /// <summary>
    /// Wechselt auf ein Laufwerk (0 = „A:“) in dessen zuletzt gezeigtes Verzeichnis; dasselbe Laufwerk liest nur neu ([ORIGINAL] Datei
    /// 0x5E786–0x5E793, Rücksprung nach 0x5DDD9). [REMAKE] Ein Laufwerk, das es nicht gibt oder das keinen Datenträger hat, meldet das
    /// Remake; im Original fragt dort DOS selbst nach.
    /// </summary>
    private void ChangeDrive(int index)
    {
        var letter = (char)('A' + index);
        var context = Context;
        if (context.DriveRoot(letter) is not { } root)
        {
            WarnDrive(letter);
            return;
        }
        var current = DriveOf(Directory);
        var same = current == letter;
        if (!same || !IsAvailable(Directory!))
        {
            var target = same ? Directory! : context.DriveDirectories.GetValueOrDefault(letter, root);
            if (SaveFiles.TryList(target) is null)
                target = root; // gezeigtes oder gemerktes Verzeichnis gelöscht
            if (SaveFiles.TryList(target) is null)
            {
                WarnDrive(letter);
                if (same)
                    ShowFromStart(); // die Liste des entfernten Datenträgers gilt nicht mehr
                return;
            }
            if (!same && current is { } old)
                context.DriveDirectories[old] = Directory!;
            context.DialogDirectory = target;
        }
        ShowFromStart();
    }

    private void WarnDrive(char letter) => WarnOwn("Achtung !", $"Kein Zugriff auf Laufwerk {letter}: !", "Vorgang abgebrochen.");

    /// <summary>Laufwerk, auf dem ein Verzeichnis liegt, auch eines ohne Knopf, oder <c>null</c> (Netzfreigabe, kein Verzeichnis).</summary>
    private char? DriveOf(string? directory)
    {
        if (directory is null)
            return null;
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) + Path.DirectorySeparatorChar;
        for (var letter = 'A'; letter <= 'Z'; letter++)
        {
            if (Context.DriveRoot(letter) is { } root
                && full.StartsWith(Path.TrimEndingDirectorySeparator(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
                return letter;
        }
        return null;
    }

    private SaveEntry? EntryAt(int column, int row)
    {
        var index = _page * EntriesPerPage + column * RowsPerColumn + row;
        return index < _entries.Count ? _entries[index] : null;
    }

    private int IndexAt(int column, int row) => _page * EntriesPerPage + column * RowsPerColumn + row;

    // ---- Eingaben --------------------------------------------------------------------------------

    public override void Update(InputState input, GameActions actions)
    {
        var view = actions.View;
        if (_message.Visible)
        {
            _message.Update(input);
            return;
        }
        if (_pending != Pending.None)
        {
            UpdateConfirm(input, view);
            return;
        }
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        if (_info is not null)
        {
            // [ORIGINAL] 0x5B9A8–0x5B9D4: Schleife 0x38:0x878 bis zum Loslassen, dann Fenster zurück und weiter im Dialog.
            if (!input.RightDown && !input.LeftDown)
                _info = null;
            return;
        }

        if (_directoryInput is { } typed)
        {
            UpdateDirectoryInput(typed, input);
            return;
        }

        if (input.Pressed(Key.Escape))
        {
            if (_typingName)
                SetFile("");
            else
                Cancel();
            return;
        }
        if (input.RightClick)
        {
            if (input.RightClicked(DirectoryLine) || input.RightClicked(FileNameLine))
                Execute(view); // ohne Namen ohne Wirkung (Datei 0x5E53B, 0x5E594)
            else if (!TryRightClickEntry(input))
                Cancel();
            return;
        }

        // [ORIGINAL] Blättern nur über das Pfeilpaar, Schritt 48; am Anfang und Ende wirkungslos. Kein Mausrad, keine Tasten.
        ChangePage(_pageArrows.Update(input));

        foreach (var ch in input.Text)
        {
            if (!SaveFiles.IsAllowed(ch))
                continue;
            if (_extension.Length > 0)
                SetFile("");
            _typingName = true;
            if (_name.Length < SaveFiles.MaxNameLength)
            {
                _name += char.ToUpperInvariant(ch);
                _selected = -1;
            }
        }
        if (input.Pressed(Key.Backspace) && _name.Length > 0)
        {
            _name = _name[..^1];
            _extension = "";
            _typingName = true;
            _selected = -1;
        }
        if (input.Pressed(Key.Enter))
        {
            _typingName = false;
            Execute(view);
            return;
        }

        if (input.Clicked(DirectoryLine))
        {
            _directoryInput = "";
            return;
        }
        if (input.Clicked(FileNameLine))
        {
            SetFile("");
            _typingName = true;
            return;
        }
        if (input.Clicked(DeleteButton))
        {
            AskDelete();
            return;
        }
        for (var i = 0; i < DriveCount; i++)
        {
            if (!input.Clicked(DriveButton(i)))
                continue;
            ChangeDrive(i);
            return;
        }

        if (!input.LeftClick || CellAt(input.MouseX, input.MouseY) is not var (column, row))
            return;
        if (EntryAt(column, row) is { Kind: SaveEntryKind.Directory } folder)
            ChangeDirectory(folder);
        else if (EntryAt(column, row) is { } entry && IsSelectable(entry))
            ClickEntry(IndexAt(column, row), entry, view);
    }

    /// <summary>
    /// Rechtsklick auf einen Spielstand bricht nicht ab, zeigt die Spielstand-Info (solange die rechte Taste gehalten wird) und
    /// ändert weder Namensfeld noch Auswahl; woanders bricht er ab.
    /// [ORIGINAL] em.exe 0x5DBE5 (Datei 0x5E5ED–0x5E667: Taste 3 auf einem Dateieintrag baut Verzeichnis + Name in einem
    /// lokalen Puffer, ruft die Spielstand-Info 0x5B661 und bleibt im Dialog; das Namensfeld [bp+6] bleibt unberührt.
    /// Taste 3 sonst bricht ab: 0x5E79F). [REMAKE] Die Info gibt es für Remake- und Original-Spielstände in beiden Modi
    /// (im Original ist jede Datei der Liste ein Spielstand); für andere Dateien bricht der Rechtsklick ab. [ORIGINAL] Auf einem
    /// Verzeichnis wirkt er wie der Linksklick (Datei 0x5E59A–0x5E5DF: Taste 1 oder 3).
    /// </summary>
    private bool TryRightClickEntry(InputState input)
    {
        if (CellAt(input.MouseX, input.MouseY) is not var (column, row))
            return false;
        if (EntryAt(column, row) is { Kind: SaveEntryKind.Directory } folder)
        {
            ChangeDirectory(folder);
            return true;
        }
        if (EntryAt(column, row) is not { Kind: SaveEntryKind.Save or SaveEntryKind.Original } entry)
            return false;
        ShowInfo(entry);
        return true;
    }

    /// <summary>
    /// Liest den Kopf der Datei (0x5B661): scheitert das Öffnen, kommt der Fehlerweg; stimmt die Kennung nicht, die Meldung
    /// „Kein Eishockey Manager Spielstand. !!!“ (DGROUP 0x45D7–0x45FA); sonst steht das Infofeld bis zum Loslassen.
    /// </summary>
    private void ShowInfo(SaveEntry entry)
    {
        if (Directory is not { } directory)
            return;
        var path = Path.Combine(directory, entry.FileName);
        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Warn("Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen.");
            return;
        }
        if (SaveInfo.Read(data, entry.Kind) is not { } info)
        {
            Warn("Kein", "Eishockey Manager", "Spielstand.", "!!!");
            return;
        }
        // [APPROX] Das Original zeigt den DOS-Pfad; hier steht der Ordner (vorn gekürzt, damit die Zeile ins Fenster passt).
        // In einer Wurzel steht der Trenner schon am Ende des Ordners ([ORIGINAL] dieselbe Prüfung Datei 0x5E60D–0x5E625).
        _infoPath = InfoPathLine(directory, entry.FileName, text => Assets.Mini.Measure(SaveFiles.Glyphs(text)));
        _info = info;
    }

    /// <summary>Zeile 1 der Spielstand-Info, „SPIELSTAND:“ + Pfad, vorn gekürzt nach der Breite aus <paramref name="measure"/>.</summary>
    public static string InfoPathLine(string directory, string fileName, Func<string, int> measure)
    {
        var name = "\\" + fileName.ToUpperInvariant();
        var shown = SaveFiles.DisplayPath(directory, 40).TrimEnd('\\');
        while (shown.Length > 4 && measure("SPIELSTAND:" + shown + name) > InfoFrame.W - 14)
            shown = SaveFiles.DisplayPath(directory, shown.Length - 1);
        return "SPIELSTAND:" + shown + name;
    }

    /// <summary>
    /// Als Datei wählbar (gelb) sind Remake- und Original-Spielstände (<c>*.HOK</c>), beim Laden wie beim Sichern. [ABWEICHUNG] Dateien mit anderer Endung
    /// bleiben in der Liste gesperrt, damit Sichern und Löschen keine fremde Datei treffen; das Original übernimmt beim Linksklick jeden Dateinamen
    /// der Liste (Datei 0x5E5ED–0x5E6AA, ohne Blick auf die Endung).
    /// </summary>
    private static bool IsSelectable(SaveEntry entry) => entry.Kind is SaveEntryKind.Save or SaveEntryKind.Original;

    private void ChangePage(int delta) => _page = Math.Clamp(_page + delta, 0, PageCount - 1);

    /// <summary>
    /// Erster Klick wählt den Spielstand (Name erscheint), ein weiterer auf denselben (oder bei gleichem Namen im Feld, auch vorbelegt)
    /// führt aus.
    /// </summary>
    private void ClickEntry(int index, SaveEntry entry, GameView view)
    {
        // [ORIGINAL] em.exe 0x5E66A–0x5E68C: gleicher Name wie im Feld → ausführen, sonst Name übernehmen.
        var same = _selected == index || (_extension.Length == 0
            ? string.Equals(_name, entry.BaseName, StringComparison.OrdinalIgnoreCase)
            : Path.GetFileName(SaveFiles.PathOfSelected(Directory!, _file)) == entry.FileName);
        SetFile(entry.FileName); // die angeklickte Datei gilt (gleicher Name als .ems und .HOK oder in anderer Schreibweise)
        _selected = index;
        if (same)
            Execute(view);
    }

    /// <summary>Setzt das Namensfeld auf einen Dateinamen mit Endung (leer = neue Eingabe); die Auswahl in der Liste entfällt.</summary>
    private void SetFile(string fileName)
    {
        _file = fileName;
        _typingName = false;
        _name = Path.GetFileNameWithoutExtension(fileName).ToUpperInvariant();
        _extension = Path.GetExtension(fileName).ToUpperInvariant();
        _selected = -1;
    }

    private void Cancel()
    {
        Context.LastFileName = "";
        Host.Show(_back);
    }

    private void Execute(GameView view)
    {
        if (Directory is not { } directory)
        {
            WarnOwn("Achtung !", "Kein Spielstandordner eingerichtet.", "Vorgang abgebrochen.");
            return;
        }
        if (_name.Length == 0)
            return;
        if (SaveFiles.NormalizeName(_name) is not { } name)
        {
            WarnOwn("Dieser Name ist nicht erlaubt !");
            return;
        }

        if (Mode == SaveLoadMode.Load)
        {
            var path = _extension.Length > 0 ? SaveFiles.PathOfSelected(directory, _file) : PathOfTyped(directory, name);
            if (SaveFiles.IsOriginalFileName(Path.GetFileName(path)))
                Import(path);
            else
                Load(path);
        }
        else
        {
            var path = PathToSave(directory, name);
            if (File.Exists(path))
                AskOverwrite(path);
            else
                Save(directory, path, view);
        }
    }

    /// <summary>
    /// Ziel beim Sichern: die angeklickte oder vorbelegte <c>*.ems</c> in genau ihrer Schreibweise (neben <c>name.ems</c> kann <c>NAME.ems</c>
    /// liegen), auch wenn es sie nicht mehr gibt; sonst die Datei zum Namen.
    /// </summary>
    private string PathToSave(string directory, string name) => SaveFiles.IsSaveFileName(_file) && _extension.Length > 0
        ? SaveFiles.PathOfSelected(directory, _file) : SaveFiles.PathOf(directory, name);

    /// <summary>
    /// Gibt es die Datei schon, fragt das Spiel vor dem Überschreiben. [ORIGINAL] Datei 0x5BA94–0x5BAEC: Fragefenster 0x4C246, Modus 1, mit „File
    /// existiert“ (DGROUP 0x12F9), „bereits.“ (0x12FD), „Überschreiben ?“ (0x1301), „Ach bitte !“ (0x1321) und „Bloß nicht !“ (0x1325); bei Nein
    /// wird nichts geschrieben. [ABWEICHUNG] Der Dialog bleibt dann offen, ebenso nach jeder Fehlermeldung beim Laden oder Sichern, damit der Spieler
    /// gleich einen anderen Namen wählen kann; das Original kehrt ins Hauptmenü bzw. in die Spielvorbereitung zurück (Rückgabe 0 bei Datei 0x5BA8F und
    /// 0x5C470, Aufrufer 0x458FE, 0x4591C, 0x28F0B). [REMAKE] Das Fenster nennt keine Datei; der Spieler liest sie hinter „FILENAME“. Zu einem angeklickten
    /// <c>NAME.HOK</c> ist das Ziel <c>NAME.ems</c>, deshalb zeigen Namensfeld und Liste ab hier das Ziel. Ein getippter Name bleibt, wie er ist.
    /// </summary>
    private void AskOverwrite(string path)
    {
        if (_extension.Length > 0)
        {
            var target = Path.GetFileName(path);
            SetFile(target);
            _selected = _entries.ToList().FindIndex(e => e.FileName == target);
        }
        _pending = Pending.Overwrite;
        _pendingPath = path;
        _question = new OriginalDialog(OriginalDialogKind.Question, ManagerName, "File existiert", "bereits.", "Überschreiben ?", "Ach bitte !",
            "Bloß nicht !");
    }

    private void Warn(params string[] lines) => _message.Show(lines);

    /// <summary>[REMAKE] Meldung, deren Wortlaut em.exe nicht kennt (Ordner, Laufwerk, Name, Grund eines Fehlers): auch Enter und Escape schließen sie.</summary>
    private void WarnOwn(params string[] lines) => _message.ShowOwn(lines);

    /// <summary>
    /// Datei zu einem getippten Namen ohne Endung: der Remake-Spielstand; beim Laden der gleichnamige Original-Spielstand, wenn es nur ihn gibt.
    /// </summary>
    private string PathOfTyped(string directory, string name)
    {
        var path = SaveFiles.PathOf(directory, name);
        var original = SaveFiles.OriginalPathOf(directory, name);
        return Mode == SaveLoadMode.Load && !File.Exists(path) && File.Exists(original) ? original : path;
    }

    /// <summary>
    /// „LÖSCHEN“ gilt genau der Datei hinter „FILENAME“, auch einem Original-Spielstand ([ORIGINAL] Datei 0x5E720–0x5E783: Fragefenster 0x4C246,
    /// Modus 1, mit „FILE“ (DGROUP 0x564F), dem Namen, „Wirklich löschen ?“ (0x1305), „Mach schon!“ (0x1309) und „Oh nein!“ (0x130D); dann löschen und
    /// die Liste neu lesen). Ein getippter Name ohne Endung wird wie in <see cref="Execute"/> aufgelöst. [REMAKE] Gibt es die Datei nicht, geschieht
    /// nichts.
    /// </summary>
    private void AskDelete()
    {
        if (Directory is not { } directory || _name.Length == 0)
            return;
        var path = _extension.Length > 0 ? SaveFiles.PathOfSelected(directory, _file)
            : SaveFiles.NormalizeName(_name) is { } name ? PathOfTyped(directory, name) : "";
        if (!File.Exists(path))
            return;
        _pending = Pending.Delete;
        _pendingPath = path;
        _question = new OriginalDialog(OriginalDialogKind.Question, ManagerName, "FILE", ConfirmFileName!, "Wirklich löschen ?", "Mach schon!",
            "Oh nein!");
    }

    /// <summary>Rückfrage auswerten. [REMAKE] Auch Enter (ja), Esc und Rechtsklick (nein); das Original kennt nur die Knöpfe.</summary>
    private void UpdateConfirm(InputState input, GameView view)
    {
        _question!.Update(input);
        var yes = input.Pressed(Key.Enter) || _question.Result == 1;
        var no = input.Pressed(Key.Escape) || input.RightClick || _question.Result == 0;
        if (!yes && !no)
            return;
        var what = _pending;
        _pending = Pending.None;
        _question = null;
        if (!yes || Directory is not { } directory)
            return;
        if (what == Pending.Overwrite)
            Save(directory, _pendingPath, view);
        else
            Delete(_pendingPath);
    }

    // ---- Laden, Sichern, Löschen -------------------------------------------------------------------

    private void Load(string path)
    {
        var shown = Path.GetFileName(path).ToUpperInvariant();
        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            WarnOwn(["Die Datei", shown, "kann nicht geladen werden.", .. Wrap(File.Exists(path) ? "Sie ist nicht lesbar." : "Sie ist nicht vorhanden.")]);
            return;
        }

        var result = SaveGame.Load(data);
        if (result.WrongVersion)
        {
            // [ORIGINAL] Datei 0x5C559: Kennung stimmt, Version nicht → Kurzmeldung (0x0C0B8), Datei schließen; danach bleibt der Dialog
            // offen ([ABWEICHUNG], siehe AskOverwrite). [ORIGINAL] Der Grund (Schema) entfällt wie im
            // Original; das Remake unterscheidet „fehlt“, „neuer“ und „ohne Migration“ nur in SaveLoadResult.Error.
            var text = ShortMessageTexts.WrongVersion;
            _message.ShowShort(text.Line1, text.Line2);
            return;
        }
        if (result.Game is not { } game)
        {
            WarnOwn(["Die Datei", shown, "kann nicht geladen werden.", .. Wrap(result.Error ?? "Unbekannter Fehler.")]);
            return;
        }

        SessionReplace.Start(Host, game);
        // [ORIGINAL] Jedes Laden im Modus „nur Weltkugel“ ernennt den Bundestrainer erneut (Datei 0x43B09 → 0x553FF: Schalter
        // „WM-Spiele“, Markierung Deutschlands; ohne Etat, siehe dort); beim HOK-Import steckt das im Import.
        if (game.National.WorldOnly)
            Host.Actions.National.ReappointCoachAfterLoad();
        ShowLoadedGame(path);
    }

    /// <summary>
    /// Nach dem Laden das Hauptmenü. [ORIGINAL] Aus dem Hauptmenü geladen bleibt die Kachel „Gemischtes“ mit ihrer Reihe gewählt (Datei
    /// 0x458F3–0x4590F springt hinter die Vorbelegung bei 0x44E2C); aus der Spielvorbereitung geladen ist nichts gewählt.
    /// </summary>
    private void ShowLoadedGame(string path)
    {
        Context.LastFileName = Path.GetFileName(path);
        Host.Show(new MainMenuScreen(Host) { SelectedBigTile = (_back as MainMenuScreen)?.SelectedBigTile ?? -1 });
    }

    /// <summary>
    /// Original-Spielstand importieren (<see cref="OriginalImport.TryImport"/>). Getippt gilt der
    /// Remake-Spielstand vor dem gleichnamigen HOK; ein Klick auf den HOK-Eintrag importiert ihn. Falsche Prüfsumme:
    /// „Der kleine Mogelguru“ (<see cref="MogelguruScreen"/>), es wird nichts geladen. [APPROX] Zufall: neue Saat
    /// (Feldkarte Regel 6) – <see cref="ScreenHost.Seed"/>, sonst <c>time(0)</c> der DOS-Uhr
    /// (<see cref="OriginalClock.Now"/>) wie beim neuen Spiel.
    /// </summary>
    private void Import(string path)
    {
        var shown = Path.GetFileName(path).ToUpperInvariant();
        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            WarnOwn(["Die Datei", shown, "kann nicht geladen werden.", .. Wrap(File.Exists(path) ? "Sie ist nicht lesbar." : "Sie ist nicht vorhanden.")]);
            return;
        }

        var result = Context.Importer(data, Assets.Database, Host.Seed ?? OriginalClock.Now()); // time(0) der DOS-Uhr wie beim neuen Spiel (OriginalRandom.StartProgram)
        if (result.ChecksumError)
        {
            Host.Show(new MogelguruScreen(Host, this));
            return;
        }
        if (result.Game is not { } game)
        {
            WarnOwn(["Die Datei", shown, "kann nicht geladen werden.", .. Wrap(result.Error ?? "Unbekannter Fehler.")]);
            return;
        }

        SessionReplace.Start(Host, game);
        ShowLoadedGame(path);
    }

    private void Save(string directory, string path, GameView view)
    {
        if (view.GameOrNull is not { } game)
        {
            WarnOwn("Achtung !", "Es läuft kein Spiel.", "Vorgang abgebrochen.");
            return;
        }
        byte[] data;
        try
        {
            data = SaveGame.Save(game);
        }
        catch (InvalidOperationException e)
        {
            WarnOwn(["Achtung !", "Der Spielstand lässt sich nicht sichern.", .. Wrap(e.Message), "Vorgang abgebrochen."]);
            return;
        }
        try
        {
            // [REMAKE] Nur der eigene Spielstandordner entsteht beim Sichern; ein fremder Ordner, den es nicht mehr gibt, ist ein Zugriffsfehler.
            SaveFiles.WriteAtomic(path, data, createDirectory: directory == Context.Directory);
        }
        catch (IOException)
        {
            // [ORIGINAL] „Achtung ! Fehler beim Diskettenzugriff ! Vorgang abgebrochen.“ (hier: Dateizugriff)
            Warn("Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen.");
            return;
        }
        Context.LastFileName = Path.GetFileName(path);
        Host.Show(_back);
    }

    private void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Warn("Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen.");
            return;
        }
        SetFile("");
        Refresh();
    }

    /// <summary>
    /// Bricht einen Text auf Zeilen um, die in das Meldungsfenster passen. [ORIGINAL] Die Breite 158 px ist die Linie unten
    /// des Fensters 0x4C246 (80 … 237 = 158 Pixel, <see cref="OriginalDialog"/>, Datei 0x4C246). [APPROX] Der Umbruch selbst: das
    /// Original bricht nicht um, seine Meldungen sind feste DGROUP-Zeilen (<c>docs/archiv/analyse/re-meldungen.md</c> §C: „Meldungen
    /// mit mehr als vier Zeilen (nur Remake …)“); nur die Fehlertexte mit Dateiname und Fehlertext des Remakes brauchen ihn.
    /// Mehr als diese Breite ist nicht zu belegen. Vorher 200 px, damit reichten Fehlertexte über den Rahmen (Restlücke).
    /// </summary>
    private string[] Wrap(string text)
    {
        const int maxWidth = 158;
        var lines = new List<string>();
        var line = "";
        foreach (var word in GameText.Simplify(text).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Assets.Mini.Measure(next) > maxWidth)
            {
                lines.Add(line);
                line = word;
            }
            else
                line = next;
        }
        if (line.Length > 0)
            lines.Add(line);
        return [.. lines];
    }

    // ---- Zeichnen --------------------------------------------------------------------------------

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);

        Widgets.Frame(s, Assets, TitleFrame, FrameStyle.Orange, Fill);
        // [ORIGINAL] Datei 0x5BA46 (Speichern) / 0x5C448 (Laden): 0x30:0x885 zentriert zwischen x 0x5C und 0xEA, Grundlinie 0x1D,
        // Farbe 7, Schatten 1.
        CompetitionWidgets.Centered(s, Assets.Bold, 0x5C, 0xEA, 0x1D,
            Mode == SaveLoadMode.Load ? "Laden" : "Speichern", Colors.White, 1);

        Widgets.Frame(s, Assets, ListFrame, FrameStyle.Orange, Fill);
        DrawList(s);
        Widgets.Frame(s, Assets, Panel, FrameStyle.Orange, Fill);
        DrawPanel(s);

        _question?.Draw(s, Assets);
        DrawInfo(s);
        _message.Draw(s, Assets);
    }

    private void DrawList(Surface s)
    {
        for (var column = 0; column < Columns; column++)
            DrawBar(s, FirstBarX + 1 + column * BarPitch);

        for (var column = 0; column < Columns; column++)
        {
            for (var row = 0; row < RowsPerColumn; row++)
            {
                if (EntryAt(column, row) is not { } entry)
                    continue;
                // [REMAKE] Die gewählte Datei ist weiß hervorgehoben; das Original zeigt sie nur hinter „FILENAME“.
                var color = _selected == IndexAt(column, row) ? Colors.White
                    : IsSelectable(entry) ? Colors.Yellow
                    : entry.Kind == SaveEntryKind.Directory ? DirectoryColor : OtherFileColor;
                s.Text(Assets.Mini, FirstBarX + column * BarPitch + 7, FirstRowY + row * RowPitch, entry.DisplayName, color);
            }
        }

        DrawMarker(s);

        // [ORIGINAL] Pfeilpaar 0x4BA58 (kb\4): ungedrückt immer, gedrückt solange die Taste unten ist
        var arrows = Assets.Image(ArrowPair.Image);
        _pageArrows.DrawReleased(s, arrows, -1);
        _pageArrows.DrawReleased(s, arrows, +1);
        _pageArrows.Draw(s, arrows);
    }

    /// <summary>
    /// Roter Marker links neben dem Eintrag unter der Maus (<see cref="EntryRect"/>). [ORIGINAL] Gezeichnet wird nur bei einem belegten Eintrag: Spalte · 16 + Zeile +
    /// Seitenanfang &lt; Zahl der Einträge (0x5E2C7–0x5E2DD); Fläche (43 + 80 · Spalte | 55 + 7 · Zeile), 3 × 6 (0x5E2E2–0x5E329).
    /// </summary>
    private void DrawMarker(Surface s)
    {
        if (_message.Visible || _pending != Pending.None)
            return;
        if (CellAt(_mouseX, _mouseY) is not var (column, row) || EntryAt(column, row) is null)
            return;
        var (x, y) = (43 + BarPitch * column, 55 + RowPitch * row);
        s.Fill(new Rect(x, y, 3, 6), MarkerColor);
        s.HLine(x, y, 2, MarkerLight);
        s.VLine(x, y, 6, MarkerLight);
        s.VLine(x + 2, y, 6, MarkerDark);
        s.HLine(x + 1, y + 5, 2, MarkerDark);
    }

    /// <summary>
    /// Spielstand-Info 0x5B661 (nur solange die rechte Taste gehalten wird). [ORIGINAL] Fenster (71 | 71) 8 × 3 Kacheln, Stil 3
    /// (Datei 0x5B73C–0x5B764); Zeile 1 „SPIELSTAND:“ + Pfad mittig zwischen x 72 und 261, Argument y 81 (Remake: Oberkante y 77), Farbe 7, Linie (77 | 83)–(254 | 83);
    /// Zeile 2 mittig, Argument y 90 (Oberkante 86), Farbe 1; je Manager Argument y = 99 + 7 · i (Oberkante 95 + 7 · i), Farbe 1: Name x 76, Verein x 133, Liga x 212 (0x5B767–0x5B9A5).
    /// </summary>
    private void DrawInfo(Surface s)
    {
        if (_info is not { } info)
            return;
        var mini = Assets.Mini;
        Widgets.Frame(s, Assets, InfoFrame, FrameStyle.Orange, Fill);
        var path = SaveFiles.Glyphs(_infoPath);
        InfoText(s, 167 - mini.Measure(path) / 2, 77, path, Colors.White);
        s.HLine(77, 83, 178, Colors.White);
        InfoText(s, 167 - mini.Measure(info.DateLine) / 2, 86, info.DateLine, 1);
        for (var i = 0; i < info.Managers.Count; i++)
        {
            var y = 95 + 7 * i; // Argument y 99 + 7 · i = Unterkante: der Zeichensatz des Remakes setzt y an die Oberkante (−4, am Bild a338_3 gemessen)
            InfoText(s, 76, y, info.Managers[i].Name, 1);
            InfoText(s, 133, y, info.Managers[i].Club, 1);
            if (info.Managers[i].League is { } league)
                InfoText(s, 212, y, league, 1);
        }
    }

    /// <summary>Text des Infofelds mit schwarzem Schatten (1 Pixel nach rechts unten; am Bild <c>a338_3</c> gemessen, [APPROX] Versatz).</summary>
    private void InfoText(Surface s, int x, int y, string text, byte color)
    {
        s.Text(Assets.Mini, x + 1, y + 1, text, Colors.Black);
        s.Text(Assets.Mini, x, y, text, color);
    }

    /// <summary>
    /// Trennbalken einer Spalte: 5 × 113 Pixel bei (42 + 80 · Spalte | 54), abgeschrägt (hell 1 oben und links, dunkel 6 rechts und
    /// unten, Füllung 3). [ORIGINAL] am DOSBox-Bild <c>a338_1</c> Pixel für Pixel gemessen; das Löschen des Markers mit Farbe 3
    /// (Datei 0x5E334–0x5E377) stellt die Füllung wieder her. Vorher nach dem unscharfen Video um 1 Pixel versetzt und mit
    /// anderen Farben (Näherung).
    /// </summary>
    private static void DrawBar(Surface s, int x)
    {
        s.Fill(new Rect(x, BarTop, 5, BarHeight), 3);
        s.HLine(x, BarTop, 5, 1);
        s.VLine(x, BarTop, BarHeight, 1);
        s.VLine(x + 4, BarTop + 1, BarHeight - 1, 6);
        s.HLine(x + 1, BarTop + BarHeight - 1, 4, 6);
    }

    private void DrawPanel(Surface s)
    {
        var mini = Assets.Mini;
        if (_directoryInput is { } typed)
        {
            // [ORIGINAL] Der alte Text wird ab x 85 gelöscht, die Eingabe beginnt bei x 88 (Datei 0x5E47E–0x5E4BC, 0x5E4DF).
            s.Text(mini, LabelX, DirectoryY, "VERZEICHNIS: ", LabelColor);
            var cursor = s.Text(mini, FileNameX, DirectoryY, SaveFiles.Glyphs(typed), LabelColor);
            s.HLine(cursor + 1, DirectoryY + 6, 5, Colors.Yellow);
        }
        else
            s.Text(mini, LabelX, DirectoryY, SaveFiles.Glyphs("VERZEICHNIS: " + ShownDirectory()), LabelColor);
        s.Text(mini, LabelX, FileNameY, "FILENAME      :", LabelColor);
        var end = s.Text(mini, FileNameX, FileNameY, SaveFiles.Glyphs(ShownFileName), LabelColor);
        if (_extension.Length == 0 && _directoryInput is null && _pending == Pending.None && !_message.Visible)
            s.HLine(end + 1, FileNameY + 6, 5, Colors.Yellow); // [REMAKE] Eingabemarke: Tippen geht ohne vorherigen Klick in die Zeile

        for (var i = 0; i < DriveCount; i++)
            TeamUi.DialogButton(s, Assets, DriveButton(i).X, DriveButton(i).Y, (char)('A' + i) + ":");
        var delete = DeleteButton;
        TeamUi.DialogButton(s, Assets, delete.X, delete.Y, "LÖSCHEN");
    }

    /// <summary>Verzeichnis für das Panel, vorn gekürzt, bis die Zeile vor dem rechten Rahmen endet.</summary>
    private string ShownDirectory()
    {
        if (Directory is not { } directory)
            return "-";
        var shown = SaveFiles.DisplayPath(directory, 38);
        while (shown.Length > 4 && LabelX + Assets.Mini.Measure(SaveFiles.Glyphs("VERZEICHNIS: " + shown)) > Panel.Right - 6)
            shown = SaveFiles.DisplayPath(directory, shown.Length - 1);
        return shown;
    }
}

/// <summary>Meldet die Dialoge unter „Gemischtes“ an.</summary>
internal static class SaveLoadMenuEntries
{
    [MenuEntry("Laden")]
    private static Screen Load(ScreenHost host, Screen back) => new SaveLoadScreen(host, back, SaveLoadMode.Load);

    [MenuEntry("Sichern")]
    private static Screen Save(ScreenHost host, Screen back) => new SaveLoadScreen(host, back, SaveLoadMode.Save);
}
