using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Meldung beim Gebot eines Vereins auf einen eigenen Spieler auf dem Markt und Datumswurf jeder Nachricht.
/// [ORIGINAL] Tagesablauf 0x07169, Datei 0x07355–0x073C2: nach dem Angebotswurf setzt das Original Bit 0x80, wählt den Verein
/// (0x059B8) und legt die Meldung „&lt;Verein&gt; ist an &lt;Spieler&gt; interessiert.“ an (0x4B2F6, Aufruf 0x073AB), ihre Nummer
/// in Pool +0x1E. Die Antwort im Angebotsfenster (Datei 0x4740B–0x47428) und der Verfall (Datei 0x07227–0x0726A) löschen sie
/// (0x4B270). 0x4B2F6 zieht als Erstes random(0, 3) (Datei 0x4B33E). Vorher rot: kein Gebot erzeugte eine Meldung, und keine
/// Meldung zog den Datumswurf.
/// </summary>
public class MarktGebotMeldungTests
{
    private static (GameState Game, TransferListing Listing) Listed()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var player = game.Clubs[manager.ClubIndex].Players.First(q => q.Role == PlayerRole.Forward);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, player));
        return (game, game.Transfers.TransferMarket.ListingOf(player)!);
    }

    private static TransferBid FirstBid(GameState game, TransferListing listing)
    {
        TestSeason.RunUntil(game, () => game.Transfers.TransferMarket.Bids.Any(b => b.Listing == listing));
        return game.Transfers.TransferMarket.Bids.Single(b => b.Listing == listing);
    }

    private static List<Message> MessagesAbout(GameState game, Player player) =>
        game.Managers.SelectMany(m => game.Finances.Inbox(m)).Where(m => ReferenceEquals(m.Player, player)).ToList();

    [Fact]
    public void Gebot_LegtMeldungBeimVerkaeuferAn()
    {
        var (game, listing) = Listed();
        var bid = FirstBid(game, listing);

        var message = Assert.Single(game.Finances.Inbox(listing.Seller!), m => ReferenceEquals(m.Player, listing.Player));
        Assert.Equal(UnsolicitedOfferRules.MessageText(bid.Buyer, listing.Player), message.Lines);
        Assert.True(game.Finances.HasMessageAbout(listing.Player));
    }

    [Fact]
    public void Ablehnen_LoeschtMeldung()
    {
        var (game, listing) = Listed();
        var bid = FirstBid(game, listing);

        game.Transfers.TransferMarket.Decline(game, bid);

        Assert.Empty(MessagesAbout(game, listing.Player));
        Assert.DoesNotContain(bid, game.Transfers.TransferMarket.Bids);
    }

    [Fact]
    public void Annehmen_LoeschtMeldung()
    {
        var (game, listing) = Listed();
        var bid = FirstBid(game, listing);

        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Accept(game, bid));

        Assert.Empty(MessagesAbout(game, listing.Player));
    }

    [Fact]
    public void Verfall_LoeschtGebotUndMeldung()
    {
        var (game, listing) = Listed();
        var bid = FirstBid(game, listing);

        TestSeason.RunUntil(game, () => !game.Transfers.TransferMarket.Bids.Contains(bid));

        Assert.Contains(listing, game.Transfers.TransferMarket.Listings);
        // Ein späteres Gebot desselben Laufs darf schon wieder eine Meldung haben; die alte ist weg.
        var open = game.Transfers.TransferMarket.Bids.Where(b => b.Listing == listing).ToList();
        Assert.Equal(open.Count, MessagesAbout(game, listing.Player).Count);
    }

    [Fact]
    public void OffeneMeldung_VerhindertWeiteresGebot()
    {
        var (game, listing) = Listed();
        var bid = FirstBid(game, listing);
        // Gebot ohne Antwort aus dem Speicher nehmen, Meldung bleibt: Pool +0x1E ≠ 0 sperrt weitere Gebote (Datei 0x07341–0x07353).
        game.Transfers.TransferMarket.Decline(game, bid);
        game.Finances.NotifyAbout(listing.Seller!, listing.Player, "offen");
        for (var i = 0; i < 200; i++)
            game.Transfers.TransferMarket.CatchUpManagerDay(game, listing.Seller!);
        Assert.DoesNotContain(game.Transfers.TransferMarket.Bids, b => b.Listing == listing);
    }

    [Fact]
    public void Nachricht_ZiehtDatumswurf_AuchBeiVollemSpeicher()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        for (var i = 0; i <= FinanceModule.MessageCapacity; i++)
        {
            using var log = Draws.Record();
            game.Finances.Notify(manager, $"Meldung {i}");
            var draw = Assert.Single(log.Entries);
            Assert.Equal((DrawSource.Rand, 0, 3), (draw.Source, draw.Low, draw.High));
        }
        Assert.Equal(FinanceModule.MessageCapacity, game.Finances.MessagesStored);
    }

    [Fact]
    public void MeldungNichtSpielfaehig_ZiehtNicht()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        game.Finances.NotifyUndated(game.ActiveManager, "nicht spielfähig");
        Assert.Empty(log.Entries);
    }
}
