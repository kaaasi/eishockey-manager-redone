using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Offene Gebote für eigene Spieler auf dem Markt im HOK-Import: Marktplatz (Satz 4) mit Pool +0x1A = Manager, +0x09 Bit 0x80 und
/// bietendem Verein in +0x16 (em.exe Datei 0x07355–0x0736E), Meldung „… ist an … interessiert.“ mit Pool +0x1E (Datei 0x073C2).
/// </summary>
public sealed class HokImportGebotTests
{
    private const int Seed = 4711;

    private static GameState Import(string file) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);

    /// <summary>
    /// [ORIGINAL] A706: BURKHARD steht für Spieler2 (Manager 1) auf dem Markt, Marktplatz 0 mit +0x09 = 0x80 und +0x16 = 40
    /// (TEV MIESBACH). Beim Zugwechsel zeigt das Original Spieler2 „TEV MIESBACH ist an BURKHARD interessiert.“
    /// (<c>pixel_saisonende_zug_spieler2</c>); vorher verwarf der Import das Gebot, und die Meldung fiel beim nächsten Aufräumen weg.
    /// </summary>
    [GameDataFact]
    public void A706_OpenBidForListedPlayer_KeepsBidAndMessage()
    {
        var game = Import("A706.HOK");
        var bid = Assert.Single(game.Transfers.TransferMarket.Bids);
        Assert.Equal("BURKHARD", bid.Listing.Player.Name);
        Assert.Equal("TEV MIESBACH", bid.Buyer.Name);
        Assert.Same(game.Managers[1], bid.Listing.Seller);
        Assert.False(bid.IsRolled);

        game.Seasons.Continue();
        Assert.Equal(1, game.CurrentManager);
        Assert.Contains(game.Finances.Inbox(game.Managers[1]),
            m => m.Player == bid.Listing.Player && m.Lines.Any(l => l.Contains("TEV MIESBACH ist an BURKHARD")));
    }

    /// <summary>Rundreise: Das Gebot steht nach dem Export wieder als +0x09 Bit 0x80 und +0x16 im Marktplatz.</summary>
    [GameDataFact]
    public void A706_ExportWritesBidFlagAndBidder()
    {
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("A706.HOK")));
        var game = Import("A706.HOK");
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var before = OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, 0);
        var after = OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, 0);
        Assert.Equal(before[0x0F], after[0x0F]);
        Assert.Equal(0x80, after[0x09] & 0x80);
        Assert.Equal(before[0x16], after[0x16]);
    }
}
