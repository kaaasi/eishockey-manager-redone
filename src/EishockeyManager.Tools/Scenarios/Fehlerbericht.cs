using EishockeyManager.UI;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>[REMAKE] Fenster „Fehler melden“ (F12) über Hauptmenü, Live-Spiel und der Meldung ohne Spielordner. Schreibt keinen Bericht.</summary>
internal static class Fehlerbericht
{
    [Scenario("fehlerbericht")]
    private static void Run(ScreenDriver d)
    {
        d.StartNewGame();
        d.Frame();
        var window = new BugReportWindow(d.Surface, d.Host.Assets);
        Show(d, window, "01_leer");
        Send(window);
        Show(d, window, "02_leer_gespeichert");
        Type(window, "Beim Klick auf „Verträge“ steht für Müller der falsche Betrag.\nErwartet: 12.000 DM\nGezeigt: 0 DM");
        Show(d, window, "03_text");
        for (var i = 1; i <= 14; i++)
            Type(window, $"\nZeile {i} einer langen Beschreibung");
        Update(window, i => i.Keys.Add(Key.Up));
        Show(d, window, "04_gerollt");
        Send(window);
        Show(d, window, "05_abgelegt");

        d.Game.Options.MatchSpeed = 0;
        d.NextDay();
        for (var guard = 0; d.Host.Current is not LiveMatchScreen; guard++)
        {
            if (guard > 2000)
                throw new InvalidOperationException("Kein Live-Bildschirm erreicht.");
            d.Frame();
        }
        d.Frames(200);
        window = new BugReportWindow(d.Surface, d.Host.Assets);
        Type(window, "Die Uhr steht.");
        Show(d, window, "06_live");

        new GameFolderNotice("Kein Spielordner gefunden.", null).Draw(d.Surface);
        window = new BugReportWindow(d.Surface, null);
        Type(window, "Der Ordner lässt sich nicht wählen.");
        Show(d, window, "07_ohne_spielordner");
    }

    private static void Show(ScreenDriver d, BugReportWindow window, string name)
    {
        window.Draw(d.Surface);
        d.Save(name);
    }

    private static void Type(BugReportWindow window, string text)
    {
        foreach (var (line, i) in text.Split('\n').Select((l, i) => (l, i)))
        {
            if (i > 0)
                Update(window, f => f.Keys.Add(Key.Enter));
            Update(window, f => f.Text = line);
        }
    }

    private static void Send(BugReportWindow window) => Update(window, i => i.Keys.Add(Key.Enter), control: true);

    private static void Update(BugReportWindow window, Action<InputState> setup, bool control = false)
    {
        var input = new InputState();
        setup(input);
        window.Update(input, new BugReportKeys(Control: control), _ => @"C:\Spiele\Eishockey Manager\Fehlerberichte\2026-12-24_153000");
    }
}
