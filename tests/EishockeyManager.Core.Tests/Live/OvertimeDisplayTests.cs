using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Live-Anzeige in der Verlängerung und Seiten nach dem Drittel ohne Anzeige. [ORIGINAL] 0x32AA3 löscht DGROUP 0x5A56 nach Minute 60
/// und setzt ihn nur für eine zum Zusehen markierte Paarung im Gleichstand (Datei 0x32AAD, 0x32BD1–0x32C6E); der Seitenwähler
/// 0x3A88A läuft nach jedem Drittel ohne Blick auf die Anzeige (Datei 0x3858C–0x386CD).
/// </summary>
public class OvertimeDisplayTests
{
    private static LiveMatchDay CupDay(GameState game, int seed)
    {
        var clubs = game.LeagueClubs(League.Bundesliga).ToList();
        var own = game.Clubs[game.ActiveManager.ClubIndex];
        var others = clubs.Where(c => c != own).ToList();
        var random = OriginalRandom.FromSeed(seed);
        return LiveMatchDay.Begin(game, [
            new LiveFixture(own, others[0], MatchCompetition.DebCup, KnockOut: true, random),
            new LiveFixture(others[1], others[2], MatchCompetition.DebCup, KnockOut: true, random),
            new LiveFixture(others[3], others[4], MatchCompetition.DebCup, KnockOut: true, random),
        ]);
    }

    /// <summary>Alle Fälle über 60 Startwerte: Anzeige läuft weiter genau dann, wenn die eigene (markierte) Paarung gleich steht.</summary>
    [Fact]
    public void Overtime_DisplayOnlyWithWatchedPairingLevel()
    {
        int watched = 0, foreign = 0;
        for (var seed = 1; seed <= 60; seed++)
        {
            var day = CupDay(TestGames.Create(4), seed);
            Assert.True(day.LiveDisplay);
            while (day.Minute < 60)
                day.Step();
            if (!day.Running)
                continue;
            var own = day.Matches[0];
            Assert.Equal(own.Running, day.LiveDisplay);
            Assert.All(day.Matches.Where(m => m.Running), m => Assert.Equal(own.Running, m.Setup.DayActive));
            if (own.Running)
                watched++;
            else
                foreign++;
        }
        Assert.True(watched > 0 && foreign > 0, $"{watched} eigene, {foreign} fremde Verlängerungen");
    }

    /// <summary>Hält der Live-Tag an einem Termin ohne Reihe? Nur mit eingeschalteter Seite.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LeagueDay_WithoutRow_HaltsOnlyForPages(bool results)
    {
        var session = new GameSession(TestGames.Create(4));
        var game = session.Game;
        game.Clubs[game.ActiveManager.ClubIndex].SetWatchMode(GameState.WatchOff);
        game.Options.WritableReports[1] = results; // „Ergebnisse 1.Liga“
        game.Options.WritableReports[4] = game.Options.WritableReports[7] = false;
        var halts = new List<(MatchCompetition Competition, bool Display)>();
        var run = session.StartLive(d => halts.Add((d.Matches[0].Competition, d.LiveDisplay)),
            d => LivePages.After(game.Options, 60, d.Matches[0].Competition, [League.Bundesliga]).Count > 0);
        while (!run.Completed)
        {
            while (run.Step())
            {
            }
            run.Release();
        }
        Assert.Equal(results ? [(MatchCompetition.League, false)] : [], halts.Where(h => h.Competition == MatchCompetition.League));
    }

    /// <summary>
    /// Der Halt ohne Reihe ändert nichts am Spiel: derselbe Tag über <see cref="GameState.Continue"/> und über den Live-Tag mit allen
    /// Seiten hat denselben Zufallsstand und dieselben Ergebnisse.
    /// </summary>
    [Fact]
    public void HaltsWithoutRow_SameResultsAndRandom()
    {
        GameState Play(bool live)
        {
            var session = new GameSession(TestGames.Create(6));
            session.Game.Clubs[session.Game.ActiveManager.ClubIndex].SetWatchMode(GameState.WatchOff);
            for (var i = 0; i < session.Game.Options.WritableReports.Length; i++)
                session.Game.Options.WritableReports[i] = true;
            for (var day = 0; day < 12; day++)
            {
                if (!live)
                {
                    session.Game.Continue();
                    continue;
                }
                var run = session.StartLive(stopsAt: _ => true);
                while (!run.Completed)
                {
                    while (run.Step())
                    {
                    }
                    run.Release();
                }
            }
            return session.Game;
        }

        var (a, b) = (Play(live: false), Play(live: true));
        Assert.Equal(a.OriginalRandom.Capture(), b.OriginalRandom.Capture());
        Assert.Equal(a.Cups.Results.Select(r => (r.Home, r.Away, r.HomeGoals, r.AwayGoals)), b.Cups.Results.Select(r => (r.Home, r.Away, r.HomeGoals, r.AwayGoals)));
    }
}
