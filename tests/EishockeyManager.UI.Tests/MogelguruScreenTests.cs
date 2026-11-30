using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Spur kaputt-anzeige (A599/A786): „Der kleine Mogelguru“ wie im Original. Die Zahlen stammen aus den DOSBox-Bildern
/// <c>kaputt_1_mogelguru_ohne_rand.png</c> und <c>kaputt_2_mogelguru_roter_rand.png</c> (Referenz-Repo, Mauszeiger unten ausgenommen);
/// das Template-Matching gegen die Bilder steht im PR (Bildschirmfoto-Ablauf <c>mogelguru</c>).
/// </summary>
public sealed class MogelguruScreenTests
{
    private static (ScreenDriver Driver, Screen Back) Open()
    {
        var d = FlowTests.CreateDriver();
        var back = new TitleScreen(d.Host);
        d.Host.Show(new MogelguruScreen(d.Host, back));
        return (d, back);
    }

    private static int Count(ScreenDriver d, byte color, int rows = 190)
    {
        var n = 0;
        for (var i = 0; i < rows * 320; i++)
            if (d.Surface.Pixels[i] == color)
                n++;
        return n;
    }

    /// <summary>Rahmenphase: drei rote Rechtecke (0,0)–(319,53) nach innen, Überschrift und kleine Zeilen wie im Bild.</summary>
    [GameDataFact]
    public void FirstPhase_DrawsRedFrame_LikeReferenceImage()
    {
        var (d, _) = Open();
        d.Frame();

        Assert.Equal(5091, Count(d, Colors.Red));
        Assert.Equal(918, Count(d, 1));
        Assert.Equal(Colors.Red, d.Surface.Pixels[0]);
        Assert.Equal(Colors.Red, d.Surface.Pixels[53 * 320 + 319]);
        Assert.Equal(Colors.Red, d.Surface.Pixels[2 * 320 + 2]);
        Assert.Equal(Colors.Black, d.Surface.Pixels[54 * 320]);
    }

    /// <summary>Nach 6 BIOS-Takten (20 Bildern) ist der Rahmen aus (Farbe 0), nach 40 wieder rot.</summary>
    [GameDataFact]
    public void Frame_BlinksEverySixBiosTicks()
    {
        var (d, _) = Open();
        d.Frame();
        d.Frames(MogelguruScreen.BlinkFrames);
        Assert.Equal(2883, Count(d, Colors.Red));
        Assert.Equal(Colors.Black, d.Surface.Pixels[0]);

        d.Frames(MogelguruScreen.BlinkFrames);
        Assert.Equal(5091, Count(d, Colors.Red));
    }

    [GameDataFact]
    public void Click_ReturnsToBackScreen()
    {
        var (d, back) = Open();
        d.Frames(5);
        d.Click(160, 120);
        Assert.Same(back, d.Host.Current);
    }

    /// <summary>#1111: der Tastenfall der Rückkehr ([APPROX] A1044, das Original hängt).</summary>
    [GameDataFact]
    public void Key_ReturnsToBackScreen()
    {
        var (d, back) = Open();
        d.Frames(5);
        d.Press(Key.Enter);
        Assert.Same(back, d.Host.Current);
    }
}
