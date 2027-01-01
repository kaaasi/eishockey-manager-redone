using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Tabellenkurve im Nachrichtenfeld der Infoleiste: Platz nach jedem Spieltag, oben =
/// Platz 1, rechts daneben der aktuelle Platz mit Punkt.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] em.exe Datei 0x445E0 (Aufbau in <c>docs/archiv/analyse/re-meldungen.md</c> §E), Aufruf der Infoleiste Datei
///   0x445A6 mit Ursprung x = 3, Grundwert y = −2. Achsen: senkrecht (X + 2 | Y + 48)–(X + 2 | Y + 71) Farbe 6, waagrecht
///   (X + 3 | Y + 72)–(X + 98 | Y + 72) Farbe 8; sie stehen auch vor dem ersten Spieltag (Video 14:00 vermessen, Bild
///   <c>oberflaeche_0842</c>: senkrecht ab y 46, waagrecht y 70).</item>
/// <item>[ORIGINAL] Schrittweite d = ⌊85 / (n − 1)⌋ (n − 1 = gespielte Spieltage), d = 1 → 2; Punkt k bei x = X + 2 + (k + 1) · d,
///   y = Y + 49 + 2 · p (p = Platz − 1); die Linie beginnt bei (X + 3 | Y + 49 + 2 · p₀). Eigener Verein Farbe 24, Gegner Farbe 7.
///   Im Bild <c>folge06_00000</c> (35 Spieltage, d = 2) endet die gelbe Kurve bei x 75; Achsen und Plätze 3 / 12 stimmen.</item>
/// <item>[ORIGINAL] Platzzahlen (Datei 0x4472E–0x4497B, <see cref="NumberY"/>): Text ab Kurvenende + 2 mit der Grundlinie des Endpunkts; ab
///   Platz 10 nach dem letzten Spieltag (Zähler DGROUP 0x7A9 + Liga &gt; 0x7B6 + Liga) Kurvenende + 1 und 1 Pixel höher. Nachbildung
///   <c>r36_tabellen.py</c> (144 Platzpaare).</item>
/// </list>
/// </remarks>
public static class RankCurve
{
    public const int OriginX = 3, BaseY = -2;
    public const byte VerticalAxisColor = 6, HorizontalAxisColor = 8;

    /// <summary>Schrittweite je Spieltag bei <paramref name="played"/> gespielten Spieltagen. [ORIGINAL] 0x445E0.</summary>
    public static int Step(int played)
    {
        var d = 8500 / Math.Max(1, played) / 100;
        return d == 1 ? 2 : d;
    }

    /// <summary>Y-Lage eines Platzes (1-basiert).</summary>
    public static int Y(int rank, int baseY = BaseY) => baseY + 49 + 2 * (rank - 1);

    /// <summary>Stützpunkte der Kurve in Bildschirmkoordinaten; Punkt 0 ist der Linienanfang (X + 3).</summary>
    public static IReadOnlyList<(int X, int Y)> Points(IReadOnlyList<int> ranks, int originX = OriginX, int baseY = BaseY)
    {
        var points = new List<(int, int)>();
        var d = Step(ranks.Count);
        for (var k = 0; k < ranks.Count; k++)
        {
            var y = Y(ranks[k], baseY);
            if (k == 0)
                points.Add((originX + 3, y));
            points.Add((originX + 2 + (k + 1) * d, y));
        }
        return points;
    }

    public static void DrawAxes(Surface s, int originX = OriginX, int baseY = BaseY)
    {
        s.VLine(originX + 2, baseY + 48, 24, VerticalAxisColor);
        s.HLine(originX + 3, baseY + 72, 96, HorizontalAxisColor);
    }

    /// <summary>Achsen und die Kurven; <paramref name="opponent"/> darf leer sein (kein Verein als Gegner).</summary>
    public static void Draw(Surface s, Assets a, IReadOnlyList<int> own, IReadOnlyList<int>? opponent,
        int originX = OriginX, int baseY = BaseY)
    {
        DrawAxes(s, originX, baseY);
        var (ownY, opponentY) = NumberY(own.Count > 0 ? own[^1] : null, opponent is { Count: > 0 } ? opponent[^1] : null, baseY);
        // [ORIGINAL] Erst die eigene Kurve (Datei 0x44695–0x4472C), darüber die des Gegners (0x44756–0x447ED), dann beide Platzzahlen
        // (0x44897–0x4497B).
        if (own.Count > 0)
            DrawCurve(s, own, Colors.Yellow, originX, baseY);
        if (opponent is { Count: > 0 })
            DrawCurve(s, opponent, Colors.White, originX, baseY);
        if (own.Count > 0)
            DrawNumber(s, a, own, Colors.Yellow, ownY, originX, baseY);
        if (opponent is { Count: > 0 })
            DrawNumber(s, a, opponent, Colors.White, opponentY, originX, baseY);
    }

    /// <summary>
    /// Grundlinien der beiden Platzzahlen. [ORIGINAL] Datei 0x447EF–0x4488F: Liegen sie weniger als 7 Pixel auseinander, rückt eine von beiden
    /// pixelweise weg, bis es 7 sind: beim eigenen Platz 1–4 die untere (der schlechtere Platz) nach unten, sonst die obere (der bessere Platz)
    /// nach oben; bei gleichem Platz immer die eigene.
    /// </summary>
    public static (int Own, int Opponent) NumberY(int? own, int? opponent, int baseY = BaseY)
    {
        var ownY = Y(own ?? 1, baseY);
        var opponentY = Y(opponent ?? 1, baseY);
        if (own is not { } p || opponent is not { } q)
            return (ownY, opponentY);
        var down = p < 5;
        var moveOwn = down ? p >= q : p <= q;
        var shift = down ? 1 : -1;
        while (Math.Abs(ownY - opponentY) < 7)
        {
            if (moveOwn)
                ownY += shift;
            else
                opponentY += shift;
        }
        return (ownY, opponentY);
    }

    private static void DrawCurve(Surface s, IReadOnlyList<int> ranks, byte color, int originX, int baseY)
    {
        var points = Points(ranks, originX, baseY);
        for (var i = 1; i < points.Count; i++)
            LineDrawing.Draw(points[i - 1].X, points[i - 1].Y, points[i].X, points[i].Y, (x, y) => s.Set(x, y, color));
    }

    private static void DrawNumber(Surface s, Assets a, IReadOnlyList<int> ranks, byte color, int numberY, int originX, int baseY)
    {
        var end = Points(ranks, originX, baseY)[^1];
        var near = ranks[^1] > 9 && ranks.Count >= ContractRules.SeasonMatchDays ? 1 : 0;
        CompetitionWidgets.Left(s, a.Mini, end.X + 2 - near, numberY - near, $"{ranks[^1]}.", color);
    }
}
