using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Laufzeit +0x0B der Markt-Plätze von Poolangeboten (<c>Transfer.MarketContract.cs</c>).</summary>
public sealed class HokMarktlaufzeitTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Load(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>[ORIGINAL] FILE14, FILE23, FILE44A: Plätze 0–7 nach dem Saisonende 0xFF. Vorher schrieb der Export 0.</summary>
    [GameDataTheory]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE23.HOK")]
    [InlineData("FILE44A.HOK")]
    public void Export_KeepsCountedDownContract(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Load(file);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(0xFF, OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, 0)[0x0B]);
        for (var k = 0; k <= TransferMarket.LastMarketSlot; k++)
            Assert.Equal(OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, k)[0x0B],
                OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k)[0x0B]);
    }

    /// <summary>
    /// [ORIGINAL] FILE22 (vor dem Saisonende, Plätze 0) → FILE23 (Liste gleich, Plätze 0xFF): das Saisonende zählt die Markt-Plätze
    /// herunter (Datei 0x27500). Das Remake vom Stand FILE22 aus ebenso. Geprüft werden die Angebote, die das Saisonende überdauern:
    /// Ob die Liste danach wechselt, hängt am Zufall (Startwert des Tests ist nicht der des Originals); ein neuer Platz hat 0
    /// (0x42CB1, <c>OriginalImport.Market.cs</c>).
    /// </summary>
    [GameDataFact]
    public void SeasonEnd_CountsDownMarketSlots_LikeFile23()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Load("FILE22.HOK");
        Assert.Equal(0, OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, 0)[0x0B]);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var before = game.Transfers.TransferMarket.Listings.Where(l => l.FromPool).Select(l => l.Player.Id).ToHashSet();
        Assert.NotEmpty(before);
        var season = game.Season;
        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 400);
            game.Seasons.Continue();
        }
        game.Seasons.StartNextSeason();
        Assert.Equal(season + 1, game.Season);
        var listings = game.Transfers.TransferMarket.Listings.ToList();
        var carried = Enumerable.Range(0, listings.Count)
            .Where(k => listings[k].FromPool && before.Contains(listings[k].Player.Id)).ToList();
        Assert.NotEmpty(carried);
        Assert.All(carried, k => Assert.Equal(0xFF, listings[k].SlotContract));
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.All(carried, k => Assert.Equal(0xFF, OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k)[0x0B]));
    }
}
