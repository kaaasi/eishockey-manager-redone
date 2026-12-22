namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Vergleichsschalter „Meisterrunde aus Resten der Vorsaison“ für Verlaufsvergleiche mit dem Original
/// (<c>docs/analyse/dosbox-verlauf.md</c>); im Spiel aus.
/// <para>
/// Nach dem Saisonwechsel wertet das Original Vereine aus der Play-off-Liste der Vorsaison in der Werbebewertung als „in der
/// Meisterrunde“; das Remake korrigiert das (<see cref="CurrentParticipation"/>). Der Vergleich liefe dadurch bei einem betroffenen
/// Manager ab den Werbeangeboten des Saisonwechsels auseinander. Der Schalter nennt die betroffenen Manager und rechnet für sie bis zu
/// den Play-offs der neuen Saison wie das Original, damit die übrige Zugfolge prüfbar bleibt. Er gilt nur innerhalb von
/// <see cref="ChampionshipRemnant"/> für den laufenden Ablauf (<see cref="AsyncLocal{T}"/>), ist kein Spielstandsfeld und hat keine
/// Einstellung im Spiel.
/// </para>
/// </summary>
public sealed partial class GameState
{
    private static readonly AsyncLocal<IReadOnlyList<int>?> s_championshipRemnant = new();

    /// <summary>Schaltet den Vergleich bis zum Ende des Bereichs für die Manager <paramref name="managers"/> (Index) ein.</summary>
    public static ChampionshipRemnantScope ChampionshipRemnant(params int[] managers)
    {
        var previous = s_championshipRemnant.Value;
        s_championshipRemnant.Value = [.. managers];
        return new ChampionshipRemnantScope(previous);
    }

    private bool IsChampionshipRemnant(int club) =>
        s_championshipRemnant.Value is { } managers && Phase == SeasonPhase.Running && Playoffs is null && Season > FirstSeason
        && managers.Any(m => m < Managers.Count && Managers[m].ClubIndex == club);

    /// <summary>Ende des Bereichs aus <see cref="ChampionshipRemnant"/>.</summary>
    public readonly struct ChampionshipRemnantScope : IDisposable
    {
        private readonly IReadOnlyList<int>? _previous;

        internal ChampionshipRemnantScope(IReadOnlyList<int>? previous) => _previous = previous;

        /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
        public void Dispose() => s_championshipRemnant.Value = _previous;
    }
}
