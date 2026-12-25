using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Live-Auslosung im Spielablauf. Vergleich: Frage mit <c>oberflaeche_0346.png</c>, einzelner
/// Platz mit <c>oberflaeche_0350.png</c>, fertige Ziehung mit <c>oberflaeche_0355.png</c>, Übersicht mit <c>oberflaeche_0400.png</c>.
/// </summary>
internal static class DebPokalAuslosung
{
    [Scenario("debpokal-auslosung")]
    private static void Live(ScreenDriver d)
    {
        d.StopAtDebCupDraw = true;
        d.StartNewGame(); // Berliner SC wie im Video

        // Spielstart: Frage an alle (Video 3:40–3:46)
        d.Frame(); d.Save("01_frage_spielstart");

        // „Aber klar“: der Streifen gleitet nach unten weg, dann ist der erste Platz aufgedeckt (Video 3:50)
        var yes = DebCupDrawLiveScreen.YesButton;
        d.Click(yes.X + 5, yes.Y + 3);
        d.Frames(DebCupDrawLiveScreen.PauseFrames + 2);
        d.Save("02a_streifen_gleitet");
        d.Frames(4);
        d.Save("02b_streifen_gleitet");
        d.Frames(DebCupDrawLiveScreen.RevealFrames - DebCupDrawLiveScreen.PauseFrames - 6);
        d.Save("02_erster_platz");

        // Taste: alle übrigen Plätze, „TASTE DRÜCKEN“ (Video 3:55)
        RevealAll(d);
        d.Save("03_fertig");

        // Danach die Übersicht „DEB-Pokalspiele“ (Video 4:00)
        d.Advance();
        d.Save("04_uebersicht");
        d.Advance();

        // Nach dem dritten Termin der ersten Runde: Frage zur Auslosung des Achtelfinales im Spieltagsablauf
        for (var guard = 0; d.Host.Current is not DebCupDrawLiveScreen && guard < 5000; guard++)
            d.Advance();
        if (d.Host.Current is not DebCupDrawLiveScreen { Round: 1 })
            throw new InvalidOperationException("Auslosung des Achtelfinales nicht erreicht.");
        d.Save("05_frage_achtelfinale");
        d.Advance();
        RevealAll(d);
        d.Save("06_achtelfinale");
    }

    /// <summary>Taste: Nach dem laufenden Platz kommt je Bild einer.</summary>
    private static void RevealAll(ScreenDriver d)
    {
        d.Advance();
        while (d.Host.Current is DebCupDrawLiveScreen { Current: DebCupDrawLiveScreen.Phase.Reveal })
            d.Frame();
    }
}
