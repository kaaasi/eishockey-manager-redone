using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Ablauf eines Gebots 0x4710E–0x47B19: Folge der Prüfungen bei vollem Kader, Sperre nach einer gescheiterten Verhandlung, Verein im Poolsatz und
/// offene Meldung des Spielers.
/// </summary>
public class PurchaseRefusalTests
{
    private static (GameState Game, Manager Manager, Club Club, TransferMarket Market, TransferListing Listing) Start(int seed = 3)
    {
        var game = TestGames.Create(seed);
        var manager = game.ActiveManager;
        manager.SetMoney(100_000_000);
        var market = game.Transfers.TransferMarket;
        var listing = market.Listings.First(l => l.FromPool);
        return (game, manager, game.Clubs[manager.ClubIndex], market, listing);
    }

    private static void Fill(Club club)
    {
        while (club.Players.Count < TransferMarket.MaxSquad)
            club.WritablePlayers.Add(new Player { Name = "X", Role = PlayerRole.Forward });
    }

    private static int Draws(GameState game, Action action)
    {
        var state = game.OriginalRandom.Capture();
        action();
        var after = game.OriginalRandom.Capture();
        var probe = OriginalRandom.FromState(state);
        for (var n = 0; n < 50; n++)
        {
            if (probe.Capture() == after)
                return n;
            probe.Next(0, 2);
        }
        return -1;
    }

    /// <summary>[ORIGINAL] Erst die Annahme durch den Spieler (0x472C8), dann das Geld (0x474F0), der volle Kader zuletzt (0x477E7).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FullSquad_IsCheckedLast(bool loan)
    {
        var (game, manager, club, market, listing) = Start();
        Fill(club);
        var asked = loan ? listing.LoanFee : listing.Price;
        TransferResult Bid(long offer) => market.Bid(game, manager, listing, offer, loan, out _);

        var result = TransferResult.Impossible;
        Assert.Equal(1, Draws(game, () => result = Bid(asked / 10)));
        Assert.Equal(TransferResult.Rejected, result);
        Assert.True(TransferMarket.IsLocked(game, manager, listing));
        Assert.Equal(TransferResult.AlreadyRejected, Bid(asked * 2));

        listing.RejectedBy = 0;
        manager.SetMoney(asked);
        Assert.Equal(TransferResult.NotEnoughMoney, Bid(asked * 2));
        manager.SetMoney(100_000_000);
        Assert.Equal(2, Draws(game, () => result = Bid(asked * 2))); // nur die Annahme (0x4991D), kein Wurf des neuen Platzes
        Assert.Equal(TransferResult.SquadFull, result);
        Assert.False(TransferMarket.IsLocked(game, manager, listing));
        Assert.DoesNotContain(listing.Player, club.Players);
        Assert.Equal(100_000_000, manager.Money);
    }

    /// <summary>[ORIGINAL] 0x47A9A → 0x47AC8: Nach einer gescheiterten Verhandlung ist der Markt-Platz gesperrt, auch nach „Abbruch“.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedContract_LocksTheListing(bool cancel)
    {
        var (game, manager, _, market, listing) = Start();
        Assert.Equal(TransferResult.Accepted, market.Bid(game, manager, listing, listing.Price * 2, loan: false, out var purchase));
        Assert.False(TransferMarket.IsLocked(game, manager, listing));

        if (cancel)
            market.CancelPurchase(game, purchase!);
        else
            Assert.Equal(NegotiationResult.TooLong, market.Sign(game, purchase!, 5, 0, insured: false, demandFilled: false));

        Assert.Equal(0x80 | 1 << game.Managers.ToList().IndexOf(manager), listing.RejectedBy);
        Assert.Equal(TransferResult.AlreadyRejected, market.Bid(game, manager, listing, listing.Price * 2, loan: false, out _));
        Assert.Equal(100_000_000, manager.Money);
    }

    /// <summary>[ORIGINAL] Beim Kauf von einem Manager ([bp−0x12] = 1, 0x47A8F) bleibt der Platz frei für das nächste Gebot.</summary>
    [Fact]
    public void FailedContract_WithManagerAsSeller_DoesNotLock()
    {
        var (game, seller, listing) = OwnListing();
        var buyer = game.Managers[1];
        var market = game.Transfers.TransferMarket;
        Assert.Equal(TransferResult.SellerAsked, market.Bid(game, buyer, listing, listing.Price, false, out _, out _, out var question));
        Assert.Equal(TransferResult.Accepted, market.AnswerSeller(game, question!, accept: true, out var purchase, out _));

        market.CancelPurchase(game, purchase!);

        Assert.Equal(0, listing.RejectedBy);
        Assert.Contains(listing, market.Listings);
        _ = seller;
    }

    private static TransferBid OpenBid(GameState game, Manager seller, TransferListing listing)
    {
        var buyer = game.Clubs.First(c => c.League is not null && !game.Seasons.IsClubManaged(c.Index));
        var bid = new TransferBid(listing, buyer, 90_000);
        Field<TransferBid>(game.Transfers.TransferMarket, "_bids").Add(bid);
        game.Finances.NotifyAbout(seller, listing.Player, UnsolicitedOfferRules.MessageText(buyer, listing.Player));
        Assert.True(game.Finances.HasMessageAbout(listing.Player));
        return bid;
    }

    /// <summary>
    /// [ORIGINAL] Ein gescheiterter Kauf löscht die offene Meldung des Spielers (0x47A51 → 0x42617), das Gebot eines Computervereins bleibt. Ohne
    /// Meldung verfällt es nicht (0x07242), verhindert aber auch kein neues (0x0734E): Das neue ersetzt es (0x07355–0x073C2).
    /// </summary>
    [Fact]
    public void FailedContract_WithManagerAsSeller_NewBidReplacesTheSilentOne()
    {
        var (game, seller, listing) = OwnListing();
        var market = game.Transfers.TransferMarket;
        var old = OpenBid(game, seller, listing);
        market.Bid(game, game.Managers[1], listing, listing.Price, false, out _, out _, out var question);
        Assert.Equal(TransferResult.Accepted, market.AnswerSeller(game, question!, accept: true, out var purchase, out _));

        market.CancelPurchase(game, purchase!);

        Assert.False(game.Finances.HasMessageAbout(listing.Player));
        Assert.Same(old, Assert.Single(market.Bids));
        for (var n = 0; n < 2_000 && !game.Finances.HasMessageAbout(listing.Player); n++)
        {
            Assert.Same(old, Assert.Single(market.Bids)); // verfällt ohne Meldung nicht
            game.DailyRunMarket(game.CurrentDay, seller);
        }
        Assert.True(game.Finances.HasMessageAbout(listing.Player), "kein neues Gebot");
        var bid = Assert.Single(market.Bids);
        Assert.NotSame(old, bid);
        Assert.False(bid.IsRolled); // Höhe erst beim Anklicken (0x47347)
    }

    /// <summary>[ORIGINAL] 0x425B6: Mit dem Markt-Platz fällt beim Verkauf an einen Manager auch die Meldung zum Gebot eines Computervereins.</summary>
    [Fact]
    public void SaleToAManager_DropsTheOpenMessage()
    {
        var (game, seller, listing) = OwnListing();
        var market = game.Transfers.TransferMarket;
        OpenBid(game, seller, listing);

        Assert.Equal(TransferResult.Accepted, market.Buy(game, game.Managers[1], listing, listing.Price, loan: false));

        Assert.False(game.Finances.HasMessageAbout(listing.Player));
        Assert.Empty(market.Bids);
    }

    /// <summary>[ORIGINAL] Der verkaufende Manager wird gefragt, bevor der volle Kader des Käufers auffällt (0x4773E vor 0x477E7).</summary>
    [Fact]
    public void FullSquad_SellerIsAskedFirst()
    {
        var (game, _, listing) = OwnListing();
        var buyer = game.Managers[1];
        Fill(game.Clubs[buyer.ClubIndex]);
        var market = game.Transfers.TransferMarket;
        Assert.Equal(TransferResult.SellerAsked, market.Bid(game, buyer, listing, listing.Price, false, out _, out _, out var question));
        Assert.Equal(TransferResult.SquadFull, market.AnswerSeller(game, question!, accept: true, out _, out _));
        Assert.Equal(0, listing.RejectedBy);
    }

    private static (GameState Game, Manager Seller, TransferListing Listing) OwnListing()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2, Level = 3 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 5, Level = 3 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        foreach (var m in game.Managers)
            m.SetMoney(100_000_000);
        var seller = game.Managers[0];
        var p = game.Clubs[seller.ClubIndex].Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, seller, p));
        return (game, seller, game.Transfers.TransferMarket.ListingOf(p)!);
    }

    private static List<T> Field<T>(TransferMarket market, string name) =>
        (List<T>)typeof(TransferMarket).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(market)!;

    private static PoolSlot SlotOf(GameState game, Player p) => game.Transfers.TransferMarket.Pool.Single(s => s.Player == p);

    /// <summary>[ORIGINAL] 0x42F95: Kauf und Leihe tragen den Verein des Managers in den Poolsatz ein, ein Verkauf den Käufer (0x4745B).</summary>
    [Fact]
    public void PoolRecord_CarriesTheNewClub()
    {
        var (game, manager, club, market, listing) = Start();
        Assert.NotEqual(club.Index, SlotOf(game, listing.Player).Club);
        Assert.Equal(TransferResult.Accepted, market.Buy(game, manager, listing, listing.Price * 2, loan: false));
        Assert.Equal((club.Index, PoolOwner.Taken), (SlotOf(game, listing.Player).Club, SlotOf(game, listing.Player).Owner));

        var second = market.Listings.First(l => l.FromPool);
        Assert.Equal(TransferResult.Accepted, market.Buy(game, manager, second, second.LoanFee * 2, loan: true));
        Assert.Equal(club.Index, SlotOf(game, second.Player).Club);

        var sold = listing.Player;
        sold.SetPurchasePrice(0);
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, sold));
        var buyer = game.Clubs.First(c => c.League is not null && !game.Seasons.IsClubManaged(c.Index));
        var bid = new TransferBid(market.ListingOf(sold)!, buyer, 90_000);
        Field<TransferBid>(market, "_bids").Add(bid);
        Assert.Equal(TransferResult.Accepted, market.Accept(game, bid));
        Assert.Equal(buyer.Index, SlotOf(game, sold).Club);
    }

    /// <summary>
    /// Ein Marktspieler, dessen Poolsatz schon den eigenen Verein trägt, lässt sich leihen; am Saisonende ist er frei wie jede Leihe vom Markt
    /// ([ORIGINAL] Pool +0x1A = 4, 0x275F1–0x275FF). Ebenso einer aus dem Verein eines Mitmanagers: Er geht nicht in dessen Kader.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void MarketLoan_OfAPlayerWithAManagerClub_EndsFree(int origin)
    {
        var (game, borrower, _) = OwnListing();
        var market = game.Transfers.TransferMarket;
        var home = game.Clubs[game.Managers[origin].ClubIndex];
        Player player = null!;
        using (SeasonEndArrange.Before(g =>
        {
            var old = market.Listings.First(l => l.FromPool);
            player = old.Player;
            var listing = new TransferListing { Player = player, From = home, Price = old.Price, FromPool = true };
            var listings = Field<TransferListing>(market, "_listings");
            listings[listings.IndexOf(old)] = listing;
            borrower.SetMoney(100_000_000);
            Assert.Equal(TransferResult.Accepted, market.Buy(g, borrower, listing, listing.LoanFee * 2, loan: true));
            Assert.Equal((home, true), (player.Loan!.Origin, player.Loan.FromMarket));
            Assert.Equal(game.Clubs[borrower.ClubIndex].Players.Count + market.OwnListingsOutsideSquad(game.Clubs[borrower.ClubIndex]).Count(),
                game.Finances.OwnedPlayers(borrower));
            Assert.Empty(g.Squads.ValidatePlayerIdentity());
            player.With(injuredGames: 40, suspendedGames: 3); // führt nur der Kaderplatz
        }))
            LifecycleRegressionTests.FinishSeason(game);
        Assert.Equal((0, 0), (player.InjuredGames, player.SuspendedGames));
        game.Seasons.StartNextSeason();

        Assert.Null(player.Loan);
        Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(player));
        Assert.Contains(market.Pool, s => s.Player == player && s.Owner != PoolOwner.Taken);
    }

    /// <summary>
    /// Leihe zwischen Managern: Der Poolsatz trägt den Verein des Entleihers (0x42F95), nach der Rückkehr am Saisonende (0x2758B → 0x42CB1)
    /// wieder den des Verleihers.
    /// </summary>
    [Fact]
    public void LoanBetweenManagers_PoolClubFollowsThePlayer()
    {
        TransferListing listing = null!;
        var (game, seller, _) = OwnListing();
        var (borrower, market) = (game.Managers[1], game.Transfers.TransferMarket);
        using (SeasonEndArrange.Before(g =>
        {
            var p = g.Clubs[seller.ClubIndex].Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
            p.SetContractYears(3);
            Assert.Equal(TransferResult.Accepted, market.Offer(g, seller, p));
            listing = market.ListingOf(p)!;
            borrower.SetMoney(100_000_000);
            Assert.Equal(TransferResult.Accepted, market.Buy(g, borrower, listing, listing.LoanFee, loan: true));
            Assert.False(p.Loan!.FromMarket);
            Assert.Equal(borrower.ClubIndex, SlotOf(g, p).Club);
        }))
            LifecycleRegressionTests.FinishSeason(game);

        Assert.Contains(listing.Player, game.Clubs[seller.ClubIndex].Players);
        Assert.Equal(seller.ClubIndex, SlotOf(game, listing.Player).Club);
    }

    /// <summary>[ORIGINAL] 0x425B6: Mit dem Kaderplatz fällt die offene Meldung; sonst verhinderte sie jedes Gebot auf den Spieler.</summary>
    [Fact]
    public void Offer_DropsTheOpenMessage()
    {
        var (game, manager, club, market, _) = Start(4);
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        p.With(contractYears: 1, notice: ContractNotice.Offered, noticeYears: 2);
        game.Finances.NotifyAbout(manager, p, SquadRules.OfferText(p, 2));

        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, p));

        Assert.False(game.Finances.HasMessageAbout(p));
        Assert.Equal(ContractNotice.Offered, p.Notice); // +0x18 zieht mit dem Platz um (0x470C4)
        for (var n = 0; n < 2_000 && market.Bids.Count == 0; n++)
            market.CatchUpManagerDay(game, manager);
        Assert.NotEmpty(market.Bids);
    }

    private static void Run(GameState game, Manager manager, Player keep, int times)
    {
        for (var n = 0; n < times; n++)
        {
            keep.SetInjuredGames(0);
            game.Transfers.AnnounceContractEnds(game.CurrentDay, manager);
            game.Finance(manager).WritableInbox.RemoveAll(m => m.Player != keep); // Speicher frei halten
        }
    }

    /// <summary>
    /// [ORIGINAL] 0x076AA: Ein Verlängerungsangebot verfällt nur mit seiner offenen Meldung (Pool +0x1E); passte sie nicht in den vollen
    /// Speicher, bleibt es stehen.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExtensionOffer_ExpiresOnlyWithItsMessage(bool message)
    {
        var (game, manager, club, _, _) = Start();
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        p.With(age: 25, contractYears: 2, notice: ContractNotice.Offered, noticeYears: 3); // Laufzeit 2: kein neues Angebot
        if (message)
            game.Finances.NotifyAbout(manager, p, SquadRules.OfferText(p, 3));
        Run(game, manager, p, 200);
        Assert.Equal(message ? ContractNotice.None : ContractNotice.Offered, p.Notice);
    }

    /// <summary>[ORIGINAL] 0x0784E: Mit einer offenen Meldung, etwa zu einem Vereinsangebot, bietet der Spieler keine Verlängerung an.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExtensionOffer_NotWithAnotherOpenMessage(bool message)
    {
        var (game, manager, club, _, _) = Start();
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        p.With(age: 25, contractYears: 1, notice: ContractNotice.None);
        var offered = false;
        for (var n = 0; n < 3_000 && !offered; n++)
        {
            if (message && !game.Finances.HasMessageAbout(p))
                game.Finances.NotifyAbout(manager, p, "Verein ist an Spieler", "interessiert.");
            Run(game, manager, p, 1);
            offered = p.Notice == ContractNotice.Offered;
        }
        Assert.Equal(!message, offered);
    }

    /// <summary>[ORIGINAL] 0x07A4F: Mit einer offenen Meldung, etwa zu seinem Verlängerungsangebot, bietet auch kein Verein.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClubOffer_NotWithAnotherOpenMessage(bool message)
    {
        var (game, manager, club, _, _) = Start();
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        p.With(age: 25, condition: 95, technique: 95, form: 95, contractYears: 2);
        club.WritablePlayers.RemoveAll(x => x != p);
        if (message)
            game.Finances.NotifyAbout(manager, p, SquadRules.OfferText(p, 2));
        for (var n = 0; n < 20_000 && p.UnsolicitedOffer is null; n++)
            game.Transfers.RollUnsolicitedOffers(manager);
        Assert.Equal(!message, p.UnsolicitedOffer is not null);
    }

    /// <summary>[ORIGINAL] 0x274B9–0x274D6: Das Saisonende löscht jede offene Meldung zu einem Spieler, auch die zu seinem Verlängerungsangebot.</summary>
    [Fact]
    public void SeasonEnd_DropsOpenMessages()
    {
        var (game, manager, club, _, _) = Start();
        Player p = null!;
        using (SeasonEndArrange.Before(g =>
        {
            p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
            p.With(contractYears: 1, notice: ContractNotice.Offered, noticeYears: 2);
            g.Finance(manager).WritableInbox.Clear();
            g.Finances.NotifyAbout(manager, p, SquadRules.OfferText(p, 2));
            Assert.True(g.Finances.HasMessageAbout(p));
        }))
            LifecycleRegressionTests.FinishSeason(game);
        Assert.False(game.Finances.HasMessageAbout(p));
    }
}
