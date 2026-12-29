using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// WM, Europapokal und DEB-Pokal im Tagesablauf ohne eigenes Spiel: Banner an jedem Termin (em.exe Datei 0x30E8E, 0x313AD, 0x35E4C), mit „WM-Spiele“ danach die Tabellen
/// beider Gruppen (Datei 0x30FEE–0x3100D).
/// </summary>
public class WorldCupMatchDayTests
{
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryDate_ShowsBanner_GroupDatesShowBothTables(bool show)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Options.ShowWorldCup = show;
        var pages = new List<(int Group, List<int> Points)>();
        var tableSteps = new List<IReadOnlyList<IReadOnlyList<TableRow>>>();
        var dates = new Dictionary<Competition, int> { [Competition.WorldCup] = 0, [Competition.EuropeanCup] = 0, [Competition.DebCup] = 0 };
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            SquadKeeper.KeepSquads(game);
            game.ActiveManager.SetMoney(Math.Max(game.ActiveManager.Money, 10_000_000));
            var steps = game.Continue();
            tableSteps.AddRange(steps.OfType<MatchesStep>().Select(m => m.GroupTables).OfType<IReadOnlyList<IReadOnlyList<TableRow>>>());
            foreach (var competition in dates.Keys)
            {
                // Ein Aufruf kann über mehrere Termine ohne eigenes Spiel laufen.
                var matches = steps.OfType<MatchesStep>().Where(m => m.Competition == competition && !m.ManagerInvolved).ToList();
                if (matches.Count == 0)
                    continue;
                dates[competition] += matches.Count;
                var (banners, tables) = Show(d, matches);
                Assert.Equal(matches.Select(_ => SeasonInfo.BannerText(competition)), banners);
                pages.AddRange(tables);
            }
        }
        Assert.True(dates[Competition.EuropeanCup] > 0);
        Assert.True(dates[Competition.DebCup] > 0);
        Assert.True(dates[Competition.WorldCup] > WorldCup.GroupDates);
        if (!show)
        {
            Assert.Empty(pages);
            return;
        }
        Assert.Equal(Enumerable.Range(0, 2 * WorldCup.GroupDates).Select(i => i % 2), pages.Select(p => p.Group));
        // Stand des Tages, nicht der Endstand: Je Termin kommen in jeder Gruppe die Punkte von drei Spielen dazu.
        for (var i = 0; i < pages.Count; i++)
        {
            Assert.Equal((i / 2 + 1) * 2 * (pages[i].Points.Count / 2), pages[i].Points.Sum());
            Assert.Equal(pages[i].Points, tableSteps[i / 2][i % 2].Select(r => r.PointsPlus)); // bleibt auch nach den späteren Terminen
        }
    }

    /// <summary>Läuft die Schritte im Bildschirm durch; die Tabellen haben keinen Gruppenknopf und ändern den Spielstand nicht.</summary>
    private static (List<string> Banners, List<(int Group, List<int> Points)> Pages) Show(ScreenDriver d, IReadOnlyList<SeasonStep> steps)
    {
        var game = d.Host.View.Game;
        var before = SaveGame.Save(game);
        var banners = new List<string>();
        var pages = new List<(int, List<int>)>();
        var day = new MatchDayScreen(d.Host, new MainMenuScreen(d.Host), steps);
        d.Host.Show(day);
        for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 50, $"hängt in {d.Host.Current}");
            if (d.Host.Current is WorldCupScreen { AfterMatchDay: true } page)
            {
                Assert.Equal(SaveGame.Save(game), before);
                d.Move(0, 239);
                pages.Add((page.View, page.Rows(game).Select(r => r.PointsPlus).ToList()));
                var button = WorldCupScreen.GroupButton;
                Assert.Equal(d.Surface.Pixels[button.Y * Surface.Width + button.X - 3], d.Surface.Pixels[(button.Y + 2) * Surface.Width + button.X + 2]);
                if (pages.Count % 2 == 0)
                    d.Click(button.X + 5, button.Y + 5); // schließt, statt die Gruppe zu wechseln (Datei 0x2FA64)
                else
                    d.RightClick(160, 120);
                Assert.NotSame(page, d.Host.Current);
                continue;
            }
            if (ReferenceEquals(d.Host.Current, day) && day.CurrentBanner is { } text)
                banners.Add(text);
            d.Press(Key.Enter);
        }
        return (banners, pages);
    }
}
