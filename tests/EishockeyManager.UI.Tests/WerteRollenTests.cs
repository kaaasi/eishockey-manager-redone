using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Taktik und Bandenwerbung rollen von Wert zu Wert (em.exe Datei 0x0AF8D, Aufrufe 0x48C88 und 0x2AA6B), aber nur mit der Option „Scrolling“
/// des Managers am Zug (0x48C30, 0x2AA0F).
/// </summary>
public class WerteRollenTests
{
    private static ScreenDriver Open(string tile, bool scrolling = true)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        if (!scrolling)
            d.Host.View.Game.ActiveManager.SetScrolling(false);
        d.OpenTile(tile);
        return d;
    }

    private static byte[] Area(ScreenDriver d, Rect r)
    {
        var pixels = new byte[r.W * r.H];
        for (var y = 0; y < r.H; y++)
            d.Surface.Pixels.AsSpan((r.Y + y) * Surface.Width + r.X, r.W).CopyTo(pixels.AsSpan(y * r.W));
        return pixels;
    }

    private static void Hold(ScreenDriver d, Rect r, bool first) =>
        d.Frame(i => { i.MouseX = r.X + 3; i.MouseY = r.Y + 3; i.LeftDown = true; i.LeftClick = first; });

    // ---- Taktik ----------------------------------------------------------------------------------------------------

    /// <summary>Die vier Modusfelder: sichtbarer Ausschnitt, Pfeilpaar.</summary>
    private static (Rect Field, Rect Arrows) Mode(int index) => index switch
    {
        0 => (TacticsScreen.GoalieField, TacticsScreen.GoalieArrows),
        1 => (TacticsScreen.LineChangeField, TacticsScreen.LineChangeArrows),
        2 => (TacticsScreen.EffortField, TacticsScreen.EffortArrows),
        _ => (TacticsScreen.AttackField, TacticsScreen.AttackArrows),
    };

    private static int Value(ScreenDriver d, int index)
    {
        var game = d.Host.View.Game;
        var t = game.Clubs[game.ActiveManager.ClubIndex].Tactics;
        return index switch
        {
            0 => game.Clubs[game.ActiveManager.ClubIndex].AutoLineupEnabled ? 0 : 1,
            1 => (int)t.LineChange,
            2 => (int)t.EffortMode,
            _ => (int)t.AttackMode,
        };
    }

    private static void ClickArrow(ScreenDriver d, int index, int delta)
    {
        var arrows = Mode(index).Arrows;
        d.Click(arrows.X + 3, delta < 0 ? arrows.Y + 2 : arrows.Bottom - 3);
    }

    private static void Settle(ScreenDriver d) => d.Frames(TacticsScreen.ModeHeight + 1);

    /// <summary>Jeder Schritt jedes Felds in beide Richtungen: 14 Bilder, je Bild eine Zeile weiter auf der Walze aus den stehenden Werten.</summary>
    [GameDataTheory]
    [InlineData(0, 2)]
    [InlineData(1, 6)]
    [InlineData(2, 3)]
    [InlineData(3, 3)]
    public void Taktik_JederWertRolltZeileFuerZeile(int index, int count)
    {
        var d = Open("Taktik");
        var field = Mode(index).Field;
        for (var i = 0; i < count; i++)
        {
            ClickArrow(d, index, -1);
            Settle(d);
        }
        Assert.Equal(0, Value(d, index));
        var strips = new List<byte>();
        for (var i = 0; i < count; i++)
        {
            strips.AddRange(Area(d, field));
            if (i + 1 < count)
            {
                ClickArrow(d, index, 1);
                Settle(d);
            }
        }
        Assert.Equal(count - 1, Value(d, index));

        foreach (var delta in new[] { -1, 1 })
            for (var step = 1; step < count; step++)
            {
                var from = Value(d, index);
                ClickArrow(d, index, delta);
                Assert.Equal(from + delta, Value(d, index)); // der Wert gilt sofort
                for (var n = 0; n <= TacticsScreen.ModeHeight; n++)
                {
                    var top = from * TacticsScreen.ModeHeight + delta * n;
                    Assert.True(strips.Skip(top * field.W).Take(field.W * field.H).SequenceEqual(Area(d, field)), $"{from} {delta:+0;-0}, Bild {n}");
                    if (n < TacticsScreen.ModeHeight)
                        d.Frame();
                }
                d.Frame();
            }
        ClickArrow(d, index, 1); // am Anschlag bewegt sich nichts
        var rest = d.Surface.Pixels.ToArray();
        d.Frame();
        Assert.Equal(rest, d.Surface.Pixels);
    }

    /// <summary>Während der Bewegung ist der geklickte Pfeil gedrückt (kb\4 (20 | 18 + 9 · unten), 0x487D3), danach nicht mehr (0x48D5E).</summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Taktik_PfeilGedruecktBisZumEndeDerBewegung(int delta)
    {
        var d = Open("Taktik");
        ClickArrow(d, 2, 1);
        Settle(d);
        var lower = delta > 0 ? 9 : 0;
        var arrow = new Rect(TacticsScreen.EffortArrows.X, TacticsScreen.EffortArrows.Y + lower, 10, 8);
        var image = d.Host.Assets.Image(ArrowPair.Image);
        byte[] Source(int y) => [.. Enumerable.Range(0, 80).Select(i => image.Pixels[(y + lower + i / 10) * image.Width + 20 + i % 10])];
        var released = Area(d, arrow);
        ClickArrow(d, 2, delta);
        for (var n = 0; n < TacticsScreen.ModeHeight; n++, d.Frame())
            Assert.Equal(Source(18), Area(d, arrow));
        d.Frame();
        Assert.Equal(released, Area(d, arrow));
        Assert.NotEqual(Source(18), released);
    }

    /// <summary>
    /// Kasten und Schrift der vier Modusfelder (0x43C38 ab DGROUP 0x52DA/0x52EA, Breite 0x530A; Schrift 0x1E ohne Schatten auf Grund 4): innen nur
    /// Text und Grund, rundum die Kanten 1 und 0x1D. [ORIGINAL] Punktgleich mit <c>pixel_taktik</c>.
    /// </summary>
    [GameDataFact]
    public void Taktik_ModusfelderWieImOriginal()
    {
        var d = Open("Taktik");
        (int X, int Y, int Width)[] boxes = [(71, 42, 37), (13, 116, 94), (152, 80, 41), (248, 80, 41)];
        for (var i = 0; i < boxes.Length; i++)
        {
            var (x, y, width) = boxes[i];
            Assert.Equal(new Rect(x + 3, y + 3, width, 13), Mode(i).Field);
            Assert.Equal(new byte[] { 4, 0x1E }, Area(d, Mode(i).Field).Distinct().Order());
            Assert.All(Area(d, new Rect(x + 1, y + 1, width + 2, 1)), p => Assert.Equal(1, p));
            Assert.All(Area(d, new Rect(x, y + 2, 1, 14)), p => Assert.Equal(1, p));
            Assert.All(Area(d, new Rect(x + width + 3, y + 2, 1, 14)), p => Assert.Equal(0x1D, p));
            Assert.All(Area(d, new Rect(x + 1, y + 16, width + 2, 1)), p => Assert.Equal(0x1D, p));
        }
    }

    [GameDataFact]
    public void Taktik_OhneScrolling_WertStehtSofort()
    {
        var d = Open("Taktik", scrolling: false);
        for (var index = 0; index < 4; index++)
        {
            var start = Value(d, index);
            var delta = start == 0 ? 1 : -1;
            var before = Area(d, Mode(index).Field);
            ClickArrow(d, index, delta);
            Assert.Equal(start + delta, Value(d, index));
            var after = d.Surface.Pixels.ToArray();
            Assert.NotEqual(before, Area(d, Mode(index).Field));
            d.Frame();
            Assert.Equal(after, d.Surface.Pixels);
            ClickArrow(d, index, -delta); // sofort wieder bereit
            Assert.Equal(start, Value(d, index));
        }
    }

    /// <summary>[ABWEICHUNG] Auch die Taktik des Nationalteams folgt der Option des Managers am Zug; das Original rollt dort immer (0x125).</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TaktikDesNationalteams_FolgtDerOptionDesManagersAmZug(bool scrolling)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.National.AppointNationalCoach(d.Game.ActiveManager);
        d.Game.ActiveManager.SetScrolling(scrolling);
        var back = d.Host.Current!;
        var tactics = TacticsScreen.ForNational(d.Host, back, () => back);
        d.Host.Show(tactics);
        d.Frame();
        var mode = d.Game.National.NationalCoach!.Tactics.EffortMode;
        Assert.Equal((TacticMode)0, mode);
        ClickArrow(d, 2, 1);
        Assert.Equal((TacticMode)1, d.Game.National.NationalCoach!.Tactics.EffortMode);
        Assert.Equal(scrolling, tactics.IsRolling);
    }

    /// <summary>
    /// Merker je Taste (0x0FECF): Ein Klick während der Bewegung wirkt danach; kommt ein Rechtsklick dazu, zählt erst der linke, seine Bewegung
    /// läuft aus, dann schließt der rechte den Bildschirm.
    /// </summary>
    [GameDataFact]
    public void Taktik_KlickUndRechtsklickWaehrendDerBewegung_ErstLinksDannRechts()
    {
        var d = Open("Taktik");
        var screen = d.Host.Current;
        var arrows = TacticsScreen.LineChangeArrows;
        for (var i = 0; i < 6; i++)
        {
            ClickArrow(d, 1, -1);
            Settle(d);
        }
        ClickArrow(d, 1, 1);
        ClickArrow(d, 1, 1);
        ClickArrow(d, 1, 1); // nur ein Merker
        d.RightClick(200, 200);
        Assert.Equal(1, Value(d, 1));
        void Rest(int frames)
        {
            for (var i = 0; i < frames; i++)
                d.Move(arrows.X + 3, arrows.Bottom - 3);
        }
        Rest(TacticsScreen.ModeHeight - 3);
        Assert.Equal(1, Value(d, 1));
        Rest(1);
        Assert.Equal(2, Value(d, 1));
        Assert.Same(screen, d.Host.Current);
        Rest(TacticsScreen.ModeHeight);
        Assert.Same(screen, d.Host.Current);
        Rest(1);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(2, Value(d, 1));
    }

    /// <summary>Startet der gemerkte Linksklick keine neue Bewegung (Blockreiter), wirkt der gemerkte Rechtsklick gleich danach.</summary>
    [GameDataFact]
    public void Taktik_KlickOhneNeueBewegungUndRechtsklick_BeideWirken()
    {
        var d = Open("Taktik");
        var screen = Assert.IsType<TacticsScreen>(d.Host.Current);
        Assert.Equal(0, screen.Block);
        ClickArrow(d, 2, 1);
        Assert.True(screen.IsRolling);
        var tab = TacticsScreen.BlockTab(2);
        d.Click(tab.X + 5, tab.Y + 5);
        d.RightClick(tab.X + 5, tab.Y + 5);
        for (var i = 0; i < TacticsScreen.ModeHeight - 2; i++)
            d.Move(tab.X + 5, tab.Y + 5);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(0, screen.Block);
        d.Move(tab.X + 5, tab.Y + 5);
        Assert.Equal(2, screen.Block);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>Taktik des eigenen Vereins als Eingriff in ein laufendes Live-Spiel.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live, TacticsScreen Tactics) OpenInMatch()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.View.Game.Options.MatchSpeed = 0;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        d.Frames(300);
        var side = Assert.Single(live.Session.Shown).HomeTeam!.Managed ? 0 : 1;
        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        return (d, live, Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host)));
    }

    /// <summary>[ORIGINAL] Im Spiel ist die Schrift des Torwartfelds 7 (0x47F5E–0x47F6A), auch auf der Walze; die anderen Felder bleiben 0x1E.</summary>
    [GameDataFact]
    public void TaktikImSpiel_TorwartfeldInFarbe7()
    {
        var (d, _, tactics) = OpenInMatch();
        void AssertColors()
        {
            for (var index = 0; index < 4; index++)
                Assert.Equal(new byte[] { 4, index == 0 ? (byte)7 : (byte)0x1E }, Area(d, Mode(index).Field).Distinct().Order());
        }
        AssertColors();
        ClickArrow(d, 0, Value(d, 0) == 0 ? 1 : -1);
        Assert.True(tactics.IsRolling);
        d.Frames(TacticsScreen.ModeHeight / 2);
        AssertColors();
        Settle(d);
        AssertColors();
    }

    /// <summary>Auch beim Eingriff im Spiel rollt die Taktik, und die gemerkten Klicks kommen einzeln an.</summary>
    [GameDataFact]
    public void TaktikImSpiel_RolltUndSchliesstNachDemGemerktenKlick()
    {
        var (d, live, tactics) = OpenInMatch();
        ClickArrow(d, 2, 1);
        Assert.True(tactics.IsRolling);
        Assert.Equal(1, Value(d, 2));
        ClickArrow(d, 2, 1);
        d.RightClick(5, 5);
        for (var i = 0; i < 2 * (TacticsScreen.ModeHeight + 1) - 2; i++) // zwei Bewegungen, zwei Bilder sind schon vorbei
        {
            Assert.Same(tactics, LiveIntervention.Current(d.Host));
            d.Move(TacticsScreen.EffortArrows.X + 3, TacticsScreen.EffortArrows.Bottom - 3);
        }
        Assert.Equal(2, Value(d, 2));
        Assert.Same(live, d.Host.Current);
    }

    // ---- Bandenwerbung ---------------------------------------------------------------------------------------------

    private static ScreenDriver Advertising(AdSlotKind kind, bool scrolling = true)
    {
        var d = Open("Werbung", scrolling);
        var r = kind == AdSlotKind.Fernsehen ? AdvertisingScreen.TvPanel : AdvertisingScreen.BoardRect(3);
        d.Click(r.X + 5, r.Y + 5);
        return d;
    }

    private static AdvertisingScreen Screen(ScreenDriver d) => Assert.IsType<AdvertisingScreen>(d.Host.Current);

    /// <summary>Text- und Knopffeld, das vor der Bewegung gelöscht wird (0x2A9BD–0x2A9E6).</summary>
    private static readonly Rect Panel = new(152, 169, 163, 41);

    /// <summary>Alle Angebote hin und zurück: 26 Bilder, je Bild eine Zeile weiter in kb\11, Texte und Knöpfe erst danach.</summary>
    [GameDataTheory]
    [InlineData(AdSlotKind.Bande, 0)]
    [InlineData(AdSlotKind.Fernsehen, 35)]
    public void Werbung_LogoRolltZeileFuerZeile(AdSlotKind kind, int column)
    {
        var d = Advertising(kind);
        var logos = d.Host.Assets.Image(AdvertisingScreen.Logos);
        var empty = d.Host.Assets.Image(AdvertisingScreen.Background);
        var count = Sponsor.For(kind).Count;
        d.Click(AdvertisingScreen.ArrowDown.X + 3, AdvertisingScreen.ArrowDown.Y + 3);
        d.Frames(AdvertisingScreen.LogoStrip + 1);
        Assert.Equal(0, Screen(d).Cursor);
        foreach (var delta in new[] { 1, -1 })
            for (var step = 1; step < count; step++)
            {
                var from = Screen(d).Cursor;
                var arrow = delta > 0 ? AdvertisingScreen.ArrowDown : AdvertisingScreen.ArrowUp;
                d.Click(arrow.X + 3, arrow.Y + 3);
                Assert.Equal(from + delta, Screen(d).Cursor);
                for (var n = 0; n <= 25; n++, d.Frame())
                {
                    var top = 25 * from + delta * n;
                    byte[] expected = [.. Enumerable.Range(0, 35 * 25).Select(i => logos.Pixels[(top + i / 35) * logos.Width + column + i % 35])];
                    Assert.True(expected.AsSpan().SequenceEqual(Area(d, AdvertisingScreen.LogoArea)), $"{from} {delta:+0;-0}, Bild {n}");
                    byte[] blank = [.. Enumerable.Range(0, Panel.W * Panel.H).Select(i => empty.Pixels[(Panel.Y + i / Panel.W) * empty.Width + Panel.X + i % Panel.W])];
                    Assert.True(blank.AsSpan().SequenceEqual(Area(d, Panel)), $"Texte in Bild {n}");
                }
                Assert.Contains(Screen(d).PanelTexts(), t => t.Text == Sponsor.For(kind)[from + delta].Name);
                Assert.False(Enumerable.Range(0, Panel.W * Panel.H).All(i =>
                    empty.Pixels[(Panel.Y + i / Panel.W) * empty.Width + Panel.X + i % Panel.W] == Area(d, Panel)[i]));
            }
        d.Click(AdvertisingScreen.ArrowUp.X + 3, AdvertisingScreen.ArrowUp.Y + 3); // am Anschlag
        var rest = Area(d, Panel);
        d.Frame();
        Assert.Equal(0, Screen(d).Cursor);
        Assert.Equal(rest, Area(d, Panel));
    }

    /// <summary>
    /// Ohne Option stehen Logo und Texte sofort da, danach 3 Takte der BIOS-Uhr Pause (0x2AE6F, 0x130EE(10)); die gehaltene Taste blättert in
    /// diesem Takt weiter, bis sie losgelassen wird.
    /// </summary>
    [GameDataFact]
    public void Werbung_OhneScrolling_SofortUndPauseJeSchritt()
    {
        var d = Advertising(AdSlotKind.Bande, scrolling: false);
        var logos = d.Host.Assets.Image(AdvertisingScreen.Logos);
        Assert.Equal(10, AdvertisingScreen.StepPauseFrames);
        for (var i = 0; i < 4 * (AdvertisingScreen.StepPauseFrames + 1); i++)
        {
            Hold(d, AdvertisingScreen.ArrowDown, first: i == 0);
            var cursor = i / (AdvertisingScreen.StepPauseFrames + 1);
            Assert.Equal(cursor, Screen(d).Cursor);
            byte[] expected = [.. Enumerable.Range(0, 35 * 25).Select(p => logos.Pixels[(25 * cursor + p / 35) * logos.Width + p % 35])];
            Assert.Equal(expected, Area(d, AdvertisingScreen.LogoArea));
        }
        d.Frames(3 * AdvertisingScreen.StepPauseFrames);
        Assert.Equal(3, Screen(d).Cursor);
    }

    /// <summary>Kurzer Klick: ein Schritt, auch wenn die Taste erst während der Bewegung losgelassen wird.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Werbung_KurzerKlick_EinSchritt(bool scrolling)
    {
        var d = Advertising(AdSlotKind.Bande, scrolling);
        for (var i = 0; i < 8; i++)
            Hold(d, AdvertisingScreen.ArrowDown, first: i == 0);
        d.Frames(60);
        Assert.Equal(0, Screen(d).Cursor);
    }

    /// <summary>
    /// [APPROX] Ein Klick auf den anderen Pfeil während der Bewegung wirkt danach dort; das Original blättert noch einmal in die alte Richtung
    /// (0x4BAC9, Ereignis 1 vor 2) und stünde hier auf 5.
    /// </summary>
    [GameDataFact]
    public void Werbung_KlickAufAnderenPfeilWaehrendDerBewegung_WirktDort()
    {
        var d = Advertising(AdSlotKind.Bande);
        var (up, down) = (AdvertisingScreen.ArrowUp, AdvertisingScreen.ArrowDown);
        for (var i = 0; i < 4; i++)
        {
            d.Click(down.X + 3, down.Y + 3);
            d.Settle();
        }
        Assert.Equal(3, Screen(d).Cursor);
        d.Click(down.X + 3, down.Y + 3);
        d.Frames(2);
        d.Click(up.X + 3, up.Y + 3);
        Assert.Equal(4, Screen(d).Cursor);
        for (var i = 0; i < 3 * (AdvertisingScreen.LogoStrip + 1); i++)
            d.Move(up.X + 3, up.Y + 3);
        Assert.Equal(3, Screen(d).Cursor);
    }

    /// <summary>[APPROX] Der erste Schritt vom Vertrag aus rollt von der leeren, schwarzen Fläche, auch rückwärts vom Ende.</summary>
    [GameDataTheory]
    [InlineData(AdSlotKind.Bande, 1)]
    [InlineData(AdSlotKind.Bande, -1)]
    [InlineData(AdSlotKind.Fernsehen, 1)]
    [InlineData(AdSlotKind.Fernsehen, -1)]
    public void Werbung_ErsterSchritt_RolltAusDemSchwarzen(AdSlotKind kind, int delta)
    {
        var d = Advertising(kind);
        var arrow = delta > 0 ? AdvertisingScreen.ArrowDown : AdvertisingScreen.ArrowUp;
        d.Click(arrow.X + 3, arrow.Y + 3);
        Assert.Equal(delta > 0 ? 0 : Sponsor.For(kind).Count - 1, Screen(d).Cursor);
        for (var n = 0; n <= 25; n++, d.Frame())
        {
            var logo = Area(d, AdvertisingScreen.LogoArea);
            var black = delta > 0 ? logo.Take(35 * (25 - n)) : logo.Skip(35 * n);
            Assert.All(black, p => Assert.Equal(Colors.Black, p));
        }
        d.Frame();
        Assert.Contains(Screen(d).PanelTexts(), t => t.Text == Sponsor.For(kind)[Screen(d).Cursor].Name);
    }
}
