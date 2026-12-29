using EishockeyManager.Tests.Support;
using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="TransferActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogTransferTests
{
    private static TransferMarket Market(GameState game) => game.Transfers.TransferMarket;

    private static GameState Listed()
    {
        var game = Game();
        Assert.Equal(TransferResult.Accepted, Market(game).Offer(game, game.ActiveManager, Forward(OwnClub(game))));
        return game;
    }

    /// <summary>Stand mit einem Gebot auf den Spieler des ersten Managers (Zeitleiste, Abbruch nach 500 Tagen).</summary>
    private static readonly Lazy<byte[]> WithBid = new(() =>
    {
        var game = Listed();
        for (var day = 0; Market(game).Bids.All(b => b.Listing.Seller != game.Managers[0]) && day < 500; day++)
            game.Continue();
        game.CurrentManager = 0;
        Assert.Contains(Market(game).Bids, b => b.Listing.Seller == game.Managers[0]);
        return SaveGame.Save(game);
    });

    private static GameState LoadWithBid() => SaveGame.Load(WithBid.Value).Game!;

    private static TransferBid OwnBid(GameState game) => Market(game).Bids.First(b => b.Listing.Seller == game.ActiveManager);

    private static TransferListing Computer(GameState game) => Market(game).Listings.First(l =>
        l.Seller is null && !l.IsFreeAgent && !TransferMarket.IsLocked(game, game.ActiveManager, l));

    /// <summary>Eintrag des zweiten Managers.</summary>
    private static GameState ListedByOther()
    {
        var game = Game();
        Assert.Equal(TransferResult.Accepted, Market(game).Offer(game, game.Managers[1], Forward(game.Clubs[5])));
        return game;
    }

    private static GameState WithUnsolicitedOffer()
    {
        var game = Game();
        Forward(OwnClub(game)).SetUnsolicitedOffer(game.Clubs.First(c => !game.Seasons.IsClubManaged(c.Index)));
        return game;
    }

    private static Player OfferedPlayer(GameState game) => OwnClub(game).Players.First(p => p.UnsolicitedOffer is not null);

    /// <summary>Stand am Saisonende: Der Vertrag eines Spielers des zweiten Managers ist ausgelaufen.</summary>
    private static GameState WithRenewal()
    {
        var game = Game();
        var player = Forward(game.Clubs[5]);
        player.With(contractYears: 0, notice: ContractNotice.Offered, noticeYears: 1);
        Assert.Contains(player, game.Transfers.PendingRenewals(game.Managers[1]));
        return game;
    }

    private static Player Pending(GameState game) => game.Transfers.PendingRenewals(game.Managers[1])[0];

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.RollBid))]
    public void RollBid() => SameAsKernel(LoadWithBid, OwnBid,
        (game, bid) => { Market(game).RollBid(game, bid); return OwnBid(game).Amount; },
        (actions, bid) => { actions.Transfers.RollBid(bid); return OwnBid(actions.View.Game).Amount; });

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.AcceptBid))]
    public void AcceptBid() => SameAsKernel(LoadWithBid, OwnBid, (game, bid) => Market(game).Accept(game, bid),
        (actions, bid) => actions.Transfers.AcceptBid(bid));

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.DeclineBid))]
    public void DeclineBid() => SameAsKernel(LoadWithBid, OwnBid, (game, bid) => { Market(game).Decline(game, bid); return null; },
        (actions, bid) => { actions.Transfers.DeclineBid(bid); return null; });

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.Offer))]
    public void Offer() => SameAsKernel(() => Game(), game => Forward(OwnClub(game)),
        (game, player) => Market(game).Offer(game, game.ActiveManager, player), (actions, player) => actions.Transfers.Offer(player));

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.Withdraw))]
    public void Withdraw() => SameAsKernel(Listed, game => Market(game).Listings.First(l => l.Seller == game.ActiveManager),
        (game, listing) => Market(game).Withdraw(listing, game), (actions, listing) => actions.Transfers.Withdraw(listing));

    /// <summary>Leihe zum verlangten Preis; das Ergebnis samt Folgefragen als Werte.</summary>
    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.Bid))]
    public void Bid() => SameAsKernel(() => Game(), Computer,
        (game, listing) =>
        {
            var result = Market(game).Bid(game, game.ActiveManager, listing, listing.LoanFee, true, out var purchase, out var subsidy, out var question);
            return (result, purchase?.Offer, subsidy?.Amount, question?.Offer);
        },
        (actions, listing) =>
        {
            var (result, purchase, subsidy, question) = actions.Transfers.Bid(listing, listing.LoanFee, true);
            return (result, purchase?.Offer, subsidy?.Amount, question?.Offer);
        });

    private static SellerQuestion Question(GameState game)
    {
        var listing = Market(game).Listings.First(l => l.Seller == game.Managers[1]);
        return new SellerQuestion(listing, game.Managers[0], game.Managers[1], listing.LoanFee, Loan: true);
    }

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.AnswerSeller))]
    public void AnswerSeller()
    {
        foreach (var accept in new[] { true, false })
            SameAsKernel(ListedByOther, Question,
                (game, question) =>
                {
                    var result = Market(game).AnswerSeller(game, question, accept, out var purchase, out var subsidy);
                    return (result, purchase?.Offer, subsidy?.Amount);
                },
                (actions, question) =>
                {
                    var (result, purchase, subsidy) = actions.Transfers.AnswerSeller(question, accept);
                    return (result, purchase?.Offer, subsidy?.Amount);
                });
    }

    private static TransferPurchase Purchase(GameState game)
    {
        var listing = Computer(game);
        return new TransferPurchase(listing, game.ActiveManager, listing.Price, 1, Contracts.ValueSalary(game, game.ActiveManager, listing.Player));
    }

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.Sign))]
    public void Sign() => SameAsKernel(() => Game(), Purchase,
        (game, purchase) => ((NegotiationResult?)Market(game).Sign(game, purchase, purchase.Fields, false, out var subsidy), subsidy?.Amount),
        (actions, purchase) =>
        {
            var (result, subsidy) = actions.Transfers.Sign(purchase, purchase.Fields, false);
            Assert.Equal(NegotiationResult.Accepted, result);
            return (result, subsidy?.Amount);
        });

    /// <summary>„Abbruch“ (ohne Felder) sperrt den Markt-Platz.</summary>
    [Fact]
    public void Sign_Cancelled() => SameAsKernel(() => Game(), Purchase,
        (game, purchase) => { Market(game).CancelPurchase(game, purchase); return purchase.Listing.RejectedBy; },
        (actions, purchase) => { Assert.Null(actions.Transfers.Sign(purchase, null, false).Result); return actions.View.Game.Find(purchase.Listing)!.RejectedBy; });

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.AcceptSponsorSubsidy))]
    public void AcceptSponsorSubsidy() => SameAsKernel(() => Game(), game => new SponsorSubsidyOffer(game.ActiveManager, 12_300),
        (game, offer) => { game.Transfers.AcceptSponsorSubsidy(offer); return null; },
        (actions, offer) => { actions.Transfers.AcceptSponsorSubsidy(offer); return null; });

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.OpenUnsolicitedOffer))]
    public void OpenUnsolicitedOffer() => SameAsKernel(WithUnsolicitedOffer, OfferedPlayer,
        (game, player) => game.Transfers.OpenUnsolicitedOffer(game.ActiveManager, player)!.Amount,
        (actions, player) => actions.Transfers.OpenUnsolicitedOffer(player)!.Amount);

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.AcceptUnsolicitedOffer))]
    public void AcceptUnsolicitedOffer() => SameAsKernel(WithUnsolicitedOffer,
        game => new UnsolicitedOffer(game.ActiveManager, OfferedPlayer(game), OfferedPlayer(game).UnsolicitedOffer!, 45_600),
        (game, offer) => game.Transfers.AcceptUnsolicitedOffer(offer), (actions, offer) => actions.Transfers.AcceptUnsolicitedOffer(offer));

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.SearchTalent))]
    public void SearchTalent() => SameAsKernel<object?>(() => Game(), _ => null, (game, _) => TalentScout.Search(game, game.ActiveManager),
        (actions, _) => actions.Transfers.SearchTalent());

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.NegotiateRenewal))]
    public void NegotiateRenewal() => SameAsKernel(WithRenewal, Pending,
        (game, player) => game.Transfers.NegotiateRenewal(game.Managers[1], player, 1, 0, false, true)?.Result,
        (actions, player) => actions.Transfers.NegotiateRenewal(1, player,
            Contracts.EnterYears(actions.View.Game, actions.View.Game.Managers[1], player, Contracts.OpenFields(player), 1), false)?.Result);

    [Fact, CatalogAction(typeof(TransferActions), nameof(TransferActions.CancelRenewal))]
    public void CancelRenewal() => SameAsKernel(WithRenewal, Pending,
        (game, player) => game.Transfers.CancelRenewal(game.Managers[1], player)?.Stays,
        (actions, player) => actions.Transfers.CancelRenewal(1, player)?.Stays);

    /// <summary>
    /// Ein entlassener Manager behält seine Vereinsnummer: Der Manager am Zug mit demselben Verein bleibt er selbst, die Aktion bucht nicht
    /// beim entlassenen.
    /// </summary>
    [Fact]
    public void Verweis_AufManagerMitGleicherVereinsnummer_BleibtErSelbst()
    {
        var game = Game();
        game.Managers[0].SetClubIndex(game.Managers[1].ClubIndex);
        var (first, second) = (game.Managers[0].Money, game.Managers[1].Money);
        new GameSession(game).Actions.Transfers.AcceptSponsorSubsidy(new SponsorSubsidyOffer(game.Managers[1], 1_000));
        Assert.Equal((first, second + 1_000), (game.Managers[0].Money, game.Managers[1].Money));
    }
}
