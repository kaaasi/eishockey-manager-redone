using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe zu Kauf, Leihe, Verkauf und Verträgen: vier Saisonwechsel mit der Originaldatenbank, passiver und aktiver Manager.
/// </summary>
public class TransferMultiSeasonTests
{
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_PoolAndContractsConsistent(bool active)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 20 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 5);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        var market = game.Transfers.TransferMarket;
        var (bought, lent, sold) = (0, 0, 0);
        var loans = new List<Player>();

        for (var change = 1; change <= 4; change++)
        {
            SquadLifecycleTests.PlaySeason(game, () =>
            {
                manager.SetMoney(Math.Max(manager.Money, 20_000_000));
                if (!active || game.CurrentDay >= SeasonCalendar.ClubSeasonEnd) // danach baut das Original keine Vereinsmenüs auf
                    return;
                SquadLifecycleTests.ExtendOffers(game);
                foreach (var bid in market.Bids.ToArray())
                    if (market.Accept(game, bid) == TransferResult.Accepted)
                    {
                        sold++;
                        Assert.Equal(bid.Buyer.Index, market.Pool.Single(s => s.Player == bid.Listing.Player).Club);
                    }
                if (club.Players.Count < 26 && market.Listings.FirstOrDefault(l => l.FromPool) is { } listing)
                {
                    var loan = (bought + lent) % 2 == 1;
                    var result = market.Buy(game, manager, listing, (loan ? listing.LoanFee : listing.Price) * 2, loan);
                    Assert.Equal(TransferResult.Accepted, result);
                    Assert.Equal(club.Index, market.Pool.Single(s => s.Player == listing.Player).Club);
                    if (loan)
                        loans.Add(listing.Player);
                    _ = loan ? lent++ : bought++;
                }
                if (club.Players.Count(p => p.Role == PlayerRole.Forward) > 10 && market.OwnListingsOutsideSquad(club).Count() < 2)
                    market.Offer(game, manager, club.Players.Last(p => p.Role == PlayerRole.Forward && !p.OnLoan));
            });
            game.Seasons.StartNextSeason();

            Assert.Empty(game.Squads.ValidatePlayerIdentity());
            Assert.All(club.Players, p => Assert.False(p.OnLoan)); // alle Leihen beendet
            Assert.DoesNotContain(market.FreeAgents, loans.Contains);
            Assert.DoesNotContain(market.Pool, s => s.Player.Name.StartsWith("POOLSPIELER", StringComparison.Ordinal));
            Assert.All(club.Players, p => Assert.Equal((club.Index, PoolOwner.Taken),
                (market.Pool.Single(s => s.Player == p).Club, market.Pool.Single(s => s.Player == p).Owner)));
            Assert.All(club.Players, p => Assert.InRange(p.ContractYears, 1, Contracts.MaxYears));
        }
        if (active)
            Assert.True(bought > 0 && lent > 0 && sold > 0, $"Käufe {bought}, Leihen {lent}, Verkäufe {sold}");
    }
}
