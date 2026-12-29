using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Vertragsablauf im Managerkader und Neuanlage des Poolplatzes (A945) in
/// <b>derselben</b> Saison. [ORIGINAL] 0x26F20: Die Poolschleife (Datei 0x2769E–0x279EA, je Managerzug) läuft vor den
/// Verhandlungen (Schleife ab Datei 0x27B64); der Spieler steht dabei noch auf seinem Kaderplatz und wird nicht neu angelegt.
/// em.exe-Gegenprobe (<c>a945_verlorener_platz.py</c> mit Kaderplatz ohne Ruhestandsbit): Alter 43, Besitzer 0.
/// </summary>
public class SaisonendeVertragsablaufPoolTests
{
    private static GameState PlayToSeasonOver(int seed)
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 6 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        foreach (var m in game.Managers)
            m.SetMoney(10_000_000);
        PlayToSeasonOver(game);
        return game;
    }

    private static void PlayToSeasonOver(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 20_000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    /// <summary>
    /// Saison bis zum Bildschirm „Saisonende“; kurz vor der Poolschleife (Datei 0x2743B) ist ein Spieler von Manager 0 42 Jahre alt mit
    /// auslaufendem Vertrag.
    /// </summary>
    private static (GameState Game, PoolSlot Slot, Player Player) PlayWithOldExpiring(int seed)
    {
        (PoolSlot Slot, Player Player) old = (null!, null!);
        using var before = SeasonEndArrange.Before(g => old = PrepareOldExpiring(g));
        var game = PlayToSeasonOver(seed);
        return (game, old.Slot, old.Player);
    }

    private static (PoolSlot Slot, Player Player) PrepareOldExpiring(GameState game)
    {
        var player = game.Clubs[game.Managers[0].ClubIndex].Players[3];
        var slot = game.Transfers.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, player));
        player.With(age: 42, contractYears: 1, notice: ContractNotice.None);
        return (slot, player);
    }

    /// <summary>Ohne Oberfläche (<see cref="SeasonModule.StartNextSeason"/>, Weg des HOK-Vergleichs): Rot vorher Alter 24, neuer Spieler.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WithoutScreen_ExpiredOldPlayer_KeepsLostSlot_LikeOriginal(int seed)
    {
        var (game, slot, player) = PlayWithOldExpiring(seed);
        game.Seasons.StartNextSeason();

        Assert.Same(player, slot.Player);
        Assert.Equal(43, player.Age);
        Assert.DoesNotContain(player, game.Transfers.RetiredPlayers);
        Assert.Equal(PoolOwner.Taken, slot.Owner);
        Assert.Equal(0, slot.Manager);
        Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(player)); // gegen Ablöse gegangen, ganz verloren
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5), 4 Saisonwechsel ohne Oberfläche: Manager 0 (aktiv) lässt je Saison den Vertrag eines
    /// 42-Jährigen auslaufen, Manager 1 (passiv) tut nichts. Jeder Platz bleibt beim Manager mit seinem verlorenen Spieler, bis die
    /// Poolschleife einer späteren Saison ihn neu anlegt (A945); keine Verhandlung bleibt offen; Startordnung je Liga vollständig.
    /// </summary>
    [Fact]
    public void FourSeasonChanges_ActiveAndPassive_LostSlotsStayAndStartOrderComplete()
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 6 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        foreach (var m in game.Managers)
            m.SetMoney(10_000_000);
        for (var season = 0; season < 4; season++)
        {
            PoolSlot slot = null!;
            Player player = null!;
            Dictionary<Player, int> passiveYears = null!;
            using (SeasonEndArrange.Before(g =>
                   {
                       // Aktiver Manager hält seinen Kader (Laufzeit 3), nur der eine 42-Jährige läuft aus.
                       foreach (var q in g.Clubs[g.Managers[0].ClubIndex].Players)
                           q.SetContractYears(Math.Max(q.ContractYears, 3));
                       (slot, player) = PrepareOldExpiring(g);
                       passiveYears = g.Clubs[g.Managers[1].ClubIndex].Players.ToDictionary(q => q, q => q.ContractYears);
                   }))
                PlayToSeasonOver(game);
            game.Seasons.StartNextSeason();

            Assert.Same(player, slot.Player);
            Assert.Equal((PoolOwner.Taken, 0), (slot.Owner, slot.Manager));
            Assert.All(game.Managers, m => Assert.Empty(game.Transfers.PendingRenewals(m)));
            // Passiver Manager: Es gehen nur Spieler mit auslaufendem Vertrag (Laufzeit ≤ 1 vor dem Herunterzählen).
            var after = game.Clubs[game.Managers[1].ClubIndex].Players.ToHashSet();
            Assert.All(passiveYears.Keys.Where(q => !after.Contains(q)), q => Assert.True(passiveYears[q] <= 1, $"{q.Name}: Laufzeit {passiveYears[q]}"));
            var pool = game.Transfers.TransferMarket.Pool;
            Assert.Equal(pool.Count, pool.Select(s => s.Player).Distinct(ReferenceEqualityComparer.Instance).Count());
            foreach (var league in Enum.GetValues<League>())
            {
                var order = LeagueTable.Compute(game, league, TableView.Gesamt, 0).Select(r => r.Club.Index).ToList();
                Assert.Equal(game.LeagueClubs(league).Select(c => c.Index).Order(), order.Order());
            }
        }
    }

    /// <summary>Beide Wege gleich: Fenster mit „Abbruch“ und ohne Oberfläche.</summary>
    [Fact]
    public void WithAndWithoutScreen_SameSlotState()
    {
        var (plain, plainSlot, plainPlayer) = PlayWithOldExpiring(1);
        plain.Seasons.StartNextSeason();

        var (screen, screenSlot, screenPlayer) = PlayWithOldExpiring(1);
        screen.Seasons.StartNextSeasonWithRenewals();
        foreach (var m in screen.Managers)
            foreach (var p in screen.Transfers.PendingRenewals(m).ToArray())
                screen.Transfers.CancelRenewal(m, p);

        Assert.Equal(screenSlot.Index, plainSlot.Index);
        Assert.Same(screenPlayer, screenSlot.Player);
        Assert.Same(plainPlayer, plainSlot.Player);
        Assert.Equal(screenPlayer.Age, plainPlayer.Age);
        Assert.Equal((screenSlot.Owner, screenSlot.Manager), (plainSlot.Owner, plainSlot.Manager));
    }
}
