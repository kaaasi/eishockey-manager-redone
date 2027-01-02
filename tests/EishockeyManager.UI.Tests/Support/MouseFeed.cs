using EishockeyManager.UI;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tests.Support;

/// <summary>Mausereignisse über <see cref="InputQueue{TKey}"/> an den laufenden Bildschirm, wie im Desktop-Programm; Stellen im Raster des Spiels.</summary>
internal sealed class MouseFeed(ScreenDriver driver)
{
    public InputQueue<char> Queue { get; } = new();

    private readonly InputState _input = new();
    private (int X, int Y) _polled;
    private bool _left, _right;

    /// <summary>Meldet ein Ereignis: L/l = links drücken/loslassen, R/r = rechts, M = bewegen.</summary>
    public void Report(char kind, int x, int y)
    {
        _polled = (x, y);
        switch (kind)
        {
            case 'L' or 'R':
                Queue.ButtonDown(kind == 'L' ? MouseButton.Left : MouseButton.Right, x, y);
                break;
            case 'l' or 'r':
                Queue.ButtonUp(kind == 'l' ? MouseButton.Left : MouseButton.Right, (x, y));
                break;
            default:
                Queue.Move(x, y);
                break;
        }
        _left = kind == 'L' || kind != 'l' && _left;
        _right = kind == 'R' || kind != 'r' && _right;
    }

    /// <summary>Ein Bild; ohne <paramref name="draw"/> steht noch das Zwischenbild.</summary>
    public void Frame(bool draw = true)
    {
        _input.Reset();
        Queue.Next(active: true, _left, _right).CopyMouseTo(_input, _polled, at => at);
        driver.Host.Update(_input);
        if (draw)
            driver.Host.Draw(driver.Surface);
    }

    public void Frames(int count)
    {
        for (var i = 0; i < count; i++)
            Frame();
    }
}
