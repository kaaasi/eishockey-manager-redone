using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Zähler im Markt-Platz eines Poolangebots (<c>Transfer.MarketSlot.cs</c>).</summary>
public sealed class HokMarktzaehlerTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export die Zähler des Poolsatzes auch in den Markt-Platz: TAG01 Platz 1 (Markt 0, Pool 1 Spiel),
    /// FILE36 Platz 0 (Markt 12, Pool 14 Spiele), FILE44A Platz 1 (Markt 111 Tore/41 Spiele, Pool nach dem Saisonwechsel 0).
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file52/TAG01.HOK")]
    [InlineData("FILE36.HOK")]
    [InlineData("FILE44A.HOK")]
    public void Export_KeepsMarketSlotAndPoolCounters(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var a = OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, k);
            var b = OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k);
            Assert.Equal(Convert.ToHexString(a[0x03..0x09]), Convert.ToHexString(b[0x03..0x09]));
            if (a[0x0F] != 0)
                Assert.Equal(Convert.ToHexString(OriginalImport.PoolEntry(original, a[0x0F])[0x1B..0x1D]),
                    Convert.ToHexString(OriginalImport.PoolEntry(exported, a[0x0F])[0x1B..0x1D]));
        }
    }

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52: Die Poolangebote zählen nach dem Listen nur im Poolsatz weiter (TAG01 → TAG08 Platz 1: Pool 1 → 6
    /// Spiele, Markt 0). Das Remake vom Stand TAG01 aus: Markt-Platz bleibt 0, der Poolsatz trägt die Spiele des Spielers.
    /// </summary>
    [GameDataFact]
    public void Days_CountOnlyInPool()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file52/TAG01.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, originalValue: true);
        for (var d = 0; d < 7; d++)
            game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var counted = 0;
        foreach (var listing in game.Transfers.TransferMarket.Listings.Where(l => l.FromPool))
        {
            var k = game.Transfers.TransferMarket.Listings.ToList().IndexOf(listing);
            var slot = OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k);
            Assert.Equal(listing.SlotGames, slot[0x06]);
            Assert.Equal(listing.Player.Games, OriginalImport.PoolEntry(exported, slot[0x0F])[0x1C]);
            if (listing.Player.Games > listing.SlotGames)
                counted++;
        }
        Assert.True(counted > 0, "Kein Poolangebot hat seit dem Listen gespielt.");
    }

    /// <summary>
    /// [ORIGINAL] Vereinszähler +0x1C–0x27 des Markt-Platzes eines Poolangebots: 0x42CB1 leert den Platz (Datei 0x42E2A–0x42E3A,
    /// setmem 0x34 Byte) und kopiert nur +0x03/+0x06 aus dem Poolsatz; danach zählt nichts mehr an diesem Platz. Verlauf FILE52
    /// TAG01–TAG08 Platz 1, 3, 6: +0x1C/+0x22 bleiben 0, obwohl die Spieler für ihren Verein spielen. Vorher schrieb der Export die
    /// Vereinszähler des mitspielenden Spielers (TAG01 → Tag 8: Platz 1 +0x1C = 6).
    /// </summary>
    [GameDataFact]
    public void Days_KeepClubCountersOfPoolListingsZero()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file52/TAG01.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, originalValue: true);
        for (var d = 0; d < 7; d++)
            game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var listings = game.Transfers.TransferMarket.Listings.ToList();
        Assert.Contains(listings, l => l.FromPool && l.Player.Games > 0);
        for (var k = 0; k < listings.Count; k++)
        {
            if (!listings[k].FromPool)
                continue;
            var slot = OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k);
            Assert.Equal(new string('0', 24), Convert.ToHexString(slot[0x1C..0x28]));
        }
    }

    /// <summary>
    /// [ORIGINAL] Markt-Platz eines Managerspielers (Pool +0x1A = 0–3) trägt die Vereinszähler seines Kaderplatzes vom Listen
    /// (A706 Platz 0, FILE26 Platz 7, FILE77 Platz 0: +0x1C = 3); die Rundreise behält sie.
    /// </summary>
    [GameDataTheory]
    [InlineData("A706.HOK", 0)]
    [InlineData("FILE26.HOK", 7)]
    [InlineData("FILE77.HOK", 0)]
    public void Export_KeepsClubCountersOfManagerListing(string file, int k)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var a = OriginalImport.SquadSlot(original, OriginalImport.MarketRecord, k);
        Assert.NotEqual(0, a[0x1C]);
        Assert.Equal(Convert.ToHexString(a[0x1C..0x28]),
            Convert.ToHexString(OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k)[0x1C..0x28]));
    }
}
