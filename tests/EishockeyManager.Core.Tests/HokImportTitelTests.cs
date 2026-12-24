using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Titelträger der Vorsaison nach dem HOK-Import: DGROUP 0x387 (DEB-Pokal), 0xD0E6 (Meister), 0x388 (Europapokal) halten vor dem
/// jeweiligen Endspiel den Titelträger der Vorsaison, den das Remake sonst nur in <c>History</c> führt.
/// </summary>
public sealed class HokImportTitelTests
{
    private const int Seed = 4711;

    private static (OriginalSaveGame Original, GameState Game, byte[] Raw) Import(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        return (save, GameState.ImportOriginal(save, ClubDatabase.Parse(raw), Seed), raw);
    }

    /// <summary>
    /// [ORIGINAL] Export schreibt die drei Titelbytes wie das Original. Vorher schrieb er die Spielstartwerte (EV LANDSHUT, Meister
    /// Satz 2, Klagenfurter AC 64): FILE46 0x387 9 statt 2, 0xD0E6 0 statt 2, 0x388 0x40 statt 0x65; FILE11 (nur Weltkugel) 0x387 7
    /// statt 0x0B; FILE75 0x387 0x0C statt 3; FILE14 0xD0E6 6 statt 0x0B.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE46.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE11.HOK")]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE75.HOK")]
    public void Export_KeepsTitleHolders(string file)
    {
        var (original, game, raw) = Import(file);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        foreach (var block in new[] { "0387", "D0E6", "0388" })
            Assert.True(original.Block(block)[0] == exported.Block(block)[0],
                $"{file} {block}: Original 0x{original.Block(block)[0]:X2}, Export 0x{exported.Block(block)[0]:X2}");
    }

    /// <summary>
    /// FILE46 (zweite Saison vor dem ersten Spieltag, Europapokal noch nicht ausgelost): Deutscher Meister der Vorsaison ist Satz 2,
    /// Europacupsieger Satz 0x65 (kein deutscher Verein). Die deutschen Europapokal-Teilnehmer sind damit nur der Meister – vorher
    /// der Spielstartwert. Die Werte überstehen Sichern und Laden (Schema 66).
    /// </summary>
    [GameDataFact]
    public void File46_EuropeanCupEntrants_FollowImportedChampion()
    {
        var (original, game, raw) = Import("FILE46.HOK");
        var records = original.Block("far:9657");
        var champion = game.Clubs.Single(c => c.Name == OriginalImport.ClubName(records, original.Block("D0E6")[0])).Index;
        Assert.Equal([champion], EuropeanCup.Entrants(game));
        Assert.Equal(champion, game.Cups.PreviousTitleHolder(Title.GermanChampion, EuropeanCup.InitialChampion));

        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal([champion], EuropeanCup.Entrants(loaded));
        var exported = OriginalSaveGame.Read(OriginalExport.Export(loaded, raw));
        foreach (var block in new[] { "0387", "D0E6", "0388" })
            Assert.Equal(original.Block(block)[0], exported.Block(block)[0]);
    }

    /// <summary>Ohne Import und ohne Saisonabschluss gelten die Spielstartwerte des Originals.</summary>
    [Fact]
    public void NewGame_UsesInitialHolders()
    {
        var game = TestGames.Create();
        Assert.Empty(game.Seasons.History);
        Assert.Equal(EuropeanCup.InitialChampion, game.Cups.PreviousTitleHolder(Title.GermanChampion, EuropeanCup.InitialChampion));
        Assert.Equal(EuropeanCup.InitialWinner, game.Cups.PreviousTitleHolder(Title.EuropeanCupWinner, EuropeanCup.InitialWinner));
    }
}
