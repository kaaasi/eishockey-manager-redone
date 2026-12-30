using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>Stand des Managers im DEB-Pokal (<see cref="Manager.DebCupStage"/>, Managersatz +0xE6).</summary>
public sealed class DebPokalstandTests
{
    /// <summary>
    /// [ORIGINAL] 1 nach der Auslosung (Datei 0x34333), nach jedem Sieg die Runde + 1 (Datei 0x34D8D), im Endspiel also 6; der Verlauf
    /// übernimmt den Stand (Datei 0x55C87).
    /// </summary>
    [Fact]
    public void Stand_FolgtDenSiegen_BisZumVerlauf()
    {
        var stages = new HashSet<int>();
        for (var seed = 1; seed <= 12; seed++)
        {
            var game = TestGames.Create(seed);
            var manager = game.Managers[0];
            Assert.Equal(1, manager.DebCupStage);
            TestSeason.RunThroughDay(game, int.MaxValue);
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);

            var cup = game.Cups.DebCup!;
            var wins = cup.Rounds.Count(r => r.Any(t => t.Winner == manager.ClubIndex));
            Assert.Equal(wins + 1, manager.DebCupStage);
            stages.Add(manager.DebCupStage);
            var history = game.Statistics.ManagerHistory(0)[^1];
            Assert.Equal(wins, history.DebRound);
            Assert.Equal(cup.Winner == manager.ClubIndex ? CupOutcome.Winner : CupOutcome.Eliminated, history.Deb);
            Assert.Equal((byte)(manager.DebCupStage | (cup.Winner == manager.ClubIndex ? 0x80 : 0)), SeasonCodes.Of(history).Deb);

            game.Seasons.StartNextSeason();
            Assert.Equal(1, manager.DebCupStage);
        }
        Assert.True(stages.Count > 1, "kein Sieg im DEB-Pokal in den Proben");
    }

    /// <summary>[ORIGINAL] Ein hinzugekommener Manager ist bis zum nächsten Sieg seines Vereins „nicht im Wettbewerb“ (30, Datei 0x29905).</summary>
    [Fact]
    public void HinzugekommenerManager_NichtImWettbewerb()
    {
        var game = TestGames.Create(3);
        var cup = game.Cups.DebCup!;
        var club = cup.Participants.First(c => c != game.Managers[0].ClubIndex);
        var added = game.Seasons.AddManager(new ManagerSetup { Name = "NEU", ClubIndex = club });
        Assert.Equal(Manager.NotInDebCup, added.DebCupStage);
        Assert.Equal(1, game.Managers[0].DebCupStage);
        Assert.True(TestSeason.RunUntil(game, () => cup.Rounds.Count == 2));
        Assert.Equal(cup.Rounds[0].Any(t => t.Winner == added.ClubIndex) ? 2 : Manager.NotInDebCup, added.DebCupStage);
    }

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager: Pokalstand und Verlauf folgen den Siegen, die Kennzeichen des Saisonendes den
    /// Ereignissen und bleiben bis zum nächsten 13. April; gesichert und geladen ist der Stand an jedem Wechsel derselbe und geht genauso weiter.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_StandKennzeichenUndLaden(bool active)
    {
        var game = TestGames.Create(5);
        var manager = game.Managers[0];
        var changes = 0;
        RngTwinProbeTests.Run(game, active, afterStep: null, changes: 4, beforeChange: g =>
        {
            changes++;
            var cup = g.Cups.DebCup!;
            Assert.Equal(1 + cup.Rounds.Count(r => r.Any(t => t.Winner == manager.ClubIndex)), manager.DebCupStage);
            Assert.Equal(manager.DebCupStage - 1, g.Statistics.ManagerHistory(0)[^1].DebRound);
            var events = g.Seasons.History[^1].Managers[0].Events;
            foreach (var (bit, e) in new[]
                     {
                         (0x01, SeasonEvent.Promotion), (0x02, SeasonEvent.Relegation), (0x04, SeasonEvent.ForcedRelegation),
                         (0x08, SeasonEvent.GermanChampion), (0x10, SeasonEvent.CupWinner),
                     })
                Assert.Equal(events.Contains(e), (manager.SeasonEndFlags & bit) != 0);
            Assert.Equal(g.Seasons.HasTopFiveStatus(g.Seasons.History[^1], g.Seasons.History[^1].Managers[0]), (manager.SeasonEndFlags & 0x40) != 0);

            var loaded = SaveGame.Load(SaveGame.Save(g)).Game!;
            var seamless = SaveGame.Load(SaveGame.Save(g)).Game!;
            loaded.Seasons.StartNextSeason();
            loaded = SaveGame.Load(SaveGame.Save(loaded)).Game!;
            seamless.Seasons.StartNextSeason();
            Assert.Equal(manager.SeasonEndFlags, loaded.Managers[0].SeasonEndFlags);
            Assert.Equal(1, loaded.Managers[0].DebCupStage);
            for (var i = 0; i < 6; i++)
            {
                loaded.Continue();
                seamless.Continue();
            }
            Assert.Equal(SaveGame.Save(seamless), SaveGame.Save(loaded));
        });
        Assert.Equal(4, changes);
    }

    /// <summary>Energie der Kaderplätze: Beginn des Spieltags auch für Vereine ohne Spiel, ein neuer Platz beginnt mit 0.</summary>
    [Fact]
    public void Energie_SpieltagSetztAlleKaderplaetzeDerManager()
    {
        var game = TestGames.Create(3);
        var players = game.Clubs[game.Managers[0].ClubIndex].Players;
        Assert.All(players, p => Assert.Equal(0, p.MatchEnergy));
        players[0].SetStrain(160);
        game.BeginMatchDayFields(MatchEngine.PreparedPlayerEnergy);
        Assert.All(players, p => Assert.Equal(MatchEngine.PreparedPlayerEnergy(p), p.MatchEnergy));
        var before = players[0].MatchEnergy;
        Assert.True(before < 90);
        game.Squads.RecoverSlotEnergy(MatchEngine.RecoveredEnergy);
        Assert.Equal(MatchEngine.RecoveredEnergy(before), players[0].MatchEnergy);
    }
}
