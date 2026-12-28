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
    private static (ScreenDriver Driver, GameState Game, SeasonRecord Record) AtSeasonEnd(GameMode mode = GameMode.Full)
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
        var (d, game, record) = AtSeasonEnd();
        ManagerHeadAndName_AppearBelowTheirTitles(d, game, record);
        LongWinnerNames_AreCut(d, game, record);
        SummaryWindow_ShowsOutcomeOfThisSeason(d, game, record);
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
    /// Modus „nur Fahne“: Ohne Weltmeisterschaft gilt Satz 0 als Titelträger (DGROUP 0xD0F3 bleibt 0), sein Manager steht unter „Wer weiß...“
    /// (Video <c>folge23_02259</c>).
    /// </summary>
    [GameDataFact]
    public void ClubOnly_ManagerOfFirstRecord_StandsBelowWorldChampion()
    {
        var (d, game, record) = AtSeasonEnd(GameMode.ClubOnly);
        Assert.False(record.Titles.ContainsKey(Title.WorldChampion));
        var first = game.Seasons.ClubRecordOrder()[0];
        record.RelegatedInto[League.ZweiteLiga].Clear();
        record.PromotedInto[League.Bundesliga].Clear();
        Assert.DoesNotContain(game.Managers, m => m.ClubIndex == first);
        Assert.Equal(first, SeasonEndScreen.TitleClub(game, record, Title.WorldChampion));
        Assert.Empty(SeasonEndScreen.ManagersAt(game, record, Title.WorldChampion));

        // Steigt der Verein auf Satz 0 ab, sitzt dort der Aufsteiger derselben Stelle.
        record.RelegatedInto[League.ZweiteLiga].AddRange([3, first]);
        record.PromotedInto[League.Bundesliga].AddRange([20, 14]);
        Assert.Equal([game.Managers[1]], SeasonEndScreen.ManagersAt(game, record, Title.WorldChampion));
        d.Frame();
        Assert.True(HasHead(d, 0, 7));
        Assert.Null(SeasonEndScreen.TitleClub(game, new SeasonRecord { Season = 0, FinalTables = record.FinalTables }, Title.CupWinner));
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
