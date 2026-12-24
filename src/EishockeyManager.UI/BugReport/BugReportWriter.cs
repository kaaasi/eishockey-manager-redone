using System.Globalization;

namespace EishockeyManager.UI.BugReport;

/// <summary>Eine Datei des Berichts.</summary>
public sealed record BugReportFile(string Name, byte[] Data);

/// <summary>
/// [REMAKE] Legt einen Bericht als eigenen Ordner ab: <c>Fehlerberichte/JJJJ-MM-TT_HHMMSS</c> im Programmordner, sonst im Benutzerprofil neben
/// den Spielständen. Überschreibt nie und hinterlässt bei einem Fehler nichts.
/// </summary>
public sealed class BugReportWriter(params string[] parents)
{
    public const string FolderName = "Fehlerberichte";

    /// <summary>Schreibt alle Dateien und liefert den Ordner.</summary>
    /// <exception cref="IOException">Keiner der Orte ist beschreibbar.</exception>
    public string Write(DateTime time, IReadOnlyList<BugReportFile> files)
    {
        Exception? last = null;
        foreach (var parent in parents)
        {
            try
            {
                return WriteBelow(Path.Combine(parent, FolderName), time, files);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                last = e;
            }
        }
        throw new IOException(last?.Message ?? "Kein Ablageort.", last);
    }

    private static string WriteBelow(string root, DateTime time, IReadOnlyList<BugReportFile> files)
    {
        var name = time.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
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
                using var stream = new FileStream(Path.Combine(claimed, file.Name), FileMode.CreateNew, FileAccess.Write);
                stream.Write(file.Data);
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
