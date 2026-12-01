namespace EishockeyManager.Core.Tests;

/// <summary>Architekturregel (AGENTS.md §4): echte Buchungen laufen nur über <c>GameState.Book</c> (#1136).</summary>
public class BookRouteTests
{
    /// <summary>
    /// Nur <c>GameState.Book</c> darf ins Finanzbuch schreiben; vorher umging <c>SellStock</c> die Regel mit
    /// <c>Finance(manager).Book.Add</c> (R1131 FIN-01).
    /// </summary>
    [Fact]
    public void FinanceBook_IsOnlyWrittenThroughGameStateBook()
    {
        var core = Path.Combine(RepositoryRoot(), "src", "EishockeyManager.Core");
        var offenders = Directory.EnumerateFiles(core, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith("GameState.Manager.cs", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains(".Book.Add(", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(offenders);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory.FullName;
    }
}
