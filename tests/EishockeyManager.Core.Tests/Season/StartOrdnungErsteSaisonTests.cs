using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// #1108 (P3 aus Spur weltkugel-satz0): In der ersten Saison steht ein beim Spielstart getauschter Managerverein auf dem Tabellenplatz
/// des Verdrängten (Datei 0x29CF2, Platzliste 0x5CCB bleibt). Vorher setzte <c>LeagueTable</c> ihn nach seinem Index (Platz 1) –
/// rot für jeden Modus mit Ligaspielen, sobald der Verdrängte nicht Index 24 ist.
/// </summary>
public class StartOrdnungErsteSaisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(9)]
    public void FullMode_OberligaStart_ChosenClubOnPartnersPlaceBeforeFirstMatchDay(int seed)
    {
        const int club = 1;
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", ClubIndex = club, StartLeague = League.Oberliga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        Assert.False(game.WorldOnly);
        Assert.Equal(League.Oberliga, game.Clubs[club].League);
        var partner = Enumerable.Range(24, 12).Single(c => game.Clubs[c].League != League.Oberliga);
        var table = LeagueTable.Compute(game, League.Oberliga, TableView.Gesamt, 0);
        Assert.Equal(partner - 24 + 1, table.Single(r => r.Club.Index == club).Rank);
        Assert.Equal(12, table.Count);
    }
}
