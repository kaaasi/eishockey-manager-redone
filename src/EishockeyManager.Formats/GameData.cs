namespace EishockeyManager.Formats;

/// <summary>
/// Zugriff auf die Originaldateien der DOS-Version. Die Dateien liegen nicht im Repo,
/// sondern werden vom Nutzer bereitgestellt (Standard: Ordner "gamedata" im Repo-Stamm).
/// </summary>
public sealed class GameData
{
    public const string FolderName = "gamedata";

    public GameData(string rootDirectory)
    {
        RootDirectory = rootDirectory;
        GraphicsDirectory = GameFolderSearch.Resolve(rootDirectory, "kb");
        GoalScenesDirectory = GameFolderSearch.Resolve(rootDirectory, "tore");
        if (!Directory.Exists(GraphicsDirectory))
            throw new DirectoryNotFoundException(
                $"Im Ordner '{rootDirectory}' fehlt das Unterverzeichnis 'kb'. " +
                "Bitte die Dateien der DOS-Version dorthin kopieren.");
    }

    public string RootDirectory { get; }

    /// <summary>Ordner <c>kb</c> (Schreibweise der Kopie, z. B. <c>KB</c>).</summary>
    public string GraphicsDirectory { get; }

    /// <summary>Ordner <c>tore</c>; kann fehlen (Torszenen sind optional).</summary>
    public string GoalScenesDirectory { get; }

    /// <summary>Datei im Spielordner, unabhängig von der Schreibweise (<c>em.exe</c> = <c>EM.EXE</c>).</summary>
    public string FilePath(string name) => GameFolderSearch.Resolve(RootDirectory, name);

    /// <summary>Datei im Ordner <c>tore</c>, unabhängig von der Schreibweise.</summary>
    public string GoalScenePath(string name) => GameFolderSearch.Resolve(GoalScenesDirectory, name);

    /// <summary>Standardpalette des Spiels (kb\21.vga, 8-Bit-Werte).</summary>
    public Palette LoadDefaultPalette()
    {
        var path = GraphicsPath(21);
        return File.Exists(path) ? Palette.Load(path) : Palette.Grayscale();
    }

    public string GraphicsPath(int number) => GameFolderSearch.Resolve(GraphicsDirectory, $"{number}.vga");

    /// <summary>Nummern aller .vga-Dateien, aufsteigend sortiert.</summary>
    public IReadOnlyList<int> GraphicsNumbers() =>
        Directory.EnumerateFiles(GraphicsDirectory)
            .Where(p => string.Equals(Path.GetExtension(p), ".vga", StringComparison.OrdinalIgnoreCase))
            .Select(p => int.TryParse(Path.GetFileNameWithoutExtension(p), out var n) ? n : -1)
            .Where(n => n >= 0)
            .Order()
            .ToList();

    /// <summary>
    /// Sucht den Spielordner: zuerst das übergebene Argument, dann <see cref="GameFolderSearch.EnvironmentVariable"/>,
    /// <c>gamedata</c> im aktuellen Ordner, im Programmordner und deren Elternordnern, zuletzt der gemerkte Pfad. Ohne Prüfung auf
    /// Vollständigkeit: Die Werkzeuge untersuchen auch einzelne Dateien.
    /// </summary>
    public static GameData Locate(string? explicitPath = null) =>
        TryLocate(explicitPath, out var problem, check: _ => null) ?? throw new DirectoryNotFoundException(problem);

    /// <summary>
    /// Wie <see cref="Locate"/>, wirft aber nicht: bei Misserfolg null und eine verständliche Meldung samt Hinweis
    /// auf <see cref="HelpFileName"/> in <paramref name="problem"/>. <paramref name="rememberedFile"/> = null: Standardort; die übrigen Parameter siehe <see cref="GameFolderSearch.Candidates"/>.
    /// <paramref name="check"/> nennt den Mangel eines gefundenen Ordners oder null (Vorgabe: <see cref="GameFolderCheck.Problem"/>): Ein Ordner mit
    /// Mangel wird übergangen; taugt auch kein anderer, nennt die Meldung den ersten Mangel.
    /// </summary>
    public static GameData? TryLocate(string? explicitPath, out string problem, string? rememberedFile = null,
        string? environmentFolder = null, bool programFolders = true, Func<string, string?>? check = null)
    {
        check ??= GameFolderCheck.Problem;
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            if (GameFolderSearch.FindGameFolder(explicitPath) is { } given)
            {
                problem = check(given) is { } defect ? $"{defect} {Hint}" : "";
                return problem.Length == 0 ? new GameData(given) : null;
            }
            problem = $"Im angegebenen Ordner '{explicitPath}' fehlt das Unterverzeichnis 'kb' mit den Originaldateien. {Hint}";
            return null;
        }

        string? first = null;
        foreach (var (source, path) in GameFolderSearch.Candidates(rememberedFile, environmentFolder, programFolders))
        {
            if (GameFolderSearch.FindGameFolder(path) is { } folder)
            {
                if (check(folder) is { } defect)
                {
                    first ??= defect;
                    continue;
                }
                problem = "";
                return new GameData(folder);
            }
            if (Directory.Exists(path))
                first ??= $"Das Unterverzeichnis 'kb' mit den Originaldateien fehlt im Ordner '{path}'.";
            else if (source == GameFolderSearch.RememberedSource)
                first ??= $"Der zuletzt benutzte Ordner ist nicht mehr da: '{path}'.";
        }

        problem = first is not null ? $"{first} {Hint}" : $"Kein '{FolderName}'-Ordner mit den Originaldateien gefunden. {Hint}";
        return null;
    }

    /// <summary>Anleitung, die neben dem Programm liegt (Projekt EishockeyManager.Desktop); die README des Repos liegt dem Paket nicht bei.</summary>
    public const string HelpFileName = "INSTALLATION.txt";

    public const string Hint = $"Siehe {HelpFileName} neben dem Programm.";
}
