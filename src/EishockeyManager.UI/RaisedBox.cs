namespace EishockeyManager.UI;

/// <summary>Erhabener Kasten des Originals (hell oben/links, dunkel unten/rechts, Schatten 2 Pixel rechts unten).</summary>
public static class RaisedBox
{
    /// <summary>
    /// [ORIGINAL] Erhabener Kasten 0x43C38 (x0, y0, x1, y1 einschließlich, Kante, Füllung): Schatten (x0..x1, y0..y1) Farbe 6,
    /// Feld 2 Pixel links oben versetzt in <paramref name="fill"/>, Eckpunkte in <paramref name="edge"/> und (x1 − 2 | y1 − 2)
    /// Farbe 0 (Datei 0x43C4C–0x43D72); Kante 0xFF lässt das weg (Datei 0x43C43). Danach immer die Kantenlinien: oben/links
    /// Farbe 1, unten/rechts Farbe 0x1D (Datei 0x43D75–0x43E15).
    /// </summary>
    public static void Draw(Surface s, int x0, int y0, int x1, int y1, byte edge, byte fill)
    {
        if (edge != 0xFF)
        {
            s.Fill(new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1), 6);
            s.Fill(new Rect(x0 - 2, y0 - 2, x1 - x0 + 1, y1 - y0 + 1), fill);
            s.Set(x0 - 2, y0 - 2, edge);
            s.Set(x1, y0, edge);
            s.Set(x1 - 2, y0 - 2, edge);
            s.Set(x1, y1, edge);
            s.Set(x0, y1, edge);
            s.Set(x0 - 2, y1 - 2, edge);
            s.Set(x1 - 2, y1 - 2, 0);
        }
        s.HLine(x0 - 1, y0 - 2, x1 - x0 - 1, 1);
        s.VLine(x0 - 2, y0 - 1, y1 - y0 - 1, 1);
        s.VLine(x1 - 2, y0 - 1, y1 - y0 - 1, 0x1D);
        s.HLine(x0 - 1, y1 - 2, x1 - x0 - 1, 0x1D);
    }
}
