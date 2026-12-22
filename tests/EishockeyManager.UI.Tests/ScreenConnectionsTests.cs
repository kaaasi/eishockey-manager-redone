using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>Anschlüsse aus den Spur-PRs in fremden Bildschirmen.</summary>
public class ScreenConnectionsTests
{
    /// <summary>
    /// nach dem Saisonwechsel (Vorschlag): [ORIGINAL] Auch in der zweiten Saison läuft im Modus
    /// „nur Weltkugel“ zuerst die Tagesfunktion Datei 0x54C9F (Sprung zum WM-Termin); das erste Hauptmenü der neuen
    /// Saison steht am ersten WM-Tag, nicht am Tag 0.
    /// </summary>
    [GameDataFact]
    public void Mode1_AfterSeasonChange_FirstHaltIsFirstWorldCupDay()
    {
        var d = NationalTeamWorldOnlyScreenTests.StartWorldOnlyThroughSetup();
        var game = d.Host.View.Game;
        var season = game.Season;
        var guard = 0;
        while (!(game.Season > season && d.Host.Current is MainMenuScreen) && guard++ < 20000)
            d.Advance();
        Assert.True(game.Season > season, "kein Saisonwechsel erreicht");
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(NationalModule.FirstWorldCupDay, game.Seasons.CurrentDay);
    }
}
