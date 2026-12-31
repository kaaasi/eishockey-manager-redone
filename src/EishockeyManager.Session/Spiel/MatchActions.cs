namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche am Live-Halt eines Spieltags (<see cref="GameActions.Matches"/>). Jede Methode ist genau eine Aktion der
/// Session (<see cref="GameSession.Do{T}"/>); am Halt gehört sie ohne eigenen Rückfallpunkt zur Transaktion des Tags, ein Fehler bricht ihn über
/// <see cref="LiveRun.Abort"/> ab. Uhr und Spielkader leben nur in der Rechnung dieses Tags und werden deshalb nicht neu aufgelöst.
/// </summary>
public readonly struct MatchActions
{
    private readonly GameSession _session;

    internal MatchActions(GameSession session) => _session = session;

    /// <summary>Ende der Live-Anzeige: Geschwindigkeit und Darstellung zurück (<see cref="LiveClock.EndMatchDay"/>).</summary>
    public void EndMatchDay(LiveClock clock) => _session.Do(_ => clock.EndMatchDay());

    /// <summary>Vor den Spieloptionen der Leertaste (<see cref="LiveClock.BeforeOptions"/>).</summary>
    public void BeforeOptions(LiveClock clock) => _session.Do(_ => clock.BeforeOptions());

    /// <summary>Nach den Spieloptionen der Leertaste (<see cref="LiveClock.AfterOptions"/>).</summary>
    public void AfterOptions(LiveClock clock) => _session.Do(_ => clock.AfterOptions());

    /// <summary>Lampe „Schnelldurchlauf“ (<see cref="LiveClock.ToggleLamp"/>).</summary>
    public void ToggleLamp(LiveClock clock) => _session.Do(_ => clock.ToggleLamp());

    /// <summary>Einsatz einer Mannschaft (<see cref="MatchIntervention.SetEffort"/>).</summary>
    public bool SetEffort(LiveTeam team, int effort) => _session.Do(_ => MatchIntervention.SetEffort(team, effort));

    /// <summary>Angriff einer Mannschaft (<see cref="MatchIntervention.SetAttack"/>).</summary>
    public bool SetAttack(LiveTeam team, int attack) => _session.Do(_ => MatchIntervention.SetAttack(team, attack));

    /// <summary>
    /// Aufstellung bzw. Taktik im Spiel verlassen, auch beim Wechsel zwischen beiden (<see cref="MatchIntervention.OnScreenLeft"/>; Mannschaft und
    /// Verein aus <see cref="LiveRun.Intervention"/>).
    /// </summary>
    public void LeaveScreen(LiveTeam team, Club club, InterventionMode screen) =>
        _session.Do(game => MatchIntervention.OnScreenLeft(game, team, club, screen));

    /// <summary>Reihe aufs Eis (<see cref="MatchIntervention.SetLine"/>).</summary>
    public bool SetLine(LiveTeam team, int part, int line) => _session.Do(_ => MatchIntervention.SetLine(team, part, line));
}
