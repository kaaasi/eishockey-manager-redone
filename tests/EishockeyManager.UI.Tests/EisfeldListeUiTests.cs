using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Ergebnisliste am Ende eines Spieltags auf dem Dauer-Eisfeld (<see cref="LivePageScreens.AfterRink"/>, <c>docs/analyse/torszene-dauer.md</c> §12). Das
/// Original zeigt sie nur nach einem gezeigten Penaltyschießen (Seitenwähler Datei 0x3A9D8–0x3A9FE); das Remake zeigt sie in jedem Wettbewerb
/// genau einmal. Vorher rot: keine Seite außer nach dem gezeigten Penaltyschießen.
/// </summary>
public sealed class EisfeldListeUiTests
{
    private const int Rink = GameOptions.PermanentRinkLiveMode;

    /// <summary>Ende des Termins; „Other“: nur eine nicht gezeigte Paarung geht weiter.</summary>
    public enum End { Regular, Overtime, OtherOvertime, Shootout, OtherShootout }

    private sealed record Page(Screen Screen, int Minute, byte[] Pixels, bool RinkStands);

    private sealed record Run(ScreenDriver Driver, LiveMatchScreen Live, LiveMatchDay Day, List<Page> Pages, List<byte[]> Expected);

    private static byte[] Pixels(ScreenDriver d, Screen screen)
    {
        var surface = new Surface();
        screen.Draw(surface, d.Host.View);
        return surface.Pixels.ToArray();
    }

    private static int MinuteOf(Screen screen) => (int)(screen.GetType().GetProperty("LiveMinute")?.GetValue(screen)
        ?? screen.GetType().GetField("_liveMinute", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(screen))!;

    private static void ShowResults(GameOptions options)
    {
        foreach (var league in Enum.GetValues<League>())
            options.WritableReports[GameOptions.ReportIndex(ReportKind.Results, league)] = true;
        options.ShowDebCup = options.ShowEuropeanCup = options.ShowWorldCup = true;
    }

    /// <summary>Öffnet den Live-Bildschirm am Termin <paramref name="day"/> (Tag der Zeitleiste) des Wettbewerbs.</summary>
    private static (ScreenDriver D, LiveMatchScreen Live) Open(MatchCompetition competition, int liveMode, int seed, int? day = null,
        Func<GameState, IEnumerable<int>>? watched = null)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        var game = Core.NewGame.Create(d.Host.Assets.Database, setup, seed);
        ShowResults(game.Options);
        game.Options.MatchSpeed = 60;
        game.Options.LiveMode = liveMode;
        if (day is { } target)
            while (game.CurrentDay < target && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
                game.Continue();
        if (watched is not null)
        {
            foreach (var club in game.Clubs)
                club.SetWatchMode(GameState.WatchOff);
            foreach (var club in watched(game))
                game.Clubs[club].SetWatchMode(GameState.WatchLive);
        }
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
        throw new InvalidOperationException($"kein Live-Termin {competition}, Tag {d.Host.View.Game.CurrentDay}");
    }

    /// <summary>Öffnet den Live-Bildschirm am ersten Gruppentermin bzw. Termin der Endrunde mit dem Land des Bundestrainers („nur Weltkugel“).</summary>
    private static (ScreenDriver D, LiveMatchScreen Live)? OpenWorldCup(bool knockOut, int liveMode, int seed)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "TRAINER", Head = 0, ClubIndex = 5, StartLeague = Core.NewGame.DatabaseLeague(5) ?? League.Oberliga });
        if (setup.ClubCompetitions)
            Assert.True(setup.ToggleClubCompetitions());
        if (!setup.EuropeAndWorldCup)
            Assert.True(setup.ToggleEuropeAndWorldCup());
        var game = Core.NewGame.Create(d.Host.Assets.Database, setup, seed);
        game.Continue();
        game.National.AutoNominate();
        ShowResults(game.Options);
        game.Options.MatchSpeed = 60;
        game.Options.LiveMode = liveMode;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 5000 && game.Seasons.Phase is not (SeasonPhase.SeasonOver or SeasonPhase.GameOver); guard++)
        {
            if (d.Host.Current is LiveMatchScreen { ShowingRunning: false } live && live.Session.Day!.Matches[0].KnockOut == knockOut)
                return (d, live);
            d.Advance();
        }
        return null; // Land in der Vorrunde ausgeschieden
    }

    /// <summary>Stellt vor den Minuten 60 und 70 den Stand her, mit dem der Termin wie verlangt endet.</summary>
    private static void Force(LiveMatchDay day, End end)
    {
        if (day.Minute is not (>= 50 and < 60 or > 60 and < 70))
            return;
        foreach (var m in day.Matches.Where(m => m.Running && m.KnockOut))
        {
            var shown = m.Row is not null;
            var tied = end switch
            {
                End.Regular => false,
                End.Overtime => shown && day.Minute < 60,
                End.OtherOvertime => !shown && day.Minute < 60,
                End.Shootout => shown,
                _ => !shown,
            };
            m.Report.HomeGoals = m.Report.AwayGoals + (tied ? 0 : 1);
        }
    }

    private static bool EndsAs(LiveMatchDay day, End end)
    {
        bool Any(bool shown, Func<LiveMatch, bool> test) => day.Matches.Any(m => m.Stepped && m.Row is not null == shown && test(m));
        static bool Shootout(LiveMatch m) => m.Report.ShootoutHomeWins is not null;
        static bool Overtime(LiveMatch m) => m.Report.Overtime;
        return end switch
        {
            End.Regular => day.Minute == 60,
            End.Overtime => Any(true, Overtime) && !Any(false, Overtime) && !Any(true, Shootout),
            End.OtherOvertime => !Any(true, Overtime) && Any(false, Overtime) && !Any(false, Shootout),
            End.Shootout => Any(true, Shootout) && !Any(false, Overtime),
            _ => !Any(true, Overtime) && Any(false, Shootout),
        };
    }

    /// <summary>Spielt den Termin; <c>Expected</c> sind die Seiten, die der Seitenwähler ohne Eis beim letzten Aufruf zeigt.</summary>
    private static Run Play(ScreenDriver d, LiveMatchScreen live, End end)
    {
        var day = live.Session.Day!;
        var pages = new List<Page>();
        List<byte[]> expected = [];
        for (var i = 0; !live.Done; i++)
        {
            Assert.True(i < 400_000, "Spieltag endet nicht");
            Force(day, end);
            if (live.ShowingPage && d.Host.Current != live)
            {
                var screen = d.Host.Current!;
                pages.Add(new Page(screen, MinuteOf(screen), Pixels(d, screen), live.Rink is not null));
                if (!day.Running)
                {
                    var shootout = day.Matches.Any(m => m.Stepped && m.Report.ShootoutHomeWins is not null);
                    expected = [.. LivePageScreens.For(d.Host.View.Game, day, day.Minute, shootout, permanentRink: false)
                        .SelectMany(p => LivePageScreens.Create(d.Host, live, day, p, day.Minute, shootout)).Select(s => Pixels(d, s))];
                }
                d.RightClick(5, 5);
            }
            else if (live.ShowingShootout || live.WaitingForClick)
                d.Click(160, 120);
            else
                d.LiveFrame();
        }
        return new Run(d, live, day, pages, expected);
    }

    private static Run PlayUntil(End end, Func<int, (ScreenDriver, LiveMatchScreen)?> open)
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            if (open(seed) is not var (d, live))
                continue;
            var run = Play(d, live, end);
            if (EndsAs(run.Day, end))
                return run;
        }
        throw new InvalidOperationException($"Ende {end} nicht entstanden");
    }

    /// <summary>
    /// DEB-Pokal: [ORIGINAL] Darstellung 0 und 1 zeigen die Liste nach Minute 60, 65 und 70 und nach jedem Penaltyschießen noch einmal (Datei
    /// 0x37192–0x372AC). Mit Dauer-Eisfeld erscheint genau die letzte davon, erst nach dem Abbau des Eises.
    /// </summary>
    [GameDataTheory]
    [InlineData(End.Regular, 0, new[] { 60 })]
    [InlineData(End.Regular, 1, new[] { 60 })]
    [InlineData(End.Regular, Rink, new[] { 60 })]
    [InlineData(End.Overtime, 0, new[] { 60, 65, 70 })]
    [InlineData(End.Overtime, 1, new[] { 60, 65, 70 })]
    [InlineData(End.Overtime, Rink, new[] { 70 })]
    [InlineData(End.OtherOvertime, 1, new[] { 60, 65, 70 })]
    [InlineData(End.OtherOvertime, Rink, new[] { 70 })]
    [InlineData(End.Shootout, 0, new[] { 60, 65, 70, 70 })]
    [InlineData(End.Shootout, 1, new[] { 60, 65, 70, 70 })]
    [InlineData(End.Shootout, Rink, new[] { 70 })]
    [InlineData(End.OtherShootout, 1, new[] { 60, 65, 70, 70 })]
    [InlineData(End.OtherShootout, Rink, new[] { 70 })]
    public void DebCup_ListAtEnd(End end, int liveMode, int[] minutes)
    {
        var run = PlayUntil(end, seed => Open(MatchCompetition.DebCup, liveMode, seed));
        Assert.Equal(liveMode == Rink, run.Live.PermanentRink);
        Assert.Equal(minutes, run.Pages.Select(p => p.Minute));
        Assert.All(run.Pages, p => Assert.False(p.RinkStands));
        Assert.Equal(Assert.Single(run.Expected), run.Pages[^1].Pixels);
        // Endstand aller Paarungen des Termins mit Marken: ein Punkt nach der Verlängerung, zwei nach dem Penaltyschießen.
        var rows = Assert.IsType<DebCupGamesScreen>(run.Pages[^1].Screen).Overview!.Groups.SelectMany(g => g.Rows).ToList();
        Assert.All(run.Day.Matches.Where(m => m.Stepped), m =>
        {
            var row = Assert.Single(rows, r => (r.LeftClub, r.RightClub) == (m.Home.Index, m.Away.Index)
                || (r.LeftClub, r.RightClub) == (m.Away.Index, m.Home.Index));
            var extra = m.Report.ShootoutGoals ?? (0, 0);
            var (home, away) = (m.Report.HomeGoals + extra.Home, m.Report.AwayGoals + extra.Away);
            var dots = m.Report.ShootoutGoals is not null ? 2 : m.Report.Overtime ? 1 : 0;
            Assert.Equal(row.LeftClub == m.Home.Index ? new DebCupResult(home, away, dots) : new DebCupResult(away, home, dots), row.Results[^1]);
        });
    }

    /// <summary>Ligaspieltag: je Liga mit „Ergebnisse“ eine Seite nach Minute 60, auch die Kopfzeile der zweiten und dritten wie in Darstellung 1.</summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(Rink)]
    public void League_ListsAtEnd(int liveMode)
    {
        var (d, live) = Open(MatchCompetition.League, liveMode, 5);
        var run = Play(d, live, End.Regular);
        var screens = run.Pages.Select(p => Assert.IsType<LeaguePairingsScreen>(p.Screen)).ToList();
        Assert.Equal(Enum.GetValues<League>(), screens.Select(s => s.League));
        Assert.All(screens, s => Assert.Equal(60, s.LiveMinute));
        Assert.All(run.Pages, p => Assert.False(p.RinkStands));
        for (var i = 0; i < screens.Count; i++)
            Assert.Equal(LeaguePairingsScreen.LiveHeader(screens[i].League, 1, i > 0, 60), screens[i].Page!.Header);
        Assert.All(screens.SelectMany(s => s.Page!.Rows), r =>
        {
            var match = run.Day.MatchOf(r.Home)!;
            Assert.Equal((match.Report.HomeGoals, match.Report.AwayGoals), r.Result);
        });
    }

    /// <summary>
    /// Play-offs und Aufstiegsrunden: nach 60 Minuten alle Ergebnisseiten, nach einer Verlängerung jede einmal. Die Aufstiegsgruppen enden nach 60
    /// Minuten; ihre Ergebnisse gehen nicht verloren, die Play-offs stehen mit dem Endstand am Schluss.
    /// </summary>
    [GameDataTheory]
    [InlineData(End.Regular, 1)]
    [InlineData(End.Regular, Rink)]
    [InlineData(End.Overtime, 1)]
    [InlineData(End.Overtime, Rink)]
    [InlineData(End.Shootout, 1)]
    [InlineData(End.Shootout, Rink)]
    public void Playoffs_ListsAtEnd(End end, int liveMode)
    {
        var run = PlayUntil(end, seed => Open(MatchCompetition.Playoff, liveMode, seed, SeasonCalendar.DaysOf(DayEvents.Playoffs)[0],
            game => [game.Seasons.Playoffs!.Rounds[0][0].NextPairing.Home]));
        (string, int)[] regular = [("PlayoffGamesScreen", 60), ("PromotionRoundScreen", 60), ("PromotionRoundScreen", 60)];
        (string, int)[] later = end == End.Regular ? [] : [("PlayoffGamesScreen", 65), ("PlayoffGamesScreen", 70)];
        (string, int)[] shootout = end == End.Shootout ? [("PlayoffGamesScreen", 70)] : [];
        (string, int)[] expected = liveMode != Rink ? [.. regular, .. later, .. shootout]
            : end == End.Regular ? regular
            : [.. regular.Skip(1), ("PlayoffGamesScreen", 70)];
        Assert.Equal(expected, run.Pages.Select(p => (p.Screen.GetType().Name, p.Minute)));
        Assert.Equal(run.Expected, run.Pages.TakeLast(run.Expected.Count).Select(p => p.Pixels));
        Assert.NotEmpty(run.Expected);
        Assert.All(run.Pages, p => Assert.False(p.RinkStands));
    }

    /// <summary>
    /// Europapokal: eine Liste je Termin. Das Remake rechnet die beiden Gruppen nacheinander; mit gezeigten Spielen in beiden erscheint sie erst
    /// nach der zweiten und enthält auch die Ergebnisse der ersten.
    /// </summary>
    [GameDataTheory]
    [InlineData(new[] { 0 })]
    [InlineData(new[] { 1 })]
    [InlineData(new[] { 0, 1 })]
    public void EuropeanCup_OneListAtEnd(int[] watchedGroups)
    {
        var (d, live) = Open(MatchCompetition.EuropeanCup, Rink, 5, SeasonCalendar.DaysOf(DayEvents.EuropeanCup)[0],
            game => watchedGroups.Select(g => game.Cups.EuropeanCup!.Groups[g].Pairings(0)[0].Home));
        var lists = new List<(int Part, EuropeanCupScreen Screen)>();
        for (var part = 0; part < watchedGroups.Length; part++)
        {
            Assert.True(live.PermanentRink);
            var run = Play(d, live, End.Regular);
            lists.AddRange(run.Pages.Select(p => (part, Assert.IsType<EuropeanCupScreen>(p.Screen))));
            Assert.All(run.Pages, p => Assert.False(p.RinkStands));
            for (var i = 0; i < 1000 && part + 1 < watchedGroups.Length && (d.Host.Current is not LiveMatchScreen next || next == live); i++)
                d.Frame();
            live = d.Host.Current as LiveMatchScreen ?? live;
        }
        var (last, list) = Assert.Single(lists);
        Assert.Equal((watchedGroups.Length - 1, 60, 0), (last, list.LiveMinute!.Value, list.View));
        if (watchedGroups[0] == 0)
        {
            Assert.All(Enumerable.Range(0, 2), p => Assert.NotNull(list.Cell(0, p, 0)));
            Assert.Equal(8, list.Standings!.Sum(r => r.PointsPlus + r.PointsMinus));
        }
    }

    /// <summary>WM: nach einem Gruppentermin die Paarungen beider Gruppen, in der Endrunde ihre Seite, beides wie in Darstellung 1.</summary>
    [GameDataTheory]
    [InlineData(false, End.Regular, 1)]
    [InlineData(false, End.Regular, Rink)]
    [InlineData(true, End.Regular, 1)]
    [InlineData(true, End.Regular, Rink)]
    [InlineData(true, End.Overtime, 1)]
    [InlineData(true, End.Overtime, Rink)]
    [InlineData(true, End.Shootout, 1)]
    [InlineData(true, End.Shootout, Rink)]
    public void WorldCup_ListAtEnd(bool knockOut, End end, int liveMode)
    {
        var run = PlayUntil(end, seed => OpenWorldCup(knockOut, liveMode, seed));
        int[] minutes = (end, liveMode) switch
        {
            (End.Regular, _) => [60],
            (_, Rink) => [70],
            (End.Overtime, _) => [60, 65, 70],
            _ => [60, 65, 70, 70],
        };
        Assert.Equal(knockOut ? minutes : [60, 60], run.Pages.Select(p => p.Minute));
        Assert.All(run.Pages, p => Assert.IsType(knockOut ? typeof(WorldCupKnockoutScreen) : typeof(CupPairingsScreen), p.Screen));
        Assert.All(run.Pages, p => Assert.False(p.RinkStands));
        Assert.Equal(run.Expected, run.Pages.TakeLast(run.Expected.Count).Select(p => p.Pixels));
        Assert.Equal(knockOut ? 1 : 2, run.Expected.Count);
    }

    /// <summary>Ohne die Ergebnisse in den Optionen erscheint auch auf dem Dauer-Eisfeld keine Liste.</summary>
    [GameDataFact]
    public void SwitchOff_NoList()
    {
        var (d, live) = Open(MatchCompetition.DebCup, Rink, 1);
        d.Game.Options.ShowDebCup = false;
        Assert.Empty(Play(d, live, End.Regular).Pages);
    }

    /// <summary>
    /// Ein Klick auf das Eis, auch im letzten Bild des Spiels, schließt die Liste nicht mit. Sie schließt mit Linksklick, Rechtsklick, Enter und Esc
    /// genau wie in Darstellung 1; danach steht kein Live-Bildschirm mehr, sondern der Hintergrund.
    /// </summary>
    [GameDataTheory]
    [InlineData("links")]
    [InlineData("rechts")]
    [InlineData("enter")]
    [InlineData("esc")]
    public void List_ClosesLikeInOtherModes(string close)
    {
        void Close(ScreenDriver d)
        {
            switch (close)
            {
                case "links": d.Click(5, 235); break;
                case "rechts": d.RightClick(5, 235); break;
                case "enter": d.Press(Key.Enter); break;
                default: d.Press(Key.Escape); break;
            }
        }
        var closed = new List<bool>();
        foreach (var liveMode in new[] { 1, Rink })
        {
            var (d, live) = Open(MatchCompetition.DebCup, liveMode, 1);
            for (var i = 0; !live.ShowingPage; i++)
            {
                Assert.True(i < 400_000 && !live.Done, "keine Liste");
                Force(live.Session.Day!, End.Regular);
                if (d.Host.Current is GoalSceneScreen || (liveMode != Rink && !live.WaitingForClick))
                    d.LiveFrame();
                else
                    d.Click(160, 235); // jedes Bild ein Klick, also auch das letzte vor der Liste
            }
            var list = Assert.IsType<DebCupGamesScreen>(d.Host.Current);
            d.Frames(30);
            Assert.Same(list, d.Host.Current);
            Close(d);
            closed.Add(!ReferenceEquals(list, d.Host.Current));
            if (liveMode == Rink && closed[^1])
            {
                Assert.True(live.ShowingBackgroundOnly);
                d.Frame();
                Assert.True(live.Done);
            }
        }
        Assert.Equal(closed[0], closed[1]);
        Assert.True(closed[1] || close == "links", close);
    }

    /// <summary>
    /// Die Liste ändert nichts: Der Spielstand samt beiden Zufallszuständen ist nach dem Tag bytegleich, ob sie erscheint oder der Spieltag mit Enter
    /// abgebrochen wird. Beim Abbruch erscheint wie in Darstellung 0 und 1 keine Liste.
    /// </summary>
    [GameDataTheory]
    [InlineData(MatchCompetition.DebCup)]
    [InlineData(MatchCompetition.League)]
    public void List_LeavesGameStateUntouched(MatchCompetition competition)
    {
        byte[] PlayDay(bool abort)
        {
            var (d, live) = Open(competition, Rink, 3);
            var page = false;
            for (var i = 0; d.Host.Current is not MainMenuScreen; i++)
            {
                Assert.True(i < 400_000, "Spieltag endet nicht");
                page |= live.ShowingPage;
                if (abort && !live.Done && d.Host.Current == live)
                    d.Press(Key.Enter);
                else if (live.ShowingPage && d.Host.Current != live || d.Host.Current is TableScreen)
                    d.RightClick(5, 235);
                else if (live.ShowingShootout)
                    d.Click(160, 120);
                else
                    d.Frame();
            }
            Assert.Equal(!abort, page);
            return SaveGame.Save(d.Game);
        }
        Assert.Equal(PlayDay(abort: true), PlayDay(abort: false));
    }
}
