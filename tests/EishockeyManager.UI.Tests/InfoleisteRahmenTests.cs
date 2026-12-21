using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Rahmen, Nachrichtenfeld und Kopfzeile der Infoleiste im Hauptmenü nach em.exe 0x43E21 (Rahmenlinien Datei 0x43EB5–0x43F9B,
/// erhabener Kasten 0x43C38, Kopfzeile Datei 0x444D9–0x4456B). Erwartungen aus den Aufrufen, bestätigt am DOSBox-Bild
/// <c>pixel_hauptmenue</c> (docs/analyse/dosbox-pixel.md).
/// </summary>
public class InfoleisteRahmenTests
{
    private static byte P(Surface s, int x, int y) => s.Pixels[y * Surface.Width + x];

    private static Surface Render()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        d.Move(319, 239);
        return d.Surface;
    }

    [GameDataFact]
    public void Rahmen_LinienWieOriginal()
    {
        var s = Render();
        // Füllung (2 | 22)–(317 | 74) in Farbe 2, darüber die Linien: oben Farbe 7, links (x 1) Farbe 7, unten (y 75) Farbe 3,
        // rechts (x 318) Farbe 3, Schatten (y 76, x 319) Farbe 0x1D.
        Assert.Equal(7, P(s, 2, 22));
        Assert.Equal(7, P(s, 317, 22));
        Assert.Equal(7, P(s, 1, 23));
        Assert.Equal(7, P(s, 1, 74));
        Assert.Equal(Colors.PanelFill, P(s, 2, 23));
        Assert.Equal(3, P(s, 2, 75));
        Assert.Equal(3, P(s, 317, 75));
        Assert.Equal(3, P(s, 318, 23));
        Assert.Equal(3, P(s, 318, 74));
        Assert.Equal(0x1D, P(s, 3, 76));
        Assert.Equal(0x1D, P(s, 319, 76));
        Assert.Equal(0x1D, P(s, 319, 24));
        // Zeile 21, Spalte 0 und die Ecken (1 | 22), (318 | 22), (319 | 23) bleiben Hintergrund.
        // (Werte aus pixel_hauptmenue: Hintergrund kb\22 bzw. Titelleiste kb\20).
        Assert.Equal(6, P(s, 100, 21));
        Assert.Equal(6, P(s, 0, 50));
        Assert.Equal(39, P(s, 1, 22));
        Assert.Equal(6, P(s, 319, 23));
    }

    [GameDataFact]
    public void Nachrichtenfeld_ErhabenerKastenWieOriginal()
    {
        var s = Render();
        // 0x43C38 mit (6, 35, 107, 74, Kante 1, Füllung 2): Schatten (6..107, 35..74) Farbe 6, Feld (4..105, 33..72) Farbe 2,
        // Kanten oben/links Farbe 1, unten/rechts Farbe 0x1D, Punkt (105 | 72) Farbe 0, Punkte (107 | 35) und (6 | 74) Farbe 1.
        Assert.Equal(1, P(s, 4, 33));
        Assert.Equal(1, P(s, 105, 33));
        Assert.Equal(1, P(s, 4, 72));
        Assert.Equal(0x1D, P(s, 105, 34));
        Assert.Equal(0x1D, P(s, 5, 72));
        Assert.Equal(0, P(s, 105, 72));
        Assert.Equal(6, P(s, 106, 36));
        Assert.Equal(6, P(s, 50, 74));
        Assert.Equal(1, P(s, 107, 35));
        Assert.Equal(1, P(s, 6, 74));
        Assert.Equal(1, P(s, 107, 74));
        Assert.Equal(Colors.PanelFill, P(s, 106, 34));
        // Kopf- und Wappenkasten (Kante 0xFF: nur die vier Linien): (234, 35, 274, 75) und (276, 35, 316, 75).
        Assert.Equal(1, P(s, 233, 33));
        Assert.Equal(1, P(s, 232, 34));
        Assert.Equal(0x1D, P(s, 272, 34));
        Assert.Equal(0x1D, P(s, 233, 73));
        Assert.Equal(1, P(s, 275, 33));
        Assert.Equal(0x1D, P(s, 314, 72));
    }

    [GameDataFact]
    public void Kopfzeile_MitSchattenUndJahrMitZiffernbreite()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Move(319, 239);
        var mini = new Assets(TestGameData.Load()).Mini;
        var date = d.Host.View.Game.DateText;
        var split = date.IndexOf("  ", StringComparison.Ordinal);
        var prefix = date[..split];
        var year = date[(split + 2)..];
        // 0x43B1F hängt das Jahr ohne Leerzeichen an, die Zahlenausgabe füllt auf fünf Stellen auf (DGROUP 0x374 = 5,
        // Datei 0x43BC1) – die Lücke ist so breit wie „0“. Text 0x902:0x885 ab x 6, Grundlinie 29, Farbe 0x18, Schatten 0.
        var yearX = 6 + mini.Measure(prefix) + mini.Measure("0");
        var top = CompetitionWidgets.Top(mini, 29);
        var expected = new Surface();
        expected.Clear(255);
        expected.Text(mini, 7, top + 1, prefix, 0);
        expected.Text(mini, yearX + 1, top + 1, year, 0);
        expected.Text(mini, 6, top, prefix, Colors.Yellow);
        expected.Text(mini, yearX, top, year, Colors.Yellow);
        var compared = 0;
        for (var i = 0; i < expected.Pixels.Length; i++)
        {
            if (expected.Pixels[i] == 255)
                continue;
            Assert.True(expected.Pixels[i] == d.Surface.Pixels[i],
                $"Kopfzeile ({i % Surface.Width} | {i / Surface.Width}): erwartet {expected.Pixels[i]}, gezeichnet {d.Surface.Pixels[i]}");
            compared++;
        }
        Assert.True(compared > 100);
    }

    /// <summary>
    /// Infoleiste im Fenster „Saisonende – Ereignisse“ (0x26D9A → 0x43E21 mit 0xFE): ohne Titelleiste kb\20 (Zeile 21 Hintergrund,
    /// Datei 0x43E83), ohne Warnlampen, Achsen der Tabellenkurve ohne Kurve; Titel „Saisonende“ in Farbe 0x1E mit Schatten 0
    /// (Datei 0x26DAA–0x26DDE). Bild pixel_saisonende_ereignisse_spieler2.
    /// </summary>
    [GameDataFact]
    public void Saisonende_InfoleisteOhneLampenMitAchsen()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen; guard++)
        {
            Assert.True(guard < 20000, "Saisonende nicht erreicht");
            d.Advance();
        }
        d.Move(319, 239);
        var s = d.Surface;
        var background = new Assets(TestGameData.Load()).Image(MainMenuScreen.Background);
        for (var x = 0; x < Surface.Width; x += 7)
            Assert.Equal(background.Pixels[21 * background.Width + x], P(s, x, 21));
        for (var i = 0; i < MenuLamps.Count; i++)
            Assert.Equal(Colors.PanelFill, P(s, MenuLamps.X + 2, MenuLamps.Y(i) + 2));
        Assert.Equal(6, P(s, 5, 50));
        Assert.Equal(8, P(s, 10, 70));
        var title = 0;
        for (var y = 0; y < 21; y++)
            for (var x = 100; x < 220; x++)
                if (P(s, x, y) == 0x1E)
                    title++;
        Assert.True(title > 100, $"Titel in Farbe 0x1E: {title} Pixel");
    }
}
