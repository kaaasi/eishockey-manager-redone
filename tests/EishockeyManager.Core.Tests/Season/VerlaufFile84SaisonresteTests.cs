using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>
/// Felder nach dem Saisonwechsel, die auch im Spiel gelesen werden, gegen das Original: Verlauf FILE84 → <c>verlauf/file84/TAG01.HOK</c>
/// (14.04. → 10.09.1994, zwei Manager; Manager 1 kam in der Saison hinzu).
/// </summary>
public sealed class VerlaufFile84SaisonresteTests
{
    private static GameState PlayTag01()
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using var remnant = FinanceModule.ChampionshipRemnant(1);
        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = Import("FILE84.HOK");
        game.Options.ManagerDayMinuteLoop = true;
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
        return game;
    }

    private static GameState Import(string file) => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true);

    private static OriginalSaveGame Export(GameState game) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    /// <summary>
    /// [ORIGINAL] Saisonverlauf +0x18 … +0x1B: DEB-Pokal 3 bei Manager 0 (importierter Stand, nicht das Nachspielen) und 0x1E „nicht im
    /// Wettbewerb“ beim hinzugekommenen Manager 1; Kennzeichen des Saisonendes +0xF3 = 4 (Zwangsabstieg) bei beiden; Teamwerte
    /// Deutschlands +0x18–0x1B aus den Würfen des 13. April; Energie +0x1B jedes Kaderplatzes vom letzten WM-Tag, auch ohne Spiel des Vereins.
    /// </summary>
    [GameDataFact]
    public void Tag1_VerlaufKennzeichenTeamwerteEnergie_WieImOriginal()
    {
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG01.HOK")));
        var game = PlayTag01();
        var export = Export(game);

        for (var m = 0; m < 2; m++)
        {
            var at = m * OriginalSaveGame.ManagerRecordLength;
            Assert.Equal(original.Block("965B")[(at + 0x18)..(at + 0x1C)], export.Block("965B")[(at + 0x18)..(at + 0x1C)]);
            Assert.Equal(4, original.Block("965B")[at + 0xF3]);
            Assert.Equal(4, export.Block("965B")[at + 0xF3]);
            Assert.Equal(1, export.Block("965B")[at + 0xE6]); // neue Auslosung
        }
        Assert.Equal((CupOutcome.Eliminated, 2), (game.Statistics.ManagerHistory(0)[^1].Deb, game.Statistics.ManagerHistory(0)[^1].DebRound));
        Assert.Equal(CupOutcome.NotParticipating, game.Statistics.ManagerHistory(1)[^1].Deb);

        var germany = original.Block("06AC")[0] * OriginalSaveGame.ClubRecordLength;
        Assert.Equal(new byte[] { 0x5C, 0x5A, 0x58, 0x56 }, original.Block("far:9657")[(germany + 0x18)..(germany + 0x1C)]);
        Assert.Equal(original.Block("far:9657")[(germany + 0x18)..(germany + 0x1C)], export.Block("far:9657")[(germany + 0x18)..(germany + 0x1C)]);

        byte[] Energies(OriginalSaveGame save) => [.. Enumerable.Range(0, 2 * 30)
            .Select(i => save.Block("5DC3")[i / 30 * 0x618 + i % 30 * OriginalSaveGame.SquadSlotLength + 0x1B])];
        Assert.Contains(Energies(original)[30..], e => e is >= 0x56 and < 0x5A);
        Assert.Equal(Energies(original), Energies(export));
    }

    /// <summary>[ORIGINAL] Die Werte Deutschlands gelten nach dem Laden der Folgesaison weiter; vorher standen dort die Startwerte 84/91/93/91.</summary>
    [GameDataFact]
    public void Folgesaison_LadenBehaeltWerteDeutschlands()
    {
        var game = Import("verlauf/file84/TAG01.HOK");
        Assert.Null(game.National.NationalCoach);
        Assert.Equal((0x5C, 0x58, 0x5A, 0x56), game.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>
    /// [ORIGINAL] Punkte der Bestenliste lesen das Byte 0x9741 (Datei 0x5D351): FILE44 trägt Runde 3, unabhängig davon, was das Nachspielen
    /// ergab.
    /// </summary>
    [GameDataFact]
    public void Bestenliste_NimmtPokalstandDesImports() =>
        Assert.Equal(3, HighscoreRules.Inputs(Import("FILE44.HOK"), 0).Cups[0]);
}
