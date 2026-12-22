using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zugstand nach dem HOK-Import: Manager vor dem Manager am Zug (DGROUP 0xA70E) haben am gesicherten Tag schon abgegeben
/// (Tagesbeginn beim ersten Manager, A057).
/// </summary>
public sealed class HokImportZugTests
{
    private const int Seed = 4711;

    private static GameState Import(string file) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);

    /// <summary>
    /// [ORIGINAL] FILE85 (10.09.1994, NeuerSpieler am Zug): Im Original spielt ein Klick auf das Vereinslogo den Tag. Vorher kam
    /// im Remake erst Joerg (Manager 0) an die Reihe, der am gesicherten Tag schon abgegeben hatte.
    /// </summary>
    [GameDataFact]
    public void File85_SecondManagerOnTurn_ContinuePlaysTheDay()
    {
        var game = Import("FILE85.HOK");
        Assert.Equal(1, game.CurrentManager);
        Assert.True(game.IsReady(game.Managers[0]));
        Assert.True(game.IsLastTurnOfDay);
        var day = game.Seasons.CurrentDay;
        game.Seasons.Continue();
        Assert.True(game.Seasons.CurrentDay > day, $"Tag {day} → {game.Seasons.CurrentDay}");
        Assert.Equal(0, game.CurrentManager);
        Assert.False(game.IsReady(game.Managers[0]));
    }

    /// <summary>Manager 0 am Zug (A706): niemand hat abgegeben, das erste Weiter gibt an Manager 1.</summary>
    [GameDataFact]
    public void A706_FirstManagerOnTurn_PassesToSecond()
    {
        var game = Import("A706.HOK");
        Assert.Equal(0, game.CurrentManager);
        Assert.False(game.IsReady(game.Managers[1]));
        var day = game.Seasons.CurrentDay;
        game.Seasons.Continue();
        Assert.Equal(day, game.Seasons.CurrentDay);
        Assert.Equal(1, game.CurrentManager);
    }
}
