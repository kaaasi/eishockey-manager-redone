using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Torszene eines Managervereins ohne einen einzigen Eingesetzten. [ORIGINAL] 0x53C57 kehrt mit Live-Anzeige nach dem Zählen zurück (Datei
/// 0x53D73–0x53D89): keine Szenenwahl, kein Schütze, keine Meldung (<c>r36_funde_live.py</c>, Abschnitt 4). Vorher wurde die Szene gezogen.
/// </summary>
public sealed class EmptyLineupGoalSceneTests
{
    [Theory]
    [InlineData(0, 1, true, true)]
    [InlineData(1, 1, true, false)]
    [InlineData(22, 1, true, false)]
    [InlineData(0, 1, false, false)]
    [InlineData(0, GameOptions.PermanentRinkLiveMode, true, false)]
    public void Scene_OnlyWithDressedPlayers(int dressed, int liveMode, bool managed, bool silent)
    {
        var random = OriginalRandom.FromState(12345, 67890);
        var row = new LiveScoreboardRow(2, 5);
        var team = managed
            ? new LiveTeam { Managed = true, Squad = OriginalSquads.Create(OriginalSquads.From(dressed)) }
            : new LiveTeam();
        MatchEngine.PlayWithScoreboard(row, () =>
        {
            OriginalMinutes.GoalScene(10, 0, goal: true, team, random);
            return new MatchReport();
        }, new GameOptions { LiveMode = liveMode }, dayActive: true);
        var chance = Assert.Single(row.ChanceList);
        Assert.Equal((10, 0, true, silent), (chance.Minute, chance.Side, chance.Goal, chance.Silent));
        Assert.Equal(1, row.Chances(0, 0));
        Assert.Equal(silent ? 0 : 1, row.Scenes.Count);
        Assert.Equal(silent, random.Rand.State == 12345u);
    }

    /// <summary>
    /// Ein Tor ohne Eingesetzten zählt auf dem zuletzt gewählten Kaderplatz [0xE2A7], wenn 0x541D9 läuft: ohne Live-Anzeige und mit
    /// Dauer-Eisfeld (DGROUP 0x5A56 = 0), nicht mit Live-Anzeige.
    /// </summary>
    [Theory]
    [InlineData(1, true, false)]
    [InlineData(1, false, true)]
    [InlineData(GameOptions.PermanentRinkLiveMode, true, true)]
    public void Goal_WithoutDressedPlayers_CountsOnlyWithoutLiveDisplay(int liveMode, bool dayActive, bool counted)
    {
        var team = new LiveTeam
        {
            Managed = true, Squad = OriginalSquads.Create(OriginalSquads.From(0)), Scorers = new ScorerRegister { Slot = 11 },
        };
        Player? scorer = null;
        MatchEngine.PlayWithScoreboard(null, () =>
        {
            scorer = OriginalMinutes.ScoringPlayers(team, goal: true, OriginalRandom.FromSeed(1))?.Scorer.Player;
            return new MatchReport();
        }, new GameOptions { LiveMode = liveMode }, dayActive);
        Assert.Equal(counted ? "SPIELER11" : null, scorer?.Name);
    }
}
