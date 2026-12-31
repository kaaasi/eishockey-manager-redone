namespace EishockeyManager.UI.Tests;

/// <summary>[REMAKE] Eingaben zwischen zwei Bildern, Umschalten des Vollbilds und Stelle des Ordnerdialogs, ohne Fenster geprüft.</summary>
public sealed class FensterBedienungTests
{
    private const char Down = 'D', Up = 'U', Enter = 'E';

    private readonly InputQueue<char> _queue = new();

    /// <summary>Ein Bild; ohne Angabe ist beim Abfragen keine Maustaste gedrückt.</summary>
    private InputFrame<char> Next(bool left = false, bool right = false, bool active = true) => _queue.Next(active, left, right);

    private void Click(MouseButton button, int x, int y)
    {
        _queue.ButtonDown(button, x, y);
        _queue.ButtonUp(button);
    }

    private void Press(char key)
    {
        _queue.KeyDown(key);
        _queue.KeyUp(key);
    }

    private static bool Quiet(InputFrame<char> f) =>
        f is { LeftClick: false, LeftDown: false, RightClick: false, RightDown: false, ClickAt: null, AnyKey: false, Text: "" } && f.Keys.Count == 0;

    // ---- Eingaben ----------------------------------------------------------------------------------

    /// <summary>Die Abfrage je Bild sieht hier zweimal „nicht gedrückt“; der Klick zählt trotzdem, genau einmal und an seiner Stelle.</summary>
    [Theory]
    [InlineData(MouseButton.Left)]
    [InlineData(MouseButton.Right)]
    public void KlickZwischenZweiBildern_WirktGenauEinmal(MouseButton button)
    {
        Click(button, 40, 50);
        var frame = Next();
        var left = button == MouseButton.Left;
        Assert.Equal((left, left, !left, !left), (frame.LeftClick, frame.LeftDown, frame.RightClick, frame.RightDown));
        Assert.Equal((40, 50), frame.ClickAt);
        Assert.True(Quiet(Next()));
        Assert.True(Quiet(Next()));
    }

    [Fact]
    public void TasteZwischenZweiBildern_WirktGenauEinmal()
    {
        Press(Down);
        var frame = Next();
        Assert.True(frame.Pressed(Down));
        Assert.True(frame.AnyKey);
        Assert.False(frame.Pressed(Up));
        Assert.True(Quiet(Next()));
    }

    [Fact]
    public void GehalteneMaustaste_EinKlickUndDauerndGedrueckt()
    {
        _queue.ButtonDown(MouseButton.Left, 1, 2);
        var frame = Next(left: true);
        Assert.True(frame is { LeftClick: true, LeftDown: true });
        for (var i = 0; i < 5; i++)
        {
            frame = Next(left: true);
            Assert.True(frame is { LeftClick: false, LeftDown: true, ClickAt: null });
        }
        _queue.ButtonUp(MouseButton.Left);
        Assert.True(Quiet(Next()));
    }

    /// <summary>Zwei Klicks in einem Bild bleiben zwei; dazwischen ist die Taste ein Bild lang los, wie es die Bildschirme erwarten.</summary>
    [Fact]
    public void DoppelklickInEinemBild_ZweiKlicksMitLoslassenDazwischen()
    {
        Click(MouseButton.Left, 1, 1);
        Click(MouseButton.Left, 2, 2);
        var frames = Enumerable.Range(0, 6).Select(_ => Next()).ToList();
        Assert.Equal([true, false, true, false, false, false], frames.Select(f => f.LeftClick));
        Assert.Equal([true, false, true, false, false, false], frames.Select(f => f.LeftDown));
        Assert.Equal((2, 2), frames[2].ClickAt);
    }

    /// <summary>Ein Bild kennt nur eine Mausstelle: Links und rechts nacheinander sind zwei Bilder.</summary>
    [Fact]
    public void LinksUndRechtsInEinemBild_JederAnSeinerStelle()
    {
        Click(MouseButton.Left, 1, 1);
        Click(MouseButton.Right, 2, 2);
        var clicks = Enumerable.Range(0, 5).Select(_ => Next()).Where(f => f.ClickAt is not null).ToList();
        Assert.Equal([(true, false), (false, true)], clicks.Select(f => (f.LeftClick, f.RightClick)));
        Assert.Equal([(1, 1), (2, 2)], clicks.Select(f => f.ClickAt!.Value));
    }

    [Fact]
    public void Tastenwiederholung_ZaehltNicht()
    {
        for (var i = 0; i < 4; i++)
            _queue.KeyDown(Down);
        Assert.True(Next().Pressed(Down));
        _queue.KeyDown(Down);
        var frame = Next();
        Assert.False(frame.Pressed(Down));
        Assert.True(frame.AnyKey);
        _queue.KeyUp(Down);
        Assert.True(Quiet(Next()));
    }

    /// <summary>Dieselbe Taste zweimal: zwei Bilder. Der Text danach bleibt hinter ihr.</summary>
    [Fact]
    public void GleicheTasteZweimalInEinemBild_ReihenfolgeBleibt()
    {
        _queue.Type('a');
        Press(Enter);
        Press(Enter);
        _queue.Type('b');
        var first = Next();
        var second = Next();
        Assert.Equal(("a", true), (first.Text, first.Pressed(Enter)));
        Assert.Equal(("b", true), (second.Text, second.Pressed(Enter)));
        Assert.True(Quiet(Next()));
    }

    /// <summary>Strg+Enter ganz zwischen zwei Bildern: Beim Abfragen ist Strg schon wieder los.</summary>
    [Fact]
    public void StrgGiltFuerDenAugenblickDesDrueckens()
    {
        _queue.KeyDown(Enter, control: true);
        _queue.KeyUp(Enter);
        Assert.True(Next().PressedWithControl(Enter));
        Press(Enter);
        var frame = Next();
        Assert.True(frame.Pressed(Enter));
        Assert.False(frame.PressedWithControl(Enter));
    }

    [Fact]
    public void KlickOhneEingabefokus_GiltNicht()
    {
        _queue.ButtonDown(MouseButton.Left, 1, 1);
        Assert.True(Quiet(Next(left: true, active: false)));
        Assert.True(Quiet(Next(left: true)));
        _queue.ButtonUp(MouseButton.Left);
        Assert.True(Quiet(Next()));
        Click(MouseButton.Left, 1, 1);
        Assert.True(Next().LeftClick);
    }

    /// <summary>Kommt das Loslassen nie an (z. B. Wechsel zur Anmeldung), bleibt die Taste nicht hängen.</summary>
    [Fact]
    public void FehlendesLoslassen_HaengtNicht()
    {
        _queue.ButtonDown(MouseButton.Left, 1, 1);
        Assert.True(Next(left: true).LeftDown);
        Next();
        Assert.False(Next().LeftDown);
        Click(MouseButton.Left, 1, 1);
        Assert.True(Next().LeftClick);
    }

    /// <summary>Ungeduldige Klicks während des Rechnens treffen nicht den nächsten Bildschirm; Gehaltenes und Text bleiben.</summary>
    [Fact]
    public void NachLangemRechnen_VerfaelltNurBeendetes()
    {
        Click(MouseButton.Left, 1, 1);
        Click(MouseButton.Right, 1, 1);
        Press(Enter);
        _queue.Type('x');
        _queue.KeyDown(Down);
        _queue.ButtonDown(MouseButton.Left, 7, 8);
        _queue.DropCompleted();
        var frame = Next(left: true);
        Assert.True(frame is { LeftClick: true, RightClick: false, ClickAt: (7, 8), Text: "x" });
        Assert.Equal([Down], frame.Keys);
        Assert.True(Next(left: true) is { LeftClick: false, LeftDown: true });
    }

    /// <summary>Das Loslassen einer schon gewerteten Taste gehört nicht zu einem späteren Klick.</summary>
    [Fact]
    public void NachLangemRechnen_LoslassenDesFruehenKlicksBleibt()
    {
        _queue.ButtonDown(MouseButton.Left, 1, 1);
        Assert.True(Next(left: true).LeftClick);
        _queue.ButtonUp(MouseButton.Left);
        Click(MouseButton.Left, 2, 2);
        _queue.DropCompleted();
        Assert.True(Quiet(Next()));
    }

    // ---- Vollbild ----------------------------------------------------------------------------------

    /// <summary>Fenster des Desktop-Programms: Das randlose Vollbild ist so groß wie der Desktop, der seine Auflösung behält.</summary>
    private sealed class FakeWindow(WindowMode mode, bool fullscreen, int width, int height)
    {
        private static readonly (int, int) Desktop = (1920, 1080);

        public bool Fullscreen { get; private set; } = fullscreen;
        public (int Width, int Height) Size { get; set; } = fullscreen ? Desktop : (width, height);

        public bool Frame(bool wanted)
        {
            if (mode.Sync(Fullscreen, wanted, Size.Width, Size.Height) is not { } change)
                return false;
            Fullscreen = change.Fullscreen;
            Size = change.Fullscreen ? Desktop : (change.Width, change.Height);
            return true;
        }
    }

    [Fact]
    public void Vollbild_WechseltDieAufloesungNicht() => Assert.False(WindowMode.SwitchesDisplayMode);

    [Fact]
    public void ZwoelfmalUmschalten_FensterBehaeltSeineGroesse()
    {
        var window = new FakeWindow(new WindowMode(960, 720), fullscreen: false, 960, 720) { Size = (1300, 900) };
        for (var i = 1; i <= 12; i++)
        {
            var wanted = i % 2 == 1;
            Assert.True(window.Frame(wanted));
            Assert.False(window.Frame(wanted)); // im nächsten Bild ist nichts mehr zu tun
            Assert.Equal(wanted ? (1920, 1080) : (1300, 900), window.Size);
        }
    }

    [Fact]
    public void StartImVollbild_DanachStartgroesse()
    {
        var window = new FakeWindow(new WindowMode(960, 720), fullscreen: true, 0, 0);
        Assert.False(window.Frame(true));
        Assert.True(window.Frame(false));
        Assert.Equal((960, 720), window.Size);
    }

    // ---- Ordnerdialog ------------------------------------------------------------------------------

    [Theory]
    [InlineData(500, 200, 960, 720, 600, 400, 680, 360)] // mittig über dem Spiel
    [InlineData(0, 0, 1920, 1080, 900, 600, 510, 240)] // Vollbild
    [InlineData(1500, 700, 960, 720, 900, 600, 1020, 440)] // Fenster ragt rechts unten hinaus: im Arbeitsbereich
    [InlineData(-800, -600, 960, 720, 900, 600, 0, 0)]
    [InlineData(500, 200, 960, 720, 2500, 1200, 0, 0)] // Dialog größer als der Bildschirm: Titelzeile bleibt sichtbar
    public void Ordnerdialog_MittigUeberDemSpiel(int x, int y, int w, int h, int width, int height, int left, int top) =>
        Assert.Equal((left, top), WindowMode.CenterDialog(new Rect(x, y, w, h), width, height, new Rect(0, 0, 1920, 1040)));

    [Fact]
    public void Ordnerdialog_AufDemZweitenBildschirm() =>
        Assert.Equal((-1560, 260), WindowMode.CenterDialog(new Rect(-1440, 160, 960, 720), 1200, 520, new Rect(-1920, 0, 1920, 1080)));
}
