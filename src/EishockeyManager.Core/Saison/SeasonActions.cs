namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche an Saisonende, Saisonwechsel und Managern (<see cref="GameActions.Seasons"/>). Jede Methode ist
/// genau eine Aktion der Session (<see cref="GameSession.Do{T}"/>).
/// </summary>
public readonly struct SeasonActions
{
    private readonly GameSession _session;

    internal SeasonActions(GameSession session) => _session = session;

    /// <summary>Seite eines Managers im Fenster „Saisonende“ (<see cref="SeasonModule.ShowSeasonEndManager"/>).</summary>
    public void ShowSeasonEndManager(int index) => _session.Do(game => game.Seasons.ShowSeasonEndManager(index));

    /// <summary>Saisonwechsel bis zu den Verhandlungen (<see cref="SeasonModule.StartNextSeasonWithRenewals"/>).</summary>
    public void StartNextSeasonWithRenewals() => _session.Do(game => game.Seasons.StartNextSeasonWithRenewals());

    /// <summary>Manager der nächsten Verhandlung am Zug (<see cref="SeasonModule.SwitchToRenewalManager"/>).</summary>
    public void SwitchToRenewalManager(int manager) => _session.Do(game => game.Seasons.SwitchToRenewalManager(manager));

    /// <summary>Rest des Saisonwechsels nach den Verhandlungen (<see cref="SeasonModule.ReturnToFirstActiveManager"/>).</summary>
    public void ReturnToFirstActiveManager() => _session.Do(game => game.Seasons.ReturnToFirstActiveManager());

    /// <summary>
    /// Manager hinzufügen (<see cref="SeasonModule.AddManagers"/>), alle Zeilen zusammen: Der Kern prüft alle vor der ersten Änderung. Lehnt
    /// er ab, bleibt der Klick wie im Original ohne Wirkung (false). Die Ablehnung wird in der Aktion gefangen: Der Stand ist unverändert,
    /// ein Rücksprung der Session (neues Objekt, leere Nebenkanäle) wäre eine Änderung gegenüber dem direkten Aufruf.
    /// </summary>
    public bool TryAddManagers(IReadOnlyList<ManagerSetup> setups) => _session.Do(game =>
    {
        try
        {
            game.Seasons.AddManagers(setups);
            return true;
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            return false;
        }
    });
}
