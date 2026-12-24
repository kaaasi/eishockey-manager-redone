using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe der Marktfolge (<c>Transfer.MarketSlot.cs</c>): vier Saisonwechsel, passiver und aktiver Manager.
/// </summary>
public sealed class MarktfolgeMehrsaisonTests
{
    /// <summary>
    /// [ORIGINAL] 0x42CB1 hält den Markt-Satz 4 nach Spielerart geordnet (Datei 0x42D55–0x42DA1); jeder Eintrag aus dem Pool hat
    /// Besitzer 4, kein Spieler steht doppelt, höchstens 11 Plätze.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_MarktBleibtNachSpielerartGeordnet(bool active)
    {
        var game = TestGames.Create(3);
        var season = game.Season;
        var changes = 0;
        var lists = new HashSet<string>();
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            var market = g.Transfers.TransferMarket;
            var listings = market.Listings.ToList();
            Assert.Equal(listings.Select(l => l.Player.Role).Order(), listings.Select(l => l.Player.Role));
            Assert.InRange(listings.Count, 0, TransferMarket.MaxListings);
            Assert.Equal(listings.Count, listings.Select(l => l.Player).Distinct().Count());
            Assert.Equal(market.Pool.Where(s => s.Owner == PoolOwner.Market).Select(s => s.Player.Name).Order(),
                listings.Where(l => l.FromPool).Select(l => l.Player.Name).Order());
            lists.Add(string.Join("|", listings.Select(l => l.Player.Name)));
            if (g.Season == season)
                return;
            season = g.Season;
            changes++;
        });
        Assert.Equal(4, changes);
        Assert.True(lists.Count > 50, $"nur {lists.Count} verschiedene Listen");
    }
}
