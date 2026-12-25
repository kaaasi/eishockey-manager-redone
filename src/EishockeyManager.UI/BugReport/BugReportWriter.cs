using System.Globalization;

namespace EishockeyManager.UI.BugReport;

/// <summary>Eine Datei des Berichts.</summary>
public sealed record BugReportFile(string Name, byte[] Data);

/// <summary>
/// [REMAKE] Legt einen Bericht als eigenen Ordner ab: <c>Fehlerberichte/JJJJ-MM-TT_HHMMSS_Name</c> im Programmordner, sonst im Benutzerprofil
/// neben den Spielständen. Überschreibt nie und hinterlässt bei einem Fehler nichts.
/// </summary>
public sealed class BugReportWriter(params string[] parents)
{
    public const string FolderName = "Fehlerberichte";

    /// <summary>Legt eine neue Datei an und belegt dafür die genannte Zahl an Bytes; für Tests austauschbar.</summary>
    public Func<string, long, Stream> Create { get; init; } = CreateFile;

    /// <summary>
    /// Neue Datei ohne Puffer: Mit Puffer versuchte das Schließen auf einem vollen Datenträger erneut zu schreiben und scheiterte noch einmal.
    /// Lässt sich <paramref name="reserve"/> nicht belegen, wirft das System und die Datei entsteht nicht.
    /// </summary>
    public static Stream CreateFile(string path, long reserve) => new FileStream(path,
        new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, BufferSize = 0, PreallocationSize = reserve });

    /// <summary>Schreibt alle Dateien und liefert den Ordner.</summary>
    /// <param name="reserve">
    /// Bytes, die danach noch frei sein sollen, weil weitere Dateien folgen (<see cref="Add"/>): Orte mit weniger Platz kommen nur dran, wenn
    /// kein anderer genug hat.
    /// </param>
    /// <param name="suffix">Name hinter dem Zeitstempel (<see cref="BugReportScreens.FolderPart"/>); leer: nur der Zeitstempel.</param>
    /// <exception cref="IOException">Keiner der Orte ist beschreibbar.</exception>
    public string Write(DateTime time, IReadOnlyList<BugReportFile> files, long reserve = 0, string suffix = "")
    {
        var name = time.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + (suffix.Length > 0 ? "_" + suffix : "");
        Exception? last = null;
        foreach (var space in reserve > 0 ? new[] { reserve, 0 } : [0])
        {
            foreach (var parent in parents)
            {
                try
                {
                    return WriteBelow(Path.Combine(parent, FolderName), name, files, space);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    last = e;
                }
            }
        }
        throw new IOException(last?.Message ?? "Kein Ablageort.", last);
    }

    /// <summary>Legt eine weitere Datei in einen Bericht; bei einem Fehler bleibt kein Rest von ihr.</summary>
    public void Add(string directory, BugReportFile file) => WriteNew(Path.Combine(directory, file.Name), file.Data);

    /// <summary>Ersetzt eine Datei des Berichts; bei einem Fehler bleibt die alte erhalten.</summary>
    public void Replace(string directory, BugReportFile file)
    {
        var path = Path.Combine(directory, file.Name);
        WriteNew(path + ".neu", file.Data);
        File.Move(path + ".neu", path, overwrite: true);
    }

    private void WriteNew(string path, byte[] data)
    {
        var stream = Create(path, 0);
        try
        {
            using (stream)
                stream.Write(data);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    private string WriteBelow(string root, string name, IReadOnlyList<BugReportFile> files, long reserve)
    {
        var rootIsNew = !Directory.Exists(root);
        Directory.CreateDirectory(root);
        string? claimed = null;
        try
        {
            for (var n = 1; claimed is null; n++)
            {
                var candidate = Path.Combine(root, n == 1 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}_{n}"));
                if (Directory.Exists(candidate) || File.Exists(candidate))
                    continue;
                Directory.CreateDirectory(candidate);
                claimed = candidate;
            }
            foreach (var file in files)
            {
                using var stream = Create(Path.Combine(claimed, file.Name), 0);
                stream.Write(file.Data);
            }
            if (reserve > 0)
            {
                var placeholder = Path.Combine(claimed, "platz");
                Create(placeholder, reserve).Dispose();
                File.Delete(placeholder);
            }
            return claimed;
        }
        catch
        {
            Remove(claimed, recursive: true);
            if (rootIsNew)
                Remove(root, recursive: false);
            throw;
        }
    }

    private static void Remove(string? directory, bool recursive)
    {
        try
        {
            if (directory is not null)
                Directory.Delete(directory, recursive);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // der eigentliche Fehler wird gemeldet
        }
    }
}
