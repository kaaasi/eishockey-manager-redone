using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

public class SquadTests
{
    [Fact]
    public void ManagedClub_Oberliga_GetsSquad2_8_10_WithAutoLineup()
    {
        // A170: Kader nach Start-Liga (0x29A3F), nicht nach Level. Das Video startet in der
        // Oberliga (2/8/10); der Bundesliga-Verein aus TestGames.Create hat jetzt 2/10/13 (KaderLigaGroesseTests).
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "T", StartLeague = League.Oberliga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed: 1);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        Assert.Equal(2, club.Players.Count(p => p.Role == PlayerRole.Goalkeeper));
        Assert.Equal(8, club.Players.Count(p => p.Role == PlayerRole.Defender));
        Assert.Equal(10, club.Players.Count(p => p.Role == PlayerRole.Forward));
        Assert.Equal(Enumerable.Range(1, 20), club.Players.Select(p => p.Number));

        // Auto-Aufstellung: Torhüter + drei Blöcke = 16 Spieler, Block 4 bleibt leer (Video: „Eingesetzt: 20“
        // zählt den Kader, 4 Spieler stehen auf RESERVE).
        Assert.Equal(16, club.Lineup.Count);
        Assert.Empty(club.Lineup.Block(3));
        Assert.Equal(4, club.Players.Count(p => club.StatusOf(p) == PlayerStatus.Reserve));
        Assert.Equal(club.Players.Where(p => p.Role == PlayerRole.Goalkeeper).MaxBy(TeamStrength.PlayerValue), club.Lineup.Goalkeeper);
    }

    [Fact]
    public void AllLeagueClubs_HaveSquadsAndStartAtDatabaseStrength()
    {
        var game = TestGames.Create();
        foreach (var club in game.Clubs.Where(c => c.League is not null))
        {
            Assert.True(club.Players.Count >= 20, club.Name);
            // Früher Club.MatchStrength == Strength (entfallener Ergebnisweg, Konzept K3): Bezugspunkt = Teamwert der Aufstellung.
            Assert.Equal(TeamStrength.Rating(club.Lineup), club.ReferenceRating);
            Assert.All(club.Players, p =>
            {
                Assert.InRange(p.Age, SquadSetup.MinAge, SquadSetup.MaxAge);
                Assert.InRange(p.Talent, 0, 9);
                Assert.Equal(2, p.ContractYears);
                Assert.True(p.MonthlySalary >= 100);
            });
        }
        Assert.Equal(game.Clubs.SelectMany(c => c.Players).Count(), game.Clubs.SelectMany(c => c.Players).Select(p => p.Name).Distinct().Count());
    }

    [Fact]
    public void Squads_AreReproducible()
    {
        var a = TestGames.Create(seed: 5).Clubs[2].Players.Select(p => (p.Name, p.Condition, p.Technique, p.Form)).ToList();
        var b = TestGames.Create(seed: 5).Clubs[2].Players.Select(p => (p.Name, p.Condition, p.Technique, p.Form)).ToList();
        Assert.Equal(a, b);
    }

    [Fact]
    public void WeakerLineup_LowersMatchStrength()
    {
        // Früher über Club.MatchStrength = Strength + Rating − ReferenceRating (entfallener Ergebnisweg, Konzept K3); geprüft
        // wird jetzt der Teamwert der Aufstellung selbst, dessen Veränderung MatchStrength abbildete.
        var club = TestGames.Create().Clubs[2];
        var before = TeamStrength.Rating(club.Lineup);
        club.Lineup.Clear(LineupSlot.Goalkeeper);
        Assert.True(TeamStrength.Rating(club.Lineup) < before);
        club.Lineup.FillGaps(club.Players);
        Assert.Equal(before, TeamStrength.Rating(club.Lineup));

        // Reservespieler in Block 4 entlasten: mindestens gleich stark
        club.Lineup.FillGaps(club.Players, blocks: Lineup.Blocks);
        Assert.True(TeamStrength.Rating(club.Lineup) >= before - 1);
    }

    [Fact]
    public void Assign_OnlyMatchingRole_AndSwaps()
    {
        var club = TestGames.Create().Clubs[2];
        var lineup = club.Lineup;
        var forward = club.Players.First(p => p.Role == PlayerRole.Forward && lineup.Contains(p));
        Assert.False(lineup.Assign(LineupSlot.Defender(0, 0), forward)); // „Der darf da nicht rein !“

        var a = lineup[LineupSlot.Forward(0, 0)]!;
        var b = lineup[LineupSlot.Forward(1, 0)]!;
        Assert.True(lineup.Assign(LineupSlot.Forward(1, 0), a));
        Assert.Same(a, lineup[LineupSlot.Forward(1, 0)]);
        Assert.Same(b, lineup[LineupSlot.Forward(0, 0)]);

        var injured = lineup[LineupSlot.Defender(0, 0)]!;
        injured.SetInjuredGames(3);
        Assert.Equal(PlayerStatus.Injured, club.StatusOf(injured));
        lineup.RemoveUnavailable(club.Players);
        Assert.False(lineup.Contains(injured));
        Assert.False(lineup.Assign(LineupSlot.Defender(0, 0), injured));
    }

    [Fact]
    public void Strength_IsAverageOfConditionTechniqueForm()
    {
        // Belegt im Video: 33/30/41 → 34, 16/20/53 → 29
        Assert.Equal(34, new Player { Name = "A", Role = PlayerRole.Goalkeeper }.With(condition: 33, technique: 30, form: 41).Strength);
        Assert.Equal(29, new Player { Name = "B", Role = PlayerRole.Defender }.With(condition: 16, technique: 20, form: 53).Strength);
    }
}
