using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

public class TransferTests
{
    private static Player NewPlayer(PlayerRole role, int c, int t, int f, int age) =>
        new() { Name = "TEST", Role = role, Condition = c, Technique = t, Form = f, Age = age };

    [Theory]
    [InlineData(PlayerRole.Forward, 76, 79, 47, 19, 338_000)] // LAPORTE
    [InlineData(PlayerRole.Defender, 16, 20, 53, 18, 150_000)] // HANFT
    [InlineData(PlayerRole.Goalkeeper, 25, 37, 48, 26, 231_000)] // LANGE
    public void Price_IsCloseToVideo(PlayerRole role, int c, int t, int f, int age, long video)
    {
        var price = TransferMarket.Price(NewPlayer(role, c, t, f, age));
        Assert.InRange(price, video - 8_000, video + 8_000);
        Assert.Equal(0, price % 1000);
    }

    [Fact]
    public void LoanFee_IsAThirdOfThePrice()
    {
        var game = TestGames.Create();
        var l = game.Transfers.TransferMarket.Listings[0];
        l.Price = 338_000;
        Assert.Equal(112_666, l.LoanFee); // Video: 338.000 DM (K) / 112.666 DM (L)
    }

    [Fact]
    public void NewGame_ListingsComeFromThePool()
    {
        // 0x494EF: Die Liste kommt aus dem Spielerpool, nicht aus Kadern; im Mittel 6–7 Plätze (Video 6).
        var game = TestGames.Create();
        var market = game.Transfers.TransferMarket;
        Assert.InRange(market.Listings.Count, 1, TransferPoolRules.MarketSlots);
        Assert.All(market.Listings, l =>
        {
            Assert.True(l.FromPool);
            Assert.DoesNotContain(l.Player, game.Clubs.SelectMany(c => c.Players));
            Assert.NotEqual(game.ActiveManager.ClubIndex, l.From.Index);
            Assert.StartsWith(TransferMarket.IsNationalTeam(l.From) ? "aus " : "vom ", l.OriginText);
        });
    }

    [Fact]
    public void Buy_MovesPlayerAndPays()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var listing = game.Transfers.TransferMarket.Listings[0];
        var from = listing.From;
        manager.SetMoney(1_000_000);
        var money = manager.Money;
        var offer = listing.Price * 135 / 100; // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)

        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, offer, loan: false));
        Assert.Contains(listing.Player, club.Players);
        Assert.DoesNotContain(listing.Player, from.Players);
        Assert.DoesNotContain(listing, game.Transfers.TransferMarket.Listings);
        Assert.Equal(money - offer, manager.Money);
        Assert.False(listing.Player.OnLoan);
        Assert.Equal(Contracts.PurchaseYears, listing.Player.ContractYears); // 1 Jahr (0x42CB1)
        Assert.DoesNotContain(club.Players, p => p != listing.Player && p.Number == listing.Player.Number);
    }

    [Fact]
    public void Loan_MarksPlayer()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var listing = game.Transfers.TransferMarket.Listings[1];
        manager.SetMoney(1_000_000);
        var offer = listing.LoanFee * 135 / 100; // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, offer, loan: true));
        Assert.True(listing.Player.OnLoan);
        Assert.Equal(1_000_000 - offer, manager.Money);
    }

    [Fact]
    public void Buy_Refusals()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var market = game.Transfers.TransferMarket;
        var listing = market.Listings[0];

        var offer = listing.Price * 135 / 100; // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)
        manager.SetMoney(offer - 1);
        Assert.Equal(TransferResult.NotEnoughMoney, market.Buy(game, manager, listing, offer, false));
        manager.SetMoney(10_000_000);
        Assert.Equal(TransferResult.Rejected, market.Buy(game, manager, listing, listing.Price / 2, false));
        Assert.Equal(TransferResult.Unfair, market.Buy(game, manager, listing, 0, false));

        var club = game.Clubs[manager.ClubIndex];
        while (club.Players.Count < TransferMarket.MaxSquad)
            club.WritablePlayers.Add(new Player { Name = "X", Role = PlayerRole.Forward });
        Assert.Equal(TransferResult.AlreadyRejected, market.Buy(game, manager, listing, offer, false)); // Sperre von oben (0x47140)
        listing.RejectedBy = 0;
        Assert.Equal(TransferResult.SquadFull, market.Buy(game, manager, listing, offer, false));
    }

    [Fact]
    public void Offer_LimitsAndWithdraw()
    {
        var game = TestGames.Create(4); // Saat 4: mit dem Lader beim Spielstart (Datei 0x439BB) stehen bei Saat 3 schon 10 Spieler auf dem Markt.
        var manager = game.ActiveManager;
        var market = game.Transfers.TransferMarket;
        var club = game.Clubs[manager.ClubIndex];
        var forwards = club.Players.Where(p => p.Role == PlayerRole.Forward).ToList();

        for (var i = 0; i < TransferMarket.MaxOwnListings; i++)
            Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, forwards[i]));
        Assert.Equal(TransferResult.TooManyOwnListings, market.Offer(game, manager, forwards[3]));
        var own = market.ListingOf(forwards[0])!;
        Assert.Equal(manager, own.Seller);
        market.Withdraw(own);
        Assert.Null(market.ListingOf(forwards[0]));

        var goalie = club.Players.First(p => p.Role == PlayerRole.Goalkeeper);
        // A253: keine Mindestbesetzung je Art beim Verkauf (Datei 0x46FD4–0x470DE), auch bei nur 2 Torhütern.
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, goalie));
    }

    [Fact]
    public void Bids_ComeInAndCanBeAccepted()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var market = game.Transfers.TransferMarket;
        var club = game.Clubs[manager.ClubIndex];
        var player = club.Players.First(p => p.Role == PlayerRole.Forward);
        market.Offer(game, manager, player);

        TestSeason.RunUntil(game, () => market.Bids.Count > 0);
        var bid = Assert.Single(market.Bids);
        market.RollBid(game, bid); // A731: Höhe fällt erst beim Anklicken
        var money = manager.Money;
        var fee = TransferMarket.TransferFee(bid); // 0x49332: Restlaufzeit vor dem Wechsel
        market.Accept(game, bid);
        Assert.DoesNotContain(player, club.Players);
        Assert.Contains(player, bid.Buyer.Players);
        Assert.Equal(money + fee, manager.Money);
        Assert.Empty(market.Bids);
    }

    /// <summary>
    /// <see cref="TransferMarket.UpdatedDay"/> folgt in der Zeitleiste den gespielten Ligaspieltagen: gesetzt von Listenwechsel
    /// (<see cref="TransferMarket.ListChangeTurn"/>) und Markt-Teil des Tageslaufs (<see cref="TransferMarket.CatchUpManagerDay"/>).
    /// </summary>
    [Fact]
    public void Timeline_MarketDayFollowsPlayedMatchDays()
    {
        var game = TestGames.Create();
        TestSeason.PlayMatchDay(game);
        TestSeason.PlayMatchDay(game);
        Assert.Equal(2, game.Cups.PlayedMatchDays);
        Assert.Equal(2, game.Transfers.TransferMarket.UpdatedDay);
        TestSeason.RunThroughDay(game, game.Day);
        Assert.Equal(game.Cups.PlayedMatchDays, game.Transfers.TransferMarket.UpdatedDay);
        Assert.InRange(game.Transfers.TransferMarket.Listings.Count, 2, TransferMarket.MaxListings);
    }
}
