using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Kleine Unterschiede der Darstellung und der Klickflächen. Erwartungen aus em.exe (Fundstelle je Test), bestätigt an den DOSBox-Bildern
/// (Ablauf <c>pixel-file85</c>: <c>pixel_taktik</c> und <c>pixel_aufstellung</c> pixelgleich; <c>pixel-hauptmenue-kurve</c>).
/// </summary>
public class FundeResteUiTests
{
    private static byte At(Surface s, int x, int y) => s.Pixels[y * Surface.Width + x];

    private static ScreenDriver MainMenu()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        return d;
    }

    // ---- Linie und Tabellenkurve ------------------------------------------------------------------------------------

    /// <summary>[ORIGINAL] 0x11935: Die Stufe folgt erst, wenn der Fehler die volle Länge erreicht (<c>r36_funde_reste.py</c>, Abschnitt 1).</summary>
    [Theory]
    [InlineData(0, 0, 7, 3, "0,0 1,0 2,0 3,1 4,1 5,2 6,2 7,3")]
    [InlineData(7, 3, 0, 0, "7,3 6,3 5,3 4,2 3,2 2,1 1,1 0,0")]
    [InlineData(0, 0, 2, 5, "0,0 0,1 0,2 1,3 1,4 2,5")]
    [InlineData(3, 3, 1, 1, "3,3 2,2 1,1")]
    [InlineData(4, 2, 4, 2, "4,2")]
    public void Linie_StufeErstNachVollerLaenge(int x0, int y0, int x1, int y1, string expected)
    {
        var points = new List<string>();
        LineDrawing.Draw(x0, y0, x1, y1, (x, y) => points.Add($"{x},{y}"));
        Assert.Equal(expected, string.Join(' ', points));
    }

    /// <summary>[ORIGINAL] 0x445E0: Die Kurve des Gegners liegt über der eigenen, beide Platzzahlen über den Kurven.</summary>
    [GameDataFact]
    public void Tabellenkurve_GegnerOben()
    {
        var assets = FlowTests.CreateDriver().Host.Assets;
        var s = new Surface();
        RankCurve.Draw(s, assets, [1, 9, 9, 9], [9, 9, 9, 1]);
        var level = RankCurve.Y(9);
        var step = RankCurve.Step(4);
        for (var x = RankCurve.OriginX + 2 + 2 * step; x <= RankCurve.OriginX + 2 + 3 * step; x++)
            Assert.Equal(Colors.White, At(s, x, level)); // beide Kurven auf Platz 9
        Assert.Equal(Colors.Yellow, At(s, RankCurve.OriginX + 2 + 4 * step, level)); // nur die eigene
    }

    // ---- Nachrichtenleiste, Firmen-Info -----------------------------------------------------------------------------

    /// <summary>[ORIGINAL] Datei 0x4B6C3–0x4B6E8: kb\6 mit 314 × 38 ab (3 | 201); vorher fehlten die Zeilen 237 und 238.</summary>
    [GameDataFact]
    public void Nachrichtenleiste_38Zeilen()
    {
        var assets = FlowTests.CreateDriver().Host.Assets;
        var s = new Surface();
        NewsBar.Draw(s, assets, (Message?)null);
        var expected = new Surface();
        expected.Blit(assets.Image(NewsBar.Graphic), new Rect(0, 30, 314, 8), 3, 231);
        for (var y = 231; y < Surface.Height; y++)
            Assert.True(expected.Pixels.AsSpan(y * Surface.Width, Surface.Width).SequenceEqual(s.Pixels.AsSpan(y * Surface.Width, Surface.Width)), $"Zeile {y}");
    }

    /// <summary>[ORIGINAL] Fenster 0x0B155 mit (30, 90, 290, 150) ohne Kacheln: erhabener Kasten 0x43C38 mit Kanten und Schatten.</summary>
    [GameDataFact]
    public void FirmenInfo_KantenUndSchatten()
    {
        var d = MainMenu();
        var ads = d.Game.Finances.Ads(d.Game.ActiveManager);
        ads.Offers[AdSlotKind.Bande].Clear();
        ads.Offers[AdSlotKind.Bande][1] = new SponsorOffer(AdSlotKind.Bande, 1, 12, 1, 3_454);
        d.OpenTile("Werbung");
        d.Click(AdvertisingScreen.BoardRect(0).X + 2, AdvertisingScreen.BoardRect(0).Y + 2);
        d.Click(AdvertisingScreen.InfoButton.X + 5, AdvertisingScreen.InfoButton.Y + 5);
        Assert.True(Assert.IsType<AdvertisingScreen>(d.Host.Current).ShowsInfo);
        var s = d.Surface;
        Assert.Equal([1, 1, 0x1D, 0x1D, 0], new[] { At(s, 31, 91), At(s, 30, 92), At(s, 288, 92), At(s, 31, 148), At(s, 288, 148) });
        Assert.Equal([0, 0], new[] { At(s, 31, 92), At(s, 287, 147) });
        foreach (var x in new[] { 289, 290 })
            Assert.All(Enumerable.Range(95, 50), y => Assert.Equal(6, At(s, x, y)));
        foreach (var y in new[] { 149, 150 })
            Assert.All(Enumerable.Range(35, 250), x => Assert.Equal(6, At(s, x, y)));
    }

    // ---- Spielvorbereitung ------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Datei 0x28A7E–0x28ACC ohne offenes Fenster: 38 &lt; y &lt; 235, Zeile (y − 38) / 51, höchstens 3; Kopf x &lt; 45, Wappen 136 &lt; x &lt; 178.
    /// Vorher endete ein Feld nach 44 Zeilen, die Lücke traf nichts.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, 39, 0, false)]
    [InlineData(44, 88, 0, false)]
    [InlineData(10, 89, 1, false)]
    [InlineData(137, 139, 1, true)]
    [InlineData(177, 190, 2, true)]
    [InlineData(10, 234, 3, false)]
    [InlineData(45, 60, -1, false)]
    [InlineData(136, 85, -1, true)]
    [InlineData(178, 60, -1, true)]
    [InlineData(10, 38, -1, false)]
    [InlineData(10, 235, -1, false)]
    public void Spielvorbereitung_FelderBisInDieLuecke(int x, int y, int row, bool crest)
    {
        var d = FlowTests.CreateDriver();
        var screen = new SetupScreen(d.Host);
        d.Host.Show(screen);
        d.Frame();
        d.Click(x, y);
        d.Move(1, 1);
        var opened = (byte[])d.Surface.Pixels.Clone();

        var e = FlowTests.CreateDriver();
        e.Host.Show(new SetupScreen(e.Host));
        e.Frame();
        if (row >= 0)
        {
            var area = crest ? SetupScreen.LogoArea(row) : SetupScreen.HeadArea(row);
            e.Click(area.X + 20, area.Y + 20);
        }
        e.Move(1, 1);
        Assert.Equal(e.Surface.Pixels, opened);
        Assert.Equal(row >= 0 ? 1 : 0, screen.Setup.Managers.Count);
    }

    /// <summary>[ORIGINAL] Auch der Rechtsklick in die Lücke leert die Zeile (Datei 0x28B14–0x28B95).</summary>
    [GameDataTheory]
    [InlineData(10)]
    [InlineData(150)]
    public void Spielvorbereitung_RechtsklickInDieLuecke_LeertDieZeile(int x)
    {
        var d = FlowTests.CreateDriver();
        var screen = new SetupScreen(d.Host);
        d.Host.Show(screen);
        d.Frame();
        d.Click(10, 50);
        d.Click(SetupScreen.HeadCell(3).X + 5, SetupScreen.HeadCell(3).Y + 5);
        d.Type("Anna");
        d.Press(Key.Enter);
        Assert.Single(screen.Setup.Managers);
        d.RightClick(60, 86);
        Assert.Single(screen.Setup.Managers);
        d.RightClick(x, 86);
        Assert.Empty(screen.Setup.Managers);
    }

    // ---- Taktik und Aufstellung -------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Wertfelder der Taktik: Fenster 0x0B155 von (x | y) bis (x + 23 | y + 14) in Farbe 4 (Datei 0x47DF2–0x47E20), x 13 und 89 bzw. 152 und 271 (DGROUP
    /// 0x52F2, 0x52F6), y 145 + 16 · Reihe bzw. 102 + 16 · Zeile; eine einzelne Ziffer steht auf der zweiten Stelle.
    /// </summary>
    [GameDataFact]
    public void Taktik_WertfelderMitSchatten()
    {
        var d = MainMenu();
        d.OpenTile("Taktik");
        d.Move(1, 1);
        var s = d.Surface;
        var fields = Enumerable.Range(0, 4).SelectMany(i => new[] { (13, 145 + 16 * i), (89, 145 + 16 * i) })
            .Concat(Enumerable.Range(0, 6).SelectMany(i => new[] { (152, 102 + 16 * i), (271, 102 + 16 * i) })).ToList();
        Assert.Equal(20, fields.Count);
        Assert.All(fields, f =>
        {
            var (x, y) = f;
            Assert.Equal([1, 1, 0x1D, 0x1D, 6, 6], new[]
            {
                At(s, x + 5, y + 1), At(s, x, y + 5), At(s, x + 21, y + 5), At(s, x + 5, y + 12), At(s, x + 23, y + 8), At(s, x + 8, y + 14),
            });
        });
        var zero = d.Host.Assets.Mini.Measure("0");
        var inks = Enumerable.Range(13 + 1, 20).Where(x => Enumerable.Range(147, 9).Any(y => At(s, x, y) == TeamUi.InactiveValueColor)).ToList();
        Assert.Equal(13 + 7 + zero, inks.Min()); // „0“ auf der Einerstelle
    }

    /// <summary>[ORIGINAL] Zeilen „Grundwert“ … in 0x1E (Datei 0x48431–0x4847D), Bilder der Modusfelder 25 Zeilen hoch (Datei 0x480E0–0x4811D).</summary>
    [GameDataFact]
    public void Taktik_BeschriftungUndBilder()
    {
        var d = MainMenu();
        d.OpenTile("Taktik");
        d.Move(1, 1);
        var s = d.Surface;
        Assert.Contains(Enumerable.Range(200, 60), x => At(s, x, 108) == 0x1E);
        Assert.DoesNotContain(Enumerable.Range(200, 60), x => At(s, x, 108) == Colors.White);
        var picture = d.Host.Assets.Image(9);
        foreach (var (i, x, y) in new[] { (0, 13, 39), (1, 41, 90), (2, 152, 54), (3, 248, 54) })
            Assert.True(picture.Pixels.AsSpan(24 * picture.Width + 57 * i, 57).SequenceEqual(s.Pixels.AsSpan((y + 24) * Surface.Width + x, 57)), $"Bild {i}");
    }

    /// <summary>[ORIGINAL] Umschalter kb\9 (0 bzw. 72 | 25), 72 × 15 nach (246 | 225): Zeile 224 gehört dem Hintergrund, der Klick wirkt ab 225.</summary>
    [GameDataTheory]
    [InlineData("Aufstellung")]
    [InlineData("Taktik")]
    public void Umschalter_AbZeile225(string tile)
    {
        var d = MainMenu();
        d.OpenTile(tile);
        d.Move(1, 1);
        var background = d.Host.Assets.Image(MainMenuScreen.Background);
        Assert.True(background.Pixels.AsSpan(224 * background.Width + 246, 72).SequenceEqual(d.Surface.Pixels.AsSpan(224 * Surface.Width + 246, 72)));
        var screen = d.Host.Current;
        d.Click(300, 224);
        Assert.Same(screen, d.Host.Current);
        d.Click(300, 225);
        Assert.NotSame(screen, d.Host.Current);
    }

    /// <summary>
    /// [ORIGINAL] Aufstellung: „1.“ … „TW“ in Farbe 2 ab x 251 auf Grundlinie 36 + 42 · Block (Datei 0x40580–0x405AF), Rückennummern zweistellig ab
    /// x + 4 (Datei 0x405C7–0x4073E): Eine einzelne Ziffer steht rechts.
    /// </summary>
    [GameDataFact]
    public void Aufstellung_BlockbeschriftungUndEinzelneZiffer()
    {
        var d = MainMenu();
        d.OpenTile("Aufstellung");
        d.Move(1, 1);
        var s = d.Surface;
        for (var b = 0; b < 5; b++)
        {
            var rows = Enumerable.Range(20 + 42 * b, 24).Where(y => Enumerable.Range(251, 5).Any(x => At(s, x, y) == TeamUi.BlockLabelColor)).ToList();
            Assert.Equal((32 + 42 * b, 36 + 42 * b), (rows.Min(), rows.Max()));
        }
        var club = d.Game.Clubs[d.Game.ActiveManager.ClubIndex];
        var digit = d.Host.Assets.Mini.Measure("0");
        var single = LineupSlot.All.Where(slot => club.Lineup[slot] is { Number: < 10 }).ToList();
        Assert.NotEmpty(single);
        Assert.All(single, slot =>
        {
            var r = LineupScreen.SlotButton(slot);
            Assert.All(Enumerable.Range(r.X + 4, digit - 1), x => Assert.NotEqual(Colors.White, At(s, x, r.Y + 5)));
            Assert.Contains(Enumerable.Range(r.X + 4 + digit, digit), x => At(s, x, r.Y + 7) == Colors.White || At(s, x, r.Y + 5) == Colors.White);
        });
    }

    // ---- Markierungslinien ------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Ein Klick in die Spielerliste löscht ihre Markierungslinien, bevor ein Fenster aufgeht (Hinweiszeile 0x41683, Datei 0x4173B–0x417C3), danach
    /// stehen sie wieder unter der Maus. Vorher blieben sie in der Transferliste unter dem Fenster stehen.
    /// </summary>
    [GameDataTheory]
    [InlineData("Transfer", false)]
    [InlineData("Transfer", true)]
    [InlineData("Verträge", true)]
    [InlineData("Aufstellung", true)]
    public void Spielerliste_KeineMarkierungUnterDemFenster(string tile, bool right)
    {
        var d = MainMenu();
        var club = d.Game.Clubs[d.Game.ActiveManager.ClubIndex];
        club.SortedPlayers.ElementAt(14).SetUnsolicitedOffer(d.Game.Clubs.First(c => c != club)); // der Linksklick öffnet das Angebotsfenster
        d.OpenTile(tile);
        const int y = 29 + 6 * 14 + 2;
        d.Move(40, y);
        d.Move(40, y);
        int Marked() => Enumerable.Range(0, Surface.Height).Count(row => Enumerable.Range(7, 140).All(x => At(d.Surface, x, row) == TeamUi.HoverColor));
        Assert.Equal(2, Marked());
        var without = MarkedRows(d);
        if (right)
            d.RightClick(40, y);
        else
            d.Click(40, y);
        d.Frame();
        Assert.DoesNotContain(without, row => Enumerable.Range(7, 140).Count(x => At(d.Surface, x, row) == TeamUi.HoverColor) > 60);

        static List<int> MarkedRows(ScreenDriver d) =>
            [.. Enumerable.Range(0, Surface.Height).Where(row => Enumerable.Range(7, 140).All(x => At(d.Surface, x, row) == TeamUi.HoverColor))];
    }
}
