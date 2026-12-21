using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Statistics;

namespace EishockeyManager.UI.Tests;

/// <summary>Kleine Kacheln des Menüs „Statistiken“: welche Kachel welchen Bildschirm öffnet.</summary>
public class StatistikKachelnTests
{
    /// <summary>
    /// [ORIGINAL] em.exe Menüsprung Datei 0x457E1, Index 0–2 → 0x2D5AE (Serien), 0x2E356 (Ewige Tabelle), 0x2C1EE (Verlauf);
    /// Kacheln in dieser Folge „Totale“, „Früher“, „Verein“ (Handbuch S. 32–33, DOSBox-Bilder <c>file85_skript_kachel1…3</c>).
    /// </summary>
    [GameDataTheory]
    [InlineData("Totale", typeof(ClubStatisticsScreen))]
    [InlineData("Früher", typeof(EternalTableScreen))]
    [InlineData("Verein", typeof(HistoryScreen))]
    public void Tile_OpensScreenOfOriginal_StateUnchanged(string tile, Type expected)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var before = StateFingerprint.Of(game);

        d.OpenTile(tile);
        d.Frame();
        Assert.IsType(expected, d.Host.Current);
        FlowTests.ReturnToMainMenu(d);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(game));
    }
}
