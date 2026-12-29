using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Kauf- und Leihfenster nach dem Original-Spielstand FILE40, Gegenstück zu <c>file40_08</c> (VALLIERE kaufen) und <c>file40_09</c> (leihen).
/// </summary>
internal static class TransferKauffenster
{
    [Scenario("transfer-kauffenster-file40")]
    private static void Run(ScreenDriver d)
    {
        PixelAbgleich.Load(d, "FILE40.HOK");
        d.OpenTile("Transfer");
        var index = d.Game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => l.Player.Name == "VALLIERE");
        foreach (var (name, area) in new[] { ("file40_08", TransferScreen.EntryBuy(index)), ("file40_09", TransferScreen.EntryLoan(index)) })
        {
            d.Click(area.X + 5, area.Y + 2);
            d.Save(name);
            d.Press(UI.Key.Escape);
        }
    }
}
