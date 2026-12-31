using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Einzelpunkte aus dem Pixelabgleich mit den DOSBox-Bildern (docs/analyse/dosbox-pixel.md): Datumszeile DEB-Pokal, Kopfzeile der
/// Ligapaarungen, Saisonende-Übersicht, Werbung, Laden/Sichern, Stadion, Aktienfelder der Finanzen.
/// </summary>
public class SammelbefundDarstellungTests
{
    private static ScreenDriver Open(string tile)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile(tile);
        d.Move(319, 239);
        return d;
    }

    /// <summary>Jedes Pixel, das <paramref name="draw"/> auf eine leere Fläche setzt, steht genauso im Bild.</summary>
    private static void AssertDrawn(Surface actual, Action<Surface> draw, string what)
    {
        var expected = new Surface();
        expected.Clear(255);
        draw(expected);
        var ink = 0;
        for (var i = 0; i < expected.Pixels.Length; i++)
            if (expected.Pixels[i] != 255)
            {
                ink++;
                Assert.True(expected.Pixels[i] == actual.Pixels[i],
                    $"{what} ({i % Surface.Width} | {i / Surface.Width}): erwartet {expected.Pixels[i]}, gezeichnet {actual.Pixels[i]}");
            }
        Assert.True(ink > 0, what + ": nichts erwartet");
    }

    [Fact]
    public void DebPokal_DatumszeileOhneRundennameMitDreiLeerzeichen()
    {
        // pixel_paarungen_debpokal / pixel_tabelle_debpokal (zweite Saison, Name „“): „   22.9.“.
        Assert.Equal("   22.9.", DebCupGamesScreen.DateHeading("", 22, 9));
        Assert.Equal("Erste Runde    22.9.", DebCupGamesScreen.DateHeading("Erste Runde", 22, 9));
    }

    [GameDataFact]
    public void Paarungen_KopfzeileAusDemHauptmenueMitBreiteFuenf()
    {
        var d = Open("Paarungen 1. Liga");
        var screen = Assert.IsType<LeaguePairingsScreen>(d.Host.Current);
        var figures = new string(CompetitionWidgets.FigureSpace, 4);
        Assert.Contains("   " + figures + "1.Spieltag", screen.Page!.Header);
        // Nach dem Blättern gilt die Breite der vorigen (ungespielten) Seite: 1.
        d.Click(270, 195);
        d.Move(319, 239);
        Assert.Equal(screen.Header(1), screen.Page!.Header);
        Assert.Equal(2, screen.Day);
    }

    [Fact]
    public void Saisonende_FensterAbZeile1()
    {
        Assert.Equal(new Rect(4, 1, 312, 209), SeasonEndScreen.Window);
    }

    [GameDataFact]
    public void Werbung_SummenzeilenWieOriginal()
    {
        var d = Open("Werbung");
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var mini = new Assets(TestGameData.Load()).Mini;
        var income = game.MonthlyIncome(me);
        var expenses = game.MonthlyExpenses(me);
        AssertDrawn(d.Surface, s =>
        {
            CompetitionWidgets.Left(s, mini, 95, 223, "Einnahmen", 0);
            CompetitionWidgets.Left(s, mini, 0x89, 223, ":", 0);
            var a = Core.GameState.FormatMoney(income);
            CompetitionWidgets.Left(s, mini, 0xC6 - mini.Measure(a), 223, a, 0);
            CompetitionWidgets.Left(s, mini, 95, 231, "Ausgaben", 0);
            var b = Core.GameState.FormatMoney(expenses);
            CompetitionWidgets.Left(s, mini, 0xC6 - mini.Measure(b), 231, b, 0);
            CompetitionWidgets.Left(s, mini, 0xDB, 227, "Saldo  :", 0);
            CompetitionWidgets.Left(s, mini, 0xFE, 227, Core.GameState.FormatMoney(income - expenses), 0);
        }, "Summen");
    }

    [GameDataTheory]
    [InlineData("Sichern", "Speichern")]
    [InlineData("Laden", "Laden")]
    public void LadenSichern_TitelMitSchatten1(string tile, string title)
    {
        var d = Open(tile);
        var bold = new Assets(TestGameData.Load()).Bold;
        AssertDrawn(d.Surface, s => CompetitionWidgets.Centered(s, bold, 0x5C, 0xEA, 0x1D, title, Colors.White, 1), title);
    }

    [GameDataFact]
    public void Stadion_BezeichnungenAbX1DoppelpunktBei55()
    {
        var d = Open("Stadion");
        var s = d.Surface;
        var mini = new Assets(TestGameData.Load()).Mini;
        var y = Screens.ManagerArea.StadiumScreen.FeatureRow(0).Y;
        var color = Enumerable.Range(0, 8).Select(x => s.Pixels[(y + 1) * Surface.Width + x])
            .First(c => c != s.Pixels[(y + 1) * Surface.Width + 200]);
        AssertDrawn(s, e =>
        {
            for (var i = 0; i < Core.Stadium.FeatureCount; i++)
            {
                var row = Screens.ManagerArea.StadiumScreen.FeatureRow(i).Y;
                e.Text(mini, 1, row, Core.Stadium.Features[i].Label, color);
                e.Text(mini, 55, row, ":", 31); // Teil des Werts „: …“ (Datei 0x3D4E4, 0x3D5FB)
            }
        }, "Liste");
    }

    [GameDataFact]
    public void Finanzen_AktienfelderFarbe8()
    {
        var d = Open("Finanzen");
        var s = d.Surface;
        // Datei 0x581EE: Felder (47 | 104 + 34 i + (i > 1)) … (127 | 132 + 34 i + (i = 3)) in Farbe 8; geprüft Oberkante und
        // rechter Rand (dort keine Schrift).
        for (var i = 0; i < 4; i++)
        {
            var top = 104 + 34 * i + (i > 1 ? 1 : 0);
            var bottom = 132 + 34 * i + (i == 3 ? 1 : 0);
            for (var x = 47; x <= 127; x++)
                Assert.True(s.Pixels[top * Surface.Width + x] == 8, $"({x} | {top}): {s.Pixels[top * Surface.Width + x]}");
            for (var y = top; y <= bottom; y++)
                Assert.Equal(8, s.Pixels[y * Surface.Width + 127]);
        }
    }
}
