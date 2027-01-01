using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// [ORIGINAL] Play-offs und Aufstiegsrunden laufen in einem Aufruf von 0x36B5D mit Maske 0xC (Datei 0x31A3C): eine Reihenliste (DGROUP 0xA75C) und
/// ein Merker [0xA70E] für beide Wettbewerbe (<see cref="LiveScoreboard.SameRun"/>).
/// </summary>
public class PlayoffAufstiegGemeinsamerTerminTests
{
    private const int PlayoffClub = 2;
    private const int PromotionClub = 13;

    /// <summary>Erster gemeinsamer Termin mit einem Manager in den Play-offs und einem in der Aufstiegsrunde (noch nicht gespielt).</summary>
    private static GameState FirstDate()
    {
        var day = SeasonCalendar.DaysOf(DayEvents.Playoffs)[0];
        for (var seed = 1; seed <= 20; seed++)
        {
            var game = GameModeTests.Create(seed, true, false, PlayoffClub, PromotionClub);
            for (var guard = 0; game.CurrentDay < day; guard++)
            {
                Assert.True(guard < 2000 && game.Seasons.Phase == SeasonPhase.Running, "Termin nicht erreicht");
                game.Continue();
            }
            game.Seasons.Playoffs!.PrepareDate(0);
            if (game.CurrentDay == day && game.Seasons.Playoffs.Rounds[0].Any(s => s.NextPairing.Home == PlayoffClub || s.NextPairing.Away == PlayoffClub)
                && game.Seasons.RelegationGroups.Any(g => g.Rounds[0].Matches.Any(m => m.Home == PromotionClub || m.Away == PromotionClub)))
                return game;
        }
        Assert.Fail("keine Saat mit je einem Manager in Play-offs und Aufstiegsrunde");
        return null!;
    }

    [Fact]
    public void EinTermin_EineListeZweiReihen_EinMerker()
    {
        var game = FirstDate();
        foreach (var club in game.Clubs)
            club.SetWatchMode(club.Index is PlayoffClub or PromotionClub ? GameState.WatchLive : GameState.WatchOff);

        game.Seasons.Playoffs!.PlayDate(0, game.CurrentDay, game, game.OriginalRandom, game.Seasons.RelegationGroups);

        var board = Assert.IsType<LiveScoreboard>(MatchEngine.CurrentScoreboard(game));
        Assert.Equal(2, board.Rows.Count);
        Assert.Equal((board.Rows[0], board.Rows[1]), (board.RowOf(PlayoffClub), board.RowOf(PromotionClub)));

        // Zuletzt vorbereitet ist eine Paarung der Aufstiegsrunde; ihr Merker ist noch der des ganzen Ablaufs.
        var register = MatchEngine.TurnManagerOf(game, MatchCompetition.Relegation, liveDisplay: false);
        Assert.Same(register, MatchEngine.TurnManagerOf(game, MatchCompetition.Playoff, liveDisplay: false));
        Assert.True(register.LiveDisplay);
    }
}
