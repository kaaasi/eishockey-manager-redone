using EishockeyManager.Tests.Support;
using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>Saisonablauf über die Oberfläche mit den Originaldateien (übersprungen ohne „gamedata“).</summary>
public class SeasonUiTests
{
    [GameDataFact]
    public void ThreeSeasons_ThroughTheUserInterface()
    {
        var d = FlowTests.CreateDriver();

        d.StartNewGame();
        var game = d.Host.View.Game;
        var seenSeasonEnd = 0;
        var seenSummary = 0;
        var guard = 0;
        while (game.Seasons.History.Count < 3 && guard++ < 20000)
        {
            SquadKeeper.KeepSquads(game); // sonst ab Saison 3 entlassen
            d.Advance();
            if (d.Host.Current is SeasonEndScreen) seenSeasonEnd++;
            if (d.Host.Current is SeasonEndSummaryScreen) seenSummary++;
        }
        // Nach dem dritten Saisonende zurück ins Hauptmenü der vierten Saison. Mit WM steht vor „Saisonende“ noch das
        // Meisterfoto „Weltmeister“ (Paket „wettbewerbe“) – der dritte Saisonende-Bildschirm erscheint erst hier.
        while (d.Host.Current is not MainMenuScreen && guard++ < 20000)
        {
            d.Advance();
            if (d.Host.Current is SeasonEndScreen) seenSeasonEnd++;
            if (d.Host.Current is SeasonEndSummaryScreen) seenSummary++;
        }

        Assert.Equal(3, game.Seasons.History.Count);
        Assert.Equal(1996, game.Season);
        Assert.True(seenSeasonEnd >= 3);
        Assert.True(seenSummary >= 3);
        Assert.Equal(0, game.Seasons.CurrentDay);
        Assert.All(Enum.GetValues<League>(), l => Assert.Equal(12, game.LeagueClubs(l).Count()));
        Assert.All(game.Seasons.History, r => Assert.Equal(2, r.PromotedInto[League.Oberliga].Count));
    }

    [GameDataFact]
    public void InfoBar_ShowsSeasonEndAfterClubSeason()
    {
        var d = FlowTests.CreateDriver();

        d.StartNewGame();
        var game = d.Host.View.Game;
        while (game.Seasons.Phase == SeasonPhase.Running)
            d.PlayMatchDay();
        Assert.Equal(SeasonPhase.ClubSeasonOver, game.Seasons.Phase);
        Assert.Equal("Samstag, 14. April  1994", game.DateText);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal("Saisonende", SeasonInfo.NoMatchText(game));
    }

    [GameDataFact]
    public void GameEnds_AfterChosenDuration()
    {
        var d = FlowTests.CreateDriver();

        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Setup.Duration = GameDuration.EineSaison;
        var guard = 0;
        var seenSummary = false;
        while (d.Host.Current is not EishockeyManager.UI.Screens.Statistics.HighscoreScreen && guard++ < 10000)
        {
            seenSummary |= d.Host.Current is SeasonEndSummaryScreen;
            d.Advance();
        }
        Assert.True(game.Seasons.IsGameOver);
        // em.exe Datei 0x5641A: letzte Saison endet vor dem Fenster „Ereignisse“ (S-K5)
        Assert.False(seenSummary);
        // Spielende: erst die Bestenliste (em.exe 0x5642E), dann „Das wars...“ (0x56438 → 0x51F3D, L8), dann der Titel
        var highscore = Assert.IsType<EishockeyManager.UI.Screens.Statistics.HighscoreScreen>(d.Host.Current);
        Assert.Contains(highscore.Table.Entries, e => e.Name == "LetsShow" && !e.IsEmpty);
        // Die Bestenliste wartet wie im Original nur auf die Maus (0x38:0x118, Datei
        // 0x5DBD8) – Enter (Advance) schließt sie nicht mehr, daher ein Klick.
        d.Click(160, 120);
        Assert.IsType<SeasonEndGameOverScreen>(d.Host.Current);
        d.Advance();
        Assert.IsType<TitleScreen>(d.Host.Current);
        Assert.Null(d.Host.View.GameOrNull);
    }
}
