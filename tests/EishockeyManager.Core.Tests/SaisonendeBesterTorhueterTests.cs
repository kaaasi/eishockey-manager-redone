using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Einzelprämien „bester Torhüter“ und „Topscorer“ über die Plätze
/// des Spielerpools wie em.exe 0x25E30 (Index 1–199, Verein Pool +0x1D, Torhüter ab 400 Minuten nach Gegentorquote). Aufnahme
/// A667 (Referenz-Repo Bild <c>file85_03</c>): Fenster „Ereignisse“ von ES WEIßWASSER (Manager 1) zeigt Zwangsabstieg,
/// bester Torhüter und Topscorer, „Erhaltene Prämien: 200.000 DM“. Bester Torhüter der 2. Liga ist DIETZSCH (Pool 12, Verein
/// ES WEIßWASSER, ohne Kaderplatz; 2640 Minuten, 103 Gegentore), Nachbildung <c>a1100_bester_torhueter.py</c>.
/// </summary>
public class SaisonendeBesterTorhueterTests
{
    private static GameState File84ToSeasonEnd(Action<GameState>? atSeasonEnd = null)
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = OriginalImport.TryImport(File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE84.HOK")), database, 1993).Game!;
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        // Abbruchzähler: FILE84 steht kurz vor dem 29. April; 2000 Schritte reichen weit.
        for (var i = 0; i < 2000 && game.Seasons.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        return game;
    }

    [GameDataFact]
    public void File84_Import_FreePoolSlot_KeepsGoalieStatistics()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = OriginalImport.TryImport(File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE84.HOK")), database, 1993).Game!;
        // [ORIGINAL] FILE84 Pool 12: Besitzer 6 (frei), Verein ES WEIßWASSER, +0x1B = 103 Gegentore, +0x1C = 42 Spiele, +0x1F = 2640 Minuten.
        var slot = game.Transfers.TransferMarket.Pool[11];
        Assert.Equal("DIETZSCH", slot.Player.Name);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.Equal((103, 42, 2640), (slot.Player.GoalsAgainst, slot.Player.Games, slot.Player.GoalieMinutes));
    }

    [GameDataFact]
    public void File84_SeasonEnd_Weisswasser_BestGoalieAndTopScorer_200000()
    {
        var game = File84ToSeasonEnd();
        var weisswasser = game.Clubs.Single(c => c.Name == "ES WEIßWASSER").Index;
        var result = game.Seasons.History[^1].Managers.Single(r => r.Club == weisswasser);
        Assert.Equal(League.ZweiteLiga, result.League);
        Assert.Contains(SeasonEvent.BestGoalie, result.Events);
        Assert.Contains(SeasonEvent.TopScorer, result.Events);
        Assert.Equal(200_000, result.Premium);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5), 4 Saisonwechsel: Manager 0 (aktiv) stellt je Saison seinen zweiten Torhüter auf, Manager 1
    /// (passiv) tut nichts. Je Saison: die freien Poolplätze der Computervereine sammeln Werte (0x5028/0x4DB6), die Ranglisten
    /// enthalten nur Poolspieler, die Einzelprämien folgen ihnen; nach dem Saisonwechsel stehen alle Poolwerte auf 0 (FILE85).
    /// Saaten 7, 9, 11 und 15: dort ändert die Jugend am Saisonende die Rangliste (nach dem Saisonende gelesen widersprechen
    /// Rangliste und Ereignis); unter 1–16 laufen alle grün.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    [InlineData(15)]
    public void FourSeasonChanges_ActiveAndPassive_RankingFromPool_CountersReset(int seed)
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 14 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        // Die Rangliste wird am Prüfpunkt der Kennungen gelesen (vor der Jugend am Saisonende, Datei 0x5576B–0x55791): ein
        // Jugendspieler übernimmt einen freien Poolplatz samt Saisonstatistik und kann die Rangliste danach ändern.
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        var rankings = new Dictionary<League, IReadOnlyList<PlayerRankingEntry>>();
        var pool = new HashSet<Player>();
        SeasonModule.SeasonEndObserver = (step, g) =>
        {
            if (step != SeasonModule.SeasonEndCheckpoint.SinglePremiums || !ReferenceEquals(g, game))
                return;
            rankings.Clear();
            pool = g.Transfers.TransferMarket.Pool.Select(s => s.Player).ToHashSet(); // vor den Poolschleifen: sie legen alte Spieler neu an
            foreach (var league in Enum.GetValues<League>())
                rankings[league] = PlayerStatistics.Ranking(g, league, SkaterRanking.Scorer);
        };
        try
        {
            for (var season = 0; season < 4; season++)
                PlaySeason(game);
        }
        finally
        {
            SeasonModule.SeasonEndObserver = null;
        }

        void PlaySeason(GameState game)
        {
            var active = game.Clubs[game.Managers[0].ClubIndex];
            if (active.Players.Where(p => p.Role == PlayerRole.Goalkeeper).Skip(1).FirstOrDefault() is { } second)
                active.Lineup.Assign(LineupSlot.Goalkeeper, second);
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 20_000, "Saisonende nicht erreicht");
                if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                    game.National.AutoNominate();
                game.Continue();
            }
            var free = game.Transfers.TransferMarket.Pool.Where(s => s.Owner != PoolOwner.Taken && s.Club < 64
                                                           && game.Managers.All(m => m.ClubIndex != s.Club)).ToList();
            Assert.Contains(free, s => s.Player.Role == PlayerRole.Goalkeeper && s.Player.GoalieMinutes >= PlayerStatistics.GoalieListMinutes);
            Assert.Contains(free, s => s.Player.Role != PlayerRole.Goalkeeper && s.Player.Goals > 0);
            var record = game.Seasons.History[^1];
            foreach (var result in record.Managers)
            {
                var ranking = rankings[result.League];
                Assert.All(ranking, e => Assert.Contains(e.Player, pool));
                var goalie = ranking.FirstOrDefault(e => e.IsGoalie);
                var scorer = ranking.FirstOrDefault(e => !e.IsGoalie);
                Assert.Equal(goalie?.Club.Index == result.Club, result.Events.Contains(SeasonEvent.BestGoalie));
                Assert.Equal(scorer?.Club.Index == result.Club, result.Events.Contains(SeasonEvent.TopScorer));
            }
            game.Seasons.StartNextSeason();
            Assert.All(game.Transfers.TransferMarket.Pool, s => Assert.Equal((0, 0, 0, 0, 0),
                (s.Player.Games, s.Player.Goals, s.Player.Assists, s.Player.GoalsAgainst, s.Player.GoalieMinutes)));
        }
    }
}
