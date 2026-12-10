using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// H-A9 – Manager in der Spielvorbereitung entfernen (Handbuch S. 12). [ORIGINAL] em.exe Datei 0x28A8F–0x28B95: Klicks links vom
/// Namensfeld (x &lt; 45, Porträt) oder rechts davon (136 &lt; x &lt; 178, Wappenfeld) mit Ereignis 3 (rechte Taste, DGROUP 0x5A16)
/// leeren die Zeile; das Namensfeld (45 ≤ x ≤ 136) gehört nicht dazu. DOSBox-Beleg ohne Spielstand: Rechtsklick auf Porträt
/// (25|60) und Wappenfeld (157|60) entfernt, auf den Namen (90|50) nicht (Bilder <c>dreste_ha9_*.png</c> im Referenz-Repo).
/// </summary>
public class SetupRemoveManagerTests
{
    private static (ScreenDriver Driver, SetupScreen Screen) Open()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        return (d, Assert.IsType<SetupScreen>(d.Host.Current));
    }

    private static void AddManager(ScreenDriver d, string name)
    {
        var area = SetupScreen.NameArea(0);
        d.Click(area.X + 5, area.Y + 5);
        var cell = SetupScreen.HeadCell(0);
        d.Click(cell.X + 5, cell.Y + 5);
        d.Type(name);
        d.Press(Key.Enter);
    }

    [GameDataFact]
    public void RightClickOnName_KeepsManager()
    {
        var (d, screen) = Open();
        AddManager(d, "aa");
        Assert.Single(screen.Setup.Managers);

        d.RightClick(90, 50);

        Assert.Equal("aa", Assert.Single(screen.Setup.Managers).Name);
        Assert.IsType<SetupScreen>(d.Host.Current);
    }

    [GameDataTheory]
    [InlineData(25, 60)] // Porträt
    [InlineData(157, 60)] // Wappenfeld
    public void RightClickOnPortraitOrCrest_RemovesManager(int x, int y)
    {
        var (d, screen) = Open();
        AddManager(d, "aa");
        Assert.Single(screen.Setup.Managers);

        d.RightClick(x, y);

        Assert.Empty(screen.Setup.Managers);
        Assert.IsType<SetupScreen>(d.Host.Current);
    }
}
