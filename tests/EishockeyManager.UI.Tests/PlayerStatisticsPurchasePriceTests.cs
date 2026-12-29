using EishockeyManager.Tests.Support;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Statistics;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// A360: Das Spielerdaten-Fenster aus der
/// Spielerstatistik zeigt im Feld „Kaufpreis“ den Kaufpreis des Kaderplatzes (+0x2C, <see cref="Player.PurchasePrice"/>),
/// nicht den Spielerwert.
/// </summary>
public class PlayerStatisticsPurchasePriceTests
{
    [GameDataFact]
    public void OpenPlayerData_ShowsPurchasePrice()
    {
        var game = CreateGame();
        var manager = game.Managers[0];
        var player = game.Clubs[manager.ClubIndex].Players[0];
        player.SetPurchasePrice(123_456);
        var info = new PlayerInfoPopup();

        Assert.True(PlayerStatisticsScreen.OpenPlayerData(info, game, player));
        Assert.Same(player, info.Player);
        Assert.Equal(123_456, info.Price);
    }

    /// <summary>
    /// Spieler der Transferliste öffnen das Fenster ebenfalls ([ORIGINAL] em.exe Datei 0x26BA8–0x26C1F sucht nach den Managerkadern in Satz 4):
    /// Listenpreis, Gehalt nie sichtbar. Wer in keinem von beiden steht, bleibt ohne Folge.
    /// </summary>
    [GameDataFact]
    public void OpenPlayerData_FindsPlayersOnTheTransferList()
    {
        var game = CreateGame();
        var info = new PlayerInfoPopup();
        var listings = game.Transfers.TransferMarket.Listings.Where(l => l.Seller is null).ToList();
        Assert.NotEmpty(listings);
        foreach (var listing in listings)
        {
            Assert.True(PlayerStatisticsScreen.OpenPlayerData(info, game, listing.Player));
            Assert.Same(listing.Player, info.Player);
            Assert.Equal(listing.Price, info.Price);
            Assert.False(info.Context.ShowSalary);
            info.Close();
        }
        var other = game.Clubs[(game.Managers[0].ClubIndex + 1) % 36].Players.First(p => listings.All(l => l.Player != p));
        Assert.False(PlayerStatisticsScreen.OpenPlayerData(info, game, other));
        Assert.False(info.Visible);
    }

    /// <summary>Auch ein Marktspieler, der vom eigenen Verein kommt, gehört ihm dort nicht mehr: Das Gehalt bleibt verborgen.</summary>
    [GameDataFact]
    public void OpenPlayerData_OwnPlayerOnTheTransferList_HidesSalary()
    {
        var game = CreateGame();
        var manager = game.Managers[0];
        var market = game.Transfers.TransferMarket;
        var player = game.Clubs[manager.ClubIndex].Players.First(p => !p.OnLoan && p.UnsolicitedOffer is null);
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, player));
        Assert.Equal(manager.ClubIndex, market.ListingOf(player)!.From.Index);
        var info = new PlayerInfoPopup();
        Assert.True(PlayerStatisticsScreen.OpenPlayerData(info, game, player));
        Assert.False(info.Context.ShowSalary);
    }

    /// <summary>Zeilenklicks zählen nur mit der Maus im Fenster, x 30–294 ([ORIGINAL] Datei 0x26ADA–0x26B0E, 0x0B0E6).</summary>
    [GameDataFact]
    public void RowClick_CountsOnlyInsideTheWindow()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var club = game.Clubs[game.Managers[0].ClubIndex];
        club.Players.First(p => p.Role == Formats.PlayerRole.Forward).SetGoals(50);
        var screen = new PlayerStatisticsScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        var row = screen.Layout(game).Rows.First(r => club.Players.Contains(r.Entry.Player));
        foreach (var (x, opens) in new[] { (29, false), (30, true), (294, true), (295, false) })
        {
            d.Click(x, row.Baseline);
            Assert.Equal(opens, screen.Info.Visible);
            screen.Info.Close();
        }
    }

    private static GameState CreateGame()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        return d.Host.View.Game;
    }
}
