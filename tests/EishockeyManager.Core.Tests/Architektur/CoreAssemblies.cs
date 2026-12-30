using System.Reflection;
using EishockeyManager.Core;

namespace EishockeyManager.Tests.Support;

/// <summary>
/// Projekte des Spielkerns an einer Stelle: Jede Prüfung über den Kern (Typen, IL, Quelltext) nimmt diese Liste und nicht eine einzelne
/// Assembly, sonst sieht sie einen Teil des Kerns still nicht. Der Ordner eines Projekts unter <c>src</c> heißt wie seine Assembly.
/// Gemeinsam für Core- und UI-Tests (UI: Link-Datei wie <c>GameDataFact.cs</c>).
/// </summary>
internal static class CoreAssemblies
{
    public static IReadOnlyList<Assembly> All { get; } =
        [.. new[] { typeof(OriginalRandom), typeof(GameState), typeof(GameSession) }.Select(t => t.Assembly).Distinct()];

    public static IEnumerable<Type> Types => All.SelectMany(a => a.GetTypes());

    public static IEnumerable<Type> ExportedTypes => All.SelectMany(a => a.GetExportedTypes());

    /// <summary>Projektordner unter <c>src</c>.</summary>
    public static IReadOnlyList<string> SourceRoots { get; } =
        [.. All.Select(a => Path.Combine(RepositoryRoot(), "src", a.GetName().Name!))];

    /// <summary>Quelldateien eines Modulordners aus allen Projekten.</summary>
    public static IEnumerable<string> ModuleFiles(string module, string pattern = "*.cs") =>
        SourceRoots.Select(r => Path.Combine(r, module)).Where(Directory.Exists).SelectMany(d => Directory.EnumerateFiles(d, pattern));

    /// <summary>Alle Quelldateien, ohne Bau-Ordner.</summary>
    public static IEnumerable<string> SourceFiles() => SourceRoots.SelectMany(SourceFiles);

    public static IEnumerable<string> SourceFiles(string root) => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
        .Where(f => Path.GetRelativePath(root, f).Replace('\\', '/').Split('/')[0] is not ("bin" or "obj"));

    public static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory.FullName;
    }
}
