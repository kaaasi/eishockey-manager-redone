namespace EishockeyManager.Core;

/// <summary>
/// Erreichte DEB-Pokalrunde je Manager (Managersatz +0xE6, Laufender Pokalstand der Bestenliste) aus dem importierten Stand.
/// </summary>
/// <remarks>
/// [ORIGINAL] Gewinnt der Verein des Managers eine Paarung, schreibt 0x34B76 die Runde DGROUP 0x5CF3 + 1 nach +0xE6 (Datei
/// 0x34D6D–0x34D8D). Das Remake rechnet den Wert beim Export aus den Runden seines DEB-Pokals; frühere Runden eines importierten
/// Stands kennt es aber nur aus dem Nachspielen (das HOK sichert nur die laufende Runde), FILE44: Runde 3 erreicht, im Nachspielen
/// je nach Zufall eine andere. Der Import hält deshalb je Manager den Wert des Stands und die Runde des Nachspielens fest; in der
/// Saison des Imports schreibt der Export den importierten Wert plus die Runden, die der Verein seit dem Import erreicht hat.
/// [APPROX] Wechselt der Manager in dieser Saison den Verein, zählen die Runden des neuen Vereins über der Runde, die der alte beim
/// Import erreicht hatte.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Erreichte Runde je Manager (Index in <see cref="Managers"/>) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, int> _debCupReachedResidue = [];

    /// <summary>Runde je Manager aus dem DEB-Pokal des Remakes direkt nach dem Import (Nachspielen und laufende Runde des Stands).</summary>
    private readonly Dictionary<int, int> _debCupRoundAtImport = [];

    /// <summary>Saison, für die <see cref="_debCupReachedResidue"/> gilt.</summary>
    private int _debCupReachedSeason;

    /// <summary>Import: erreichte Runde des Managers <paramref name="m"/> festhalten.</summary>
    private void KeepDebCupReached(int m, int reached)
    {
        _debCupReachedResidue[m] = reached;
        _debCupReachedSeason = Season;
    }

    /// <summary>Import nach dem DEB-Pokal (<c>ApplyCups</c>): Runde des Remakes je Manager festhalten.</summary>
    private void KeepDebCupRoundAtImport()
    {
        _debCupRoundAtImport.Clear();
        foreach (var m in _debCupReachedResidue.Keys)
            _debCupRoundAtImport[m] = DebCupRoundOf(Managers[m].ClubIndex);
    }

    /// <summary>Export: Runde aus dem DEB-Pokal des Remakes; in der Saison des Imports der importierte Wert plus die Runden seitdem.</summary>
    private int DebCupReached(int m, int club)
    {
        var round = DebCupRoundOf(club);
        if (Season != _debCupReachedSeason || !_debCupReachedResidue.TryGetValue(m, out var kept))
            return round;
        var atImport = _debCupRoundAtImport.GetValueOrDefault(m, round);
        return kept + Math.Max(0, round - atImport);
    }
}
