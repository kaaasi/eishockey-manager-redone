namespace EishockeyManager.UI;

/// <summary>Schräge Linie des Originals (Tabellenkurve, Kursverlauf).</summary>
public static class LineDrawing
{
    /// <summary>
    /// [ORIGINAL] Linie von (x0 | y0) nach (x1 | y1), beide Enden eingeschlossen (Datei 0x13243 → 0x11935): Der Fehler beginnt bei 0, je Schritt auf
    /// der längeren Achse kommt die kürzere Strecke dazu, und erst wenn er die längere erreicht, folgt die Stufe – später als bei Bresenham mit
    /// halbem Startfehler. Gleich lange Strecken laufen senkrecht. Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 1.
    /// </summary>
    /// <param name="set">Zeichnet einen Punkt; der Aufrufer schneidet ab.</param>
    public static void Draw(int x0, int y0, int x1, int y1, Action<int, int> set)
    {
        int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0);
        int sx = x1 >= x0 ? 1 : -1, sy = y1 >= y0 ? 1 : -1;
        var (x, y) = (x0, y0);
        set(x, y);
        var flat = dy < dx;
        var (length, step) = flat ? (dx, dy) : (dy, dx);
        for (int i = 0, error = 0; i < length; i++)
        {
            error += step;
            var turn = error >= length;
            if (turn)
                error -= length;
            if (flat || turn)
                x += sx;
            if (!flat || turn)
                y += sy;
            set(x, y);
        }
    }
}
