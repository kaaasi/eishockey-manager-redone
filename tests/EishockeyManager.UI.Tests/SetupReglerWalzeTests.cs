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

    private static void Click(ScreenDriver d, int row, int delta)
    {
        var arrow = delta < 0 ? SetupScreen.ArrowUp(row) : SetupScreen.ArrowDown(row);
        d.Click(arrow.X + 2, arrow.Y + 2);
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
        Assert.Equal(old + delta, Values(d)[row]); // der Wert gilt sofort (0x2890A), nur das Bild kommt nach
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
            Click(d, 0, -1);
            Assert.Equal([2, 3, 0, 1], Values(d));
        }
        Assert.True(Shows(d, 0, 10 * 3 - 4)); // unbeirrt weitergerollt
        var other = SetupScreen.ArrowDown(3);
        for (var i = 4; i < SetupRoll.Frames; i++)
            d.Move(other.X + 2, other.Y + 2);
        Assert.Equal([2, 3, 0, 1], Values(d));
        d.Move(other.X + 2, other.Y + 2);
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
        for (var i = 0; i < 3 * (SetupRoll.Frames + 1); i++)
            Click(d, 0, -1);
        Assert.Equal(0, Values(d)[0]);
        d.Frames(SetupRoll.Frames + 1);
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
            var d = SetupWithManager("A");
            var manager = ((SetupScreen)d.Host.Current!).Setup.Managers.Single();
            Click(d, 0, 1);
            d.Frame();
            d.Click(100, 50);
            d.Type("B");
            d.Frames(wait);
            Assert.Equal(wait < SetupRoll.Frames - 1 ? "A" : "AB", manager.Name);
            d.Type("C");
            d.Frames(SetupRoll.Frames + 1);
            Assert.True(manager.Name == "ABC", $"{wait} Bilder Abstand: {manager.Name}");
        }
    }

    /// <summary>[REMAKE] Text ohne gemerkten Klick oder vor ihm gehört wie ohne Bewegung zu keiner Namenseingabe.</summary>
    [GameDataFact]
    public void TextVorDemKlickInsNamensfeld_BleibtOhneWirkung()
    {
        var d = SetupWithManager("A");
        var manager = ((SetupScreen)d.Host.Current!).Setup.Managers.Single();
        Click(d, 0, 1);
        d.Type("X");
        d.Click(100, 50);
        d.Frames(SetupRoll.Frames + 1);
        d.Type("B");
        Assert.Equal("AB", manager.Name);
        d.Press(Key.Enter);
        Click(d, 0, -1);
        d.Type("X");
        d.Frames(SetupRoll.Frames + 1);
        d.Click(100, 50);
        d.Frames(2);
        Assert.Equal("AB", manager.Name);
    }

    /// <summary>Auch der Rechtsklick wird gemerkt (0x0FECF, Ereignis 3): Auf dem Porträt leert er die Zeile erst nach der Bewegung (0x28A8F).</summary>
    [GameDataFact]
    public void RechtsklickWaehrendDerBewegung_WirktDanach()
    {
        var d = SetupWithManager("A");
        var managers = ((SetupScreen)d.Host.Current!).Setup.Managers;
        Click(d, 0, 1);
        d.RightClick(20, 60);
        d.Frames(SetupRoll.Frames - 1);
        Assert.Single(managers);
        d.Frame();
        Assert.Empty(managers);
    }
}
