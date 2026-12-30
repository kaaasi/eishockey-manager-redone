using EishockeyManager.Formats;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Einzelprämien bester Torhüter und Topscorer gegen die Jugend am Saisonende. [ORIGINAL] em.exe berechnet die Kennungen mit
/// 0x25E30 für jeden Manager vor dem Fenster „Saisonende“ (Datei 0x5576B–0x55791); die Jugend läuft erst im Fenster je Manager
/// nach dessen Prämien (Datei 0x2728C–0x27320). Der Jugendspieler übernimmt einen freien Poolplatz samt Saisonstatistik
/// (0x06D7F schreibt Pool +0x1B/+0x1C/+0x1F nicht; <c>tools/reverse-engineering/abgleich/r33_jugend_poolplatz.py</c>).
/// </summary>
public class SaisonendeJugendRanglisteTests
{
    private const int TrialSeeds = 60;

    private static void PlayUntil(GameState game, Func<GameState, bool> done)
    {
        for (var guard = 0; !done(game); guard++)
        {
            Assert.True(guard < 5000, "Ziel der Zeitleiste nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    /// <summary>
    /// Regressionstest: Der beste Torhüter der Liga von Manager 1 steht auf einem freien Poolplatz seines Vereins (wie DIETZSCH
    /// in FILE84). Zieht die Jugend von Manager 0 genau diesen Platz, bekommt Manager 1 die Prämie trotzdem, weil seine Kennung
    /// vor der Jugend feststeht; der Jugendspieler behält die Statistik des Platzes. Vorher rot: das Remake las die Rangliste für
    /// Manager 1 erst nach der Jugend von Manager 0 – der Torhüter zählte dann für Verein 0, Manager 1 ging leer aus.
    /// Machbarkeit: der Aufbau versucht bis zu <see cref="TrialSeeds"/> Zufallsstände und verlangt mindestens einen Treffer.
    /// </summary>
    [Fact]
    public void SeasonEnd_YouthTakesBestGoaliePoolSlot_PremiumOfOtherManagerStays()
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 6 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        var start = NewGame.Create(TestGames.CreateDatabase(), setup, 4);
        // Jugend am Saisonende erst nach April 1994 (SeasonEndYouth.LastYearWithout): zweite Saison.
        PlayUntil(start, g => g.Seasons.Phase == SeasonPhase.SeasonOver);
        start.Seasons.StartNextSeason();
        PlayUntil(start, g => g.Seasons.Phase == SeasonPhase.ClubSeasonOver);
        Assert.True(start.Season + 1 > SeasonEndYouth.LastYearWithout);
        var saved = SaveGame.Save(start);

        var hits = 0;
        for (var seed = 1; seed <= TrialSeeds && hits < 3; seed++)
        {
            var game = SaveGame.Load(saved).Game!;
            var club0 = game.Clubs[game.Managers[0].ClubIndex];
            var club1 = game.Clubs[game.Managers[1].ClubIndex];
            PoolSlot? slot = null;
            SeasonModule.SeasonEndObserver = (step, g) =>
            {
                if (step != SeasonModule.SeasonEndCheckpoint.SinglePremiums || !ReferenceEquals(g, game))
                    return;
                g.OriginalRandom.Rand.Seed(seed);
                slot = g.Transfers.TransferMarket.Pool.First(s => s.Owner == PoolOwner.Free && s.Index >= 1
                                                       && s.Index <= g.Transfers.TransferMarket.PoolLayout.LeagueLast
                                                       && s.Player.Role == PlayerRole.Goalkeeper);
                foreach (var other in g.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free && s != slot))
                    other.Owner = PoolOwner.Taken;
                slot.Club = club1.Index;
                slot.Player.With(games: 1, goalsAgainst: 0, goalieMinutes: 3000);
                Assert.Same(slot.Player, PlayerStatistics.BestGoalie(g, club1.League!.Value)!.Player);
            };
            try
            {
                PlayUntil(game, g => g.Seasons.Phase == SeasonPhase.SeasonOver);
            }
            finally
            {
                SeasonModule.SeasonEndObserver = null;
            }
            Assert.NotNull(slot);
            if (!club0.Players.Contains(slot!.Player))
                continue; // die Jugend von Manager 0 hat den Platz nicht gezogen
            hits++;
            var results = game.Seasons.History[^1].Managers;
            Assert.Contains(SeasonEvent.BestGoalie, results.Single(r => r.Manager == 1).Events);
            Assert.DoesNotContain(SeasonEvent.BestGoalie, results.Single(r => r.Manager == 0).Events);
            Assert.Contains(SeasonEvent.YouthJoined, results.Single(r => r.Manager == 0).Events);
            // [ORIGINAL] Der Jugendspieler behält die Saisonstatistik des Platzes (Pool +0x1B/+0x1C/+0x1F).
            Assert.Equal((1, 0, 3000), (slot.Player.Games, slot.Player.GoalsAgainst, slot.Player.GoalieMinutes));
        }
        Assert.True(hits > 0, $"Jugend von Manager 0 zog den Platz in {TrialSeeds} Versuchen nie");
    }
}
