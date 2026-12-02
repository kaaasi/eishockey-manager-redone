using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur statistiken (Runde 8, #135): Ranglisten „Die besten …“ (em.exe 0x25E30), Fair-Play-Tabelle (0x2A1E0) und die
/// Strafminuten der Ligaspiele (0x35967). Belege in <c>StatisticsPlayers.cs</c> und <c>StatisticsClub.cs</c>.
/// Gegen Base 10eb6c5 rot (Ranglisten, Fair-Play und Strafminutenzähler fehlten).
/// </summary>
public class StatistikenTests
{
    private static GameState NewGame1(int seed = 3)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = 5, StartLeague = League.Bundesliga });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    // #1100 (Spur saisonende, E1 = C; R15-E2 = C): [ORIGINAL] Die Ranglisten laufen über den Spielerpool (0x25E30, Pool 1–199,
    // Verein +0x1D), nicht über die Datenbankkader des Remakes. Die Proben setzen ihre Werte deshalb an freien Poolplätzen von
    // Computervereinen der Liga (k-ter Platz der Art in Poolreihenfolge) statt am k-ten Spieler des Vereins k.
    private static Player Skater(GameState game, int k, League league = League.Bundesliga) => PoolPlayer(game, k, league, goalie: false);

    private static Player Goalie(GameState game, int k, League league = League.Bundesliga) => PoolPlayer(game, k, league, goalie: true);

    private static Player PoolPlayer(GameState game, int k, League league, bool goalie) =>
        game.TransferMarket.Pool
            .Where(s => s.Owner == PoolOwner.Free && s.Club < game.Clubs.Count && game.Clubs[s.Club].League == league
                        && game.Managers.All(m => m.ClubIndex != s.Club) && (s.Player.Role == PlayerRole.Goalkeeper) == goalie)
            .ElementAt(k).Player;

    private static void Set(Player p, int games, int goals, int assists)
    {
        p.Games = games;
        p.Goals = goals;
        p.Assists = assists;
    }

    [Fact]
    public void Scorer_SortsByPoints_TieByFewerGames_AndNeedsTwoPoints()
    {
        var game = NewGame1();
        var a = Skater(game, 1);
        var b = Skater(game, 2);
        var c = Skater(game, 3);
        var d = Skater(game, 4);
        var e = Skater(game, 6);
        Set(a, 10, 3, 3);   // 6 Punkte, 10 Spiele
        Set(b, 8, 1, 5);    // 6 Punkte, 8 Spiele → vor a
        Set(c, 5, 7, 0);    // 7 Punkte
        Set(d, 5, 1, 0);    // 1 Punkt → nicht in der Liste
        Set(e, 5, 0, 2);    // 2 Punkte → gerade drin

        var skaters = PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Scorer).Where(x => !x.IsGoalie).ToList();
        Assert.Equal([c, b, a, e], skaters.Select(x => x.Player));
        Assert.Equal([1, 2, 3, 4], skaters.Select(x => x.Rank));
        Assert.Same(c, PlayerStatistics.TopScorer(game, League.Bundesliga)!.Player);
    }

    [Fact]
    public void GoalsAndAssistsModes_UseOnlyTheirCounter_ButListByPoints()
    {
        var game = NewGame1();
        var a = Skater(game, 1);
        var b = Skater(game, 2);
        Set(a, 5, 4, 1);
        Set(b, 5, 1, 6);

        Assert.Equal([a, b], PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Goals).Select(x => x.Player));
        Assert.Equal([b, a], PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Assists).Select(x => x.Player));
        Assert.Equal(4, PlayerStatistics.Key(a, SkaterRanking.Goals));
        Assert.Equal(1, PlayerStatistics.Key(a, SkaterRanking.Assists));
        Assert.Equal(5, PlayerStatistics.Key(a, SkaterRanking.Scorer));
    }

    [Fact]
    public void Goalies_From400Minutes_ByGoalsAgainstPerMinute_399AtTheEnd()
    {
        var game = NewGame1();
        var g1 = Goalie(game, 1);
        var g2 = Goalie(game, 2);
        var g3 = Goalie(game, 3);
        var g4 = Goalie(game, 4);
        (g1.GoalsAgainst, g1.GoalieMinutes) = (20, 600);   // 200 Hundertstel je Spiel
        (g2.GoalsAgainst, g2.GoalieMinutes) = (10, 400);   // 150 → vorn
        (g3.GoalsAgainst, g3.GoalieMinutes) = (0, 399);    // aufgenommen, aber Schlüssel −99.999
        (g4.GoalsAgainst, g4.GoalieMinutes) = (0, 398);    // nicht aufgenommen

        var goalies = PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Scorer).Where(x => x.IsGoalie).ToList();
        Assert.Equal([g2, g1, g3], goalies.Select(x => x.Player));
        Assert.Equal(-150, PlayerStatistics.Key(g2, SkaterRanking.Scorer));
        Assert.Equal(PlayerStatistics.NoGoalieKey, PlayerStatistics.Key(g3, SkaterRanking.Scorer));
        Assert.Equal(150, PlayerStatistics.GoalsAgainstPerGameHundredths(g2));
        Assert.Same(g2, PlayerStatistics.BestGoalie(game, League.Bundesliga)!.Player);
    }

    [Fact]
    public void Ranking_OnlyTheGivenLeague()
    {
        var game = NewGame1();
        var bundesliga = Skater(game, 1);
        // Die synthetische Datenbank benennt Poolplätze nur aus Bundesligavereinen: ein Platz wechselt in die 2. Liga.
        var zweite = Skater(game, 5);
        game.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, zweite)).Club = game.LeagueClubs(League.ZweiteLiga).First().Index;
        Set(bundesliga, 5, 2, 0);
        Set(zweite, 5, 30, 30);

        Assert.Equal([bundesliga], PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Scorer).Select(x => x.Player));
        Assert.Equal([zweite], PlayerStatistics.Ranking(game, League.ZweiteLiga, SkaterRanking.Scorer).Select(x => x.Player));
        Assert.Null(PlayerStatistics.BestGoalie(game, League.Bundesliga));
    }

    /// <summary>
    /// #1100 (E1 = C, A198 entfällt): [ORIGINAL] 0x25E30 sortiert nur den Pool. Ein Datenbankspieler im Kader eines Computervereins
    /// (ohne Poolplatz) steht nicht in der Rangliste; ein Spieler eines Managerkaders zählt mit seinen Ligatoren (Kaderplatz +0x03
    /// nach Pool +0x1B, Datei 0x25E6E), Pokaltore nicht. Rot mit dem Ranking über alle Kader (vor #1100).
    /// </summary>
    [Fact]
    public void Ranking_OnlyPoolPlayers_ManagerSquadWithLeagueGoals()
    {
        var game = NewGame1();
        var database = game.Clubs[1].Players.First(p => p.Role != PlayerRole.Goalkeeper);
        Assert.Equal(int.MaxValue, game.TransferMarket.PoolIndexOf(database));
        Set(database, 10, 40, 40);
        var own = game.Clubs[5].Players.First(p => p.Role != PlayerRole.Goalkeeper);
        Assert.NotEqual(int.MaxValue, game.TransferMarket.PoolIndexOf(own));
        Set(own, 10, 6, 1);
        own.CupGoals = 3; // 6 Tore, davon 3 im Pokal: 3 Ligatore + 1 Vorlage
        var pool = Skater(game, 0);
        Set(pool, 10, 2, 3);

        var ranking = PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Scorer);
        Assert.DoesNotContain(ranking, e => ReferenceEquals(e.Player, database));
        Assert.Equal([pool, own], ranking.Select(e => e.Player));
        Assert.Equal([2, 3], ranking.Select(e => e.Goals));
    }

    /// <summary>
    /// #1161 (Review 2026-12-02 P3-1): [ORIGINAL] Tore/Spiel (Datei 0x26744/0x2674B) und der Gleichstand der Sortierung (Datei 0x260DB)
    /// lesen Pool +0x1C; bei Spielern eines Managerkaders sind das die Ligaspiele (Kaderplatz +0x06, Skript über alle FILE*.HOK: 257×
    /// gleich +0x06, 0× gleich +0x06…+0x08). Managerspieler mit 10 Spielen (4 im Pokal), 6 Toren (3 im Pokal): 3 Tore in 6 Spielen →
    /// 0.50, nicht 3/10 = 0.30. Bei gleichem Schlüssel steht er vor einem Poolspieler mit 7 Spielen (6 &lt; 7), mit allen Spielen
    /// (10 &gt; 7) dahinter.
    /// </summary>
    [Fact]
    public void Ranking_ManagerSquad_GamesWithoutCupAndEurope()
    {
        var game = NewGame1();
        var own = game.Clubs[5].Players.First(p => p.Role != PlayerRole.Goalkeeper);
        Assert.NotEqual(int.MaxValue, game.TransferMarket.PoolIndexOf(own));
        Set(own, 10, 6, 1);
        own.CupGames = 4;
        own.CupGoals = 3;
        var pool = Skater(game, 0);
        Set(pool, 7, 3, 1);

        var ranking = PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Scorer);
        Assert.Equal([own, pool], ranking.Select(e => e.Player));
        var entry = ranking[0];
        Assert.Equal((3, 6), (entry.Goals, entry.Games));
        Assert.Equal(50, PlayerStatistics.GoalsPerGameHundredths(entry));
        Assert.Equal(7, ranking[1].Games);
    }

    [Fact]
    public void GoalsPerGame_InHundredths()
    {
        var game = NewGame1();
        var a = Skater(game, 1);
        Set(a, 15, 7, 0);
        Assert.Equal(46, PlayerStatistics.GoalsPerGameHundredths(a));
        Set(a, 0, 3, 0);
        Assert.Equal(300, PlayerStatistics.GoalsPerGameHundredths(a));
    }

    [Fact]
    public void FairPlay_AscendingByPenaltyMinutes_ExchangeSortOrderOnTies()
    {
        var game = NewGame1();
        // Indexfolge = Satzfolge der Liga (S-K6, Spur saisonwechsel Teil 3): Satzplatz k statt Vereinsindex k.
        var slot = game.LeagueSlots(League.Bundesliga);
        for (var k = 0; k < slot.Count; k++)
            game.Clubs[slot[k]].LeaguePenaltyMinutes = 100 + k;
        game.Clubs[slot[7]].LeaguePenaltyMinutes = 20;
        game.Clubs[slot[3]].LeaguePenaltyMinutes = 20;
        game.Clubs[slot[9]].LeaguePenaltyMinutes = 10;

        var table = game.FairPlayTable(League.Bundesliga);
        Assert.Equal(12, table.Count);
        // Austauschsortierung wie 0x2A21D: Platz 1 bekommt bei Gleichstand der kleinere Satzplatz, dahinter ist sie nicht
        // stabil (i = 0 holt erst 3, dann 9; i = 1 tauscht 1 ↔ 0 ↔ 7 – Satzplatz 7 landet vor Satzplatz 3).
        Assert.Equal([slot[9], slot[7], slot[3], slot[0], slot[1]], table.Take(5).Select(r => r.Club.Index));
        Assert.Equal(Enumerable.Range(1, 12), table.Select(r => r.Rank));
        Assert.Equal(0, table[0].Games);
        Assert.Equal(1000, table[0].PerGameHundredths); // ohne Spiele durch 1
    }

    [Fact]
    public void PenaltyMinutes_CountOnlyLeagueMatches_AndMatchTheReports()
    {
        var game = NewGame1();
        for (var i = 0; i < 4; i++)
            TestSeason.PlayMatchDay(game);
        var total = game.Clubs.Sum(c => c.LeaguePenaltyMinutes);
        Assert.True(total > 0, "Keine Strafminute in vier Spieltagen – Test prüft nichts");
        Assert.All(game.Clubs.Where(c => c.League is null), c => Assert.Equal(0, c.LeaguePenaltyMinutes));
        var row = game.FairPlayTable(League.Bundesliga)[0];
        Assert.Equal(4, row.Games);
        Assert.Equal(row.PenaltyMinutes * 100 / 4, row.PerGameHundredths);
    }

    [Fact]
    public void PenaltyMinutes_SurviveSaveAndLoad()
    {
        var game = NewGame1();
        TestSeason.PlayMatchDay(game);
        game.Clubs[2].LeaguePenaltyMinutes = 77;
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes);
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(77, loaded.Game!.Clubs[2].LeaguePenaltyMinutes);
        Assert.Equal(bytes, SaveGame.Save(loaded.Game));
    }

    [Fact]
    public void Screens_ReadOnly_RankingDoesNotChangeState()
    {
        var game = NewGame1();
        TestSeason.PlayMatchDay(game);
        var before = SaveGame.Save(game);
        _ = PlayerStatistics.Ranking(game, League.Bundesliga, SkaterRanking.Goals);
        _ = game.FairPlayTable(League.Oberliga);
        _ = game.SinglePremiumEvents(game.ActiveManager, League.Bundesliga);
        Assert.Equal(before, SaveGame.Save(game));
    }
}
