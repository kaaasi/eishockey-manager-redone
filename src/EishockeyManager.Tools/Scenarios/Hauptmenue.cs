using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>Sicherheitsfrage von „und tschüß…“ und „Tag weiter“ über das Vereinslogo.</summary>
internal static class Hauptmenue
{
    [Scenario("und-tschuess")]
    private static void Quit(ScreenDriver d)
    {
        d.StartNewGame();
        var tile = MainMenuScreen.BigTile(MainMenuScreen.QuitTile);
        d.Click(tile.X + 30, tile.Y + 30);
        d.Move(10, 230); d.Save("01_sicherheitsfrage");
        var no = QuitQuestion.NoButton;
        d.Click(no.X + 5, no.Y + 5);
        d.Move(10, 230); d.Save("02_kein_gedanke");
        d.NextDay(); d.Frame(); d.Save("03_tag_weiter_banner");
    }

    /// <summary>Hinweis auf verfallende Werbeoptionen vor „Tag weiter“: ein, drei und elf Verträge.</summary>
    [Scenario("werbung-verfall")]
    private static void LapsingOptions(ScreenDriver d)
    {
        d.StartNewGame();
        var ads = d.Game.Finances.Ads(d.Game.ActiveManager);
        void Expired(AdSlotKind kind, int sponsor, params int[] boards) => ads.WritableContracts.Add(new SponsorContract
        {
            Kind = kind, Sponsor = sponsor, Boards = boards, MonthlyAmount = 7_000, OptionMonths = 12,
        });
        void Ask(string name)
        {
            var logo = MainMenuScreen.ContinueLogo;
            d.Click(logo.X + 19, logo.Y + 19);
            d.Move(10, 230); d.Save(name);
            d.Click(OptionLapseQuestion.BackButton.X + 5, OptionLapseQuestion.BackButton.Y + 5);
        }
        Expired(AdSlotKind.Fernsehen, 1); Ask("01_ein_vertrag");
        Expired(AdSlotKind.Bande, 6, 4, 5, 6); Expired(AdSlotKind.Trikot, 0); Ask("02_drei_vertraege");
        ads.WritableContracts.RemoveAll(c => c.Kind == AdSlotKind.Bande);
        for (var board = 0; board < Sponsoring.BoardCount; board++)
            Expired(AdSlotKind.Bande, board, board);
        Expired(AdSlotKind.Eisflaeche, 7); Expired(AdSlotKind.Eisflaeche2, 8); Ask("03_alle_flaechen");
    }
}
