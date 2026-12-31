using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Pfeile und Datumsfarbe der Nachrichtenleiste (em.exe 0x4B5F4). Flächen und Folge der Bilder aus der Nachbildung
/// <c>tools/reverse-engineering/abgleich/r36_bedienung.py</c>.
/// </summary>
public class NachrichtenPfeileTests
{
    private const byte DateRed = 0x11;

    private static (ScreenDriver Driver, GameState Game) Open(int messages)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Finance(game.ActiveManager).WritableInbox.Clear();
        for (var i = 0; i < messages; i++)
            game.Finances.Notify(game.ActiveManager, "Nachricht " + i);
        d.Host.Current!.Enter();
        d.Frame();
        Assert.True(Assert.IsType<MainMenuScreen>(d.Host.Current).NewsBarVisible);
        return (d, game);
    }

    private static void Hold(ScreenDriver d, int x, int y, bool press = false) =>
        d.Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftDown = true; i.LeftClick = press; });

    private static byte[] Region(Surface s, int x, int y, int w, int h) =>
        [.. from row in Enumerable.Range(y, h) from column in Enumerable.Range(x, w) select s.Pixels[row * Surface.Width + column]];

    private static byte[] Sheet(ScreenDriver d, int x, int y, int w, int h)
    {
        var s = new Surface();
        s.Blit(d.Host.Assets.Image(NewsBar.Graphic), new Rect(x, y, w, h), 0, 0);
        return Region(s, 0, 0, w, h);
    }

    /// <summary>▲ x 301 bis 319 und y 209 bis 219, ▼ y 220 bis 229 (0x4B827–0x4B84F); daneben geschieht nichts.</summary>
    [GameDataFact]
    public void Klickflaechen()
    {
        var (d, game) = Open(3);
        var menu = d.Host.Current;
        for (var x = 299; x < 320; x++)
            for (var y = 205; y < 234; y++)
            {
                NewsBar.Open(game);
                d.Click(301, 212); // von der mittleren Nachricht geht es in beide Richtungen
                Assert.Equal(1, NewsBar.Shown(game));
                d.Click(x, y);
                if (d.Host.Current != menu) // Klick auf den Text: Posteingang
                {
                    Assert.False(x > 300 && y is > 208 and < 230);
                    d.Host.Show(menu!);
                    d.Click(MainMenuScreen.ManagerHead.X + 5, MainMenuScreen.ManagerHead.Y + 5);
                    continue;
                }
                var expected = x <= 300 || y is < 209 or > 229 ? 1 : y < 220 ? 0 : 2;
                Assert.True(expected == NewsBar.Shown(game), $"({x} | {y})");
            }
    }

    /// <summary>Gehalten steht der gedrückte Pfeil da, die Nachricht wechselt erst beim Loslassen oder Herausziehen (0x4B852–0x4B944).</summary>
    [GameDataTheory]
    [InlineData(false, 212, false)]
    [InlineData(false, 218, true)]
    [InlineData(true, 220, false)]
    [InlineData(true, 229, true)]
    public void GehaltenerPfeil_IstGedrueckt(bool down, int y, bool dragOut)
    {
        var (d, game) = Open(3);
        d.Click(305, 212);
        var arrow = (X: 303, Y: down ? 219 : 209);
        var pressed = Sheet(d, down ? 36 : 24, 39, 12, 9);
        var released = Region(d.Surface, arrow.X, arrow.Y, 12, 9);
        Assert.NotEqual(pressed, released);

        Hold(d, 305, y, press: true);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(1, NewsBar.Shown(game));
            Assert.Equal(pressed, Region(d.Surface, arrow.X, arrow.Y, 12, 9));
            Hold(d, 305, y);
        }
        if (dragOut)
            Hold(d, 295, y);
        else
            d.Move(305, y);
        Assert.Equal(down ? 2 : 0, NewsBar.Shown(game));
        Assert.Equal(released, Region(d.Surface, arrow.X, arrow.Y, 12, 9));
        Hold(d, 305, y); // zurück auf den Pfeil: ohne neues Drücken nichts
        d.Move(305, y);
        Assert.Equal(down ? 2 : 0, NewsBar.Shown(game));
    }

    /// <summary>Das Datum ist rot, solange ▲ noch zu einer Nachricht führt (nächster Satz des Managers, 0x4B6FB–0x4B73C), sonst schwarz.</summary>
    [GameDataFact]
    public void Datum_RotSolangeEineWeitereFolgt()
    {
        var (d, game) = Open(3);
        bool Red() => Region(d.Surface, 90, 206, 140, 8).Contains(DateRed);
        for (var shown = 2; shown >= 0; shown--)
        {
            Assert.Equal(shown, NewsBar.Shown(game));
            Assert.Equal(shown > 0, Red());
            Assert.Equal(shown == 0, Region(d.Surface, 90, 206, 140, 8).Contains(Colors.Black));
            Assert.DoesNotContain(DateRed, Region(d.Surface, 90, 218, 140, 15)); // der Text bleibt schwarz
            d.Click(305, 212);
        }
        Assert.False(Red());
        d.Click(305, 224);
        d.Move(1, 1);
        Assert.True(Red());
        Assert.False(OpenSingleIsRed());

        static bool OpenSingleIsRed()
        {
            var (single, _) = Open(1);
            return Region(single.Surface, 90, 206, 140, 8).Contains(DateRed);
        }
    }
}
