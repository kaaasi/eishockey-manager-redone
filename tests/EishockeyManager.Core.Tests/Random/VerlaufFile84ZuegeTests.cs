using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Verlauf über den Saisonwechsel gegen den Mitschnitt des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>, FILE84 16.04. → 10.09.1994, zwei Manager)
/// mit dem Vergleichsschalter „Börsentag je Manager“ (<see cref="FinanceModule.StockDayPerManager"/>).
/// </summary>
public sealed class VerlaufFile84ZuegeTests
{
    /// <summary>
    /// [ORIGINAL] Laden am Markierungstag: Mit Börsentag je Manager steht rand nach dem Laden auf dem Zustand des Originals vor Nr 750
    /// (0x8B8C5DB3). Danach gleich bis über die WM-Schleife hinaus: Schritt (c) der WM-Schleife liest für den Verletzungswurf
    /// 0x0748C das Ereignisbyte des Tages mit den WM-Spielen (Nr 1262: random(0, 298), ohne +0x32; vorher Abweichung an rand-Zug 293).
    /// Ebenso über die WM-Endrunde (Zusatzwurf der ersten Paarung je K.-o.-Termin, Nr 3128/3129, 3531/3532, 4660/4661; vorher
    /// Abweichung an rand-Zug 1.560) und die Gebote im Takt (0x059B8: Satznummer statt Vereinsindex, Nr 3700; Stärke des
    /// Pooleintrags mit der Nummer des Markt-Platzes, Nr 3715; vorher Abweichung an 1.817 bzw. 1.831).
    /// Ebenso über die Werbeangebote am Saisonende (Nr 4169, 0x3FC4A): Die Werbebewertung zählt die Aufstiegsrunde nach ihrem
    /// letzten Termin nicht mehr (vorher Abweichung an rand-Zug 2.285, Grenzen 13200–17160 statt 15620–20306). Gleich bis zum Ende
    /// der Saisonschleife 0x26F20 vor der Rückkehr der Leihe (Nr 5966, 0x42CB1 aus Datei 0x2758B; eigener Befund).
    /// Die lrandom-Folge bleibt über den ganzen Mitschnitt gleich.
    /// </summary>
    [GameDataFact]
    public void Tag1_MitSchalter_RandFolgeBisZurSaisonschleife()
    {
        var original = BoersentagJeManagerTests.OriginalDraws("verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz", first: 750);
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed, originalValue: true);
        Assert.Equal(new OriginalRandomState(0x8B8C5DB3, 3_204_375), game.OriginalRandom.Capture());

        using var log = Draws.Record();
        for (var steps = 0; log.Entries.Count(e => e.Source == DrawSource.Rand) < 2792
                            && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 40, $"nach {steps} „Tag weiter“ erst {log.Entries.Count} Züge");
            game.Continue();
        }
        var remake = log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();

        var deviation = BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.Rand);
        Assert.True(deviation < 0 || deviation >= 2790, $"rand weicht an Zug {deviation + 1} ab");
        var lrandom = BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.LRandom);
        Assert.True(lrandom < 0 || lrandom >= remake.Count(e => e.Source == DrawSource.LRandom),
            $"lrandom weicht an Zug {lrandom + 1} ab");
    }

    /// <summary>
    /// [ORIGINAL] Ganzer Tag 1 (16.04. → 10.09.1994, Nr 751–19013): Saisonende 0x26F20 je Manager (Jugend Datei 0x27293/0x272A4, im
    /// Zug von Manager 0 die Rückkehr vom Markt mit fünf Zügen 0x42E54/0x4907A, je Zug random(37, 42) Datei 0x27897), neue Namen 0x5ACA0
    /// ohne Zug für den Spielplan davor, Sommerpause, Auslosungen, Umverteilung 0x07C7E, Bestenliste mit Werbebewertung je Eintrag,
    /// Tag 0, Listenwechsel-Wurf und der eine Zug 0x44E3F des ersten Menüs. Alle 15.838 rand- und 2.425 lrandom-Züge gleich in
    /// Grenzen und Ergebnis. Der Vergleichsschalter <see cref="FinanceModule.ChampionshipRemnant"/> rechnet für Manager 1
    /// (ES WEIßWASSER) den Fehler des Originals in der Werbebewertung nach, den das Spiel korrigiert.
    /// Vorher rot: Abweichung an rand-Zug 2.791 (Jugend von Manager 1 vor der Poolschleife von Manager 0).
    /// </summary>
    [GameDataFact]
    public void Tag1_GanzerSaisonwechsel_AlleZuegeGleich()
    {
        var original = BoersentagJeManagerTests.OriginalDraws("verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz", first: 750);
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using var remnant = FinanceModule.ChampionshipRemnant(1);
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed, originalValue: true);

        using var log = Draws.Record();
        for (var steps = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 40, "Saisonende nicht erreicht");
            game.Continue();
        }
        game.Seasons.StartNextSeasonWithRenewals();
        var renewals = 0;
        foreach (var manager in game.Managers)
            foreach (var p in game.Transfers.PendingRenewals(manager))
            {
                renewals++; // „Mach ich!“ wie im Mitschnitt (protokoll.txt): die Vorgaben des Fensters, ohne Zug
                Assert.True(game.Transfers.NegotiateRenewal(manager, p, 1, p.MonthlySalary, insured: false, demandFilled: true)!.Value.Outcome.Stays, p.Name);
            }
        Assert.True(renewals > 0);
        game.Seasons.ReturnToFirstActiveManager();

        // Computerkader ziehen aus einer eigenen Quelle und haben kein Gegenstück.
        var remake = log.Entries.Where(e => !e.Scope.Contains(TransferModule.ComputerSquadScope))
            .Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.LRandom));
        Assert.Equal(new OriginalRandomState(0x0311BF45, 1_277_975), game.OriginalRandom.Capture());
    }
}
