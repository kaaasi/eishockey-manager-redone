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

    /// <summary>
    /// WM-Endrunde ohne eigenes Land mit Schalter „WM-Spiele“: Die Paarungen nehmen den schnellen Weg 0x3731F, dessen Schluss (Datei 0x377C2 →
    /// 0x3860D) zeigt „WM-Endrundenspiele“ mit Minute 60 und den fertigen Ergebnissen, ohne „Spiele laufen“. Vorher keine Seite.
    /// </summary>
    [GameDataFact]
    public void WorldCupKnockout_WithoutOwnNation_PageAfterFastPath()
    {
        var d = FlowTests.CreateDriver();
        var game = Core.NewGame.Create(d.Host.Assets.Database, Setup(), 5);
        var first = SeasonCalendar.DaysOf(DayEvents.WorldCup)[WorldCup.GroupDates];
        while (game.CurrentDay < first && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver
               && (game.Cups.WorldCup?.Groups.Sum(g => g.Results.Count) ?? 0) < 30)
        {
            var before = SaveGame.Save(game);
            game.Continue();
            if (game.Cups.WorldCup?.Knockout.Count > 0)
            {
                game = SaveGame.Load(before).Game!; // der Schritt mit der ersten Endrunde läuft über die Oberfläche
                break;
            }
        }
        Assert.Null(game.National.NationalCoach);
        game.Options.ShowWorldCup = true;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        WorldCupKnockoutScreen? page = null;
        LiveMatchScreen? live = null;
        for (var i = 0; i < 20000 && page is null; i++)
        {
            live = d.Host.Current as LiveMatchScreen ?? live;
            page = d.Host.Current as WorldCupKnockoutScreen;
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (page is null)
                d.Frame(input => { input.MouseX = input.MouseY = 5; input.RightClick = d.Host.Current is not (LiveMatchScreen or MatchDayScreen); });
        }
        Assert.NotNull(page);
        Assert.Equal(60, live!.DisplayMinute);
        Assert.False(live.ShowingRunning);
        var day = live.Session.Day!;
        Assert.True(day.AlreadyPlayed);
        Assert.Equal(4, day.Matches.Count);
        d.RightClick(5, 5);
        for (var i = 0; i < 5 && !live.Done; i++)
            d.Frame();
        Assert.True(live.Done);
    }

    /// <summary>
    /// Europapokal-Gruppentermine über den Live-Tag der Session: Ist der eigene Verein nicht spielfähig (Spielwertung, keine Reihe), erscheinen
    /// mit und ohne Markierung dieselben Seiten nach 20, 40 und 60. Vorher entfielen sie mit Markierung an jedem Termin.
    /// </summary>
    [GameDataFact]
    public void EuropeanCup_WatchedClubForfeits_SamePagesAsUnwatched()
    {
        var unwatched = EuropeanCupPages(watched: false, forfeits: true);
        var watched = EuropeanCupPages(watched: true, forfeits: true);
        var playing = EuropeanCupPages(watched: true, forfeits: false);
        Assert.Equal(0, unwatched.Rows);
        Assert.Equal(0, watched.Rows);
        Assert.Equal(3, playing.Rows);
        Assert.Equal(SeasonCalendar.DaysOf(DayEvents.EuropeanCup).Take(3).SelectMany(d => new[] { (d, 20), (d, 40), (d, 60) }), unwatched.Pages);
        Assert.Equal(unwatched.Pages, watched.Pages);
        Assert.Equal(unwatched.Pages, playing.Pages);
    }

    private static (List<(int Day, int Minute)> Pages, int Rows) EuropeanCupPages(bool watched, bool forfeits)
    {
        var session = new GameSession(Core.NewGame.Create(FlowTests.CreateDriver().Host.Assets.Database, Setup(), 1));
        var game = session.Game;
        (game.Options.ShowEuropeanCup, game.Options.WritableReports[0]) = (true, true);
        game.Clubs[2].SetWatchMode(watched ? GameState.WatchLive : GameState.WatchOff);
        var dates = SeasonCalendar.DaysOf(DayEvents.EuropeanCup);
        var pages = new List<(int, int)>();
        var rows = 0;
        for (var guard = 0; game.CurrentDay <= dates[2]; guard++)
        {
            Assert.True(guard < 200, "dritter Europapokal-Termin nicht erreicht");
            if (forfeits && dates.Contains(game.CurrentDay))
                foreach (var p in game.Clubs[2].Players)
                    p.SetInjuredGames(5);
            var run = session.StartLive(stopsAt: d => LivePageScreens.Any(game, d));
            while (run.Day is { } day)
            {
                var europe = day.Matches[0].Competition == MatchCompetition.EuropeanCup;
                rows += europe ? day.Matches.Count(m => m.Row is not null) : 0;
                while (run.Step())
                    if (europe && day.Minute is 20 or 40 or 60)
                        Add(day);
                if (europe && day.Minute == 60 && !pages.Contains((game.CurrentDay, 60)))
                    Add(day);
                run.Release();
            }
        }
        return (pages, rows);

        void Add(LiveMatchDay day) =>
            pages.AddRange(LivePageScreens.For(game, day, day.Minute).Select(_ => (game.CurrentDay, day.Minute)));
    }

    /// <summary>
    /// [ORIGINAL] Ein Banner je Spieltagsablauf (0x35D5D vor 0x36B5D): Play-offs und Aufstiegsgruppen eines Tages halten ohne Reihe je Teil,
    /// „Play-Off / Aufstiegsrunden“ erscheint trotzdem nur einmal je Tag.
    /// </summary>
    [GameDataFact]
    public void PostseasonDay_NotWatched_OneBannerPerDay()
    {
        var d = FlowTests.CreateDriver();
        // Saat 1 statt 5 – Werbebewertung und Platzwahl ohne Meisterplatz ziehen beim Spielstart (Datei 0x54CC2, 0x29CCC). Die Probe braucht einen
        // Tag, an dem Play-offs und Aufstiegsgruppen halten; das gilt unter den Saaten 1–12 überall außer bei 5.
        var game = Core.NewGame.Create(d.Host.Assets.Database, Setup(), 1);
        game.Clubs[2].SetWatchMode(GameState.WatchOff);
        foreach (var i in new[] { 0, 1, 3, 4, 6, 7 })
            game.Options.WritableReports[i] = true;
        var dates = SeasonCalendar.DaysOf(DayEvents.Playoffs);
        while (game.CurrentDay <= dates[0]) // am ersten Tag kündigt ein eigener Schritt die Runden an
            game.Continue();
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        var text = SeasonInfo.BannerText(Competition.Playoffs);
        var halts = new HashSet<LiveMatchDay>();
        var days = new HashSet<int>();
        var (banners, shown) = (0, false);
        for (var i = 0; i < 20000 && (days.Count < 2 || d.Host.Current is not MainMenuScreen); i++)
        {
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen live)
            {
                if (live.Session.Day is { } day && day.Matches[0].Competition is MatchCompetition.Playoff or MatchCompetition.Relegation)
                {
                    halts.Add(live.Session.Day!);
                    days.Add(d.Game.CurrentDay);
                }
                d.Press(Key.Enter);
            }
            else
                d.Frame(input => { input.MouseX = input.MouseY = 5; input.RightClick = d.Host.Current is not MatchDayScreen; });
            var now = d.Host.Current is MatchDayScreen { CurrentBanner: { } banner } && banner == text;
            banners += now && !shown ? 1 : 0;
            shown = now;
        }
        Assert.True(days.Count >= 2 && halts.Count > days.Count, $"{halts.Count} Teile an {days.Count} Tagen");
        Assert.Equal(days.Count, banners);
    }
}
