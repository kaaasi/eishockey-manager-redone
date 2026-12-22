using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Neue Finanzfelder im Spielstand (Schema 2) und Migration von Schema 1.
/// </summary>
public class FinanceSaveGameTests
{
    /// <summary>
    /// Werbeangebote werden einzeln ersetzt und entfernt. Die Reihenfolge der Angebote muss danach
    /// nur vom Inhalt abhängen (nach Partner), sonst schreibt ein geladener Zwilling eine andere Datei
    /// (die Zwillingsprobe schlägt sonst an).
    /// </summary>
    [Fact]
    public void SponsorOffers_StayOrderedByPartner_AfterRefreshes()
    {
        var game = TestGames.Create(3);
        var me = game.Managers[0];
        for (var step = 0; step < 30 && game.Seasons.Phase == SeasonPhase.Running; step++)
        {
            game.Seasons.Continue();
            foreach (var (_, offers) in game.Finances.Ads(me).Offers)
                Assert.Equal(offers.Keys.Order(), offers.Keys);
        }
    }
}
