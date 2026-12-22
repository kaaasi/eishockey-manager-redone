using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Kontoanzeige „Saisonende – Ereignisse“ für weitere Manager und
/// den Bundestrainer. [ORIGINAL] 0x26F20 zeigt je Manager zuerst das Fenster 0x26D9A (Datei 0x2700A) und bucht danach dessen
/// Prämien (Datei 0x270DB–0x27258). Beleg zweiter Manager: <c>duell_s2c_03225</c> (Hauptmenü EISBÄREN BERLIN am Saisonende,
/// 32.650 DM) und <c>duell_s2c_03443</c> (Fenster desselben Managers, „Erhaltene Prämien: 500.000 DM“, Infoleiste 32.650 DM).
/// Beleg Bundestrainer (Liga mit Weltkugel): <c>eisbaeren_f02_02121</c>–<c>02139</c> – das Fenster zeigt das Vereinskonto
/// (205.360 DM), nicht das Konto des Nationalteams.
/// </summary>
public class SeasonEndEventsAccountTests
{
    /// <summary>
    /// Zwei Manager, beide mit Prämie: Nach dem Wechsel auf den zweiten Manager zeigt die Infoleiste dessen Konto vor dessen
    /// Prämie, nicht das gebuchte Konto und nicht das Konto des ersten Managers. Rückmutation: Abzug nur beim ersten Manager
    /// (<c>result.Manager == 0</c>) → rot.
    /// </summary>
    [GameDataFact]
    public void SeasonEndEvents_SecondManager_ShowsOwnMoneyBeforePremium()
    {
        // Saat 11: Die Probe braucht beide Manager mit Prämie am Saisonende. Ob das zutrifft, hängt am gesamten Zufallsverlauf
        // (Ranglisten und Einzelprämien über den Pool 0x25E30, dessen Spieler der Computervereine nach dem Spieltag ihre Werte
        // bekommen: 0x5028/0x4DB6; Spielrechnung und Datumswurf random(0, 3) jeder Nachricht 0x4B2F6, Datei 0x4B33E, aus den
        // Original-Strömen; Aufdecken des DEB-Pokal-Endspiels, Datei 0x349E3). Unter 1–18 haben beide Manager nur bei 11 eine
        // Prämie. Die Probe hängt an der Saat.
        // Saat 15 statt 11: Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52; unter 1–40 haben beide Manager
        // nur bei 15 eine Prämie.
        // Saat 6 statt 15: die Verlängerung des Originals endet mit dem ersten Tor (Datei 0x383DF); unter 1–12 haben beide Manager
        // nur bei 6 und 7 eine Prämie.
        // Saat 1 statt 6 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; unter 1–7 haben beide Manager nur bei
        // 1, 2 und 7 eine Prämie.
        // Saat 7 statt 1 – Bieter aus 0x059B8 als Satznummer (Poolverteilung des Spielstarts), Verletzungswurf in Schritt (c) der
        // WM-Schleife; unter 1–5 und 7 haben beide Manager nur bei 7 eine Prämie.
        // Saat 3 statt 7 – neuer Markt-Platz nach Spielerart (Datei 0x42D55–0x42E22); unter 1–8 haben beide Manager nur bei 3 und 4
        // eine Prämie.
        var (d, game) = StartAtSeasonEnd(nationalCoach: false, seed: 3);
        var records = game.History[^1].Managers;
        Assert.Equal(2, records.Count);
        Assert.All(records, r => Assert.True(r.Premium > 0, "Probe ohne Prämie prüft nichts"));

        d.Click(160, 120); // Eingabe: nächster Manager (SeasonEndSummaryScreen.Update)
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        Assert.Equal(records[1].Manager, game.CurrentManager);
        d.Frame();
        AssertWindowShowsMoneyBeforePremium(d, game, records[1].Premium);
    }

    /// <summary>
    /// Der Manager ist zugleich Bundestrainer (Liga mit Weltkugel): Die Infoleiste zeigt das Vereinskonto vor der Prämie, nicht
    /// das Konto des Nationalteams. Rückmutation: Kontoabzug nur ohne ernannten Bundestrainer (<c>NationalCoach is null</c>) → rot.
    /// </summary>
    [GameDataFact]
    public void SeasonEndEvents_NationalCoach_ShowsClubMoneyBeforePremium()
    {
        // Saat 3: Einzelprämien über den Pool (0x5028/0x4DB6) hängen am Zufallsverlauf (auch am Aufdecken des DEB-Pokal-Endspiels,
        // Datei 0x349E3); unter 1–18 erfüllen 3–7, 9, 11, 15, 16 und 18 die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 2 statt 3 – Bieter aus 0x059B8 als Satznummer (Poolverteilung des Spielstarts), Verletzungswurf in Schritt (c) der
        // WM-Schleife; unter 2–5 und 7 erfüllen 2, 4 und 5 die Vorbedingung.
        // Saat 5 statt 4: „auto“ wählt den WM-Kader nach den Poolwerten (Datei 0x3CC01), die WM-Tage ziehen die Abrechnung von Satz 5
        // (0x544C0) und den Verletzungswurf mit Managerwert 0 (Datei 0x38CAD); unter 1–12 erfüllen 5, 6 und 8–12 die Vorbedingung.
        var (d, game) = StartAtSeasonEnd(nationalCoach: true, seed: 5);
        Assert.NotNull(game.NationalCoach);
        Assert.False(game.NationalCoachMenu);
        var result = game.History[^1].Managers[0];
        Assert.Equal(result.Manager, game.CurrentManager);
        Assert.Equal(game.NationalCoach!.Manager, game.CurrentManager);
        Assert.True(result.Premium > 0, "Probe ohne Prämie prüft nichts");
        game.NationalAccount = 777_000; // unterscheidbar vom Vereinskonto
        Assert.NotEqual(game.NationalAccount, game.ActiveManager.Money - result.Premium);

        d.Frame();
        AssertWindowShowsMoneyBeforePremium(d, game, result.Premium);
    }

    private static (ScreenDriver Driver, GameState Game) StartAtSeasonEnd(bool nationalCoach, int seed = 5)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        int[] clubs = nationalCoach ? [2] : [2, 14];
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i] });
        var game = NewGame.Create(d.Host.Assets.Database, setup, seed);
        ManagedSquads.PlayAtTopStrength(game);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen && guard++ < 40000;)
        {
            if (nationalCoach && game.NationalCoach is null && game.Phase == SeasonPhase.Running)
                game.AppointNationalCoach(game.Managers[0]);
            SquadKeeper.KeepSquads(game);
            foreach (var m in game.Managers)
                m.Money = Math.Max(m.Money, 2_000_000); // keine Entlassung im Testlauf
            d.Advance();
        }
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        return (d, game);
    }

    private static void AssertWindowShowsMoneyBeforePremium(ScreenDriver d, GameState game, long premium)
    {
        var window = MoneyRow(d.Surface);
        var booked = game.ActiveManager.Money;
        var menu = new Surface();
        new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu, d.Host.View);
        Assert.NotEqual(MoneyRow(menu), window); // gebuchtes Konto

        game.ActiveManager.Money = booked - premium; // nur der Vergleich, kein Spielablauf danach
        try
        {
            new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu, d.Host.View);
            Assert.Equal(MoneyRow(menu), window);
        }
        finally
        {
            game.ActiveManager.Money = booked;
        }
    }

    /// <summary>Kontofeld der Infoleiste (Text bei x = 184, y = 64, Mini-Schrift), wie <c>SeasonEndEventsInfoBarTests</c>.</summary>
    private static byte[] MoneyRow(Surface s)
    {
        var bytes = new List<byte>();
        // Bis x 225: rechts davon stehen im Hauptmenü die Warnlampen, die das Fenster „Saisonende“ nicht zeigt (0x43E21 zeichnet
        // sie nicht, pixel_saisonende_ereignisse_spieler1).
        for (var y = 62; y <= 70; y++)
            for (var x = 130; x < 226; x++)
                bytes.Add(s.Pixels[y * Surface.Width + x]);
        return [.. bytes];
    }
}
