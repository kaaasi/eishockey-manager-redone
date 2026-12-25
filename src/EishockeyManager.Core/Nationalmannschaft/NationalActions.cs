namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche am Nationalteam des Bundestrainers (<see cref="GameActions.National"/>). Jede Methode ist genau eine
/// Aktion der Session (<see cref="GameSession.Do{T}"/>); Spieler löst sie über die ID im laufenden Spielstand neu auf. Die Felder der
/// Taktik stehen in <see cref="SquadActions"/>.
/// </summary>
public readonly struct NationalActions
{
    private readonly GameSession _session;

    internal NationalActions(GameSession session) => _session = session;

    /// <summary>Spieler des WM-Kaders; er hat eine eigene ID (<see cref="NationalSquadMember.Source"/> ist der Spieler im Verein).</summary>
    private static Player Member(GameState game, Player player) =>
        game.National.NationalCoach!.Rows.FirstOrDefault(p => p.Id == player.Id) ?? player;

    /// <summary>„auto“ in „Spieler in WM-Kader“ (<see cref="NationalModule.AutoNominate"/>).</summary>
    public void AutoNominate() => _session.Do(game => game.National.AutoNominate());

    /// <summary>Spieler der Kandidatenliste aufnehmen oder entlassen (<see cref="NationalModule.ToggleNomination"/>).</summary>
    public void ToggleNomination(Player player) => _session.Do(game => game.National.ToggleNomination(
        game.National.NationalSquadList().FirstOrDefault(m => m.Player.Id == player.Id)?.Player ?? player));

    /// <summary>Alle Plätze leeren (<see cref="NationalCoach.ClearFormation"/>).</summary>
    public void ClearFormation() => _session.Do(game => game.National.NationalCoach!.ClearFormation());

    /// <summary>Platz leeren (<see cref="NationalCoach.ClearSlot"/>).</summary>
    public void ClearSlot(LineupSlot slot) => _session.Do(game => game.National.NationalCoach!.ClearSlot(slot));

    /// <summary>Platz im Spiel leeren (<see cref="NationalCoach.ClearSlotInMatch"/>).</summary>
    public void ClearSlotInMatch(LineupSlot slot) => _session.Do(game => game.National.NationalCoach!.ClearSlotInMatch(slot));

    /// <summary>Klick auf einen Spieler der Kaderliste (<see cref="NationalCoach.ClickPlayer"/>); liefert auch die gewählte Reihe danach.</summary>
    public (LineupResult Result, int? Line) ClickPlayer(Player player, int? line, bool right) => _session.Do(game =>
    {
        var selected = line;
        var result = game.National.NationalCoach!.ClickPlayer(Member(game, player), ref selected, right);
        return (result, selected);
    });

    /// <summary>
    /// Wie <see cref="ClickPlayer"/> im Spiel (<see cref="NationalCoach.ClickPlayerInMatch"/>); <paramref name="nationClub"/> ist das Land aus
    /// der laufenden Paarung und lebt nur in der Rechnung des Tags, deshalb ohne Auflösung.
    /// </summary>
    public (LineupResult Result, int? Line) ClickPlayerInMatch(Player player, int? line, bool right, Club? nationClub) =>
        _session.Do(game =>
        {
            var selected = line;
            var result = game.National.NationalCoach!.ClickPlayerInMatch(Member(game, player), ref selected, right, nationClub);
            return (result, selected);
        });

    /// <summary>„Automatisch aufstellen“ ausschalten, ohne die Aufstellung zu ändern (<see cref="NationalCoach.SwitchOffAutoLineup"/>).</summary>
    public void SwitchOffAutoLineup() => _session.Do(game => game.National.NationalCoach!.SwitchOffAutoLineup());

    /// <summary>Aufstellung verlassen (<see cref="NationalModule.OnNationalLineupLeft"/>).</summary>
    public void LeaveLineup() => _session.Do(game => game.National.OnNationalLineupLeft());

    /// <summary>Freundschaftsspiel austragen (<see cref="NationalModule.PlayFriendly"/>).</summary>
    public FriendlyResult PlayFriendly(int opponent, bool home) => _session.Do(game => game.National.PlayFriendly(opponent, home));

    /// <summary>Ernennung nach dem Laden im Modus „nur Weltkugel“ (<see cref="NationalModule.ReappointNationalCoachAfterLoad"/>).</summary>
    public void ReappointCoachAfterLoad() => _session.Do(game => game.National.ReappointNationalCoachAfterLoad());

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
