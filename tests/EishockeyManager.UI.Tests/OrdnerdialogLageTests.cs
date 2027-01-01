using EishockeyManager.Desktop;
using EishockeyManager.UI;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Lage des Ordnerdialogs unter Windows. Der nachgestellte Dialog durchläuft die unter Windows 11 gemessenen Schritte: unsichtbar angelegt,
/// aktiviert, noch unsichtbar auf eine andere Größe (und mit gemerkter Lage an eine andere Stelle) gesetzt, dann angezeigt.
/// </summary>
public class OrdnerdialogLageTests
{
    private static readonly Rect Screen1080 = new(0, 0, 1920, 1080);
    private static readonly Rect WorkArea = new(0, 0, 1920, 1032);
    private static readonly Rect GameWindow = new(708, 281, 960, 720); // Mitte 1188 | 641 wie bei der Messung

    /// <summary>Dialogfenster, das jede Änderung meldet wie der Hook, auch die durch das Zurechtrücken selbst.</summary>
    private sealed class FakeDialog(Rect game, Rect workArea)
    {
        private readonly DialogPlacement _placement = new(game);

        public Rect Bounds { get; private set; } = new(0, 0, 664, 510);
        public bool Visible { get; private set; }
        public bool Maximized { get; set; }
        public long Now { get; set; } = 5000;
        public int Moves { get; private set; }
        public Func<Rect, Rect>? AfterMove { get; set; }

        public void Notify() => _placement.Changed(
            () => new DialogState(Bounds, workArea, Visible, Maximized),
            (x, y) =>
            {
                Moves++;
                var moved = Bounds with { X = x, Y = y };
                Set(AfterMove?.Invoke(moved) ?? moved);
            },
            Now);

        public void Set(Rect bounds)
        {
            Bounds = bounds;
            Notify();
        }

        public void Show()
        {
            Visible = true;
            Notify();
        }

        public void UserMovesTo(int x, int y)
        {
            _placement.Release();
            Set(Bounds with { X = x, Y = y });
        }
    }

    private static FakeDialog Open(Rect game, Rect second, Rect? workArea = null)
    {
        var dialog = new FakeDialog(game, workArea ?? WorkArea);
        dialog.Notify(); // erste Aktivierung
        dialog.Now += 700;
        dialog.Set(second);
        dialog.Now += 100;
        dialog.Show();
        return dialog;
    }

    [Theory]
    [InlineData(false, 19, 2, 625, 390, 875, 446)] // gemerkte Lage
    [InlineData(false, 856, 386, 960, 540, 708, 371)] // ohne gemerkte Lage, nur andere Größe
    [InlineData(true, 19, 2, 625, 390, 647, 345)]
    [InlineData(true, 856, 386, 960, 540, 480, 270)]
    public void MittigNachZweitemSetzenDurchWindows(bool fullscreen, int x, int y, int width, int height, int left, int top)
    {
        var dialog = Open(fullscreen ? Screen1080 : GameWindow, new Rect(x, y, width, height));
        Assert.Equal(new Rect(left, top, width, height), dialog.Bounds);
    }

    /// <summary>Die Lage stimmt schon, bevor der Dialog erscheint; er springt nicht vor den Augen des Nutzers.</summary>
    [Fact]
    public void VorDemAnzeigenSchonMittig()
    {
        var dialog = new FakeDialog(GameWindow, WorkArea);
        dialog.Notify();
        dialog.Set(new Rect(19, 2, 625, 390));
        var moves = dialog.Moves;
        Assert.Equal((875, 446), (dialog.Bounds.X, dialog.Bounds.Y));
        dialog.Show();
        Assert.Equal(moves, dialog.Moves);
    }

    [Fact]
    public void ZweitesSetzenErstNachDemAnzeigen()
    {
        var dialog = Open(GameWindow, new Rect(0, 0, 664, 510));
        dialog.Now += 500;
        dialog.Set(new Rect(19, 2, 625, 390));
        Assert.Equal((875, 446), (dialog.Bounds.X, dialog.Bounds.Y));
    }

    [Fact]
    public void SpielAmRand_DialogGanzImArbeitsbereich()
    {
        var dialog = Open(new Rect(1500, 700, 960, 720), new Rect(19, 2, 960, 540));
        Assert.Equal(new Rect(960, 492, 960, 540), dialog.Bounds);
    }

    [Theory]
    [InlineData(100)] // gleich nach dem Erscheinen
    [InlineData(60000)]
    public void VomNutzerVerschoben_BleibtDort(int after)
    {
        var dialog = Open(GameWindow, new Rect(19, 2, 625, 390));
        dialog.Now += after;
        dialog.UserMovesTo(40, 50);
        Assert.Equal((40, 50), (dialog.Bounds.X, dialog.Bounds.Y));
        dialog.Set(new Rect(60, 70, 700, 500));
        Assert.Equal(new Rect(60, 70, 700, 500), dialog.Bounds);
    }

    /// <summary>Verschieben ohne Ziehen (Windows + Pfeiltaste) meldet keinen Beginn; nach dem Öffnen greift niemand mehr ein.</summary>
    [Fact]
    public void NachDemOeffnenKeinEingriffMehr()
    {
        var dialog = Open(GameWindow, new Rect(19, 2, 625, 390));
        dialog.Now += DialogPlacement.SettleMilliseconds + 1;
        dialog.Set(new Rect(0, 0, 960, 1032));
        Assert.Equal(new Rect(0, 0, 960, 1032), dialog.Bounds);
    }

    [Fact]
    public void LangeUnsichtbar_ZaehltNichtAlsGeoeffnet()
    {
        var dialog = new FakeDialog(GameWindow, WorkArea);
        dialog.Notify();
        dialog.Now += 30000;
        dialog.Set(new Rect(19, 2, 625, 390));
        Assert.Equal((875, 446), (dialog.Bounds.X, dialog.Bounds.Y));
    }

    [Fact]
    public void Maximiert_BleibtMaximiert()
    {
        var dialog = new FakeDialog(GameWindow, WorkArea) { Maximized = true };
        dialog.Set(new Rect(-8, -8, 1936, 1048));
        dialog.Show();
        Assert.Equal(0, dialog.Moves);
    }

    /// <summary>Die Frist läuft auch maximiert: Wer den Dialog gleich wiederherstellt, findet ihn mittig, nach dem Öffnen dort, wo Windows ihn hinsetzt.</summary>
    [Theory]
    [InlineData(500, 838, 391)]
    [InlineData(60000, 40, 50)]
    public void MaximiertGeoeffnet_Wiederhergestellt(int after, int x, int y)
    {
        var dialog = new FakeDialog(GameWindow, WorkArea) { Maximized = true };
        dialog.Set(new Rect(-8, -8, 1936, 1048));
        dialog.Show();
        dialog.Now += after;
        dialog.Maximized = false;
        dialog.Set(new Rect(40, 50, 700, 500));
        Assert.Equal(new Rect(x, y, 700, 500), dialog.Bounds);
    }

    /// <summary>Beim Wechsel auf einen Bildschirm mit anderer Skalierung ändert Windows während des Verschiebens die Größe.</summary>
    [Fact]
    public void AndereSkalierung_MittigMitNeuerGroesse()
    {
        var dialog = new FakeDialog(GameWindow, WorkArea) { AfterMove = moved => moved with { W = 960, H = 540 } };
        dialog.Notify();
        Assert.Equal(new Rect(708, 371, 960, 540), dialog.Bounds);
    }

    /// <summary>Nimmt Windows die Lage nicht an, endet das Zurechtrücken trotzdem.</summary>
    [Fact]
    public void LageNichtAngenommen_KeineEndlosschleife()
    {
        var dialog = new FakeDialog(GameWindow, WorkArea) { AfterMove = moved => moved with { X = 0, Y = 0 } };
        dialog.Notify();
        Assert.InRange(dialog.Moves, 1, 10);
    }
}
