using EishockeyManager.Tests.Support;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests;

public class LifecycleScreenRegressionTests
{
    [GameDataFact]
    public void R204_OriginalDataLoanAndContractEndAreConsistentAfterContinueThroughSeason()
    {
        var driver = FlowTests.CreateDriver();
        driver.StartNewGame();
        var game = driver.Host.View.Game;
        game.ActiveManager.SetMoney(10_000_000);
        var listing = game.Transfers.TransferMarket.Listings.First();
        var player = listing.Player;
        var origin = listing.From;
        player.SetAge(27);
        player.SetContractYears(3);
        Assert.Equal(TransferResult.Accepted,
            // Über 130 % der Leihgebühr nimmt der Computermarkt immer an (em.exe 0x4991D).
            game.Transfers.TransferMarket.Buy(game, game.ActiveManager, listing, listing.LoanFee * 135 / 100, true));
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var expired = club.Players.First(p => !p.OnLoan);
        expired.SetContractYears(1);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 500);
            game.Continue();
        }
        game.Seasons.StartNextSeason();
        Assert.Equal(28, player.Age);
        Assert.False(player.OnLoan);
        // Der Markt kommt aus dem Spielerpool (em.exe 0x494EF). Ein geliehener Poolspieler kehrt in seinen Poolplatz
        // zurück; ob dieser Platz beim Saisonwechsel in den Kader seines Vereins wechselt, hängt am Tausch Pool ↔
        // Computerkader. Stimmig sind beide Ausgänge (im Verein mit um ein Jahr verkürztem Vertrag oder im Pool ohne
        // Vertrag – nie in beiden, nie beim Manager); der Ablauf ist aber deterministisch, geprüft wird deshalb genau
        // der beobachtete. Eine Leihe vom Markt endet am Saisonende frei (A115, Pool +0x1A = 6, Datei 0x275FF): Der
        // Spieler kehrt nicht mehr mit seinem Vertrag zum Herkunftsverein zurück. Stimmig ist damit nur noch: in
        // keinem Kader mit dem alten Vertrag (3 → 2 Jahre), höchstens in einem Kader (neu verpflichtet).
        // Welcher Ausgang eintritt, hängt an der Folge der Ziehungen aus dem gemeinsamen Zufallsstrom (Pool des
        // Spielstarts Datei 0x29896, Startkader im Pool Datei 0x5B0BB–0x5B2BE, Lader Datei 0x439BB, Listenwechsel-
        // Wurf von Manager 0 an Tag 0 Datei 0x54E65–0x54E7C, Talent Datei 0x06D7F, +0x19 des Spielstarts Datei
        // 0x299BF, Wanderung in Satzfolge Datei 0x9D1B, Lösen der Sperre Datei 0x071EC, Tendenz im Tageslauf Datei
        // 0x07B77, Faktor je Managerzug Datei 0x44E3F, Platzwahl Datei 0x29C91, Startwerte Datei 0x29DA4, Markt Datei
        // 0x43A83, Auslosung des DEB-Pokals Datei 0x43A8C, erster Listenwechsel Datei 0x43A9F, 90 Börsentage und
        // Werbeangebote des Spielstarts). Ändert sich eine dieser Ziehungen, hier den neuen Ausgang eintragen und
        // begründen; derzeit kommt der erste Markt-Platz von Verein 55 (alle Zugstellen ziehen aus den Original-Strömen, die
        // Spielvorbereitung aus rand nach srand(time(0)) Nr. 2, Datei 0x439F5; Werbebewertung und -angebote des Spielstarts in
        // der Zugfolge des Originals: Faktorzüge 0x3F8F3/0x3F909/0x3F996, Arten Bande, Trikot, Fernsehen, Eistafeln, zehn
        // Plätze, Bandenwurf je Art). Verein 28 statt 55: Der Wurf von 0x059B8 ist eine Satznummer (Bieter der Poolverteilung des
        // Spielstarts über die Satzfolge, Mitschnitt FILE84 Tag 1 Nr 3700); anderer Verlauf ab dem Spielstart. Verein 25 statt 28:
        // Der Markt ist nach Spielerart geordnet (Datei 0x42D55–0x42E22), die Poolverteilung des Spielstarts
        // zählt in Vereinssätzen (0x07EF1): Auf dem ersten Platz steht ein anderer Spieler.
        Assert.Equal(25, origin.Index);
        Assert.False(origin.Players.Contains(player) && player.ContractYears == 2);
        Assert.True(game.Clubs.Count(c => c.Players.Contains(player)) <= 1);
        Assert.DoesNotContain(player, club.Players);
        Assert.DoesNotContain(expired, club.Players);
        Assert.All(game.Clubs, c => Assert.All(c.Lineup.Players, p => Assert.Contains(p, c.Players)));
    }

    [GameDataFact]
    public void R204_OpeningLineupDoesNotCleanOrChangeTheLineup()
    {
        var driver = FlowTests.CreateDriver();
        driver.StartNewGame();
        var club = driver.Host.View.Game.Clubs[driver.Host.View.Game.ActiveManager.ClubIndex];
        var player = club.Lineup.Players.First();
        player.SetInjuredGames(1);
        var before = club.Lineup.Players.ToArray();
        driver.Host.Show(new LineupScreen(driver.Host, driver.Host.Current!));
        Assert.Equal(before, club.Lineup.Players);
    }
}
