using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>Spielvorbereitung. Vergleich: Rand um das gewählte Porträt mit <c>speedrun_t1_00057</c> (dort nur oben und unten),
/// Regler mit <c>eisbaeren_f01_00204</c>.</summary>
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
        d.Save("03_regler_in_ruhe");
        // Alle vier Regler auf halbem Weg: je Regler ein Zwischenbild, danach der neue Wert
        (SetupSlider Slider, int Delta)[] steps = [(SetupSlider.Level, -1), (SetupSlider.Duration, -1), (SetupSlider.StartLeague, 1), (SetupSlider.StartStrength, 1)];
        var n = 4;
        foreach (var (slider, delta) in steps)
        {
            var arrow = delta < 0 ? SetupScreen.ArrowUp((int)slider) : SetupScreen.ArrowDown((int)slider);
            d.Click(arrow.X + 5, arrow.Y + 3);
            d.Frames(SetupRoll.Frames / 2);
            d.Save($"{n++:00}_{slider}_rollt");
            d.Frames(SetupRoll.Frames / 2);
            d.Save($"{n++:00}_{slider}_steht");
        }
    }
}
