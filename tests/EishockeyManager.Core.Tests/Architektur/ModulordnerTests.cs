using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Architektur;

/// <summary>Architekturregel (AGENTS.md §4): jede Quelldatei des Kerns liegt in genau einem Modulordner, in jedem seiner Projekte.</summary>
public class ModulordnerTests
{
    private static readonly string[] Modules =
    [
        "Ablauf", "Finanzen", "Kader", "Nationalmannschaft", "Originalstand", "Saison", "Spiel", "Spielstand", "Statistik", "Transfer",
        "Wettbewerbe", "Zufall",
    ];

    /// <summary>Projekte unter <c>src</c>, die nicht zum Spielkern gehören.</summary>
    private static readonly string[] OtherProjects =
    [
        "EishockeyManager.Audio", "EishockeyManager.Desktop", "EishockeyManager.Formats", "EishockeyManager.Tools", "EishockeyManager.UI",
        "EishockeyManager.Viewer",
    ];

    /// <summary>Ein Dateiname darf in mehreren Projekten vorkommen, dann aber nur im selben Modul (etwa ein Typ und der Rest seiner Datei).</summary>
    [Fact]
    public void EveryCoreFile_IsInExactlyOneModuleFolder()
    {
        var files = CoreAssemblies.SourceRoots
            .SelectMany(root => CoreAssemblies.SourceFiles(root).Select(f => (Root: root, Parts: Path.GetRelativePath(root, f).Replace('\\', '/').Split('/')))).ToList();
        Assert.Empty(files.Where(f => f.Parts.Length != 2 || !Modules.Contains(f.Parts[0])).Select(f => $"{Path.GetFileName(f.Root)}/{string.Join('/', f.Parts)}"));
        Assert.Equal(Modules.Order(StringComparer.Ordinal), files.Select(f => f.Parts[0]).Distinct().Order(StringComparer.Ordinal));
        Assert.Empty(files.GroupBy(f => f.Parts[1], StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(f => f.Parts[0]).Distinct().Count() > 1 || g.Select(f => f.Root).Distinct().Count() < g.Count()).Select(g => g.Key));
    }

    /// <summary>Ein neues Projekt gehört in <see cref="CoreAssemblies"/> oder ausdrücklich nicht zum Kern; sonst sähe es keine Prüfung.</summary>
    [Fact]
    public void EveryProject_IsCoreOrNamedAsOther()
    {
        var projects = Directory.EnumerateFiles(Path.Combine(CoreAssemblies.RepositoryRoot(), "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(f => Path.GetFileNameWithoutExtension(f)!);
        Assert.Equal(CoreAssemblies.All.Select(a => a.GetName().Name!).Concat(OtherProjects).Order(StringComparer.Ordinal), projects.Order(StringComparer.Ordinal));
    }
}
