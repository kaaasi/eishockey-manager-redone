namespace EishockeyManager.Core.Tests.Architektur;

/// <summary>Architekturregel (AGENTS.md §4): jede Quelldatei des Kerns liegt in genau einem Modulordner.</summary>
public class ModulordnerTests
{
    private static readonly string[] Modules =
    [
        "Ablauf", "Finanzen", "Kader", "Nationalmannschaft", "Originalstand", "Saison", "Spiel", "Spielstand", "Statistik", "Transfer",
        "Wettbewerbe", "Zufall",
    ];

    [Fact]
    public void EveryCoreFile_IsInExactlyOneModuleFolder()
    {
        var files = SourceFiles();
        var placed = files.Where(f => f.Split('/') is [var folder, _] && Modules.Contains(folder)).ToList();
        Assert.Empty(files.Except(placed));
        Assert.Equal(Modules.Order(StringComparer.Ordinal), placed.Select(f => f.Split('/')[0]).Distinct().Order(StringComparer.Ordinal));
        Assert.Empty(placed.GroupBy(f => f.Split('/')[1], StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    private static List<string> SourceFiles()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        var core = Path.Combine(directory.FullName, "src", "EishockeyManager.Core");
        return Directory.EnumerateFiles(core, "*.cs", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(core, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith("bin/", StringComparison.Ordinal) && !f.StartsWith("obj/", StringComparison.Ordinal))
            .ToList();
    }
}
