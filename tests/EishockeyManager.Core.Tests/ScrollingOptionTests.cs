using System.Text;
using System.Text.Json.Nodes;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Option „Scrolling“ je Manager (<see cref="Manager.Scrolling"/>). [ORIGINAL] DGROUP 0x120 + Manager, Anfangswert 1, Block <c>0120</c> des
/// Spielstands (4 Bytes).
/// </summary>
public class ScrollingOptionTests
{
    private static GameState TwoManagers()
    {
        var setup = new GameSetup();
        for (var i = 0; i < 2; i++)
            setup.AddManager(new ManagerSetup { Name = "M" + i, Head = i, ClubIndex = 3 + i });
        return NewGame.Create(TestGames.CreateDatabase(), setup, 3);
    }

    [Fact]
    public void Vorgabe_An_UndSchalterNurBeimManagerAmZug()
    {
        var game = TwoManagers();
        Assert.All(game.Managers, m => Assert.True(m.Scrolling));
        var other = game.Managers.Single(m => m != game.ActiveManager);
        game.ActiveManager.ToggleScrolling();
        Assert.False(game.ActiveManager.Scrolling);
        Assert.True(other.Scrolling);
    }

    [Fact]
    public void Spielstand_BehaeltDenWertJeManager()
    {
        var game = TwoManagers();
        game.Managers[1].ToggleScrolling();
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal([true, false], loaded.Managers.Select(m => m.Scrolling));
    }

    /// <summary>Ein Stand der Vorgängerversion (ohne das Feld) lädt mit „an“ und wird mit dem aktuellen Schema wieder gesichert.</summary>
    [Fact]
    public void StandDesVorgaengerschemas_LaedtMitAn()
    {
        var save = SaveGame.Save(TwoManagers());
        var root = JsonNode.Parse(save)!.AsObject();
        root["schema"] = SaveGame.PreviousSchemaVersion;
        foreach (var manager in root["manager"]!.AsArray())
            Assert.True(manager!.AsObject().Remove(nameof(Manager.Scrolling)));
        var old = Encoding.UTF8.GetBytes(root.ToJsonString());

        var result = SaveGame.Load(old);

        Assert.True(result.Success, result.Error);
        Assert.All(result.Game!.Managers, m => Assert.True(m.Scrolling));
        Assert.Equal(save, SaveGame.Save(result.Game));
    }

    /// <summary>Mit dem aktuellen Schema ist das Feld Pflicht.</summary>
    [Fact]
    public void FehlendesFeldImAktuellenSchema_WirdAbgelehnt()
    {
        var root = JsonNode.Parse(SaveGame.Save(TestGames.Create()))!.AsObject();
        root["manager"]![0]!.AsObject().Remove(nameof(Manager.Scrolling));
        Assert.Contains("Scrolling", SaveGame.Load(Encoding.UTF8.GetBytes(root.ToJsonString())).Error);
    }

    /// <summary>Import und Export des Originalstands: ein Byte je Manager, freie Plätze behalten den Anfangswert 1.</summary>
    [GameDataTheory]
    [InlineData(1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Originalstand_ByteJeManager(byte first, byte second)
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK")));
        Assert.Equal([1, 1, 1, 1], save.Block("0120"));
        (save.Block("0120")[0], save.Block("0120")[1]) = (first, second);
        var game = GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 4711);
        Assert.Equal([first != 0, second != 0], game.Managers.Take(2).Select(m => m.Scrolling));
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        Assert.Equal([first, second, 1, 1], exported.Block("0120"));
    }
}
