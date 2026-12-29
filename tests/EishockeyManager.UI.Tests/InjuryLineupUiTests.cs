using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// [ORIGINAL] Verletzt sich ein Spieler eines Managers bei Live-Anzeige, meldet es der Reporter, und die Aufstellung öffnet sich von selbst
/// (Datei 0x5411E–0x54192 → 0x5434C, Modus 1); danach rechnet die Minute mit ihr weiter.
/// </summary>
public sealed class InjuryLineupUiTests
{
    /// <summary>Zwei Manager, bis zu einem Live-Ligaspieltag, dessen erste Paarung genau einen Managerverein hat, Minute 1 gerechnet.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live) StartDay(int speed)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var club in new[] { 2, 5 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", Head = 0, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        game.Options.MatchSpeed = speed;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 20000; guard++)
        {
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen { Session.Day: { } day } live
                     && day.Matches[0] is { Row: not null } first && first.HomeTeam!.Managed != first.AwayTeam!.Managed)
            {
                while (day.Minute < 1)
                    d.Frame();
                return (d, live);
            }
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein passender Live-Ligaspieltag");
    }

    private static LiveTeam Managed(LiveMatch match) => match.HomeTeam!.Managed ? match.HomeTeam : match.AwayTeam!;

    /// <summary>Stellt nur den rand-Strom: Die nächste Minute beginnt mit einer Verletzung in der ersten Paarung.</summary>
    private static void ForceInjury(LiveMatchScreen live, GameState game, bool goalie)
    {
        var team = Managed(live.Session.Day!.Matches[0]);
        var limit = 20 * Math.Clamp(60 - team.ManagerValue, 0, 40) + 200 * team.PenaltyPlayers!.Difficulty + 200;
        for (var seed = 0; seed < 2_000_000; seed++)
        {
            var random = OriginalRandom.FromSeed(seed);
            var state = random.Capture();
            if (OriginalMatch.Rnd(random, 0, limit) != 0 || OriginalMinutes.PenalizedPlayer(team, random) is not { } player || player.Goalie != goalie)
                continue;
            game.OriginalRandom.Restore(state with { LRandom = game.OriginalRandom.LRandom.State });
            return;
        }
        throw new InvalidOperationException("Kein Zufallszustand mit Verletzung gefunden.");
    }

    private static LineupScreen RunToLineup(ScreenDriver d, LiveMatchScreen live)
    {
        for (var i = 0; !live.Session.Run.Intervening; i++)
        {
            Assert.True(i < 5000, "Die Aufstellung öffnet sich nicht.");
            d.Frame();
        }
        return Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
    }

    /// <summary>
    /// Zwei Verletzungen in einem Spiel im Schnelldurchlauf (Geschwindigkeit 70: [ORIGINAL] Datei 0x5416D fragt sie nicht ab): Die
    /// Aufstellung öffnet sich jedes Mal. Ohne Änderung verlassen, ist der Spielstand am Ende des Tags bytegleich mit dem Zwilling, dessen
    /// Minuten ohne Halt laufen; kein Hänger.
    /// </summary>
    [GameDataFact]
    public void Verletzung_OeffnetAufstellung_OhneAenderungGleichesErgebnis()
    {
        var (d, live) = StartDay(LiveClock.FastSpeed);
        var (twin, twinLive) = StartDay(LiveClock.FastSpeed);
        var forced = 0;
        while (live.Session.Day is { Running: true } day && day.Minute < 60)
        {
            if (forced == 0 && Managed(day.Matches[0]).DefenseLine == 0 || forced == 1 && day.Minute == 45)
            {
                ForceInjury(live, d.Host.View.Game, goalie: forced == 0);
                ForceInjury(twinLive, twin.Host.View.Game, goalie: forced == 0);
                forced++;
            }
            Assert.True(twinLive.Session.Step());
            var minute = day.Minute;
            for (var guard = 0; live.Session.Day is { } running && running.Minute == minute || live.Session.Run.Injury is not null; guard++)
            {
                Assert.True(guard < 5000, "Hänger");
                if (live.Session.Run.Intervening)
                {
                    Assert.True(Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host)).InMatch);
                    d.RightClick(5, 5);
                    Assert.Same(live, d.Host.Current);
                }
                else
                    d.Frame();
            }
        }
        Assert.Equal(2, forced);
        Assert.True(live.InjuryLineups >= 2);
        Assert.Equal(live.InjuryLineups, live.Interventions);
        foreach (var driver in new[] { d, twin })
            for (var guard = 0; driver.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 5000, "Hänger");
                driver.Press(Key.Enter);
            }
        Assert.Equal(SaveGame.Save(twin.Host.View.Game), SaveGame.Save(d.Host.View.Game));
    }

    /// <summary>
    /// Mit Meldungen (Geschwindigkeit 60): erst „Verletzt:“ im Reporterkasten, dann die Aufstellung; die Meldung kommt nicht doppelt. Der
    /// Platz des verletzten Torhüters ist leer ([ORIGINAL] Datei 0x403FA–0x4041F), der Ersatz spielt noch in derselben Minute.
    /// </summary>
    [GameDataFact]
    public void Torhueter_MeldungDannAufstellung_ErsatzSpieltWeiter()
    {
        var (d, live) = StartDay(speed: 60);
        var day = live.Session.Day!;
        for (var guard = 0; Managed(day.Matches[0]).DefenseLine != 0 || live.ReporterState.Busy; guard++)
        {
            Assert.True(guard < 50000);
            d.Frame();
        }
        ForceInjury(live, d.Host.View.Game, goalie: true);
        var screen = RunToLineup(d, live);
        var injury = live.Session.Run.Injury!;
        var minute = day.Minute;
        Assert.Equal(PlayerRole.Goalkeeper, injury.Player.Role);
        Assert.Equal((minute, injury.Match.Home.Index, ReporterEvent.Injury), live.MessagesShown[^1]);
        Assert.Equal(injury.Club.Index, d.Host.View.Game.ActiveManager.ClubIndex);

        var club = injury.Club;
        Assert.Null(screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        d.Click(LineupScreen.GoalieBox.X + 5, LineupScreen.GoalieBox.Y + 5);
        Assert.Equal(Lineup.GoalkeeperLine, screen.SelectedLine);
        var row = TeamUi.Rows(club).ToList().FindIndex(p => p.Role == PlayerRole.Goalkeeper && p.Available && club.IsDressed(p));
        var substitute = TeamUi.Rows(club)[row];
        d.Click(60, Enumerable.Range(0, 240).First(y => LineupScreen.RowAt(y) == row) + 3);
        Assert.Empty(screen.MessageLines);
        Assert.Same(substitute, club.Lineup.Goalkeeper);
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.True(injury.Team.Squad!.Players.Single(p => p.Player == substitute) is { Dressed: true, Position: 1 });
        Assert.Equal(minute, day.Minute);

        for (var guard = 0; day.Minute < minute + 2; guard++)
        {
            Assert.True(guard < 50000, "Hänger");
            if (live.Session.Run.Intervening)
                d.RightClick(5, 5);
            else
                d.Frame();
        }
        Assert.Single(live.MessagesShown, m => m.Minute == minute && m.Event == ReporterEvent.Injury);
        Assert.Equal(1, live.InjuryLineups);
    }

    /// <summary>
    /// Enter, während der Reporter die Verletzung noch meldet: Der Rest der Minute und des Tages läuft ohne Anzeige und ohne Aufstellung
    /// durch, der Bildschirm wirft nicht.
    /// </summary>
    [GameDataFact]
    public void Enter_InUnterbrochenerMinute_SpultVor()
    {
        var (d, live) = StartDay(speed: 50);
        for (var guard = 0; live.ReporterState.Busy; guard++)
        {
            Assert.True(guard < 50000);
            d.Frame();
        }
        ForceInjury(live, d.Host.View.Game, goalie: false);
        for (var guard = 0; live.Session.Run.Injury is null || !live.ReporterState.Busy; guard++)
        {
            Assert.True(guard < 5000, "keine Meldung im Halt");
            d.Frame();
        }
        Assert.False(live.Session.Run.Intervening);
        d.Press(Key.Enter);
        Assert.True(live.Done);
        Assert.Null(live.Session.Run.Injury);
        Assert.Equal(0, live.InjuryLineups);
        for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 5000, "Hänger");
            d.Press(Key.Enter);
        }
    }

    /// <summary>
    /// [ORIGINAL] Die Paarungen rechnen und melden je Minute in ihrer Reihenfolge (0x37A62). Verletzt sich ein Spieler in einer späteren
    /// Paarung, sind die Meldungen der früheren schon gezeigt, wenn sich die Aufstellung öffnet, und kommen danach nicht noch einmal.
    /// Gesucht wird über viele Live-Tage im Schnelldurchlauf, bis der Fall mit Meldungen und mit einem Tor einer früheren Paarung vorkam.
    /// </summary>
    [GameDataFact]
    public void VerletzungInSpaetererPaarung_MeldungenInReihenfolgeUndEinmal()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var club in new[] { 2, 5, 8, 11 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", Head = 0, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        game.Options.MatchSpeed = LiveClock.FastSpeed;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        var (later, afterGoal) = (0, 0);
        for (var guard = 0; later == 0 || afterGoal == 0; guard++)
        {
            Assert.True(guard < 400_000, $"{later} Verletzungen in einer späteren Paarung, {afterGoal} nach einem Tor");
            if (d.Host.Current is MainMenuScreen)
            {
                if (d.Host.View.Game.Seasons.Phase == SeasonPhase.SeasonOver)
                    break;
                d.NextDay();
                continue;
            }
            if (LiveIntervention.Current(d.Host) is LineupScreen { InMatch: true })
            {
                d.RightClick(5, 5);
                continue;
            }
            if (d.Host.Current is not LiveMatchScreen { Session.Day: { } day } live)
            {
                d.Press(Key.Escape);
                continue;
            }
            var shown = live.MessagesShown.Count;
            var minute = day.Minute;
            d.Frame();
            if (live.Session.Run.Injury is { } injury)
            {
                // Bei offener Aufstellung: alles der früheren Paarungen, dann genau diese Verletzung.
                var index = day.Matches.ToList().IndexOf(injury.Match);
                var before = day.Matches.Take(index).SelectMany(m => Expected(m, day.Minute)).ToList();
                if (injury.Match.Row is not null && live.Session.Run.Intervening && before.Count > 0 && Injuries(day) == 1)
                {
                    later++;
                    afterGoal += before.Any(m => m.Event == ReporterEvent.Goal) ? 1 : 0;
                    Assert.Equal([.. before, (day.Minute, injury.Match.Home.Index, ReporterEvent.Injury)],
                        live.MessagesShown.Where(m => m.Minute == day.Minute));
                }
            }
            else if (day.Minute > 0 && live.MessagesShown.Count > shown && Injuries(day) > 0)
            {
                // Am Ende der Minute: jede Meldung genau einmal in Paarungsreihenfolge.
                Assert.Equal(day.Matches.SelectMany(m => Expected(m, day.Minute)), live.MessagesShown.Where(m => m.Minute == day.Minute));
            }
        }
        Assert.True(later > 0 && afterGoal > 0);

        static int Injuries(LiveMatchDay day) => day.Matches.Sum(m => m.Report.Events.Count(e => e.Minute == day.Minute && e.Kind == MatchEventKind.Injury));
    }

    /// <summary>Meldungen einer Paarung mit Reihe in einer Minute: Verletzungen, Chancen, Strafen; ohne Reihe keine des Reporters.</summary>
    private static IEnumerable<(int Minute, int HomeClub, ReporterEvent Event)> Expected(LiveMatch match, int minute)
    {
        if (match.Row is not { } row)
            return [];
        var events = match.Report.Events.Where(e => e.Minute == minute).ToList();
        return events.Where(e => e.Kind == MatchEventKind.Injury).Select(_ => ReporterEvent.Injury)
            .Concat(row.ChanceList.Where(c => c.Minute == minute).Select(c => c.Goal ? ReporterEvent.Goal : ReporterEvent.ChanceMissed))
            .Concat(events.Where(e => e.Kind == MatchEventKind.Penalty).Select(e => e.PenaltyMinutes == 5 ? ReporterEvent.Major : ReporterEvent.Minor))
            .Select(e => (minute, match.Home.Index, e));
    }

    /// <summary>
    /// [ORIGINAL] „Eingesetzt: n“, NR und STATUS in der Aufstellung im Spiel (DOSBox <c>file36_1</c>: 22 vor dem Spiel, ein Verletzter mit „VERL.“,
    /// ein Bestrafter mit „GESP.(2)“, beide ohne NR → „Eingesetzt: 20“; Datei 0x4BE99, 0x4202A, 0x422C6–0x4232F).
    /// </summary>
    [GameDataFact]
    public void Aufstellung_ZaehltVerletzteUndBestrafteNicht()
    {
        var (d, live) = StartDay(LiveClock.FastSpeed);
        while (Managed(live.Session.Day!.Matches[0]).Box.Count > 0)
            d.Frame();
        ForceInjury(live, d.Host.View.Game, goalie: false);
        var screen = RunToLineup(d, live);
        var (_, team, club, injured) = live.Session.Run.Injury!;
        var boxed = team.Squad!.Players.First(p => p.Dressed && p.Position != 0 && !p.Goalie);
        team.Box.Add(0, 2);
        (boxed.Dressed, boxed.PenaltyMinutes, team.Box.Occupants[0]) = (false, 2, boxed);
        var expected = club.Players.Count(p => club.IsDressed(p)) - 1;

        screen.Draw(d.Surface, d.Host.View);
        AssertText(d, s => s.TextCentered(d.Host.Assets.Mini, 282, 189, $"Eingesetzt: {expected}", LineupScreen.DressedColor), new Rect(250, 187, 64, 9));
        var rows = TeamUi.Rows(club).ToList();
        int Y(Player p) => LineupScreen.FirstRowY + rows.IndexOf(p) * LineupScreen.RowPitch;
        AssertText(d, s => s.Text(d.Host.Assets.Mini, 185, Y(boxed.Player), "GESP.(2)", TeamUi.PenaltyColor), new Rect(185, Y(boxed.Player), 36, 5));
        foreach (var p in new[] { boxed.Player, injured })
            AssertText(d, _ => { }, new Rect(8, Y(p), 9, 5), TeamUi.RoleColor(p.Role));
    }

    /// <summary>Im Ausschnitt stehen genau die Punkte von <paramref name="draw"/> in deren Farbe (ohne Vorgabe jede gezeichnete Farbe).</summary>
    private static void AssertText(ScreenDriver d, Action<Surface> draw, Rect area, byte? color = null)
    {
        const byte empty = 0xEE;
        var plain = new Surface();
        plain.Fill(new Rect(0, 0, Surface.Width, Surface.Height), empty);
        draw(plain);
        var ink = color ?? plain.Pixels.First(p => p != empty);
        for (var y = area.Y; y < area.Y + area.H; y++)
            for (var x = area.X; x < area.X + area.W; x++)
                Assert.True((plain.Pixels[y * Surface.Width + x] == ink) == (d.Surface.Pixels[y * Surface.Width + x] == ink), $"({x} | {y})");
    }

    /// <summary>
    /// [ORIGINAL] Zwinkerzüge lrandom(0, 1) je Meldung 0x52520 (Nachbildung <c>r35_verletzung.py</c>, Abschnitt 1): Kopftext, Verein,
    /// Ereignistext, Spieler und zweite Zeile je einer, mit Darstellung 1 nur die beiden letzten. Die Verletzung hat keine zweite Zeile.
    /// </summary>
    [Theory]
    [InlineData(0, new[] { 5, 5, 5, 5, 3, 4, 4 })]
    [InlineData(1, new[] { 2, 2, 2, 2, 1, 1, 1 })]
    public void Zwinkerzuege_WieImOriginal(int liveMode, int[] draws)
    {
        var options = new GameOptions { MatchSpeed = 50, LiveMode = liveMode };
        for (var e = 0; e < draws.Length; e++)
        {
            var (shared, expected) = (new LRandom(4711), new LRandom(4711));
            var kind = (ReporterEvent)e;
            _ = new LiveReporter(options, shared).Message("VEREIN", kind, "SPIELER", e < 2 ? "ZWEITER" : null, " (Rippenbruch)").Count();
            for (var i = 0; i < draws[e]; i++)
                expected.Next(0, 1);
            Assert.True(expected.State == shared.State, $"{kind}");
        }
    }

    /// <summary>
    /// Meldungen in einer unterbrochenen Minute lassen den gemeinsamen lrandom-Strom stehen; am Minutenende sind dieselben Züge gefallen
    /// wie ohne Unterbrechung.
    /// </summary>
    [Fact]
    public void Zwinkern_InUnterbrochenerMinute_ZiehtErstDanach()
    {
        var options = new GameOptions { MatchSpeed = 50 };
        var (shared, plain) = (new LRandom(4711), new LRandom(4711));
        var interrupted = new LiveReporter(options, shared);
        interrupted.DetachWink();
        interrupted.DetachWink();
        var frames = interrupted.Message("VEREIN", ReporterEvent.Injury, "SPIELER", null, null).Count();
        Assert.Equal(4711, shared.State);
        interrupted.AttachWink();
        Assert.Equal(new LiveReporter(options, plain).Message("VEREIN", ReporterEvent.Injury, "SPIELER", null, null).Count(), frames);
        Assert.NotEqual(4711, plain.State);
        Assert.Equal(plain.State, shared.State);
        interrupted.AttachWink();
        Assert.Equal(plain.State, shared.State);
    }
}
