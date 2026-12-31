namespace EishockeyManager.UI;

/// <summary>Was das Desktop-Programm am Fenster umzustellen hat.</summary>
/// <param name="Fullscreen">Neuer Zustand.</param>
/// <param name="Width">Breite des Fensters außerhalb des Vollbilds.</param>
/// <param name="Height">Höhe des Fensters außerhalb des Vollbilds.</param>
public readonly record struct WindowChange(bool Fullscreen, int Width, int Height);

/// <summary>
/// [REMAKE] Umschalten zwischen Fenster und Vollbild (F11 und Einstellungen). Das Vollbild ist ein randloses Fenster in der Auflösung des
/// Desktops: Die Auflösung des Bildschirms bleibt unberührt, es kann also keine falsche zurückbleiben. Gemerkt wird die Größe des Fensters
/// vor dem Vollbild, damit es danach nicht auf die Startgröße springt.
/// </summary>
public sealed class WindowMode(int startWidth, int startHeight)
{
    /// <summary>Wert für <c>GraphicsDeviceManager.HardwareModeSwitch</c>: kein Wechsel der Bildschirmauflösung.</summary>
    public const bool SwitchesDisplayMode = false;

    private int _width = startWidth, _height = startHeight;

    /// <summary>Vergleicht je Bild den Zustand des Fensters mit der Einstellung; null, wenn nichts zu tun ist.</summary>
    /// <param name="isFullscreen">Zustand des Fensters.</param>
    /// <param name="wanted">Einstellung.</param>
    /// <param name="clientWidth">Breite der Zeichenfläche des Fensters.</param>
    /// <param name="clientHeight">Höhe der Zeichenfläche des Fensters.</param>
    public WindowChange? Sync(bool isFullscreen, bool wanted, int clientWidth, int clientHeight)
    {
        if (isFullscreen == wanted)
            return null;
        if (wanted && clientWidth > 0 && clientHeight > 0)
            (_width, _height) = (clientWidth, clientHeight);
        return new WindowChange(wanted, _width, _height);
    }

    /// <summary>
    /// Linke obere Ecke eines Dialogs mittig über dem Spielfenster, ganz im Arbeitsbereich des Bildschirms (ist er zu groß, an dessen linker
    /// bzw. oberer Kante). Alle Angaben in Bildschirmpixeln.
    /// </summary>
    public static (int X, int Y) CenterDialog(Rect window, int width, int height, Rect workArea) =>
        (Center(window.X, window.W, width, workArea.X, workArea.Right), Center(window.Y, window.H, height, workArea.Y, workArea.Bottom));

    private static int Center(int start, int length, int size, int min, int max) =>
        Math.Max(min, Math.Min(start + (length - size) / 2, max - size));
}
