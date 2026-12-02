using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Spur livespiel-ui-2, B2 (L2/L4/L5): Live-Bildschirm und Reporter (<c>Screens/Live/</c>, <c>docs/archiv/analyse/re-livespiel.md</c>
/// §15). Vor dem Teil rot: es gab keinen Live-Bildschirm (Build-Fehler), „Tag weiter“ zeigte für die Managerpaarung nur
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
    /// Pause n (0x130EE): n / 3 mit Vorzeichen, als vorzeichenloses Wort Ticks. n = 0, −1, −2 → keine Pause; n = −3, −4
    /// (Geschwindigkeit 66 … 69 mit Zwinkern, #823) → 0xFFFF Ticks (A448, live-verschraenkt Teil 4; vorher als „keine Pause“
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
    /// einzeln, Reporter, Klick nach Minute 60) ergibt denselben Spielstand wie <see cref="GameState.Continue"/> ohne Anzeige.
    /// </summary>
    [GameDataFact]
    public void MatchDayThroughLiveScreen_EqualsWithoutDisplay()
    {
        // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R15-E2 = C): Saat 1994 statt 1993 – bei 1993 trifft am ersten
        // Ligatag eine neue Nachricht ein; der Aufbau des Hauptmenüs nimmt das Kennzeichen (GameState.OnMainMenu), der Vergleichslauf
        // ohne Anzeige hält davor (Manager._newMessage true/false). 1994, 1996, 1997 ohne Nachricht, 1995 mit. Rückschaltprobe: src/ von
        // f7f0410 mit Saat 1994 ebenfalls grün – die Probe hängt an der Saat.
        var d = FlowTests.CreateDriver(1994);
        d.StartNewGame();
        var game = d.Host.Game!;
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
        Assert.Equal(SaveGame.Save(reference), SaveGame.Save(game));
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
        var game = d.Host.Game!;
        var reference = SaveGame.Load(SaveGame.Save(game)).Game!;
        for (var i = 0; i < 5; i++)
        {
            d.PlayMatchDay();
            reference.Continue();
            Assert.IsType<MainMenuScreen>(d.Host.Current);
            // Runde 21, Spur zufallsstrom Teil 4 (R15-E2 = C): Mit den Finanzwürfen im gemeinsamen Strom (anderer Zufallsverlauf) kommt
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
        var before = SaveGame.Save(d.Host.Game!);
        for (var i = 0; i < 3; i++)
            live.Draw(d.Surface);
        Assert.Equal(before, SaveGame.Save(d.Host.Game!));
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
        d.Host.Game!.Options.MatchSpeed = 0;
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
        Assert.Equal(LiveClock.FastSpeed, d.Host.Game!.Options.MatchSpeed);
        d.Click(10, 230);
        Assert.False(live.Clock.Lamp);
        Assert.Equal(0, d.Host.Game!.Options.MatchSpeed);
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
        var game = d.Host.Game!;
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
        var lineup = Assert.IsType<LineupScreen>(d.Host.Current);
        Assert.True(lineup.InMatch);
        Assert.Equal(club.Index, game.ActiveManager.ClubIndex);
        int HeaderPixels(Screen screen)
        {
            screen.Draw(d.Surface);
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
        var tactics = Assert.IsType<TacticsScreen>(d.Host.Current);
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
        Assert.True(Assert.IsType<TacticsScreen>(d.Host.Current).InMatch);
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(2, live.Interventions);

        while (d.Host.Current is not MainMenuScreen)
            d.Press(Key.Enter);
        Assert.True(live.Done);
    }

    /// <summary>
    /// R830-01 (Review #831): Schritte, die vor der Managerpaarung in der Liste von <see cref="GameState.Continue"/> stehen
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
        // Saat 1994 (bis Spur start-lader 1993): Mit dem Lader beim Spielstart (Datei 0x439BB) erreicht Verein 42 bei Saat 1993 die
        // Play-offs nicht (nächster Spieltag 216); die Probe braucht einen Play-off-Tag 149 mit Managerspiel.
        // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): Saat 1995 statt 1994 – mit der Spielvorbereitung aus den
        // Vereinsfeldern (Datei 0x097F3–0x0984F, anderer Zufallsverlauf) erreicht Verein 42 bei 1994 (und 1996, 1998) die Play-offs
        // nicht (nächster Spieltag 216); 1995, 1997, 1999–2002 haben den Play-off-Tag 149. Die Probe hängt an der Saat.
        // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): Saat 1995 statt 1994 – Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) und der Tageslauf 0x07169 (Datei 0x07402–0x07AEF) ziehen aus dem gemeinsamen Strom, anderer Zufallsverlauf;
        // bei Saat 1994 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216); 1993, 1995, 1997 erfüllen die Vorbedingung.
        // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): Saat 1996 statt 1995 – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83 nach der Wanderung), anderer Zufallsverlauf; bei Saat 1995 und 1999 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216); 1996–1998 erfüllen die Vorbedingung. Die Probe hängt an der Saat.
        // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A, R15-E2 = C): Saat 1997 statt 1996 – Pokalauslosungen (Datei 0x298B1, 0x43A8C) und Pokalspiele ziehen aus dem gemeinsamen Strom statt aus CupRandom, anderer Zufallsverlauf ab dem Spielstart; bei Saat 1996 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216), 1994, 1995, 1997, 1999, 2000 erfüllen die Vorbedingung.
        // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A, R15-E2 = C): Saat 1996 statt 1997 – Werbung, Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom statt aus FinanceRandom (Werbeangebote des Spielstarts Datei 0x2A03B–0x2A061, Börse Datei 0x43AD5), anderer Zufallsverlauf ab dem Spielstart; bei Saat 1997 erreicht Verein 42 die Play-offs nicht, unter 1993–2000 erfüllen 1996, 1998, 1999 die Vorbedingung.
        // Runde 22, Spur wettbewerbe-regeln Teil 2 (R15-E2 = C): Saat 1995 statt 1996 – Jugend nach den Menüs vor den Ligaspielen (A384/A670, Datei 0x55003–0x5502C), andere Lage der Würfe ab dem ersten Ligaspieltag; bei Saat 1996 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216), unter 1990–2005 erfüllen 1995, 1997, 1999, 2001–2005 die Vorbedingung. Rückschaltprobe: alter Code mit Saat 1995 ebenfalls grün.
        // Runde 25, Spur saison-geld Teil 1 (T03, R21-D2 = A, R15-E2 = C): Saat 1996 statt 1995 – der Markt-Takt würfelt random(0, 3) je Markt-Platz
        // (A829, Datei 0x07215), anderer Zufallsverlauf ab dem ersten Takttag; bei Saat 1995 erreicht Verein 42 die Play-offs nicht
        // (nächster Spieltag 216), unter 1990–2005 erfüllen 1991, 1993, 1996, 1997, 2001–2003, 2005 die Vorbedingung. Die Probe hängt an der Saat.
        // Spur tagesabschluss Teil 2 (Runde 26, R26-E1 = B, R21-D2 = A, R15-E2 = C): Saat 1997 statt 1996 – die wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag mindestens random(0, 2·d + 8) (Datei 0x3CFC5), anderer Zufallsverlauf ab dem ersten Bautag; bei Saat 1996 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216), unter 1990–2003 erfüllen 1990, 1994, 1995, 1997, 1998, 2002, 2003 die Vorbedingung. Die Probe hängt an der Saat.
        // Runde 29, Spur saisonende Teil 3 (#1100, E1 = C; R21-D2 = A, R15-E2 = C): Saat 1995 statt 1997 – die Poolspieler der Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6, zusätzliche Würfe aus dem gemeinsamen Strom); bei 1997 erreicht Verein 42 die Play-offs nicht (nächster Spieltag 216), unter 1990, 1993–1995, 1997–1999, 2002 erfüllen 1993, 1995, 1998, 1999 die Vorbedingung. Die Probe hängt an der Saat.
        var game = NewGame.Create(d.Host.Assets.Database, setup, 1995);
        d.Host.Game = game;
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var i = 0; game.Day < 149; i++)
        {
            Assert.True(i < 200);
            d.PlayMatchDay();
        }
        Assert.Equal(149, game.Day); // Fundort des Reviews: Continue Nr. 55, erster Play-off-Tag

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
    /// R830-02 (Review #831): Mit zwei Managern stellt der Klick auf Kopf/Logo des Managers, der nicht am Zug ist, während des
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
        var game = NewGame.Create(d.Host.Assets.Database, setup, 3);
        game.Options.MatchSpeed = 0;
        d.Host.Game = game;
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
            Assert.IsType<LineupScreen>(d.Host.Current);
            Assert.Equal(other, game.CurrentManager);
            d.Press(Key.Escape);
            Assert.Same(live, d.Host.Current);
            Assert.Equal(1, live.Interventions);
            Assert.Equal(before, game.CurrentManager);
            return;
        }
    }
}
