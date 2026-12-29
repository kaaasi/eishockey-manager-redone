using EishockeyManager.Tests.Support;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Bildschirm Finanzen mit den Originaldateien (ohne „gamedata“ übersprungen).</summary>
public class FinanceScreenTests
{
    private static (ScreenDriver Driver, FinanceScreen Screen) Open()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Finanzen");
        return (d, Assert.IsType<FinanceScreen>(d.Host.Current));
    }

    private static void Press(ScreenDriver d, Rect r) => d.Click(r.X + 2, r.Y + 2);

    /// <summary>
    /// Kauf und Verkauf nach em.exe: Klick links in den Streifen wählt „kaufen“ (keine Vorgabe),
    /// Klick auf den Balken setzt Pixel · q (Datei 0x590E0), „+“/„−“ ändern um 1 Stück, Klick in die Buchungszeile bucht.
    /// Rechts ist die Vorgabe der ganze Bestand (Datei 0x5974E).
    /// </summary>
    [GameDataFact]
    public void BuyAndSellStocks_WithBar()
    {
        var (d, screen) = Open();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var price = game.Finances.Stocks.Stocks[1].Price;

        // Unter der vierten Aktie wählt nichts (im Original dort Aktie 5 hinter der Tabelle, Datei 0x59BF2–0x59C35).
        d.Click(20, 238);
        d.Click(20, 239);
        Assert.Equal(FinanceScreen.SelectionKind.None, screen.Selected.Kind);

        var row = FinanceScreen.StockSelectArea(1);
        d.Click(row.X + 10, row.Y + 10);
        Assert.Equal(new FinanceScreen.Selection(FinanceScreen.SelectionKind.Stock, 1), screen.Selected);

        d.Click(60, 92); // linke Hälfte des Streifens: Seite „kaufen“
        Assert.False(screen.ActiveSide);
        Assert.Null(screen.Amount);
        var max = screen.MaxAmount;
        Assert.Equal(me.Money / price, max);

        d.Click(158 - 10, 93); // 10 Pixel links der Mitte
        Assert.Equal(FinanceAmountBar.FromPixels(10, max, stock: true), screen.Amount);
        var count = screen.Amount!.Value + 1;
        Press(d, FinanceScreen.LeftPlus);
        Assert.Equal(count, screen.Amount);
        Press(d, FinanceScreen.LeftArrow);
        Assert.Equal(count, game.Finance(me).Holdings[1].Count);
        // Gebühr 1,5 % auf den Umsatz in Drittel-DM (em.exe Datei 0x5915F ff.).
        var value = 3L * count * price;
        var cost = value + FinanceRules.StockFeeThirds(value);
        Assert.Equal(FinanceRules.StartMoneyThirds(me.Level) - cost, me.MoneyThirds);
        Assert.Equal(FinanceScreen.SelectionKind.None, screen.Selected.Kind); // nach der Buchung ist nichts gewählt
        Assert.Null(screen.ActiveSide);

        d.Click(row.X + 10, row.Y + 10);
        d.Click(230, 92);                 // rechts: Vorgabe = alle Aktien
        Assert.Equal(count, screen.Amount);
        Press(d, FinanceScreen.RightPlus); // mehr als vorhanden geht nicht
        Assert.Equal(count, screen.Amount);
        Press(d, FinanceScreen.RightArrow);
        Assert.Equal(0, game.Finance(me).Holdings[1].Count);
        Assert.Equal(FinanceRules.StartMoneyThirds(me.Level) - cost + value - FinanceRules.StockFeeThirds(value), me.MoneyThirds);
    }

    /// <summary>
    /// Mit einer Auswahl wählt schon das Überfahren des Streifens y 73–100 die Seite samt Hinweis und Vorgabe (Datei 0x59531–0x59ADB, ohne
    /// Prüfung der Taste); ohne Auswahl geschieht nichts. Ein Klick in die Buchungszeile bucht dann sofort.
    /// </summary>
    [GameDataFact]
    public void ActionBar_SelectsSideWhileHovering()
    {
        var (d, screen) = Open();
        var game = d.Host.View.Game;
        var bank = game.Finance(game.ActiveManager).Bank;
        bank.Savings = 30_000;

        d.Move(60, 92);
        Assert.Null(screen.ActiveSide);
        d.Click(95, 30);
        d.Move(60, 72);
        Assert.Null(screen.ActiveSide);
        d.Move(159, 73);
        Assert.False(screen.ActiveSide);
        Assert.Equal(30_000, screen.Amount);
        d.Move(160, 100);
        Assert.True(screen.ActiveSide);
        Assert.Null(screen.Amount);
        d.Move(160, 101);
        Assert.Null(screen.ActiveSide);
        Assert.Equal(FinanceScreen.SelectionKind.Bank, screen.Selected.Kind);

        d.Move(60, 80);
        Assert.Equal(30_000, bank.Savings);
        d.Click(60, 80);
        Assert.Equal(0, bank.Savings);
        Assert.Equal(FinanceScreen.SelectionKind.None, screen.Selected.Kind);
        d.Move(60, 81);
        Assert.Null(screen.ActiveSide);
    }

    /// <summary>Bank: rechts einzahlen mit „+“ in 1.000-DM-Schritten, links holen mit der Vorgabe Sparbuch (Datei 0x59872).</summary>
    [GameDataFact]
    public void Bank_DepositAndWithdraw()
    {
        var (d, screen) = Open();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var bank = game.Finance(me).Bank;

        d.Click(95, 30); // Bankkasten neben dem Bankbild (das Bankbild öffnet das Finanzbuch)
        Assert.Equal(FinanceScreen.SelectionKind.Bank, screen.Selected.Kind);
        d.Click(230, 92);
        Assert.True(screen.ActiveSide);
        Assert.Null(screen.Amount);      // kein Kredit: keine Vorgabe, die Knöpfe wirken erst nach dem Balken
        Press(d, FinanceScreen.RightPlus);
        Assert.Null(screen.Amount);
        d.Click(160, 93);                // Pixel 0: Betrag 0
        Assert.Equal(0, screen.Amount);
        for (var i = 0; i < 30; i++)
            Press(d, FinanceScreen.RightPlus);
        Assert.Equal(30_000, screen.Amount);
        Press(d, FinanceScreen.RightArrow);
        Assert.Equal(30_000, bank.Savings);

        d.Click(95, 30);
        d.Click(60, 92);
        Assert.Equal(30_000, screen.Amount); // Vorgabe: Sparbuch
        for (var i = 0; i < 70; i++)
            Press(d, FinanceScreen.LeftPlus);
        Assert.Equal(100_000, screen.Amount);
        Press(d, FinanceScreen.LeftArrow);
        Assert.Equal(0, bank.Savings);
        Assert.Equal(70_000, bank.Credit);
        Assert.Equal(FinanceRules.StartMoney(me.Level) + 70_000, me.Money);
    }

    [GameDataFact]
    public void Chart_ScrollsToClickedStock()
    {
        var (d, screen) = Open();
        var stock = d.Host.View.Game.Finances.Stocks.Stocks[3];
        var row = FinanceScreen.StockRow(3);
        d.Click(row.X + 10, row.Y + 10);
        Assert.Equal(stock.Price, screen.ViewPrice);
        Assert.True(FinanceScreen.Chart.Contains(FinanceScreen.Chart.X, screen.ChartY(stock.Price)));
    }

    /// <summary>
    /// Befund NB-02: Auch Bank und Mitmanager werden erst per Klick gewählt (em.exe 0x59B2D–0x59BF2, nur bei
    /// gedrückter linker Maustaste), Überfahren ändert die Auswahl nicht.
    /// </summary>
    [GameDataFact]
    public void BankAndPartner_SelectedOnlyByClick()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "M1", Head = 1, ClubIndex = 14 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        d.OpenTile("Finanzen");
        var screen = Assert.IsType<FinanceScreen>(d.Host.Current);
        var partner = FinanceScreen.PartnerBox(1);

        d.Move(partner.X + 10, partner.Y + 10);
        Assert.Equal(FinanceScreen.SelectionKind.None, screen.Selected.Kind); // anfangs nichts gewählt (Datei 0x58A68)
        d.Click(partner.X + 10, partner.Y + 10);
        Assert.Equal(new FinanceScreen.Selection(FinanceScreen.SelectionKind.Manager, 1), screen.Selected);

        d.Move(95, 30);
        Assert.Equal(FinanceScreen.SelectionKind.Manager, screen.Selected.Kind);
        d.Click(95, 30);
        Assert.Equal(FinanceScreen.SelectionKind.Bank, screen.Selected.Kind);
    }

    [GameDataFact]
    public void FinanceBook_OpensFromBookButtonAndCloses()
    {
        var (d, screen) = Open();
        // das Finanzbuch öffnet der eigene Knopf, nicht mehr das Bankbild (Original: Klick wählt nur die Bank).
        d.Click(FinanceScreen.BookButton.X + 5, FinanceScreen.BookButton.Y + 5);
        Assert.IsType<FinanceBookScreen>(d.Host.Current);
        d.Click(10, 10);
        Assert.Same(screen, d.Host.Current);
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }
}
