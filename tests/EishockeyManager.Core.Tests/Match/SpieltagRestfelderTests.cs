using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Vereinsfelder, die der Spieltagsablauf 0x36B5D auch ohne eigenes Spiel ändert: Beginn 0x84D7(0) und Leeren der Strafbank am Ende
/// (Datei 0x377F7–0x37831). Sie stehen nur im Export.
/// </summary>
public sealed class SpieltagRestfelderTests
{
    private const int ManagerClub = 0;

    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = ManagerClub });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void PlayDate(GameState game, Club home, Club away, MatchCompetition competition, int seed) =>
        MatchEngine.PlayDate(game, [new LiveFixture(home, away, competition, true, OriginalRandom.FromSeed(seed))]);

    /// <summary>
    /// [ORIGINAL] Datei 0x84F7–0x857D: Zu Beginn jedes Spieltags verliert ein Computerverein den Linienwechsel-Modus, der Managerverein nicht;
    /// die Minuten der Reihen sind bei allen 0, und nach einem Ende ohne Torhüter steht die Abwehrreihe auf 2 (Bit 3 bleibt). Vorher
    /// blieben die Felder eines Vereins ohne Spiel stehen (FILE84 → TAG01, Satz 7 +0x2C: Original 0, Remake 3).
    /// </summary>
    [Fact]
    public void ClubWithoutMatch_IsResetAtStartOfMatchDay()
    {
        var game = NewGame(1);
        var manager = game.Clubs[game.Managers[0].ClubIndex];
        var others = game.Clubs.Where(c => c.League is not null && c != manager).ToList();
        foreach (var club in new[] { manager, others[0] })
        {
            club.Tactics.RecordMatchLines(0, 1);
            club.Tactics.RecordMatchEnd(3, favorite: true, 4, 5, skaters: 5, penaltyBox: 0, goaliePulled: true);
        }

        PlayDate(game, others[1], others[2], MatchCompetition.DebCup, 1);

        Assert.Equal((3, 0), (manager.Tactics.MatchLineMode, others[0].Tactics.MatchLineMode));
        foreach (var club in new[] { manager, others[0] })
        {
            Assert.Equal((0, 0), (club.Tactics.MatchLineMinutes(0), club.Tactics.MatchLineMinutes(1)));
            Assert.Equal((2, 1), (club.Tactics.MatchDefenseLine, club.Tactics.MatchAttackLine));
            Assert.True(club.Tactics.GoaliePulledAtEnd);
            Assert.True(club.Tactics.MatchFavorite);
        }
    }

    /// <summary>
    /// [ORIGINAL] „Voll manuell“ schreibt den Modus nicht (Datei 0x8F54): Der Wert aus einem früheren Spiel bleibt stehen. Vorher stand
    /// danach 0. Mit einem Modus steht dessen Nummer.
    /// </summary>
    [Theory]
    [InlineData(LineChangeMode.FullyManual, 4)]
    [InlineData((LineChangeMode)3, 3)]
    public void ManagerClub_KeepsLineMode_UnlessWritten(LineChangeMode mode, int expected)
    {
        var game = NewGame(1);
        var manager = game.Clubs[game.Managers[0].ClubIndex];
        manager.Tactics.LineChange = mode;
        manager.Tactics.RecordMatchEnd(4, favorite: false, 0, 0, skaters: 5, penaltyBox: 0, goaliePulled: false);
        TestSeason.PlayMatchDay(game);
        Assert.Equal(expected, manager.Tactics.MatchLineMode);
    }

    /// <summary>
    /// [ORIGINAL] 0x36B5D leert am Ende die Strafbank der Vereine aller sechs Managersätze, also auch die des Landes mit Bundestrainer
    /// (Satz 5). Ein Land ohne Bundestrainer behält sie. Vorher blieb sie auch beim Land des Bundestrainers stehen.
    /// </summary>
    [Fact]
    public void NationOfCoach_HasEmptyPenaltyBoxAfterMatch()
    {
        var othersKept = 0;
        for (var seed = 1; seed <= 6; seed++)
        {
            var game = GameModeTests.Create(seed, flag: false, globe: true, 5);
            game.Continue();
            game.National.AutoNominate();
            var nation = game.National.NationalCoach!.Nation;
            for (var step = 0; step < 12 && game.Seasons.Phase == SeasonPhase.Running; step++)
            {
                game.Continue();
                Assert.Equal(0, game.National.NationFieldTactics(nation).MatchPenaltyBox);
                othersKept += Enumerable.Range(NationalTeams.First, WorldCup.Teams)
                    .Count(n => n != nation && game.National.NationFieldTactics(n).MatchPenaltyBox != 0);
            }
        }
        Assert.True(othersKept > 0, "kein anderes Land endete mit einer Strafe");
    }

    /// <summary>
    /// [ORIGINAL] Ein Managersatz ohne Manager nennt Vereinssatz 0 (965B +0x14 = 0, FILE01, FILE52): Auch dessen Strafbank ist nach dem Spieltag
    /// leer, die anderer Computervereine nicht.
    /// </summary>
    [Fact]
    public void FirstClubRecord_HasEmptyPenaltyBoxAfterMatchDay()
    {
        var othersKept = 0;
        for (var seed = 1; seed <= 4; seed++)
        {
            var game = NewGame(seed);
            var manager = game.Managers[0].ClubIndex;
            var first = game.Seasons.LeagueSlots(League.Bundesliga)[0];
            for (var day = 0; day < 6; day++)
            {
                TestSeason.PlayMatchDay(game);
                Assert.Equal(0, game.Clubs[first].Tactics.MatchPenaltyBox);
                othersKept += game.Clubs.Count(c => c.League is not null && c.Index != first && c.Index != manager && c.Tactics.MatchPenaltyBox != 0);
            }
        }
        Assert.True(othersKept > 0, "kein Computerverein endete mit einer Strafe");
    }
}
