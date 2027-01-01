using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Gegner-Fenster 0x128:0x2A (Datei 0x4D385) an den WM-Bildschirmen. Vorher fehlte
/// das Fenster ganz: Ein Klick auf eine Zeile der WM-Tabelle schloss die Tabelle.
/// </summary>
public class OpponentWindowWorldCupTests
{
    private static GameState Synthetic()
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 8 });
        return NewGame.Create(Formats.ClubDatabase.Parse(data), setup, 3);
    }

    private sealed class Dummy(ScreenHost host) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) { }
        public override void Draw(Surface surface, GameView view) { }
    }

    private static InputState Click(int x, int y) => new() { MouseX = x, MouseY = y, LeftClick = true };

    /// <summary>
    /// Regression: Klick auf Zeile 3 der WM-Tabelle (y = 42 + 28 · 2 + 1) öffnet das Fenster für das dritte Land der Tabelle;
    /// die Tabelle bleibt stehen, Rechtsklick schließt nur das Fenster. Vorher kehrte der Klick ins Menü zurück.
    /// </summary>
    [Fact]
    public void WorldCupTable_RowClick_OpensWindowForThatNation()
    {
        var game = Synthetic();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var menu = new Dummy(host);
        var screen = new WorldCupScreen(host, menu);
        host.Show(screen);
        screen.Update(Click(5, 42 + 28 * 2 + 1), host.Actions);
        Assert.Same(screen, host.Current);
        Assert.Equal(screen.Group!.Table(game.Clubs)[2].Club.Index, screen.Info.Club);
        screen.Update(new InputState { RightClick = true }, host.Actions);
        Assert.False(screen.Info.Visible);
        Assert.Same(screen, host.Current);
    }

    /// <summary>
    /// [ORIGINAL] Auf der Gruppenseite im Spielablauf blättern die beiden nicht gezeichneten Pfeilflächen den Spieltag, im Ring über fünf (Datei
    /// 0x301FC–0x30244, Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 4); die Minute bleibt in der Überschrift, am eigenen Spieltag steht wieder
    /// der laufende Stand.
    /// </summary>
    [Fact]
    public void LiveGroupPage_HiddenArrowsTurnTheDay()
    {
        var game = Synthetic();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        CupPairingRow[] live = [new(NationalTeams.First, NationalTeams.First + 1, 7, 6)];
        var screen = new CupPairingsScreen(host, new Dummy(host), 0, 2, live, liveMinute: 20);
        host.Show(screen);
        foreach (var (x, day) in new[] { (60, 1), (60, 0), (60, 4), (260, 0), (260, 1) })
        {
            screen.Update(Click(x, 200), host.Actions);
            Assert.Equal(day, screen.Day);
            Assert.Equal("Gruppe 1   20. Min.", screen.Title);
            Assert.Equal(3, screen.Rows.Count);
            Assert.False(screen.Info.Visible);
        }
        screen.Update(Click(260, 200), host.Actions);
        Assert.Equal(live, screen.Rows);
        Assert.Same(screen, host.Current);
    }

    /// <summary>
    /// WM-Seiten im Spielablauf: [ORIGINAL] Linksklick öffnet nur das Gegner-Fenster eines Landes, die Seite schließt die rechte Taste (Datei
    /// 0x30247–0x30334, 0x33B05–0x33B38; <c>r36_funde_live.py</c>, Abschnitt 6). Vorher schloss jeder Klick.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LivePages_LeftClickOpensWindow_RightClickCloses(bool groups)
    {
        var game = Synthetic();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var back = new Dummy(host);
        var (home, away) = (NationalTeams.First, NationalTeams.First + 1);
        Screen screen = groups
            ? new CupPairingsScreen(host, back, 0, 0, [new CupPairingRow(home, away, 1, 0)], liveMinute: 20)
            : new WorldCupKnockoutScreen(host, back, [new WorldCupKnockoutSection("VIERTELFINALE", [new WorldCupKnockoutRow(home, away, 1, 0, 0)])], liveMinute: 60);
        int? Window() => screen is CupPairingsScreen g ? g.Info.Club : ((WorldCupKnockoutScreen)screen).InfoWindows.Nation.Club;
        // Zeile der Begegnung: Kasten 0 der Gruppenseite bzw. Grundlinie der ersten Zeile (Oberkante + 46 + 7).
        var y = groups ? 60 : WorldCupKnockoutScreen.FrameFor(1, 1, live: true).Y + 46 + 7;
        host.Show(screen);
        screen.Update(Click(310, 5), host.Actions);
        Assert.Same(screen, host.Current);
        Assert.Null(Window());
        foreach (var (x, club) in new[] { (60, home), (150, away) })
        {
            screen.Update(Click(x, y), host.Actions);
            Assert.Same(screen, host.Current);
            Assert.Equal(club, Window());
            screen.Update(new InputState { RightClick = true }, host.Actions);
            Assert.Null(Window());
            Assert.Same(screen, host.Current);
        }
        screen.Update(new InputState { RightClick = true }, host.Actions);
        Assert.Same(back, host.Current);
    }

    /// <summary>[ORIGINAL] Trefferflächen: WM-Tabelle 0x2FA37, Paarungen 0x30251, WM-Statistik 0x3B437.</summary>
    [Fact]
    public void HitAreas_FollowTheOriginal()
    {
        Assert.Null(WorldCupScreen.RowAt(42));
        Assert.Equal(0, WorldCupScreen.RowAt(43));
        Assert.Equal(0, WorldCupScreen.RowAt(69));
        Assert.Equal(1, WorldCupScreen.RowAt(70));
        Assert.Equal(5, WorldCupScreen.RowAt(209));
        Assert.Null(WorldCupScreen.RowAt(210));
        Assert.Null(CupPairingsScreen.FlagAt(100, 39));
        Assert.Equal((0, false), CupPairingsScreen.FlagAt(125, 81));
        Assert.Equal((1, true), CupPairingsScreen.FlagAt(126, 82));
        Assert.Null(CupPairingsScreen.FlagAt(100, 168));
        Assert.Null(WorldCupStatisticsScreen.FlagAt(23, 150));
        Assert.Equal(0, WorldCupStatisticsScreen.FlagAt(24, 132));
        Assert.Equal(7, WorldCupStatisticsScreen.FlagAt(70, 178));
        Assert.Equal(11, WorldCupStatisticsScreen.FlagAt(298, 222));
        Assert.Null(WorldCupStatisticsScreen.FlagAt(100, 223));
    }

    /// <summary>
    /// Inhalt vor der ersten WM wie DOSBox <c>nur-weltkugel/14</c> (Russland): leere Bilanz, „Keine bemerkenswerte Serie
    /// vorhanden.“ (x 103, Farbe 6), vier Mal „Noch keine Eintragung.“ (x 183) und die Kopfzeile der Ergebnisse gegen
    /// Deutschland ohne Ergebnisse. Grundlinien 109, 115, 121, 127, 133, 141 … 159, 167, 173.
    /// </summary>
    [Fact]
    public void Lines_BeforeTheFirstWorldCup_MatchDosBox14()
    {
        var game = Synthetic();
        const int nation = NationalTeams.Germany + 1;
        var lines = TeamInfoWindow.Lines(game, nation);
        Assert.Equal(new[]
        {
            ("Bilanz:", 98, 109), ("0 Siege, 0 Unent., 0 Nied.", 195, 109),
            ("Aus d. letzten Spielen:", 98, 115), ("0:0 Punkte", 195, 115),
            ("Tore / Spiel (Gesamt):  ", 98, 121), ("0.0:0.0", 195, 121),
            ("Serien (Gesamt):  ", 98, 127),
            (TeamInfoWindow.NoSeries, 103, 133),
            ("Höchster Sieg", 98, 141), (TeamInfoWindow.NoEntry, 183, 141),
            ("Höchste Niederl.", 98, 147), (TeamInfoWindow.NoEntry, 183, 147),
            ("Erzielte Tore", 98, 153), (TeamInfoWindow.NoEntry, 183, 153),
            ("Kassierte Tore", 98, 159), (TeamInfoWindow.NoEntry, 183, 159),
            ("Historische Ergebnisse gegen " + game.Clubs[NationalTeams.Germany].Name, 98, 167),
            ("", 98, 173),
        }, lines.Select(l => (l.Text, l.X, l.Baseline)));
        Assert.Equal(TeamInfoWindow.NoSeriesColor, lines[7].Color);
        Assert.Null(TeamInfoWindow.HeadToHeadSlot(game, NationalTeams.Germany)); // DOSBox 44: Deutschland ohne die Zeile
    }

    /// <summary>
    /// Werte nach Spielen wie <c>bundestrainer_00610</c>: Rekord „ 8: 3 (Land)“ (Mindestbreite 2), Serie „ 2 Spiele in Folge
    /// gewonnen“, Punkte aus den Bilanzzeichen, Ergebnisse gegen Deutschland „Gegner:Deutschland“ durch Komma getrennt.
    /// </summary>
    [Fact]
    public void Lines_AfterMatches_FormatLikeTheVideo()
    {
        var game = Synthetic();
        const int nation = NationalTeams.Germany + 1, third = NationalTeams.Germany + 2;
        game.National.EnterNationalResult(nation, third, 8, 3, NationalMatchKind.WorldCupGroup);
        game.National.EnterNationalResult(NationalTeams.Germany, nation, 2, 5, NationalMatchKind.WorldCupGroup);
        game.National.EnterNationalResult(nation, NationalTeams.Germany, 4, 3, NationalMatchKind.Friendly);
        var text = TeamInfoWindow.Lines(game, nation).Select(l => l.Text).ToList();
        Assert.Contains("4:0 Punkte", text);
        Assert.Contains(" " + "2 Spiele in Folge gewonnen", text);
        Assert.Contains(" " + "8: 3 (" + game.Clubs[third].Name + ")", text);
        Assert.Equal("5:2,4:3", text[^1]);
    }

    /// <summary>
    /// [ORIGINAL] Auswahl Heim-/Auswärtsrekord (Datei 0x4DF8C–0x4E030): beide unteren Bytes 0 → Heimtext (Heimsieg 5:0);
    /// sonst gewinnt bei Sieg/Niederlage die größere Halbbyte-Differenz des unteren Bytes – ein Auswärtsrekord verdrängt
    /// darum einen Heimsieg zu null.
    /// </summary>
    [Fact]
    public void RecordValue_ChoosesLikeTheOriginal()
    {
        var game = Synthetic();
        const int nation = NationalTeams.Germany + 1, other = NationalTeams.Germany + 2;
        game.National.EnterNationalResult(nation, other, 5, 0, NationalMatchKind.WorldCupGroup);
        Assert.StartsWith(" 5: 0", TeamInfoWindow.RecordValue(game, nation, 0));
        game.National.EnterNationalResult(other, nation, 6, 1, NationalMatchKind.WorldCupGroup); // A-Niederlage „ 1: 6“
        Assert.StartsWith(" 1: 6", TeamInfoWindow.RecordValue(game, nation, 1));
        Assert.Equal(" 1 (" + game.Clubs[other].Name + ")", TeamInfoWindow.RecordValue(game, nation, 2)); // Erzielte Tore: Auswärtsrekord (unteres Byte 1 > 0)
    }

    /// <summary>Das Fenster zu öffnen und zu zeichnen verändert den Spielstand nicht; Rahmen bei (93 | 44).</summary>
    [GameDataFact]
    public void Window_Draw_IsStatePure()
    {
        var d = ScreenDriver.Create(TestGameData.Load());
        d.StartNewGame();
        var game = d.Host.View.Game;
        var before = Core.SaveGame.Save(game);
        var screen = new WorldCupScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        d.Click(200, 50);
        d.Frame();
        Assert.True(screen.Info.Visible);
        Assert.Equal(before, Core.SaveGame.Save(game));
        Assert.NotEqual(d.Surface.Pixels[44 * 320 + 200], d.Surface.Pixels[44 * 320 + 60]);
    }
}
