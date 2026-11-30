using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Spur kaputt-anzeige: „Der kleine Mogelguru“ in beiden Rahmenphasen – Vergleich mit den DOSBox-Bildern
/// <c>kaputt_2_mogelguru_roter_rand.png</c> (Rahmen rot) und <c>kaputt_1_mogelguru_ohne_rand.png</c> (Rahmen aus) im Referenz-Repo.
/// </summary>
internal static class MogelguruAblauf
{
    [Scenario("mogelguru")]
    private static void Mogelguru(ScreenDriver d)
    {
        var title = new TitleScreen(d.Host);
        d.Host.Show(new MogelguruScreen(d.Host, title));
        d.Frame();
        d.Save("01_roter_rand");
        d.Frames(MogelguruScreen.BlinkFrames);
        d.Save("02_ohne_rand");
    }
}
