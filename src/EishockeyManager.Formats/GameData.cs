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
    /// <c>gamedata</c> im aktuellen Ordner, im Programmordner und deren Elternordnern, zuletzt der gemerkte Pfad.
    /// </summary>
    public static GameData Locate(string? explicitPath = null) =>
        TryLocate(explicitPath, out var problem) ?? throw new DirectoryNotFoundException(problem);

    /// <summary>
    /// Wie <see cref="Locate"/>, wirft aber nicht: bei Misserfolg null und eine verständliche Meldung samt Hinweis
    /// auf die README in <paramref name="problem"/>. <paramref name="rememberedFile"/> = null: Standardort; die übrigen Parameter siehe <see cref="GameFolderSearch.Candidates"/>.
    /// </summary>
    public static GameData? TryLocate(string? explicitPath, out string problem, string? rememberedFile = null,
        string? environmentFolder = null, bool programFolders = true)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            if (GameFolderSearch.FindGameFolder(explicitPath) is { } given)
            {
                problem = "";
                return new GameData(given);
            }
            problem = $"Im angegebenen Ordner '{explicitPath}' fehlt das Unterverzeichnis 'kb' mit den Originaldateien. {Hint}";
            return null;
        }

        foreach (var (_, path) in GameFolderSearch.Candidates(rememberedFile, environmentFolder, programFolders))
        {
            if (GameFolderSearch.FindGameFolder(path) is { } folder)
            {
                problem = "";
                return new GameData(folder);
            }
        }

        problem = $"Kein '{FolderName}'-Ordner mit den Originaldateien gefunden. {Hint}";
        return null;
    }

    public const string Hint = "Siehe README, Abschnitt \"Originaldateien bereitstellen\".";
}
