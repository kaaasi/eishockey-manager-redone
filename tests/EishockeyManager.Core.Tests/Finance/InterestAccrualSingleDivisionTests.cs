using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Tageszins des Zinskontos: [ORIGINAL] em.exe Datei 0x3ED4F–0x3EE6B sammelt Forderungen, Sparbuch, Kreditzinsen (0x57768) und
/// 10 % eines negativen Kontos in einer Summe ([bp-4]) und teilt sie <b>einmal</b> durch Monatslänge + 1 (Datei 0x3EE52, Aufruf
/// 0x227C), Ergebnis in Drittel-DM nach DGROUP 0x2A0. Getrennte Teilung von Manager- und Bankanteil verliert je Tag bis zu ein
/// Drittel.
/// </summary>
public class InterestAccrualSingleDivisionTests
{
    /// <summary>
    /// Synthetisch: 105.000 DM an einen Mitmanager verliehen (2 %) und 100.000 DM auf dem Sparbuch (1 %),
    /// Tag 0 (10. September, 30 + 1): (2.100 + 1.000) · 3 / 31 = 300 Drittel; getrennt geteilt 203 + 96 = 299.
    /// </summary>
    [Fact]
    public void DailyAccrual_SumsAllPartsBeforeDividing()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", ClubIndex = 3 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        var lender = game.Managers[0];
        var finance = game.Finance(lender);
        game.Finances.ManagerLoans.Clear();
        game.Finances.ManagerLoans.Add(new ManagerLoan { Lender = 0, Borrower = 1, Amount = 105_000 });
        finance.Bank.Savings = 100_000;
        finance.Bank.Credit = 0;
        lender.SetMoney(1_000_000);
        game.Finances.FinanceDay = -1;
        finance.InterestAccrualThirds = 0;
        finance.ManagerLoanAccrualThirds = 0;

        game.AdvanceFinanceTo(0);

        Assert.Equal((2_100 + 1_000) * FinanceRules.ThirdsPerMark / 31, finance.InterestAccrualThirds);
    }

    /// <summary>
    /// Synthetisch: Bankkredit 1.034 DM = 3.102 Drittel, 4 % auf die Drittel abgeschnitten (Datei 0x3ED8C–0x3EE37):
    /// 3.102 · 4 / 100 = 124; Tag 0 (30 + 1): −124 / 31 = −4 Drittel. In ganzen DM gerechnet (1.034 · 4 / 100 = 41, · 3 = 123)
    /// wären es −3.
    /// </summary>
    [Fact]
    public void DailyAccrual_BankCreditPercentOnThirds()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        var manager = game.Managers[0];
        var finance = game.Finance(manager);
        game.Finances.ManagerLoans.Clear();
        finance.Bank.Savings = 0;
        finance.Bank.Credit = 1_034;
        manager.SetMoney(1_000_000);
        game.Finances.FinanceDay = -1;
        finance.InterestAccrualThirds = 0;
        finance.ManagerLoanAccrualThirds = 0;

        game.AdvanceFinanceTo(0);

        Assert.Equal(-(3_102 * 4 / 100) / 31, finance.InterestAccrualThirds);
        Assert.Equal(-4, finance.InterestAccrualThirds);
    }

    /// <summary>
    /// A706 bis zum Saisonwechsel (30. April, Monatsabschluss), Spieler1 (EV LANDSHUT): Zinskonto im HOK 4.200 Drittel, dazu
    /// 16 Tagesabschlüsse (15.–30. April) zu (2.100 + 1.000) · 3 / 31 = 300 Drittel → 9.000 Drittel = 3.000 DM gebucht
    /// (Zinsen + Manager-Kredite). Getrennt geteilt waren es 16 · 299 → 2.994 DM.
    /// </summary>
    [GameDataFact]
    public void A706_SeasonEnd_InterestMatchesOriginal()
    {
        var (game, save) = RunA706ToSeasonEnd();
        var finance = game.Finance(game.Managers[0]);
        Assert.Equal(4_200, BitConverter.ToInt32(save.Block("02A0"), 0));

        Assert.Equal(4_200 + 16 * 300,
            finance.Book.CurrentThirds(FinanceCategory.Zinsen) + finance.Book.CurrentThirds(FinanceCategory.ManagerKredite));
    }

    /// <summary>
    /// Kontostand A706 zum Saisonwechsel: Das Original zeigt im Fenster „Ereignisse“ 745.479 DM
    /// (<c>pixel_saisonende_ereignisse_spieler1</c>, Referenz-Repo). In Drittel-DM: Konto 2.849.568 − Gehälter 470.700 − Grundausgaben
    /// und Unterhalt 273.350 + Grundeinnahmen 27.195 + Werbung 94.726 + Zinskonto 9.000 = 2.236.439 → 745.479 DM (Anzeige / 3).
    /// In ganzen DM rundete das Remake Unterhalt (91.116⅔ → 91.116) und Werbung (31.575⅓ → 31.575) je für sich und kam auf 745.480.
    /// </summary>
    [GameDataFact]
    public void A706_SeasonEnd_MoneyMatchesOriginal()
    {
        var (game, _) = RunA706ToSeasonEnd();

        Assert.Equal(2_236_439, game.Managers[0].MoneyThirds);
        Assert.Equal(745_479, game.Managers[0].Money);
    }

    private static (GameState Game, OriginalSaveGame Save) RunA706ToSeasonEnd()
    {
        var path = OriginalImportTests.OriginalSave("A706.HOK");
        var game = HokCompare.Import(path, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), HokCompare.DefaultSeed);
        Assert.Equal("EV LANDSHUT", game.Clubs[game.Managers[0].ClubIndex].Name);
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 200, "Saisonende nicht erreicht");
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        return (game, OriginalSaveGame.Read(File.ReadAllBytes(path)));
    }
}
