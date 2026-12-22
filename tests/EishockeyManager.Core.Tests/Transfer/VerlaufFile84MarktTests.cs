using EishockeyManager.Core;
using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Transfer;

/// <summary>
/// Listenwechsel im Verlauf FILE84 (Referenz-Repo <c>original/spielstaende/verlauf/file84/</c>): Tag 5 (20.09. → 22.09.1994) wechselt
/// die Transferliste; der neue Markt-Satz 4 und die Besitzer im Pool sind gleich dem Original.
/// </summary>
public sealed class VerlaufFile84MarktTests
{
    /// <summary>
    /// [ORIGINAL] 0x42CB1 ordnet den neuen Markt-Platz nach Spielerart ein (Datei 0x42D55–0x42DA1) und verschiebt die folgenden (Datei
    /// 0x42DCD–0x42E22); der nächste Wurf random(0, 9) räumt deshalb einen anderen Platz als bei angehängten Plätzen: Pool 187 statt
    /// 117 wird wieder frei. Der Platz ist geleert (setmem, Datei 0x42E2A–0x42E3A), +0x1B also 0. Vorher 59 Felder verschieden.
    /// </summary>
    [GameDataFact]
    public void Tag5_MarktUndPoolbesitzerWieImOriginal()
    {
        var game = VerlaufFile84NachrichtenTests.PlayDay("TAG04.HOK");
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG05.HOK")));

        Assert.Equal([33, 63, 184, 117, 157, 136, 151], MarketPool(original));
        Assert.Equal(MarketPool(original), MarketPool(exported));
        Assert.Equal(Owners(original), Owners(exported));
        Assert.Equal(MarketSlots(original), MarketSlots(exported));
    }

    private static List<int> MarketPool(OriginalSaveGame save) =>
        Enumerable.Range(0, TransferMarket.MaxListings)
            .Select(k => (int)save.Block("5DC3")[OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength + 0x0F])
            .Where(index => index != 0).ToList();

    private static List<string> MarketSlots(OriginalSaveGame save) =>
        Enumerable.Range(0, TransferMarket.MaxListings)
            .Select(k => $"{k}: " + Convert.ToHexString(save.Block("5DC3").AsSpan(
                OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength, OriginalSaveGame.SquadSlotLength))).ToList();

    private static List<string> Owners(OriginalSaveGame save) =>
        Enumerable.Range(1, TransferPoolRules.Size - 1)
            .Select(i => $"{i}: {save.Block("far:8253")[i * OriginalSaveGame.PoolRecordLength + 0x1A]}").ToList();
}
