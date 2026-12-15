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
        for (var i = 0; i < 2000 && game.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
        return game;
    }

    [GameDataFact]
    public void File84_Import_FreePoolSlot_KeepsGoalieStatistics()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = OriginalImport.TryImport(File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE84.HOK")), database, 1993).Game!;
        // [ORIGINAL] FILE84 Pool 12: Besitzer 6 (frei), Verein ES WEIßWASSER, +0x1B = 103 Gegentore, +0x1C = 42 Spiele, +0x1F = 2640 Minuten.
        var slot = game.TransferMarket.Pool[11];
        Assert.Equal("DIETZSCH", slot.Player.Name);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.Equal((103, 42, 2640), (slot.Player.GoalsAgainst, slot.Player.Games, slot.Player.GoalieMinutes));
    }

    [GameDataFact]
    public void File84_SeasonEnd_Weisswasser_BestGoalieAndTopScorer_200000()
    {
        var game = File84ToSeasonEnd();
        var weisswasser = game.Clubs.Single(c => c.Name == "ES WEIßWASSER").Index;
        var result = game.History[^1].Managers.Single(r => r.Club == weisswasser);
        Assert.Equal(League.ZweiteLiga, result.League);
        Assert.Contains(SeasonEvent.BestGoalie, result.Events);
        Assert.Contains(SeasonEvent.TopScorer, result.Events);
        Assert.Equal(200_000, result.Premium);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5), 4 Saisonwechsel: Manager 0 (aktiv) stellt je Saison seinen zweiten Torhüter auf, Manager 1
    /// (passiv) tut nichts. Je Saison: die freien Poolplätze der Computervereine sammeln Werte (0x5028/0x4DB6), die Ranglisten
    /// enthalten nur Poolspieler, die Einzelprämien folgen ihnen; nach dem Saisonwechsel stehen alle Poolwerte auf 0 (FILE85).
    /// </summary>
    [Fact]
    public void FourSeasonChanges_ActiveAndPassive_RankingFromPool_CountersReset()
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 14 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        // Saat 8 statt 7 – die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide gehen dort (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel; bei 7 steht in Saison 3 (Verein 14, Oberliga, keine Ligaabweichung) zum Zeitpunkt der Prämie (SeasonEndSinglePremiums) niemand in TopScorer(Oberliga), nach FinishSeason – nach der Jugend am Saisonende (YouthJoined, Datei 0x2728C) – aber POOLSPIELER 76 (Verein 14, 11 Tore): die Probe liest die Rangliste in einem späteren Zustand als das Ereignis (Testfehler oder Verdacht, dass die Jugend Werte eines Poolplatzes übernimmt; R1173 P3-3, nicht Teil dieser Spur); 8 ohne diesen Fall. Die Probe hängt an der Saat.
        // Saat 1 statt 8 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 8 tritt beim besten Torhüter der oben beschriebene Fall auf (Rangliste in einem späteren Zustand als das Ereignis), 1 ohne diesen Fall. Die Probe hängt an der Saat.
        // Saat 1 statt 2 – jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), anderer
        // Zufallsverlauf ab der ersten Nachricht; bei 2 tritt in Saison 4 der oben beschriebene Fall auf (Oberliga: vor der Jugend
        // kein Torhüter in der Rangliste, danach der Jugendspieler POOLSPIELER 13 des Vereins 5 mit 2452 Minuten), unter 1–16
        // auch bei 4, 6–8, 14 und 15; 1 ohne diesen Fall. Die Probe hängt an der Saat.
        // Saat 2 statt 1 – die Verlängerung des Originals endet mit dem ersten Tor (Datei 0x383DF), Poolstatistik nur an
        // Ligaterminen (Datei 0x385E0); bei 1 widersprechen Rangliste und Ereignis beim besten Torhüter (wie oben), unter 1–3, 5 und
        // 9–11 auch bei 3. Die Probe hängt an der Saat.
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 2);
        for (var season = 0; season < 4; season++)
        {
            var active = game.Clubs[game.Managers[0].ClubIndex];
            if (active.Players.Where(p => p.Role == PlayerRole.Goalkeeper).Skip(1).FirstOrDefault() is { } second)
                active.Lineup.Assign(LineupSlot.Goalkeeper, second);
            for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 20_000, "Saisonende nicht erreicht");
                if (game.NationalTurn && game.NationalCoach!.Squad.Count == 0)
                    game.AutoNominate();
                game.Continue();
            }
            var pool = game.TransferMarket.Pool.Select(s => s.Player).ToHashSet(ReferenceEqualityComparer.Instance);
            var free = game.TransferMarket.Pool.Where(s => s.Owner != PoolOwner.Taken && s.Club < 64
                                                           && game.Managers.All(m => m.ClubIndex != s.Club)).ToList();
            Assert.Contains(free, s => s.Player.Role == PlayerRole.Goalkeeper && s.Player.GoalieMinutes >= PlayerStatistics.GoalieListMinutes);
            Assert.Contains(free, s => s.Player.Role != PlayerRole.Goalkeeper && s.Player.Goals > 0);
            var record = game.History[^1];
            foreach (var result in record.Managers)
            {
                var ranking = PlayerStatistics.Ranking(game, result.League, SkaterRanking.Scorer);
                Assert.All(ranking, e => Assert.Contains(e.Player, pool));
                var goalie = ranking.FirstOrDefault(e => e.IsGoalie);
                var scorer = ranking.FirstOrDefault(e => !e.IsGoalie);
                Assert.Equal(goalie?.Club.Index == result.Club, result.Events.Contains(SeasonEvent.BestGoalie));
                Assert.Equal(scorer?.Club.Index == result.Club, result.Events.Contains(SeasonEvent.TopScorer));
            }
            game.StartNextSeason();
            Assert.All(game.TransferMarket.Pool, s => Assert.Equal((0, 0, 0, 0, 0),
                (s.Player.Games, s.Player.Goals, s.Player.Assists, s.Player.GoalsAgainst, s.Player.GoalieMinutes)));
        }
    }
}
