using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>Spur pruefung-karte Teil 2 (Runde 16): gesammelte P3 mit Oberfläche.</summary>
public class SeasonEndEventsInfoBarTests
{
    /// <summary>
    /// #768: Die Infoleiste des Fensters „Saisonende – Ereignisse“ zeigt das Konto vor der Prämie. [ORIGINAL] 0x26F20 ruft je
    /// Manager zuerst das Fenster 0x26D9A (Datei 0x2700A) und bucht danach die Prämien (Datei 0x270DB–0x27258); Beleg
    /// <c>file46_2</c> (17.523.876 DM = FILE44 − April-Abschluss, „Erhaltene Prämien: 100.000 DM“). Vergleich: Kontofeld der
    /// Infoleiste (Zeilen 62–70) gleich dem Hauptmenü mit Konto − Prämie, verschieden vom Hauptmenü mit dem gebuchten Konto.
    /// Vorher rot: Das Fenster zeichnete das Konto nach der Prämie.
    /// </summary>
    [GameDataFact]
    public void SeasonEndEvents_InfoBar_ShowsMoneyBeforePremium()
    {
        // Saat 1994 (bis Spur start-lader 1993): Mit dem Lader beim Spielstart (Datei 0x439BB, anderer Zufallsverlauf) bekommt der
        // Manager bei Saat 1993 keine Prämie. Die Probe hängt an der Saat.
        // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): Saat 1995 statt 1994 – Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) und der Tageslauf 0x07169 (Datei 0x07402–0x07AEF) ziehen aus dem gemeinsamen Strom, anderer Zufallsverlauf;
        // bei Saat 1994 bekommt der Manager keine Prämie, 1993, 1995, 1996 erfüllen die Vorbedingung.
        // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A, R15-E2 = C): Saat 1994 statt 1995 – Werbung, Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom statt aus FinanceRandom (Werbeangebote des Spielstarts Datei 0x2A03B–0x2A061, Börse Datei 0x43AD5), anderer Zufallsverlauf ab dem Spielstart; bei Saat 1995 bekommt der Manager keine Prämie, unter 1993–1998 erfüllen 1994 und 1998 die Vorbedingung.
        // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): Saat 1995 statt 1994 – die Spielabrechnung 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7) aus dem gemeinsamen Strom, anderer Zufallsverlauf ab dem ersten Managerspiel; bei Saat 1994 bekommt der Manager keine Prämie, unter 1990–2005 erfüllen alle außer 1992–1994,
        // 2003 und 2004 die Vorbedingung. Rückschaltprobe: src/ von faa64d2 mit Saat 1995 rot (keine Prämie) – die Probe
        // hängt an der Saat.
        // Runde 22, Spur transfer-pool (A864, A391, R21-D2 = A): Saat 1993 statt 1995 – Verletzung außerhalb des Spiels (Datei
        // 0x07462–0x07548) verschiebt den Zufallsverlauf; bei Saat 1995 bekommt der Manager keine Prämie, bei 1993 erfüllt er die
        // Vorbedingung. Rückschaltprobe: src/ von ce658d4 mit Saat 1993 rot (alter Verlauf) – die Probe hängt an der Saat.
        // Runde 25, Spur saison-geld Teil 1 (T03, R21-D2 = A, R15-E2 = C): Saat 1994 statt 1993 – Markt-Takt random(0, 3) je Markt-Platz (A829, Datei
        // 0x07215), anderer Zufallsverlauf ab dem ersten Takttag; bei Saat 1993 bekommt der Manager keine Prämie, unter 1990–2001 erfüllen
        // 1990–1992, 1994, 1996, 1998, 1999, 2001 die Vorbedingung. Die Probe hängt an der Saat.
        // Spur live-verschraenkt Teil 2 (Runde 26, S01, R21-D2 = A, R15-E2 = C): Saat 1992 statt 1994 – der Ligaspieltag rechnet je
        // Minute alle Paarungen aus dem gemeinsamen Zufall (0x37A62, docs/analyse/live-spieltag.md), anderer Zufallsverlauf ab dem
        // ersten Ligaspieltag; mit 1994 ist die Vorbedingung verfehlt. Rückschaltprobe siehe PR #1032. Die Probe hängt an der Saat.
        var d = FlowTests.CreateDriver(1992);
        d.StartNewGame();
        var game = d.Host.Game!;
        // #1100 (Spur saisonende, E1 = C; R15-E2 = C): Ranglisten und Einzelprämien laufen über den Pool (0x25E30); dessen
        // Spieler der Computervereine sammeln wie im Original die Tore ihres Vereins (0x5028). Unter 1990–2025 bekommt der
        // Manager keine Prämie mehr; die Probe macht deshalb nach dem letzten Spieltag einen eigenen Feldspieler zum Topscorer
        // (100.000 DM) und hängt nicht mehr an der Saat.
        var boosted = false;
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen && guard++ < 20000;)
        {
            if (!boosted && game.Phase == SeasonPhase.ClubSeasonOver
                && game.Clubs[game.Managers[0].ClubIndex].Players.FirstOrDefault(p => p.Role != PlayerRole.Goalkeeper) is { } star)
            {
                star.Goals += 300;
                boosted = true;
            }
            d.Advance();
        }
        Assert.True(boosted, "Saisonende ohne ClubSeasonOver erreicht");
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        var result = game.History[^1].Managers[0];
        Assert.Equal(result.Manager, game.CurrentManager);
        Assert.True(result.Premium > 0, "Probe ohne Prämie prüft nichts");
        var booked = game.ActiveManager.Money;

        d.Frame();
        var window = MoneyRow(d.Surface);

        var menu = new Surface();
        new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu);
        Assert.NotEqual(MoneyRow(menu), window); // gebuchtes Konto

        game.ActiveManager.Money = booked - result.Premium; // nur der Vergleich, kein Spielablauf danach
        new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu);
        Assert.Equal(MoneyRow(menu), window);
        game.ActiveManager.Money = booked;
    }

    /// <summary>Kontofeld der Infoleiste (Text bei x = 184, y = 64, Mini-Schrift).</summary>
    private static byte[] MoneyRow(Surface s)
    {
        var bytes = new List<byte>();
        for (var y = 62; y <= 70; y++)
            for (var x = 130; x < 240; x++)
                bytes.Add(s.Pixels[y * Surface.Width + x]);
        return [.. bytes];
    }
}
