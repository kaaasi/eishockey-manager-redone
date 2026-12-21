using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Lage der Zahlenspalten, Kopfzeilen und Vereinszeilen wie in den DOSBox-Bildern <c>pixel_aufstellung</c>,
/// <c>pixel_vertraege</c>, <c>pixel_transfer</c>, <c>pixel_paarungen_*</c> und <c>pixel_tabelle_*</c>
/// (docs/analyse/dosbox-pixel.md). Geprüft wird die rechte Kante der Schrift je Spalte, unabhängig vom Wert.
/// </summary>
public class ZahlenspaltenTests
{
    private const int FirstRowY = 29;
    private const int RowPitch = 6;

    private static byte P(Surface s, int x, int y) => s.Pixels[y * Surface.Width + x];

    /// <summary>Rechteste Spalte mit Schrift (≠ Hintergrund links der Spalte) in Zeile <paramref name="row"/>, x0 … x1.</summary>
    private static int? RightInk(Surface s, int row, int x0, int x1)
    {
        var y0 = FirstRowY + RowPitch * row;
        var background = P(s, x0, y0 + 5);
        for (var x = x1; x >= x0; x--)
            for (var y = y0; y < y0 + 5; y++)
                if (P(s, x, y) != background)
                    return x;
        return null;
    }

    private static void AssertColumns(Surface s, (int X0, int X1, int Edge, int? GoalieEdge)[] columns, int rows, Func<int, bool> isGoalie)
    {
        var checkedCells = 0;
        for (var row = 0; row < rows; row++)
            foreach (var (x0, x1, edge, goalieEdge) in columns)
                if (RightInk(s, row, x0, x1) is { } ink)
                {
                    var expected = isGoalie(row) && goalieEdge is { } g ? g : edge;
                    Assert.True(ink == expected, $"Zeile {row}, Spalte {x0}–{x1}: rechte Kante {ink}, erwartet {expected}");
                    checkedCells++;
                }
        Assert.True(checkedCells > rows, "zu wenige Zellen mit Schrift");
    }

    private static ScreenDriver Open(string tile)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile(tile);
        d.Move(319, 239);
        return d;
    }

    private static int SquadSize(ScreenDriver d) => d.Host.View.Game.Clubs[d.Host.View.Game.Managers[0].ClubIndex].Players.Count;

    private static Func<int, bool> Goalies(ScreenDriver d)
    {
        var game = d.Host.View.Game;
        var rows = Screens.Team.TeamUi.Rows(game.Clubs[game.Managers[0].ClubIndex]);
        return row => row < rows.Count && rows[row].Role == Formats.PlayerRole.Goalkeeper;
    }

    [GameDataFact]
    public void Aufstellung_SpaltenWieOriginal()
    {
        var d = Open("Aufstellung");
        // pixel_aufstellung: SP 101, Kondition/Technik/Form 115/127/139, TO 151 („-“ 150), 2m 164, 5m 176, E 230.
        AssertColumns(d.Surface,
            [(90, 103, 101, null), (104, 117, 115, null), (118, 129, 127, null), (130, 141, 139, null), (142, 153, 151, 150),
             (155, 166, 164, null), (168, 180, 176, null), (219, 233, 230, null)],
            SquadSize(d), Goalies(d));
        // Kopfzeile „NR“ ab x 7, Linien x 7–232 auf y 25 und 209.
        var s = d.Surface;
        Assert.NotEqual(P(s, 7, 22), P(s, 6, 22));
        foreach (var y in new[] { 25, 209 })
        {
            Assert.NotEqual(P(s, 7, y), P(s, 6, y));
            Assert.Equal(P(s, 7, y), P(s, 232, y));
            Assert.NotEqual(P(s, 232, y), P(s, 233, y));
        }
        Assert.NotEqual(P(s, 100, 209), P(s, 100, 210));
    }

    [GameDataFact]
    public void Vertraege_SpaltenWieOriginal()
    {
        var d = Open("Verträge");
        // pixel_vertraege: SP 90, Stärke 104, TO 116 („-“ 115), E 168, Wert 258.
        AssertColumns(d.Surface,
            [(80, 92, 90, null), (95, 106, 104, null), (108, 118, 116, 115), (160, 170, 168, null), (220, 260, 258, null)],
            SquadSize(d), Goalies(d));
    }

    [GameDataFact]
    public void Transfer_SpaltenWieOriginal()
    {
        var d = Open("Transfer");
        // pixel_transfer: SP 90, Kondition/Technik/Form 104/116/128, TO 140 („-“ 139), E 152; Kopfzeile auf y 19.
        AssertColumns(d.Surface,
            [(80, 92, 90, null), (94, 106, 104, null), (108, 118, 116, null), (120, 130, 128, null), (132, 142, 140, 139),
             (144, 154, 152, null)],
            SquadSize(d), Goalies(d));
        var s = d.Surface;
        var top = Enumerable.Range(17, 6).First(y => Enumerable.Range(7, 12).Any(x => P(s, x, y) != P(s, 60, y)));
        Assert.Equal(19, top);
        Assert.NotEqual(P(s, 7, 25), P(s, 6, 25));
    }

    [GameDataFact]
    public void Paarungen_HeimvereinZentriertBis160()
    {
        var d = Open("Paarungen 1. Liga");
        var screen = Assert.IsType<LeaguePairingsScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        var flow = new Assets(TestGameData.Load()).Flow;
        var page = screen.Page!;
        Assert.NotEmpty(page.Rows);
        for (var k = 0; k < page.Rows.Count; k++)
        {
            // [ORIGINAL] Datei 0x4ED24: Heimverein zwischen x 0 und 0xA0.
            var expected = new Surface();
            expected.Clear(255);
            var y = LeaguePairingsScreen.FirstBaseline + LeaguePairingsScreen.RowPitch * k;
            CompetitionWidgets.Centered(expected, flow, 0, 160, y, game.Clubs[page.Rows[k].Home].Name, 1, null);
            var ink = 0;
            for (var i = 0; i < expected.Pixels.Length; i++)
                if (expected.Pixels[i] != 255)
                {
                    ink++;
                    Assert.True(d.Surface.Pixels[i] != 4, $"Zeile {k}: ({i % Surface.Width} | {i / Surface.Width}) ohne Schrift");
                }
            Assert.True(ink > 0);
        }
    }

    [GameDataFact]
    public void Tabelle_ComputervereineInFarbe30()
    {
        var d = Open("Tabelle 1. Liga");
        var s = d.Surface;
        // [ORIGINAL] Datei 0x4FB9D: Zeilenfarbe 0x1E, Vereine der Manager 0x18 (pixel_tabelle_1liga: 6 Bit (48, 60, 56)).
        var counts = new int[256];
        for (var y = 69; y <= 151; y++)
            for (var x = 33; x <= 298; x++)
                counts[P(s, x, y)]++;
        Assert.Equal(0, counts[Colors.White]);
        Assert.True(counts[Colors.TileBackground] > 500, $"Farbe 30: {counts[Colors.TileBackground]} Pixel");
    }
}
