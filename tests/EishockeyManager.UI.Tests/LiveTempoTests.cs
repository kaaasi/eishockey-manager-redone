using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Dauer einer live gezeigten Spielminute auf allen Stufen der Spielgeschwindigkeit gegen die Messung am Original (DOSBox Staging, 3000 Zyklen
/// je ms, <c>docs/analyse/live-spieltag.md</c> §13): Pause der Minutenschleife plus <see cref="LiveComputeTime"/>. Gezählt werden Bilder zu 1/60 s, niemand wartet.
/// </summary>
public sealed class LiveTempoTests
{
    /// <summary>Erlaubte Abweichung vom Median des Originals, etwa ein BIOS-Tick (55 ms).</summary>
    private const double Tolerance = 0.06;

    /// <summary>[ORIGINAL] Median einer Minute ohne Ereignis in Sekunden je Stufe, ohne und mit Zwinkern (ab 70 zwinkert der Reporter nicht).</summary>
    public static TheoryData<int, double, double?> Measured => new()
    {
        { 0, 1.00, 0.80 }, { 10, 0.91, 0.71 }, { 20, 0.78, 0.59 }, { 30, 0.73, 0.55 }, { 40, 0.65, 0.44 }, { 50, 0.54, 0.35 }, { 60, 0.48, 0.30 },
        { 70, 0.22, null },
    };

    private static (ScreenDriver Driver, LiveMatchScreen Live) FirstLeagueDay(int speed, int liveMode = 0)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
        var game = Core.NewGame.Create(d.Host.Assets.Database, setup, 5);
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
                return (d, screen);
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein Live-Ligaspieltag");
    }

    /// <summary>Bilder je Minute ohne und mit Zwinkern, solange der Live-Bildschirm läuft; Minuten mit Meldung sind ausgenommen.</summary>
    private static (List<int> Plain, List<int> Wink) QuietMinutes(ScreenDriver d, LiveMatchScreen live, int from, int to)
    {
        var (plain, winks) = (new List<int>(), new List<int>());
        while (live.DisplayMinute < from)
            d.Frame();
        for (var minute = from; minute <= to; minute++)
        {
            Assert.Equal(minute, live.DisplayMinute); // keine Minute übersprungen
            var (count, notice, wink) = (0, false, false);
            do
            {
                count++;
                notice |= live.GoalNotice.Current is not null;
                wink |= live.ReporterState.EyesClosed;
                d.Frame();
            }
            while (live.DisplayMinute == minute);
            if (!notice && live.MessagesShown.All(m => m.Minute != minute))
                (wink ? winks : plain).Add(count);
        }
        return (plain, winks);
    }

    private static double MedianSeconds(List<int> frames)
    {
        Assert.NotEmpty(frames);
        frames.Sort();
        return frames[frames.Count / 2] / (double)ShortMessage.FramesPerSecond;
    }

    /// <summary>Ohne Originaldateien: Zwinkern, Pause, Rechenzeit und das Bild am Minutenende. Vorher fehlten rund 0,2 s je Minute.</summary>
    [Theory]
    [MemberData(nameof(Measured))]
    public void PausePlusComputeTime_MatchesOriginal(int speed, double plain, double? wink)
    {
        var options = new GameOptions { MatchSpeed = speed };
        var clock = new LiveClock(options, new LRandom(1_000_000));
        var minutes = Enumerable.Range(0, 50).Select(_ => clock.Minute(display: true)).ToList();
        double Seconds(LiveMinute m) => ((m.Wink ? new LiveReporter(options, new LRandom()).Wink().Count() : 0) + LiveReporter.PauseFrames(m.PauseUnits)
            + LiveComputeTime.Frames + 1) / (double)ShortMessage.FramesPerSecond;
        Assert.InRange(Seconds(minutes.First(m => !m.Wink)), plain - Tolerance, plain + Tolerance);
        if (wink is { } expected)
            Assert.InRange(Seconds(minutes.First(m => m.Wink)), expected - Tolerance, expected + Tolerance);
        else
            Assert.DoesNotContain(minutes, m => m.Wink);
    }

    /// <summary>Am laufenden Spieltag, Minuten 2 bis 19. Vorher 0,83 s auf Stufe 0 und 0,02 s auf Stufe 70.</summary>
    [GameDataTheory]
    [MemberData(nameof(Measured))]
    public void MinuteWithoutEvent_LastsAsInOriginal(int speed, double plain, double? wink)
    {
        var (d, live) = FirstLeagueDay(speed);
        var minutes = QuietMinutes(d, live, 2, 19);
        Assert.InRange(MedianSeconds(minutes.Plain), plain - Tolerance, plain + Tolerance);
        if (wink is { } expected)
            Assert.InRange(MedianSeconds(minutes.Wink), expected - Tolerance, expected + Tolerance);
        else
            Assert.Empty(minutes.Wink);
    }

    /// <summary>Lampe „Schnelldurchlauf“: an wie Stufe 70, aus wieder die eingestellte Stufe.</summary>
    [GameDataFact]
    public void FastLamp_LastsAsFullSpeed()
    {
        var (d, live) = FirstLeagueDay(0);
        while (live.DisplayMinute < 2 || live.ReporterState.Busy || live.GoalNotice.Current is not null)
            d.Frame();
        d.Click(LiveMatchScreen.FastLamp.X + 2, LiveMatchScreen.FastLamp.Y + 2);
        Assert.True(live.Clock.Lamp);
        Assert.InRange(MedianSeconds(QuietMinutes(d, live, live.DisplayMinute + 1, 12).Plain), 0.23 - Tolerance, 0.23 + Tolerance);
        d.Click(LiveMatchScreen.FastLamp.X + 2, LiveMatchScreen.FastLamp.Y + 2);
        Assert.False(live.Clock.Lamp);
        Assert.InRange(MedianSeconds(QuietMinutes(d, live, 14, 19).Plain), 1.00 - Tolerance, 1.00 + Tolerance);
    }

    /// <summary>
    /// Dauer-Eisfeld: Auch dort steht die Minutenzeile so lange wie die Rechenzeit, auch nach einer Leertaste, die dort nichts bewirkt. Vorher ein
    /// Bild.
    /// </summary>
    [GameDataFact]
    public void PermanentRink_MinuteIsReadable()
    {
        var (d, live) = FirstLeagueDay(70, liveMode: 2);
        Assert.True(live.PermanentRink);
        d.Press(Key.Space);
        var minutes = new int[20];
        while (live.DisplayMinute < 20)
        {
            if (d.Host.Current is LiveMatchScreen)
                minutes[live.DisplayMinute]++;
            d.Frame();
        }
        Assert.All(minutes[2..], frames => Assert.True(frames / (double)ShortMessage.FramesPerSecond >= 0.22 - Tolerance));
    }

    /// <summary>Leertaste in der Rechenzeit: Die Optionen stehen sofort, genau diese Minute fällt aus, und die Taste wirkt einmal.</summary>
    [GameDataFact]
    public void SpaceDuringComputeTime_OpensOptionsAtOnce()
    {
        var (d, live) = FirstLeagueDay(70);
        while (live.DisplayMinute < 5)
            d.Frame();
        d.Frame();
        d.Press(Key.Space);
        Assert.IsType<GameOptionsScreen>(d.Host.Current);
        d.RightClick(160, 120);
        Assert.Same(live, d.Host.Current);
        while (live.DisplayMinute < 9)
            d.Frame();
        Assert.Equal([5], live.SkippedMinutes);
    }

    /// <summary>
    /// Klicks in der Rechenzeit wirken im selben Bild und einmal: Lampe, Einsatz und Kopf oder Logo; nach der Rückkehr läuft dieselbe Minute weiter.
    /// </summary>
    [GameDataFact]
    public void ClicksDuringComputeTime_ActAtOnce()
    {
        var (d, live) = FirstLeagueDay(70);
        while (live.DisplayMinute < 5)
            d.Frame();
        d.Frame();
        d.Click(LiveMatchScreen.FastLamp.X + 2, LiveMatchScreen.FastLamp.Y + 2);
        Assert.True(live.Clock.Lamp);
        var match = live.Session.Shown[0];
        var side = match.HomeTeam is { Managed: true } ? 0 : 1;
        var team = (side == 0 ? match.HomeTeam : match.AwayTeam)!;
        d.Click(LiveMatchScreen.BoardX(side) + 39 + 24, 24);
        Assert.Equal(LiveMatchScreen.ClickResult.Effort, live.LastClick);
        Assert.True(team.Effort > 90);
        Assert.Equal(5, live.DisplayMinute);
        d.Click(LiveMatchScreen.CrestX(side) + 5, 20);
        Assert.NotSame(live, d.Host.Current);
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(5, live.DisplayMinute);
        while (live.DisplayMinute < 7)
            d.Frame();
        Assert.Equal(1, live.Interventions);
        Assert.Empty(live.SkippedMinutes);
    }

    /// <summary>
    /// [ORIGINAL] Spieluhr (<c>live/tempo.py</c>, Abschnitt 1): In Pause und Rechnung der Minute n steht n − 1, die erste Minute eines Drittels steht
    /// sofort. Minute 20 und 40 stehen auf jeder Stufe nur rund 0,3 s. Vorher die volle Pause, 0,85 s auf Stufe 0. Keine Minute fehlt.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(40)]
    [InlineData(70)]
    public void Clock_LastMinuteOfPeriodIsShort_NoneMissing(int speed)
    {
        var (d, live) = FirstLeagueDay(speed);
        var drawn = new DrawnClock(d);
        var shown = new SortedDictionary<int, int>();
        var order = new List<int>();
        var events = new HashSet<int>();
        while (live.DisplayMinute < 42)
        {
            if (d.Host.Current == live)
            {
                var clock = drawn.Minute(live);
                shown[clock] = shown.GetValueOrDefault(clock) + 1;
                if (order.Count == 0 || order[^1] != clock)
                    order.Add(clock);
                Assert.InRange(live.DisplayMinute - clock, 0, 1);
                if (live.ReporterState.Busy || live.GoalNotice.Current is not null)
                    events.Add(clock); // eine zweite Meldung derselben Minute verlängert sie auch im Original
                d.Frame();
            }
            else
                d.Press(Key.Enter); // Seite nach dem Drittel
        }
        Assert.Equal(Enumerable.Range(0, order.Count), order);
        var quiet = new[] { 20, 40 }.Where(m => !events.Contains(m)).ToList();
        Assert.NotEmpty(quiet);
        foreach (var minute in quiet)
            Assert.InRange(shown[minute] / (double)ShortMessage.FramesPerSecond, 0.3 - Tolerance, 0.3 + Tolerance);
        Assert.All(shown.Where(m => m.Key > 0), m => Assert.True(m.Value >= 0.22 * 60 - 1, $"Minute {m.Key}"));
    }

    /// <summary>
    /// [ORIGINAL] Nach einer einzelnen Torszene (Darstellung 1) baut der Abspieler den Live-Bildschirm neu auf (Datei 0x56EB4): Schon das erste Bild
    /// danach und die ganze Meldung des Reporters zeigen die laufende Minute. Vorher stand dort noch die vorige.
    /// </summary>
    [GameDataFact]
    public void Clock_AfterGoalScene_ShowsRunningMinute()
    {
        var (d, live) = FirstLeagueDay(0, liveMode: 1);
        var drawn = new DrawnClock(d);
        var (minute, returns, wasScene) = (0, 0, false);
        for (var frames = 0; returns < 6; frames++)
        {
            Assert.True(frames < 60_000 && !live.Done, "zu wenige Torszenen");
            if (d.Host.Current is GoalSceneScreen)
                (minute, wasScene) = (live.DisplayMinute, true);
            else if (d.Host.Current == live && live.DisplayMinute == minute)
            {
                Assert.Equal(minute, drawn.Minute(live));
                if (wasScene && minute is not (1 or 21 or 41)) // dort steht die Minute ohnehin sofort
                    returns++;
                wasScene = false;
            }
            if (d.Host.Current == live || d.Host.Current is GoalSceneScreen)
                d.Frame();
            else
                d.Press(Key.Enter); // Seite nach dem Drittel
        }
    }

    /// <summary>[ORIGINAL] Neuaufbau nach den Optionen der Leertaste (Datei 0x53BC0): Schon das erste Bild danach zeigt die laufende Minute.</summary>
    [GameDataFact]
    public void Clock_AfterOptions_ShowsRunningMinute()
    {
        var (d, live) = FirstLeagueDay(0);
        var drawn = new DrawnClock(d);
        while (live.DisplayMinute < 5)
            d.Frame();
        Assert.Equal(4, drawn.Minute(live));
        d.Press(Key.Space);
        for (var frames = 0; d.Host.Current == live; frames++)
        {
            Assert.True(frames < 200);
            d.Frame();
        }
        Assert.IsType<GameOptionsScreen>(d.Host.Current);
        d.RightClick(160, 120);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(5, drawn.Minute(live));
    }

    /// <summary>[ORIGINAL] Neuaufbau nach Aufstellung oder Taktik (Datei 0x543E6): Schon das erste Bild danach zeigt die laufende Minute.</summary>
    [GameDataFact]
    public void Clock_AfterIntervention_ShowsRunningMinute()
    {
        var (d, live) = FirstLeagueDay(0);
        var drawn = new DrawnClock(d);
        while (live.DisplayMinute < 5)
            d.Frame();
        Assert.Equal(4, drawn.Minute(live));
        d.Click(LiveMatchScreen.CrestX(live.Session.Shown[0].HomeTeam is { Managed: true } ? 0 : 1) + 5, 20);
        Assert.NotSame(live, d.Host.Current);
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(5, live.DisplayMinute);
        Assert.Equal(5, drawn.Minute(live));
    }

    /// <summary>
    /// [ORIGINAL] Jede Chance zeichnet die Uhr nach ihrer Meldung (Datei 0x541CB): In der ersten Meldung einer Minute steht noch die vorige, in
    /// einer weiteren nach einer Chance die laufende.
    /// </summary>
    [GameDataFact]
    public void Clock_AfterChance_ShowsRunningMinute()
    {
        var (d, live) = FirstLeagueDay(0);
        var drawn = new DrawnClock(d);
        var (during, after) = (new HashSet<int>(), new HashSet<int>());
        for (var frames = 0; !live.Done; frames++)
        {
            Assert.True(frames < 60_000);
            if (d.Host.Current != live)
            {
                d.Press(Key.Enter); // Seite nach dem Drittel
                continue;
            }
            var minute = live.DisplayMinute;
            var messages = live.MessagesShown.Where(m => m.Minute == minute).ToList();
            if (live.WaitingForClick)
                d.Click(160, 120);
            else
            {
                if (live.ReporterState.Busy && minute is not (1 or 21 or 41) && messages.Count > 0)
                {
                    var chanceBefore = messages.SkipLast(1).Any(m => m.Event is ReporterEvent.Goal or ReporterEvent.ChanceMissed);
                    if (chanceBefore || messages.Count == 1)
                    {
                        Assert.Equal(chanceBefore ? minute : minute - 1, drawn.Minute(live));
                        (chanceBefore ? after : during).Add(minute);
                    }
                }
                d.Frame();
            }
        }
        Assert.NotEmpty(during);
        Assert.NotEmpty(after);
    }

    /// <summary>Liest die Minute der Spieluhr aus dem gezeichneten Bild, nicht aus <see cref="LiveMatchScreen.ClockMinute"/>.</summary>
    private sealed class DrawnClock(ScreenDriver driver)
    {
        private readonly Dictionary<string, int> _minutes = [];

        public int Minute(LiveMatchScreen live)
        {
            if (_minutes.Count == 0)
            {
                var assets = driver.Host.Assets;
                for (var minute = 0; minute <= LiveMatchDay.LastMinute; minute++)
                {
                    var surface = new Surface();
                    LiveMatchScreen.DrawBuild(surface, assets, driver.Game, live.Session.Shown, lamp: false);
                    LiveWidgets.Clock(surface, assets, 0, minute);
                    _minutes.Add(Box(surface), minute); // wirft, wenn zwei Minuten gleich aussehen
                }
            }
            return _minutes.TryGetValue(Box(driver.Surface), out var found) ? found : throw new InvalidOperationException("keine Uhr im Bild");
        }

        private static string Box(Surface s)
        {
            var ((x, y), source) = (LiveMatchScreen.ClockBox, LiveMatchScreen.ClockBoxSource);
            return string.Concat(Enumerable.Range(y, source.H).Select(row =>
                Convert.ToHexString(s.Pixels.AsSpan(row * Surface.Width + x, source.W))));
        }
    }

    /// <summary>
    /// Ein ganzes Spiel auf Stufe 70: im Original 16,0 s, im Mittel also 0,27 s je Minute. Vorher rund 1 s.
    /// </summary>
    [GameDataFact]
    public void WholeGameAtFullSpeed_LastsAboutAsInOriginal()
    {
        var (d, live) = FirstLeagueDay(70);
        var frames = 0;
        for (; !live.Done; frames++)
        {
            Assert.True(frames < 3000);
            if (d.Host.Current != live || live.GoalNotice.Current is not null)
                frames--;
            if (d.Host.Current == live)
                d.Frame();
            else
                d.Press(Key.Enter);
        }
        Assert.InRange(frames / (double)ShortMessage.FramesPerSecond, 14, 16);
    }
}
