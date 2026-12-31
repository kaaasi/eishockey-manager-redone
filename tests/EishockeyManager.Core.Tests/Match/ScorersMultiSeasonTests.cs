using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe (AGENTS.md §5) zu Torschützen, Torhütern und Versicherung ohne Live-Verfolgung: vier Saisonwechsel, Manager 0 schaut nie
/// zu, Manager 1 nur auf Tore; passiv ohne Eingriff, aktiv mit gehaltenem Kader und versicherten Spielern.
/// </summary>
public class ScorersMultiSeasonTests
{
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(true, 9)] // Torhüter steht vor dem letzten Spieltag schon bei 255
    [InlineData(true, 42)] // Torhüter erreicht 255 im letzten Spiel
    public void FourSeasonChanges_LeagueGoalsMinutesAndInsuranceAddUp(bool active, int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 16, StartLeague = League.ZweiteLiga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        for (var change = 0; change < 4; change++)
        {
            int goals = 0, against = 0;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                for (var m = 0; m < 2; m++)
                {
                    var manager = game.Managers[m];
                    manager.SetMoney(10_000_000); // keine Entlassung
                    game.Clubs[manager.ClubIndex].SetWatchMode(m == 0 ? GameState.WatchOff : GameState.WatchGoals);
                    if (!active)
                        continue;
                    TestSeason.KeepSquad(game, manager, extendExpired: true);
                    foreach (var p in game.Clubs[manager.ClubIndex].Players)
                        p.SetInsurancePremium(100);
                }
                // Spieler vor dem Schritt festhalten: Abgänge am selben Tag behalten ihre Zähler am Objekt.
                var squads = game.Managers.Select(m => game.Clubs[m.ClubIndex].Players.ToList()).ToList();
                var before = squads.Select(s => (Goals: s.Sum(p => p.SeasonGoals(CompetitionSlot.League)), Against: s.Sum(p => p.GoalsAgainst),
                    Minutes: s.Sum(p => p.GoalieMinutes))).ToList();
                var results = game.Cups.Results.Count;
                if (game.RegularSeasonOver)
                {
                    game.Continue();
                    continue;
                }
                game.Continue();
                for (var m = 0; m < 2; m++)
                {
                    var club = game.Managers[m].ClubIndex;
                    var own = game.Cups.Results.Skip(results).Where(r => r.Home == club || r.Away == club).ToList();
                    var scored = own.Sum(r => r.Home == club ? r.HomeGoals : r.AwayGoals);
                    var conceded = own.Sum(r => r.Home == club ? r.AwayGoals : r.HomeGoals);
                    if (squads[m].Count(p => p.Available) < 15)
                        continue; // Spielwertung oder kaum Eingesetzte: Tore ohne Schützen
                    Assert.Equal(scored, squads[m].Sum(p => p.SeasonGoals(CompetitionSlot.League)) - before[m].Goals);
                    var minutes = squads[m].Sum(p => p.GoalieMinutes) - before[m].Minutes;
                    Assert.InRange(minutes, 0, 60 * own.Count);
                    // [ORIGINAL] 0x0A46E: Der Zähler ist ein Byte und bleibt bei 255 stehen; weitere Gegentore des Torhüters zählen nicht mehr.
                    var full = minutes == 60 * own.Count && squads[m].All(p => p.GoalsAgainst < byte.MaxValue);
                    Assert.All(squads[m], p => Assert.InRange(p.GoalsAgainst, 0, byte.MaxValue));
                    Assert.InRange(squads[m].Sum(p => p.GoalsAgainst) - before[m].Against, full ? conceded : 0, conceded);
                    goals += scored;
                    against += conceded;
                }
            }
            if (change == 0 || active)
                Assert.True(goals > 100 && against > 100, $"Saison {change + 1}: {goals}:{against} Tore");
            if (active)
                Assert.True(game.Managers.All(m => game.Finance(m).Book.Current(FinanceCategory.Versicherung) != 0));
            game.Seasons.StartNextSeason();
            Assert.All(game.Managers.SelectMany(m => game.Clubs[m.ClubIndex].Players), p => Assert.Equal((0, 0), (p.SeasonGoals(CompetitionSlot.League), p.GoalieMinutes)));
        }
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(loaded.Game!));
    }
}
