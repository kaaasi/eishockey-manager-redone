using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Ergebnisseite nach dem letzten gezeigten Spiel: Sie enthält alle Ergebnisse des Termins und zeigt dieselben Zahlen, die danach im Spielstand
/// stehen. [ORIGINAL] Der Seitenwähler läuft nach der Minutenschleife aller Paarungen (Datei 0x38616–0x386C5, <c>spieltag_gemeinsam.py</c> Abschnitt 5).
/// Vorher fehlten in der WM-Endrunde die Spiele ohne das eigene Land und im Europapokal die Gruppe ohne gezeigtes Spiel.
/// </summary>
public sealed class ErgebnislisteAlleSpieleTests
{
    private static void ShowResults(GameOptions options)
    {
        foreach (var league in Enum.GetValues<League>())
            options.WritableReports[GameOptions.ReportIndex(ReportKind.Results, league)] = true;
        options.ShowDebCup = options.ShowEuropeanCup = options.ShowWorldCup = true;
        options.MatchSpeed = 60;
    }

    /// <summary>Ein Verein (2), Zeitleiste bis zum Tag <paramref name="day"/>; zum Zusehen markiert sind nur <paramref name="watched"/>.</summary>
    private static ScreenDriver ClubGame(int liveMode, int seed, int day, Func<GameState, IEnumerable<int>> watched, params int[] clubs)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, seed);
        ShowResults(game.Options);
        game.Options.LiveMode = liveMode;
        while (game.CurrentDay < day && game.Seasons.Phase == SeasonPhase.Running)
            game.Continue();
        foreach (var club in game.Clubs)
            club.SetWatchMode(GameState.WatchOff);
        foreach (var club in watched(game))
            game.Clubs[club].SetWatchMode(GameState.WatchLive);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        return d;
    }

    /// <summary>Spielt bis ins Hauptmenü und liefert je Live-Halt die letzte Seite des Wettbewerbs.</summary>
    private static List<T> LastPages<T>(ScreenDriver d, MatchCompetition competition, Action<T>? shown = null) where T : Screen
    {
        var pages = new Dictionary<LiveMatchDay, T>();
        LiveMatchDay? day = null;
        var date = d.Game.DateText;
        for (var i = 0; d.Host.Current is not MainMenuScreen || d.Game.DateText == date; i++)
        {
            Assert.True(i < 400_000, "Tag endet nicht");
            if (d.Host.Current is MainMenuScreen)
            {
                d.NextDay(); // zwei Manager: der erste Klick gibt nur den Zug weiter
                continue;
            }
            if (d.Host.Current is LiveMatchScreen screen)
                day = screen.Session.Day ?? day;
            if (day is { Running: false } && day.Matches[0].Competition == competition && d.Host.Current is T page)
            {
                pages[day] = page;
                shown?.Invoke(page);
                d.RightClick(5, 5);
            }
            else if (d.Host.Current is LiveMatchScreen live && (live.ShowingShootout || live.WaitingForClick))
                d.Click(160, 120);
            else if (d.Host.Current is LiveMatchScreen)
                d.LiveFrame();
            else
                d.Advance();
        }
        return [.. pages.Values];
    }

    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void WorldCupKnockout_AllFourPairings(int liveMode)
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            var d = FlowTests.CreateDriver();
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "TRAINER", Head = 0, ClubIndex = 5, StartLeague = NewGame.DatabaseLeague(5) ?? League.Oberliga });
            if (setup.ClubCompetitions)
                Assert.True(setup.ToggleClubCompetitions());
            if (!setup.EuropeAndWorldCup)
                Assert.True(setup.ToggleEuropeAndWorldCup());
            var game = NewGame.Create(d.Host.Assets.Database, setup, seed);
            game.Continue();
            game.National.AutoNominate();
            ShowResults(game.Options);
            game.Options.LiveMode = liveMode;
            for (var date = 0; date < WorldCup.GroupDates; date++)
                game.Continue();
            var coach = game.National.NationalCoach!.Nation;
            var pairings = game.Cups.WorldCup!.KnockoutPairings(0).ToList();
            if (!pairings.Any(p => p.Home == coach || p.Away == coach))
                continue; // Land in der Vorrunde ausgeschieden
            d.Host.Start(game);
            d.Host.Show(new MainMenuScreen(d.Host));
            d.Frame();
            List<WorldCupKnockoutRow> rows = [];
            Assert.Single(LastPages<WorldCupKnockoutScreen>(d, MatchCompetition.WorldCup, p => rows = [.. p.Sections.SelectMany(s => s.Rows)]));
            var results = game.Cups.WorldCup.Knockout[0];
            Assert.Equal(4, results.Count);
            foreach (var m in results)
            {
                var row = Assert.Single(rows, r => r.Left == m.Home && r.Right == m.Away || r.Left == m.Away && r.Right == m.Home);
                Assert.Equal(row.Left == m.Home ? (m.HomeGoals, m.AwayGoals) : (m.AwayGoals, m.HomeGoals), (row.LeftGoals, row.RightGoals));
            }
            return;
        }
        Assert.Fail("keine Endrunde mit dem Land des Bundestrainers");
    }

    [GameDataTheory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    public void EuropeanCup_BothGroups_WithOneShownMatch(int liveMode, int shownGroup)
    {
        var day = SeasonCalendar.DaysOf(DayEvents.EuropeanCup)[0];
        var d = ClubGame(liveMode, 5, day, game => [game.Cups.EuropeanCup!.Groups[shownGroup].Pairings(0)[0].Home], 2);
        var game = d.Game;
        var cells = new List<object?>();
        var points = 0;
        var screens = LastPages<EuropeanCupScreen>(d, MatchCompetition.EuropeanCup, page =>
        {
            cells.Clear();
            points = 0;
            foreach (var view in new[] { 0, 1 })
            {
                var group = new EuropeanCupScreen(d.Host, page, view, live: page.Live); // Ansicht hinter dem Knopf „Gruppe 1/2“
                cells.AddRange(Enumerable.Range(0, 2).Select(p => (object?)group.Cell(0, p, 0)));
                points += group.Standings!.Sum(r => r.PointsPlus + r.PointsMinus);
            }
        });
        Assert.Single(screens);
        Assert.Equal(4, game.Cups.EuropeanCup!.Groups.Sum(g => g.Results.Count));
        Assert.All(cells, Assert.NotNull);
        Assert.Equal(16, points);
        var after = new[] { 0, 1 }.SelectMany(view => Enumerable.Range(0, 2).Select(p => (object?)new EuropeanCupScreen(d.Host, d.Host.Current!, view).Cell(0, p, 0)));
        Assert.Equal(after, cells);
    }

    /// <summary>
    /// [ORIGINAL] Auch eine Spielwertung steht in der Liste (Datei 0x36AAA, 0x369C7). Zwei Manager, einer mit weniger als neun Spielern.
    /// Vorher kam die gewertete Paarung erst nach der Liste.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void DebCup_ForfeitIsInTheList(int liveMode)
    {
        var d = ClubGame(liveMode, 3, 0, _ => [2], 2, 4);
        var game = d.Game;
        while (game.Seasons.MatchOn(game.CurrentDay, 2) is not { Competition: Competition.DebCup })
            game.Continue();
        var (opponent, _, _) = game.Seasons.MatchOn(game.CurrentDay, 4)!.Value;
        Assert.NotEqual(2, opponent);
        var short1 = game.Clubs[4];
        foreach (var p in short1.Players.Skip(8))
            p.SetInjuredGames(40);
        List<DebCupRow> rows = [];
        Assert.Single(LastPages<DebCupGamesScreen>(d, MatchCompetition.DebCup, p => rows = [.. p.Overview!.Groups.SelectMany(g => g.Rows)]));
        var row = Assert.Single(rows, r => r.LeftClub == 4 || r.RightClub == 4);
        Assert.Equal(row.LeftClub == 4 ? (0, 2) : (2, 0), (row.Results[^1]!.Value.Left, row.Results[^1]!.Value.Right));
        Assert.All(rows, r => Assert.NotEmpty(r.Results));
    }
}
