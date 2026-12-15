namespace EishockeyManager.Core;

/// <summary>
/// Erreichte DEB-Pokalrunde je Manager (Managersatz +0xE6, Laufender Pokalstand der Bestenliste) aus dem importierten Stand.
/// </summary>
/// <remarks>
/// [ORIGINAL] Gewinnt der Verein des Managers eine Paarung, schreibt 0x34B76 die Runde DGROUP 0x5CF3 + 1 nach +0xE6 (Datei
/// 0x34D6D–0x34D8D). Das Remake rechnet den Wert beim Export aus den Runden seines DEB-Pokals; frühere Runden eines importierten
/// Stands kennt es aber nur aus dem Nachspielen (das HOK sichert nur die laufende Runde), FILE44: Runde 3 erreicht, im Nachspielen
/// nur die erste. Der Import hält den Wert deshalb je Manager für die Saison des Stands fest; der Export schreibt den größeren.
/// [APPROX] Wechselt der Manager in dieser Saison den Verein, bleibt der Wert des importierten Vereins stehen.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Erreichte Runde je Manager (Index in <see cref="Managers"/>) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, int> _debCupReachedResidue = [];

    /// <summary>Saison, für die <see cref="_debCupReachedResidue"/> gilt.</summary>
    private int _debCupReachedSeason;

    /// <summary>Import: erreichte Runde des Managers <paramref name="m"/> festhalten.</summary>
    private void KeepDebCupReached(int m, int reached)
    {
        _debCupReachedResidue[m] = reached;
        _debCupReachedSeason = Season;
    }

    /// <summary>Export: Runde aus dem DEB-Pokal des Remakes, in der Saison des Imports mindestens der importierte Wert.</summary>
    private int DebCupReached(int m, int club)
    {
        var round = DebCupRoundOf(club);
        return Season == _debCupReachedSeason && _debCupReachedResidue.TryGetValue(m, out var kept) ? Math.Max(round, kept) : round;
    }
}
