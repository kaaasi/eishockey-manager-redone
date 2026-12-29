using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Fenster „Saisonende“ (Symbole im Raster 0x06CA6, Vorlagen <c>file16_9</c>, <c>file46_2</c>)
/// und Verhandlungen am Saisonende mit Hintergrund (Vorlage <c>file46_3</c>, KÖLNER EC). Vergleichswerte im PR.
/// </summary>
internal static class SaisonendeScenarios
{
    [Scenario("pixel-saisonende-symbole")]
    private static void SeasonEnd(ScreenDriver d)
    {
        d.StartNewGame(clubIndex: 5); // KÖLNER EC wie file46_3
        var game = d.Game;
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen && guard++ < 20000;)
            d.Advance();
        d.Move(0, 239); d.Save("01_ereignisse");

        var menu = new MainMenuScreen(d.Host);
        foreach (var m in game.Seasons.ActiveManagers)
            game.Clubs[m.ClubIndex].Players.Last(x => x.Role == PlayerRole.Forward && !x.OnLoan).SetContractYears(1);
        game.Seasons.StartNextSeasonWithRenewals();
        d.Host.Show(ContractsScreen.ForSeasonEnd(d.Host, () => menu));
        d.Move(0, 239); d.Save("02_verhandlung_file46_3");
    }

    /// <summary>
    /// Titelfenster mit Kopf und Name eines Managers (Vorlagen <c>folge23_02259</c> und <c>folge13_01556</c>): Titelträger und Auf-/Absteiger
    /// gesetzt wie im Video, Modus „nur Fahne“, der Manager auf Satz 0 und unter zwei Titeln.
    /// </summary>
    [Scenario("saisonende-titel")]
    private static void TitleHeads(ScreenDriver d)
    {
        var setup = new GameSetup { EuropeAndWorldCup = false };
        setup.Managers.Add(new ManagerSetup { Name = "Kingsday", Head = 6, ClubIndex = 5 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; d.Host.Current is not SeasonEndScreen && guard++ < 20000;)
            d.Advance();
        int Club(string name) => game.Clubs.Single(c => c.Name == name).Index;
        void Set(Dictionary<League, List<int>> lists, League league, params string[] names)
        {
            lists[league].Clear();
            lists[league].AddRange(names.Select(Club));
        }
        var record = game.Seasons.History[^1];
        record.WritableTitles[Title.CupWinner] = Club("SC PREUSSEN BERLIN");
        record.WritableTitles[Title.GermanChampion] = Club("EHC 80 NÜRNBERG");
        record.WritableTitles[Title.EuropeanCupWinner] = Club("SC PREUSSEN BERLIN");
        var first = game.Clubs[game.Seasons.ClubRecordOrder()[0]].Name;
        Set(record.RelegatedInto, League.ZweiteLiga, first, "EISBÄREN BERLIN");
        Set(record.PromotedInto, League.Bundesliga, game.Clubs[5].Name, "EC RATINGEN");
        d.Move(0, 239); d.Save("01_satz0_wie_folge23");
        record.WritableTitles[Title.CupWinner] = 5;
        record.WritableTitles[Title.EuropeanCupWinner] = 5;
        d.Move(0, 239); d.Save("02_zwei_titel");
    }
}
