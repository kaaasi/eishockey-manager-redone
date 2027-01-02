using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// [ORIGINAL] Merker „Managerverein spielt“ je Termin (em.exe Datei 0x36FEA–0x3700B, Sprung bei 0x37028 vor den Wettbewerbsprüfungen
/// 0x3702E–0x37085, <see cref="MatchEngine.RunsInMinuteLoop"/>) im Saisonablauf; einzelne Termine: <see cref="SpieltagGemeinsamTests"/>.
/// </summary>
public class SaisonManagerTagTests
{
    private static GameState Create(int seed, params int[] clubs)
    {
        var setup = new GameSetup { Duration = GameDuration.Unbegrenzt, EuropeAndWorldCup = true };
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i], StartLeague = (League)(clubs[0] / 12) });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        game.Options.ShowDebCup = false;      // Termin ohne Managerverein: schneller Weg 0x3731F
        game.Options.ShowEuropeanCup = false;
        return game;
    }

    private static void Hold(GameState game)
    {
        foreach (var m in game.Managers)
        {
            m.SetMoney(10_000_000);
            TestSeason.KeepSquad(game, m);
        }
    }

    /// <summary>Spielt bis zum ersten Tag des Managers in diesem Wettbewerb und zählt schnellen Weg und Minutenschleife dieses einen Tages.</summary>
    private static (int Fast, int Loop, int Day) CountManagerCupDay(GameState game, Competition kind)
    {
        for (var guard = 0; guard < 5000; guard++)
        {
            Hold(game);
            if (game.Seasons.Phase == SeasonPhase.Running
                && game.Seasons.MatchOn(game.CurrentDay, game.Managers[0].ClubIndex) is { } m && m.Competition == kind)
            {
                var day = game.CurrentDay;
                OriginalMinutes.FastCupCalls = 0;
                OriginalMinutes.MinuteLoopCalls = 0;
                game.Continue();
                return (OriginalMinutes.FastCupCalls, OriginalMinutes.MinuteLoopCalls, day);
            }
            if (game.Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
                break;
            game.Continue();
        }
        throw new InvalidOperationException($"Kein Tag mit {kind} für den Manager gefunden.");
    }

    /// <summary>
    /// Der Anzeigeschalter des DEB-Pokals ist aus: Am Tag des Managers (Bundesligist Köln) rechnen trotzdem alle 16 Paarungen Minute für
    /// Minute. Vorher nahmen die Paarungen ohne Manager den schnellen Weg.
    /// </summary>
    [Fact]
    public void ManagerPlaysCupDay_AllPairingsUseMinuteLoop()
    {
        var (fast, loop, _) = CountManagerCupDay(Create(seed: 5, 5), Competition.DebCup);
        Assert.Equal((0, 16), (fast, loop));
    }

    /// <summary>
    /// Pokal- und Play-off-Tage, an denen kein Managerverein spielt, nehmen bei ausgeschalteter Anzeige den schnellen Weg, auch wenn derselbe
    /// Aufruf mit einem Ligatag des Managers beginnt: Der Merker gilt nur für seinen Termin.
    /// </summary>
    [Fact]
    public void NoManagerInvolved_FastPath()
    {
        var game = Create(seed: 5, 5);
        var fast = 0;
        for (var guard = 0; guard < 5000 && game.Seasons.Phase is not (SeasonPhase.SeasonOver or SeasonPhase.GameOver); guard++)
        {
            Hold(game);
            var own = game.Seasons.MatchOn(game.CurrentDay, game.Managers[0].ClubIndex);
            OriginalMinutes.FastCupCalls = OriginalMinutes.MinuteLoopCalls = 0;
            game.Continue();
            if (own is { Competition: Competition.League } && OriginalMinutes.FastCupCalls > 0)
            {
                Assert.Equal(18, OriginalMinutes.MinuteLoopCalls); // nur der Ligaspieltag
                fast++;
            }
        }
        Assert.True(fast > 0, "kein Termin ohne Managerverein gefunden");
    }

    /// <summary>
    /// Mehrsaisonprobe über vier Saisonwechsel, passiver und aktiver Manager, zwei Vereine, mit Europapokal und WM: ohne Fehler, Satzfolge der
    /// Ligen vollständig, Sichern und Laden nach jeder Saison gleich.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourSeasonChanges(bool active)
    {
        var game = Create(seed: 21, 5, 30);
        for (var season = 0; season < 4; season++)
        {
            for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                Hold(game);
                if (active && !game.RegularSeasonOver)
                    TestSeason.PlayMatchDay(game);
                else
                    game.Continue();
            }
            game.Seasons.StartNextSeason();
            foreach (var league in Enum.GetValues<League>())
                Assert.Equal(GameState.ClubsPerLeague, game.Seasons.LeagueSlots(league).Count);
            var saved = SaveGame.Save(game);
            Assert.Equal(saved, SaveGame.Save(SaveGame.Load(saved).Game!));
        }
    }
}
