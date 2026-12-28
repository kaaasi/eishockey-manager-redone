using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Minutenschleife ohne Live-Anzeige (<c>docs/analyse/live-spieltag.md</c> §8): Seiten nach dem Drittel hinter „Spiele laufen“
/// ([ORIGINAL] Datei 0x3858C–0x386CD) und Verlängerung fremder Paarungen ohne Klick und ohne Zwinkern (Datei 0x371EF, 0x32AAD, 0x3855F).
/// </summary>
public sealed class SeitenOhneAnzeigeUiTests
{
    private static (ScreenDriver D, LiveMatchScreen Live) LiveDay(MatchCompetition competition, int seed, Action<GameState> setup)
    {
        var d = FlowTests.CreateDriver();
        var game = Core.NewGame.Create(d.Host.Assets.Database, Setup(), seed);
        setup(game);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 20000; guard++)
        {
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen screen && screen.Session.Day?.Matches[0].Competition == competition)
                return (d, screen);
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein Termin " + competition);
    }

    private static GameSetup Setup()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        return setup;
    }

    /// <summary>
    /// Ligaspieltag ohne Zusehen mit „Drittelpause“ und „Ergebnisse 1.Liga“: „Spiele laufen“ bis Minute 20, dann die Ligaseite mit
    /// laufendem Stand, ebenso nach 40 und 60. Vorher erschien ohne Live-Bildschirm keine Seite.
    /// </summary>
    [GameDataFact]
    public void LeagueDay_NotWatched_PagesAfterEveryPeriod()
    {
        var (d, live) = LiveDay(MatchCompetition.League, 5, g =>
        {
            g.Clubs[2].SetWatchMode(GameState.WatchOff);
            (g.Options.WritableReports[0], g.Options.WritableReports[1]) = (true, true);
            g.Options.MatchSpeed = 0;
        });
        Assert.Empty(live.Session.Shown);
        var random = d.Game.OriginalRandom.LRandom;
        var pages = new List<int>();
        var frames = 0;
        for (var i = 0; i < 5000 && !live.Done; i++)
        {
            if (d.Host.Current is LeaguePairingsScreen page)
            {
                pages.Add(page.LiveMinute!.Value);
                var match = live.Session.Day!.MatchOf(2)!;
                Assert.Equal((match.Report.HomeGoals, match.Report.AwayGoals), page.Page!.Rows.Single(r => r.Home == match.Home.Index).Result);
                d.RightClick(5, 5);
                continue;
            }
            Assert.Same(live, d.Host.Current);
            Assert.True(live.ShowingRunning);
            Assert.False(live.WaitingForClick);
            frames++;
            d.Frame();
        }
        Assert.Equal([20, 40, 60], pages);
        Assert.InRange(frames, 60 * MatchDayScreen.FramesPerMinute, 61 * MatchDayScreen.FramesPerMinute);
        for (var i = 0; i < 2000 && d.Host.Current is not MainMenuScreen; i++)
            d.Frame(input => { input.RightClick = d.Host.Current is not MatchDayScreen; });
        Assert.IsType<MainMenuScreen>(d.Host.Current); // kein zweites „Spiele laufen“ für denselben Tag
    }

    /// <summary>Ein Klick spult „Spiele laufen“ bis zur nächsten Seite vor; Enter beendet den Tag.</summary>
    [GameDataFact]
    public void LeagueDay_NotWatched_ClickForwardsToNextPage()
    {
        var (d, live) = LiveDay(MatchCompetition.League, 5, g =>
        {
            g.Clubs[2].SetWatchMode(GameState.WatchOff);
            (g.Options.WritableReports[0], g.Options.WritableReports[1]) = (true, true);
        });
        d.Frames(3);
        d.Click(160, 120);
        Assert.IsType<LeaguePairingsScreen>(d.Host.Current);
        d.RightClick(5, 5);
        d.Frames(3);
        Assert.Same(live, d.Host.Current);
        d.Press(Key.Enter);
        Assert.True(live.Done);
    }

    /// <summary>
    /// DEB-Pokal: Steht nach Minute 60 nur eine fremde Paarung gleich, laufen die Minuten 61–70 ohne Live-Anzeige: „Spiele laufen“, kein
    /// Klick nach Minute 70 und kein Zwinkern aus dem gemeinsamen Zufall. Vorher zeigte das Remake den Live-Bildschirm weiter.
    /// </summary>
    [GameDataFact]
    public void DebCup_ForeignOvertime_RunsWithoutLiveDisplay()
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            var (d, live) = LiveDay(MatchCompetition.DebCup, seed, g =>
            {
                g.Options.MatchSpeed = 60;
                g.Options.LiveMode = 0;
            });
            var day = live.Session.Day!;
            var waits = new List<int>();
            var overtimeFrames = 0;
            for (var i = 0; i < 200000 && !live.Done; i++)
            {
                if (d.Host.Current != live)
                {
                    d.Frame(input => { input.MouseX = input.MouseY = 5; input.RightClick = true; });
                    continue;
                }
                if (live.WaitingForClick)
                {
                    waits.Add(live.DisplayMinute);
                    d.Click(160, 120);
                    continue;
                }
                if (day.Minute == 60 && day.Running && day.MatchOf(2)!.Running)
                    break; // eigene Verlängerung: anderer Fall
                if (day.Minute > 60)
                {
                    Assert.True(live.ShowingRunning);
                    overtimeFrames++;
                }
                d.Frame();
            }
            if (!live.Done || overtimeFrames == 0)
                continue;
            Assert.Equal([60], waits);
            return;
        }
        Assert.Fail("keine Verlängerung nur fremder Paarungen in zwölf Startwerten");
    }
}
