namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Vergleichsschalter „Fehler des Originals wie im Original“ für Verlaufsvergleich (Szenario <c>verlauf-tag</c>) und Tests; im Spiel
/// aus. Er gilt bis zum Ende des Bereichs für den laufenden Ablauf (<see cref="AsyncLocal{T}"/>), ist kein Spielstandsfeld und hat keine
/// Einstellung im Spiel.
/// </summary>
internal sealed class ComparisonSwitch
{
    private readonly AsyncLocal<bool> _on = new();

    /// <summary>Gilt der Schalter im laufenden Ablauf?</summary>
    public bool IsOn => _on.Value;

    /// <summary>Schaltet bis zum <see cref="ComparisonScope.Dispose"/> des Ergebnisses ein.</summary>
    public ComparisonScope Begin()
    {
        var previous = _on.Value;
        _on.Value = true;
        return new ComparisonScope(_on, previous);
    }
}

/// <summary>
/// Bereich eines <see cref="ComparisonSwitch"/>. Ein bedingter Bereich nimmt <c>ComparisonScope?</c> mit <c>null</c>, nicht
/// <c>default</c>.
/// </summary>
public readonly struct ComparisonScope : IDisposable
{
    private readonly AsyncLocal<bool> _on;
    private readonly bool _previous;

    internal ComparisonScope(AsyncLocal<bool> on, bool previous) => (_on, _previous) = (on, previous);

    /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
    public void Dispose() => _on.Value = _previous;
}
