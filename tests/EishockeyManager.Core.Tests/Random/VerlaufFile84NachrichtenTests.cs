using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Nachrichtenspeicher DGROUP 0xD294 im Verlauf FILE84 (Referenz-Repo <c>original/spielstaende/verlauf/file84/</c>): Restlaufzeit
/// einmal nach den Menüs eines Tages, Satzfolge des Originals im Export.
/// </summary>
public sealed class VerlaufFile84NachrichtenTests
{
    /// <summary>
    /// [ORIGINAL] Datei 0x54EF7–0x54F94: Die Restlaufzeit zählt nach den Menüs des Tages einmal herunter, nicht je Kalendertag. TAG01
    /// (10.09.1994) hat zwei Stadion-Meldungen von Manager 0 mit Restlaufzeit 3 und 2; der Tag bis zum 13.09. (Menüs nur am 10.09.)
    /// lässt sie im Original mit 2 und 1 stehen (TAG02 Satz 0 +0 = 0x28, Satz 1 +0 = 0x18).
    /// </summary>
    [GameDataFact]
    public void Tag2_RestlaufzeitZaehltEinmalNachDenMenues()
    {
        var game = PlayDay("TAG01.HOK");
        var stadium = game.Finances.Inbox(game.Managers[0]).Where(m => m.Lines.Any(l => l.StartsWith("Der Stadion-Ausbau"))).ToList();
        Assert.Equal([1, 2], stadium.Select(m => m.DaysLeft).Order());
    }

    /// <summary>
    /// [ORIGINAL] Satzfolge D294 (0x4B101 erster freier Satz, 0x4B127 Tausch nach Schlüssel +1, Freigabe +0 bis +2 = 0): Kopf und Text
    /// bis zum Endbyte aller 24 Sätze gleich dem Original nach Tag 2, 3 und 4 (TAG03: freier Satz 5 mit dem Text der abgelaufenen
    /// Meldung hinter den vier neuen; TAG04 dazu Satz 4). Die Bytes hinter dem Text sind Speicherreste des Originals (Bericht
    /// <c>docs/analyse/dosbox-verlauf.md</c>) und zählen nicht.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG01.HOK", "TAG02.HOK")]
    [InlineData("TAG02.HOK", "TAG03.HOK")]
    [InlineData("TAG03.HOK", "TAG04.HOK")]
    public void Export_SaetzeWieImOriginal(string from, string to)
    {
        var game = PlayDay(from);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase())).Block("D294");
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/" + to))).Block("D294");
        Assert.Equal(Records(original), Records(exported));
    }

    private static List<string> Records(byte[] block) =>
        Enumerable.Range(0, OriginalImport.MessageSlots).Select(k =>
        {
            var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
            var end = r[3..].IndexOf((byte)0);
            return $"{k}: {r[0]:X2} {r[1]:X2} {r[2]:X2} {Convert.ToHexString(end < 0 ? r[3..] : r[3..(3 + end)])}";
        }).ToList();

    internal static GameState PlayDay(string file)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/" + file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed, originalValue: true);
        var date = game.DateText;
        for (var steps = 0; game.DateText == date; steps++)
        {
            Assert.True(steps < 4, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            game.Continue();
        }
        return game;
    }
}
