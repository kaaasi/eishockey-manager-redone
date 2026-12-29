using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Titelfenster „Saisonende“ ([ORIGINAL] em.exe Datei 0x4C747): Kopf und Name des Managers unter seinem Titel, gekürzte Vereinsnamen, kein
/// Fenster im Modus „nur Weltkugel“; dazu die Platzzeile des Fensters „Ereignisse“ (Datei 0x2C099).
/// </summary>
public class SeasonEndTitleManagerTests
{
    private static (ScreenDriver Driver, GameState Game, SeasonRecord Record) AtSeasonEnd(GameMode mode = GameMode.Full, Action<GameState>? arrange = null)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup { EuropeAndWorldCup = mode != GameMode.ClubOnly };
        setup.Managers.Add(new ManagerSetup { Name = "Anna", Head = 2, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "Bert", Head = 7, ClubIndex = 14 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        Assert.Equal(mode, game.National.Mode);
        ManagedSquads.PlayAtTopStrength(game); // damit der erste Manager die Play-offs erreicht
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; d.Host.Current is not SeasonEndScreen && guard++ < 40000;)
        {
            SquadKeeper.KeepSquads(game);
            if (game.CurrentDay >= SeasonCalendar.SeasonEnd - 50)
            {
                arrange?.Invoke(game);
                arrange = null;
            }
            d.Advance();
        }
        Assert.IsType<SeasonEndScreen>(d.Host.Current);
        return (d, game, game.Seasons.History[^1]);
    }

    private static bool HasHead(ScreenDriver d, int column, int head)
    {
        var source = Widgets.HeadSource(head);
        var image = d.Host.Assets.Image(0);
        var (x0, y0) = (80 * column + 21, 84);
        for (var y = 0; y < 38; y++)
            for (var x = 0; x < 38; x++)
                if (d.Surface.Pixels[(y0 + y) * Surface.Width + x0 + x] != image.Pixels[(source.Y + 1 + y) * image.Width + source.X + 1 + x])
                    return false;
        return true;
    }

    private static int TextPixels(ScreenDriver d, int column, int top)
    {
        var count = 0;
        for (var y = top; y < top + 6; y++)
            for (var x = 80 * column + 5; x < Math.Min(80 * column + 82, 310); x++)
                if (d.Surface.Pixels[y * Surface.Width + x] == 1)
                    count++;
        return count;
    }

    [GameDataFact]
    public void FullMode_TitleWindowAndEventsWindow()
    {
        var invalid = new List<Player>();
        var (d, game, record) = AtSeasonEnd(arrange: g =>
        {
            invalid.AddRange(g.Managers.SelectMany(m => g.Clubs[m.ClubIndex].Players
                .Where(p => !p.OnLoan && g.Transfers.TransferMarket.Pool.Any(s => ReferenceEquals(s.Player, p))).TakeLast(2)));
            invalid.ForEach(p => p.SetInjuredGames(PlayerInjuries.Permanent));
        });
        Assert.Equal(4, invalid.Count);
        ManagerHeadAndName_AppearBelowTheirTitles(d, game, record);
        LongWinnerNames_AreCut(d, game, record);
        SummaryWindow_ShowsOutcomeOfThisSeason(d, game, record);
        SummaryWindow_ShowsMessagesOfEachManager(d, game, invalid);
    }

    /// <summary>
    /// Nach dem Fenster „Ereignisse“ eines Managers zeigt je Laufbahnende oder Invalidität die Nachrichtenleiste ihre Meldung, jede bis zum Klick;
    /// dann folgt der nächste Manager (Datei 0x273FC, 0x27906–0x2790E). Im Posteingang steht sie nicht (Datei 0x2791D).
    /// </summary>
    private static void SummaryWindow_ShowsMessagesOfEachManager(ScreenDriver d, GameState game, IReadOnlyList<Player> invalid)
    {
        var window = Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        for (var manager = 0; manager < 2; manager++)
        {
            Assert.Equal(manager, game.CurrentManager);
            Assert.Null(window.OpenMessage);
            Assert.False(SeasonEndCareerEndSymbolTests.ShowsSymbol(d));
            foreach (var m in game.Managers)
            {
                game.Finance(m).WritableInbox.Clear();
                Assert.NotNull(game.Finances.Notify(m, m.Name + " alt"));
                Assert.NotNull(game.Finances.Notify(m, m.Name + " neu"));
            }
            var names = invalid.Skip(2 * manager).Take(2).Select(p => p.Name).ToHashSet();
            for (var i = 0; i < 2; i++)
            {
                d.Click(160, 100);
                var line = window.OpenMessage!.Lines[0];
                Assert.True(names.RemoveWhere(n => line.StartsWith(n + " ist ", StringComparison.Ordinal)) == 1, line);
                Assert.DoesNotContain(game.Managers, m => game.Finance(m).Inbox.Any(x => x.Lines[0] == line));
                var expected = new Surface();
                Screens.ManagerArea.NewsBar.Draw(expected, d.Host.Assets, window.OpenMessage);
                d.Move(0, 239);
                Assert.True(SeasonEndCareerEndSymbolTests.ShowsSymbol(d)); // Symbol 11 steht schon, während die Meldungen laufen (0x2768E)
                var area = Screens.ManagerArea.NewsBar.Area;
                for (var y = area.Y; y < area.Bottom; y++)
                    for (var x = area.X; x < area.Right; x++)
                        Assert.Equal(expected.Pixels[y * Surface.Width + x], d.Surface.Pixels[y * Surface.Width + x]);
                d.Click(area.X + 20, area.Y + 20); // auf der Leiste selbst geht es nicht weiter
                d.RightClick(160, 100);
                Assert.Equal(line, window.OpenMessage?.Lines[0]);
                MessageBar_Pages(d, window, line, game.Managers[manager].Name);
            }
            d.Click(160, 100);
        }
        // Nach den Meldungen des letzten Managers wartet das Fenster mit Symbol 11 noch einmal (0x27B43–0x27B53).
        Assert.Same(window, d.Host.Current);
        Assert.Null(window.OpenMessage);
        d.Frame();
        Assert.True(SeasonEndCareerEndSymbolTests.ShowsSymbol(d));
        d.Click(160, 100);
        Assert.NotSame(window, d.Host.Current);
    }

    /// <summary>
    /// ▲▼ blättern von der gezeigten Meldung zu den Nachrichten des Managers: Sie steht im ersten freien Satz (Datei 0x4B53D), also hinter
    /// allen; ▼ geht zu den Sätzen davor, ▲ zurück (Datei 0x4B893–0x4B8AC). An den Enden bleibt die Leiste, der Posteingang unverändert.
    /// </summary>
    private static void MessageBar_Pages(ScreenDriver d, SeasonEndSummaryScreen window, string line, string manager)
    {
        var (up, down) = (Screens.ManagerArea.NewsBar.ScrollUp, Screens.ManagerArea.NewsBar.ScrollDown);
        var before = SaveGame.Save(d.Host.View.Game);
        void Expect(Rect arrow, string text)
        {
            d.Click(arrow.X + 5, arrow.Y + 5);
            Assert.Equal(text, window.OpenMessage?.Lines[0]);
        }
        Expect(up, line);
        Expect(down, manager + " neu");
        Expect(down, manager + " alt");
        Expect(down, manager + " alt");
        Expect(up, manager + " neu");
        Assert.Equal(before, SaveGame.Save(d.Host.View.Game));
    }

    private static void ManagerHeadAndName_AppearBelowTheirTitles(ScreenDriver d, GameState game, SeasonRecord record)
    {
        record.WritableTitles[Title.WorldChampion] = 52;
        record.WritableTitles[Title.CupWinner] = 2;
        record.WritableTitles[Title.GermanChampion] = 14;
        record.WritableTitles[Title.EuropeanCupWinner] = 2;
        d.Frame();
        Assert.True(HasHead(d, 1, 2));
        Assert.True(HasHead(d, 2, 7));
        Assert.True(HasHead(d, 3, 2));
        Assert.Equal(0, TextPixels(d, 0, 122));
        Assert.All([1, 2, 3], c => Assert.True(TextPixels(d, c, 122) > 0));

        record.WritableTitles[Title.CupWinner] = 3;
        record.WritableTitles[Title.GermanChampion] = 4;
        record.WritableTitles[Title.EuropeanCupWinner] = 5;
        var before = SaveGame.Save(game);
        d.Frame();
        Assert.All([0, 1, 2, 3], c => Assert.Equal(0, TextPixels(d, c, 122)));
        Assert.Equal(before, SaveGame.Save(game));
        Assert.Empty(SeasonEndScreen.ManagersAt(game, record, Title.WorldChampion));
        Assert.Equal((21, 84), SeasonEndScreen.HeadPosition(0));
    }

    /// <summary>
    /// [ABWEICHUNG] Modus „nur Fahne“: Unter „Weltmeister – Wer weiß...“ steht niemand. Das Original zeigt dort den Manager auf Satz 0, weil
    /// DGROUP 0xD0F3 nie geschrieben wird (Datei 0x4CB2D–0x4CB3D, Video <c>folge23_02259</c>).
    /// </summary>
    [GameDataFact]
    public void ClubOnly_NobodyStandsBelowWorldChampion()
    {
        var (d, game, record) = AtSeasonEnd(GameMode.ClubOnly);
        Assert.False(record.Titles.ContainsKey(Title.WorldChampion));
        // Der Verein auf Satz 0 steigt ab, Berts Verein sitzt nach dem Austausch dort.
        var first = game.Seasons.ClubRecordOrder()[0];
        record.RelegatedInto[League.ZweiteLiga].Clear();
        record.PromotedInto[League.Bundesliga].Clear();
        record.RelegatedInto[League.ZweiteLiga].AddRange([3, first]);
        record.PromotedInto[League.Bundesliga].AddRange([20, 14]);
        d.Frame();
        Assert.False(HasHead(d, 0, 7));
        Assert.Equal(0, TextPixels(d, 0, 122));
        Assert.True(TextPixels(d, 0, 68) > 0); // „Wer weiß...“ bleibt
        Assert.Empty(SeasonEndScreen.ManagersAt(game, record, Title.WorldChampion));
    }

    /// <summary>Beim Europapokalsieger endet eine lange zweite Zeile nach 60 Pixeln („PREUSSEN BERLI“, Video <c>folge13_01556</c>), sonst nach 70.</summary>
    private static void LongWinnerNames_AreCut(ScreenDriver d, GameState game, SeasonRecord record)
    {
        var club = game.Clubs.Single(c => c.Name == "SC PREUSSEN BERLIN").Index;
        record.WritableTitles[Title.CupWinner] = club;
        record.WritableTitles[Title.EuropeanCupWinner] = club;
        d.Frame();
        var mini = d.Host.Assets.Mini;
        foreach (var (column, text) in new[] { (1, "PREUSSEN BERLIN"), (3, "PREUSSEN BERLI") })
        {
            var expected = new Surface();
            expected.Fill(new Rect(0, 0, 320, 240), SeasonEndScreen.WindowFill);
            Widgets.ShadowText(expected, mini, 80 * column + 42, 76, text, 1, 0);
            for (var y = 76; y < 82; y++)
                for (var x = 80 * column + 2; x < Math.Min(80 * column + 82, 308); x++)
                    Assert.Equal(expected.Pixels[y * Surface.Width + x], d.Surface.Pixels[y * Surface.Width + x]);
        }
    }

    /// <summary>Platzzeile nach dem Verlauf: Meister und Play-off-Runde statt „n. Platz“ (Video <c>folge23_02319</c>).</summary>
    [Fact]
    public void PlaceText_NamesChampionAndPlayoffRound()
    {
        var result = new ManagerSeasonResult(0, 5, League.Bundesliga, 3, 0, []);
        Assert.Equal("Deutscher Meister", SeasonEndSummaryScreen.PlaceText(result, LeagueOutcome.GermanChampion));
        Assert.Equal("Play-Off VIERTELFINALE", SeasonEndSummaryScreen.PlaceText(result, LeagueOutcome.PlayoffQuarterFinal));
        Assert.Equal("Play-Off HALBFINALE", SeasonEndSummaryScreen.PlaceText(result, LeagueOutcome.PlayoffSemiFinal));
        Assert.Equal("Play-Off ENDSPIEL", SeasonEndSummaryScreen.PlaceText(result, LeagueOutcome.PlayoffFinal));
        Assert.EndsWith("3. Platz der Bundesliga", SeasonEndSummaryScreen.PlaceText(result));
    }

    /// <summary>Das Fenster nimmt die Runde aus dem Verlauf dieser Saison.</summary>
    private static void SummaryWindow_ShowsOutcomeOfThisSeason(ScreenDriver d, GameState game, SeasonRecord record)
    {
        d.Press(Key.Enter);
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        var result = record.Managers[0];
        var outcome = game.Statistics.ManagerHistory(result.Manager).Single(h => h.Season == record.Season).LeagueOutcome;
        Assert.NotEqual(LeagueOutcome.Rank, outcome); // sonst belegt der Test nichts: DÜSSELDORFER EG in den Play-offs
        d.Move(0, 239);
        var expected = new Surface();
        expected.Fill(new Rect(0, 0, 320, 240), SeasonEndScreen.WindowFill);
        CompetitionWidgets.Centered(expected, d.Host.Assets.Flow, 0, 320, 170, SeasonEndSummaryScreen.PlaceText(result, outcome), Colors.White, 0);
        for (var y = 160; y < 172; y++)
            for (var x = 20; x < 300; x++)
                Assert.Equal(expected.Pixels[y * Surface.Width + x], d.Surface.Pixels[y * Surface.Width + x]);
    }

    /// <summary>
    /// „Nur Weltkugel“: Nach der letzten WM folgt ohne Titelfenster und ohne „Ereignisse“ die neue Saison ([ORIGINAL] Datei 0x4C757,
    /// 0x26F2F). Vier Saisons, jede genau einmal gewechselt; in der letzten kommt das Spielende.
    /// </summary>
    [GameDataFact]
    public void WorldOnly_SkipsBothWindows()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.ToggleClubCompetitions();
        setup.Managers.Add(new ManagerSetup { Name = "Anna", Head = 2, ClubIndex = 2 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        var seasons = new List<int> { game.Season };
        for (var guard = 0; seasons.Count < 5; guard++)
        {
            Assert.True(guard < 40000, $"Saison {game.Season} endet nicht ({d.Host.Current})");
            d.Advance();
            Assert.False(d.Host.Current is SeasonEndScreen or SeasonEndSummaryScreen, $"Fenster in Saison {game.Season}");
            if (game.Season != seasons[^1])
                seasons.Add(game.Season);
        }
        Assert.Equal(Enumerable.Range(seasons[0], 5), seasons);
        Assert.Equal(4, game.Seasons.History.Count);
    }
}
