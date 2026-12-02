using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>ui-rest Teil 3 (R-K2): Farben 18/12/22 der Saisonende-Zeilen gegen die DOSBox-Bilder des Originals.</summary>
public class SeasonEndColorsTests
{
    /// <summary>
    /// [ORIGINAL] Datei 0x4CCB4: Zeichen in Palettenfarbe 18 (Absteiger), 12 (Aufsteiger), 22 (Meister). In den DOSBox-Bildern
    /// <c>file13_14_saisonende_uebersicht</c> und <c>file16_8_saisonende</c> (Referenz-Repo, <c>original/spielstaende/bilder</c>) kommen
    /// genau diese drei Farben außerhalb von Fenster und Text vor: (243 | 0 | 0), (81 | 97 | 16), (48 | 65 | 195).
    /// </summary>
    [GameDataFact]
    public void Palette18_12_22_MatchDosBoxPictures()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var guard = 0;
        while (d.Host.Current is not SeasonEndScreen && guard++ < 20000)
        {
            SquadKeeper.KeepSquads(d.Host.Game!);
            d.Advance();
        }
        Assert.IsType<SeasonEndScreen>(d.Host.Current);
        d.Frame();

        var rgb = d.Surface.Palette.Rgb;
        Assert.Equal(new byte[] { 243, 0, 0 }, rgb.Slice(18 * 3, 3).ToArray());
        Assert.Equal(new byte[] { 81, 97, 16 }, rgb.Slice(12 * 3, 3).ToArray());
        Assert.Equal(new byte[] { 48, 65, 195 }, rgb.Slice(22 * 3, 3).ToArray());
        // #620 (R13GN-03): auch die Indizes selbst müssen im Bild stehen (mit den alten 238/13/151 blieb der Test grün).
        // Nur die Spalten der Zeichen (vor den Vereinsnamen) der drei Ligen, beide Zeilenblöcke.
        var used = SeasonEndScreen.LeagueColumns
            .SelectMany(x => Enumerable.Range(x, SeasonEndScreen.NameOffset))
            .SelectMany(x => Enumerable.Range(SeasonEndScreen.TopRowY - 6, SeasonEndScreen.BottomRowY + 2 * SeasonEndScreen.RowPitch
                - SeasonEndScreen.TopRowY + 6).Select(y => d.Surface.Pixels[y * Surface.Width + x]))
            .ToHashSet();
        Assert.Contains((byte)18, used);
        Assert.Contains((byte)12, used);
        Assert.Contains((byte)22, used);
    }

    /// <summary>
    /// #1130 Teil 2: Wettbewerbsnamen (Zeilen 46/54) und Ligaköpfe (Zeile 136) stehen in Palettenfarbe 30, nicht 7
    /// (<c>file85_01</c>, Referenz-Repo <c>original/spielstaende/bilder</c>).
    /// </summary>
    [GameDataFact]
    public void Subheadings_UseColor30()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var guard = 0;
        while (d.Host.Current is not SeasonEndScreen && guard++ < 20000)
        {
            SquadKeeper.KeepSquads(d.Host.Game!);
            d.Advance();
        }
        Assert.IsType<SeasonEndScreen>(d.Host.Current);
        d.Frame();

        byte[] Band(int y0, int y1) => Enumerable.Range(y0, y1 - y0)
            .SelectMany(y => Enumerable.Range(10, Surface.Width - 20).Select(x => d.Surface.Pixels[y * Surface.Width + x])).ToArray();
        foreach (var (y0, y1) in new[] { (44, 62), (134, 146) })
        {
            var band = Band(y0, y1);
            var heading = band.Count(c => c == SeasonEndScreen.SubheadingColor);
            var old = band.Count(c => c == 7);
            Assert.True(heading > 0 && heading > 3 * old, $"Zeilen {y0}–{y1}: Farbe 30 = {heading}, Farbe 7 = {old}");
        }
    }

    /// <summary>
    /// #1150: Lage von Wettbewerbsnamen (Farbe 30, Zeilen 44–63), Ligaköpfen (Farbe 30, Zeilen 130–145) und Titel (Farbe 7,
    /// Zeilen 4–27) gegen <c>file85_01</c> (Referenz-Repo, <c>original/spielstaende/bilder</c>; Palette gleich, Bild nicht im Repo):
    /// Umrandung und Pixelzahl der Farbe im Band, aus dem Originalbild gemessen. Vorher waren Namen und Ligaköpfe um (1 | 1),
    /// der Titel um (−1 | 1) versetzt (Bildvergleich im Review 2026-12-01-einzelfixe.md).
    /// </summary>
    [GameDataTheory]
    [InlineData(SeasonEndScreen.SubheadingColor, 10, 310, 44, 64, 10, 304, 47, 61, 926)]
    [InlineData(SeasonEndScreen.SubheadingColor, 10, 310, 130, 146, 22, 286, 137, 144, 545)]
    [InlineData(7, 60, 260, 4, 28, 107, 210, 9, 24, 579)]
    public void Headings_PositionsMatchDosBoxPicture(byte color, int x0, int x1, int y0, int y1,
        int left, int right, int top, int bottom, int count)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var guard = 0;
        while (d.Host.Current is not SeasonEndScreen && guard++ < 20000)
        {
            SquadKeeper.KeepSquads(d.Host.Game!);
            d.Advance();
        }
        Assert.IsType<SeasonEndScreen>(d.Host.Current);
        d.Frame();

        var hits = new List<(int X, int Y)>();
        for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
                if (d.Surface.Pixels[y * Surface.Width + x] == color)
                    hits.Add((x, y));
        Assert.Equal(count, hits.Count);
        Assert.Equal((left, right, top, bottom), (hits.Min(h => h.X), hits.Max(h => h.X), hits.Min(h => h.Y), hits.Max(h => h.Y)));
    }
}
