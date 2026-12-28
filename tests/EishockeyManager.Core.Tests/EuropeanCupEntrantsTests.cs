using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Deutsche Europapokal-Teilnehmer nach der abgeschlossenen Saison (<see cref="EuropeanCup.Entrants"/>), wie das Fenster „Saisonende“ sie abfragt.
/// [ORIGINAL] 0x346D5 bildet die Liste vor dem Fenster „Saisonende“ (Datei 0x56453 vor 0x5645D), 0x34872 fragt sie ab.
/// </summary>
public class EuropeanCupEntrantsTests
{
    private static void PlayToSeasonEnd(GameState game, bool active)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            if (game.Cups.EuropeanCup is { } cup)
                Assert.Equal(cup.GermanEntrants, EuropeanCup.Entrants(game)); // vor dem 29. April die der laufenden Saison
            foreach (var m in game.Managers)
                m.SetMoney(Math.Max(m.Money, 10_000_000));
            if (active)
                GameModeTests.ActiveSecondManager(game);
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    /// <summary>
    /// Mehrsaisonprobe über vier Saisonwechsel, passiv und aktiv, mit und ohne Europapokal: Die Teilnehmer sind der Meister und der
    /// deutsche Europacupsieger der abgelaufenen Saison und stimmen mit der Auslosung der Folgesaison überein; nach dem Laden gleich.
    /// </summary>
    [Theory]
    [InlineData(true, false, 2)]
    [InlineData(true, true, 2)]
    [InlineData(false, false, 3)]
    [InlineData(false, true, 11)]
    public void MultiSeason_EntrantsMatchTitlesAndNextDraw(bool globe, bool active, int seed)
    {
        var game = GameModeTests.Create(seed, true, globe, 2, 30);
        for (var change = 0; change <= 4; change++)
        {
            PlayToSeasonEnd(game, active);
            var titles = game.Seasons.History[^1].Titles;
            var expected = new List<int> { titles[Title.GermanChampion] };
            if (titles.TryGetValue(Title.EuropeanCupWinner, out var holder) && holder < EuropeanCup.FirstOpponent && holder != expected[0])
                expected.Add(holder);
            Assert.Equal(expected, EuropeanCup.Entrants(game));
            var loaded = SaveGame.Load(SaveGame.Save(game));
            Assert.True(loaded.Success, loaded.Error);
            Assert.Equal(expected, EuropeanCup.Entrants(loaded.Game!));
            if (change == 4)
                break;
            game.Seasons.StartNextSeason();
            Assert.Equal(expected, EuropeanCup.Entrants(game));
            if (game.Cups.EuropeanCup is { GermanEntrants.Count: > 0 } cup)
                Assert.Equal(expected, cup.GermanEntrants);
        }
    }

    /// <summary>
    /// Meister und Europacupsieger verschieden → zwei Teilnehmer, gleich → einer, ausländischer Sieger → nur der Meister
    /// (Datei 0x34732: Index unter 64; 0x3473E: nicht doppelt).
    /// </summary>
    [Theory]
    [InlineData(5, 7, new[] { 5, 7 })]
    [InlineData(5, 5, new[] { 5 })]
    [InlineData(5, 64, new[] { 5 })]
    [InlineData(5, 63, new[] { 5, 63 })]
    public void Entrants_FollowTitlesOfFinishedSeason(int champion, int winner, int[] expected)
    {
        var game = GameModeTests.Create(2, true, true, 2);
        PlayToSeasonEnd(game, active: false);
        var titles = game.Seasons.History[^1].WritableTitles;
        titles[Title.GermanChampion] = champion;
        titles[Title.EuropeanCupWinner] = winner;
        Assert.Equal(expected, EuropeanCup.Entrants(game));
    }
}
