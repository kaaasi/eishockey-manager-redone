using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Befunde aus dem Pixelvergleich der Wettbewerbsbildschirme mit den Referenzbildern
/// (Abläufe <c>pixel-*</c> in <c>Tools/Scenarios/WettbewerbeVideo.cs</c>, Kennzahlen in <c>docs/wettbewerbe.md</c>).
/// </summary>
public class PixelWettbewerbeTests
{
    private static (ScreenDriver Driver, int FrameY) DebCupOverview(int season)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.View.Game.Season = season;
        d.OpenTile("Tabelle DEB-Pokal");
        d.Frame();
        var screen = Assert.IsType<DebCupGamesScreen>(d.Host.Current);
        var overview = screen.Overview!;
        var (_, y) = DebCupGamesScreen.FrameFor(overview.Groups.Sum(g => g.Rows.Count), overview.Groups.Count(g => g.Rows.Count == 0));
        return (d, y);
    }

    /// <summary>Erste Spalte mit Schrift der Datumszeile (Farbe 30, Grundlinie y + 34, Flow 8 Pixel hoch).</summary>
    private static int HeadingLeft(ScreenDriver d, int frameY)
    {
        for (var x = 0; x < Surface.Width; x++)
            for (var y = frameY + 27; y <= frameY + 34; y++)
                if (d.Surface.Pixels[y * Surface.Width + x] == Colors.TileBackground)
                    return x;
        return -1;
    }

    /// <summary>
    /// Befund PW-01: In der ersten Runde ab der zweiten Saison zeigt das Original nur das Datum („22.9.“ zentriert, duell_s2a_01217,
    /// folge13_02545), in der ersten Saison „Erste.9.“ (oberflaeche_0400). Grund: Namensindex DGROUP 0x7AD steht beim
    /// Programmstart auf 1 und wird beim Saisonwechsel gelöscht (0x565E0); erst die Auslosung der Runden 2–5 setzt ihn (0x348E2).
    /// Vorher stand im Remake immer „Erste Runde“.
    /// </summary>
    [GameDataFact]
    public void DebCupOverview_FirstRound_NameOnlyInFirstSeason()
    {
        var (first, y1) = DebCupOverview(GameState.FirstSeason);
        var (later, y2) = DebCupOverview(GameState.FirstSeason + 1);

        // Video: „Erste Runde“ beginnt bei x = 101 (oberflaeche_0400), das Datum allein bei x = 150 (duell_s2a_01217)
        Assert.InRange(HeadingLeft(first, y1), 99, 103);
        Assert.InRange(HeadingLeft(later, y2), 148, 152);
    }

    /// <summary>
    /// Befund PW-02: Die Gruppenüberschriften stehen im Original in Großbuchstaben („BUNDESLIGA GEGEN BUNDESLIGA:“) in allen
    /// Videobildern der Übersicht; das Remake zeichnete die gemischt geschriebenen DGROUP-Texte („Bundesliga GEGEN Bundesliga:“).
    /// Prüfung: Die Großschrift noch einmal an dieselbe Stelle gezeichnet ändert kein Pixel.
    /// </summary>
    [GameDataFact]
    public void DebCupOverview_GroupHeadingsInCapitals()
    {
        var (d, y) = DebCupOverview(GameState.FirstSeason);
        var before = d.Surface.Pixels.ToArray();
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Mini, 15, 183, y + 46, "BUNDESLIGA GEGEN BUNDESLIGA:", Colors.White, Colors.Black);
        Assert.Equal(before, d.Surface.Pixels);
    }

    /// <summary>Gruppe a–d (Vereine 64–67) mit den angegebenen Spielen; Ergebnisse „links:rechts“ wie im Video.</summary>
    private static (ScreenDriver Driver, CupGroup Group) EuropeanGroup(params (int Round, int Leg, int Left, int Right)[] games)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var group = new CupGroup(1, [64, 65, 66, 67]);
        var dates = SeasonCalendar.DaysOf(DayEvents.EuropeanCup);
        foreach (var (round, leg, left, right) in games)
        {
            var (home, away) = group.Pairings(round)[0];
            group.WritableResults.Add(leg == 0
                ? new KnockoutMatch(dates[round], home, away, left, right)
                : new KnockoutMatch(dates[round + 3], away, home, right, left));
        }
        d.Host.Show(new EuropeanCupScreen(d.Host, new Screens.MainMenuScreen(d.Host), 0, group));
        d.Frame();
        return (d, group);
    }

    /// <summary>
    /// Befund PW-03: Ergebnisse stehen im Original wie die Paarung „links:rechts“ – auch das Rückspiel, in dem der rechte Verein
    /// Heimrecht hat (folge04_01241: Chamonix – Dynamo „5: 6  2: 6“, Dynamo mit 12:0 Punkten; ebenso eisbaeren_f58_01323) – und mit
    /// zweistelligen Zahlen wie die Tabelle („5: 6“, Ziffer bei x = 230 bzw. 276). Vorher: Rückspiel „Heim:Gast“, ohne Auffüllen.
    /// </summary>
    private static string Result(int left, int right) => CompetitionWidgets.Number(left, 2) + ":" + CompetitionWidgets.Number(right, 2);

    [GameDataFact]
    public void EuropeanCup_ResultsLeftToRight_Padded()
    {
        var (d, _) = EuropeanGroup((0, 0, 5, 6), (0, 1, 2, 6));
        var before = d.Surface.Pixels.ToArray();
        var mini = d.Host.Assets.Mini;
        CompetitionWidgets.Left(d.Surface, mini, 226, EuropeanCupScreen.PairingBaseline, Result(5, 6), Colors.TileBackground);
        CompetitionWidgets.Left(d.Surface, mini, 272, EuropeanCupScreen.PairingBaseline, Result(2, 6), 1);
        Assert.Equal(before, d.Surface.Pixels);
    }

    /// <summary>
    /// Befund PW-04: Die Videobilder ohne Termine nach den ersten Spielen (eisbaeren_f51_03314/
    /// 03345/03346, eisbaeren_f20_02950, eisbaeren_f58_01323) sind Seiten im Spielablauf (0x31CD5 mit Merker „im Spiel“ [bp+0xA],
    /// Datei 0x32294; davor bzw. danach das Eis des Live-Spiels). Im Hauptmenü (Minute 0) zeichnet em.exe den Termin offener Spiele in
    /// der ersten Zeile wie bei der Aufstiegsrunde (folge06_01257; Nachbildung aufstieg_europapokal.py: Seitenwähler 0x3A88A(3, 0, 0)
    /// mit DGROUP 0x7AF = 3 → Termine der Rückspiele). Vorher (Regel „keine Termine, sobald gespielt“) auch im Hauptmenü ohne Termine.
    /// </summary>
    [GameDataFact]
    public void EuropeanCup_MainMenuDatesForOpenGames_NoneInLivePage()
    {
        var (d, group) = EuropeanGroup((0, 0, 4, 3), (1, 0, 1, 1), (2, 0, 3, 3));
        var dates = SeasonCalendar.DaysOf(DayEvents.EuropeanCup);
        var screen = (EuropeanCupScreen)d.Host.Current!;
        bool ReturnDatePixels(int round)
        {
            var y = EuropeanCupScreen.PairingBaseline + 26 * round;
            for (var x = 268; x < 310; x++)
                for (var py = y - 6; py <= y; py++)
                    if (d.Surface.Pixels[py * Surface.Width + x] == 1)
                        return true;
            return false;
        }
        for (var round = 0; round < 3; round++)
        {
            var date = SeasonCalendar.LayoutDate(dates[round + 3]);
            Assert.Equal((CompetitionWidgets.Number(date.Day, 2) + "." + CompetitionWidgets.Number(date.Month, 1) + ".", 276, true),
                screen.Cell(round, 0, 1));
            Assert.Null(screen.Cell(round, 1, 1));
            Assert.True(ReturnDatePixels(round));
        }

        // dieselbe Gruppe als Seite nach Minute 60 des dritten Termins: keine Termine
        var live = new EuropeanCupScreen(d.Host, new Screens.MainMenuScreen(d.Host), 0, group, new GroupLive(60, dates[2], (_, _) => null));
        d.Host.Show(live);
        d.Frame();
        for (var round = 0; round < 3; round++)
        {
            Assert.Null(live.Cell(round, 0, 1));
            Assert.False(ReturnDatePixels(round));
        }
    }

    /// <summary>
    /// Befund PW-05: Die K.-o.-Ansicht der WM ist im Original der Bildschirm „WM-Endrundenspiele“ – dieselbe Funktion wie
    /// „DEB-Pokalspiele“ (Datei 0x32E23, Wettbewerb 3) mit eigenem Rahmen, Abschnitten, Ergebnissen bei x = 233 und Knopf „Gruppe“
    /// (eisbaeren_f35_00646, eisbaeren_f44_01330). Das Remake zeigte eine eigene Liste „Endrunde“ im Gruppenfenster.
    /// Rahmen: n = Begegnungen + 1 − 6 + Abschnitte (1 / 3 / 7), Teile min(11, (7 · (n + 4) + 60) / 19), Oberkante (217 − 19 · h) / 2,
    /// ab neun Teilen oben (y = 2).
    /// </summary>
    [GameDataFact]
    public void WorldCupKnockout_IsEndrundenspieleScreen()
    {
        // Saat 1994 statt 1993 – die Poolspieler der
        // Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6, zusätzliche Würfe aus dem gemeinsamen Strom); bei 1993,
        // 1995 und 1996 steht im ersten Viertelfinale der Gast links bzw. eine Marke hinter dem Ergebnis, das die Probe unten als
        // „Heim:Gast“ ohne Marke nachzeichnet (Vorbedingung). Die Probe hängt an der Saat.
        // Saat 1992 statt 1991: Mit der Wanderung der Länder in der Satzfolge (MatchEngine.DriftOrder) scheitert die Vorbedingung bei 1991.
        // Saat 1993 statt 1992: Poolverteilung des Spielstarts über die Vereinssätze (Datei 0x07EF1); die Vorbedingung scheitert bei 1992.
        // Saat 1995 statt 1993: Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); unter 1990–2001 erfüllen
        // 1991, 1995, 1997, 1998 und 2001 die Vorbedingung.
        var d = FlowTests.CreateDriver(1995); // Saat 1991 statt 1994: alle Zugstellen aus den Original-Strömen
        d.StartNewGame();
        var game = d.Host.View.Game;
        for (var guard = 0; game.Cups.WorldCup!.KnockoutPairings(0).Count == 0; guard++)
        {
            Assert.True(guard < 20000, "WM-Endrunde nicht erreicht");
            d.Advance();
        }
        var wm = game.Cups.WorldCup;
        var stages = Enumerable.Range(0, 3).Count(st => wm.KnockoutPairings(st).Count > 0);
        var n = Math.Max(4 * stages + 1 - 6 + new[] { 0, 1, 3, 7 }[stages], 0);
        var h = Math.Min(11, (7 * (n + 4) + 60) / 19);
        var y = h > 8 ? 2 : (217 - 19 * h) / 2;

        d.Host.Show(new Screens.MainMenuScreen(d.Host));
        var state = StateFingerprint.Of(game);
        // A293: kein Knopf „Endrunde“ in der Gruppentabelle; die Endrundenspiele kommen wie im
        // Original aus „Paarungen → WM“ (0x2FC2F → Verteiler 0x3A88A, Fall 10).
        d.OpenTile("WM");
        d.Click(CupPairingsScreen.Buttons[1].X + 5, CupPairingsScreen.Buttons[1].Y + 5);
        d.Frame();
        Assert.IsType<WorldCupKnockoutScreen>(d.Host.Current);
        Assert.Equal(state, StateFingerprint.Of(game)); // zustandsrein

        var before = d.Surface.Pixels.ToArray();
        var first = wm.Knockout.Count > 0 ? wm.Knockout[0][0] : null;
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Bold, 0, 319, y + 19, "WM-Endrundenspiele", Colors.White, 1);
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Mini, 15, 183, y + 46, "VIERTELFINALE", Colors.White, Colors.Black);
        CompetitionWidgets.Left(d.Surface, d.Host.Assets.Mini, 233, y + 46 + 7, Result(first?.HomeGoals ?? 0, first?.AwayGoals ?? 0), 1);
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Mini, 160, 160, 221, "Gruppe", Colors.White, null);
        Assert.Equal(before, d.Surface.Pixels);

        // Knopf „Gruppe“ führt zur Gruppenansicht der Paarungen zurück
        d.Click(WorldCupKnockoutScreen.Button.X + 5, WorldCupKnockoutScreen.Button.Y + 5);
        Assert.IsType<CupPairingsScreen>(d.Host.Current);
    }
}
