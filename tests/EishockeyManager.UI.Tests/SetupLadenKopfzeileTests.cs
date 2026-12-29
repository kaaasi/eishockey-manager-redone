using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Laden aus der Spielvorbereitung. [ORIGINAL] em.exe Datei 0x28EB7–0x28F54: Linksklick (Ereignis 1, DGROUP 0x5A16) mit
/// y &lt; 33 (Kopfzeile mit dem Schriftzug, jedes x) ruft den Laden-Dialog (0x140:0x61, Datei 0x5C3E3), nur wenn das
/// Argument der Spielvorbereitung gesetzt ist (Aufruf vom Spielstart Datei 0x43A61 mit 1, Kachel „Neuer“ Datei 0x45755 mit 0).
/// Ein offenes Auswahlfenster wird vorher geschlossen (Datei 0x28ED2). Für das Notizbuch unten gibt es in der Klickschleife
/// (Datei 0x286AD–0x297D0) keine Abfrage; der Klick bleibt ohne Wirkung (DOSBox-Probe, Handbuch S. 10 „Kopfzeile“).
/// </summary>
public class SetupLadenKopfzeileTests
{
    private static (ScreenDriver Driver, SetupScreen Screen) Open()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        return (d, Assert.IsType<SetupScreen>(d.Host.Current));
    }

    [GameDataTheory]
    [InlineData(5, 5)]
    [InlineData(160, 20)]
    [InlineData(315, 32)]
    public void KlickAufKopfzeile_OeffnetLaden(int x, int y)
    {
        var (d, _) = Open();

        d.Click(x, y);

        Assert.IsType<SaveLoadScreen>(d.Host.Current);
    }

    [GameDataFact]
    public void KlickUnterDerKopfzeile_OeffnetNichts()
    {
        var (d, screen) = Open();

        d.Click(250, 33);

        Assert.Same(screen, d.Host.Current);
    }

    [GameDataFact]
    public void KlickAufNotizbuch_BleibtOhneWirkung()
    {
        var (d, screen) = Open();

        d.Click(SetupScreen.NotebookArea.X + 10, SetupScreen.NotebookArea.Y + 10);

        Assert.Same(screen, d.Host.Current);
    }

    [GameDataFact]
    public void KlickAufKopfzeile_BeiOffenerKopfwahl_OeffnetLaden()
    {
        var (d, screen) = Open();
        foreach (var area in new[] { SetupScreen.HeadArea(0), SetupScreen.LogoArea(1) })
        {
            d.Click(area.X + 5, area.Y + 5);
            Assert.Single(screen.Setup.Managers);

            d.Click(160, 10);

            Assert.IsType<SaveLoadScreen>(d.Host.Current);
            Assert.Empty(screen.Setup.Managers); // die angefangene Zeile bleibt leer (0x28ED2)
            d.Press(Key.Escape);
            Assert.Same(screen, d.Host.Current);
        }
    }

    [GameDataFact]
    public void KlickAufKopfzeile_ImHinzufuegenModus_OhneWirkung()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Neuer");
        var setup = Assert.IsType<SetupScreen>(d.Host.Current);
        d.Frames(3);

        d.Click(160, 10);

        Assert.Same(setup, d.Host.Current);
    }
}
