using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe zu Kauf, Leihe, Verkauf und Verträgen: vier Saisonwechsel mit der Originaldatenbank, passiver und aktiver Manager.
/// </summary>
public class TransferMultiSeasonTests
{
    /// <summary>Datenbankindex des EC HARZ BRAUNLAGE.</summary>
    private const int HarzBraunlage = 27;

    [GameDataTheory]
    [InlineData(false, 20)]
    [InlineData(true, 20)]
    [InlineData(false, HarzBraunlage)] // der einzige Kader mit einer Lücke zwischen zwei Verteidigern
    [InlineData(true, HarzBraunlage)]
    public void MultiSeason_FourChanges_PoolAndContractsConsistent(bool active, int clubIndex)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = clubIndex });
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
            // Die Lücke der Datenbank bleibt Quelle ohne Namen: Platz 7 leer, Platz 8 besetzt.
            Assert.Equal([0, 1, 2, 3, 4, 5, 6, 8], market.DatabaseNames.Where(n => n.Club == HarzBraunlage && n.Slot < 12).Select(n => n.Slot));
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
