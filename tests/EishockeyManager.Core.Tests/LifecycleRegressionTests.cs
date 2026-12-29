using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

public class LifecycleRegressionTests
{
    [Fact]
    public void R204_InvalidLoanAbortsBeforeAnySeasonMutation()
    {
        var game = TestGames.Create();
        FinishSeason(game);
        var player = game.Clubs[game.ActiveManager.ClubIndex].Players.First();
        player.SetLoan(true, player.Loan); // Kein gespeicherter Eigentümer: nicht raten oder teilweise fortschreiben.
        var season = game.Season;
        var ages = game.Clubs.SelectMany(c => c.Players).Select(p => p.Age).ToArray();
        var leagues = game.Clubs.Select(c => c.League).ToArray();
        var listings = game.Transfers.TransferMarket.Listings.ToArray();
        var money = game.ActiveManager.Money;
        Assert.Throws<InvalidOperationException>(() => game.Seasons.StartNextSeason());
        Assert.Equal(season, game.Season);
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        Assert.Equal(ages, game.Clubs.SelectMany(c => c.Players).Select(p => p.Age));
        Assert.Equal(leagues, game.Clubs.Select(c => c.League));
        Assert.Equal(listings, game.Transfers.TransferMarket.Listings);
        Assert.Equal(money, game.ActiveManager.Money);
    }

    [Fact]
    public void R204_NewSeasonCancelsListingsAndBids()
    {
        // Vorbedingung: der Markt ist am Saisonende nicht voll, das eigene Angebot also möglich. Ob er voll ist, hängt am
        // Zufallsverbrauch der Spielberechnung (Seeds wurden dafür schon zweimal verschoben); deshalb der erste
        // Seed, bei dem Platz ist (Managerpaarungen ziehen je Minute zusätzlich).
        GameState game = null!;
        TransferBid? bid = null;
        for (var seed = 1; seed <= 20; seed++)
        {
            game = TestGames.Create(seed);
            FinishSeason(game, g => bid = g.Transfers.TransferMarket.Listings.Count < TransferMarket.MaxListings
                ? TransferTransactionRegressionTests.CreateBid(g)
                : null);
            if (bid is not null)
                break;
        }
        Assert.NotNull(bid);
        game.Seasons.StartNextSeason();
        Assert.DoesNotContain(bid.Listing, game.Transfers.TransferMarket.Listings);
        Assert.Empty(game.Transfers.TransferMarket.Bids);
        var money = game.ActiveManager.Money;
        var players = game.Clubs[game.ActiveManager.ClubIndex].Players.ToArray();
        game.Transfers.TransferMarket.Accept(game, bid);
        Assert.Equal(money, game.ActiveManager.Money);
        Assert.Equal(players, game.Clubs[game.ActiveManager.ClubIndex].Players);
    }

    // Ein Spieler mit abgelaufenem Vertrag ist wie im Original (Datei 0x27DE3–0x27E9D, FILE44 → FILE46 KJELLBERG) ganz
    // verloren: weder vertragslos noch in einem Kader, und er steht nicht auf der Liste (kein Vertragsloser zum Preis 0).
    // Belege und Mehrsaisonprobe in KaderVertragsloseTests.
    [Fact]
    public void R204_ExpiredPlayerIsLostAndNotListed()
    {
        var game = TestGames.Create();
        FinishSeason(game);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var player = club.Players.First(p => p.Role == PlayerRole.Forward);
        player.SetContractYears(0); // am Saisonende heruntergezählt, Verhandlung steht an
        game.Seasons.StartNextSeason();
        Assert.DoesNotContain(player, game.Transfers.TransferMarket.FreeAgents);
        Assert.DoesNotContain(player, game.Squads.AllPlayers);
        Assert.DoesNotContain(player, club.Players);
        Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => l.Player == player);
    }

    [Fact]
    public void R204_ContinueCleansUnavailableAndForeignLineupReferences()
    {
        var game = TestGames.Create();
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var injured = club.Lineup.Players.First();
        injured.SetInjuredGames(2);
        var departed = club.Lineup.Players.Last();
        club.WritablePlayers.Remove(departed);
        game.Continue();
        Assert.DoesNotContain(injured, club.Lineup.Players);
        Assert.DoesNotContain(departed, club.Lineup.Players);
    }

    internal static void FinishSeason(GameState game, Action<GameState>? arrange = null)
    {
        using var before = arrange is null ? null : SeasonEndArrange.Before(arrange);
        foreach (var manager in game.Managers)
            manager.SetMoney(10_000_000);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 500, "Saisonende nicht erreicht");
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    [Fact]
    public void R204_NewSeason_AgesShortensAndEndsContractsWithoutOpeningScreens()
    {
        var game = TestGames.Create();
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var staying = club.Players[0];
        var leaving = club.Players.First(p => p.Role == PlayerRole.Forward);
        FinishSeason(game, _ =>
        {
            staying.SetAge(27);
            leaving.SetAge(27);
            staying.SetContractYears(3);
            leaving.SetContractYears(1);
            staying.SetNegotiationLock(5);
            staying.SetNotice(ContractNotice.None);
            leaving.SetNotice(ContractNotice.None);
            club.Lineup.Assign(LineupSlot.Forward(0, 0), leaving);
        });

        game.Seasons.StartNextSeason();

        Assert.Equal(28, staying.Age);
        Assert.Equal(2, staying.ContractYears);
        Assert.Equal(5, staying.NegotiationLock); // Sperre bleibt, 0x274E8–0x27539
        Assert.Equal(28, leaving.Age);
        Assert.Equal(0, leaving.ContractYears);
        Assert.DoesNotContain(leaving, club.Players);
        Assert.DoesNotContain(leaving, club.Lineup.Players);
    }

    [Fact]
    public void R204_MarketLoanEndsFree_NotBackWithItsRemainingContract()
    {
        var game = TestGames.Create();
        var borrower = game.Clubs[game.ActiveManager.ClubIndex];
        (Club Origin, Player Player)? loan = null;
        FinishSeason(game, g =>
        {
            var listing = g.Transfers.TransferMarket.Listings.First();
            var p = listing.Player;
            p.SetAge(27);
            p.SetContractYears(3);
            p.SetMonthlySalary(1234);
            p.SetInsured(true);
            loan = (listing.From, p);
            Assert.Equal(TransferResult.Accepted,
                g.Transfers.TransferMarket.Buy(g, g.ActiveManager, listing, listing.LoanFee * 135 / 100, true)); // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)
            borrower.Lineup.Assign(new LineupSlot(0, p.Role, 0), p);
        });
        var (origin, player) = loan!.Value;

        game.Seasons.StartNextSeason();

        // A115 (FILE44 → FILE46 VALLIERE): Leihe vom Markt endet frei (Pool +0x1A = 6,
        // Datei 0x275FF), nicht mit dem Stammvertrag beim Herkunftsverein.
        Assert.False(player.OnLoan);
        Assert.Equal(28, player.Age);
        // Der Spieler steht an genau einem Ort: frei an seinem Poolplatz, nicht im Kader des Herkunftsvereins und nicht bei den
        // Vertragslosen. Der Poolsatz trägt seit der Leihe den Verein des Entleihers (0x42F95), deshalb behält der Platz seinen Namen (0x5AD3C).
        Assert.Equal((0, 0, false), (player.ContractYears, player.MonthlySalary, player.Insured));
        Assert.DoesNotContain(player, borrower.Players);
        Assert.DoesNotContain(player, borrower.Lineup.Players);
        Assert.DoesNotContain(player, origin.Players);
        Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(player));
        Assert.DoesNotContain(player, game.Transfers.TransferMarket.FreeAgents);
        var slot = Assert.Single(game.Transfers.TransferMarket.Pool, s => s.Player == player);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.Single(game.Squads.AllPlayers, p => p == player);
    }
}
