using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A411: Im Modus „nur Weltkugel“ führt das Original den Startkader von Satz 0 im Pool wie in
/// den anderen Modi. [ORIGINAL] FILE18, FILE19, FILE54, FILE80 (alle Modus 1): die 25 Plätze von Satz 0 verweisen auf Pool 2–3,
/// 22–31, 98–110, Besitzer 0 (<c>tools/reverse-engineering/abgleich/a411_pool_satz0.py</c>); der Poolaufbau 0x5AF50 legt die
/// Kaderplätze der Manager (Datei 0x5B0BB–0x5B2BE) ohne Modusabfrage an (die einzigen Zugriffe auf DGROUP 0xD0B9 im Poolaufbau,
/// Datei 0x5B362/0x5B54F/0x5B5C2, betreffen den Verein +0x1D der Namensplätze). Vorher rot: die Plätze waren frei (Besitzer 6) und
/// bei 7 von 8 Saaten zog der erste Listenwechsel mindestens einen davon auf den Markt.
/// </summary>
public class WeltkugelSatz0PoolTests
{
    private static GameState NewWorldOnlyGame(ClubDatabase database, int seed)
    {
        var setup = new GameSetup();
        setup.AddManager(new ManagerSetup { Name = "Joerg", Head = 6, ClubIndex = 2 });
        Assert.True(setup.ToggleClubCompetitions());
        Assert.Equal(GameMode.WorldOnly, setup.Mode);
        var game = NewGame.Create(database, setup, seed);
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        return game;
    }

    private static void AssertSquadSeated(GameState game)
    {
        var club = game.Managers[0].ClubIndex;
        var squad = game.Clubs[club].Players;
        Assert.Equal(25, squad.Count);
        int[] expected = [2, 3, .. Enumerable.Range(22, 10), .. Enumerable.Range(98, 13)];
        var slots = game.Transfers.TransferMarket.Pool.Where(s => expected.Contains(s.Index)).OrderBy(s => s.Index).ToList();
        Assert.Equal(expected, slots.Select(s => s.Index).ToArray());
        foreach (var slot in slots)
        {
            Assert.Equal(PoolOwner.Taken, slot.Owner);
            Assert.Equal(club, slot.Club);
            Assert.Contains(slot.Player, squad);
        }
        // Platzfolge: der k-te Spieler einer Art im Kader auf dem k-ten Platz dieser Art (Datei 0x5B0BB–0x5B2BE).
        Assert.Equal(squad.Where(p => p.Role == PlayerRole.Goalkeeper), slots.Take(2).Select(s => s.Player));
        Assert.Equal(squad.Where(p => p.Role == PlayerRole.Defender), slots.Skip(2).Take(10).Select(s => s.Player));
        Assert.Equal(squad.Where(p => p.Role == PlayerRole.Forward), slots.Skip(12).Select(s => s.Player));
        var listed = game.Transfers.TransferMarket.Listings.Select(l => l.Player).ToHashSet(ReferenceEqualityComparer.Instance);
        Assert.DoesNotContain(squad, listed.Contains);
    }

    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void WorldOnly_NewGame_SquadOfRecord0InPool(int seed) =>
        AssertSquadSeated(NewWorldOnlyGame(ClubDatabase.Parse(OriginalExportTests.RawDatabase()), seed));

    [Fact]
    public void WorldOnly_NewGame_SyntheticDatabase_SquadOfRecord0InPool() =>
        AssertSquadSeated(NewWorldOnlyGame(TestGames.CreateDatabase(), 4));

    /// <summary>
    /// Mehrsaisonprobe Modus 1 (4 Saisonwechsel, ein Manager – im Modus 1 gibt es keinen zweiten): Nach jedem Wechsel steht jeder
    /// Spieler im Kader von Satz 0 auf einem vergebenen Poolplatz seines Vereins und nie auf dem Markt (Besitzer 0 wie FILE54, Saison
    /// 2 im Modus 1).
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    public void WorldOnly_FourSeasonChanges_SquadOfRecord0StaysInPool(int seed)
    {
        var game = GameModeTests.Create(seed, false, true, 2);
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        var club = game.Managers[0].ClubIndex;
        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, $"Saisonende {change + 1} nicht erreicht");
                game.Seasons.Continue();
            }
            Assert.NotEqual(SeasonPhase.GameOver, game.Seasons.Phase);
            game.Seasons.StartNextSeason();
            var squad = game.Clubs[club].Players;
            Assert.NotEmpty(squad);
            var listed = game.Transfers.TransferMarket.Listings.Select(l => l.Player).ToHashSet(ReferenceEqualityComparer.Instance);
            foreach (var p in squad)
            {
                var slot = Assert.Single(game.Transfers.TransferMarket.Pool, s => ReferenceEquals(s.Player, p));
                Assert.Equal(PoolOwner.Taken, slot.Owner);
                Assert.Equal(club, slot.Club);
                Assert.DoesNotContain(p, listed);
            }
        }
    }
}
