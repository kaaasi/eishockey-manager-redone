namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche am Nationalteam des Bundestrainers (<see cref="GameActions.National"/>). Jede Methode ist genau eine
/// Aktion der Session (<see cref="GameSession.Do{T}"/>). Die Felder der Taktik stehen in <see cref="SquadActions"/>.
/// </summary>
public readonly struct NationalActions
{
    private readonly GameSession _session;

    internal NationalActions(GameSession session) => _session = session;

    /// <summary>„Automatisch aufstellen“ im Taktikbildschirm schalten (<see cref="NationalCoach.SetAutoLineup"/>).</summary>
    public void SetAutoLineup(bool on) => _session.Do(game => game.National.NationalCoach!.SetAutoLineup(on));

    /// <summary>
    /// Taktikbildschirm verlassen (<see cref="SquadModule.OnNationalTacticsLeft"/>), danach die Neuaufstellung
    /// (<see cref="NationalCoach.CloseTactics"/>), wenn „automatisch aufstellen“ dort geschaltet wurde: <paramref name="autoAtOpen"/> ist der
    /// Stand davor, sonst null. Beides gilt ganz oder gar nicht.
    /// </summary>
    public void LeaveTactics(bool? autoAtOpen) => _session.Do(game =>
    {
        game.Squads.OnNationalTacticsLeft(); // [ORIGINAL] B31: 0x48E62 auch beim Bundestrainer
        if (autoAtOpen is { } was)
            game.National.NationalCoach!.CloseTactics(was);
    });
}
