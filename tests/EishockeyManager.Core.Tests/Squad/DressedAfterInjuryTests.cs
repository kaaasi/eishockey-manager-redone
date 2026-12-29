using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// „Eingesetzt“ (+0x0A) nach Verletzung und Heilung ohne „automatisch aufstellen“. [ORIGINAL] Die Verletzung löscht +0x0A (Datei 0x5C50), die
/// Heilung 0x07C12 setzt nur +0x09 und +0x0D zurück: Der Genesene ist nicht wieder eingesetzt, und mehr als 22 sind es nie (Datei 0x40E4D).
/// </summary>
public sealed class DressedAfterInjuryTests
{
    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M2", Head = 0, ClubIndex = 2 });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void HealFully(Player player)
    {
        player.SetInjuredGames(1);
        Assert.True(PlayerInjuries.Heal(player));
    }

    /// <summary>
    /// 22 eingesetzt, einer verletzt sich, ein anderer kommt mit dem Rechtsklick für ihn: auch nach der Heilung 22. Ohne <paramref name="refill"/>
    /// steht der Verletzte noch in der Liste der Eingesetzten wie in einem älteren Spielstand.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Verein_ErsatzUndHeilung_Bleibt22(bool placed, bool refill)
    {
        var club = NewGame(1).Clubs[2];
        club.AutoLineup();
        club.SetAutoLineup(false);
        Assert.Equal(Club.MaxDressed, club.DressedCount);
        var injured = club.Players.First(p => p.Role == PlayerRole.Forward && club.IsDressed(p) && club.Lineup.Contains(p) == placed);
        var row = club.SlotLine(injured);
        Assert.Equal(placed, row != 0);

        injured.SetInjuredGames(3);
        if (refill)
            PlayerInjuries.RefillLineup(club);
        Assert.Equal(Club.MaxDressed - 1, club.DressedCount);
        var other = club.Players.First(p => p.Available && !club.IsDressed(p));
        int? line = null;
        Assert.Equal(LineupResult.Dressed, club.ClickPlayer(other, ref line, right: true));
        HealFully(injured);

        Assert.False(club.IsDressed(injured));
        Assert.Equal(Club.MaxDressed, club.DressedCount);
        Assert.Equal(Club.MaxDressed, LiveSquad.Create(club, 2, null).Players.Count(p => p.Dressed));
        Assert.Equal(row, club.SlotLine(injured)); // +0x15 bleibt
        Assert.Equal(LineupResult.RosterFull, club.ClickPlayer(injured, ref line, right: true));
    }

    /// <summary>Dasselbe beim Bundestrainer; der Verletzte behält seinen Platz +0x15, solange kein Ersatz darauf steht.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nationalteam_ErsatzUndHeilung_Bleibt22(bool placed)
    {
        var game = GameModeTests.Create(5, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        coach.SetAutoLineup(false);
        Assert.Equal(NationalCoach.MaxDressed, coach.DressedCount);
        var injured = coach.Rows.First(p => p.Role == PlayerRole.Forward && coach.IsDressed(p) && coach.Formation.Contains(p) == placed);
        var slot = coach.Formation.FindSlot(injured);

        injured.SetInjuredGames(3);
        Assert.Equal(NationalCoach.MaxDressed - 1, coach.DressedCount);
        var other = coach.Rows.First(p => p.Available && !coach.IsDressed(p));
        int? line = null;
        Assert.Equal(LineupResult.Dressed, coach.ClickPlayer(other, ref line, right: true));
        HealFully(injured);

        Assert.False(coach.IsDressed(injured));
        Assert.Equal(NationalCoach.MaxDressed, coach.DressedCount);
        Assert.Equal(NationalCoach.MaxDressed, MatchEngine.NationalSquad(game, coach).Players.Count(p => p.Dressed));
        Assert.Equal(slot, coach.Formation.FindSlot(injured));
    }

    /// <summary>
    /// 250 Tage im Handbetrieb mit den Verletzungen des Spielkerns, mit <paramref name="click"/> täglich ein Rechtsklick auf jeden freien, nicht
    /// eingesetzten Spieler, sonst kein Eingriff: nie mehr als 22, und niemand ist allein durch die Heilung wieder eingesetzt.
    /// </summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    public void Handbetrieb_250Tage_HoechstensZweiundzwanzig(int seed, bool click)
    {
        var game = NewGame(seed);
        var club = game.Clubs[2];
        club.SetAutoLineup(false);
        var healed = 0;
        for (var day = 0; day < 250 && game.Seasons.Phase != SeasonPhase.SeasonOver; day++)
        {
            foreach (var player in club.Players.Where(p => click && p.Available && !club.IsDressed(p)).ToList())
            {
                int? line = null;
                club.ClickPlayer(player, ref line, right: true);
            }
            Assert.InRange(club.DressedCount, 0, Club.MaxDressed);
            Assert.InRange(LiveSquad.Create(club, 2, null).Players.Count(p => p.Dressed), 0, Club.MaxDressed);
            var injured = club.Players.Where(p => p.InjuredGames > 0).ToList();
            game.Continue();
            Assert.InRange(club.DressedCount, 0, Club.MaxDressed);
            foreach (var player in injured.Where(p => p.InjuredGames == 0 && club.Players.Contains(p)))
            {
                healed++;
                Assert.False(club.IsDressed(player), $"Tag {day}: {player.Name} nach der Heilung eingesetzt");
            }
        }
        Assert.True(healed > 0, "keine Heilung im Lauf");
    }
}
