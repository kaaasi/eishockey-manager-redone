using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Gelber Rand um das gewählte Porträt der Spielvorbereitung. [ORIGINAL] Datei 0x28111: oben und unten je eine Linie x 7–42 auf dem schwarzen
/// Rahmen des Felds (y 40 und 79, Zeilenabstand 51); [ABWEICHUNG] die Seiten und Ecken.
/// </summary>
public class SetupPortraetRandTests
{
    private static ScreenDriver Setup()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new SetupScreen(d.Host));
        d.Frame();
        return d;
    }

    /// <summary>Gelbe Bildpunkte im Feld samt zwei Punkten Umgebung, bezogen auf die linke obere Ecke (5 | 40) der Zeile.</summary>
    private static HashSet<(int X, int Y)> Yellow(ScreenDriver d, int row)
    {
        var found = new HashSet<(int, int)>();
        for (var y = -2; y < 42; y++)
            for (var x = -2; x < 42; x++)
                if (d.Surface.Pixels[(40 + row * SetupScreen.SlotPitch + y) * Surface.Width + 5 + x] == Colors.Yellow)
                    found.Add((x, y));
        return found;
    }

    private static HashSet<(int X, int Y)> Closed()
    {
        var rim = new HashSet<(int, int)> { (1, 1), (38, 1), (1, 38), (38, 38) };
        for (var i = 2; i < 38; i++)
            rim.UnionWith([(i, 0), (i, 39), (0, i), (39, i)]);
        return rim;
    }

    [GameDataTheory]
    [InlineData(0)]
    [InlineData(3)]
    public void GewaehltesPortraet_RandRundum(int row)
    {
        var d = Setup();
        for (var i = 0; i <= row; i++)
        {
            d.Click(20, 50 + i * SetupScreen.SlotPitch); // Kopfauswahl, das Feld ist noch leer
            if (i == row)
                Assert.Equal(Closed(), Yellow(d, row));
            d.Click(SetupScreen.HeadCell(i).X + 5, SetupScreen.HeadCell(i).Y + 5); // danach Namenseingabe
            if (i == row)
                Assert.Superset(Closed(), Yellow(d, row));
            d.Type("M" + i);
            d.Press(Key.Enter);
        }
        Assert.Empty(Yellow(d, row).Intersect(Closed())); // ohne Auswahl kein Rand
    }
}
