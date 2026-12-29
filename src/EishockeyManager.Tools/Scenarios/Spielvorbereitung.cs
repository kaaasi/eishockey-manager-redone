using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>Spielvorbereitung. Vergleich: Rand um das gewählte Porträt mit <c>speedrun_t1_00057</c> (dort nur oben und unten), bei der Vereinsauswahl um das Wappen,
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
            if (n == 4)
                d.Save("03b_pfeil_gedrueckt");
            d.Frame(); // losgelassen
            d.Frames(SetupRoll.Frames / 2);
            d.Save($"{n++:00}_{slider}_rollt");
            d.Frames(SetupRoll.Frames / 2);
            d.Save($"{n++:00}_{slider}_steht");
        }
        d.Click(SetupScreen.LogoArea(0).X + 10, SetupScreen.LogoArea(0).Y + 10);
        d.Save("12_vereinsauswahl_rand_am_wappen");
        // Ohne Modus zählt nichts für die Bestenliste: leerer Haken statt Notizblock
        d.Press(Key.Escape);
        d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
        d.Click(SetupScreen.ModeGlobeHit.X + 5, SetupScreen.ModeGlobeHit.Y + 5);
        d.Save("13_beide_modi_aus");
    }
}
