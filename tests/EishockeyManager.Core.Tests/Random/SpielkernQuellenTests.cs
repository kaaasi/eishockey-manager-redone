using System.Text.RegularExpressions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielkern, Live-Spiel, Spielstart und Import ziehen nur aus den Original-Strömen (<see cref="GameState.OriginalRandom"/>):
/// kein <see cref="GameRandom"/>, kein Umweg über die Übergangsschnittstelle <see cref="GameState.Random"/> und kein eigener
/// <see cref="System.Random"/>. Vorher rot: <c>NewGame.Create</c> und der Import legten <c>new GameRandom(seed)</c> an, die
/// Spielrechnung bog <c>game.Random</c> erst über <c>MatchRandom</c> auf die Original-Ströme um.
/// </summary>
public class SpielkernQuellenTests
{
    private static readonly Regex Forbidden = new(
        @"\bGameRandom\b|\bMatchRandom\b|\bgame\.Random\b|\bnew\s+(System\.)?Random\s*\(", RegexOptions.Compiled);

    [Fact]
    public void Spielkern_LiveSpiel_Spielstart_Import_ohneEigeneQuellen()
    {
        var root = RepositoryRoot();
        var core = Path.Combine(root, "src", "EishockeyManager.Core");
        var files = Directory.EnumerateFiles(core, "MatchEngine*.cs")
            .Concat(new[] { "LiveClock.cs", "NewGame.cs", "OriginalImport.cs" }.Select(f => Path.Combine(core, f)))
            .Concat(new[] { "LiveMatchScreen.cs", "LiveReporter.cs" }.Select(f =>
                Path.Combine(root, "src", "EishockeyManager.UI", "Screens", "Live", f)))
            .ToList();
        Assert.True(files.Count > 6, "MatchEngine*.cs nicht gefunden");
        var offenders = files
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (File: Path.GetFileName(f), Line: i + 1, Text: line.Trim())))
            .Where(l => !l.Text.StartsWith("//", StringComparison.Ordinal) && Forbidden.IsMatch(l.Text))
            .Select(l => $"{l.File}:{l.Line}: {l.Text}")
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
