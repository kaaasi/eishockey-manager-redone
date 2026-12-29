using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Fenster „Saisonende – Ereignisse“: Symbol 11 (Laufbahnende, Sportinvalide) und das Konto bei einer Pokalprämie.</summary>
public class SeasonEndCareerEndSymbolTests
{
    private const int X = 100, Y = 120; // Klick irgendwo im Fenster

    private static (ScreenDriver Driver, GameState Game, List<ManagerSeasonResult> Results) AtSummary()
    {
        // Startwert ohne Laufbahnende im Kader: Dessen Meldung bräuchte einen eigenen Klick (Datei 0x27906–0x2790E). Der Saisonverlauf hängt an der
        // Neuzählung nach einer Verletzung mit Live-Anzeige (Datei 0x543D8).
        var d = FlowTests.CreateDriver(seed: 1);
        d.StartNewGame();
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen && guard++ < 20000;)
            d.Advance();
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        return (d, game, game.Seasons.History[^1].WritableManagers);
    }

    internal static bool ShowsSymbol(ScreenDriver d)
    {
        var sheet = d.Host.Assets.Image(EventSymbols.Sheet);
        var source = EventSymbols.Source(11);
        for (var y = 0; y < source.H; y++)
            for (var x = 0; x < source.W; x++)
                if (d.Surface.Pixels[(161 + 3 + y) * Surface.Width + 76 + 3 + x] != sheet.Pixels[(source.Y + y) * sheet.Width + source.X + x])
                    return false;
        return true;
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x2740C, 0x27677–0x2768E, 0x27B43–0x27B53: Symbol 11 kommt erst nach dem Klick auf das Fenster, bei (76 | 161), und
    /// verlangt einen zweiten Klick. Ohne Laufbahnende schließt schon der erste.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Symbol11_AppearsAfterClick_NeedsSecondClick(bool careerEnd)
    {
        var (d, _, results) = AtSummary();
        Assert.Single(results);
        results[0] = results[0] with { Events = [.. results[0].Events.Where(e => e != SeasonEvent.CareerEnded), .. careerEnd ? new[] { SeasonEvent.CareerEnded } : []] };
        d.Frame();
        Assert.False(ShowsSymbol(d));
        d.Click(X, Y);
        if (careerEnd)
        {
            Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
            d.Frame();
            Assert.True(ShowsSymbol(d));
            d.Click(X, Y);
        }
        Assert.IsNotType<SeasonEndSummaryScreen>(d.Host.Current);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x55CC4 vor 0x2700A: Die Pokalprämie steht beim Öffnen des Fensters schon auf dem Konto, die übrigen Prämien nicht.
    /// Vergleich: Kontofeld der Infoleiste (x 130–225, Zeilen 62–70) wie im Hauptmenü mit dem erwarteten Konto.
    /// </summary>
    [GameDataFact]
    public void InfoBar_ContainsCupPremium_ButNotTheOthers()
    {
        var (d, game, results) = AtSummary();
        results[0] = results[0] with { Premium = FinanceModule.CupWinnerPremium + 100_000, Events = [SeasonEvent.CupWinner, SeasonEvent.TopScorer] };
        game.ActiveManager.SetMoney(3_000_000);
        d.Frame();
        var window = MoneyRow(d.Surface);
        game.ActiveManager.SetMoney(2_900_000);
        var menu = new Surface();
        new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu, d.Host.View);
        Assert.Equal(MoneyRow(menu), window);
    }

    private static byte[] MoneyRow(Surface s) =>
        [.. Enumerable.Range(62, 9).SelectMany(y => Enumerable.Range(130, 96).Select(x => s.Pixels[y * Surface.Width + x]))];
}
