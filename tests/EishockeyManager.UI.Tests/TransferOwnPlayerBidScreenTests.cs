using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Über die Oberfläche: Ein Gebot für einen eigenen Spieler auf dem Markt
/// erscheint im Angebotsfenster 0x491F9 mit Argument 0 (Aufruf 0x473FF): „Behalten“ / „Verkaufen“, unter „ABLÖSESUMME :“ der
/// Rest Angebot − Angebot / 7 · Restlaufzeit (0x49332), der beim Verkauf gutgeschrieben wird. Vorher eine Rückfrage mit vollem
/// Betrag.
/// </summary>
public class TransferOwnPlayerBidScreenTests
{
    private static (ScreenDriver Driver, TransferScreen Screen, TransferBid Bid) OpenBid()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var player = club.Players.OrderByDescending(p => p.Condition + p.Technique)
            .First(p => p.Role == PlayerRole.Forward && TransferMarket.CanLeave(club, p));
        player.ContractYears = 2;
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, player));
        for (var day = 0; day < 300 && game.Transfers.TransferMarket.Bids.Count == 0 && game.Seasons.Phase == SeasonPhase.Running; day++)
            game.Seasons.Continue(); // Zeitleiste: Angebotswurf am Takttag (GameState.DailyRunMarket)
        var bid = Assert.Single(game.Transfers.TransferMarket.Bids);
        d.OpenTile("Transfer");
        var screen = Assert.IsType<TransferScreen>(d.Host.Current);
        // A731: Öffnen zeigt kein Fenster; erst das Anklicken würfelt die Höhe und öffnet es (Datei 0x47347).
        Assert.Null(screen.Dialog);
        Assert.False(bid.IsRolled);
        var buy = TransferScreen.EntryBuy(game.Transfers.TransferMarket.Listings.ToList().IndexOf(bid.Listing));
        d.Click(buy.X + 3, buy.Y + 3);
        Assert.True(bid.IsRolled);
        return (d, screen, bid);
    }

    [GameDataFact]
    public void MarketBid_OpensOfferWindow_SellCreditsFee()
    {
        var (d, screen, bid) = OpenBid();
        var game = d.Host.View.Game;
        var manager = game.ActiveManager;
        var dialog = Assert.IsType<TransferDialog>(screen.Dialog);
        Assert.Equal(TransferDialog.DialogKind.Bid, dialog.Kind);
        Assert.True(dialog.IsOfferWindow);
        Assert.False(dialog.IsQuestion);
        Assert.Equal(0x0B, dialog.CancelButton.X); // „Behalten“ fest aus dem Code (nicht OfferBox.X + 10) (0x0B | 0x53)
        Assert.Equal(90, dialog.ConfirmButton.X); // „Verkaufen“ (0x5A | 0x53)
        var fee = TransferMarket.TransferFee(bid);
        Assert.Equal((TransferRules.Thirds(bid.Amount) - TransferRules.Thirds(bid.Amount) / 7 * 2) / 3, fee);
        d.Frame(); // zeichnet das Fenster mit Ablösesumme
        // Gutschrift in Drittel-DM (Konto und Ablöse werden erst in der Anzeige auf DM abgeschnitten).
        var money = manager.MoneyThirds;
        d.Click(dialog.ConfirmButton.X + 5, dialog.ConfirmButton.Y + 3);
        Assert.Equal(money + TransferMarket.TransferFeeThirds(bid), manager.MoneyThirds);
        Assert.Contains(bid.Listing.Player, bid.Buyer.Players);
    }

    [GameDataFact]
    public void MarketBid_KeepDeclines()
    {
        var (d, screen, bid) = OpenBid();
        var game = d.Host.View.Game;
        var money = game.ActiveManager.Money;
        var dialog = screen.Dialog!;
        d.Click(dialog.CancelButton.X + 5, dialog.CancelButton.Y + 3);
        Assert.Equal(money, game.ActiveManager.Money);
        Assert.Empty(game.Transfers.TransferMarket.Bids);
        // A380: „Behalten“ lehnt nur das Gebot ab (Datei 0x47433); der Spieler bleibt auf der Liste, außerhalb des Kaders.
        Assert.DoesNotContain(bid.Listing.Player, game.Clubs[game.ActiveManager.ClubIndex].Players);
        Assert.Same(bid.Listing, game.Transfers.TransferMarket.ListingOf(bid.Listing.Player));
    }
}
