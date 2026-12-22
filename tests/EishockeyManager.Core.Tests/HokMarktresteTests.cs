using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Reste freigegebener Markt-Plätze hinter der Liste (<c>Transfer.MarketResidue.cs</c>, 0x425B6 mit letztem Platz 10).
/// </summary>
public sealed class HokMarktresteTests
{
    private const int Seed = 4711;
    private const int Length = OriginalSaveGame.SquadSlotLength;

    private static string Slot(OriginalSaveGame save, int k) =>
        Convert.ToHexString(save.Block("5DC3").AsSpan(OriginalImport.MarketRecord * 0x618 + k * Length, Length));

    private static (GameState Game, OriginalSaveGame Original, byte[] Raw) Import(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        return (GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed), original, raw);
    }

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export hinter der Liste Nullen; das Original trägt dort die Kopie des zuletzt aufgerückten
    /// Platzes mit +0x0F = 0 (FILE41 Platz 10, FILE43/FILE43A Plätze 8–10, FILE44A/FILE46 Plätze 7–10; je 14 Byte, Regeln
    /// „ungenutzte Marktplätze“ +0x0E, +0x10–0x14, +0x19, +0x28–0x2F).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE41.HOK")]
    [InlineData("FILE43.HOK")]
    [InlineData("FILE43A.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE44B.HOK")]
    [InlineData("FILE46.HOK")]
    public void Export_KeepsResidueBehindList(string file)
    {
        var (game, original, raw) = Import(file);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var residues = 0;
        for (var k = game.Transfers.TransferMarket.Listings.Count; k <= TransferMarket.LastMarketSlot; k++)
        {
            Assert.Equal(Slot(original, k), Slot(exported, k));
            if (Slot(original, k) != new string('0', 2 * Length))
                residues++;
        }
        Assert.True(residues > 0, "Stand ohne Rest hinter der Liste");
    }

    /// <summary>
    /// [ORIGINAL] Freigabe eines Platzes vor Platz 10 (FILE41: zehn Angebote, Rest auf Platz 10): die Plätze dahinter rücken auf,
    /// der Rest von Platz 10 steht danach auf Platz 9 und 10 (wie FILE43). Spielstand sichern und laden behält ihn.
    /// </summary>
    [GameDataFact]
    public void Removal_MovesResidueForward()
    {
        var (game, original, raw) = Import("FILE41.HOK");
        var market = game.Transfers.TransferMarket;
        Assert.Equal(10, market.Listings.Count);
        var residue = Slot(original, 10);
        Assert.NotEqual(new string('0', 2 * Length), residue);

        market.Unlist(market.Listings[3], game);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(residue, Slot(exported, 9));
        Assert.Equal(residue, Slot(exported, 10));
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        var again = OriginalSaveGame.Read(OriginalExport.Export(loaded, raw));
        Assert.Equal(residue, Slot(again, 9));
        Assert.Equal(residue, Slot(again, 10));
    }

    /// <summary>
    /// [ORIGINAL] Ist Platz 10 belegt, bleibt nach einer Freigabe sein Bild mit +0x0F = 0 stehen (0x426B2; FILE41: Platz 10 =
    /// Platz 9 ohne Poolindex). Gilt für die Rücknahme eines eigenen Angebots wie für den Listenwechsel.
    /// </summary>
    [GameDataFact]
    public void Removal_OfFullMarket_LeavesImageOfLastSlot()
    {
        var (game, _, raw) = Import("FILE41.HOK");
        var market = game.Transfers.TransferMarket;
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        var player = club.Players.First(p => market.Offer(game, manager, p) == TransferResult.Accepted);
        Assert.Equal(TransferMarket.MaxListings, market.Listings.Count);
        Assert.Same(player, market.Listings[TransferMarket.LastMarketSlot].Player);
        var image = game.MarketSlotImage(market.Listings[TransferMarket.LastMarketSlot]);
        Assert.NotEqual(0, image[0x0F]);
        image[0x0F] = 0;

        market.Unlist(market.Listings[0], game);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(image), Slot(exported, 10));
        Assert.Equal(player.Name, market.Listings[9].Player.Name);
        Assert.NotEqual(0, exported.Block("5DC3")[OriginalImport.MarketRecord * 0x618 + 9 * Length + 0x0F]);
    }
}
