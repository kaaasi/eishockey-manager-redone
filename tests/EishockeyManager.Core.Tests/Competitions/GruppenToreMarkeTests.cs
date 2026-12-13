using EishockeyManager.Core;
using Xunit;

namespace EishockeyManager.Core.Tests.Competitions;

/// <summary>
/// [ORIGINAL] em.exe 0x30852 zieht vor der Gruppenwertung von beiden Toren 30 ab, solange sie über 29 liegen (Datei
/// 0x30906/0x30916); ein Gruppenspiel kann über die Torsperre 0xA6DA hinweg ins leere Tor 31:0 enden (0xA83E).
/// </summary>
public class GruppenToreMarkeTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(29, 29)]
    [InlineData(30, 0)]
    [InlineData(31, 1)]
    [InlineData(59, 29)]
    [InlineData(61, 1)]
    public void TableGoals_ZiehtDreissigAb(int goals, int expected) =>
        Assert.Equal(expected, CupGroup.TableGoals(goals));

    [Fact]
    public void Gruppentabelle_WertetEinunddreissigZuNullAlsEinsZuNull()
    {
        var game = TestGames.Create(3);
        int[] slots = [52, 53, 54, 55, 56, 57];
        var table = CupGroup.Standings(game.Clubs, slots, [[(55, 56, 31, 0), (52, 53, 2, 1), (54, 57, 3, 3)]]);

        var winner = table.Single(r => r.Club.Index == 55);
        var loser = table.Single(r => r.Club.Index == 56);
        Assert.Equal((1, 0, 2), (winner.GoalsFor, winner.GoalsAgainst, winner.PointsPlus));
        Assert.Equal((0, 1, 0), (loser.GoalsFor, loser.GoalsAgainst, loser.PointsPlus));
        // 52 (2:1) vor 55 (1:0): gleiche Punkte und Tordifferenz, 0x30D89 tauscht bei nicht mehr Toren.
        Assert.Equal([52, 55], table.Take(2).Select(r => r.Club.Index));
    }
}
