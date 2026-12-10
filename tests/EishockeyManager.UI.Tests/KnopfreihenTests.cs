using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Graue Knöpfe nach em.exe 0x4BFF2 (Eckpunkte bleiben Hintergrund, Beschriftung Farbe 0x1D mit Schatten 1 zwischen x und x + 59,
/// Grundlinie y + 7) und die Knopfreihe der Tabellen (Datei 0x4F85A–0x4F899: x = 30 + 102 · i, y 164, alle ungedrückt), bestätigt
/// an den DOSBox-Bildern <c>pixel_staerken_*</c> und <c>pixel_tabelle_*</c> (docs/analyse/dosbox-pixel.md).
/// </summary>
public class KnopfreihenTests
{
    private static byte P(Surface s, int x, int y) => s.Pixels[y * Surface.Width + x];

    private static void AssertButton(Surface s, int x, int y, string text)
    {
        // Eckpunkte wie der Hintergrund daneben (dort einfarbig), nicht Farbe 0 aus kb\2.
        foreach (var (cx, cy, nx) in new[] { (x, y, x - 1), (x + 56, y, x + 57), (x, y + 11, x - 1), (x + 56, y + 11, x + 57) })
            Assert.True(P(s, nx, cy) == P(s, cx, cy), $"Eckpunkt ({cx} | {cy}) nicht Hintergrund");
        var mini = new Assets(TestGameData.Load()).Mini;
        var expected = new Surface();
        expected.Clear(255);
        CompetitionWidgets.Centered(expected, mini, x, x + 59, y + 7, text, 0x1D, 1);
        for (var i = 0; i < expected.Pixels.Length; i++)
            if (expected.Pixels[i] != 255)
                Assert.True(expected.Pixels[i] == s.Pixels[i],
                    $"„{text}“ ({i % Surface.Width} | {i / Surface.Width}): erwartet {expected.Pixels[i]}, gezeichnet {s.Pixels[i]}");
    }

    [GameDataFact]
    public void Staerken_KnopfreiheWieOriginal()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Stärken 1. Liga");
        d.Move(319, 239);
        string[] texts = ["Gesamt", "Abwehr", "Sturm"];
        for (var i = 0; i < 3; i++)
            AssertButton(d.Surface, 43 + 80 * i, 212, texts[i]);
    }

    [GameDataFact]
    public void Tabelle_KnopfreiheWieOriginal()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Tabelle 1. Liga");
        d.Move(319, 239);
        string[] texts = ["Heim", "Gesamt", "Auswärts"];
        for (var i = 0; i < 3; i++)
            AssertButton(d.Surface, 30 + 102 * i, 164, texts[i]);
        // Klick auf „Heim“ an der Originallage (x 30) wechselt die Ansicht; die Knöpfe bleiben ungedrückt.
        d.Click(30, 170);
        d.Move(319, 239);
        for (var i = 0; i < 3; i++)
            AssertButton(d.Surface, 30 + 102 * i, 164, texts[i]);
    }

    [GameDataFact]
    public void Taktik_ReiterWieOriginal()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Taktik");
        d.Move(319, 239);
        var s = d.Surface;
        // Erhabener Kasten wie 0x43C38 mit Kante und Füllung = Hintergrund 4: (x0, 38)–(x0 + 21, 49), x0 = 184 + 25 · Reiter
        // (pixel_taktik); Schatten mit abgeschnittenen Ecken.
        for (var b = 0; b < 4; b++)
        {
            var x0 = 184 + 25 * b;
            Assert.Equal(1, P(s, x0 - 1, 36));
            Assert.Equal(1, P(s, x0 - 2, 37));
            Assert.Equal(4, P(s, x0 - 2, 36));
            Assert.Equal(0x1D, P(s, x0 + 19, 37));
            Assert.Equal(0x1D, P(s, x0 - 1, 47));
            Assert.Equal(0, P(s, x0 + 19, 47));
            Assert.Equal(6, P(s, x0 + 20, 38));
            Assert.Equal(4, P(s, x0 + 21, 38));
            Assert.Equal(6, P(s, x0 + 21, 39));
            Assert.Equal(6, P(s, x0, 48));
            Assert.Equal(4, P(s, x0, 49));
            Assert.Equal(4, P(s, x0 + 21, 49));
        }
        // Beschriftung: gewählter Reiter Farbe 0x1E, die anderen 0x1D, Schatten 2 (pixel_taktik).
        Assert.Equal(0x1E, P(s, 193, 39));
        Assert.Equal(2, P(s, 195, 40));
        Assert.Equal(0x1D, P(s, 217, 39));
        Assert.Equal(2, P(s, 218, 40));
    }
}
