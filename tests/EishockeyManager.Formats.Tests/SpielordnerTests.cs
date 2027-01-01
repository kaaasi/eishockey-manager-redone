using EishockeyManager.Formats;

namespace EishockeyManager.Formats.Tests;

/// <summary>
/// Dateinamen unabhängig von der Schreibweise und die Suchquellen für den Spielordner.
/// Synthetische Ordner (temporär, leere Dateien, keine Originalinhalte).
/// </summary>
public sealed class SpielordnerTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "em-spielordner-" + Guid.NewGuid().ToString("N"));
    private readonly bool _caseSensitive;

    public SpielordnerTests()
    {
        Directory.CreateDirectory(_temp);
        // Windows und macOS unterscheiden Groß- und Kleinschreibung meist nicht: dort findet schon der Name in der
        // angefragten Schreibweise die Datei, und GameData gibt ihn so zurück.
        _caseSensitive = !Directory.Exists(_temp.ToUpperInvariant());
    }

    /// <summary>Gleicher Pfad; ohne Unterscheidung der Schreibweise im Dateisystem genügt dieselbe Datei in anderer Schreibweise.</summary>
    private void AssertPath(string expected, string actual)
    {
        Assert.Equal(expected, actual, ignoreCase: !_caseSensitive);
        Assert.True(File.Exists(actual) || Directory.Exists(actual), $"{actual} fehlt");
    }

    public void Dispose() => Directory.Delete(_temp, true);

    private string Folder(string name, string kb, string tore, string exe)
    {
        var root = Path.Combine(_temp, name);
        Directory.CreateDirectory(Path.Combine(root, kb));
        Directory.CreateDirectory(Path.Combine(root, tore));
        File.WriteAllBytes(Path.Combine(root, exe), []);
        return root;
    }

    /// <summary>DOS-Kopie in Großschreibung (<c>EM.EXE</c>, <c>KB\1.VGA</c>): Regressionstest, vorher „fehlt Unterverzeichnis kb“.</summary>
    [Fact]
    public void UppercaseDosCopyIsFound()
    {
        var root = Folder("DOS", "KB", "TORE", "EM.EXE");
        File.WriteAllBytes(Path.Combine(root, "KB", "21.VGA"), [1]);
        File.WriteAllBytes(Path.Combine(root, "KB", "7.vga"), [1]);
        File.WriteAllBytes(Path.Combine(root, "TORE", "ANZAHL"), [1]);

        var game = new GameData(root);

        AssertPath(Path.Combine(root, "KB"), game.GraphicsDirectory);
        AssertPath(Path.Combine(root, "KB", "21.VGA"), game.GraphicsPath(21));
        AssertPath(Path.Combine(root, "KB", "7.vga"), game.GraphicsPath(7));
        AssertPath(Path.Combine(root, "EM.EXE"), game.FilePath("em.exe"));
        AssertPath(Path.Combine(root, "TORE", "ANZAHL"), game.GoalScenePath("anzahl"));
        Assert.Equal([7, 21], game.GraphicsNumbers());
    }

    [Fact]
    public void MissingFileKeepsRequestedName()
    {
        var root = Folder("klein", "kb", "tore", "em.exe");
        var game = new GameData(root);
        Assert.Equal(Path.Combine(root, "kb", "99.vga"), game.GraphicsPath(99));
        Assert.Equal(Path.Combine(root, "infofile"), game.FilePath("infofile"));
    }

    [Fact]
    public void ExactSpellingWinsOverOtherCase()
    {
        var root = Folder("beides", "kb", "tore", "em.exe");
        File.WriteAllBytes(Path.Combine(root, "kb", "1.vga"), [1]);
        File.WriteAllBytes(Path.Combine(root, "kb", "1.VGA"), [2]);
        Assert.Equal(Path.Combine(root, "kb", "1.vga"), new GameData(root).GraphicsPath(1));
    }

    [Fact]
    public void FolderWithoutKbIsRejected()
    {
        var leer = Path.Combine(_temp, "leer");
        Directory.CreateDirectory(leer);
        Assert.Throws<DirectoryNotFoundException>(() => new GameData(leer));
        Assert.False(GameFolderSearch.IsGameFolder(leer));
        Assert.Null(GameFolderSearch.FindGameFolder(leer));
    }

    [Fact]
    public void ChosenParentFolderFindsGamedataBelow()
    {
        var parent = Path.Combine(_temp, "eltern");
        Folder(Path.Combine("eltern", "GAMEDATA"), "KB", "TORE", "EM.EXE");
        AssertPath(Path.Combine(parent, "GAMEDATA"), GameFolderSearch.FindGameFolder(parent)!);
    }

    [Fact]
    public void EnvironmentFolderIsUsedWhenNoArgument()
    {
        var root = Folder("env", "kb", "tore", "em.exe");
        var game = GameData.TryLocate(null, out var problem, Path.Combine(_temp, "nix.txt"), root, programFolders: false, check: _ => null);
        Assert.NotNull(game);
        Assert.Equal(Path.GetFullPath(root), game!.RootDirectory);
        Assert.Equal("", problem);
    }

    [Fact]
    public void ArgumentBeatsEnvironmentAndRememberedPath()
    {
        var arg = Folder("arg", "kb", "tore", "em.exe");
        var env = Folder("env2", "kb", "tore", "em.exe");
        var file = Path.Combine(_temp, "gemerkt.txt");
        GameFolderSearch.Remember(Folder("rem", "kb", "tore", "em.exe"), file);
        var game = GameData.TryLocate(arg, out _, file, env, programFolders: false, check: _ => null);
        Assert.Equal(Path.GetFullPath(arg), game!.RootDirectory);
    }

    [Fact]
    public void RememberedPathIsUsedLastAndRoundTrips()
    {
        var root = Folder("gemerkt", "KB", "TORE", "EM.EXE");
        var file = Path.Combine(_temp, "cfg", "unter", "spielordner.txt");
        Assert.True(GameFolderSearch.Remember(root, file));
        Assert.Equal(root, GameFolderSearch.ReadRemembered(file));

        var game = GameData.TryLocate(null, out _, file, "", programFolders: false, check: _ => null);
        Assert.Equal(root, game!.RootDirectory);
    }

    [Fact]
    public void StaleRememberedPathGivesMessageNotException()
    {
        var file = Path.Combine(_temp, "alt.txt");
        GameFolderSearch.Remember(Path.Combine(_temp, "geloescht"), file);
        var game = GameData.TryLocate(null, out var problem, file, "", programFolders: false);
        Assert.Null(game);
        Assert.Contains("INSTALLATION.txt", problem);
    }

    [Fact]
    public void BadArgumentGivesMessageWithPath()
    {
        var leer = Path.Combine(_temp, "leer2");
        Directory.CreateDirectory(leer);
        Assert.Null(GameData.TryLocate(leer, out var problem, programFolders: false));
        Assert.Contains(leer, problem);
        Assert.Throws<DirectoryNotFoundException>(() => GameData.Locate(leer));
    }

    [Fact]
    public void RememberFailureIsReportedNotThrown()
    {
        var blocker = Path.Combine(_temp, "datei");
        File.WriteAllText(blocker, "x");
        Assert.False(GameFolderSearch.Remember("irgendwo", Path.Combine(blocker, "unter", "x.txt")));
    }
}
