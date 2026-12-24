using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zufallsabbild des Spielstands (<see cref="GameState.CaptureRng"/>, <see cref="GameState.RestoreRng"/>): Original-Ströme und
/// die Quelle der Computerkader lassen sich sichern und fortsetzen.
/// </summary>
public class RngTests
{
    /// <summary>
    /// Spielstand: Abbild der Quellen (gemeinsamer Strom, Computerkader) sichern, weiterspielen, zurücksetzen – die Folgen wiederholen sich.
    /// Noch nicht erzeugte Quellen bleiben „nicht erzeugt“ und entstehen danach wie bisher aus dem Saison-Seed.
    /// </summary>
    [Fact]
    public void GameState_CaptureRestore_RepeatsAllSources_AndKeepsLazyCreation()
    {
        // „Noch nicht erzeugt“ (je nach Spielstart schon belegt) wird über ein Abbild ohne die verzögert erzeugte Quelle hergestellt.
        var fresh = TestGames.Create(7);
        var full = fresh.CaptureRng();
        Assert.Equal(full, fresh.CaptureRng()); // Abbild verbraucht nichts
        var lazy = full with { ComputerSquads = null };
        fresh.RestoreRng(lazy);
        Assert.Equal(lazy, fresh.CaptureRng()); // bleibt „nicht erzeugt“, bis darauf zugegriffen wird

        var expected = Draw(fresh); // erzeugt die Quelle neu aus dem Saison-Seed
        var twin = TestGames.Create(7);
        twin.RestoreRng(lazy);
        Assert.Equal(expected, Draw(twin));

        var game = TestGames.Create(7);
        for (var i = 0; i < 3; i++)
            TestSeason.PlayMatchDay(game);
        var snapshot = game.CaptureRng();
        // FinanceRandom entfällt (gemeinsamer Strom); übrig ist die Quelle der Computerkader.
        var first = Draw(game);
        game.RestoreRng(snapshot);
        Assert.Equal(first, Draw(game));
    }

    /// <summary>Zwei Spiele: eines am Spieltag 5 auf das Zufallsabbild eines Zwillings gesetzt, danach gleicher Verlauf.</summary>
    [Fact]
    public void GameState_RestoredRng_TwinPlaysIdentically()
    {
        var a = TestGames.Create(5);
        var b = TestGames.Create(5);
        for (var i = 0; i < 5; i++)
        {
            TestSeason.PlayMatchDay(a);
            TestSeason.PlayMatchDay(b);
        }
        var snapshot = a.CaptureRng();
        a.OriginalRandom.Next(); // a weicht ab …
        a.RestoreRng(snapshot); // … und wird zurückgesetzt
        for (var i = 0; i < 10; i++)
        {
            TestSeason.PlayMatchDay(a);
            TestSeason.PlayMatchDay(b);
        }
        Assert.Equal(b.CaptureRng(), a.CaptureRng());
        Assert.Equal(b.Managers.Select(m => m.Money), a.Managers.Select(m => m.Money));
    }

    private static int[] Draw(GameState game) =>
        [game.OriginalRandom.Next(), game.Transfers.ComputerSquadRandom.Next(), game.OriginalRandom.Next()];
}
