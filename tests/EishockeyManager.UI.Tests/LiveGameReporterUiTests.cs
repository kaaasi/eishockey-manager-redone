using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Live-Bildschirm und Reporter (<c>Screens/Live/</c>, <c>docs/archiv/analyse/re-livespiel.md</c>
/// §15). Vorher rot: es gab keinen Live-Bildschirm (Build-Fehler), „Tag weiter“ zeigte für die Managerpaarung nur
/// „Spiele laufen“.
/// </summary>
public sealed class LiveGameReporterUiTests
{
    private static readonly byte[] ChanceSequence = [0, 0, 9, 9, 9, 9, 9, 9, 0xFF];

    /// <summary>
    /// [ORIGINAL] Mundfolge 0x5224E: Vokal → 0 und das nächste Zeichen überspringen (Datei 0x5228C), mit 9 bis Eintrag 8
    /// auffüllen (Datei 0x522C2–0x522D5), 0xFF. Der Plan (§12 L4) erwartete für „Chance:“ [0, 9 × 8, 0xFF]; der Code ergibt zwei
    /// Öffnungen (A und E) und füllt nur bis 8 Einträge auf.
    /// </summary>
    [Fact]
    public void MouthSequence_AsInOriginal()
    {
        Assert.Equal(ChanceSequence, LiveReporter.MouthSequence("Chance:"));
        Assert.Equal([0, 0, 0, 0, 9, 9, 9, 9, 0xFF], LiveReporter.MouthSequence("2 Minuten"));
        Assert.Equal([0, 0, 0, 0, 0, 9, 9, 9, 0xFF], LiveReporter.MouthSequence("5 Minuten aus"));
        Assert.Equal([9, 9, 9, 9, 9, 9, 9, 9, 0xFF], LiveReporter.MouthSequence("SCHWD"));
        var many = LiveReporter.MouthSequence(new string('a', 80));
        Assert.Equal(LiveReporter.MaxOpenings + 1, many.Length);
        Assert.Equal(0xFF, many[^1]);
    }

    /// <summary>
    /// [ORIGINAL] 0x52520: ab Geschwindigkeit 70 keine Meldung (Datei 0x52534); sonst Kopftext, Verein, Zusammenfassung mit
    /// „wegen “ + Strafgrund (5 Minuten: Index 5 „Übertr. Härte.“) in Farbe 0x18 auf den Grundlinien 10/18/26.
    /// </summary>
    [Fact]
    public void Reporter_MessageFlow()
    {
        var options = new GameOptions { MatchSpeed = 70 };
        var reporter = new LiveReporter(options, new LRandom());
        Assert.Empty(reporter.Message("SCHWEDEN", ReporterEvent.ChanceMissed, null, null, null));

        options.MatchSpeed = 0;
        var seen = new List<IReadOnlyList<ReporterLine>>();
        foreach (var _ in reporter.Message("BERLINER SC", ReporterEvent.Major, "GLATTHAAR", null,
                     GoalSceneSelection.Reasons[GoalSceneSelection.MajorPenaltyReason]))
            seen.Add([.. reporter.Lines]);
        Assert.Contains(seen, l => l.Any(x => x is { Large: true, Text: "Strafzeit:", Baseline: 20, Color: 0x18 }));
        Assert.Contains(seen, l => l.Any(x => x is { Large: false, Text: "BERLINER SC", Baseline: 30, Color: 7 }));
        Assert.Contains(seen, l => l.Any(x => x is { Large: true, Text: "5 Minuten", Baseline: 22 }));
        var summary = seen.Last(l => l.Count == 3);
        Assert.Equal(["5 Minuten", "GLATTHAAR", "wegen Übertr. Härte."], summary.Select(x => x.Text));
        Assert.Equal([10, 18, 26], summary.Select(x => x.Baseline));
        Assert.Empty(reporter.Lines);
        Assert.False(reporter.Busy);
    }

    /// <summary>
    /// Verletzung: [ORIGINAL] Mit Darstellung 0 steht in der Zusammenfassung oben der Vereinsname (Puffer der vorigen Zeile, Datei
    /// 0x529BC–0x529DA; <c>r36_funde_live.py</c>, Abschnitt 3), „Verletzt:“ blinkt vorher. Mit Darstellung 1 „Verletzt:“ (Remake). Vorher
    /// immer „Verletzt:“.
    /// </summary>
    [Theory]
    [InlineData(0, "VEREIN")]
    [InlineData(1, "Verletzt:")]
    public void Injury_SummaryNamesClub(int liveMode, string first)
    {
        var reporter = new LiveReporter(new GameOptions { MatchSpeed = 50, LiveMode = liveMode }, new LRandom());
        var seen = new List<IReadOnlyList<ReporterLine>>();
        foreach (var _ in reporter.Message("VEREIN", ReporterEvent.Injury, "SPIELER", null, null))
            seen.Add([.. reporter.Lines]);
        Assert.Equal([(first, 10), ("SPIELER", 18)], seen.Last(l => l.Count == 2).Select(l => (l.Text, l.Baseline)));
        Assert.Equal(liveMode == 0, seen.Any(l => l is [{ Large: true, Text: "Verletzt:" }]));
    }

    /// <summary>
    /// Ereignis ohne Spielernamen: [ORIGINAL] Die Zusammenfassung erreicht den Bildschirm nicht (Datei 0x52ACB; <c>live/tempo.py</c>, Abschnitt 2).
    /// Nach dem Blinken bleibt der Kasten leer, bei 60 steht der große Ereignistext; die Pause vergeht trotzdem. Vorher stand die Zeile klein da.
    /// </summary>
    [Theory]
    [InlineData(0, 0, 45)]
    [InlineData(40, 0, 45)]
    [InlineData(50, 0, 35)]
    [InlineData(60, 0, 35)]
    [InlineData(0, 1, 45)]
    public void EventWithoutPlayer_ShowsNoSummary(int speed, int liveMode, int pause)
    {
        foreach (var (e, text) in new[] { (ReporterEvent.ChanceMissed, "Vergeben"), (ReporterEvent.Goal, "TOR!"), (ReporterEvent.Minor, "2 Minuten") })
        {
            var reporter = new LiveReporter(new GameOptions { MatchSpeed = speed, LiveMode = liveMode }, new LRandom());
            var seen = new List<IReadOnlyList<ReporterLine>>();
            foreach (var _ in reporter.Message("VEREIN", e, null, null, "Halten"))
                seen.Add([.. reporter.Lines]);
            Assert.DoesNotContain(seen, l => l.Any(x => x is { Large: false, Baseline: 10 }));
            Assert.Equal(liveMode == 0, seen.Any(l => l is [{ Large: true } only] && only.Text == text));
            var end = seen.SkipLast(1).TakeLast(LiveReporter.PauseFrames(pause)).ToList();
            Assert.All(end, l => Assert.Equal(speed == 60 ? [text] : Array.Empty<string>(), l.Select(x => x.Text)));
        }
    }

    /// <summary>
    /// Mit vorgegebenen Zügen (Penaltyschießen) zieht die Meldung nicht und zwinkert genau nach ihnen; die nächste zieht wieder selbst.
    /// </summary>
    [Fact]
    public void Message_WithGivenWinks_DoesNotDraw()
    {
        var random = new LRandom(67890);
        var reporter = new LiveReporter(new GameOptions { MatchSpeed = 50 }, random);
        int Winks(ReporterWinks? given)
        {
            int winks = 0;
            var closed = false;
            foreach (var _ in reporter.Message("VEREIN", ReporterEvent.PenaltyShotGoal, "SPIELER", null, null, given))
            {
                if (reporter.EyesClosed && !closed)
                    winks++;
                closed = reporter.EyesClosed;
            }
            return winks;
        }
        Assert.Equal(0, Winks(new ReporterWinks(4, 0)));
        Assert.Equal(3, Winks(new ReporterWinks(4, 0b1011)));
        Assert.Equal(67890, random.State);
        Winks(null);
        Assert.NotEqual(67890, random.State);
    }

    /// <summary>
    /// Pause n (0x130EE): n / 3 mit Vorzeichen, als vorzeichenloses Wort Ticks. n = 0, −1, −2 → keine Pause; n = −3, −4
    /// (Geschwindigkeit 66 … 69 mit Zwinkern) → 0xFFFF Ticks (A448; vorher als „keine Pause“
    /// genähert). Solche Geschwindigkeiten setzt der Regler nicht (nur Zehner).
    /// </summary>
    [Fact]
    public void PauseFrames_OriginalTickWord()
    {
        Assert.Equal(0, LiveReporter.PauseFrames(0));
        Assert.Equal(0, LiveReporter.PauseFrames(-2));
        Assert.Equal(ShortMessage.FramesFor(3 * 0xFFFF), LiveReporter.PauseFrames(-3));
        Assert.Equal(ShortMessage.FramesFor(3 * 0xFFFF), LiveReporter.PauseFrames(-4));
        Assert.Equal(ShortMessage.FramesFor(45), LiveReporter.PauseFrames(45));
        var options = new GameOptions();
        for (var speed = -5; speed <= 100; speed++)
        {
            options.SetMatchSpeed(speed);
            Assert.Equal(0, options.MatchSpeed % 10); // [ORIGINAL] Regler nur Zehner (Datei 0x2CD1C)
        }
    }

    /// <summary>
    /// Abnahme B2 (Rundenplan 18): „Tag weiter“ mit Managerpaarung über den Live-Bildschirm (Geschwindigkeit 0, jede Minute
    /// einzeln, Reporter, Klick nach Minute 60). [ORIGINAL] Zwinkern je Minute und je Reporterzeile zieht aus dem gemeinsamen
    /// lrandom-Strom (Datei 0x37C8C, 0x52430): Der Spielstand unterscheidet sich von <see cref="GameState.Continue"/> ohne Anzeige,
    /// und der lrandom-Zustand ist ein anderer. Vorher rot: beide gleich (Zwinkern aus eigener Quelle je Spielstand).
    /// </summary>
    [GameDataFact]
    public void MatchDayThroughLiveScreen_WinkDrawsShiftState()
    {
        // Saat 1994: Bei 1993 trifft am ersten
        // Ligatag eine neue Nachricht ein; der Aufbau des Hauptmenüs nimmt das Kennzeichen (GameState.OnMainMenu), der Vergleichslauf
        // ohne Anzeige hält davor (Manager._newMessage true/false). 1994, 1996, 1997 ohne Nachricht, 1995 mit. Die Probe hängt an der Saat.
        var d = FlowTests.CreateDriver(1994);
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Options.MatchSpeed = 60;
        var reference = SaveGame.Load(SaveGame.Save(game)).Game!;
        reference.Continue();

        d.NextDay();
        var match = Assert.IsType<MatchDayScreen>(d.Host.Current);
        Assert.NotNull(match.Session);
        Assert.NotNull(match.Session!.Day); // Managerpaarung hält den Spielkern an
        var minutes = new HashSet<int>();
        var frames = 0;
        while (d.Host.Current is not MainMenuScreen)
        {
            Assert.True(++frames < 200_000, "Live-Spiel endet nicht");
            if (d.Host.Current is LiveMatchScreen live)
            {
                minutes.Add(live.DisplayMinute);
                if (live.WaitingForClick)
                {
                    d.Click(160, 120);
                    continue;
                }
                d.Frame();
            }
            else
                d.Press(Key.Enter);
        }
        Assert.Contains(60, minutes);
        Assert.NotEqual(reference.OriginalRandom.LRandom.State, game.OriginalRandom.LRandom.State);
        Assert.NotEqual(SaveGame.Save(reference), SaveGame.Save(game));
        Assert.True(match.Session.Completed);
    }

    /// <summary>
    /// Mit Enter (Überspringen) kehrt „Tag weiter“ ins Hauptmenü zurück, Spielstand gleich ohne Anzeige; Geschwindigkeit und
    /// Darstellung bleiben (Sicherung 0xE19B/0xE19C vor dem ersten Bild; vorher setzte ein sofortiges Enter sie auf 0).
    /// </summary>
    [GameDataFact]
    public void PlayMatchDay_ReturnsToMenu_EqualsWithoutDisplay()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var reference = SaveGame.Load(SaveGame.Save(game)).Game!;
        for (var i = 0; i < 5; i++)
        {
            d.PlayMatchDay();
            reference.Continue();
            Assert.IsType<MainMenuScreen>(d.Host.Current);
            // Mit den Finanzwürfen im gemeinsamen Strom (anderer Zufallsverlauf) kommt
            // bei dieser Saat am ersten Tag eine Nachricht; der Aufbau des Hauptmenüs nimmt das Kennzeichen „neue Nachricht“ zurück
            // (GameState.OnMainMenu, Datei 0x44E22). Der Vergleichsstand ohne Anzeige ruft dasselbe Ereignis – vorher fiel der
            // Unterschied nicht auf, weil keine Nachricht kam. Rückschaltprobe: alter Code + dieser Test → grün (Aussage unverändert).
            reference.OnMainMenu(reference.ActiveManager, isReturn: true);
            Assert.Equal(GameOptions.DefaultMatchSpeed, game.Options.MatchSpeed);
            Assert.Equal(SaveGame.Save(reference), SaveGame.Save(game));
        }
    }

    /// <summary>Darstellung und Spielzustand: Zeichnen des Live-Bildschirms ändert nichts; Spielstand und Reihe stehen in der Tafel.</summary>
    [GameDataFact]
    public void Drawing_DoesNotChangeState()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        var before = SaveGame.Save(d.Host.View.Game);
        for (var i = 0; i < 3; i++)
            live.Draw(d.Surface, d.Host.View);
        Assert.Equal(before, SaveGame.Save(d.Host.View.Game));
    }

    /// <summary>
    /// [ORIGINAL] Treffer-Tests 0x534BC/0x53508 (§10, Abnahme B3): Einsatz über 26 Pixelspalten (52 + d → 4d), Angriff 7 nur am
    /// Randpixel x0 + 64, Lampe 6 × 6, Lampe „Schnelldurchlauf“ x 3 … 20, y 226 … 238.
    /// </summary>
    [Fact]
    public void HitTests_AsInOriginal()
    {
        for (var d = 0; d <= 25; d++)
            Assert.Equal(4 * d + 1, LiveMatchScreen.SliderHit(52 + d, 22, 52, 22, 25, 100));
        Assert.Equal(0, LiveMatchScreen.SliderHit(51, 22, 52, 22, 25, 100));
        Assert.Equal(0, LiveMatchScreen.SliderHit(78, 22, 52, 22, 25, 100));
        Assert.Equal(0, LiveMatchScreen.SliderHit(60, 29, 52, 22, 25, 100));
        Assert.Equal(8, LiveMatchScreen.SliderHit(13 + 64, 29, 52, 29, 25, 7));
        Assert.Equal(7, LiveMatchScreen.SliderHit(13 + 63, 29, 52, 29, 25, 7));
        Assert.True(LiveMatchScreen.LampHit(26, 19, 21, 14));
        Assert.False(LiveMatchScreen.LampHit(27, 14, 21, 14));
        Assert.True(LiveMatchScreen.FastLampHit(3, 226) && LiveMatchScreen.FastLampHit(20, 238));
        Assert.False(LiveMatchScreen.FastLampHit(2, 230) || LiveMatchScreen.FastLampHit(21, 230) || LiveMatchScreen.FastLampHit(10, 239));
    }

    /// <summary>
    /// Klickproben B3 im laufenden Spiel: Einsatz (x0 + 39 + d | 22) → 4d, Angriff am Randpixel → 7, Lampe (x0 + 8 + 8t | 14 + 7j)
    /// → Reihe j, Lampe „Schnelldurchlauf“ → Geschwindigkeit 70 und zurück.
    /// </summary>
    [GameDataFact]
    public void Clicks_SetCommands()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.View.Game.Options.MatchSpeed = 0;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        var shown = Assert.Single(live.Session.Shown);
        var side = shown.HomeTeam!.Managed ? 0 : 1;
        var team = side == 0 ? shown.HomeTeam! : shown.AwayTeam!;
        var x0 = LiveMatchScreen.BoardX(side);
        d.Click(x0 + 39 + 5, 22);
        Assert.Equal(LiveMatchScreen.ClickResult.Effort, live.LastClick);
        Assert.Equal(20, team.Effort);
        d.Click(x0 + 39 + 25, 30);
        Assert.Equal(7, team.AttackLevel);
        d.Click(x0 + 8 + 8 + 2, 14 + 7 * 2 + 2);
        Assert.Equal(2, team.AttackLine);
        d.Click(10, 230);
        Assert.True(live.Clock.Lamp);
        Assert.Equal(LiveClock.FastSpeed, d.Host.View.Game.Options.MatchSpeed);
        d.Click(10, 230);
        Assert.False(live.Clock.Lamp);
        Assert.Equal(0, d.Host.View.Game.Options.MatchSpeed);
    }
    /// <summary>
    /// B3 Kopf/Logo (Fortsetzung 1; [ORIGINAL] Datei 0x38FC0–0x38FED → 0x5434C → 0x48E28, §15): Linksklick öffnet die Aufstellung,
    /// Rechtsklick die Taktik, beide mit Kennwert „im Spiel“ und Kopfzeile 0x40290 (Farbe 30). Ein im Spiel geleerter Platz
    /// lässt den Spieler eingesetzt (Datei 0x40CFD); zurück im Live-Bildschirm steht der neue Platz im Spielkader, die Feldspieler
    /// sind neu gezählt (0x38A36) und der aktive Manager ist wieder der alte (DGROUP 0xA70E). Vor dem Teil rot: der Klick setzte nur
    /// <see cref="LiveMatchScreen.LastMode"/>.
    /// </summary>
    [GameDataFact]
    public void CrestClick_OpensLineupAndTactics_InMatch_AppliesOnReturn()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Options.MatchSpeed = 0;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        var shown = Assert.Single(live.Session.Shown);
        var side = shown.HomeTeam!.Managed ? 0 : 1;
        var team = side == 0 ? shown.HomeTeam! : shown.AwayTeam!;
        var club = side == 0 ? shown.Home : shown.Away;
        var managerBefore = game.CurrentManager;
        var minute = live.DisplayMinute;

        d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        Assert.Equal(LiveMatchScreen.ClickResult.Crest, live.LastClick);
        var lineup = Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
        Assert.True(lineup.InMatch);
        Assert.Equal(club.Index, game.ActiveManager.ClubIndex);
        int HeaderPixels(Screen screen)
        {
            screen.Draw(d.Surface, d.Host.View);
            return d.Surface.Pixels.Take(320 * 11).Count(b => b == LiveIntervention.HeaderColor);
        }
        Assert.True(HeaderPixels(lineup) > HeaderPixels(new LineupScreen(d.Host, live)) + 20);

        var slot = LineupSlot.Forward(team.AttackLine, 0);
        var taken = club.Lineup[slot]!;
        var livePlayer = team.Squad!.Players.Single(p => p.Player == taken);
        var r = LineupScreen.SlotButton(slot);
        d.Click(r.X + 2, r.Y + 2);
        Assert.Null(club.Lineup[slot]);
        Assert.True(club.IsDressed(taken)); // [ORIGINAL] Datei 0x40CFD
        Assert.NotEqual(0, livePlayer.Position); // erst nach der Rückkehr abgeglichen
        for (var i = 0; lineup.MessageLines.Count > 0; i++) // „Auto-Aufstellung / ist deaktiviert !“ schließt von selbst
        {
            Assert.True(i < 2000);
            d.Frame();
        }

        d.Click(TeamUi.SwitchButton.X + 2, TeamUi.SwitchButton.Y + 2);
        var tactics = Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        Assert.True(tactics.InMatch);
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(1, live.Interventions);
        Assert.Equal(managerBefore, game.CurrentManager);
        Assert.Equal(0, livePlayer.Position);
        Assert.True(livePlayer.Dressed);
        Assert.Equal(2, team.Squad.SkatersPerPart[1]);
        Assert.Equal(minute, live.DisplayMinute); // Während des Eingriffs läuft keine Minute.

        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        Assert.Equal(InterventionMode.Tactics, live.LastMode);
        Assert.True(Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host)).InMatch);
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(2, live.Interventions);

        while (d.Host.Current is not MainMenuScreen)
            d.Press(Key.Enter);
        Assert.True(live.Done);
    }

    /// <summary>
    /// Schritte, die vor der Managerpaarung in der Liste von <see cref="GameState.Continue"/> stehen
    /// (hier <c>BannerStep(149, "Play-Off / Aufstiegsrunden")</c> aus <c>PlayPlayoffDay</c>), erscheinen auch mit Live-Spiel
    /// vor dem Live-Bildschirm – wie ohne Live-Spiel vor „Spiele laufen“. Vor dem Fix rot: die Folge war
    /// Banner → Live → MatchDay → Banner (Ankündigung der Play-offs nach deren erstem Spiel).
    /// </summary>
    [GameDataFact]
    public void PlayoffBanner_BeforeFirstLiveMatch()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "LIVE", Head = 0, ClubIndex = 42 });
        // Die Probe braucht einen Play-off-Tag 149 mit Managerspiel von Verein 42; das hängt am gesamten Zufallsverlauf (unter
        // 1993–2000 bei 1995, 1996 und 1998–2000).
        var game = NewGame.Create(d.Host.Assets.Database, setup, 1995);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var i = 0; game.Day < 149; i++)
        {
            Assert.True(i < 200);
            d.PlayMatchDay();
        }
        Assert.Equal(149, game.Day); // Fundort: Continue Nr. 55, erster Play-off-Tag

        var sequence = new List<string>();
        string? last = null;
        d.NextDay();
        for (var frames = 0; d.Host.Current is not MainMenuScreen; frames++)
        {
            Assert.True(frames < 200_000, "Spieltag endet nicht");
            var now = d.Host.Current switch
            {
                MatchDayScreen m => m.CurrentBanner is { } b ? "Banner:" + b : "MatchDay",
                LiveMatchScreen => "Live",
                var x => x!.GetType().Name,
            };
            if (now != last)
                sequence.Add(now);
            last = now;
            if (d.Host.Current is LiveMatchScreen live)
            {
                if (live.WaitingForClick)
                    d.Click(160, 120);
                else
                    d.Frame();
            }
            else
                d.Press(Key.Enter);
        }
        var banner = "Banner:" + SeasonInfo.BannerText(Competition.Playoffs);
        Assert.Equal("Banner:Play-Off / Aufstiegsrunden", banner);
        var firstLive = sequence.IndexOf("Live");
        Assert.True(firstLive > 0, string.Join(" -> ", sequence));
        Assert.Equal(banner, sequence[firstLive - 1]);
        Assert.DoesNotContain(banner, sequence.Skip(firstLive));
    }

    /// <summary>
    /// Mit zwei Managern stellt der Klick auf Kopf/Logo des Managers, der nicht am Zug ist, während des
    /// Eingriffs <see cref="GameState.CurrentManager"/> auf ihn um und bei der Rückkehr zurück ([ORIGINAL] DGROUP 0xA70E, Datei
    /// 0x5434C/0x5438D–0x54419). Mit einem Manager ändert sich der Wert nie; die Rückstellung war deshalb ungetestet.
    /// </summary>
    [GameDataFact]
    public void CrestClick_OtherManager_RestoresCurrentManager()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "ERSTER", Head = 0, ClubIndex = 42 });
        setup.Managers.Add(new ManagerSetup { Name = "ZWEITER", Head = 1, ClubIndex = 43 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 4);
        game.Options.MatchSpeed = 0;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();

        for (var frames = 0; ; frames++)
        {
            Assert.True(frames < 500_000, "kein Live-Spiel eines Managers, der nicht am Zug ist");
            if (d.Host.Current is MainMenuScreen)
            {
                d.NextDay();
                continue;
            }
            if (d.Host.Current is not LiveMatchScreen live)
            {
                d.Press(Key.Enter);
                continue;
            }
            if (live.WaitingForClick)
            {
                d.Click(160, 120);
                continue;
            }
            var match = live.Session.Shown[^1];
            var side = match.HomeTeam is { Managed: true } && game.Managers[game.CurrentManager].ClubIndex != match.Home.Index ? 0
                : match.AwayTeam is { Managed: true } && game.Managers[game.CurrentManager].ClubIndex != match.Away.Index ? 1
                : -1;
            if (live.Session.Shown.Count != 1 || !match.Running || live.DisplayMinute < 5 || side < 0)
            {
                d.Frame();
                continue;
            }

            var before = game.CurrentManager;
            var club = side == 0 ? match.Home : match.Away;
            var other = game.Managers.ToList().FindIndex(m => m.ClubIndex == club.Index);
            Assert.NotEqual(before, other);
            d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
            Assert.Equal(LiveMatchScreen.ClickResult.Crest, live.LastClick);
            Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
            Assert.Equal(other, game.CurrentManager);
            d.Press(Key.Escape);
            Assert.Same(live, d.Host.Current);
            Assert.Equal(1, live.Interventions);
            Assert.Equal(before, game.CurrentManager);
            return;
        }
    }
}
