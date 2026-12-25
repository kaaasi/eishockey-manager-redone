using System.Text.RegularExpressions;

namespace EishockeyManager.UI.BugReport;

/// <summary>[REMAKE] Texthilfen des Fehlerberichts: Umbruch nach Pixelbreite und Entfernen persönlicher Angaben.</summary>
public static partial class BugReportText
{
    private const string Hidden = "...";

    /// <summary>
    /// Bricht nach Wörtern um; ein Zeilenvorschub beginnt immer eine neue Zeile, zu lange Wörter werden zerteilt. Leerzeichen
    /// bleiben erhalten (die Schreibmarke steht hinter dem letzten getippten Zeichen).
    /// </summary>
    public static IReadOnlyList<string> Wrap(string text, int width, Func<string, int> measure)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            var start = 0;
            var end = start;
            var lastSpace = -1;
            while (end < paragraph.Length)
            {
                if (paragraph[end] == ' ')
                    lastSpace = end;
                if (end > start && measure(paragraph[start..(end + 1)]) > width)
                {
                    var cut = lastSpace > start ? lastSpace + 1 : end;
                    lines.Add(paragraph[start..cut]);
                    start = cut;
                    lastSpace = -1;
                    end = start;
                    continue;
                }
                end++;
            }
            lines.Add(paragraph[start..]);
        }
        return lines;
    }

    /// <summary>Bricht einen Pfad nach höchstens <paramref name="width"/> Zeichen um, möglichst hinter einem Trenner.</summary>
    public static IReadOnlyList<string> WrapPath(string path, int width)
    {
        var lines = new List<string>();
        while (path.Length > width)
        {
            var cut = path.LastIndexOfAny(['/', '\\'], width - 1) + 1;
            if (cut == 0)
                cut = width;
            lines.Add(path[..cut]);
            path = path[cut..];
        }
        lines.Add(path);
        return lines;
    }

    /// <summary>Textblock für Markdown; Zäune im Text beenden ihn nicht.</summary>
    public static string Fenced(string text)
    {
        var fence = "```";
        while (text.Contains(fence, StringComparison.Ordinal))
            fence += "`";
        return $"{fence}text\n{text}\n{fence}\n";
    }

    /// <summary>
    /// Entfernt aus einer Fehlermeldung oder Aufrufliste Verzeichnisse (der Dateiname bleibt) sowie Benutzer- und Rechnernamen.
    /// Im Zweifel fällt mehr weg als nötig.
    /// </summary>
    public static string Anonymize(string text, string? user = null, string? machine = null, params string?[] directories)
    {
        // Bekannte Ordner zuerst: Der Ordner selbst ohne Trenner dahinter bliebe sonst mit seinem letzten Namen stehen.
        foreach (var directory in directories.Where(d => d is { Length: > 3 }).OrderByDescending(d => d!.Length))
            text = text.Replace(directory!.TrimEnd('/', '\\'), Hidden, StringComparison.OrdinalIgnoreCase);
        text = AbsoluteDirectory().Replace(text, Hidden + "/");
        foreach (var name in new[] { user, machine })
            if (name is { Length: > 2 })
                text = Regex.Replace(text, @"(?<!\w)" + Regex.Escape(name) + @"(?!\w)", Hidden, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return text;
    }

    /// <summary><see cref="Anonymize(string, string?, string?, string?[])"/> mit den Angaben dieses Rechners.</summary>
    public static string AnonymizeHere(string text) => Anonymize(text, Environment.UserName, Environment.MachineName,
        AppContext.BaseDirectory, Environment.CurrentDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Path.GetTempPath());

    /// <summary>
    /// Kurze Ursache eines Schreibfehlers für das Fenster: Die Meldungen des Systems nennen sie erst hinter dem langen Pfad.
    /// </summary>
    public static string WriteProblem(Exception error)
    {
        var cause = error is IOException { InnerException: { } inner } ? inner : error;
        var known = cause switch
        {
            UnauthorizedAccessException => "kein Schreibrecht",
            PathTooLongException => "Pfad zu lang",
            IOException when cause.HResult is DiskFullWindows or DiskFullUnix => "Datenträger voll",
            _ => null,
        };
        return known is null ? AnonymizeHere(cause.Message) : $"{known} ({Hidden}/{BugReportWriter.FolderName})";
    }

    /// <summary>ERROR_DISK_FULL als HRESULT bzw. ENOSPC, wie .NET sie in <see cref="Exception.HResult"/> ablegt.</summary>
    private const int DiskFullWindows = unchecked((int)0x80070070), DiskFullUnix = 28;

    /// <summary>Verzeichnisteil eines absoluten Pfads (schon gekürzt, Laufwerk, Netzwerk, <c>file:</c>, Unix, nach Anführungszeichen auch mit Leerzeichen im ersten Ordner) bis zum letzten Trenner, auch mit Leerzeichen und Apostroph.</summary>
    [GeneratedRegex(@"(?:\.\.\.[\\/]|(?<!\w)[A-Za-z]:[\\/]|\\\\|[Ff][Ii][Ll][Ee]:/{2,}(?!/|[A-Za-z]:)|(?<![\w./\\])/(?=[^\s/]+/)|(?<=['""])/(?=[^'""\r\n/]+/))(?:(?:[^'""\r\n:*?<>|]|(?<=\w)'(?=\w)|'(?=[^'""\r\n:*?<>|]*[\\/]))*[\\/])?", RegexOptions.CultureInvariant)]
    private static partial Regex AbsoluteDirectory();
}
