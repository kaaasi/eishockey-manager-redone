using EishockeyManager.Tests.Support;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „ß“ in den Schriften: Das Original zeichnet ein CP437-ß (0xE1) mit dem Zeichen 0x7F (Tabelle im Grafiksegment 0x06BA, Umsetzung Datei
/// 0x0FC04), seine eigenen Texte und das Remake nehmen 0x7E („~“). Beide Zeichen haben in allen drei Schriften dieselbe Glyphe.
/// </summary>
public class SharpSGlyphTests
{
    [GameDataFact]
    public void Codes7EAnd7F_AreTheSameGlyph()
    {
        var assets = FlowTests.CreateDriver().Host.Assets;
        foreach (var font in new[] { assets.Mini, assets.Flow, assets.Bold })
        {
            Assert.Equal([0x7E], Formats.GameText.Encode("ß"));
            Assert.Equal(font[0x7F].Width, font[0x7E].Width);
            Assert.Equal(font[0x7F].Pixels, font[0x7E].Pixels);
            Assert.Contains(true, font[0x7E].Pixels);
        }
    }
}
