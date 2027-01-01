namespace EishockeyManager.Formats;

/// <summary>
/// Findet Dateien und Ordner der Originalkopie unabhängig von der Groß-/Kleinschreibung (DOS-Kopien: <c>EM.EXE</c>,
/// <c>KB\1.VGA</c>) und verwaltet die Suchquellen für den Spielordner: Argument, Umgebungsvariable
/// <see cref="EnvironmentVariable"/>, <c>gamedata</c> neben dem Programm und ein gemerkter Pfad im Benutzerordner.
/// [REMAKE] Das Original kennt keinen Suchpfad (DOS-Verzeichnis = aktueller Ordner); das Remake braucht ihn für Fenster
/// ohne Konsole und für Linux mit Dateisystem, das zwischen Groß- und Kleinschreibung unterscheidet.
/// </summary>
public static class GameFolderSearch
{
    /// <summary>Umgebungsvariable mit dem Pfad des Spielordners.</summary>
    public const string EnvironmentVariable = "EM_GAMEDATA";

    /// <summary>Quelle „gemerkter Pfad“ in <see cref="Candidates"/>.</summary>
    public const string RememberedSource = "gemerkter Pfad";

    /// <summary>Datei mit dem gemerkten Pfad im Benutzerordner.</summary>
    public const string RememberedFileName = "spielordner.txt";

    /// <summary>
    /// Pfad zu <paramref name="name"/> in <paramref name="directory"/>: die genaue Schreibweise, sonst der Eintrag, der sich nur in
    /// der Groß-/Kleinschreibung unterscheidet; fehlt beides, der Pfad mit dem übergebenen Namen.
    /// </summary>
    public static string Resolve(string directory, string name) =>
        FindEntry(directory, name) ?? Path.Combine(directory, name);

    /// <summary>Wie <see cref="Resolve"/>, aber null, wenn es den Eintrag (Datei oder Ordner) nicht gibt.</summary>
    public static string? FindEntry(string directory, string name)
    {
        var exact = Path.Combine(directory, name);
        if (File.Exists(exact) || Directory.Exists(exact))
            return exact;
        if (!Directory.Exists(directory))
            return null;
        try
        {
            return Directory.EnumerateFileSystemEntries(directory)
                .Where(p => string.Equals(Path.GetFileName(p), name, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.Ordinal)
                .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Ist <paramref name="folder"/> ein Spielordner (enthält <c>kb</c>, beliebige Schreibweise)?</summary>
    public static bool IsGameFolder(string? folder) =>
        !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) && FindEntry(folder, "kb") is { } kb && Directory.Exists(kb);

    /// <summary>
    /// Der Spielordner zu einer Angabe des Nutzers: der Ordner selbst oder sein Unterordner <c>gamedata</c>
    /// (auch aus <c>…\EM</c> o. Ä. gewählt), sonst null.
    /// </summary>
    public static string? FindGameFolder(string? chosen)
    {
        if (string.IsNullOrWhiteSpace(chosen))
            return null;
        string full;
        try
        {
            full = Path.GetFullPath(chosen.Trim().Trim('"'));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return null; // kein Pfad, z. B. beschädigte Merkdatei
        }
        if (IsGameFolder(full))
            return full;
        var sub = FindEntry(full, GameData.FolderName);
        return sub is not null && IsGameFolder(sub) ? sub : null;
    }

    /// <summary>
    /// Alle Kandidaten in Suchreihenfolge (ohne das Argument): Umgebungsvariable, <c>gamedata</c> im aktuellen Ordner und im
    /// Programmordner samt Elternordnern, gemerkter Pfad. <paramref name="rememberedFile"/> = null: Standarddatei.
    /// </summary>
    /// <remarks>
    /// <paramref name="environmentFolder"/> = null liest die Umgebungsvariable, "" schaltet die Quelle ab;
    /// <paramref name="programFolders"/> = false überspringt die Suche nach <c>gamedata</c> (beides für Tests, die weder
    /// Prozessumgebung noch Repo-Ordner berühren dürfen).
    /// </remarks>
    public static IEnumerable<(string Source, string Path)> Candidates(
        string? rememberedFile = null, string? environmentFolder = null, bool programFolders = true)
    {
        environmentFolder ??= Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (environmentFolder is { Length: > 0 })
            yield return ($"Umgebungsvariable {EnvironmentVariable}", environmentFolder);

        foreach (var start in programFolders ? new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory } : [])
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                yield return ($"Ordner '{GameData.FolderName}' bei {dir.FullName}", Resolve(dir.FullName, GameData.FolderName));
        }

        if (ReadRemembered(rememberedFile) is { } remembered)
            yield return (RememberedSource, remembered);
    }

    /// <summary>Üblicher Ort des gemerkten Pfads: <c>%APPDATA%</c> bzw. <c>$XDG_CONFIG_HOME</c> (sonst <c>~/.config</c>).</summary>
    public static string DefaultRememberedFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EishockeyManagerRedone", RememberedFileName);

    public static string? ReadRemembered(string? file = null)
    {
        try
        {
            var path = file ?? DefaultRememberedFile;
            return File.Exists(path) ? File.ReadLines(path).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Merkt den Pfad; Schreibfehler werden ignoriert (der Start darf daran nicht scheitern). Liefert, ob es klappte.</summary>
    public static bool Remember(string folder, string? file = null)
    {
        try
        {
            var path = file ?? DefaultRememberedFile;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, folder + Environment.NewLine);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
