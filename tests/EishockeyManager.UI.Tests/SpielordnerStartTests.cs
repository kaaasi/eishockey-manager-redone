using System.Diagnostics;
using EishockeyManager.Audio;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;

namespace EishockeyManager.UI.Tests;

/// <summary>Prüfung des Spielordners beim Start (<see cref="GameFolderCheck"/>) für jede Quelle: Argument, Variable, gemerkter Pfad.</summary>
public sealed class SpielordnerStartTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "em-start-" + Guid.NewGuid().ToString("N"));
    private string Remembered => Path.Combine(_temp, "gemerkt.txt");

    public SpielordnerStartTests() => Directory.CreateDirectory(_temp);

    public void Dispose() => Directory.Delete(_temp, true);

    private string Folder(string name, string kb = "kb") => SyntheticGameFolder.Create(Path.Combine(_temp, name), kb);

    private string Broken(string name)
    {
        var folder = Folder(name);
        File.Delete(Path.Combine(folder, "kb", "197.vga"));
        return folder;
    }

    private GameData? Start(string? argument, out string problem, string environment = "") =>
        GameData.TryLocate(argument, out problem, Remembered, environment, programFolders: false);

    [Theory]
    [InlineData("argument")]
    [InlineData("umgebung")]
    [InlineData("gemerkt")]
    public void IncompleteFolder_GivesMessageWithFileName(string source)
    {
        var folder = Broken("kaputt");
        if (source == "gemerkt")
            GameFolderSearch.Remember(folder, Remembered);
        Assert.Null(Start(source == "argument" ? folder : null, out var problem, source == "umgebung" ? folder : ""));
        Assert.Contains("kb\\197.vga", problem);
        Assert.Contains(folder, problem);
        Assert.Contains("INSTALLATION.txt", problem);
    }

    /// <summary>Die Prüfung gilt ohne weitere Angabe: Das Desktop-Programm übergibt nur das Startargument und kann sie nicht vergessen.</summary>
    [Fact]
    public void StartChecksFolderByDefault()
    {
        var folder = Broken("standard");
        Assert.Null(GameData.TryLocate(folder, out var problem));
        Assert.Contains("kb\\197.vga", problem);
        GameFolderSearch.Remember(folder, Remembered);
        Assert.Null(GameData.TryLocate(null, out problem, Remembered, "", programFolders: false));
        Assert.Contains("kb\\197.vga", problem);
    }

    /// <summary>Startargument ohne em.exe bzw. ohne kb: deutsche Meldung mit dem Namen, kein Text des Systems („Could not find file“).</summary>
    [Theory]
    [InlineData("em.exe")]
    [InlineData("kb")]
    public void ArgumentWithoutExeOrKb_GivesGermanMessage(string missing)
    {
        var folder = Folder("ohne");
        if (missing == "kb")
            Directory.Delete(Path.Combine(folder, "kb"), true);
        else
            File.Delete(Path.Combine(folder, "em.exe"));
        Assert.Null(Start(folder, out var problem));
        Assert.Contains(missing, problem);
        Assert.Matches("fehlt", problem);
        Assert.DoesNotContain("Could not", problem);
    }

    [Theory]
    [InlineData("weg", "nicht mehr da")]
    [InlineData("leer", "'kb'")]
    public void RememberedFolderGoneOrEmpty_IsNamed(string state, string expected)
    {
        var folder = Path.Combine(_temp, state);
        if (state == "leer")
            Directory.CreateDirectory(folder);
        GameFolderSearch.Remember(folder, Remembered);
        Assert.Null(Start(null, out var problem));
        Assert.Contains(expected, problem);
        Assert.Contains(folder, problem);
    }

    /// <summary>Eine beschädigte Merkdatei (kein gültiger Pfad) verhindert den Start nicht.</summary>
    [Fact]
    public void RememberedGarbage_GivesMessage()
    {
        File.WriteAllText(Remembered, "\0\0\0");
        Assert.Null(Start(null, out var problem));
        Assert.Contains("INSTALLATION.txt", problem);
    }

    /// <summary>Ein unvollständiger Ordner in einer früheren Quelle verdeckt den vollständigen gemerkten nicht.</summary>
    [Fact]
    public void IncompleteFolder_DoesNotHideCompleteRememberedOne()
    {
        var good = Folder("gut");
        GameFolderSearch.Remember(good, Remembered);
        Assert.Equal(good, Start(null, out var problem, Broken("kaputt"))?.RootDirectory);
        Assert.Equal("", problem);
    }

    [Theory]
    [InlineData("kb")]
    [InlineData("KB")]
    public void CompleteFolder_IsAcceptedInAnySpelling(string kb)
    {
        var folder = Folder("voll", kb);
        Assert.True(GameFolderCheck.Inspect(folder).IsComplete);
        Assert.Equal(folder, Start(folder, out _)?.RootDirectory);
    }

    /// <summary>em.exe: an jeder Länge unter der Länge laut Dateikopf beschädigt, mit angehängten Bytes zulässig.</summary>
    [Fact]
    public void CutExe_IsDamaged_LongerExeIsFine()
    {
        var folder = Folder("exe");
        var exe = SyntheticGameFolder.Exe();
        foreach (var length in new[] { 0, 1, 0x1F, 30_000, SyntheticGameFolder.ImageLength - 1, exe.Length - 1 })
        {
            File.WriteAllBytes(Path.Combine(folder, "em.exe"), exe[..length]);
            Assert.Equal(["em.exe"], GameFolderCheck.Inspect(folder).Damaged);
        }
        File.WriteAllBytes(Path.Combine(folder, "em.exe"), [.. exe, 0x1A, 0x1A]);
        Assert.True(GameFolderCheck.Inspect(folder).IsComplete);
    }

    /// <summary>Verzichtbares darf fehlen, aber nicht beschädigt sein: Die Lader brächen damit den Start ab.</summary>
    [Theory]
    [InlineData("21.vga")]
    [InlineData("237.vga")]
    [InlineData("248.vga")]
    public void OptionalFile_MayBeMissingButNotEmpty(string name)
    {
        var folder = Folder("verzichtbar");
        Assert.True(GameFolderCheck.Inspect(folder).IsComplete);
        File.WriteAllBytes(Path.Combine(folder, "kb", name), []);
        Assert.Equal(["kb\\" + name], GameFolderCheck.Inspect(folder).Damaged);
    }

    /// <summary>Ohne Ordner <c>tore</c> läuft das Spiel ohne Torszenen; ein angefangener Ordner stürzte im Live-Spiel ab.</summary>
    [Fact]
    public void SceneFolder_IsOptionalButMustBeComplete()
    {
        var folder = Folder("szenen");
        Directory.CreateDirectory(Path.Combine(folder, "TORE"));
        var missing = GameFolderCheck.Inspect(folder).Missing;
        Assert.Contains("tore\\2.ht", missing);
        Assert.Contains("kb\\231.vga", missing);
        Assert.Equal(GameFolderCheck.Scenes.Count + 12, missing.Count);
    }

    /// <summary>Die Szenennamen der Prüfung sind genau die, die der Spielkern bildet (<see cref="GoalSceneSelection"/>).</summary>
    [Fact]
    public void SceneNames_MatchSelection()
    {
        var chosen = new HashSet<string>();
        var random = OriginalRandom.FromState(1);
        var counts = GoalSceneSelection.OriginalCounts;
        for (var i = 0; i < 20_000; i++)
            chosen.Add(GoalSceneSelection.Choose(goal: (i & 1) != 0, penalty: (i & 2) != 0, side: i >> 2 & 1, sixSkaters: (i & 8) != 0, counts, random).FileName);
        Assert.Equal(GameFolderCheck.Scenes.Order(), chosen.Order());
        Assert.Equal(GameFolderCheck.SceneMaps.Order(), Enumerable.Range(0, 5).Select(GoalSceneRink.MapGraphic).Order());
        Assert.Equal(GameFolderCheck.Sounds, SoundEffects.All.Select(e => e.FileNumber()));
        Assert.Equal(SoundBank.MusicFileNumber, GameFolderCheck.MusicGraphic);
    }

    /// <summary>Längste Meldung einer Wahl: endet über den Knöpfen und besteht aus Zeichen der Schrift.</summary>
    [Fact]
    public void LongestMessage_StaysAboveButtons()
    {
        var folder = Folder("ein-sehr-langer-ordnername-fuer-die-kuerzung-der-meldung");
        foreach (var number in Enumerable.Range(100, 40))
            File.Delete(Path.Combine(folder, "kb", number + ".vga"));
        foreach (var number in Enumerable.Range(80, 20).Concat([150, 151, 152, 195, 197]))
            File.WriteAllBytes(Path.Combine(folder, "kb", number + ".vga"), []);
        Assert.Null(Start(folder, out var problem));
        var notice = new GameFolderNotice(problem, _ => null, Remembered);
        notice.Offer(folder);
        Assert.Contains("und 37 weitere", notice.Error);

        var surface = new Surface();
        notice.Draw(surface);
        const byte warning = 4;
        var lowest = Enumerable.Range(0, Surface.Height).Last(y =>
            Enumerable.Range(0, Surface.Width).Any(x => surface.Pixels[y * Surface.Width + x] == warning));
        Assert.True(lowest < 188, $"Fehlerzeile reicht bis y={lowest}");
        Assert.All(notice.Error!, c => Assert.True(EmergencyFont.Has(c), $"Zeichen '{c}' fehlt in der Schrift"));
        if (Environment.GetEnvironmentVariable("EM_SCREENSHOT_DIR") is { Length: > 0 } dir) // nur zum Ansehen
            IndexedPngWriter.Save(Path.Combine(dir, "spielordner-unvollstaendig.png"), surface.ToImage(), surface.Palette);
    }

    // ---- Mit Originaldateien ----------------------------------------------------------------------------------------

    /// <summary>Kopie der Originaldateien im Temp-Ordner, auf Wunsch in Großschreibung.</summary>
    private string CopyOriginal(string name, bool upper)
    {
        var source = TestGameData.Load();
        var root = Path.Combine(_temp, name);
        foreach (var (from, to) in new[] { (source.RootDirectory, ""), (source.GraphicsDirectory, "kb"), (source.GoalScenesDirectory, "tore") })
        {
            var target = Directory.CreateDirectory(Path.Combine(root, upper ? to.ToUpperInvariant() : to)).FullName;
            foreach (var file in Directory.GetFiles(from))
                File.Copy(file, Path.Combine(target, upper ? Path.GetFileName(file).ToUpperInvariant() : Path.GetFileName(file)));
        }
        return root;
    }

    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void OriginalCopy_IsComplete(bool upper)
    {
        var report = GameFolderCheck.Inspect(CopyOriginal("original", upper));
        Assert.Empty(report.Missing);
        Assert.Empty(report.Damaged);
    }

    /// <summary>Jede Grafik der DOS-Version gehört zu einer Gruppe der Prüfung; neu benutzte Nummern fallen so nicht durch.</summary>
    [GameDataFact]
    public void EveryOriginalGraphic_BelongsToOneGroup()
    {
        int[] groups = [.. GameFolderCheck.Images, GameFolderCheck.DatabaseGraphic, GameFolderCheck.PaletteGraphic, GameFolderCheck.MusicGraphic,
            .. GameFolderCheck.Sounds, .. GameFolderCheck.SceneTiles, .. GameFolderCheck.SceneFigures, .. GameFolderCheck.SceneMaps,
            GoalSceneRink.HeaderGraphic, GoalSceneRink.PaletteGraphic];
        Assert.Equal(TestGameData.Load().GraphicsNumbers(), groups.Order());
    }

    /// <summary>
    /// Jede einzelne Originaldatei leer und halb: Die Prüfung nennt genau diese Datei. Ausgenommen sind die drei, die das Spiel nicht oder
    /// nur mit eigener Meldung liest (<c>infofile</c>, <c>high</c>, <c>tore\anzahl</c>).
    /// </summary>
    [GameDataFact]
    public void EveryOriginalFile_EmptyOrHalf_IsNamed()
    {
        var root = CopyOriginal("jede", upper: false);
        var checkedFiles = 0;
        foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(root, file).Replace('/', '\\');
            var content = File.ReadAllBytes(file);
            foreach (var length in new[] { 0, content.Length / 2 })
            {
                File.WriteAllBytes(file, content[..length]);
                Assert.Equal(name is "infofile" or "high" or "tore\\anzahl" ? [] : [name], GameFolderCheck.Inspect(root).Damaged);
            }
            File.WriteAllBytes(file, content);
            checkedFiles++;
        }
        Assert.Equal(1 + 2 + 113 + 49, checkedFiles);
    }

    /// <summary>
    /// Kacheln, Figuren und Karten der Eisfläche in voller Länge, aber nur aus Nullbytes oder (Karten) mit unbekannten Kacheln: Jede Datei ist für
    /// sich lesbar, erst die Torszene im laufenden Spiel bräche ab.
    /// </summary>
    [GameDataTheory]
    [InlineData(231, 0)]
    [InlineData(232, 0)]
    [InlineData(233, 0)]
    [InlineData(234, 0)]
    [InlineData(235, 0)]
    [InlineData(236, 0x7F)]
    [InlineData(244, 0x7F)]
    public void SceneGraphicWithoutContent_IsNamed(int number, byte fill)
    {
        var root = CopyOriginal("genullt", upper: false);
        var file = Path.Combine(root, "kb", number + ".vga");
        var content = new byte[new FileInfo(file).Length];
        Array.Fill(content, fill);
        File.WriteAllBytes(file, content);
        Assert.Equal([$"kb\\{number}.vga"], GameFolderCheck.Inspect(root).Damaged);
    }

    /// <summary>Was die Prüfung durchlässt, laden Oberfläche, Ton und Torszenen auch.</summary>
    [GameDataFact]
    public void AcceptedFolder_LoadsEverything()
    {
        var game = new GameData(CopyOriginal("laden", upper: true));
        var assets = new Assets(game);
        foreach (var number in GameFolderCheck.Images)
            Assert.True(assets.Image(number).Width > 0);
        Assert.Equal(ClubDatabase.TotalClubs, assets.Database.Clubs.Count);
        Assert.NotNull(SoundBank.Load(game, 44_100).Music);
        var scenes = GoalSceneCall.GraphicsFor(assets);
        for (var level = 0; level < 5; level++)
            Assert.NotNull(scenes.Rink(level));
    }

    /// <summary>Die Prüfung läuft vor dem ersten Bild im Fensterthread: deutlich unter einer Sekunde (großzügig, die Tests laufen parallel).</summary>
    [GameDataFact]
    public void Inspect_IsFast()
    {
        var root = TestGameData.Load().RootDirectory;
        GameFolderCheck.Inspect(root); // Übersetzen nicht mitmessen
        var best = Enumerable.Range(0, 5).Min(_ =>
        {
            var clock = Stopwatch.StartNew();
            GameFolderCheck.Inspect(root);
            return clock.ElapsedMilliseconds;
        });
        Assert.True(best < 500, $"{best} ms");
        Console.WriteLine($"GameFolderCheck: {best} ms");
    }
}
