using EishockeyManager.Formats;

namespace EishockeyManager.UI;

public enum FrameStyle
{
    /// <summary>Grau-blauer Rahmen (kb\2, linke Spalte).</summary>
    Gray = 0,

    /// <summary>Orangefarbener Rahmen der Menükacheln (kb\2, rechte Spalte).</summary>
    Orange = 1,
}

/// <summary>Bausteine der Oberfläche, die das Original aus Einzelteilen zusammensetzt.</summary>
public static class Widgets
{
    private const int PieceWidth = 24;
    private const int PieceHeight = 19;

    /// <summary>
    /// Fenster/Rahmen aus den neun Teilen in kb\2 (je 24 × 19 Pixel, Raster 25 × 20):
    /// Reihen 0–8 = oben links, oben, oben rechts, links, Mitte, rechts, unten links, unten, unten rechts.
    /// Ränder und Mitte werden gekachelt. Optional wird das Innere ab <paramref name="fillInset"/> gefüllt.
    /// </summary>
    public static void Frame(Surface s, Assets a, Rect r, FrameStyle style, byte? fill = null, int fillInset = 4)
    {
        var sheet = a.Image(2);
        var col = (int)style * 25;
        Rect Piece(int index, int w = PieceWidth, int h = PieceHeight) => new(col, index * 20, w, h);

        // Mitte
        for (var y = 0; y < r.H; y += PieceHeight)
            for (var x = 0; x < r.W; x += PieceWidth)
                s.Blit(sheet, Piece(4, Math.Min(PieceWidth, r.W - x), Math.Min(PieceHeight, r.H - y)), r.X + x, r.Y + y);

        // Ränder oben/unten
        for (var x = 0; x < r.W; x += PieceWidth)
        {
            var w = Math.Min(PieceWidth, r.W - x);
            s.Blit(sheet, Piece(1, w), r.X + x, r.Y);
            s.Blit(sheet, Piece(7, w), r.X + x, r.Bottom - PieceHeight);
        }

        // Ränder links/rechts
        for (var y = 0; y < r.H; y += PieceHeight)
        {
            var h = Math.Min(PieceHeight, r.H - y);
            s.Blit(sheet, Piece(3, PieceWidth, h), r.X, r.Y + y);
            s.Blit(sheet, Piece(5, PieceWidth, h), r.Right - PieceWidth, r.Y + y);
        }

        // Ecken
        s.Blit(sheet, Piece(0), r.X, r.Y);
        s.Blit(sheet, Piece(2), r.Right - PieceWidth, r.Y);
        s.Blit(sheet, Piece(6), r.X, r.Bottom - PieceHeight);
        s.Blit(sheet, Piece(8), r.Right - PieceWidth, r.Bottom - PieceHeight);

        if (fill is { } color)
            s.Fill(new Rect(r.X + fillInset, r.Y + fillInset, r.W - 2 * fillInset, r.H - 2 * fillInset), color);
    }

    /// <summary>Lampe aus kb\3: grün = bereit, rot = am Zug.</summary>
    public static void Lamp(Surface s, Assets a, int x, int y, bool red) =>
        s.Blit(a.Image(3), new Rect(196, red ? 219 : 225, 6, 6), x, y);

    public const int ButtonWidth = 57;
    public const int ButtonHeight = 12;

    /// <summary>
    /// [ORIGINAL] Grauer Knopf 0x4BFF2 (Overlay 0x120): kb\2 (17 | 179 + 12 · Zustand), 57 × 12, normal oder gedrückt (Datei
    /// 0x4C05E–0x4C08C); die vier Eckpunkte (x, y), (x + 56, y), (x, y + 11), (x + 56, y + 11) bleiben Hintergrund (vorher gelesen,
    /// danach zurückgeschrieben, Datei 0x4C004–0x4C0FF). Beschriftung in Schrift Mini zentriert zwischen x und x + 59 auf der
    /// Grundlinie y + 7, Farbe 0x1D mit Schatten 1, gedrückt nicht versetzt (Datei 0x4C154–0x4C188).
    /// </summary>
    /// <param name="onPress">Der Knopf wirkt schon beim Drücken (<see cref="ButtonFace"/>).</param>
    public static void Button(Surface s, Assets a, int x, int y, string text, bool onPress = false)
    {
        Span<byte> corners = stackalloc byte[4];
        for (var i = 0; i < 4; i++)
            corners[i] = Pixel(s, x + i / 2 * 56, y + i % 2 * 11);
        ButtonFace(s, a, ButtonRect(x, y), transparent: null, onPress);
        for (var i = 0; i < 4; i++)
            s.Set(x + i / 2 * 56, y + i % 2 * 11, corners[i]);
        CompetitionWidgets.Centered(s, a.Mini, x, x + 59, y + 7, text, ButtonTextColor, ButtonTextShadow);
    }

    /// <summary>
    /// Fläche eines grauen Knopfs (57 × 12): meldet ihn an (<see cref="ButtonField"/>) und zeichnet ihn gedrückt, solange er gehalten wird. Alle
    /// grauen Knöpfe gehen hier durch oder durch <see cref="SmallButton"/>.
    /// </summary>
    /// <param name="onPress">Nicht anmelden: Der Knopf wirkt wie die übrigen Flächen beim Drücken und steht nie gedrückt da.</param>
    public static void ButtonFace(Surface s, Assets a, Rect r, int? transparent = 0, bool onPress = false)
    {
        var pressed = !onPress && s.Buttons.Add(r);
        s.Blit(a.Image(2), new Rect(17, pressed ? 191 : 179, ButtonWidth, ButtonHeight), r.X, r.Y, transparent);
    }

    /// <summary>Beschriftung der grauen Knöpfe (0x4BFF2): Farbe 0x1D, Schatten 1.</summary>
    public const byte ButtonTextColor = 0x1D;

    public const byte ButtonTextShadow = 1;

    private static byte Pixel(Surface s, int x, int y) =>
        (uint)x < Surface.Width && (uint)y < Surface.Height ? s.Pixels[y * Surface.Width + x] : (byte)0;

    public static Rect ButtonRect(int x, int y) => new(x, y, ButtonWidth, ButtonHeight);

    public enum Mood { Up, Down, Same }

    /// <summary>Gesicht aus kb\33 (6 × 5): grün = aufwärts, rot = abwärts, gelb = gleich.</summary>
    public static void Smiley(Surface s, Assets a, Mood mood, int x, int y)
    {
        var source = mood switch
        {
            Mood.Up => new Rect(25, 36, 6, 5),
            Mood.Down => new Rect(19, 36, 6, 5),
            _ => new Rect(25, 41, 6, 5),
        };
        s.Blit(a.Image(33), source, x, y, transparent: 4);
    }

    /// <summary>Text mit Schatten (1 Pixel nach rechts unten), wie bei Überschriften im Original.</summary>
    public static void ShadowText(Surface s, BitmapFont font, int centerX, int y, string text, byte color, byte shadow)
    {
        var x = centerX - font.Measure(text) / 2;
        s.Text(font, x + 1, y + 1, text, shadow);
        s.Text(font, x, y, text, color);
    }

    /// <summary>Managerkopf 0–11 aus kb\0 (Zellen 40 × 40 im Raster 41).</summary>
    public static Rect HeadSource(int head) => new(head % 3 * 41, head / 3 * 41, 40, 40);

    public static void Head(Surface s, Assets a, int head, int x, int y) =>
        s.Blit(a.Image(0), HeadSource(head), x, y);

    /// <summary>Vereinslogo (38 × 38) oder nichts, wenn der Verein kein Logo hat.</summary>
    public static void Logo(Surface s, Assets a, int? logoGraphic, int x, int y)
    {
        if (logoGraphic is { } n)
            s.Blit(a.Image(n), x, y);
    }
}
