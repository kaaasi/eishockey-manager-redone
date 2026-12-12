using System.Text.RegularExpressions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielkern, Live-Spiel, Spielstart und Import ziehen nur aus den Original-Strömen (<see cref="GameState.OriginalRandom"/>):
/// kein <c>GameRandom</c>, kein Umweg über die frühere Übergangsschnittstelle <c>GameState.Random</c> und kein eigener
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

    /// <summary>
    /// Abnahme der Spur: Core verwendet weder <see cref="System.Random"/> noch eine davon abgeleitete Klasse; jede Zugstelle zieht
    /// über <see cref="RandomSource"/> (im Spiel <see cref="OriginalRandom"/>). Geprüft über die Typen (Felder, Eigenschaften,
    /// Parameter, Rückgaben, Basisklassen); die UI prüft <see cref="CoreUndUi_ohneSystemRandom_Quelltext"/>. Vorher rot: <c>GameRandom</c>,
    /// <c>OriginalStreamRandom</c> und rund 250 Parameter vom Typ <see cref="System.Random"/>.
    /// </summary>
    [Fact]
    public void Core_ohneSystemRandom_Typen()
    {
        var offenders = typeof(GameState).Assembly.GetTypes()
            .SelectMany(UsesOfSystemRandom)
            .ToList();
        Assert.Empty(offenders);
    }

    /// <summary>
    /// Wie <see cref="Core_ohneSystemRandom_Typen"/> im Quelltext: kein <c>new Random(…)</c>, <c>System.Random</c>,
    /// <c>Random.Shared</c> oder <c>GameRandom</c> in <c>src/EishockeyManager.Core</c> und <c>src/EishockeyManager.UI</c>.
    /// Ausgenommen ist nur die Aufdeckreihenfolge der DEB-Pokal-Auslosung live (A271/A274, <c>DebCupDrawLive.cs</c>): Im Original
    /// zieht sie aus dem gemeinsamen rand-Strom, sobald der Spieler „live“ wählt (analyse/zufall-zugkarte.md Teil 4); wie die
    /// Bildschirmregel dort gilt, entscheidet der Nutzer.
    /// </summary>
    [Fact]
    public void CoreUndUi_ohneSystemRandom_Quelltext()
    {
        var root = RepositoryRoot();
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "DebCupDrawLive.cs" };
        var pattern = new Regex(@"\bGameRandom\b|\bSystem\.Random\b|\bRandom\.Shared\b|\bnew\s+Random\s*\(", RegexOptions.Compiled);
        var offenders = new[] { "EishockeyManager.Core", "EishockeyManager.UI" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(root, "src", p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !allowed.Contains(Path.GetFileName(f)))
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (File: Path.GetFileName(f), Line: i + 1, Text: line.Trim())))
            .Where(l => !l.Text.StartsWith("//", StringComparison.Ordinal) && pattern.IsMatch(l.Text))
            .Select(l => $"{l.File}:{l.Line}: {l.Text}")
            .ToList();
        Assert.Empty(offenders);
    }

    private static IEnumerable<string> UsesOfSystemRandom(Type type)
    {
        static bool IsRandom(Type t) =>
            t == typeof(System.Random) || t.IsSubclassOf(typeof(System.Random))
            || (t.HasElementType && IsRandom(t.GetElementType()!))
            || (t.IsGenericType && t.GetGenericArguments().Any(IsRandom));

        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
            | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        if (type.IsSubclassOf(typeof(System.Random)))
            yield return $"{type.FullName}: abgeleitet von System.Random";
        foreach (var field in type.GetFields(all).Where(f => IsRandom(f.FieldType)))
            yield return $"{type.FullName}.{field.Name}";
        foreach (var property in type.GetProperties(all).Where(p => IsRandom(p.PropertyType)))
            yield return $"{type.FullName}.{property.Name}";
        foreach (var method in type.GetMethods(all).Cast<System.Reflection.MethodBase>().Concat(type.GetConstructors(all)))
        {
            if (method is System.Reflection.MethodInfo info && IsRandom(info.ReturnType))
                yield return $"{type.FullName}.{method.Name}: Rückgabe";
            foreach (var parameter in method.GetParameters().Where(p => IsRandom(p.ParameterType)))
                yield return $"{type.FullName}.{method.Name}({parameter.Name})";
        }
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
