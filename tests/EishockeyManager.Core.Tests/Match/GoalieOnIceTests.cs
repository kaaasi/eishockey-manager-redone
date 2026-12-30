using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Torhüter auf dem Eis, leeres Tor, Strafen und Belastung in der Minutenrechnung der Managervereine: 0x874D und 0xA3F7 (Minuten und
/// Gegentore), 0xA83E (leeres Tor), 0x358F6 (Strafen ab acht Eingesetzten), 0x549A2 (Belastung vor dem Spiel).
/// </summary>
public class GoalieOnIceTests
{
    private static (GameState Game, Club Club, Club Opponent) Setup(int watch, int seed = 3)
    {
        var game = TestGames.Create(seed);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        club.SetWatchMode(watch);
        return (game, club, game.LeagueClubs(club.League!.Value).First(c => c != club));
    }

    /// <summary>
    /// Torhüterwechsel im Spiel: Minuten und Gegentore zählen je Minute bei dem Torhüter, der spielt. Vorher bekam der Torhüter der
    /// Aufstellung am Spielende alles.
    /// </summary>
    [Theory]
    [InlineData(MatchCompetition.League)]
    [InlineData(MatchCompetition.DebCup)]
    public void GoalieChange_MinutesAndGoalsAgainstSplit_LeagueOnly(MatchCompetition competition)
    {
        var (game, club, opponent) = Setup(GameState.WatchLive);
        int firstAgainst = 0, secondAgainst = 0;
        for (var i = 0; i < 6; i++)
        {
            foreach (var p in club.Players)
                p.With(goalsAgainst: 0, goalieMinutes: 0);
            var day = LiveMatchDay.Begin(game, [new LiveFixture(club, opponent, competition, KnockOut: false, game.OriginalRandom)]);
            var match = day.Matches[0];
            var squad = match.HomeTeam!.Squad!;
            var first = squad.Players.Single(p => p.Goalie && p.Position == 1);
            var second = squad.Players.First(p => p.Goalie && p != first);
            while (day.Minute < 25)
                day.Step();
            var before = match.Report.AwayGoals;
            (first.Dressed, first.Position) = (false, 0);
            (second.Dressed, second.Position) = (true, 1);
            while (day.Minute < 55)
                day.Step();
            var middle = match.Report.AwayGoals;
            second.Dressed = false; // die letzten fünf Minuten ohne Torhüter
            day.Finish();
            var league = competition == MatchCompetition.League;
            Assert.Equal((league ? 25 : 0, league ? 30 : 0), (first.Player.GoalieMinutes, second.Player.GoalieMinutes));
            Assert.Equal((league ? before : 0, league ? middle - before : 0), (first.Player.GoalsAgainst, second.Player.GoalsAgainst));
            firstAgainst += before;
            secondAgainst += middle - before;
        }
        Assert.True(firstAgainst > 0 && secondAgainst > 0);
    }

    /// <summary>[ORIGINAL] Datei 0xA473: Gegentore zählen nur, solange das Byte unter 255 steht.</summary>
    [Fact]
    public void GoalsAgainst_StopAt255()
    {
        var goalie = new Player { Name = "T", Role = PlayerRole.Goalkeeper }.With(goalsAgainst: 254);
        var squad = new LiveSquad();
        squad.Players.Add(new LivePlayer { Player = goalie, Position = 1, Dressed = true });
        var team = new LiveTeam { Managed = true, PenaltySquad = squad };
        OriginalMinutes.CountGoalAgainst(team);
        OriginalMinutes.CountGoalAgainst(team);
        Assert.Equal(1, squad.Players[0].GoalsAgainst);
    }

    /// <summary>
    /// Leeres Tor ohne Reihe im Live-Bildschirm: [ORIGINAL] DGROUP 0xDE16 + Manager aus 0x952C im Tageslauf, gelesen bei jedem Abschluss
    /// (Datei 0xA83E–0xA883), nicht nur mit Reihe.
    /// </summary>
    [Fact]
    public void NoGoalieInLineup_WithoutRow_EveryShotScores()
    {
        var (game, club, opponent) = Setup(GameState.WatchOff);
        int Against()
        {
            var goals = 0;
            for (var i = 0; i < 20; i++)
            {
                goals += MatchEngine.PlayWithEvents(game, club, opponent, MatchCompetition.League, knockOut: false, game.OriginalRandom).AwayGoals;
                foreach (var p in club.Players)
                    p.SetInjuredGames(0);
            }
            return goals;
        }

        Assert.False(MatchEngine.BeginMatch(game, club, opponent, MatchCompetition.League, false, game.OriginalRandom).HomeTeam.OpenNet);
        var with = Against();
        club.ClearLineupSlot(LineupSlot.Goalkeeper);
        Assert.True(MatchEngine.BeginMatch(game, club, opponent, MatchCompetition.League, false, game.OriginalRandom).HomeTeam.OpenNet);
        var without = Against();
        Assert.True(without > with * 3 / 2, $"{with} Gegentore mit, {without} ohne Torhüter");
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x358F6–0x35908: Strafen gibt es erst ab acht Eingesetzten der Aufstellung (0x4BE17 Modus 1). Reservisten und
    /// Spieler außerhalb zählen nicht; vorher zählte das Remake die Gesunden des ganzen Kaders.
    /// </summary>
    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public void Penalty_NeedsEightDressedInLineup(int dressed, bool possible)
    {
        var random = OriginalRandom.FromSeed(6);
        var penalties = 0;
        for (var i = 0; i < 2000; i++)
        {
            var squad = new LiveSquad();
            for (var slot = 0; slot < 20; slot++)
                squad.Players.Add(new LivePlayer
                {
                    Player = new Player { Name = "S", Role = PlayerRole.Forward }.With(condition: 60, technique: 50),
                    Position = slot < 12 ? 0x81 + slot / 3 : 0, Dressed = slot < dressed || slot >= 12,
                });
            var team = new LiveTeam { Managed = true, PenaltySquad = squad };
            OriginalMinutes.Penalty(team, new LiveTeam(), 0, 10, chained: true, [], random);
            penalties += team.PenaltyMinutes;
        }
        Assert.Equal(possible, penalties > 0);
    }

    /// <summary>
    /// [ORIGINAL] Die Belastung begrenzt 0x544C0 vor den Minuten auf 50 … 150 (Datei 0x549A2–0x549BB); was das Spiel dazugibt, bleibt
    /// über 150 stehen. Vorher begrenzte das Remake nach dem Spiel.
    /// </summary>
    [Fact]
    public void Strain_ClampedBeforeMatch_MatchMayExceedLimit()
    {
        var (game, club, opponent) = Setup(GameState.WatchLive);
        foreach (var p in club.Players)
            p.SetStrain(170);
        var spare = club.Players.First(p => !club.Lineup.Contains(p));
        spare.SetStrain(10);
        MatchEngine.PlayWithEvents(game, club, opponent, MatchCompetition.League, knockOut: false, game.OriginalRandom);
        Assert.Equal(50, spare.Strain);
        Assert.All(club.Players.Where(p => p != spare), p => Assert.InRange(p.Strain, 150, 215));
        Assert.Contains(club.Players, p => p.Strain > 150);
    }
}
