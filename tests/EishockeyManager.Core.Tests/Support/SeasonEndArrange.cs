using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Stellt den Zustand unmittelbar vor der ersten Poolschleife des Saisonendes her (em.exe Datei 0x2743B, im Zug von Manager 0 am
/// 29. April): Altern, Laufzeit − 1, Rückkehr und Laufbahnende laufen in <c>FinishSeason</c>, vor dem Bildschirm „Saisonende“.
/// Proben setzen Laufzeit, Verletzung oder Angebot deshalb nicht erst auf diesem Bildschirm.
/// </summary>
internal static class SeasonEndArrange
{
    /// <summary>Ruft <paramref name="arrange"/> bis zum Ende des Bereichs einmal, am nächsten Saisonende.</summary>
    public static IDisposable Before(Action<GameState> arrange)
    {
        var scope = new Scope(SeasonModule.SeasonEndObserver);
        SeasonModule.SeasonEndObserver = (checkpoint, game) =>
        {
            scope.Previous?.Invoke(checkpoint, game);
            if (checkpoint != SeasonModule.SeasonEndCheckpoint.SquadRun || scope.Done)
                return;
            scope.Done = true;
            arrange(game);
        };
        return scope;
    }

    private sealed class Scope(Action<SeasonModule.SeasonEndCheckpoint, GameState>? previous) : IDisposable
    {
        public Action<SeasonModule.SeasonEndCheckpoint, GameState>? Previous { get; } = previous;

        public bool Done { get; set; }

        public void Dispose()
        {
            SeasonModule.SeasonEndObserver = Previous;
            Assert.True(Done, "Saisonende nicht erreicht");
        }
    }
}
