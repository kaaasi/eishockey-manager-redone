using System.Text.RegularExpressions;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Screens.Statistics;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// [ORIGINAL] Graue Knöpfe wirken beim Loslassen auf dem Knopf, Herausziehen bricht ab (em.exe Datei 0x4BEBD, <see cref="ButtonField"/>).
/// </summary>
public sealed class KnoepfeLoslassenTests
{
    private const int HoldFrames = 3;

    private static readonly Rect Button = Widgets.ButtonRect(20, 30);

    // ---- Baustein ----------------------------------------------------------------------------------

    /// <summary>Zeichnet einen Knopf und merkt die Klicks, die ankommen; <c>Host.Show</c> braucht keine Originaldaten.</summary>
    private sealed class ProbeScreen(ScreenHost host, params Rect[] buttons) : Screen(host)
    {
        public List<(int X, int Y)> Clicks { get; } = [];

        /// <summary>Alle Klicks in ihrer Reihenfolge, rechte mit „r“.</summary>
        public List<string> Order { get; } = [];
        public int RightClicks { get; private set; }
        public int Others { get; private set; }
        public int Cancelled { get; private set; }
        public int DownFrames { get; private set; }
        public Rect? Pressed { get; private set; }

        public override void Update(InputState input, GameActions actions)
        {
            if (input.LeftClick)
            {
                Clicks.Add((input.MouseX, input.MouseY));
                Order.Add($"{input.MouseX},{input.MouseY}");
            }
            if (input.RightClick)
            {
                RightClicks++;
                Order.Add($"r{input.MouseX},{input.MouseY}");
            }
            Others += input.Keys.Count + Math.Abs(input.Wheel);
            if (input.LeftButtonLeft)
                Cancelled++;
            if (input.LeftDown)
                DownFrames++;
        }

        public override void Draw(Surface surface, GameView view)
        {
            Pressed = null;
            foreach (var r in buttons)
                if (surface.Buttons.Add(r))
                    Pressed = r;
        }
    }

    private static (ScreenDriver D, ProbeScreen Screen) Probe(params Rect[] buttons)
    {
        var d = new ScreenDriver(new ScreenHost(null!));
        var screen = new ProbeScreen(d.Host, buttons);
        d.Host.Show(screen);
        d.Frame();
        return (d, screen);
    }

    private static void Press(ScreenDriver d, int x, int y) =>
        d.Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftClick = i.LeftDown = true; });

    private static void Hold(ScreenDriver d, int x, int y) => d.Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftDown = true; });

    [Fact]
    public void Loslassen_AufDemKnopf_WirktGenauEinmal()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        Assert.Equal(Button, screen.Pressed);
        Hold(d, 30, 36);
        Assert.Empty(screen.Clicks);
        d.Move(31, 37);
        Assert.Equal([(31, 37)], screen.Clicks);
        Assert.Null(screen.Pressed);
        d.Frames(3);
        Assert.Single(screen.Clicks);
    }

    [Fact]
    public void Herausziehen_BrichtAb_AuchNachDemZurueckziehen()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        Hold(d, Button.Right, 35);
        Assert.Null(screen.Pressed);
        Assert.Equal(1, screen.Cancelled);
        Hold(d, 100, 100);
        Assert.Equal(0, screen.DownFrames); // sonst liefe daneben etwa ein Pfeilpaar weiter
        Hold(d, 25, 35);
        Assert.Null(screen.Pressed);
        d.Move(25, 35);
        Assert.Empty(screen.Clicks);

        Press(d, 25, 35); // ein neues Drücken gilt wieder
        d.Move(25, 35);
        Assert.Single(screen.Clicks);
    }

    [Fact]
    public void Loslassen_NebenDemKnopf_BrichtAb()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        d.Move(25, Button.Bottom);
        Assert.Empty(screen.Clicks);
        Assert.Equal(1, screen.Cancelled);
    }

    /// <summary>Auch ein Nachbarknopf übernimmt den Klick nicht.</summary>
    [Fact]
    public void ZiehenAufDenNachbarknopf_WirktNicht()
    {
        var other = Widgets.ButtonRect(Button.Right, Button.Y);
        var (d, screen) = Probe(Button, other);
        Press(d, 25, 35);
        Hold(d, other.X + 5, 35);
        d.Move(other.X + 5, 35);
        Assert.Empty(screen.Clicks);
    }

    [Fact]
    public void NebenDemKnopf_WirktDasDruecken()
    {
        var (d, screen) = Probe(Button);
        Press(d, 100, 100);
        Assert.Single(screen.Clicks);
        Hold(d, 25, 35);
        d.Move(25, 35); // Loslassen auf einem Knopf ohne Drücken auf ihm
        Assert.Single(screen.Clicks);
    }

    /// <summary>[ORIGINAL] Die Warteschleife kennt nur das Loslassen links (0x4BF6E), das rechte Drücken geht verloren.</summary>
    [Fact]
    public void RechtsklickUndTastenBeimHalten_GehenVerloren()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        d.Frame(i => { i.MouseX = 25; i.MouseY = 35; i.LeftDown = i.RightClick = i.RightDown = true; i.Wheel = 1; i.Keys.Add(Key.Escape); });
        Assert.Equal((0, 0), (screen.RightClicks, screen.Others));
        d.Move(25, 35);
        Assert.Single(screen.Clicks);
    }

    [Fact]
    public void BildschirmwechselBeimHalten_WirktNicht()
    {
        var (d, _) = Probe(Button);
        Press(d, 25, 35);
        var next = new ProbeScreen(d.Host, Button);
        d.Host.Show(next);
        Hold(d, 25, 35);
        d.Move(25, 35);
        Assert.Empty(next.Clicks);
    }

    /// <summary>
    /// [REMAKE] Gedrückt, bevor der neue Bildschirm gezeichnet ist: Der Knopf wartet auch dann auf das Loslassen, und neben dem Knopf wirkt das
    /// Drücken beim ersten Bild an seiner Stelle. Ohne Bild bis zum Loslassen wirkt es als ganzer Klick.
    /// </summary>
    [Theory]
    [InlineData(25, 35, true, 25, 35, 1)]
    [InlineData(25, 35, true, 100, 100, 0)]
    [InlineData(100, 100, true, 25, 35, 1)]
    [InlineData(25, 35, false, 25, 35, 1)]
    public void DrueckenVorDemErstenBild_WartetAufDasBild(int x, int y, bool drawn, int releaseX, int releaseY, int clicks)
    {
        var (d, _) = Probe();
        var screen = new ProbeScreen(d.Host, Button);
        d.Host.Show(screen);
        void Update(int atX, int atY, bool click, bool down) =>
            d.Host.Update(new InputState { MouseX = atX, MouseY = atY, LeftClick = click, LeftDown = down });

        Update(x, y, click: true, down: true);
        Update(x, y, click: false, down: true);
        Assert.Empty(screen.Clicks);
        if (drawn)
            d.Host.Draw(d.Surface);
        Update(releaseX, releaseY, click: false, down: drawn);
        d.Move(releaseX, releaseY);
        d.Move(releaseX, releaseY);
        Assert.Equal(Enumerable.Repeat((x, y), clicks), screen.Clicks);
    }

    /// <summary>
    /// [REMAKE] Drücken und Loslassen ganz vor dem ersten Bild, ein Ereignis je Bild oder alle in einem: Es gilt dasselbe wie auf einem gezeichneten
    /// Bildschirm. Wer den Knopf verlassen hat, hat abgebrochen; danach wirkt ein neuer Klick.
    /// </summary>
    [Theory]
    [InlineData("L25,35 M200,200 l200,200", "")]
    [InlineData("L25,35 M200,200 M25,35 l25,35", "")]
    [InlineData("L25,35 l200,200", "")]
    [InlineData("L25,35 M30,36 l31,37", "31,37")]
    [InlineData("L100,100 M25,35 l25,35", "100,100")]
    [InlineData("L25,35 M200,200 l200,200 L26,35 l26,36", "26,36")]
    [InlineData("L25,35 l25,35 L26,35 l26,36", "25,35 26,36")]
    [InlineData("L25,35 l25,35 R60,60 r60,60", "25,35 r60,60")]
    public void GanzVorDemErstenBild_GiltWieAufEinemGezeichnetenBildschirm(string events, string expected)
    {
        foreach (var drawn in new[] { true, false })
            foreach (var perFrame in new[] { true, false })
            {
                var (d, _) = Probe(Button);
                var screen = new ProbeScreen(d.Host, Button);
                d.Host.Show(screen);
                if (drawn)
                    d.Host.Draw(d.Surface);
                var mouse = new MouseFeed(d);
                foreach (var e in events.Split(' '))
                {
                    var at = e[1..].Split(',').Select(int.Parse).ToArray();
                    mouse.Report(e[0], at[0], at[1]);
                    if (perFrame)
                        mouse.Frame(drawn);
                }
                for (var i = 0; i < 9; i++)
                    mouse.Frame(drawn);
                if (!drawn)
                    Assert.Empty(screen.Order);
                mouse.Frames(12);
                Assert.Equal(expected, string.Join(' ', screen.Order));
            }
    }

    /// <summary>
    /// Ein Rechtsklick nach dem Herausziehen wirkt, auch wenn beides in dasselbe Bild fällt; auf dem gehaltenen Knopf geht er verloren, auch wenn die Maus
    /// ihn im selben Bild danach verlässt.
    /// </summary>
    [Theory]
    [InlineData("L45,37 M43,49 R43,50", 1)]
    [InlineData("L45,37 M43,49 M45,37 R45,37", 1)]
    [InlineData("L45,37 R46,37 M43,49", 0)]
    [InlineData("L45,37 M46,38 R46,38 M43,49", 0)]
    public void RechtsklickNachDemHerausziehen_GehtNichtVerloren(string events, int rightClicks)
    {
        foreach (var split in new[] { 0, 1, 2, 3 }) // Bildgrenze nach so vielen Ereignissen
        {
            var (d, screen) = Probe(Button);
            var mouse = new MouseFeed(d);
            foreach (var (e, i) in events.Split(' ').Select((e, i) => (e, i)))
            {
                var at = e[1..].Split(',').Select(int.Parse).ToArray();
                mouse.Report(e[0], at[0], at[1]);
                if (i + 1 == split)
                    mouse.Frame();
            }
            mouse.Frames(6);
            Assert.Equal(rightClicks, screen.RightClicks);
            Assert.Empty(screen.Clicks);
        }
    }

    /// <summary>
    /// Zufällige Folgen aus Drücken, Loslassen und Bewegen: Jede Aufteilung auf Bilder, auch mit Bildern vor dem ersten Zeichnen, bewirkt dasselbe wie ein
    /// Ereignis je Bild auf einem gezeichneten Bildschirm.
    /// </summary>
    [Fact]
    public void JedeAufteilungAufBilder_WirktWieEinEreignisJeBild()
    {
        Rect[] buttons = [Button, Widgets.ButtonRect(Button.Right, Button.Y), Widgets.ButtonRect(Button.X, Button.Bottom)];
        var clicks = 0;
        for (var seed = 0; seed < 3000; seed++)
        {
            var random = new Random(seed);
            var events = new List<(char Kind, int X, int Y)>();
            bool left = false, right = false;
            var (x, y) = (200, 100);
            for (var n = random.Next(3, 30); n > 0; n--)
            {
                (x, y) = random.Next(3) switch
                {
                    0 => (random.Next(10, 150), random.Next(20, 60)),
                    _ => (x + random.Next(-3, 4), y + random.Next(-3, 4)),
                };
                events.Add((random.Next(10) switch { < 4 => 'M', < 8 => (left = !left) ? 'L' : 'l', _ => (right = !right) ? 'R' : 'r' }, x, y));
            }
            var expected = Run(_ => true, 0);
            clicks += expected.Count;
            Assert.Equal(expected, Run(_ => false, 0));
            Assert.Equal(expected, Run(_ => random.Next(3) == 0, 0));
            Assert.Equal(expected, Run(_ => true, random.Next(1, 12)));
            Assert.Equal(expected, Run(_ => random.Next(3) == 0, random.Next(1, 12)));

            List<string> Run(Func<int, bool> frameAfter, int undrawn)
            {
                var (d, _) = Probe(buttons);
                var screen = new ProbeScreen(d.Host, buttons);
                d.Host.Show(screen);
                if (undrawn == 0)
                    d.Host.Draw(d.Surface);
                var mouse = new MouseFeed(d);
                for (var i = 0; i < events.Count; i++)
                {
                    mouse.Report(events[i].Kind, events[i].X, events[i].Y);
                    if (frameAfter(i))
                        mouse.Frame(--undrawn < 0);
                }
                mouse.Frames(80);
                return screen.Order;
            }
        }
        Assert.InRange(clicks, 3000, int.MaxValue);
    }

    /// <summary>[REMAKE] Ein zurückgehaltenes Drücken gilt nur dem Bildschirm, auf dem es geschah, und endet mit <c>CancelButton</c>.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DrueckenVorDemErstenBild_VerfaelltBeimWechsel(bool change)
    {
        var (d, _) = Probe();
        var screen = new ProbeScreen(d.Host, Button);
        d.Host.Show(screen);
        d.Host.Update(new InputState { MouseX = 25, MouseY = 35, LeftClick = true, LeftDown = true });
        if (change)
            d.Host.Show(screen = new ProbeScreen(d.Host, Button));
        else
            d.Host.CancelButton();
        d.Host.Draw(d.Surface);
        Hold(d, 25, 35);
        d.Move(25, 35);
        Assert.Empty(screen.Clicks);
    }

    /// <summary>[REMAKE] Das Berichtsfenster öffnet, während ein Knopf gehalten wird: Nach dem Schließen wirkt er nicht.</summary>
    [Fact]
    public void Fehlerbericht_LaesstDenGehaltenenKnopfLos()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        Assert.NotNull(d.Host.Buttons.Held);
        var control = new BugReport.BugReportControl(new BugReport.BugReportWriter(Path.Combine(Path.GetTempPath(), "nie-geschrieben")));
        Assert.True(control.Update(new InputState { MouseX = 25, MouseY = 35, LeftDown = true }, new BugReport.BugReportKeys(Open: true), d.Surface,
            d.Host, new BugReport.BugReportWindowInfo(960, 720)));
        Assert.Null(d.Host.Buttons.Held);
        d.Move(25, 35);
        Assert.Empty(screen.Clicks);
    }

    /// <summary>Berichtsfenster und Verlust des Fokus nehmen dem Knopf das Loslassen.</summary>
    [Fact]
    public void AbgebrochenerKnopf_WirktNicht()
    {
        var (d, screen) = Probe(Button);
        Press(d, 25, 35);
        d.Host.CancelButton();
        d.Move(25, 35);
        Assert.Empty(screen.Clicks);
    }

    [Fact]
    public void VerdeckteKnoepfe_WirkenNicht()
    {
        var field = new ButtonField();
        field.Add(Button);
        field.Cover();
        Assert.Empty(field.Drawn);
        var input = new InputState { MouseX = 25, MouseY = 35, LeftClick = true, LeftDown = true };
        field.Filter(input);
        Assert.True(input.LeftClick); // gilt dem Fenster darüber, gleich beim Drücken
    }

    /// <summary>
    /// Sehr kurze Klicks: Drücken und Loslassen zwischen zwei Bildern wirken genau einmal, auch wenn die Maus beim nächsten Bild schon
    /// weiter ist. Mehrere Klicks zählen einzeln.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void KurzerKlick_WirktGenauEinmal(int clicks)
    {
        var (d, screen) = Probe(Button);
        var queue = new InputQueue<char>();
        for (var k = 0; k < clicks; k++)
        {
            queue.ButtonDown(MouseButton.Left, 25 + k, 35);
            queue.ButtonUp(MouseButton.Left, (25 + k, 36));
        }
        for (var f = 0; f < 10; f++)
        {
            var frame = queue.Next(active: true, leftDown: false, rightDown: false);
            d.Frame(i =>
            {
                (i.MouseX, i.MouseY) = frame.Position((200, 200));
                i.LeftClick = frame.LeftClick;
                i.LeftDown = frame.LeftDown;
            });
        }
        Assert.Equal(Enumerable.Range(0, clicks).Select(k => (25 + k, 36)), screen.Clicks);
    }

    /// <summary>[REMAKE] Das Protokoll des Fehlerberichts nennt auch die Stelle des Loslassens; sonst ließe sich der Klick nicht nachspielen.</summary>
    [Fact]
    public void Protokoll_NenntDieStelleDesLoslassens()
    {
        var recorder = new BugReport.InputRecorder();
        recorder.Record(new InputState { MouseX = 25, MouseY = 35, LeftClick = true, LeftDown = true }, "Probe", null);
        recorder.Record(new InputState { MouseX = 26, MouseY = 36 }, "Probe", null);
        recorder.Record(new InputState { MouseX = 90, MouseY = 90 }, "Probe", null);
        Assert.Contains("\t25\t35\tlinks gehalten 1 1:26,36\n", recorder.Format("Probe", null, 0, 0));
    }

    /// <summary>
    /// Die Maus springt sofort nach dem Loslassen weg: Die Abfrage zeigt schon die neue Stelle, während das Loslassen noch nicht gemeldet
    /// ist. Der Klick wirkt trotzdem, auch wenn die Bewegung im selben Bild wie das Loslassen gemeldet wird.
    /// </summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 1)]
    [InlineData(true, InputQueue<char>.ReleaseGrace)]
    public void SprungNachDemLoslassen_KlickWirkt(bool moveReported, int wait)
    {
        var (d, screen) = Probe(Button);
        var queue = new InputQueue<char>();
        void Next(bool down, (int X, int Y) polled)
        {
            var frame = queue.Next(active: true, leftDown: down, rightDown: false);
            d.Frame(i =>
            {
                (i.MouseX, i.MouseY) = frame.Position(polled);
                (i.LeftClick, i.LeftDown) = (frame.LeftClick, frame.LeftDown);
            });
        }
        queue.ButtonDown(MouseButton.Left, 25, 35);
        Next(true, (25, 35));
        for (var i = 0; i < wait; i++)
            Next(false, (200, 200)); // losgelassen und weg, aber noch nicht gemeldet: Die Abfrage zeigt beides zugleich
        queue.ButtonUp(MouseButton.Left, (25, 35));
        if (moveReported)
            queue.Move(200, 200);
        Next(false, (200, 200));
        Next(false, (200, 200));
        Assert.Equal([(25, 35)], screen.Clicks);
    }

    /// <summary>
    /// Zeitmodell der Spielschleife: Ereignisse werden einmal je Durchlauf eingesammelt, danach vergeht Zeit, dann laufen ein oder mehrere
    /// Bilder (Nachholen), und jedes fragt Taste und Stelle frisch ab. Jeder Klick auf den Knopf wirkt einmal, auch wenn die Maus sofort wegspringt.
    /// </summary>
    [Fact]
    public void Zeitmodell_SprungNachDemLoslassen_KeinKlickGehtVerloren()
    {
        var random = new Random(7);
        for (var run = 0; run < 300; run++)
        {
            var (d, screen) = Probe(Button);
            var queue = new InputQueue<char>();
            double down = 20 + random.NextDouble() * 20, up = down + 5 + random.NextDouble() * 70, away = up + random.Next(3) * random.NextDouble();
            var events = new Queue<(double At, Action Report)>(
            [
                (down, () => queue.ButtonDown(MouseButton.Left, 25, 35)),
                (up, () => queue.ButtonUp(MouseButton.Left, (25, 35))),
                (away, () => queue.Move(200, 200)),
            ]);
            for (double time = 0; time < 400;)
            {
                while (events.TryPeek(out var next) && next.At <= time)
                    events.Dequeue().Report();
                time += random.NextDouble() * 16; // Warten, bis das Bild fällig ist
                for (var updates = random.Next(4) == 0 ? random.Next(2, 8) : 1; updates > 0; updates--, time += 1)
                {
                    var frame = queue.Next(active: true, leftDown: time >= down && time < up, rightDown: false);
                    d.Frame(i =>
                    {
                        (i.MouseX, i.MouseY) = frame.Position(time >= away ? (200, 200) : (25, 35));
                        (i.LeftClick, i.LeftDown) = (frame.LeftClick, frame.LeftDown);
                    });
                }
            }
            Assert.Equal([(25, 35)], screen.Clicks);
        }
    }

    /// <summary>Gemeldete Bewegung bei gehaltener Taste bricht ab; danach gilt ohne Taste wieder die Abfrage.</summary>
    [Fact]
    public void GemeldetesHerausziehen_BrichtAb()
    {
        var queue = new InputQueue<char>();
        queue.Move(1, 1);
        Assert.Equal((9, 9), queue.Next(true, false, false).Position((9, 9)));
        queue.ButtonDown(MouseButton.Left, 25, 35);
        Assert.Equal((25, 35), queue.Next(true, true, false).Position((9, 9)));
        queue.Move(50, 60);
        queue.Move(100, 110);
        Assert.Equal((100, 110), queue.Next(true, true, false).Position((9, 9)));
        queue.ButtonUp(MouseButton.Left, (101, 111));
        Assert.Equal((101, 111), queue.Next(true, false, false).Position((9, 9)));
        Assert.Equal((9, 9), queue.Next(true, false, false).Position((9, 9)));
    }

    /// <summary>Geht das Loslassen verloren (Taste außerhalb des Fensters losgelassen), zählt die abgefragte Stelle: Der Knopf wirkt nicht.</summary>
    [Fact]
    public void VerlorenesLoslassen_ZaehltDieAbgefragteStelle()
    {
        var queue = new InputQueue<char>();
        queue.ButtonDown(MouseButton.Left, 25, 35);
        queue.Next(true, true, false);
        for (var i = 0; i <= InputQueue<char>.ReleaseGrace; i++)
            Assert.True(queue.Next(true, false, false).LeftDown);
        var frame = queue.Next(true, false, false);
        Assert.False(frame.LeftDown);
        Assert.Equal((500, 500), frame.Position((500, 500)));
    }

    // ---- Meldungsfenster ---------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] 0x4C62F–0x4C638: Bei einer Meldung setzt schon das Drücken die Rückgabe 0, bei einer Frage zählt nur der Knopf.
    /// </summary>
    [GameDataTheory]
    [InlineData(OriginalDialogKind.Message, 0)]
    [InlineData(OriginalDialogKind.Question, null)]
    public void Herausziehen_SchliesstDieMeldung_NichtDieFrage(OriginalDialogKind kind, int? result)
    {
        var dialog = new OriginalDialog(kind, "", "Eins", "Zwei", "Drei", "Ja.", "Nein.");
        var d = FlowTests.CreateDriver();
        d.Host.Show(new WindowScreen(d.Host, (s, _) => dialog.Draw(s, d.Host.Assets), (i, _) => dialog.Update(i), () => $"{dialog.Result}"));
        d.Frame();
        var r = OriginalDialog.LeftButton;
        Press(d, r.X + 5, r.Y + 5);
        Assert.Null(dialog.Result);
        Hold(d, r.X + 5, r.Y - 5);
        Assert.Equal(result, dialog.Result);
    }

    // ---- Alle Bildschirme und Fenster mit Knöpfen --------------------------------------------------

    /// <summary>
    /// Ein Fenster über einem Bildschirm, dessen ganze Fläche ein Knopf ist: Verdeckt es ihn nicht, zählt <see cref="Cases"/> einen Knopf zu viel.
    /// <paramref name="result"/> beschreibt, was es bewirkt hat.</summary>
    private sealed class WindowScreen(ScreenHost host, Action<Surface, GameView> draw, Action<InputState, GameActions> update, Func<string> result)
        : Screen(host)
    {
        public string Result => result();
        public override void Update(InputState input, GameActions actions) => update(input, actions);

        public override void Draw(Surface surface, GameView view)
        {
            surface.Palette = Assets.Palette;
            surface.Clear(0);
            surface.Buttons.Add(new Rect(0, 0, Surface.Width, Surface.Height));
            draw(surface, view);
        }
    }

    private static ScreenDriver Start()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        int[] clubs = [2, 14];
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i] });
        d.Host.Start(NewGame.Create(d.Host.Assets.Database, setup, 5));
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        return d;
    }

    private static ScreenDriver Opened(Func<ScreenDriver, Screen> open, Action<ScreenDriver>? after = null)
    {
        var d = Start();
        d.Host.Show(open(d));
        d.Frame();
        after?.Invoke(d);
        return d;
    }

    /// <summary>„Spielplan“ gibt es erst nach dem ersten Tag (Datei 0x4D752–0x4D762).</summary>
    private static void WaitForSchedule(GameState game)
    {
        while (game.Day == 0)
            game.Continue();
    }

    private static Player OwnPlayer(ScreenDriver d) => d.Game.Clubs[d.Game.ActiveManager.ClubIndex].Players[0];

    private static ScreenDriver Dialog(Func<ScreenDriver, TransferDialog> create) => Opened(d =>
    {
        var dialog = create(d);
        var outcome = "";
        return new WindowScreen(d.Host, (s, _) => dialog.Draw(s, d.Host.Assets), (i, _) => outcome += dialog.Update(i, d.Host.Assets), () => outcome);
    });

    /// <summary>Datei (ohne Endung), die Knöpfe zeichnet → Aufbau mit sichtbaren Knöpfen und ihre Anzahl.</summary>
    private static readonly Dictionary<string, (int Buttons, Func<ScreenDriver> Open)> Cases = new(StringComparer.Ordinal)
    {
        // [ORIGINAL] Aufrufer von 0x4BEBD
        ["PlayerStatisticsScreen"] = (5, () => Opened(d => new PlayerStatisticsScreen(d.Host, d.Host.Current!))), // 0x26C31
        ["AdvertisingScreen"] = (2, () => Opened(d => new AdvertisingScreen(d.Host, d.Host.Current!), d => // 0x2BAA6
        {
            var offers = d.Game.Finances.Ads(d.Game.ActiveManager).Offers[AdSlotKind.Bande];
            offers.Clear();
            offers[0] = new SponsorOffer(AdSlotKind.Bande, 0, 1, 1, 8_000);
            d.Click(AdvertisingScreen.BoardRect(0).X + 5, AdvertisingScreen.BoardRect(0).Y + 5);
            d.Settle();
        })),
        ["NationalSquadScreen"] = (3, () => Opened(d => // 0x3C896
        {
            d.Game.National.AppointNationalCoach(d.Game.ActiveManager);
            return new NationalSquadScreen(d.Host, d.Host.Current!);
        })),
        ["TransferScreen"] = (1, () => Opened(d => new TransferScreen(d.Host, d.Host.Current!))), // 0x468DA
        ["TransferDialog"] = (2, () => Dialog(d => TransferDialog.ForSale(new TransferListing { Player = OwnPlayer(d), From = d.Game.Clubs[d.Game.ActiveManager.ClubIndex], Price = 1000 }))), // 0x49455
        ["ContractDialog"] = (2, () => Opened(d => // 0x4A607
        {
            var dialog = new ContractDialog(OwnPlayer(d), ContractsScreen.DialogRect(24), ContractFields.Open(2, 30_000), 0, () => 0, (f, _) => f, () => null);
            var outcome = "";
            return new WindowScreen(d.Host, (s, _) => dialog.Draw(s, d.Host.Assets), (i, _) => outcome += dialog.Update(i), () => outcome);
        })),
        ["ClubInfoWindow"] = (3, () => Opened(d => // 0x4E423
        {
            WaitForSchedule(d.Game);
            var window = new ClubInfoWindow();
            window.Show(3);
            return new WindowScreen(d.Host, (s, v) => window.Draw(s, d.Host.Assets, v.Game), (i, a) => window.Update(i, a),
                () => $"{window.Club} {window.Schedule.Visible}");
        })),
        ["TeamInfoWindow"] = (2, () => Opened(d => // 0x4E423, Länder
        {
            var window = new TeamInfoWindow();
            window.Show(NationalTeams.Germany);
            return new WindowScreen(d.Host, (s, v) => window.Draw(s, d.Host.Assets, v.Game), (i, a) => window.Update(i, a), () => $"{window.Club}");
        })),
        ["ClubScheduleWindow"] = (3, () => Opened(d => // 0x062DF
        {
            var window = new ClubScheduleWindow();
            window.Show(d.Game, 3);
            var outcome = "";
            return new WindowScreen(d.Host, (s, v) => window.Draw(s, d.Host.Assets, v.Game), (i, _) => outcome += window.Update(i),
                () => $"{outcome} {window.SecondHalf}");
        })),
        ["PlayerInfoPopup"] = (1, () => Opened(d => // 0x04C24
        {
            var window = new PlayerInfoPopup();
            window.Show(OwnPlayer(d), 0);
            return new WindowScreen(d.Host, (s, _) => window.Draw(s, d.Host.Assets), (i, _) => window.Update(i), () => $"{window.Visible}");
        })),
        ["TableScreen"] = (3, () => Opened(d => new TableScreen(d.Host, League.Bundesliga, d.Host.Current!))), // 0x50103
        ["StrengthScreen"] = (3, () => Opened(d => new StrengthScreen(d.Host, d.Host.Current!, League.Bundesliga))), // 0x519B4
        ["SaveLoadScreen"] = (SaveLoadScreen.DriveCount + 1, () => Opened(d => new SaveLoadScreen(d.Host, d.Host.Current!, SaveLoadMode.Load))), // 0x5E705
        ["OriginalDialog"] = (2, () => Opened(d => // 0x4C63D
        {
            var dialog = new OriginalDialog(OriginalDialogKind.Question, "", "Eins", "Zwei", "Drei", "Ja.", "Nein.");
            return new WindowScreen(d.Host, (s, _) => dialog.Draw(s, d.Host.Assets), (i, _) => dialog.Update(i), () => $"{dialog.Result}");
        })),
        // [REMAKE] ohne Vorbild, gleiche Bedienung
        ["OptionLapseQuestion"] = (2, () => Opened(d =>
        {
            var question = new OptionLapseQuestion("", []);
            var outcome = "";
            return new WindowScreen(d.Host, (s, _) => question.Draw(s, d.Host.Assets), (i, _) => outcome += OptionLapseQuestion.Evaluate(i), () => outcome);
        })),
        ["SettingsScreen"] = (1, () => Opened(d => new SettingsScreen(d.Host, d.Host.Current!))),
        ["GameOptionsScreen"] = (1, () => Opened(d => new GameOptionsScreen(d.Host, d.Host.Current!))),
        ["FinanceScreen"] = (1, () => Opened(d => new FinanceScreen(d.Host, d.Host.Current!))),
        ["InboxScreen"] = (2, () => Opened(d =>
        {
            d.Game.Finance(d.Game.ActiveManager).WritableInbox.Clear();
            Assert.NotNull(d.Game.Finances.RequestLoan(borrower: 1, lender: 0, 9_000));
            return new InboxScreen(d.Host, d.Host.Current!);
        })),
    };

    /// <summary>
    /// [ORIGINAL] „Gruppe 1/2“ der WM-Tabelle meldet 0x2F5B6 zwar an (0x2F690), nimmt ihn aber sofort wieder heraus (0x2F6AC) und prüft den
    /// Klick selbst beim Drücken (0x2FA2D–0x2FA6C).
    /// </summary>
    private static readonly string[] OnPress = ["WorldCupScreen"];

    /// <summary>Dateien mit den Bausteinen selbst.</summary>
    private static readonly string[] Parts = ["Widgets", "SmallButton", "TeamUi"];

    public static TheoryData<string> CaseNames => new(Cases.Keys);

    /// <summary>Soll = Ist: Jede Datei, die einen grauen Knopf zeichnet, steht in der Liste, und niemand zeichnet ihn an der Liste vorbei.</summary>
    [Fact]
    public void JederBildschirmMitKnoepfen_StehtInDerListe()
    {
        var call = new Regex(@"\b(Widgets\.(Button|ButtonFace)|TeamUi\.DialogButton|SmallButton\.Draw|ClubInfoWindow\.DrawButton|OriginalDialog\.DrawButtons)\(|new Rect\(17, *(179|191)");
        var found = Directory.EnumerateFiles(Path.Combine(Root(), "src", "EishockeyManager.UI"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj"))
            .Where(f => File.ReadLines(f).Any(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal) && call.IsMatch(l)))
            .Select(f => Path.GetFileNameWithoutExtension(f)!)
            .Except(Parts)
            .Order(StringComparer.Ordinal);
        Assert.Equal(Cases.Keys.Concat(OnPress).Order(StringComparer.Ordinal), found);
        Assert.Equal(19, Cases.Count);

        static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
                directory = directory.Parent;
            return directory?.FullName ?? throw new DirectoryNotFoundException("EishockeyManager.slnx");
        }
    }

    /// <summary>Was Bildschirm und Spielstand zeigen.</summary>
    private static (string Screen, string Result, string Pixels, string State) Outcome(ScreenDriver d) =>
        (d.Host.Current!.GetType().Name, (d.Host.Current as WindowScreen)?.Result.Replace("None", "") ?? "", Convert.ToHexString(d.Surface.Pixels),
            Convert.ToHexString(SaveGame.Save(d.Game)));

    /// <summary>
    /// Jeder Knopf: Drücken zeigt ihn gedrückt und bewirkt nichts, Loslassen wirkt wie ein Klick, Herausziehen bewirkt nichts.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(CaseNames))]
    public void JederKnopf_WirktBeimLoslassen_HerausziehenBrichtAb(string name)
    {
        var (count, open) = Cases[name];
        var buttons = open().Surface.Buttons.Drawn.Distinct().ToList();
        Assert.Equal(count, buttons.Count);
        var effective = 0;
        foreach (var r in buttons)
        {
            var (x, y) = (r.X + r.W / 2, r.Y + r.H / 2);

            var clicked = open();
            for (var i = 0; i <= HoldFrames; i++)
                clicked.Move(x, y);
            var untouched = Outcome(clicked);
            clicked.Click(x, y);
            var expected = Outcome(clicked);

            var pressed = open();
            Press(pressed, x, y);
            for (var i = 0; i < HoldFrames; i++)
                Hold(pressed, x, y);
            var held = Outcome(pressed);
            Assert.Equal(r, pressed.Host.Buttons.Held);
            Assert.Equal((untouched.Screen, untouched.Result, untouched.State), (held.Screen, held.Result, held.State));
            Assert.NotEqual(untouched.Pixels, held.Pixels);
            pressed.Move(x, y);
            Assert.Equal(expected, Outcome(pressed));
            if (expected != untouched)
                effective++;

            var (outX, outY) = (r.X + r.W / 2, r.Y - 1);
            var moved = open();
            var dragged = open();
            moved.Move(x, y);
            Press(dragged, x, y);
            moved.Move(outX, outY);
            Hold(dragged, outX, outY);
            moved.Move(outX, outY);
            dragged.Move(outX, outY);
            Assert.Equal(Outcome(moved), Outcome(dragged));
        }
        Assert.NotEqual(0, effective); // der Knopf der schon gewählten Ansicht ändert nichts
    }

    /// <summary>
    /// [ORIGINAL] Linke Spalte und oberste Zeile treffen den Knopf nicht (Datei 0x4BEF9–0x4BF24, Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 5): Ein
    /// Klick dorthin, kurz oder gehalten, wirkt wie Drücken und Herausziehen. Die Nachbarpunkte innen treffen.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(CaseNames))]
    public void JederKnopf_LinkeSpalteUndObersteZeileTreffenNicht(string name)
    {
        var (_, open) = Cases[name];
        foreach (var r in open().Surface.Buttons.Drawn.Distinct().ToList())
        {
            Assert.Equal([true, false, false, true, false], new[]
            {
                ButtonField.Hits(r, r.X + 1, r.Y + 1), ButtonField.Hits(r, r.X, r.Y + 5), ButtonField.Hits(r, r.X + 5, r.Y),
                ButtonField.Hits(r, r.Right - 1, r.Bottom - 1), ButtonField.Hits(r, r.Right, r.Bottom),
            });
            var dragged = open();
            Press(dragged, r.X + 5, r.Y + 5);
            Hold(dragged, 1, 1);
            dragged.Move(1, 1);
            dragged.Move(1, 1);
            var expected = Outcome(dragged);
            foreach (var (x, y) in new[] { (r.X, r.Y + 5), (r.X + 5, r.Y) })
                foreach (var held in new[] { false, true })
                {
                    var edge = open();
                    if (held)
                        Press(edge, x, y);
                    else
                        edge.Click(x, y);
                    Assert.Null(edge.Host.Buttons.Held);
                    edge.Move(1, 1);
                    edge.Move(1, 1);
                    edge.Move(1, 1);
                    Assert.Equal((expected.Screen, expected.Result, expected.State), (Outcome(edge).Screen, Outcome(edge).Result, Outcome(edge).State));
                }
        }
    }

    /// <summary>
    /// [ABWEICHUNG] Vertragsfenster: Ziehen von „Mach' ich!“ oder „Abbruch“ auf Laufzeit, Gehalt oder Versicherung ändert nichts, gehalten wie losgelassen.
    /// Im Original gilt es als Klick auf das Feld (0x4BFB2, 0x4A62A–0x4A68D). Ein Klick auf das Feld wirkt.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(24)]
    public void Vertragsfenster_ZiehenVomKnopfAufEinFeld_AendertNichts(int row)
    {
        var rect = ContractsScreen.DialogRect(row);
        Rect[] buttons = [ContractsScreen.AcceptButton(rect), ContractsScreen.CancelButton(rect)];
        Rect[] fields = [ContractsScreen.YearsField(rect), ContractsScreen.SalaryField(rect), ContractsScreen.InsuranceField(rect)];
        var start = (Years: 2, Salary: 10_000, Insurance: 0, Checks: 0, Result: "");

        foreach (var field in fields)
        {
            var (x, y) = (field.X + field.W / 2, field.Y + field.H / 2);
            foreach (var button in buttons)
                foreach (var heldFrames in new[] { 0, 1, HoldFrames })
                {
                    var (dragged, state) = Open();
                    Press(dragged, button.X + 5, button.Y + 5);
                    Assert.Equal(button, dragged.Host.Buttons.Held);
                    for (var i = 0; i < heldFrames; i++)
                        Hold(dragged, x, y);
                    dragged.Move(x, y);
                    dragged.Move(x, y);
                    Assert.Equal(start, state());
                    dragged.Type("3");
                    dragged.Press(Key.Enter); // ohne offene Eingabe gilt Enter als „Mach' ich!“
                    Assert.Equal(start with { Result = "Offer" }, state());
                }

            var (clicked, after) = Open();
            clicked.Click(x, y);
            Assert.NotEqual(start, after());
        }

        (ScreenDriver D, Func<(int Years, int Salary, int Insurance, int Checks, string Result)> State) Open()
        {
            ContractDialog dialog = null!;
            var (checks, result) = (0, "");
            var d = Opened(d =>
            {
                dialog = new ContractDialog(OwnPlayer(d), rect, ContractFields.Open(2, 30_000), 0, () => 500, (f, _) => f, () =>
                {
                    checks++;
                    return null;
                });
                return new WindowScreen(d.Host, (s, _) => dialog.Draw(s, d.Host.Assets), (i, _) =>
                {
                    if (dialog.Update(i) is var outcome and not ContractDialog.Outcome.None)
                        result += outcome;
                }, () => result);
            });
            return (d, () => (dialog.Years, dialog.Salary, dialog.Insurance, checks, result));
        }
    }

    /// <summary>[ORIGINAL] Der WM-Knopf wirkt beim Drücken (<see cref="OnPress"/>).</summary>
    [GameDataFact]
    public void WmTabelle_KnopfWirktBeimDruecken()
    {
        var d = Opened(d => new WorldCupScreen(d.Host, d.Host.Current!));
        Assert.Empty(d.Surface.Buttons.Drawn);
        Press(d, WorldCupScreen.GroupButton.X + 5, WorldCupScreen.GroupButton.Y + 5);
        Assert.Equal(1, Assert.IsType<WorldCupScreen>(d.Host.Current).View);
    }

    /// <summary>
    /// [ORIGINAL] Drücken auf „Annehmen“, während das Logo rollt: Der Knopf wartet auch dann auf das Loslassen (0x2BA93–0x2BAA6).
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Werbung_DrueckenWaehrendDesRollens_WartetAufDasLoslassen(bool onButton)
    {
        var d = Cases["AdvertisingScreen"].Open();
        var ads = d.Game.Finances.Ads(d.Game.ActiveManager);
        ads.Offers[AdSlotKind.Bande][1] = new SponsorOffer(AdSlotKind.Bande, 1, 1, 1, 9_000);
        d.Click(AdvertisingScreen.ArrowDown.X + 3, AdvertisingScreen.ArrowDown.Y + 3);
        Assert.True(((RollingScreen)d.Host.Current!).IsRolling);
        d.Frame();
        var before = ads.Contracts.Count;
        var r = AdvertisingScreen.AcceptButton;
        Press(d, r.X + 5, r.Y + 5);
        for (var i = 0; i < 40; i++)
            Hold(d, r.X + 5, r.Y + 5);
        Assert.False(((RollingScreen)d.Host.Current!).IsRolling);
        Assert.Equal(before, ads.Contracts.Count);
        d.Move(r.X + 5, onButton ? r.Y + 5 : r.Y - 3);
        Assert.Equal(before + (onButton ? 1 : 0), ads.Contracts.Count);
    }

    /// <summary>Das Finanzbuch schließt beim Drücken, auch über dem noch sichtbaren Knopf „Buch“ darunter.</summary>
    [GameDataFact]
    public void Finanzbuch_VerdecktDenKnopfDarunter()
    {
        var d = Cases["FinanceScreen"].Open();
        var r = FinanceScreen.BookButton;
        d.Click(r.X + 5, r.Y + 5);
        Assert.IsType<FinanceBookScreen>(d.Host.Current);
        d.Frame();
        Assert.Empty(d.Surface.Buttons.Drawn);
        Press(d, r.X + 5, r.Y + 5);
        Assert.IsType<FinanceScreen>(d.Host.Current);
    }

    /// <summary>Die Firmen-Info nimmt „Annehmen“ und „Info“ darunter aus dem Spiel: Ein Drücken gilt ihr sofort.</summary>
    [GameDataFact]
    public void FirmenInfo_VerdecktDieKnoepfeDerWerbung()
    {
        var d = Cases["AdvertisingScreen"].Open();
        var r = AdvertisingScreen.InfoButton;
        Assert.Contains(r, d.Surface.Buttons.Drawn);
        d.Click(r.X + 5, r.Y + 5);
        d.Frame();
        Assert.Empty(d.Surface.Buttons.Drawn);
    }

    /// <summary>Das Vereinsfenster über der Tabelle nimmt deren Knöpfe aus dem Spiel.</summary>
    [GameDataFact]
    public void FensterUeberDerTabelle_NurSeineKnoepfe()
    {
        var d = Opened(d =>
        {
            WaitForSchedule(d.Game);
            return new TableScreen(d.Host, League.Bundesliga, d.Host.Current!);
        });
        d.Click(100, 80);
        d.Frame();
        Assert.Equal([TeamInfoWindow.CloseButton, ClubInfoWindow.ScheduleButton, TeamInfoWindow.WatchButton], d.Surface.Buttons.Drawn);
    }
}
