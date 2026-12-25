using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>Spielvorbereitung. Vergleich: Rand um das gewählte Porträt mit <c>speedrun_t1_00057</c> (dort nur oben und unten).</summary>
internal static class Spielvorbereitung
{
    [Scenario("spielvorbereitung")]
    private static void Run(ScreenDriver d)
    {
        d.Host.Show(new SetupScreen(d.Host));
        d.Click(20, 60);
        d.Save("01_kopfwahl_leer");
        d.Click(SetupScreen.HeadCell(6).X + 5, SetupScreen.HeadCell(6).Y + 5);
        d.Save("02_portraet_mit_rand");
        d.Type("Name");
        d.Press(Key.Enter);
    }
}
