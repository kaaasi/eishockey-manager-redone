using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// [ORIGINAL] Die Anzeigetafel im Live-Spiel folgt den Meldungen (<c>docs/analyse/live-spieltag.md</c> §14, Nachbildung <c>live/tafel.py</c>): Jede Chance
/// zeichnet ihre Reihe nach der Meldung (Datei 0x541CB, Stand noch einmal Datei 0xABAA), alle Reihen zeichnen das Ende der Minute (Datei 0x3854A)
/// und jeder Neuaufbau 0x5353C. Alle Tests lesen das gezeichnete Bild, nicht den Spielstand.
/// </summary>
public sealed class LiveStandUiTests
{
    private const int FrameLimit = 120_000;

    private static (ScreenDriver Driver, LiveMatchScreen Live) LeagueDay(int speed, int liveMode, int managers = 1, int seed = 5)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        if (managers > 1)
        {
            var second = Enumerable.Range(0, Core.NewGame.SelectableClubs).First(c => Core.NewGame.DatabaseLeague(c) == League.ZweiteLiga);
            setup.Managers.Add(new ManagerSetup { Name = "M1", Head = 1, ClubIndex = second, StartLeague = League.ZweiteLiga });
        }
        var game = Core.NewGame.Create(d.Host.Assets.Database, setup, seed);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 5000; guard++)
        {
            game.Options.MatchSpeed = speed;
            game.Options.LiveMode = liveMode;
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen screen && screen.Session.Day?.Matches[0].Competition == MatchCompetition.League)
            {
                Assert.Equal(managers, screen.Session.Shown.Count);
                return (d, screen);
            }
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein Live-Ligaspieltag");
    }

    /// <summary>Erster DEB-Pokaltag des Managers; im Modus der Torszenen <paramref name="liveMode"/>, ohne Pokalseiten.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live, LiveMatch Match) DebCupDay(int seed, int liveMode)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        var game = Core.NewGame.Create(d.Host.Assets.Database, setup, seed);
        game.Options.ShowDebCup = false;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 20_000; guard++)
        {
            (game.Options.MatchSpeed, game.Options.LiveMode) = (60, liveMode);
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen screen && screen.Session.Day?.Matches[0].Competition == MatchCompetition.DebCup)
                return (d, screen, Assert.Single(screen.Session.Shown));
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein Pokaltag");
    }

    /// <summary>Spielt bis zum Ende des Spieltags; <paramref name="look"/> sieht jedes Bild des Live-Bildschirms.</summary>
    private static void Watch(ScreenDriver d, LiveMatchScreen live, Action look, Func<bool>? enough = null)
    {
        for (var frames = 0; !live.Done && enough?.Invoke() != true; frames++)
        {
            Assert.True(frames < FrameLimit, "Der Spieltag endet nicht.");
            if (d.Host.Current == live)
            {
                look();
                if (live.WaitingForClick)
                    d.Click(160, 120);
                else
                    d.Frame();
            }
            else if (d.Host.Current is GoalSceneScreen)
                d.Frame();
            else if (live.Session.Run.Intervening)
                d.Press(Key.Escape); // Aufstellung nach einer Verletzung
            else
                d.Press(Key.Enter); // Seite nach dem Drittel
        }
    }

    private static int ManagedSide(LiveMatch match) => match.HomeTeam is { Managed: true } ? 0 : 1;

    private static LiveTeam ManagedTeam(LiveMatch match) => (ManagedSide(match) == 0 ? match.HomeTeam : match.AwayTeam)!;

    /// <summary>Liest Stand und Balken einer Reihe aus dem Bild: gleiche Pixel wie eine Ziffer bzw. ein Balken auf demselben Grund.</summary>
    private sealed class DrawnBoard(ScreenDriver driver, LiveMatchScreen live)
    {
        private readonly Dictionary<(int X, int Row), string[]> _digits = [];
        private readonly Dictionary<(Rect Area, string Pixels), int> _bars = [];

        private static string Crop(Surface s, Rect r) => string.Concat(Enumerable.Range(r.Y, r.H).Select(y =>
            Convert.ToHexString(s.Pixels.AsSpan(y * Surface.Width + r.X, r.W))));

        private Surface Ground()
        {
            var s = new Surface();
            LiveMatchScreen.DrawBuild(s, driver.Host.Assets, driver.Game, live.Session.Shown, lamp: false);
            return s;
        }

        private int Digit(int x, int row)
        {
            var area = new Rect(x, LiveMatchScreen.RowStep * row + 6, LiveWidgets.DigitWidth, LiveWidgets.DigitHeight);
            if (!_digits.TryGetValue((x, row), out var known))
            {
                known = [.. Enumerable.Range(0, 10).Select(digit =>
                {
                    var s = Ground();
                    LiveWidgets.Digit(s, driver.Host.Assets, 0, digit, area.X, area.Y);
                    return Crop(s, area);
                })];
                Assert.Equal(10, known.Distinct().Count());
                _digits.Add((x, row), known);
            }
            var found = Array.IndexOf(known, Crop(driver.Surface, area));
            Assert.True(found >= 0, "keine Ziffer im Bild");
            return found;
        }

        public (int Home, int Away) Score(int row) => (10 * Digit(139, row) + Digit(148, row), 10 * Digit(160, row) + Digit(169, row));

        /// <summary>Länge eines waagerechten Balkens (0 Einsatz, 1 Angriff) in Pixeln.</summary>
        public int Bar(int row, int side, int which)
        {
            var area = new Rect(LiveMatchScreen.BoardX(side) + 39, LiveMatchScreen.BoardY(row) + 9 + 7 * which, 26, 2);
            return Match(area, value => s => LiveWidgets.HorizontalBar(s, area.X, area.Y, 25, value));
        }

        /// <summary>Höhe des Energiebalkens eines Mannschaftsteils in Pixeln.</summary>
        public int Energy(int row, int side, int part)
        {
            var (x, y) = (LiveMatchScreen.BoardX(side) + 24 * part, LiveMatchScreen.BoardY(row));
            return Match(new Rect(x + 2, y, 2, 26), value => s => LiveWidgets.VerticalBar(s, x, y, 25, value));
        }

        private int Match(Rect area, Func<int, Action<Surface>> draw)
        {
            var drawn = Crop(driver.Surface, area);
            if (_bars.TryGetValue((area, drawn), out var known))
                return known;
            var fits = Enumerable.Range(0, 26).Where(value =>
            {
                var s = Ground();
                draw(value)(s);
                return Crop(s, area) == drawn;
            }).ToList();
            return _bars[(area, drawn)] = Assert.Single(fits);
        }

        /// <summary>Spielerzahl mit Strafbank und Strafminuten der Seite als Bildausschnitt.</summary>
        public string Penalties(int row, int side)
        {
            var y = LiveMatchScreen.BoardY(row);
            return Crop(driver.Surface, new Rect(139 + 34 * side, y + 6, 4, 20)) + Crop(driver.Surface, new Rect(48 + 227 * side, y - 3, 34, 6));
        }

        /// <summary>Chancen je Drittel der Seite als Bildausschnitt.</summary>
        public string Chances(int row, int side) => Crop(driver.Surface, new Rect(88 + 136 * side, LiveMatchScreen.BoardY(row) + 5, 4, 23));
    }

    /// <summary>
    /// Ohne Torszenen: In jedem Bild des Spieltags zeigt jede Reihe genau die Tore, deren Meldung vorbei ist. Vorher wechselte der Stand schon
    /// vor „Chance:“.
    /// </summary>
    [GameDataTheory]
    [InlineData(40, 1)]
    [InlineData(60, 2)]
    public void Score_ChangesAfterItsMessage(int speed, int managers)
    {
        var (d, live) = LeagueDay(speed, liveMode: 0, managers);
        var board = new DrawnBoard(d, live);
        var shown = live.Session.Shown.ToList();
        var (goals, wasBusy) = (0, false);
        Watch(d, live, () =>
        {
            var busy = live.ReporterState.Busy;
            for (var row = 0; row < shown.Count; row++)
            {
                var announced = live.MessagesShown.Where(m => m.HomeClub == shown[row].Home.Index && m.Event == ReporterEvent.Goal).ToList();
                var current = busy && live.MessagesShown[^1] is { Event: ReporterEvent.Goal } last && last.HomeClub == shown[row].Home.Index;
                var (home, away) = board.Score(row);
                // Das Bild, mit dem die Meldung endet, zeigt noch den alten Stand.
                if (!wasBusy || busy)
                    Assert.Equal(announced.Count - (current ? 1 : 0), home + away);
                goals = Math.Max(goals, home + away);
            }
            wasBusy = busy;
        });
        Assert.True(goals >= 3, "zu wenige Tore");
        AssertFinalScore(live, d);
    }

    /// <summary>Am Ende des Spieltags steht in jeder Reihe der Endstand, auch nach Enter mitten in einer Tormeldung.</summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Score_AfterEnter_IsFinal(int liveMode)
    {
        var (d, live) = LeagueDay(0, liveMode);
        Watch(d, live, () => { }, () => live.ReporterState.Busy && live.MessagesShown[^1].Event == ReporterEvent.Goal);
        Assert.False(live.Done);
        d.Press(Key.Enter);
        Assert.True(live.Done);
        AssertFinalScore(live, d);
    }

    private static void AssertFinalScore(LiveMatchScreen live, ScreenDriver d)
    {
        live.Draw(d.Surface, d.Host.View);
        var board = new DrawnBoard(d, live);
        for (var row = 0; row < live.Session.Shown.Count; row++)
            Assert.Equal((live.Session.Shown[row].Report.HomeGoals, live.Session.Shown[row].Report.AwayGoals), board.Score(row));
    }

    /// <summary>
    /// Darstellung 1: Bis zur Szene steht der alte Stand. Der Abspieler baut den Bildschirm neu auf (Datei 0x56EB4), das Tor ist da schon gezählt
    /// (Datei 0xAB24): Der neue Stand steht ab dem ersten Bild nach der Szene, noch vor der Meldung. Die anderen Reihen zeigen ihre Tore erst nach ihrer Szene.
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    public void Score_ChangesWithRebuildAfterGoalScene(int managers)
    {
        var (d, live) = LeagueDay(50, liveMode: 1, managers);
        var board = new DrawnBoard(d, live);
        var shown = live.Session.Shown.ToList();
        var goals = 0;
        Watch(d, live, () =>
        {
            var total = 0;
            for (var row = 0; row < shown.Count; row++)
            {
                var played = live.ScenesShown.Count(s => s.Goal && s.Header.HomeName == shown[row].Home.Name);
                var (home, away) = board.Score(row);
                Assert.Equal(played, home + away);
                total += played;
            }
            goals = total;
        });
        Assert.True(goals >= 3, "zu wenige Tore");
        AssertFinalScore(live, d);
    }

    /// <summary>Dauer-Eisfeld: Die Kopfzeile zählt das Tor erst am Ende seiner Szene (Datei 0x56DD9–0x56E11).</summary>
    [GameDataFact]
    public void Score_PermanentRink_ChangesAtEndOfScene()
    {
        var (d, live) = LeagueDay(40, liveMode: 2);
        Assert.True(live.PermanentRink);
        var (goals, running) = (0, 0);
        for (var frames = 0; !live.Done; frames++)
        {
            Assert.True(frames < FrameLimit);
            if (d.Host.Current is GoalSceneScreen { Request.Goal: true } scene)
            {
                running++;
                Assert.Equal(goals, scene.Header.HomeGoals + scene.Header.AwayGoals);
            }
            else if (d.Host.Current == live && live.Rink is { } rink)
            {
                goals = live.ScenesShown.Count(s => s.Goal);
                Assert.Equal(goals, rink.Header.HomeGoals + rink.Header.AwayGoals);
            }
            if (d.Host.Current is GoalSceneScreen || d.Host.Current == live)
                d.Frame();
            else
                d.Press(Key.Enter);
        }
        Assert.True(goals > 0 && running > 0);
    }

    /// <summary>
    /// Ein Klick auf Einsatz oder Angriff schreibt den Wert sofort (Datei 0x38EFE, 0x38F40), zeichnet aber nichts. Der Balken wechselt mit der nächsten
    /// Tafel der Reihe, also nach der Chance oder am Ende der Minute. Vorher wechselte er im selben Bild.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Bar_ChangesWithNextBoard(int which)
    {
        var (d, live) = LeagueDay(0, liveMode: 0);
        var board = new DrawnBoard(d, live);
        var match = live.Session.Shown[0];
        var (side, team) = (ManagedSide(match), ManagedTeam(match));
        while (live.DisplayMinute < 5)
            d.Frame();
        d.Frame();
        var before = board.Bar(0, side, which);
        d.Click(LiveMatchScreen.BoardX(side) + 39 + 1, 24 + 7 * which);
        var expected = which == 0 ? team.Effort * 25 / 100 : team.AttackLevel * 25 / 7;
        Assert.InRange(expected, 0, 3);
        Assert.NotEqual(before, expected);
        for (; live.ClockMinute < 5; d.Frame())
            Assert.Equal(before, board.Bar(0, side, which));
        Assert.Equal(expected, board.Bar(0, side, which)); // ungerade Minute: kein Nachführen 0x939A
    }

    /// <summary>
    /// Ein Klick während der Meldungen einer schon gerechneten Minute erscheint im Original erst in der nächsten Minute, weil das Eingriffsmenü vor der
    /// Rechnung der Paarung fragt (Datei 0x37EB5). Der Wert selbst steht wie bisher sofort.
    /// </summary>
    [GameDataFact]
    public void Bar_ClickDuringMessage_ShowsInNextMinute()
    {
        var (d, live) = LeagueDay(0, liveMode: 0);
        var board = new DrawnBoard(d, live);
        var match = live.Session.Shown[0];
        var (side, team) = (ManagedSide(match), ManagedTeam(match));
        Watch(d, live, () => { }, () => live.ReporterState.Busy && live.DisplayMinute % 2 == 0 && live.DisplayMinute < 20);
        var minute = live.DisplayMinute;
        d.Click(LiveMatchScreen.BoardX(side) + 39 + 1, 24);
        Assert.InRange(team.Effort, 0, 12);
        for (; live.DisplayMinute == minute; d.Frame())
            Assert.True(board.Bar(0, side, 0) > 5);
        for (; live.ClockMinute == minute; d.Frame())
            Assert.True(board.Bar(0, side, 0) > 5);
        Assert.Equal(team.Effort * 25 / 100, board.Bar(0, side, 0));
    }

    /// <summary>[ORIGINAL] Der Neuaufbau nach den Optionen (Datei 0x37D54) und nach Aufstellung oder Taktik (Datei 0x543E6) zeigt die aktuellen Werte sofort.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Bar_AfterRebuild_IsCurrent(bool options)
    {
        var (d, live) = LeagueDay(0, liveMode: 0);
        var board = new DrawnBoard(d, live);
        var match = live.Session.Shown[0];
        var (side, team) = (ManagedSide(match), ManagedTeam(match));
        while (live.DisplayMinute < 5)
            d.Frame();
        d.Frame();
        var before = board.Bar(0, side, 1);
        d.Click(LiveMatchScreen.BoardX(side) + 39 + 1, 31);
        Assert.Equal(before, board.Bar(0, side, 1));
        if (options)
            d.Press(Key.Space);
        else
            d.Click(LiveMatchScreen.CrestX(side) + 5, 20);
        for (var frames = 0; d.Host.Current == live; frames++)
        {
            Assert.True(frames < 200);
            d.Frame();
        }
        if (options)
            d.RightClick(160, 120);
        else
            d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(team.AttackLevel * 25 / 7, board.Bar(0, side, 1));
        Assert.NotEqual(before, board.Bar(0, side, 1));
    }

    /// <summary>
    /// Die Tafel nach der Strafe: Der Reporter meldet sie ohne Tafel (Datei 0x35C73 → 0x52520), Feldspieler, Strafbank und Strafminuten stehen erst nach
    /// dem Ende der Minute da. Die Chancen wechseln nach der Meldung der Chance. Vorher stand beides schon vor der Meldung.
    /// </summary>
    [GameDataFact]
    public void PenaltiesAndChances_ChangeAfterMessages()
    {
        var (d, live) = LeagueDay(50, liveMode: 0);
        var board = new DrawnBoard(d, live);
        string[] Read() => [board.Penalties(0, 0), board.Penalties(0, 1), board.Chances(0, 0), board.Chances(0, 1)];
        var (minute, before, penalties, chances) = (0, Read(), 0, 0);
        (int Minute, int Kind)? pending = null;
        Watch(d, live, () =>
        {
            var now = Read();
            if (live.DisplayMinute != minute)
            {
                if (pending is { Kind: 0 })
                {
                    Assert.NotEqual(before[..2], now[..2]);
                    penalties++;
                }
                else if (pending is { Kind: 1 })
                {
                    Assert.NotEqual(before[2..], now[2..]);
                    chances++;
                }
                (minute, before, pending) = (live.DisplayMinute, now, null);
                return;
            }
            if (!live.ReporterState.Busy)
                return;
            var messages = live.MessagesShown.Where(m => m.Minute == minute).ToList();
            if (messages.Count != 1) // nur die erste Meldung der Minute
                return;
            Assert.Equal(before, now);
            pending = (minute, messages[0].Event is ReporterEvent.Minor or ReporterEvent.Major ? 0 : 1);
        });
        Assert.True(penalties > 0 && chances > 3, $"{penalties} Strafen, {chances} Chancen");
    }

    /// <summary>
    /// [ORIGINAL] Die Drittelpause 0x84D7(1) läuft vor dem Aufbau des Bildschirms (Datei 0x37A86, 0x37B42): Die erholte Energie steht schon vor der Rechnung der
    /// ersten Minute da. Vorher erst nach ihr.
    /// </summary>
    [GameDataFact]
    public void Energy_RecoversAtStartOfPeriod()
    {
        var (d, live) = LeagueDay(0, liveMode: 0);
        var board = new DrawnBoard(d, live);
        var match = live.Session.Shown[0];
        Watch(d, live, () => { }, () => live.DisplayMinute == 21 && d.Host.Current == live);
        d.Frame();
        Assert.Equal(20, live.Session.Day!.Minute); // noch nicht gerechnet
        foreach (var side in new[] { 0, 1 })
        foreach (var part in new[] { 0, 1 })
        {
            var team = (side == 0 ? match.HomeTeam : match.AwayTeam)!;
            var energy = MatchEngine.RecoveredEnergy(team.LineEnergy(part, team.Line(part)));
            Assert.Equal(Math.Max(0, (energy - 50) / 2), board.Energy(0, side, part));
        }
    }

    /// <summary>
    /// Aufstellung und zurück, während zwei Reihen gemeldet werden: Der Neuaufbau verrät kein Tor, dessen Meldung noch aussteht, und am Ende der Minute stimmt
    /// der Stand.
    /// </summary>
    [GameDataFact]
    public void Score_AfterInterventionDuringMessage_StaysAnnounced()
    {
        var (d, live) = LeagueDay(0, liveMode: 0, managers: 2);
        var board = new DrawnBoard(d, live);
        var shown = live.Session.Shown.ToList();
        Watch(d, live, () => { }, () => live.ReporterState.Busy && live.MessagesShown[^1].Event == ReporterEvent.Goal);
        var minute = live.DisplayMinute;
        var before = Enumerable.Range(0, 2).Select(board.Score).ToList();
        var scorer = shown.FindIndex(m => m.Home.Index == live.MessagesShown[^1].HomeClub);
        d.Click(LiveMatchScreen.CrestX(ManagedSide(shown[scorer])) + 5, LiveMatchScreen.RowStep * scorer + 20);
        Assert.NotSame(live, d.Host.Current);
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(before, Enumerable.Range(0, 2).Select(board.Score));
        while (live.DisplayMinute == minute)
            d.Frame();
        Assert.NotEqual(before[scorer], board.Score(scorer));
        Assert.Equal(shown.Select(m => (m.Report.HomeGoals, m.Report.AwayGoals)), Enumerable.Range(0, 2).Select(board.Score));
    }

    /// <summary>Verlängerung im Pokal: Auch das entscheidende Tor steht erst nach seiner Meldung im Kopf.</summary>
    [GameDataFact]
    public void Score_Overtime_ChangesAfterItsMessage()
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var d = FlowTests.CreateDriver();
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
            var game = Core.NewGame.Create(d.Host.Assets.Database, setup, seed);
            game.Options.MatchSpeed = 60;
            game.Options.LiveMode = 0;
            game.Options.ShowDebCup = false; // keine Seiten
            d.Host.Start(game);
            d.Host.Show(new MainMenuScreen(d.Host));
            d.Frame();
            for (var guard = 0; d.Host.Current is not LiveMatchScreen { Session.Day: { } day } || day.Matches[0].Competition != MatchCompetition.DebCup; guard++)
            {
                Assert.True(guard < 20_000);
                if (d.Host.Current is MainMenuScreen)
                    d.NextDay();
                else if (d.Host.Current is LiveMatchScreen)
                    d.Press(Key.Escape);
                else
                    d.Frame();
            }
            var live = (LiveMatchScreen)d.Host.Current;
            var board = new DrawnBoard(d, live);
            var match = Assert.Single(live.Session.Shown);
            (int Home, int Away)? tie = null;
            var during = false;
            Watch(d, live, () =>
            {
                if (live.Session.Day is { Minute: >= 50 and < 60 })
                    match.Report.AwayGoals = match.Report.HomeGoals; // Aufbau: Gleichstand vor Minute 60
                if (live.DisplayMinute < 61 || live.ShootoutScore is not null)
                    return;
                tie ??= board.Score(0);
                if (live.ReporterState.Busy && live.MessagesShown[^1] is { Event: ReporterEvent.Goal, Minute: > 60 })
                {
                    during = true;
                    Assert.Equal(tie, board.Score(0));
                }
                else if (during && live.DisplayMinute == live.Session.Day?.Minute && live.ClockMinute == live.DisplayMinute)
                    Assert.Equal(tie!.Value.Home + tie.Value.Away + 1, board.Score(0).Home + board.Score(0).Away);
            });
            if (!during)
                continue;
            AssertFinalScore(live, d);
            return;
        }
        Assert.Fail("keine Verlängerung mit Tor");
    }

    /// <summary>Die ganze Reihe aus einem Bild.</summary>
    private static string RowPixels(Surface s, int row)
    {
        var area = new Rect(3, LiveMatchScreen.RowY(row) - 3, LiveMatchScreen.RowSource.W, LiveMatchScreen.RowSource.H);
        return string.Concat(Enumerable.Range(area.Y, area.H).Select(y => Convert.ToHexString(s.Pixels.AsSpan(y * Surface.Width + area.X, area.W))));
    }

    /// <summary>Die Reihe, wie sie mit diesen Werten aussehen muss.</summary>
    private static string ExpectedRow(ScreenDriver d, LiveMatchScreen live, int row, LiveBoard board)
    {
        var s = new Surface();
        LiveMatchScreen.DrawBuild(s, d.Host.Assets, d.Game, live.Session.Shown, lamp: false);
        LiveMatchScreen.DrawBoard(s, d.Host.Assets, board, row);
        return RowPixels(s, row);
    }

    /// <summary>
    /// Chance, die der Reporter verschweigt, gesehen während der nächsten Meldung derselben Minute. [ORIGINAL] Mit ein bis drei Eingesetzten und leerem Platz des
    /// Schützen entfällt nur die Meldung (Datei 0x540F7), Tafel und Uhr folgen (Datei 0x541CB). Ohne Eingesetzte kehrt 0x53C57 vor beidem zurück (Datei
    /// 0x53D87). Nachbildung <c>live/tafel.py</c>, Abschnitt 1.
    /// </summary>
    [GameDataTheory]
    [InlineData(3, true)]
    [InlineData(0, false)]
    public void SilentChance_DrawsBoardOnlyWithDressedPlayers(int dressed, bool drawn)
    {
        var checks = 0;
        for (var seed = 5; seed <= 8 && checks < 3; seed++)
        {
            var (d, live) = LeagueDay(60, liveMode: 0, seed: seed);
            var board = new DrawnBoard(d, live);
            var match = live.Session.Shown[0];
            var own = ManagedSide(match);
            var (team, opponent) = own == 0 ? (match.HomeTeam!, match.AwayTeam!) : (match.AwayTeam!, match.HomeTeam!);
            var players = team.PenaltyPlayers!.Players;
            (team.Scorers!.Slot, team.Scorers.AssistSlot) = (29, 14); // leerer Kaderplatz
            var (before, minute) = (board.Chances(0, own), 0);
            Watch(d, live, () =>
            {
                for (var k = 0; k < players.Count; k++)
                    players[k].Dressed = dressed > 0 && (k is 3 or 12 or 13);
                opponent.GoaliePulled = true; // sonst hat ein so schwacher Verein keine Chance
                if (live.DisplayMinute != minute)
                    (before, minute) = (board.Chances(0, own), live.DisplayMinute);
                if (!live.ReporterState.Busy || live.MessagesShown.Count(m => m.Minute == minute) != 1)
                    return; // nur die erste Meldung der Minute
                var chances = match.Row!.ChanceList.Where(c => c.Minute == minute).ToList();
                var first = live.MessagesShown[^1].Event is ReporterEvent.Goal or ReporterEvent.ChanceMissed ? chances.FindIndex(c => !c.Silent) : chances.Count;
                if (first <= 0 || live.MessagesShown[^1].Event == ReporterEvent.Injury)
                    return;
                Assert.All(chances.Take(first), c => Assert.Equal((own, true), (c.Side, c.Silent)));
                var periodStart = minute == 1 || LivePages.IsPeriodEnd(minute - 1); // Uhr schon weiter (Datei 0x37C56)
                Assert.Equal(drawn || periodStart ? minute : minute - 1, live.ClockMinute);
                Assert.Equal(drawn, before != board.Chances(0, own));
                checks++;
            }, () => live.DisplayMinute > 55);
        }
        Assert.True(checks > 0, "keine Meldung nach einer verschwiegenen Chance");
    }

    /// <summary>
    /// Aufbau nach einer Torszene der zweiten Paarung: Die erste steht schon so da wie am Ende der Minute (Strafen, Energie, Balken), denn das Original
    /// rechnet die Paarungen nacheinander. Umgekehrt ist die zweite bei einer Szene der ersten noch unverändert.
    /// </summary>
    [GameDataFact]
    public void Rebuild_AfterGoalScene_ShowsOnlyComputedPairings()
    {
        var (d, live) = LeagueDay(50, liveMode: 1, managers: 2);
        var shown = live.Session.Shown.ToList();
        string[] Read() => [RowPixels(d.Surface, 0), RowPixels(d.Surface, 1)];
        var (minute, scenes) = (0, 0);
        var start = Read();
        string? first = null;
        var (computed, untouched) = (0, 0);
        Watch(d, live, () =>
        {
            if (live.DisplayMinute != minute)
            {
                var now = Read();
                if (first is not null && !LivePages.IsPeriodEnd(minute)) // am Drittelanfang steht schon die erholte Energie
                {
                    Assert.Equal(now[0], first);
                    computed += first != start[0] ? 1 : 0;
                }
                (minute, start, first) = (live.DisplayMinute, now, null);
            }
            if (live.ScenesShown.Count == scenes)
                return;
            scenes = live.ScenesShown.Count;
            if (live.ScenesShown[^1].Header.HomeName == shown[1].Home.Name)
                first = RowPixels(d.Surface, 0);
            else
            {
                Assert.Equal(start[1], RowPixels(d.Surface, 1));
                untouched++;
            }
        });
        Assert.True(computed > 0 && untouched > 0, $"{computed} gerechnet, {untouched} unverändert");
    }

    /// <summary>
    /// Aufstellung nach einer Verletzung in der zweiten Paarung: Der Aufbau danach (Datei 0x543E6) zeigt alle Reihen mit dem Stand, den der Spielkern am Halt hat,
    /// also die erste schon mit der laufenden Minute.
    /// </summary>
    [GameDataFact]
    public void Rebuild_AfterInjuryLineup_ShowsAllPairingsAtHalt()
    {
        for (var seed = 1; seed <= 40; seed++)
        {
            var (d, live) = LeagueDay(LiveClock.FastSpeed, liveMode: 0, managers: 2, seed);
            var shown = live.Session.Shown.ToList();
            var (before, done) = ("", false);
            Watch(d, live, () =>
            {
                if (live.Session.Run.Injury is { } injury && live.Interventions > 0 && ReferenceEquals(injury.Match, shown[1]))
                {
                    var current = ExpectedRow(d, live, 0, LiveBoard.Of(shown[0]));
                    if (before == current)
                        return; // in dieser Minute hat sich die erste Reihe nicht geändert
                    Assert.Equal(current, RowPixels(d.Surface, 0));
                    Assert.Equal(ExpectedRow(d, live, 1, LiveBoard.Of(shown[1])), RowPixels(d.Surface, 1));
                    done = true;
                }
                before = RowPixels(d.Surface, 0);
            }, () => done);
            if (done)
                return;
        }
        Assert.Fail("keine Verletzung in der zweiten Paarung");
    }

    /// <summary>
    /// Dauer-Eisfeld mit dem Zwischenbild des Desktop-Spiels: [ORIGINAL] Nach jeder Szene kehrt der Abspieler in Modus 2 ohne 0x0C5CE zurück (Datei
    /// 0x56E37–0x56E3F). Das letzte Bild der Szene bleibt stehen, nur der Stand in der Kopfzeile wechselt. Vorher lag das Zwischenbild 150 ms darüber. Der Wechsel
    /// auf das Eis, der Anfang jeder Szene (Datei 0x56BDB, 0x56CD2) und der Wechsel am Spielende behalten es.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void PermanentRink_StaysVisibleAfterScene(bool pageFlip)
    {
        var (d, live) = LeagueDay(40, liveMode: 2);
        var transition = ScreenTransition.ForDesktop();
        var now = TimeSpan.Zero;
        transition.Observe(new TitleScreen(d.Host), now);
        transition.Observe(d.Host, now);
        Assert.True(transition.IsActive(now)); // erster Wechsel auf das Eis
        transition.PageFlip = pageFlip;
        var header = GoalSceneGraphics.HeaderTop;
        var (last, picture) = (d.Host.Current!, d.Surface.Pixels.ToArray());
        var (scenes, goals) = (0, 0);
        for (var frames = 0; d.Host.Current is LiveMatchScreen or GoalSceneScreen; frames++)
        {
            Assert.True(frames < FrameLimit);
            d.Frame();
            now += TimeSpan.FromSeconds(1 / 60.0);
            transition.Observe(d.Host, now);
            var visible = !transition.Draw(d.Surface, d.Host.Assets, now);
            if (last is GoalSceneScreen scene && d.Host.Current == live)
            {
                Assert.True(visible, $"Zwischenbild nach Szene {scenes + 1}");
                var changed = Enumerable.Range(0, picture.Length).Where(i => picture[i] != d.Surface.Pixels[i]).ToList();
                Assert.All(changed, i => Assert.True(i / Surface.Width >= header));
                Assert.Equal(scene.Request.Goal, changed.Count > 0);
                scenes++;
                goals += scene.Request.Goal ? 1 : 0;
            }
            else if (!ReferenceEquals(last, d.Host.Current))
                Assert.False(visible, $"kein Zwischenbild: {last.GetType().Name} → {d.Host.Current!.GetType().Name}");
            (last, picture) = (d.Host.Current!, d.Surface.Pixels.ToArray());
        }
        Assert.True(live.Done && scenes > goals && goals > 0, $"{scenes} Szenen, {goals} Tore");
    }

    /// <summary>Darstellung 1: [ORIGINAL] Nach der Szene baut das Original den Live-Bildschirm hinter dem Zwischenbild neu auf (Datei 0x56E8D, 0x56EC4).</summary>
    [GameDataFact]
    public void SingleScenes_KeepTransition()
    {
        var (d, live) = LeagueDay(50, liveMode: 1);
        var transition = ScreenTransition.ForDesktop();
        var (now, last, scenes) = (TimeSpan.Zero, d.Host.Current!, 0);
        transition.Observe(d.Host, now);
        for (var frames = 0; scenes < 5; frames++)
        {
            Assert.True(frames < FrameLimit && !live.Done);
            if (d.Host.Current == live || d.Host.Current is GoalSceneScreen)
                d.Frame();
            else
                d.Press(Key.Escape);
            now += TimeSpan.FromSeconds(1 / 60.0);
            transition.Observe(d.Host, now);
            if (!ReferenceEquals(last, d.Host.Current))
                Assert.True(transition.IsActive(now));
            scenes += last is GoalSceneScreen && d.Host.Current == live ? 1 : 0;
            last = d.Host.Current!;
        }
    }

    /// <summary>
    /// Penaltyschießen mit Torszenen: [ORIGINAL] Auch mit Darstellung 1 baut es eigenes Eis auf (Datei 0x3937F) und spielt jeden Schuss in Modus 2, das Eis bleibt
    /// also nach jedem stehen. Die Szenen des Spiels davor, der Anfang jedes Schusses und die Wechsel auf die übrigen Bildschirme behalten das Zwischenbild.
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    public void ShootoutRink_StaysVisibleAfterEachShot(int liveMode)
    {
        for (var seed = 1; seed <= 40; seed++)
        {
            var (d, live, match) = DebCupDay(seed, liveMode);
            var transition = ScreenTransition.ForDesktop();
            var (now, last, tied) = (TimeSpan.Zero, d.Host.Current!, false);
            var (shots, scenes) = (0, 0);
            transition.Observe(d.Host, now);
            for (var frames = 0; !live.Done; frames++)
            {
                Assert.True(frames < FrameLimit);
                if (!tied && live.Session.Day!.Minute == 59 && live.DisplayMinute == 60)
                {
                    match.Report.AwayGoals = match.Report.HomeGoals; // Gleichstand vor der Rechnung der Minute 60
                    tied = true;
                }
                if (d.Host.Current is GoalSceneScreen || d.Host.Current == live && !live.WaitingForClick)
                    d.Frame();
                else if (d.Host.Current is LiveMatchScreen or LivePenaltyScreen)
                    d.Click(160, 120);
                else
                    d.RightClick(5, 5);
                now += TimeSpan.FromSeconds(1 / 60.0);
                transition.Observe(d.Host, now);
                if (!ReferenceEquals(last, d.Host.Current))
                {
                    var afterScene = last is GoalSceneScreen && d.Host.Current == live;
                    var stays = afterScene && live.Rink is not null;
                    Assert.True(transition.IsActive(now) != stays, $"{last.GetType().Name} → {d.Host.Current!.GetType().Name}, Eis: {live.Rink is not null}");
                    if (stays && live.ScenesShown[^1].Header.Minute == LiveMatchDay.LastMinute)
                        shots++;
                    else if (afterScene && !stays)
                        scenes++;
                }
                last = d.Host.Current!;
            }
            if (match.Report.ShootoutGoals is null)
                continue;
            Assert.True(shots >= 2, $"{shots} Schüsse");
            Assert.Equal(liveMode == 1, scenes > 0);
            return;
        }
        Assert.Fail("kein Penaltyschießen entstanden");
    }

    /// <summary>
    /// Gegentor in Unterzahl: Die Kopie der Tafel rechnet die Strafbank wie der Spielkern (<see cref="PenaltyBox"/>, [ORIGINAL] 0x35691 ohne Zwang), für alle
    /// Belegungen beider Plätze.
    /// </summary>
    [Fact]
    public void GoalAgainst_BoxAsInCore()
    {
        foreach (var state in Enumerable.Range(0, 256))
        {
            var box = new PenaltyBox { State = state, Skaters = 4 };
            if (box.Count > 0)
                box.Release(0, force: false);
            var team = new LiveBoardTeam((0, 0), (90, 90), 4, state, 60, 4);
            var board = new LiveBoard(1, 2, team, team, null).After(new ScoreboardChance(10, 0, Goal: true));
            Assert.Equal((2, 2), (board.HomeGoals, board.AwayGoals));
            Assert.Equal(team, board.Home);
            Assert.Equal((box.Skaters, box.State), (board.Away!.Skaters, board.Away.Box));
        }
    }

    /// <summary>Die Zähler nach einer Chance sind die der Reihe im Spielkern; nach Minute 60 zählt kein Drittel (Datei 0x53CCE).</summary>
    [Fact]
    public void Chance_CountsItsPeriod()
    {
        var empty = new LiveBoardRow([(0, 0), (0, 0), (0, 0)], [(0, 0), (0, 0), (0, 0)], (0, 0));
        var board = new LiveBoard(0, 0, null, null, empty);
        var missed = board.After(new ScoreboardChance(21, 1, Goal: false));
        Assert.Equal([(0, 0), (0, 1), (0, 0)], missed.Row!.Chances);
        Assert.Equal(empty.Goals, missed.Row.Goals);
        Assert.Equal((0, 0), (missed.HomeGoals, missed.AwayGoals));
        Assert.Equal([(0, 0), (0, 0), (1, 0)], board.After(new ScoreboardChance(60, 0, Goal: true)).Row!.Goals);
        var overtime = board.After(new ScoreboardChance(61, 0, Goal: true));
        Assert.Equal((1, empty), (overtime.HomeGoals, overtime.Row));
    }
}
