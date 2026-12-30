using EishockeyManager.Core;
using EishockeyManager.Formats;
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
        var (d, game) = StartAtSeasonEnd(nationalCoach: false, seed: 8);
        var records = game.Seasons.History[^1].Managers;
        Assert.Equal(2, records.Count);
        Assert.All(records, r => Assert.True(LatePremium(r) > 0, "Probe ohne Prämie prüft nichts"));

        if (records[0].Events.Contains(SeasonEvent.CareerEnded))
            d.Click(160, 120); // Die Meldung zum Laufbahnende braucht einen eigenen Klick
        d.Click(160, 120); // Eingabe: nächster Manager (SeasonEndSummaryScreen.Update)
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        Assert.Equal(records[1].Manager, game.CurrentManager);
        d.Frame();
        AssertWindowShowsMoneyBeforePremium(d, game, LatePremium(records[1]));
    }

    /// <summary>
    /// Der Manager ist zugleich Bundestrainer (Liga mit Weltkugel): Die Infoleiste zeigt das Vereinskonto vor der Prämie, nicht
    /// das Konto des Nationalteams. Rückmutation: Kontoabzug nur ohne ernannten Bundestrainer (<c>NationalCoach is null</c>) → rot.
    /// </summary>
    [GameDataFact]
    public void SeasonEndEvents_NationalCoach_ShowsClubMoneyBeforePremium()
    {
        var (d, game) = StartAtSeasonEnd(nationalCoach: true, seed: 3);
        Assert.NotNull(game.National.NationalCoach);
        Assert.False(game.National.NationalCoachMenu);
        var result = game.Seasons.History[^1].Managers[0];
        Assert.Equal(result.Manager, game.CurrentManager);
        Assert.Equal(game.National.NationalCoach!.Manager, game.CurrentManager);
        Assert.True(LatePremium(result) > 0, "Probe ohne Prämie prüft nichts");
        game.National.NationalAccount = 777_000; // unterscheidbar vom Vereinskonto
        Assert.NotEqual(game.National.NationalAccount, game.ActiveManager.Money - LatePremium(result));

        d.Frame();
        AssertWindowShowsMoneyBeforePremium(d, game, LatePremium(result));
    }

    /// <summary>Prämien, die erst das Fenster bucht; die Pokalprämie steht schon vorher auf dem Konto (Datei 0x55CC4).</summary>
    private static long LatePremium(ManagerSeasonResult result) =>
        result.Premium - (result.Events.Contains(SeasonEvent.CupWinner) ? FinanceModule.CupWinnerPremium : 0);

    /// <summary>
    /// Spielt bis zum Fenster „Saisonende“. Die Proben brauchen je Manager eine Prämie, die erst das Fenster bucht: Topscorer für den ersten,
    /// Fair-Play für den zweiten (je 100.000 DM, Datei 0x27184–0x2725D; beide Vereine spielen in derselben Liga). Sie sind hergestellt
    /// statt über den Startwert gesucht, damit die Proben nicht am Zufallsverlauf der Saison hängen.
    /// </summary>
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
            if (nationalCoach && game.National.NationalCoach is null && game.Seasons.Phase == SeasonPhase.Running)
                game.National.AppointNationalCoach(game.Managers[0]);
            SquadKeeper.KeepSquads(game);
            foreach (var m in game.Managers)
                m.SetMoney(Math.Max(m.Money, 2_000_000)); // keine Entlassung im Testlauf
            MakeTopScorer(game.Clubs[game.Managers[0].ClubIndex]);
            if (game.Managers.Count > 1)
                game.Clubs[game.Managers[1].ClubIndex].SetLeaguePenaltyMinutes(0); // Fair-Play-Erster
            d.Advance();
        }
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        return (d, game);
    }

    /// <summary>Ein Feldspieler des Vereins führt die Scorerliste mit weitem Abstand an.</summary>
    private static void MakeTopScorer(Club club)
    {
        if (club.Players.FirstOrDefault(p => p.Role != PlayerRole.Goalkeeper) is { } player)
            player.SetAssists(Math.Max(player.Assists, 1_000));
    }

    private static void AssertWindowShowsMoneyBeforePremium(ScreenDriver d, GameState game, long premium)
    {
        var window = MoneyRow(d.Surface);
        var booked = game.ActiveManager.Money;
        var menu = new Surface();
        new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu, d.Host.View);
        Assert.NotEqual(MoneyRow(menu), window); // gebuchtes Konto

        game.ActiveManager.SetMoney(booked - premium); // nur der Vergleich, kein Spielablauf danach
        try
        {
            new MainMenuScreen(d.Host) { SelectedBigTile = -1 }.Draw(menu, d.Host.View);
            Assert.Equal(MoneyRow(menu), window);
        }
        finally
        {
            game.ActiveManager.SetMoney(booked);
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
