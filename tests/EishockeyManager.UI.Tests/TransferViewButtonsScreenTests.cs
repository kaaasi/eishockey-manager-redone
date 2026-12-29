using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.UI.Tests;

/// <summary>P aus docs/archiv/reviews/runden-1-2/2026-10-26-pr35-review.md über die echten Knöpfe der Transferansicht.</summary>
public class TransferViewButtonsScreenTests
{
    [GameDataFact]
    public void PR3502_SecondBidBecameInvalid_ShowsMessageAndDoesNotReopenSameBid()
    {
        // Die Probe braucht zwei gleichzeitig offene Gebote; Gebote sind Würfe am Takttag und verfallen wieder. Das hängt an
        // der Saat.
        var d = FlowTests.CreateDriver(seed: 1994);
        d.StartNewGame();
        var game = d.Host.View.Game;
        var market = game.Transfers.TransferMarket;
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        // A380: Mindestbesetzung greift beim Aufsetzen; sechs Verteidiger erlauben zwei Markt-Plätze.
        foreach (var extra in club.Players.Where(p => p.Role == PlayerRole.Defender).Skip(6).ToArray())
        {
            club.WritablePlayers.Remove(extra);
            club.Lineup.Remove(extra);
        }
        Assert.Equal(6, club.Players.Count(p => p.Role == PlayerRole.Defender));
        foreach (var defender in club.Players.Where(p => p.Role == PlayerRole.Defender).Take(2).ToArray())
            Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, defender));
        for (var i = 0; market.Bids.Count(b => b.Listing.Seller == manager) < 2 && i < 500 && game.Seasons.Phase == SeasonPhase.Running; i++)
            game.Continue(); // Zeitleiste: Angebotswurf am Takttag (GameState.DailyRunMarket)
        var bids = market.Bids.Where(b => b.Listing.Seller == manager).ToArray();
        Assert.Equal(2, bids.Length);

        d.OpenTile("Transfer");
        var screen = Assert.IsType<TransferScreen>(d.Host.Current);
        Assert.Null(screen.Dialog); // A731: Öffnen zeigt kein Angebot, erst das Anklicken
        var first = TransferScreen.EntryBuy(market.Listings.ToList().IndexOf(bids[0].Listing));
        d.Click(first.X + 3, first.Y + 3);
        Assert.Same(bids[0], screen.Dialog!.Bid);
        var confirm = screen.Dialog.ConfirmButton;
        d.Click(confirm.X + 5, confirm.Y + 5);
        Assert.Null(screen.Dialog); // das Original kehrt nach der Antwort in die Liste zurück (kein Kettenfenster)
        var second = TransferScreen.EntryBuy(market.Listings.ToList().IndexOf(bids[1].Listing));
        d.Click(second.X + 3, second.Y + 3);
        Assert.Same(bids[1], screen.Dialog!.Bid); // nächstes Gebot

        // Ungültig wird das zweite Gebot, weil der Spieler inzwischen als ausgeliehen gilt (Transfermarket.IsCurrentListing). Der
        // Aufbau bleibt speicherbar: Aktionen der Oberfläche sichern vorher einen Rückfallpunkt (SaveGame.Save), ein Spieler in zwei
        // Kadern wäre dort ein Fehler.
        var player = bids[1].Listing.Player;
        player.SetLoan(true, player.Loan);
        var money = manager.Money;
        confirm = screen.Dialog.ConfirmButton;
        d.Click(confirm.X + 5, confirm.Y + 5);

        Assert.True(screen.Message.Visible, "Keine Rückmeldung zum abgelehnten Gebot");
        Assert.Equal(TransferMarket.Message(TransferResult.Impossible), screen.Message.Lines);
        Assert.Null(screen.Dialog); // nicht kommentarlos dasselbe Gebot erneut
        d.Frames(100); // Kurzmeldung 0x0C0B8 ohne Knopf, schließt von selbst (Klick wirkt nicht)
        Assert.False(screen.Message.Visible);
        Assert.Null(screen.Dialog);
        Assert.DoesNotContain(bids[1], market.Bids);
        Assert.Equal(money, manager.Money);
        Assert.Contains(market.Listings, l => l.Player == player);
        Assert.DoesNotContain(player, bids[1].Buyer.Players);
    }
}
