namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche an den Wettbewerben (<see cref="GameActions.Cups"/>). Jede Methode ist genau eine Aktion der Session
/// (<see cref="GameSession.Do{T}"/>).
/// </summary>
public readonly struct CupActions
{
    private readonly GameSession _session;

    internal CupActions(GameSession session) => _session = session;

    /// <summary>„Aber klar“ bei der Auslosung des DEB-Pokals: Reihenfolge des Aufdeckens (<see cref="CompetitionModule.OnDebCupDrawLive"/>).</summary>
    public IReadOnlyList<int> DrawDebCupLive(int slotCount) => _session.Do(game => game.Cups.OnDebCupDrawLive(slotCount));
}
