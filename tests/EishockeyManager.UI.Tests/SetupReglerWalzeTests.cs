using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Regler der Spielvorbereitung rollen von Wert zu Wert. [ORIGINAL] em.exe Datei 0x0AF8D (Aufruf 0x28987): elf Kopien 113 × 10, je
/// Strahlrücklauf eine Zeile weiter; erster Streifen je Regler DGROUP 0x4B3E (0, 6, 10, 13).
/// </summary>
public class SetupReglerWalzeTests
{
    private static readonly int[] FirstStrip = [0, 6, 10, 13];

    private static ScreenDriver Setup()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new SetupScreen(d.Host));
        d.Frame();
        return d;
    }

    private static int[] Values(ScreenDriver d)
    {
        var s = ((SetupScreen)d.Host.Current!).Setup;
        return [s.Level, (int)s.Duration, (int)s.StartLeague, (int)s.StartStrength];
    }

    /// <summary>Pfeil drücken und im nächsten Bild loslassen; danach gilt der neue Wert.</summary>
    private static void Click(ScreenDriver d, int row, int delta)
    {
        Press(d, row, delta);
        d.Frame();
    }

    /// <summary>Nur das Bild, in dem die Taste gedrückt wird.</summary>
    private static void Press(ScreenDriver d, int row, int delta)
    {
        var arrow = delta < 0 ? SetupScreen.ArrowUp(row) : SetupScreen.ArrowDown(row);
        d.Click(arrow.X + 2, arrow.Y + 2);
    }

    /// <summary>Taste an der Stelle gehalten, ein Bild.</summary>
    private static void Hold(ScreenDriver d, int x, int y, bool first, bool right = false) =>
        d.Frame(i => { i.MouseX = x; i.MouseY = y; i.LeftDown = true; i.LeftClick = first; i.RightClick = i.RightDown = right; });

    /// <summary>Zeigt der Pfeil die gedrückte Grafik aus kb\4 (20 | 87 + 9 · unten)?</summary>
    private static bool ShowsPressed(ScreenDriver d, int row, bool down)
    {
        var image = d.Host.Assets.Image(ArrowPair.Image);
        for (var y = 0; y < 8; y++)
        {
            var shown = d.Surface.Pixels.AsSpan((78 + 28 * row + (down ? 9 : 0) + y) * Surface.Width + 310, 10);
            if (!shown.SequenceEqual(image.Pixels.AsSpan((87 + (down ? 9 : 0) + y) * image.Width + 20, 10)))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Der Pfeil bleibt gedrückt, solange die linke Taste unten ist, auch neben dem Pfeil (0x28834–0x288A6); erst das Loslassen, gleich wo,
    /// zeichnet ihn ungedrückt und ändert den Wert (0x288A8–0x2890A). Rechtsklicks in dieser Zeit gehen verloren.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    [InlineData(3, -1)]
    public void Pfeil_GedruecktBisZumLoslassen(int row, int delta)
    {
        var d = SetupWithManager("AA");
        var arrow = delta < 0 ? SetupScreen.ArrowUp(row) : SetupScreen.ArrowDown(row);
        var before = Values(d);
        Assert.False(ShowsPressed(d, row, delta > 0));
        for (var i = 0; i < 20; i++)
        {
            Hold(d, i < 5 ? arrow.X + 3 : 20, i < 5 ? arrow.Y + 3 : 60, first: i == 0, right: i == 8);
            Assert.True(ShowsPressed(d, row, delta > 0), $"Bild {i}");
            Assert.False(ShowsPressed(d, row, delta < 0));
            Assert.Equal(before, Values(d));
            AssertAllShowTheirValue(d);
        }
        d.Move(20, 60);
        Assert.False(ShowsPressed(d, row, delta > 0));
        before[row] += delta;
        Assert.Equal(before, Values(d));
        d.Frames(SetupRoll.Frames + 1);
        Assert.Equal(before, Values(d));
        Assert.Single(((SetupScreen)d.Host.Current!).Setup.Managers); // der Rechtsklick auf dem Porträt wirkte nicht
    }

    /// <summary>
    /// Klickfläche: x &gt; 308 und 77 &lt; y &lt; 95 je Regler (0x287EA–0x28806). Zeile 86 zeigt den oberen Pfeil gedrückt und ändert nichts
    /// (0x2880B–0x28831: weder &gt; noch &lt;). Das Feld selbst und die rechte Taste wirken nicht (0x286EC).
    /// </summary>
    [GameDataTheory]
    [InlineData(250, 86, 0, false)] // Feld
    [InlineData(308, 90, 0, false)]
    [InlineData(309, 90, 1, true)]
    [InlineData(319, 90, 1, true)]
    [InlineData(314, 77, 0, false)]
    [InlineData(314, 78, -1, true)]
    [InlineData(314, 85, -1, true)]
    [InlineData(314, 86, 0, true)]
    [InlineData(314, 87, 1, true)]
    [InlineData(314, 94, 1, true)]
    [InlineData(314, 95, 0, false)]
    public void Klickflaeche_NurPfeile(int x, int y, int delta, bool pressed)
    {
        for (var row = 0; row < 4; row++)
        {
            var d = Setup();
            if (row > 1)
                d.StepSetup((SetupSlider)row, 1); // Start-Liga und Start-Stärke auf 1 bzw. 2
            if (row == 3 || row < 2)
                d.StepSetup((SetupSlider)row, -1); // überall Platz nach beiden Seiten
            var before = Values(d);
            var at = y + 28 * row;
            d.RightClick(x, at);
            d.Frames(2);
            Assert.False(ShowsPressed(d, row, false) || ShowsPressed(d, row, true));
            d.Click(x, at);
            Assert.Equal(pressed, ShowsPressed(d, row, delta > 0));
            Assert.Equal(before, Values(d));
            d.Frame();
            before[row] += delta;
            Assert.Equal(before, Values(d));
        }
    }

    /// <summary>[REMAKE] Loslassen und neuer Klick im selben Bild: Der Schritt gilt, der neue Klick wirkt nach der Bewegung.</summary>
    [GameDataFact]
    public void LoslassenMitNeuemKlick_BeideWirken()
    {
        var d = Setup();
        Press(d, 0, -1);
        Press(d, 0, -1);
        Assert.Equal(2, Values(d)[0]);
        d.Frames(SetupRoll.Frames);
        Assert.Equal(2, Values(d)[0]);
        d.Move(314, 80); // die Taste ist längst los, der Klick wirkt an der Stelle der Maus
        d.Frame();
        Assert.Equal(1, Values(d)[0]);
    }

    /// <summary>Zeigt das Feld des Reglers den Ausschnitt 113 × 10 ab Zeile <paramref name="sourceY"/> von kb\1?</summary>
    private static bool Shows(ScreenDriver d, int row, int sourceY)
    {
        var image = d.Host.Assets.Image(SetupScreen.Elements);
        for (var y = 0; y < 10; y++)
        {
            var shown = d.Surface.Pixels.AsSpan((81 + 28 * row + y) * Surface.Width + 195, 113);
            if (!shown.SequenceEqual(image.Pixels.AsSpan((sourceY + y) * image.Width, 113)))
                return false;
        }
        return true;
    }

    private static void AssertAllShowTheirValue(ScreenDriver d, int except = -1)
    {
        var values = Values(d);
        for (var row = 0; row < 4; row++)
            if (row != except)
                Assert.True(Shows(d, row, 10 * (FirstStrip[row] + values[row])), $"Regler {row}");
    }

    [GameDataTheory]
    [InlineData(0, -1)]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    [InlineData(3, -1)]
    [InlineData(3, 1)]
    public void Regler_RolltZeileFuerZeile(int row, int delta)
    {
        var d = Setup();
        var old = Values(d)[row];
        var from = 10 * (FirstStrip[row] + old);
        Click(d, row, delta);
        Assert.Equal(old + delta, Values(d)[row]); // der Wert gilt mit dem Loslassen (0x2890A), nur das Bild kommt nach
        for (var n = 0; n <= 10; n++)
        {
            Assert.True(Shows(d, row, from + delta * n), $"Bild {n}");
            AssertAllShowTheirValue(d, except: row);
            d.Frame();
        }
        AssertAllShowTheirValue(d);
    }

    /// <summary>Zurück über den ganzen Bereich: jeder Schritt jedes Reglers rollt, am Anschlag bewegt sich nichts (0x28922–0x28948).</summary>
    [GameDataFact]
    public void AlleWerte_RollenNurBeiAenderung()
    {
        var d = Setup();
        int[] maximum = [5, 3, 2, 2];
        var rolled = new int[4];
        for (var row = 0; row < 4; row++)
        {
            for (var press = 0; press < 2 * maximum[row] + 6; press++)
            {
                var delta = press <= maximum[row] + 1 ? -1 : 1;
                var before = Values(d)[row];
                Click(d, row, delta);
                d.Frame();
                if (Values(d)[row] == before)
                    Assert.True(Shows(d, row, 10 * (FirstStrip[row] + before)));
                else
                {
                    Assert.True(Shows(d, row, 10 * (FirstStrip[row] + before) + delta));
                    rolled[row]++;
                    d.Frames(SetupRoll.Frames);
                }
                AssertAllShowTheirValue(d);
            }
            Assert.Equal(maximum[row], Values(d)[row]);
        }
        Assert.Equal([3 + 5, 3 + 3, 0 + 2, 1 + 2], rolled); // Vorgaben 3, 3, 0, 1
    }

    /// <summary>„Eine Saison“ sperrt die Start-Liga (0x2891C): keine Bewegung.</summary>
    [GameDataFact]
    public void GesperrteStartLiga_RolltNicht()
    {
        var d = Setup();
        for (var i = 0; i < 3; i++)
            d.StepSetup(SetupSlider.Duration, -1);
        Assert.Equal(0, Values(d)[1]);
        Click(d, 2, 1);
        d.Frame();
        Assert.Equal(0, Values(d)[2]);
        AssertAllShowTheirValue(d);
    }

    /// <summary>Die Knöpfe des Spielmodus springen auch im Original (0x28754–0x287D7: nur eine Kopie je Knopf).</summary>
    [GameDataFact]
    public void Spielmodus_SpringtOhneBewegung()
    {
        var d = Setup();
        var before = d.Surface.Pixels.ToArray();
        d.Click(SetupScreen.ModeGlobeHit.X + 5, SetupScreen.ModeGlobeHit.Y + 5);
        var after = d.Surface.Pixels.ToArray();
        Assert.NotEqual(before, after);
        d.Frames(3);
        Assert.Equal(after, d.Surface.Pixels);
    }

    /// <summary>
    /// Klicks während der Bewegung: gemerkt wird einer je Taste (0x0FECF), er wirkt nach der Bewegung dort, wo die Maus dann steht
    /// (0x285D3–0x285E6).
    /// </summary>
    [GameDataFact]
    public void KlicksWaehrendDerBewegung_EinerWirktDanach()
    {
        var d = Setup();
        Click(d, 0, -1); // Level 3 → 2
        for (var i = 0; i < 4; i++)
        {
            Press(d, 0, -1);
            Assert.Equal([2, 3, 0, 1], Values(d));
        }
        Assert.True(Shows(d, 0, 10 * 3 - 4)); // unbeirrt weitergerollt
        var other = SetupScreen.ArrowDown(3);
        for (var i = 4; i < SetupRoll.Frames; i++)
            d.Move(other.X + 2, other.Y + 2);
        Assert.Equal([2, 3, 0, 1], Values(d));
        d.Move(other.X + 2, other.Y + 2);
        Assert.True(ShowsPressed(d, 3, down: true));
        Assert.Equal([2, 3, 0, 1], Values(d));
        d.Frame();
        Assert.Equal([2, 3, 0, 2], Values(d));
        d.Frames(3 * SetupRoll.Frames);
        Assert.Equal([2, 3, 0, 2], Values(d));
        AssertAllShowTheirValue(d);
    }

    /// <summary>Schnelles Weiterklicken auf demselben Pfeil: Schritt für Schritt, jede Bewegung läuft zu Ende.</summary>
    [GameDataFact]
    public void DauerndesKlicken_EinSchrittJeBewegung()
    {
        var d = Setup();
        for (var i = 0; i < 3 * (SetupRoll.Frames + 2); i++)
            Press(d, 0, -1);
        Assert.Equal(0, Values(d)[0]);
        d.Frames(SetupRoll.Frames + 2);
        AssertAllShowTheirValue(d);
    }

    /// <summary>Auch „Los jetzt!“ und Enter warten das Ende der Bewegung ab.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LosJetzt_WaehrendDerBewegung(bool key)
    {
        var d = Setup();
        d.Click(20, 60);
        d.Click(SetupScreen.HeadCell(0).X + 5, SetupScreen.HeadCell(0).Y + 5);
        d.Type("Name");
        d.Press(Key.Enter);
        d.ChooseClub(2);
        var setup = d.Host.Current;
        Click(d, 0, 1);
        var (x, y) = (SetupScreen.StartButton.X + 5, SetupScreen.StartButton.Y + 5);
        if (key)
            d.Press(Key.Enter);
        else
            d.Click(x, y);
        for (var i = 1; i < SetupRoll.Frames; i++)
            d.Move(x, y);
        Assert.Same(setup, d.Host.Current);
        d.Move(x, y);
        Assert.NotSame(setup, d.Host.Current);
    }

    private static ScreenDriver SetupWithManager(string name)
    {
        var d = Setup();
        d.Click(20, 60);
        d.Click(SetupScreen.HeadCell(0).X + 5, SetupScreen.HeadCell(0).Y + 5);
        d.Type(name);
        d.Press(Key.Enter);
        return d;
    }

    /// <summary>
    /// [REMAKE] Klick ins Namensfeld während der Bewegung, danach Text: Er kommt vollständig und in der getippten Reihenfolge an, egal ob das
    /// letzte Zeichen noch in die Bewegung, in das Bild des gemerkten Klicks oder dahinter fällt.
    /// </summary>
    [GameDataFact]
    public void TextNachGemerktemKlickInsNamensfeld_GehtNichtVerloren()
    {
        for (var wait = 0; wait <= SetupRoll.Frames + 2; wait++)
        {
            var d = SetupWithManager("AA");
            var manager = ((SetupScreen)d.Host.Current!).Setup.Managers.Single();
            Click(d, 0, 1);
            d.Frame();
            d.Click(100, 50);
            d.Type("B");
            d.Frames(wait);
            Assert.Equal(wait < SetupRoll.Frames - 1 ? "AA" : "AAB", manager.Name);
            d.Type("C");
            d.Frames(SetupRoll.Frames + 1);
            Assert.True(manager.Name == "AABC", $"{wait} Bilder Abstand: {manager.Name}");
        }
    }

    /// <summary>[REMAKE] Text ohne gemerkten Klick oder vor ihm gehört wie ohne Bewegung zu keiner Namenseingabe.</summary>
    [GameDataFact]
    public void TextVorDemKlickInsNamensfeld_BleibtOhneWirkung()
    {
        var d = SetupWithManager("AA");
        var manager = ((SetupScreen)d.Host.Current!).Setup.Managers.Single();
        Click(d, 0, 1);
        d.Type("X");
        d.Click(100, 50);
        d.Frames(SetupRoll.Frames + 1);
        d.Type("B");
        Assert.Equal("AAB", manager.Name);
        d.Press(Key.Enter);
        Click(d, 0, -1);
        d.Type("X");
        d.Frames(SetupRoll.Frames + 1);
        d.Click(100, 50);
        d.Frames(2);
        Assert.Equal("AAB", manager.Name);
    }

    /// <summary>Auch der Rechtsklick wird gemerkt (0x0FECF, Ereignis 3): Auf dem Porträt leert er die Zeile erst nach der Bewegung (0x28A8F).</summary>
    [GameDataFact]
    public void RechtsklickWaehrendDerBewegung_WirktDanach()
    {
        var d = SetupWithManager("AA");
        var managers = ((SetupScreen)d.Host.Current!).Setup.Managers;
        Click(d, 0, 1);
        d.RightClick(20, 60);
        d.Frames(SetupRoll.Frames - 1);
        Assert.Single(managers);
        d.Frame();
        Assert.Empty(managers);
    }
}
