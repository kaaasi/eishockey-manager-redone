using System.Globalization;
using System.Security;
using System.Text;
using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.SaveLoad;

/// <summary>Art eines Eintrags in der Dateiliste des Laden/Sichern-Dialogs.</summary>
public enum SaveEntryKind
{
    /// <summary>Verzeichnis samt „.“ und „..“ (dunkel; ein Klick wechselt hinein).</summary>
    Directory,

    /// <summary>Spielstand (<c>*.ems</c>, gelb, wählbar).</summary>
    Save,

    /// <summary>Andere Datei (grau, ohne Wirkung).</summary>
    Other,

    /// <summary>Original-Spielstand (<c>*.HOK</c>, gelb, wählbar): Laden importiert ihn, Sichern überschreibt ihn nie.</summary>
    Original,
}

/// <summary>Eintrag der Dateiliste: Dateiname (wie auf der Platte) und Art.</summary>
public sealed record SaveEntry(string FileName, SaveEntryKind Kind)
{
    /// <summary>Anzeigename wie im Original (DOS): Großbuchstaben, höchstens 12 Zeichen.</summary>
    public string DisplayName
    {
        get
        {
            var text = SaveFiles.Printable(FileName).ToUpperInvariant();
            return text.Length <= SaveFiles.MaxDisplayLength ? text : text[..SaveFiles.MaxDisplayLength];
        }
    }

    /// <summary>Dateiname ohne Endung (nur bei Spielständen sinnvoll).</summary>
    public string BaseName => Path.GetFileNameWithoutExtension(FileName).ToUpperInvariant();
}

/// <summary>
/// Dateien der Spielstände: Namensregeln, Dateiliste, sicheres Schreiben. Kennt weder Bildschirm noch Spielzustand.
/// </summary>
/// <remarks>
/// [REMAKE] Das Original (DOS) nennt Spielstände <c>*.HOK</c> mit 8.3-Namen und lässt Laufwerk und Verzeichnis
/// wählen. Hier liegen die Spielstände in einem Ordner im Benutzerprofil (siehe <see cref="SaveContext"/>), der Dialog kann ihn über die
/// Verzeichnisse der Liste und unter Windows über die Laufwerksknöpfe verlassen; Namen folgen der
/// DOS-Regel (höchstens 8 Zeichen, Großbuchstaben, Ziffern, <c>_</c> und <c>-</c>), damit sie auf allen
/// Betriebssystemen gültig sind und im Dialog wie im Original aussehen.
/// </remarks>
public static class SaveFiles
{
    /// <summary>Längster Name ohne Endung (DOS 8.3).</summary>
    public const int MaxNameLength = 8;

    /// <summary>Längste Anzeige in der Dateiliste (8.3 = 12 Zeichen).</summary>
    public const int MaxDisplayLength = 12;

    /// <summary>Dateiname des automatischen Speicherns. [ORIGINAL] em.exe DGROUP 0x5231 „autosave.hok“ (hier mit eigener Endung).</summary>
    public const string AutoSaveBaseName = "AUTOSAVE";

    private static readonly string[] Reserved =
        ["CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
         "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"];

    /// <summary>Ist das Zeichen in einem Namen erlaubt?</summary>
    public static bool IsAllowed(char c) => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-';

    /// <summary>
    /// Gültiger Name ohne Endung in Großbuchstaben oder <c>null</c>. Eine getippte Endung <c>.ems</c> wird ignoriert,
    /// Leerzeichen am Rand ebenso.
    /// </summary>
    public static string? NormalizeName(string? typed)
    {
        if (typed is null)
            return null;
        var text = typed.Trim();
        if (text.EndsWith(SaveGameExtension, StringComparison.OrdinalIgnoreCase))
            text = text[..^SaveGameExtension.Length];
        if (text.Length is 0 or > MaxNameLength || !text.All(IsAllowed))
            return null;
        text = text.ToUpperInvariant();
        return Reserved.Contains(text) ? null : text;
    }

    private static string SaveGameExtension => SaveGame.FileExtension;

    /// <summary>Dateiname auf der Platte zu einem gültigen Namen (<c>TEST1</c> → <c>TEST1.ems</c>).</summary>
    public static string FileNameOf(string baseName) => baseName + SaveGameExtension;

    /// <summary>Eintrag des angezeigten Verzeichnisses selbst.</summary>
    public const string CurrentEntry = ".";

    /// <summary>Eintrag des übergeordneten Verzeichnisses.</summary>
    public const string ParentEntry = "..";

    /// <summary>
    /// [ORIGINAL] Die DOS-Suche läuft mit Attribut 0x10 (Datei 0x5DF2F, Aufruf 0x030BA = INT 21h/4Eh): versteckte und Systemeinträge
    /// kommen nicht vor.
    /// </summary>
    private static readonly EnumerationOptions Visible = new()
    {
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        IgnoreInaccessible = false,
    };

    private static readonly SaveEntry[] Dots =
        [new(CurrentEntry, SaveEntryKind.Directory), new(ParentEntry, SaveEntryKind.Directory)];

    /// <summary>
    /// Liest die Dateiliste wie im Original: zuerst Verzeichnisse, dann Dateien; Verzeichnisse und Spielstände sind wählbar, alles andere
    /// nur zur Ansicht. „.“ und „..“ stehen immer vorn, auch in der Laufwerkswurzel ([ORIGINAL] DOSBox-Bild <c>pixel_laden</c>, <c>D:\</c>).
    /// [REMAKE] Sortiert nach Name statt in der Folge des Dateisystems. Ein fehlender oder nicht lesbarer Ordner zeigt nur „.“ und „..“.
    /// </summary>
    public static IReadOnlyList<SaveEntry> List(string directory) => TryList(directory) ?? Dots;

    /// <summary>Wie <see cref="List"/>, aber <c>null</c>, wenn der Ordner fehlt oder nicht gelesen werden kann.</summary>
    public static IReadOnlyList<SaveEntry>? TryList(string directory) =>
        TryList(directory, d => Directory.EnumerateDirectories(d, "*", Visible), d => Directory.EnumerateFiles(d, "*", Visible));

    /// <summary>Kern von <see cref="TryList(string)"/> mit austauschbarem Dateizugriff (Tests: verweigerte Rechte).</summary>
    public static IReadOnlyList<SaveEntry>? TryList(string directory, Func<string, IEnumerable<string>> directoriesOf,
        Func<string, IEnumerable<string>> filesOf)
    {
        try
        {
            var directories = directoriesOf(directory)
                .Select(p => new SaveEntry(Path.GetFileName(p), SaveEntryKind.Directory))
                .OrderBy(e => e.FileName, StringComparer.OrdinalIgnoreCase);
            var files = filesOf(directory)
                .Select(p => Path.GetFileName(p))
                .Where(n => !n.EndsWith(TempSuffix, StringComparison.OrdinalIgnoreCase))
                .Select(n => new SaveEntry(n, IsSaveFileName(n) ? SaveEntryKind.Save
                    : IsOriginalFileName(n) ? SaveEntryKind.Original : SaveEntryKind.Other))
                .OrderBy(e => e.FileName, StringComparer.OrdinalIgnoreCase);
            return [.. Dots, .. directories, .. files];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }

    /// <summary>
    /// Voller Pfad des Verzeichniseintrags <paramref name="entry"/> in <paramref name="directory"/>; <c>null</c> für „..“ in einer Wurzel
    /// (<c>/</c>, <c>C:\</c>, <c>\\Server\Freigabe</c>). Greift nicht auf die Platte zu.
    /// </summary>
    public static string? PathOfDirectory(string directory, string entry)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        return entry switch
        {
            CurrentEntry => full,
            ParentEntry => Path.GetDirectoryName(full),
            _ => Path.Combine(full, entry),
        };
    }

    /// <summary>
    /// Text für die Schriften des Spiels: Zeichen, die sich nicht zerlegen lassen (halbe Ersatzpaare wie bei Emojis, nicht belegte und private
    /// Codepunkte), werden „?“. Fremde Ordner dürfen solche Namen tragen; <see cref="Formats.GameText.Encode"/> bricht daran ab.
    /// </summary>
    internal static string Printable(string text) => string.Concat(text.Select(c => char.GetUnicodeCategory(c)
        is UnicodeCategory.Surrogate or UnicodeCategory.OtherNotAssigned or UnicodeCategory.PrivateUse ? '?' : c));

    /// <summary>
    /// Text mit dem Zeichen „\“ für die Schriften des Spiels: Es liegt auf dem Platz von „_“, weil „\“ selbst das „Ö“ trägt.
    /// [ORIGINAL] Umsetzung 0x5C → 0x5F beim Zeichnen und Messen, Datei 0x0FC04, Tabelle im Grafiksegment bei 0x06BA; Bild <c>pixel_laden</c>.
    /// </summary>
    public static string Glyphs(string text) => text.Replace('\\', '_');

    /// <summary>Hat die Datei die Endung eines Spielstands und einen gültigen Namen?</summary>
    public static bool IsSaveFileName(string fileName) =>
        fileName.EndsWith(SaveGameExtension, StringComparison.OrdinalIgnoreCase)
        && NormalizeName(fileName) is not null;

    /// <summary>
    /// Ist die Datei ein Original-Spielstand (<c>*.HOK</c>) mit gültigem Namen? der Laden-Dialog
    /// importiert ihn (<see cref="OriginalImport.TryImport"/>).
    /// </summary>
    public static bool IsOriginalFileName(string fileName) =>
        OriginalImport.IsOriginalFileName(fileName)
        && NormalizeName(fileName[..^OriginalImport.FileExtension.Length]) is not null;

    /// <summary>Pfad des Original-Spielstands zu einem Namen (<c>FILE05</c> → vorhandene <c>FILE05.HOK</c> in beliebiger Schreibweise).</summary>
    public static string OriginalPathOf(string directory, string baseName) =>
        FindFile(directory, baseName + OriginalImport.FileExtension);

    /// <summary>
    /// Pfad der Spielstanddatei zu einem Namen. Liegt schon eine Datei an, deren Name sich nur in der Schreibweise
    /// unterscheidet (<c>test1.EMS</c>), wird sie benutzt – so entstehen auf Systemen mit Groß-/Kleinschreibung
    /// keine zwei Dateien zum selben Namen.
    /// </summary>
    public static string PathOf(string directory, string baseName) =>
        FindFile(directory, FileNameOf(baseName));

    /// <summary>
    /// Pfad der Datei <paramref name="wanted"/>: zuerst in genau dieser Schreibweise, sonst eine vorhandene in anderer. Auf Systemen mit
    /// Groß-/Kleinschreibung können <c>NAME.HOK</c> und <c>name.hok</c> nebeneinander liegen.
    /// </summary>
    public static string FindFile(string directory, string wanted)
    {
        string? found = null;
        if (Directory.Exists(directory))
        {
            try
            {
                foreach (var path in Directory.EnumerateFiles(directory))
                {
                    if (Path.GetFileName(path) == wanted)
                        return path;
                    if (string.Equals(Path.GetFileName(path), wanted, StringComparison.OrdinalIgnoreCase))
                        found ??= path;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
        return found ?? Path.Combine(directory, wanted);
    }

    /// <summary>
    /// Pfad einer ausgewählten Datei: genau <paramref name="fileName"/>, auch wenn es sie nicht mehr gibt, nie eine andere, deren Name sich nur in der
    /// Schreibweise unterscheidet. Auf Systemen ohne Groß-/Kleinschreibung ist das dieselbe Datei; dort gilt die Schreibweise der Platte.
    /// </summary>
    public static string PathOfSelected(string directory, string fileName)
    {
        var exact = Path.Combine(directory, fileName);
        return File.Exists(exact) ? FindFile(directory, fileName) : exact;
    }

    /// <summary>Endung der Zwischendatei beim Schreiben.</summary>
    public const string TempSuffix = ".tmp";

    /// <summary>
    /// Schreibt die Datei ganz oder gar nicht: erst in eine Zwischendatei, dann an den Zielnamen verschieben. Bricht
    /// das Schreiben ab, bleibt eine vorhandene Datei unverändert und die Zwischendatei wird entfernt. Der Zwischenname ist frei erfunden
    /// und wird neu angelegt: Eine fremde Datei oder ein Link, der zufällig auf <see cref="TempSuffix"/> endet, bleibt unberührt.
    /// </summary>
    /// <param name="path">Ziel.</param>
    /// <param name="data">Inhalt.</param>
    /// <param name="createDirectory">Fehlenden Ordner anlegen; nur für den eigenen Spielstandordner, der erst beim ersten Sichern entsteht.</param>
    /// <exception cref="IOException">Schreiben nicht möglich.</exception>
    public static void WriteAtomic(string path, byte[] data, bool createDirectory = true) =>
        WriteAtomic(path, $"{path}.{Guid.NewGuid():N}{TempSuffix}", data, createDirectory, (stream, bytes) => stream.Write(bytes));

    /// <summary>Kern von <see cref="WriteAtomic(string, byte[], bool)"/> mit festem Zwischennamen und austauschbarem Schreiben (Tests).</summary>
    public static void WriteAtomic(string path, string temp, byte[] data, bool createDirectory, Action<Stream, byte[]> write)
    {
        var created = false;
        try
        {
            // Anlegen des Ordners gehört in die Übersetzung: fehlendes Schreibrecht ist ein Dateizugriffsfehler.
            var directory = Path.GetDirectoryName(path);
            if (createDirectory && !string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                created = true;
                write(stream, data);
            }
            // [REMAKE] Meldet das System ein Teilschreiben auf einem vollen Datenträger als Erfolg (Wine), zählt die Länge.
            if (new FileInfo(temp).Length != data.Length)
                throw new IOException("Die Datei wurde nicht vollständig geschrieben.");
            File.Move(temp, path, overwrite: true);
            created = false;
        }
        catch (Exception e) when (e is UnauthorizedAccessException)
        {
            throw new IOException(e.Message, e);
        }
        finally
        {
            if (created)
            {
                try { File.Delete(temp); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>
    /// Verzeichnis für die Anzeige mit „\“ wie unter DOS (auch wo die Plattform „/“ benutzt). [REMAKE] Zu lange Pfade sind vorn gekürzt; das
    /// Original schneidet hinten ab (Datei 0x5E8B0), kennt aber nur Pfade bis 64 Zeichen.
    /// </summary>
    public static string DisplayPath(string directory, int maxChars)
    {
        var text = Printable(directory).Replace('/', '\\');
        if (text.Length <= maxChars)
            return text;
        var sb = new StringBuilder("...");
        sb.Append(text.AsSpan(text.Length - (maxChars - 3)));
        return sb.ToString();
    }
}
