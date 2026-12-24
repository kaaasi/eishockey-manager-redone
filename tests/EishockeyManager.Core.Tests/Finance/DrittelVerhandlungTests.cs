using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Gehaltsforderung der Vertragsverhandlung in Drittel-DM. [ORIGINAL] em.exe Datei 0x4A81B–0x4A9A1 rechnet die Forderung in
/// Drittel-DM (<see cref="ContractRules.DemandThirds"/>) und schreibt sie ungeteilt ins Gehaltsfeld des Dialogs; „Mach' ich!“
/// übernimmt das Feld nach Kaderplatz +0x28 (Datei 0x4AB66–0x4AD7A). Die Anzeige teilt durch 3 (0x99F:0x02D8). Die Forderung ist
/// anders als Wert(Gehalt) kein Vielfaches von 3 Drittel.
/// </summary>
public class DrittelVerhandlungTests
{
    /// <summary>
    /// Laufzeit eingegeben, Feld mit der Forderung unverändert → das neue Gehalt ist die Forderung in Drittel, nicht die
    /// angezeigte DM-Zahl · 3.
    /// </summary>
    [Fact]
    public void Negotiate_DemandFilled_StoresDemandInThirds()
    {
        var (game, manager, p, years, thirds) = FindDemandWithRemainder(afterSeason: false);
        var shown = Contracts.DemandAfterYears(game, manager, p, years);
        Assert.Equal(thirds / 3, shown);

        var result = Contracts.Negotiate(game, manager, p, years, shown!.Value, p.Insured, demandFilled: true);

        Assert.Equal(NegotiationResult.Accepted, result);
        Assert.Equal((years, thirds), (p.ContractYears, p.MonthlySalaryThirds));
    }

    /// <summary>
    /// Nach dem Saisonende steht die Forderung schon in +0x28 (0x4A9A1). Tippt der Manager die angezeigte DM-Zahl selbst ein,
    /// vergleicht das Original Feld (DM · 3) und +0x28 in Drittel: kleiner → kein „gleich oder besser“, es entscheidet 0x49A3B
    /// (Zufall). Ganze DM hielten beide für gleich und nähmen ohne Zug an.
    /// </summary>
    [Fact]
    public void Negotiate_AfterSeason_TypedDemandBelowThirds_IsDecidedByRoll()
    {
        var (game, manager, p, years, thirds) = FindDemandWithRemainder(afterSeason: true);
        var state = game.OriginalRandom.Capture();

        _ = Contracts.Negotiate(game, manager, p, years, thirds / 3, p.Insured, demandFilled: false);

        Assert.NotEqual(state, game.OriginalRandom.Capture()); // Züge der Annahme 0x49A3B
    }

    private static (GameState Game, Manager Manager, Player Player, int Years, int Thirds) FindDemandWithRemainder(
        bool afterSeason)
    {
        for (var seed = 1; seed < 40; seed++)
        {
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = 2, Level = 3 });
            var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
            if (afterSeason)
                LifecycleRegressionTests.FinishSeason(game);
            Assert.Equal(afterSeason, game.Transfers.AfterSeasonEnd);
            var manager = game.Managers[0];
            var club = game.Clubs[manager.ClubIndex];
            var age = club.Players.Count > 3 ? club.Players[3].Age : 0;
            foreach (var p in club.Players.Where(x => Contracts.Availability(game, x) is null))
            {
                for (var years = Contracts.CurrentYears(p); years <= ContractRules.MaxYears; years++)
                {
                    if (years < 1)
                        continue;
                    var thirds = ContractRules.DemandThirds(Contracts.ValueSalary(game, manager, p) * 3, game.Transfers.ContractTurnFactor,
                        game.Transfers.ContractSeasonRemaining, years, game.Transfers.AfterSeasonEnd, club.Players.Count > 3 ? age : p.Age,
                        p.MonthlySalaryThirds);
                    if (thirds % 3 != 0 && thirds / 3 > Contracts.MinSalary)
                        return (game, manager, p, years, thirds);
                }
            }
        }
        throw new InvalidOperationException("Keine Forderung mit Drittel-Rest gefunden.");
    }
}
