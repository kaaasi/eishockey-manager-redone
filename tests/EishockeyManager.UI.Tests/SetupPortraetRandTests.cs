using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Gelber Rand um das gewählte Feld der Spielvorbereitung, Porträt oder Wappen. [ORIGINAL] Datei 0x28111: oben und unten je eine Linie x 7–42
/// (Porträt) bzw. x 139–174 (Wappen, 132 weiter rechts, 0x28AFD–0x28B06) auf dem schwarzen Rahmen des Felds (y 40 und 79, Zeilenabstand 51);
/// [ABWEICHUNG] die Seiten und Ecken.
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

    private const int Portrait = 5, Crest = 137;

    /// <summary>Gelbe Bildpunkte im Feld samt zwei Punkten Umgebung, bezogen auf die linke obere Ecke (<paramref name="left"/> | 40) der Zeile.</summary>
    private static HashSet<(int X, int Y)> Yellow(ScreenDriver d, int row, int left = Portrait)
    {
        var found = new HashSet<(int, int)>();
        for (var y = -2; y < 42; y++)
            for (var x = -2; x < 42; x++)
                if (d.Surface.Pixels[(40 + row * SetupScreen.SlotPitch + y) * Surface.Width + left + x] == Colors.Yellow)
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

    /// <summary>
    /// Vereinsauswahl: Der Rand wandert zum Wappen (0x28AEB nimmt den alten weg, 0x28B0B zeichnet den neuen), auch bei schon gewähltem Verein;
    /// zurück in der Kopfauswahl liegt er wieder am Porträt.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(3)]
    public void Vereinsauswahl_RandAmWappenStattAmPortraet(int row)
    {
        var d = Setup();
        for (var i = 0; i <= row; i++)
        {
            d.Click(20, 50 + i * SetupScreen.SlotPitch);
            d.Click(SetupScreen.HeadCell(i).X + 5, SetupScreen.HeadCell(i).Y + 5);
            d.Type("M" + i);
            d.Press(Key.Enter);
        }
        var logo = SetupScreen.LogoArea(row);
        d.Click(logo.X + 10, logo.Y + 10);
        Assert.Equal(Closed(), Yellow(d, row, Crest));
        Assert.Empty(Yellow(d, row).Intersect(Closed()));
        d.Click(SetupScreen.ClubCell(5).X + 5, SetupScreen.ClubCell(5).Y + 5);
        Assert.NotNull(((SetupScreen)d.Host.Current!).Setup.Managers[row].ClubIndex);
        Assert.Empty(Yellow(d, row, Crest).Intersect(Closed()));

        d.Click(logo.X + 10, logo.Y + 10); // mit Wappen
        Assert.Superset(Closed(), Yellow(d, row, Crest));
        d.Press(Key.Escape);
        d.Click(20, 50 + row * SetupScreen.SlotPitch);
        Assert.Superset(Closed(), Yellow(d, row));
        Assert.Empty(Yellow(d, row, Crest).Intersect(Closed()));
    }
}
