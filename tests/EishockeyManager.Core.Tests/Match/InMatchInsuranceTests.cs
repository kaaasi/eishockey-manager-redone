using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Versicherung bei einer Verletzung im Spiel. [ORIGINAL] 0x38B8F ruft nach der Verletzung eines Spielers mit Prämie (+0x30/+0x32 ≠ 0)
/// die Leistung 0x07089 für seinen Manager (Datei 0x38D46–0x38D6A): das Vierfache der Prämie und eine Meldung.
/// </summary>
public class InMatchInsuranceTests
{
    /// <summary>400 Ligaspiele mit und ohne Reihe im Live-Bildschirm; Prämie 1.000 DM für jeden Spieler bzw. für keinen.</summary>
    [Theory]
    [InlineData(true, GameState.WatchOff)]
    [InlineData(true, GameState.WatchLive)]
    [InlineData(false, GameState.WatchOff)]
    public void InjuryInMatch_InsuredPlayer_PaysFourfoldPremiumWithMessage(bool insured, int watch)
    {
        var game = TestGames.Create(2);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        club.SetWatchMode(watch);
        foreach (var p in club.Players)
            p.SetInsurancePremium(insured ? 1_000 : 0);
        var opponent = game.LeagueClubs(club.League!.Value).First(c => c != club);
        var injuries = 0;
        for (var i = 0; i < 400; i++)
        {
            var money = manager.Money;
            var report = MatchEngine.PlayWithEvents(game, club, opponent, MatchCompetition.League, knockOut: false, game.OriginalRandom);
            var hurt = report.Events.Where(e => e.Kind == MatchEventKind.Injury && e.Side == 0).Select(e => e.Player!).ToList();
            injuries += hurt.Count;
            Assert.Equal(insured ? 4_000 * hurt.Count : 0, manager.Money - money);
            Assert.Equal(insured ? hurt.Count : 0,
                hurt.Count(p => game.Finances.Inbox(manager).Any(m => m.Lines.SequenceEqual(TransferModule.InsuranceMessage(p.Name, 4_000, false)))));
            foreach (var p in club.Players)
                p.SetInjuredGames(0);
            club.AutoLineup();
        }
        Assert.True(injuries >= 10, $"{injuries} Verletzungen");
    }
}
