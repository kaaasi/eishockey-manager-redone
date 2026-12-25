using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Bewegung beim Aufdecken der DEB-Pokal-Auslosung. [ORIGINAL] em.exe Datei 0x33E5E: Pause, zehn Schritte je Strahlrücklauf, in denen der grüne
/// Streifen nach unten aus dem Feld gleitet, Pause; nach einem Klick ein Platz je Bild.
/// </summary>
public class DebCupAufdeckBewegungTests
{
    private const int Pause = 43, Slide = 10;

    private static (ScreenDriver, DebCupDrawLiveScreen) Live()
    {
        var d = DebCupDrawFlowTests.StartStoppingAtDraw();
        d.Click(DebCupDrawLiveScreen.YesButton.X + 5, DebCupDrawLiveScreen.YesButton.Y + 3);
        return (d, Assert.IsType<DebCupDrawLiveScreen>(d.Host.Current));
    }

    /// <summary>Bild der Auslosung ohne Bewegung: aufgedeckt sind die ersten <paramref name="open"/> Plätze der Reihenfolge.</summary>
    private static byte[] Board(ScreenDriver d, DebCupDrawLiveScreen screen, int open)
    {
        var draw = d.Game.Cups.DebCup!.Draw;
        var slots = new int?[draw.Count];
        foreach (var slot in screen.Order.Take(open))
            slots[slot] = draw[slot];
        var s = new Surface();
        DebCupDrawScreen.DrawBoard(s, d.Host.Assets, d.Game, slots);
        return s.Pixels;
    }

    /// <summary>Erwartetes Bild: Zeilen 0 … step des Felds mit Namen, darunter die oberen Zeilen des Streifens.</summary>
    private static byte[] Sliding(ScreenDriver d, DebCupDrawLiveScreen screen, int index, int step)
    {
        var pixels = Board(d, screen, index);
        var open = Board(d, screen, index + 1);
        var strip = d.Host.Assets.Image(DebCupDrawScreen.StripGraphic);
        var (x, y) = DebCupDrawScreen.SlotPosition(screen.Order[index], screen.Order.Count);
        for (var row = 0; row < 10; row++)
            for (var column = 0; column < 120; column++)
                pixels[(y + row) * Surface.Width + x + column] = row <= step
                    ? open[(y + row) * Surface.Width + x + column]
                    : strip.Pixels[(row - step - 1) * strip.Width + column];
        return pixels;
    }

    /// <summary>Die ersten beiden Plätze Bild für Bild, ohne weiteren Zufallszug.</summary>
    [GameDataFact]
    public void JederPlatz_PauseBewegungPause()
    {
        var (d, screen) = Live();
        var random = d.Game.OriginalRandom.Capture();
        for (var index = 0; index < 2; index++)
        {
            for (var frame = 0; frame < Pause + Slide + Pause; frame++)
            {
                Assert.Equal(index, screen.Revealed);
                var expected = frame < Pause ? Board(d, screen, index)
                    : frame < Pause + Slide ? Sliding(d, screen, index, frame - Pause)
                    : Board(d, screen, index + 1);
                Assert.True(expected.AsSpan().SequenceEqual(d.Surface.Pixels), $"Platz {index}, Bild {frame}");
                d.Frame();
            }
        }
        Assert.Equal(2, screen.Revealed);
        Assert.Equal(random, d.Game.OriginalRandom.Capture());
    }

    /// <summary>
    /// Klick (0x34591), Rechtsklick oder Taste: Der laufende Platz bewegt sich zu Ende, danach kommt je Bild einer, dann „TASTE DRÜCKEN“; das Endbild ist
    /// das der fertigen Ziehung.
    /// </summary>
    [GameDataTheory]
    [InlineData("links", 0)]
    [InlineData("links", Pause + 4)]
    [InlineData("rechts", Pause + 4)]
    [InlineData("Taste", Pause + Slide + 20)]
    public void Klick_LaufenderPlatzZuEnde_DannJeBildEiner(string input, int after)
    {
        var (d, screen) = Live();
        d.Frames(after);
        if (input == "Taste")
            d.Press(Key.Enter);
        else if (input == "rechts")
            d.RightClick(160, 5);
        else
            d.Click(160, 5);
        for (var frame = after + 1; frame < Pause + Slide + Pause; frame++)
        {
            Assert.Equal(0, screen.Revealed);
            d.Frame();
        }
        for (var open = 1; open < DebCup.Teams; open++)
        {
            Assert.Equal((open, DebCupDrawLiveScreen.Phase.Reveal), (screen.Revealed, screen.Current));
            Assert.Equal(Board(d, screen, open), d.Surface.Pixels);
            d.Frame();
        }
        Assert.Equal(DebCupDrawLiveScreen.Phase.Done, screen.Current);
        Assert.Equal(Board(d, screen, DebCup.Teams), d.Surface.Pixels);
        d.Frames(5);
        Assert.Same(screen, d.Host.Current); // wartet auf die Taste
        d.Click(160, 5);
        Assert.IsType<DebCupGamesScreen>(d.Host.Current);
    }

    /// <summary>Ohne Eingabe läuft die Auslosung in gleichem Takt durch; der Hinweis kommt erst nach der letzten Pause (0x3413E).</summary>
    [GameDataFact]
    public void OhneEingabe_LetzterPlatzUndHinweis()
    {
        var (d, screen) = Live();
        var last = DebCup.Teams - 1;
        d.Frames(last * (Pause + Slide + Pause) + Pause + 3);
        Assert.Equal(last, screen.Revealed);
        Assert.Equal(Sliding(d, screen, last, 3), d.Surface.Pixels); // noch ohne „TASTE DRÜCKEN“
        d.Frames(Slide - 3 + Pause - 1);
        Assert.Equal(DebCupDrawLiveScreen.Phase.Reveal, screen.Current);
        d.Frame();
        Assert.Equal(DebCupDrawLiveScreen.Phase.Done, screen.Current);
        Assert.Equal(Board(d, screen, DebCup.Teams), d.Surface.Pixels);
    }
}
