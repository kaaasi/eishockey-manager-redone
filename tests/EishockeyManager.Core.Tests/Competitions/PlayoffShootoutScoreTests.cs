using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Competitions;

/// <summary>
/// Endstand der Play-off-Spiele nach Penaltyschießen. [ORIGINAL] 0x39770–0x397B3 schreibt die Treffer in das Ergebnis der Paarung, der
/// Play-off-Tag kopiert es nach DGROUP 0xCCB2 (Datei 0x31B0E–0x31B4D), und 0x315E9 trägt es ohne Marken in die Begegnungstabelle ein.
/// </summary>
public class PlayoffShootoutScoreTests
{
    /// <summary>Minutenweg: 3:3 und 3:2 Treffer ergibt 6:5 mit zwei Marken (<c>c07_marken.py</c>, Zeile 2).</summary>
    [Theory]
    [InlineData(3, 2, 6, 5, true)]
    [InlineData(2, 5, 5, 8, false)]
    public void Shootout_GoalsCountInFinalScore(int homeShots, int awayShots, int homeGoals, int awayGoals, bool homeWins)
    {
        var game = TestGames.Create(3);
        var (home, away) = (game.Clubs[4], game.Clubs[5]);
        var report = new MatchReport { HomeGoals = 3, AwayGoals = 3, Overtime = true, ShootoutHomeWins = homeWins, ShootoutGoals = (homeShots, awayShots) };

        var (match, marks) = KnockoutMatch.FromReport(200, home, away, report);

        Assert.Equal((homeGoals, awayGoals, PlayoffSeries.TieMarks), (match.HomeGoals, match.AwayGoals, marks));
        Assert.Equal(homeWins ? home.Index : away.Index, match.Winner);
        Assert.Equal((3, 3), (report.HomeGoals, report.AwayGoals)); // Spielerzähler zählen nur die Tore im Spiel
    }

    /// <summary>Schneller Weg: ein Wurf je Seite; bleibt es gleich, steht der Gleichstand mit Zusatztoren im Ergebnis und der Gast gewinnt (0x3166E).</summary>
    [Fact]
    public void FastPath_TieStays_ExtraGoalsInScore_AwayWins()
    {
        var game = TestGames.Create(3);
        var (home, away) = (game.Clubs[4], game.Clubs[5]);

        var (match, marks) = KnockoutMatch.FromReport(200, home, away,
            new MatchReport { HomeGoals = 2, AwayGoals = 2, FastCupPath = true, ShootoutHomeWins = false, ShootoutGoals = (1, 1) });

        Assert.Equal((3, 3, away.Index, PlayoffSeries.TieMarks), (match.HomeGoals, match.AwayGoals, match.Winner, marks));
    }

    /// <summary>Ohne Gleichstand bleibt das Ergebnis, auch nach einem Tor in der Verlängerung und bei Spielwertung.</summary>
    [Fact]
    public void WithoutShootout_ScoreUnchanged()
    {
        var game = TestGames.Create(3);
        var (home, away) = (game.Clubs[4], game.Clubs[5]);

        var overtime = KnockoutMatch.FromReport(200, home, away, new MatchReport { HomeGoals = 4, AwayGoals = 3, Overtime = true });
        var forfeit = KnockoutMatch.FromReport(200, home, away, new MatchReport { HomeGoals = 0, AwayGoals = 2, Forfeit = true });

        Assert.Equal((new KnockoutMatch(200, home.Index, away.Index, 4, 3), 1), overtime);
        Assert.Equal((new KnockoutMatch(200, home.Index, away.Index, 0, 2), 0), forfeit);
        Assert.Throws<InvalidOperationException>(() => KnockoutMatch.FromReport(200, home, away, new MatchReport { HomeGoals = 1, AwayGoals = 1 }));
    }

    /// <summary>
    /// Ganze Play-offs über mehrere Startwerte: Ein Spiel mit zwei Marken steht nur dann gleich, wenn der Gast gewinnt, und die
    /// Begegnungstabelle des Managers enthält denselben Endstand.
    /// </summary>
    [Fact]
    public void PlayedPlayoffs_TieOnlyWithAwayWinner_MeetingTableHasFinalScore()
    {
        int shootouts = 0, meetings = 0;
        // Unter 1–20 haben nur die Saaten 18 und 19 ein Penaltyschießen mit Manager; die Probe hängt an der Saat.
        for (var seed = 15; seed <= 20; seed++)
        {
            var game = TestGames.Create(seed);
            TestSeason.PlayRegularSeason(game);
            for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running && guard < 200; guard++)
            {
                var before = game.Seasons.PlayoffResults.Count;
                game.Continue();
                foreach (var m in game.Seasons.PlayoffResults.Skip(before))
                {
                    var series = game.Seasons.Playoffs!.Rounds.SelectMany(r => r).Single(s => s.Games.Contains(m));
                    var tied = series.MarksOf(series.Games.ToList().IndexOf(m)) == PlayoffSeries.TieMarks;
                    shootouts += tied ? 1 : 0;
                    Assert.True(m.HomeGoals != m.AwayGoals || m.Winner == m.Away, $"Saat {seed}: {m}");
                    var own = game.Managers[0].ClubIndex;
                    if (!tied || !m.Involves(own))
                        continue;
                    var (goals, against) = m.Home == own ? (m.HomeGoals, m.AwayGoals) : (m.AwayGoals, m.HomeGoals);
                    Assert.Contains(goals + (against << 4) & 0xFF, game.Cups.MeetingTable(0).Select(v => v & 0xFF));
                    meetings++;
                }
            }
        }
        Assert.True(meetings > 0, "kein Penaltyschießen mit Manager");
        Assert.True(shootouts > 0, "kein Penaltyschießen in den Play-offs");
    }

    /// <summary>
    /// Stände aus 0.91 enthalten nach einem Penaltyschießen den Gleichstand mit Sieger. Die Treffer stehen dort nicht, also bleibt das
    /// Ergebnis beim Laden, wie es ist: Sieger, Serie und Marken unverändert.
    /// </summary>
    [Fact]
    public void OldSave_TieWithHomeWinner_LoadsUnchanged()
    {
        var game = TestGames.Create(3);
        TestSeason.PlayRegularSeason(game);
        while (game.Seasons.Playoffs is null)
            game.Continue();
        var series = game.Seasons.Playoffs.Rounds[0][0];
        series.WritableGames.Clear();
        series.Marks.Clear();
        series.Add(new KnockoutMatch(200, series.HomeClub, series.AwayClub, 2, 2, series.HomeClub), PlayoffSeries.TieMarks);

        var loaded = SaveGame.Load(SaveGame.Save(game));

        Assert.True(loaded.Success, loaded.Error);
        var again = loaded.Game!.Seasons.Playoffs!.Rounds[0][0];
        Assert.Equal(series.Games, again.Games);
        Assert.Equal((1, 0, PlayoffSeries.TieMarks), (again.Wins(series.HomeClub), again.Wins(series.AwayClub), again.MarksOf(0)));
    }
}
