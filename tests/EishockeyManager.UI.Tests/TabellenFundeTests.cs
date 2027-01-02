using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Statistics;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Tabellen, Statistiken und Vereinsfenster wie in em.exe. Erwartete Werte aus der Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_tabellen.py</c>.
/// </summary>
public class TabellenFundeTests
{
    private sealed class Dummy(ScreenHost host) : Screen(host);

    private static GameState Synthetic()
    {
        var data = new byte[ClubDatabase.FileLength];
        for (var i = 0; i < ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, ClubDatabase.SquadOffset + i * ClubDatabase.SquadRecordLength);
            data[ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        return NewGame.Create(ClubDatabase.Parse(data), setup, 3);
    }

    private static (GameState Game, ScreenHost Host, Screen Menu) Start(int matchDays = 0)
    {
        var game = Synthetic();
        while (game.Cups.PlayedMatchDays < matchDays)
            game.Continue();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        return (game, host, new Dummy(host));
    }

    private static void Left(ScreenHost host, int x, int y) => host.Update(new InputState { MouseX = x, MouseY = y, LeftClick = true, LeftDown = true });

    private static void Hold(ScreenHost host, int x, int y) => host.Update(new InputState { MouseX = x, MouseY = y, LeftDown = true });

    private static void Release(ScreenHost host) => host.Update(new InputState());

    private static void Right(ScreenHost host) => host.Update(new InputState { MouseX = 2, MouseY = 2, RightClick = true });

    /// <summary>[ORIGINAL] Nur die rechte Taste verlässt die Bildschirme (0x2CBBA, 0x2E2AF, 0x2EC83, 0x32A73, 0x501BB, 0x51A69).</summary>
    [Theory]
    [InlineData("Verlauf")]
    [InlineData("Totale")]
    [InlineData("Früher")]
    [InlineData("Europapokal")]
    [InlineData("Tabelle")]
    [InlineData("Stärken")]
    public void OnlyRightClick_LeavesTheScreen(string name)
    {
        var (game, host, menu) = Start();
        Screen screen = name switch
        {
            "Verlauf" => new HistoryScreen(host, menu),
            "Totale" => new ClubStatisticsScreen(host, menu),
            "Früher" => new EternalTableScreen(host, menu),
            "Europapokal" => new EuropeanCupScreen(host, menu),
            "Tabelle" => new TableScreen(host, League.Bundesliga, menu),
            _ => new StrengthScreen(host, menu, League.Bundesliga),
        };
        host.Show(screen);
        var before = StateFingerprint.Of(game);
        foreach (var (x, y) in new[] { (2, 2), (318, 2), (2, 237), (318, 237) })
        {
            Left(host, x, y);
            Release(host);
            Assert.Same(screen, host.Current);
        }
        Right(host);
        Assert.Same(menu, host.Current);
        Assert.Equal(before, StateFingerprint.Of(game));
    }

    private static void SetHistory(GameState game, params ManagerSeasonHistory[] seasons)
    {
        var field = typeof(StatisticsModule).GetField("_managerHistory", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        ((Dictionary<int, List<ManagerSeasonHistory>>)field.GetValue(game.Statistics)!)[game.CurrentManager] = [.. seasons];
    }

    private static ManagerSeasonHistory Season(int season, int rank = 6) =>
        new(season, 2, League.Bundesliga, rank, LeagueOutcome.Rank, CupOutcome.Eliminated, 2, CupOutcome.NotParticipating, false);

    /// <summary>[ORIGINAL] Datei 0x2C78E–0x2C7B7: Beginn bei der letzten Saison, Pfeil unten eine früher, Pfeil oben eine später.</summary>
    [Fact]
    public void History_DownIsEarlier_UpIsLater_HoldRepeats()
    {
        var (game, host, menu) = Start();
        SetHistory(game, Season(1993), Season(1994), Season(1995), Season(1996));
        var screen = new HistoryScreen(host, menu);
        host.Show(screen);
        Assert.Equal(3, screen.Index);
        Left(host, 245, 220);
        Release(host);
        Assert.Equal(2, screen.Index);
        Left(host, 245, 220);
        Release(host);
        Assert.Equal(1, screen.Index);
        Left(host, 245, 211);
        Release(host);
        Assert.Equal(2, screen.Index);

        // Gehalten: erst nach der Pause, dann im Takt bis zur ersten Saison.
        Left(host, 245, 220);
        Assert.Equal(1, screen.Index);
        for (var i = 0; i < HistoryScreen.FirstRepeatFrames; i++)
            Hold(host, 245, 220);
        Assert.Equal(1, screen.Index);
        Hold(host, 245, 220);
        Assert.Equal(0, screen.Index);
        for (var i = 0; i < 20; i++)
            Hold(host, 245, 220);
        Assert.Equal(0, screen.Index);
    }

    /// <summary>[ORIGINAL] Datei 0x2C9A7: Saisons vor dem Einstieg haben einen eigenen Platz mit Text und vollem Ligabalken in Farbe 30.</summary>
    [GameDataFact]
    public void History_SeasonsBeforeJoining_ShowTextAndFullLeagueBar()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        SetHistory(d.Game, Season(1995), Season(1996));
        d.Host.Show(new HistoryScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Move(5, 120);
        var screen = Assert.IsType<HistoryScreen>(d.Host.Current);
        Assert.Equal(3, screen.Index); // 1993 und 1994 zählen mit
        byte At(int x, int y) => d.Surface.Pixels[y * Surface.Width + x];
        foreach (var x in new[] { 117, 118, 120, 121 }) // Liga, Saisons 0 und 1
        {
            for (var y = 101; y <= 172; y++)
                Assert.Equal(30, At(x, y));
            Assert.NotEqual(30, At(x, 100));
        }
        Assert.Equal(29, At(123, 172)); // Saison 2: 6. Platz
        Assert.NotEqual(27, At(77, 75)); // DEB-Pokal: Byte 0, kein Balken
        Assert.Equal(27, At(83, 75));

        int TextPixels(int y0, int y1) => Enumerable.Range(y0, y1 - y0).Sum(y => Enumerable.Range(66, 150).Count(x => At(x, y) != 4));
        Assert.True(TextPixels(215, 229) > 50);
        d.Click(245, 220);
        d.Move(5, 120);
        d.Click(245, 220);
        d.Move(5, 120);
        Assert.Equal(1, screen.Index);
        Assert.True(TextPixels(205, 214) > 50, "Text fehlt");
        Assert.Equal(0, TextPixels(215, 229)); // nur eine Zeile
    }

    private static int DrawnOffset(ScreenHost host) => ((EternalTableScreen)host.Current!).Offset;

    /// <summary>[ORIGINAL] Datei 0x2EB0B–0x2EC5D: gehaltene Taste rollt je Zeile in drei Schritten zu 2 Pixeln, Loslassen beendet die Zeile.</summary>
    [Theory]
    [InlineData(168, 41)]
    [InlineData(5, 58)]
    [InlineData(300, 67)]
    public void EternalTable_HeldButton_RollsInStepsOfTwoPixels(int x, int y)
    {
        var (_, host, menu) = Start();
        host.Show(new EternalTableScreen(host, menu));
        Left(host, x, y);
        var offsets = new List<int> { DrawnOffset(host) };
        for (var i = 0; i < 4; i++)
        {
            Hold(host, x, y);
            offsets.Add(DrawnOffset(host));
        }
        for (var i = 0; i < 4; i++)
        {
            Release(host);
            offsets.Add(DrawnOffset(host));
        }
        Assert.Equal([2, 4, 6, 8, 10, 12, 12, 12, 12], offsets);
    }

    /// <summary>[ORIGINAL] Zurück mit dem Pfeil oben und bei y 118–128, sonst keine Wirkung (0x2EB67–0x2EBAD).</summary>
    [Theory]
    [InlineData(168, 32, 1)]
    [InlineData(100, 118, 1)]
    [InlineData(100, 128, 1)]
    [InlineData(100, 57, 2)]
    [InlineData(100, 68, 2)]
    [InlineData(100, 117, 2)]
    [InlineData(100, 129, 2)]
    public void EternalTable_BackZone_AndNeutralRows(int x, int y, int expected)
    {
        var (_, host, menu) = Start();
        var screen = new EternalTableScreen(host, menu);
        host.Show(screen);
        for (var i = 0; i < 2; i++)
        {
            Left(host, 168, 41);
            Release(host);
        }
        Assert.Equal(2, screen.Scroll);
        Left(host, x, y);
        for (var i = 0; i < 4; i++)
            Release(host);
        Assert.Equal((expected, 6 * expected), (screen.Scroll, screen.Offset));
    }

    /// <summary>Das gezeichnete Bild rollt mit: nach drei Schritten steht Zeile 2 dort, wo Zeile 1 stand, dazwischen um 2 Pixel versetzt.</summary>
    [GameDataFact]
    public void EternalTable_DrawsIntermediateSteps()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.Show(new EternalTableScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Move(5, 5);
        byte[] List() => [.. Enumerable.Range(58, 72).SelectMany(y => d.Surface.Pixels.Skip(y * Surface.Width + 57).Take(200))];
        var before = List();
        for (var step = 1; step <= 3; step++)
        {
            d.Frame(i => { i.MouseX = 168; i.MouseY = 41; i.LeftDown = step == 1; i.LeftClick = step == 1; });
            Assert.Equal(before.Skip(200 * 2 * step).Take(200 * 60), List().Take(200 * 60));
        }
    }

    /// <summary>[ORIGINAL] Datei 0x32995–0x32A62: Klick auf einen Verein der Paarungen oder der Tabelle öffnet das Vereinsfenster.</summary>
    [Fact]
    public void EuropeanCup_ClickOnClub_OpensClubWindow()
    {
        var (game, host, menu) = Start();
        var screen = new EuropeanCupScreen(host, menu);
        host.Show(screen);
        var group = game.Cups.EuropeanCup!.Groups[0];
        var before = StateFingerprint.Of(game);
        void Expect(int x, int y, int? club)
        {
            Left(host, x, y);
            Assert.Same(screen, host.Current);
            Assert.Equal(club, screen.InfoWindows.Club.Club);
            if (club is null)
                return;
            Assert.Equal(TableView.Gesamt, screen.InfoWindows.Club.Page);
            Right(host);
            Assert.False(screen.InfoWindows.Visible);
        }
        Expect(60, 54, group.Pairings(0)[0].Home);
        Expect(120, 54, group.Pairings(0)[0].Home);
        Expect(121, 54, group.Pairings(0)[0].Away);
        Expect(60, 61, group.Pairings(0)[1].Home);
        Expect(60, 81, group.Pairings(1)[0].Home);
        Expect(60, 82, group.Pairings(1)[1].Home);
        Expect(60, 68, null);
        Expect(60, 124, null);
        var table = screen.Standings!;
        Expect(2, 131, table[0].Club.Index);
        Expect(319, 166, table[3].Club.Index);
        Expect(60, 173, null);
        Assert.Equal(before, StateFingerprint.Of(game));
    }

    /// <summary>[ORIGINAL] Datei 0x2E168: Der Balken beginnt über −2.450.000 Drittel-DM.</summary>
    [Theory]
    [InlineData(-2_450_000, 0)]
    [InlineData(-2_449_999, 1)]
    [InlineData(-2_449_488, 1)]
    [InlineData(-2_380_000, 1)]
    [InlineData(-2_379_999, 2)]
    [InlineData(0, 35)]
    [InlineData(1, 36)]
    [InlineData(2_520_000, 71)]
    public void AccountBar_StartsAtMinus2450000(int thirds, int columns) =>
        Assert.Equal(columns, ClubStatisticsScreen.AccountBar(thirds).Count);

    /// <summary>[ORIGINAL] Datei 0x50147–0x501B3: Zeile unter der Maus, nur im Fenster.</summary>
    [Fact]
    public void Table_RowAt_LikeOriginal()
    {
        Assert.Null(TableScreen.RowAt(60, 66));
        Assert.Equal(0, TableScreen.RowAt(60, 67));
        Assert.Equal(1, TableScreen.RowAt(60, 73));
        Assert.Equal(11, TableScreen.RowAt(60, 149));
        Assert.Equal(2, TableScreen.RowAt(160, 80));
        Assert.Null(TableScreen.RowAt(1, 80));
        Assert.Null(TableScreen.RowAt(319, 80));
        Assert.Null(TableScreen.RowAt(60, 160));
    }

    /// <summary>[ORIGINAL] Ligatabelle: Der Zeilenklick öffnet das Vereinsfenster mit der Seite der Ansicht (Datei 0x5018C), auch nach dem Spieltag.</summary>
    [Theory]
    [InlineData(TableView.Heim, 30, false)]
    [InlineData(TableView.Gesamt, 132, false)]
    [InlineData(TableView.Auswaerts, 234, false)]
    [InlineData(TableView.Auswaerts, 234, true)]
    public void Table_ClickOnRow_OpensClubWindowOnPageOfView(TableView view, int buttonX, bool afterMatchDay)
    {
        var (game, host, menu) = Start(4);
        var screen = new TableScreen(host, League.Bundesliga, menu, afterMatchDay ? 4 : null);
        host.Show(screen);
        Left(host, buttonX + 5, 169);
        var before = StateFingerprint.Of(game);
        var rows = LeagueTable.Compute(game, League.Bundesliga, view, 4);
        for (var row = 0; row < 12; row++)
        {
            Left(host, 200, 69 + 7 * row);
            Assert.Equal(rows.Single(r => r.Rank == row + 1).Club.Index, screen.InfoWindows.Club.Club);
            Assert.Equal(view, screen.InfoWindows.Club.Page);
            Right(host);
            Assert.False(screen.InfoWindows.Visible);
            Assert.Same(screen, host.Current);
        }
        Left(host, 60, 152); // unter der letzten Zeile
        Assert.False(screen.InfoWindows.Visible);
        Assert.Equal(before, StateFingerprint.Of(game));
    }

    /// <summary>[ORIGINAL] Ligapaarungen: Verein ab x = 161 der Gast, Seite ab x = 141 Auswärts (Datei 0x4F09D, 0x4F119).</summary>
    [Theory]
    [InlineData(20, false, TableView.Heim)]
    [InlineData(140, false, TableView.Heim)]
    [InlineData(141, false, TableView.Auswaerts)]
    [InlineData(160, false, TableView.Auswaerts)]
    [InlineData(161, true, TableView.Auswaerts)]
    [InlineData(300, true, TableView.Auswaerts)]
    public void Pairings_PageOfClubWindow(int x, bool away, TableView page)
    {
        var (_, host, menu) = Start();
        var screen = new LeaguePairingsScreen(host, menu, League.Bundesliga);
        host.Show(screen);
        Left(host, x, 50);
        var row = screen.Page!.Rows[0];
        Assert.Equal((away ? row.Away : row.Home, page), (screen.InfoWindows.Club.Club, screen.InfoWindows.Club.Page));

        // Dieselbe Seite im Spielablauf nach dem Drittel.
        var live = new LeaguePairingsScreen(host, menu, League.Bundesliga, screen.Page!, liveMinute: 20);
        host.Show(live);
        Left(host, x, 50);
        Assert.Equal((away ? row.Away : row.Home, page), (live.InfoWindows.Club.Club, live.InfoWindows.Club.Page));
    }

    /// <summary>
    /// Nicht nötiges drittes Endspiel: Seine Stelle bleibt leer, im geladenen Stand des Originals (dort steht ein 0:0 im Speicher, das die Übersicht nicht
    /// zeigt, Datei 0x337C3–0x337E0) wie im selbst gespielten Pokal.
    /// </summary>
    [GameDataFact]
    public void CupFinalDecidedEarly_ThirdGameIsBlank()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var imported = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(HokImportAccessTests.OriginalSave("verlauf/file94-saison/TAG59.HOK"))), database, seed: 1);
        Check(imported);

        for (var seed = 1; ; seed++)
        {
            Assert.True(seed <= 40, "kein Endspiel nach zwei Spielen entschieden");
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 2 });
            var game = NewGame.Create(database, setup, seed);
            while (game.Cups.DebCup!.Winner is null)
                game.Continue();
            if (game.Cups.DebCup.Rounds[^1][0].Games.Count != 2)
                continue;
            if (game.CurrentDay <= DebCup.DayOf(DebCup.RoundCount - 1, 2))
                game.Continue();
            Check(game);
            return;
        }

        static void Check(GameState game)
        {
            var overview = DebCupOverview.Of(game)!;
            Assert.Equal(DebCup.DatesPerRound, overview.DatesPlayed);
            var row = Assert.Single(overview.Groups.SelectMany(g => g.Rows));
            Assert.Equal([true, true, false], row.Results.Select(r => r is not null));
        }
    }

    /// <summary>[ORIGINAL] DEB-Pokal und Play-offs: links Heim, rechts Auswärts (Datei 0x33ACB–0x33AD4).</summary>
    [Theory]
    [InlineData(0x63, TableView.Heim)]
    [InlineData(0x64, TableView.Auswaerts)]
    public void CupAndPlayoffs_PageOfClubWindow(int x, TableView page)
    {
        var (_, host, menu) = Start();
        string[] titles = ["A", "B", "C", "D", "E", "F"];
        var overview = new DebCupOverview(0, 0, null, [.. titles.Select((t, i) => new DebCupGroup(t, i == 0 ? [new DebCupRow(23, 33, [])] : []))], "");
        var cup = new DebCupGamesScreen(host, menu, overview);
        host.Show(cup);
        Left(host, x, DebCupGamesScreen.RowLines(overview)[0].Y);
        Assert.Equal(page, cup.InfoWindows.Club.Page);
        Assert.True(cup.InfoWindows.Visible);

        var playoffs = new PlayoffGamesScreen(host, menu, [new PlayoffSection("Viertelfinale", [new PlayoffRow(1, 3, [])])]);
        host.Show(playoffs);
        var (_, top) = PlayoffGamesScreen.FrameFor(playoffs.Overview);
        Left(host, x, PlayoffGamesScreen.RowLines(playoffs.Overview, top)[0].Y);
        Assert.True(playoffs.InfoWindows.Visible);
        Assert.Equal(page, playoffs.InfoWindows.Club.Page);
    }

    /// <summary>[ORIGINAL] Seiten des Vereinsfensters 0x4D385: Tore je Spiel, Serien und Rekorde der Seite, alle übrigen Zeilen gleich.</summary>
    [Fact]
    public void ClubWindow_Pages_HomeAwayTotal()
    {
        var (game, _, _) = Start(8);
        const int club = 3;
        var series = game.Clubs[club].SeriesCurrent;
        var pages = new Dictionary<TableView, List<string>>();
        foreach (var (page, name, place, column, records) in new[]
                 {
                     (TableView.Heim, "Heim", "zuhause ", SeriesColumn.Home, ClubInfoWindow.HomeRecordTexts),
                     (TableView.Auswaerts, "Auswärts", "auswärts ", SeriesColumn.Away, ClubInfoWindow.AwayRecordTexts),
                     (TableView.Gesamt, "Gesamt", "", SeriesColumn.Total, TeamInfoWindow.RecordTexts),
                 })
        {
            var lines = ClubInfoWindow.Lines(game, club, page).Select(l => l.Text).ToList();
            pages[page] = lines;
            var results = game.Cups.Results.Where(r => page switch
            {
                TableView.Heim => r.Home == club,
                TableView.Auswaerts => r.Away == club,
                _ => r.Involves(club),
            }).Select(r => r.For(club)).ToList();
            var goals = lines.IndexOf($"Tore / Spiel ({name}):  ");
            Assert.True(goals > 0);
            Assert.Equal(TeamInfoWindow.Average(results.Sum(r => r.Item1), results.Count) + ":" + TeamInfoWindow.Average(results.Sum(r => r.Item2), results.Count),
                lines[goals + 1]);
            Assert.Equal($"Serien ({name}):  ", lines[goals + 2]);
            var expected = Enumerable.Range(0, 7).Where(k => series[Series.Index((SeriesKind)k, column)] > 1).Take(4)
                .Select(k => CompetitionWidgets.Number(series[Series.Index((SeriesKind)k, column)], 2) + " Spiele in Folge " + place + TeamInfoWindow.SeriesTexts[k]);
            Assert.Equal(expected, lines.Where(l => l.Contains(" Spiele in Folge ")));
            var first = lines.IndexOf(records[0]);
            for (var r = 0; r < 4; r++)
            {
                Assert.Equal(records[r], lines[first + 2 * r]);
                if (page != TableView.Gesamt)
                    Assert.Equal(TeamInfoWindow.RecordText(game, club, (TeamRecordKind)(page == TableView.Heim ? r : r + 4)).Text, lines[first + 2 * r + 1]);
            }
        }
        Assert.Contains(pages[TableView.Heim].Concat(pages[TableView.Auswaerts]), l => l.Contains(" Spiele in Folge "));
        Assert.Equal(pages[TableView.Gesamt].Take(6), pages[TableView.Heim].Take(6)); // Bilanzen und letzte Spiele
        Assert.Equal(pages[TableView.Gesamt][^1], pages[TableView.Auswaerts][^1]);
    }

    private static void SetRecords(GameState game, int club, params int[] words)
    {
        int[] Field(string name) => (int[])typeof(NationalModule)
            .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(game.National)!;
        for (var kind = 0; kind < words.Length; kind++)
        {
            Field("_teamRecords")[TeamRecords.Index(club, (TeamRecordKind)kind)] = words[kind];
            Field("_teamRecordOpponents")[TeamRecords.Index(club, (TeamRecordKind)kind)] = 20 + kind;
        }
    }

    private static List<string> RecordLines(GameState game, int club, TableView page)
    {
        var lines = ClubInfoWindow.Lines(game, club, page).Select(l => l.Text).ToList();
        var first = lines.FindIndex(l => l.StartsWith("Höchster ", StringComparison.Ordinal));
        return [.. Enumerable.Range(0, 4).Select(r => Plain(lines[first + 2 * r + 1]))];
    }

    private static string Plain(string text) => text.Replace(CompetitionWidgets.FigureSpace, ' ');

    /// <summary>
    /// [ORIGINAL] Seite „Gesamt“ eines Vereins: „ (H)“ oder „ (A)“ hinter dem größeren Rekord (Datei 0x4DFF8–0x4E03C), bei Gleichstand „ (A)“;
    /// nicht bei Ländern, bei zwei leeren Rekorden und auf den Seiten Heim und Auswärts. Rekordwörter und Texte wie in der Nachbildung (<c>part6</c>).
    /// </summary>
    [Fact]
    public void ClubWindow_TotalRecords_NameHomeOrAway()
    {
        var (game, _, _) = Start();
        const int club = 3, nation = NationalTeams.Germany + 1;
        int[] words = [0x0701, 0x0206, 0x0900, 0x0800, 0x0105, 0x0903, 0x0006, 0x0009];
        SetRecords(game, club, words);
        string Name(int index) => " (" + game.Clubs[index].Name + ")";
        Assert.Equal([" 5: 1" + Name(24) + " (A)", " 2: 6" + Name(21) + " (H)", " 6" + Name(26) + " (A)", " 9" + Name(27) + " (A)"],
            RecordLines(game, club, TableView.Gesamt));
        foreach (var page in new[] { TableView.Heim, TableView.Auswaerts })
            Assert.All(RecordLines(game, club, page), l => Assert.DoesNotMatch(@" \([HA]\)$", l));

        SetRecords(game, club, 0x0201, 0, 0x0007, 0, 0x0201, 0, 0x0006, 0); // Gleichstand, leer, Heim größer, leer
        Assert.Equal([" 1: 2" + Name(24) + " (A)", TeamInfoWindow.NoEntry, " 7" + Name(22) + " (H)", TeamInfoWindow.NoEntry],
            RecordLines(game, club, TableView.Gesamt));

        SetRecords(game, nation, words);
        Assert.Equal([" 5: 1" + Name(24), " 2: 6" + Name(21), " 6" + Name(26), " 9" + Name(27)],
            Enumerable.Range(0, 4).Select(r => Plain(TeamInfoWindow.RecordValue(game, nation, r))));
    }

    /// <summary>Das gezeichnete Vereinsfenster zeigt die Zeilen seiner Seite: Nochmals darüber gezeichnet ändern sie kein Pixel.</summary>
    [GameDataTheory]
    [InlineData(TableView.Heim)]
    [InlineData(TableView.Auswaerts)]
    [InlineData(TableView.Gesamt)]
    public void ClubWindow_DrawsTheLinesOfItsPage(TableView page)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var window = new ClubInfoWindow();
        window.Show(3, page);
        window.Draw(d.Surface, d.Host.Assets, d.Game);
        byte[] With(TableView other)
        {
            var copy = new Surface();
            d.Surface.Pixels.CopyTo(copy.Pixels, 0);
            foreach (var line in ClubInfoWindow.Lines(d.Game, 3, other))
                CompetitionWidgets.Left(copy, d.Host.Assets.Mini, line.X, line.Baseline, line.Text, line.Color);
            return copy.Pixels;
        }
        foreach (var other in new[] { TableView.Heim, TableView.Auswaerts, TableView.Gesamt })
            Assert.Equal(other == page, With(other).SequenceEqual(d.Surface.Pixels));
    }

    /// <summary>Ein Klick auf einen Verein zeigt das Fenster im Bild, der Rechtsklick zeigt wieder den Bildschirm.</summary>
    [GameDataTheory]
    [InlineData("Tabelle", 200, 69)]
    [InlineData("Europapokal", 60, 54)]
    public void ClickOnClub_WindowIsDrawn(string name, int x, int y)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var menu = new MainMenuScreen(d.Host);
        d.Host.Show(name == "Tabelle" ? new TableScreen(d.Host, League.Bundesliga, menu) : new EuropeanCupScreen(d.Host, menu));
        d.Move(5, 235);
        var screen = d.Host.Current;
        var closed = d.Surface.Pixels.ToArray();
        d.Click(x, y);
        d.Move(5, 235);
        var windows = screen is TableScreen table ? table.InfoWindows : Assert.IsType<EuropeanCupScreen>(screen).InfoWindows;
        Assert.True(windows.Visible);
        var open = d.Surface.Pixels.ToArray();
        Assert.NotEqual(closed, open);
        windows.Draw(d.Surface, d.Host.Assets, d.Game);
        Assert.Equal(d.Surface.Pixels, open);
        d.RightClick(5, 235);
        d.Move(5, 235);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(closed, d.Surface.Pixels);
    }

    /// <summary>[ORIGINAL] Der Bildschirm „Stärken“ zeigt den Bundestrainer mit der aktuellen Aufstellung (Datei 0x5122A–0x51236), ohne zu speichern.</summary>
    [Fact]
    public void StrengthScreen_ShowsCurrentCoachLineup()
    {
        var game = Synthetic();
        game.National.AppointNationalCoach(game.Managers[0]);
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.Assign(LineupSlot.Goalkeeper, coach.Rows.First(p => p.Role == PlayerRole.Goalkeeper && p.Available));
        for (var i = 0; i < 3; i++)
            coach.Assign(LineupSlot.Forward(0, i), coach.Rows.First(p => p.Role == PlayerRole.Forward && p.Available && !coach.Formation.Players.Contains(p)));
        game.National.OnNationalLineupLeft();
        foreach (var p in coach.Formation.Players)
            p.SetForm(p.Form + 9);
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var before = StateFingerprint.Of(game);
        var screen = new StrengthScreen(host, new Dummy(host), null, StrengthView.Sturm);
        StrengthRow Germany() => screen.Rows.Single(r => r.Club.Index == NationalTeams.Germany);
        var shown = Germany();
        var stored = StrengthTable.Compute(game, [game.Clubs[NationalTeams.Germany]], StrengthView.Sturm, exchangeSort: true).Single();
        Assert.True(shown.Form > stored.Form);
        Assert.Equal(before, StateFingerprint.Of(game));
        game.National.OnNationalLineupLeft();
        Assert.Equal(shown.Form, StrengthTable.Compute(game, [game.Clubs[NationalTeams.Germany]], StrengthView.Sturm, exchangeSort: true).Single().Form);
    }

    /// <summary>[ORIGINAL] Datei 0x447EF–0x4488F, Werte der Nachbildung (Grundwert y = −2).</summary>
    [Theory]
    [InlineData(3, 4, 51, 58)]
    [InlineData(4, 3, 58, 51)]
    [InlineData(4, 4, 60, 53)]
    [InlineData(5, 6, 50, 57)]
    [InlineData(6, 5, 57, 50)]
    [InlineData(8, 8, 54, 61)]
    [InlineData(1, 5, 47, 55)]
    public void RankCurve_NumbersMoveApart(int own, int opponent, int ownY, int opponentY) =>
        Assert.Equal((ownY, opponentY), RankCurve.NumberY(own, opponent));

    /// <summary>[ORIGINAL] Platzzahl 2 Pixel hinter der Kurve; ab Platz 10 nach dem letzten Spieltag 1 Pixel und 1 Pixel höher (0x44903–0x4494D).</summary>
    [GameDataTheory]
    [InlineData(43, 10, 2, 0)]
    [InlineData(44, 9, 2, 0)]
    [InlineData(44, 10, 1, 1)]
    public void RankCurve_NumberPlace(int played, int rank, int dx, int up)
    {
        var d = FlowTests.CreateDriver();
        var assets = d.Host.Assets;
        var ranks = Enumerable.Repeat(rank, played).ToList();
        var actual = new Surface();
        RankCurve.Draw(actual, assets, ranks, null);
        var end = RankCurve.Points(ranks)[^1];
        var expected = new Surface();
        CompetitionWidgets.Left(expected, assets.Mini, end.X + dx, end.Y - up, $"{rank}.", Colors.Yellow);
        for (var y = 0; y < 100; y++)
            for (var x = end.X + 1; x < 160; x++)
                if (y != RankCurve.BaseY + 72) // waagrechte Achse
                    Assert.Equal(expected.Pixels[y * Surface.Width + x], actual.Pixels[y * Surface.Width + x]);
    }

    /// <summary>[ORIGINAL] Datei 0x5DA2D: Im Menü steht auch der eigene Eintrag in Farbe 10; Farbe 7 kommt nicht vor.</summary>
    [GameDataFact]
    public void Highscore_OwnEntryInMenu_IsColor10()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Highscore");
        d.Frame();
        var colors = new Dictionary<byte, int>();
        for (var y = HighscoreScreen.FirstBaseline - 6; y <= HighscoreScreen.FirstBaseline; y++)
            for (var x = HighscoreScreen.NameX; x < HighscoreScreen.TitlesX; x++)
                colors[d.Surface.Pixels[y * Surface.Width + x]] = colors.GetValueOrDefault(d.Surface.Pixels[y * Surface.Width + x]) + 1;
        Assert.True(colors.GetValueOrDefault(HighscoreScreen.RowColor) > 20);
        Assert.False(colors.ContainsKey(7));
    }
}
