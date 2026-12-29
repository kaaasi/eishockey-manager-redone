using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>Befunde P und P aus docs/archiv/reviews/runden-1-2/2026-10-26-pr35-review.md.</summary>
public class LoanReturnInvalidBidTests
{
    private static (Player Player, Club Origin, HashSet<Player> Everyone) LoanFromFullClub(GameState game)
    {
        var listing = game.Transfers.TransferMarket.Listings.First(l => l.Seller is null && !l.IsFreeAgent);
        var origin = listing.From;
        var player = listing.Player;
        player.SetContractYears(1);
        Assert.Equal(TransferResult.Accepted,
            game.Transfers.TransferMarket.Buy(game, game.ActiveManager, listing, listing.LoanFee * 135 / 100, true)); // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)
        var random = OriginalRandom.FromSeed(1);
        while (origin.Players.Count < PlayerFactory.MaxNumber)
        {
            var talent = PlayerFactory.CreateTalent("TALENT", PlayerRole.Forward, 50, random);
            PlayerFactory.Join(origin, talent, 1, false);
        }
        foreach (var p in origin.Players)
            p.SetContractYears(1);
        return (player, origin, game.Clubs.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents).ToHashSet());
    }

    /// <summary>
    /// PStammverein eines Leihspielers ist voll (99 Rückennummern), seine Verträge werden als Computerverein
    /// verlängert. Früher scheiterte der Saisonwechsel danach an der Rückennummer und der Leihspieler war verloren.
    /// </summary>
    [Fact]
    public void PR3501_LoanReturnToFullComputerClub_DoesNotLosePlayerOrAbortSeasonChange()
    {
        var game = TestGames.Create();
        Player player = null!;
        Club origin = null!;
        HashSet<Player> everyone = null!;
        using (SeasonEndArrange.Before(_ => (player, origin, everyone) = LoanFromFullClub(game)))
            LifecycleRegressionTests.FinishSeason(game);
        var season = game.Season;

        game.Seasons.StartNextSeason();

        Assert.Equal(season + 1, game.Season);
        Assert.False(player.OnLoan);
        Assert.Null(player.Loan);
        var squads = game.Clubs.SelectMany(c => c.Players).ToArray();
        var free = game.Transfers.TransferMarket.FreeAgents.ToArray();
        Assert.DoesNotContain(player, squads.Concat(free));
        Assert.Single(game.Transfers.TransferMarket.Pool, s => s.Player == player && s.Owner == PoolOwner.Free); // Datei 0x275FF
        // Kein Spieler verloren: Rücktritte werden 1:1 ersetzt; Computervereine füllen freigestellte Positionen wieder auf,
        // die Freigestellten bleiben als vereinslose Spieler – es können also Spieler dazukommen
        // (Verein 12 gibt hier auch einen Torhüter und einen Verteidiger frei).
        Assert.True(squads.Concat(free).Append(player).Distinct().Count() >= everyone.Count);
        Assert.True(origin.Players.Count <= PlayerFactory.MaxNumber);
        Assert.Equal(origin.Players.Count, origin.Players.Select(p => p.Number).Distinct().Count());
    }

    /// <summary>
    /// PZwei eigene Verteidiger mit Geboten bei fünf Verteidigern. Nach dem ersten Verkauf ist das zweite Gebot
    /// nicht mehr ausführbar; es muss mit Ergebnis abgelehnt und entfernt werden, statt still offen zu bleiben.
    /// </summary>
    [Fact]
    public void PR3502_BidThatBecameInvalid_IsRejectedWithResultAndRemoved()
    {
        // A380: Der Spieler auf der Liste verlässt den Kader, die Mindestbesetzung greift schon beim
        // Aufsetzen. Ungültig wird ein Gebot nun, wenn der verkaufende Manager den Verein gewechselt hat.
        var game = TestGames.Create(4); // Saat 4: mit dem Lader beim Spielstart (Datei 0x439BB) stehen bei Saat 3 schon 10 Spieler auf dem Markt.
        var market = game.Transfers.TransferMarket;
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        foreach (var extra in club.Players.Where(p => p.Role == PlayerRole.Defender).Skip(5).ToArray())
            club.RemovePlayer(extra);
        var defenders = club.Players.Where(p => p.Role == PlayerRole.Defender).Take(2).ToArray();
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, defenders[0]));
        // A253: keine Mindestbesetzung beim Verkauf (Datei 0x46FD4–0x470DE).
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, defenders[1]));
        Assert.Equal(TransferResult.Accepted, market.Withdraw(market.ListingOf(defenders[1])!));
        Assert.Equal(4, club.Players.Count(p => p.Role == PlayerRole.Defender));
        TestSeason.RunUntil(game, () => market.Bids.Count(b => b.Listing.Seller == manager) >= 1);
        var bid = Assert.Single(market.Bids, b => b.Listing.Seller == manager);

        var home = manager.ClubIndex;
        manager.SetClubIndex(game.Clubs.First(c => c != club && c != bid.Buyer && c.Index < 52).Index);
        var money = manager.Money;
        Assert.Equal(TransferResult.Impossible, market.Accept(game, bid));
        manager.SetClubIndex(home);

        Assert.Equal(money, manager.Money);
        Assert.DoesNotContain(bid, market.Bids);
        Assert.Equal(TransferResult.Impossible, market.Accept(game, bid)); // Wiederholung ebenfalls ohne Wirkung
    }
}
