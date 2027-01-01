using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Alle Felder des Exports nach dem Saisonwechsel gegen das Original: Verlauf FILE84 Tag 1 (16.04. → 10.09.1994, Referenz-Repo
/// <c>original/spielstaende/verlauf/file84/TAG01.HOK</c>), gerechnet mit den Vergleichsschaltern des Ablaufs <c>verlauf-tag</c>.
/// </summary>
public sealed class VerlaufFile84FelderTests
{
    /// <summary>Text „26. April 1994^EC HANNOVER ist an HOHENADL^interessiert.^“ in Satz 2; dahinter Speicherreste des Originals.</summary>
    private const int EndOfMessageText = 0x3A;

    /// <summary>
    /// [ORIGINAL] Vorher wichen 26 Felder ab: 0xA88D und Kaderplatz +0x16 (Satznummer nach dem Saisonwechsel), die Reihe des
    /// Rückkehrers vom Markt (+0x15), Tabellensicherungen der Absteiger (0x8257 Sätze 39 und 41), Zwangsabstieg in den Paarungen (0xCED8 +0x48, +0x6C),
    /// Linienwechsel-Modus ohne Spiel und der Text der Meldung vom 26. April (0xD294 Satz 2). Übrig bleiben zwei Satznummern der
    /// Zuschauerstatistik, die im Original nach dem Saisonwechsel auf fremde Vereine zeigen (+0x114, +0x115; das Remake nennt weiter
    /// den wirklichen Gegner), und die Stapelreste hinter dem Text der Meldung.
    /// </summary>
    [GameDataFact]
    public void Tag1_AlleFelderBisAufDieAusnahmen()
    {
        var game = PlaySeasonChange();
        var expected = File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG01.HOK"));
        var actual = OriginalExport.Export(game, OriginalExportTests.RawDatabase());
        var diff = HokDiff.Compare(expected, OriginalSaveGame.Read(expected), actual, OriginalSaveGame.Read(actual), HokDiff.ParseTolerances([]));

        const int message = 2 * OriginalImport.MessageRecordLength;
        var rest = diff.Where(d => !(d.Block == "965B" && d.From == d.To && d.From is 0x114 or 0x115)
                                   && !(d.Block == "D294" && d.From >= message + 3 + EndOfMessageText && d.To < message + OriginalImport.MessageRecordLength))
            .Select(d => d.ToString());
        Assert.Equal([], rest);
    }

    /// <summary>
    /// [ORIGINAL] In Schritt (c) der WM-Schleife steht der Tageszähler noch auf dem Tag der Spiele (Datei 0x5565C vor 0x55670), und nach dem
    /// Laden am Markierungstag läuft er zwei Tage voraus: Datum aus Zähler 231 (28. April) und Datumswurf 2. Vorher stand dort der
    /// 25. April. Die Meldung wird am Saisonende gelöscht; ihr Text bleibt im Satz.
    /// </summary>
    [GameDataFact]
    public void Tag1_MeldungNachDenWmSpielenTraegtDerenTag()
    {
        var block = OriginalSaveGame.Read(OriginalExport.Export(PlaySeasonChange(), OriginalExportTests.RawDatabase())).Block("D294");
        var record = block.AsSpan(2 * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
        Assert.Equal([0, 0, 0], record[..3].ToArray());
        Assert.Equal(["26. April 1994", "EC HANNOVER ist an HOHENADL", "interessiert."], OriginalImport.MessageLines(record));
    }

    private static GameState PlaySeasonChange()
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using var remnant = FinanceModule.ChampionshipRemnant(1);
        using var eternalTable = StatisticsModule.OriginalEternalTable();
        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed, originalValue: true);
        for (var steps = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 40, "Saisonende nicht erreicht");
            game.Continue();
        }
        game.Seasons.StartNextSeasonWithRenewals();
        foreach (var manager in game.Managers)
            foreach (var p in game.Transfers.PendingRenewals(manager))
                Assert.True(game.Transfers.NegotiateRenewal(manager, p, 1, p.MonthlySalary, insured: false, demandFilled: true)!.Value.Outcome.Stays, p.Name);
        game.Seasons.ReturnToFirstActiveManager();
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        return game;
    }
}
