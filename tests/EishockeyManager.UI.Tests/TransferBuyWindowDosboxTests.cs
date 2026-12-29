using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests;

/// <summary>A377, A374: Kauffenster nach DOSBox-Sitzung 2, <c>file40_08</c>.</summary>
public class TransferBuyWindowDosboxTests
{
    [GameDataFact]
    public void BuyWindow_IsLeftOverSquadList_WithoutButtons_AndSolidShadow()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        d.OpenTile("Transfer");
        var screen = Assert.IsType<TransferScreen>(d.Host.Current);
        d.Frame();
        var before = (byte[])d.Surface.Pixels.Clone();
        var index = game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => l.Seller is null && !l.IsFreeAgent);
        var buy = TransferScreen.EntryBuy(index);
        d.Click(buy.X + 5, buy.Y + 2);
        Assert.Equal(TransferDialog.DialogKind.Buy, screen.Dialog?.Kind);
        d.Frame();
        Assert.Equal(new Rect(2, 29, 165, 43), TransferDialog.BuyBox);

        byte At(int x, int y) => d.Surface.Pixels[y * Surface.Width + x];
        // Füllung Index 4 innen, Schatten Index 6 rechts (x 167–168) und unten (y 72–73), äußere Ecken in Füllfarbe
        Assert.Equal(4, At(100, 65));
        Assert.Equal(6, At(167, 40));
        Assert.Equal(6, At(60, 72));
        Assert.NotEqual(6, At(100, 74));
        // Kante x 166 / y 71 (dunkel, Index 29), Schatten bis x 168 / y 73; `file40_08`
        Assert.Equal(29, At(166, 40));
        Assert.Equal(4, At(165, 40));
        Assert.Equal(6, At(167, 40));
        Assert.Equal(29, At(100, 71));
        Assert.Equal(4, At(100, 70));
        Assert.Equal(6, At(100, 72));
        // Die drei äußeren Schattenecken (168 | 31), (4 | 73), (168 | 73) in Füllfarbe Index 4 = (20 | 28 | 32), `file40_08`,
        // `file40_09`; daneben Schatten.
        Assert.Equal(4, At(168, 31));
        Assert.Equal(4, At(4, 73));
        Assert.Equal(4, At(168, 73));
        Assert.Equal(6, At(168, 32));
        Assert.Equal(6, At(5, 73));
        Assert.Equal(6, At(167, 73));
        Assert.Equal(6, At(168, 72));
        Assert.Equal(6, At(166, 73));
        Assert.Equal(6, At(168, 40));
        Assert.NotEqual(6, At(169, 40));
        Assert.NotEqual(6, At(100, 74));
        // obere und linke Linie (36 | 44 | 48) = Index 1; Ecken (2 | 29), (166 | 29), (2 | 71) in Füllfarbe, (166 | 71) schwarz
        Assert.Equal(1, At(100, 29));
        Assert.Equal(1, At(2, 50));
        Assert.Equal(4, At(2, 29));
        Assert.Equal(4, At(166, 29));
        Assert.Equal(4, At(2, 71));
        Assert.Equal(0, At(166, 71));
        // Titel mittig zwischen x 6 und 163, Farbe 10, Schatten 28; Linie (6 | 43)–(163 | 43) (0x490DE, `file40_08`: 0 abweichende Pixel)
        var title = new Surface();
        title.Fill(new Rect(0, 0, 320, 240), 4);
        CompetitionWidgets.Centered(title, d.Host.Assets.Flow, 6, 163, 40, screen.Dialog!.Player!.Name + " kaufen", 10, 28);
        title.HLine(6, 43, 158, 7);
        for (var y = 32; y <= 44; y++)
            for (var x = 4; x <= 164; x++)
                Assert.True(title.Pixels[y * Surface.Width + x] == At(x, y), $"Titel ({x} | {y})");
        // Herkunftszeile unter dem Kader wie ohne Fenster an derselben Stelle (`file40_08`: „von FRANKREICH“, x 7–163, y 211–217)
        d.Move(buy.X + 5, buy.Y + 2);
        var open = (byte[])d.Surface.Pixels.Clone();
        d.Press(Key.Escape);
        d.Move(buy.X + 5, buy.Y + 2);
        Assert.Null(screen.Dialog);
        var white = 0;
        var line = new Surface();
        line.Fill(new Rect(0, 0, 320, 240), 4);
        CompetitionWidgets.Centered(line, d.Host.Assets.Mini, 1, 168, 216, screen.Status!, 7, 0);
        for (var y = 211; y <= 217; y++)
            for (var x = 7; x <= 163; x++)
            {
                Assert.Equal(d.Surface.Pixels[y * Surface.Width + x], open[y * Surface.Width + x]);
                Assert.Equal(line.Pixels[y * Surface.Width + x], open[y * Surface.Width + x]);
                white += open[y * Surface.Width + x] == 7 ? 1 : 0;
            }
        Assert.True(white > 20);
        d.Click(buy.X + 5, buy.Y + 2);
        // keine Knöpfe – auch nicht in der linken oberen Ecke: Bereich (0 | 0)–(60 | 12) wie ohne Fenster
        Assert.Equal(new Rect(0, 0, 0, 0), screen.Dialog!.ConfirmButton);
        for (var y = 0; y <= 12; y++)
            for (var x = 0; x <= 60; x++)
                Assert.True(before[y * Surface.Width + x] == At(x, y), $"Pixel ({x} | {y}) weicht vom Hintergrund ab");
    }

    /// <summary>Hinweiszeile zum Kaderspieler: mittig zwischen x 7 und 155, Grundlinie 216, Farbe 1, Schatten 0 (0x46A70, 0x46A7F, 0x41BD6–0x41BF2).</summary>
    [GameDataFact]
    public void HintLine_HasOwnMarginsAndColor()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Transfer");
        var screen = Assert.IsType<TransferScreen>(d.Host.Current);
        d.Move(60, 41);
        Assert.NotNull(screen.Status);
        var line = new Surface();
        line.Fill(new Rect(0, 0, 320, 240), 4);
        CompetitionWidgets.Centered(line, d.Host.Assets.Mini, 7, 155, 216, screen.Status, 1, 0);
        for (var y = 211; y <= 217; y++)
            for (var x = 7; x <= 163; x++)
                Assert.True(line.Pixels[y * Surface.Width + x] == d.Surface.Pixels[y * Surface.Width + x], $"({x} | {y})");
    }
}
