namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche am Kader des Managers am Zug: Aufstellung, Taktik, Training, Verträge
/// (<see cref="GameActions.Squads"/>). Jede Methode ist genau eine Aktion der Session (<see cref="GameSession.Do{T}"/>); Spieler löst sie
/// über die ID im laufenden Spielstand neu auf (<see cref="TransferReferences.Current"/>). Die Felder der Taktik gelten mit
/// <c>national</c> für das Nationalteam des Bundestrainers, sonst für den eigenen Verein.
/// </summary>
public readonly struct SquadActions
{
    private readonly GameSession _session;

    internal SquadActions(GameSession session) => _session = session;

    private static Club OwnClub(GameState game) => game.Clubs[game.ActiveManager.ClubIndex];

    private static Tactics TacticsOf(GameState game, bool national) =>
        national ? game.National.NationalCoach!.Tactics : OwnClub(game).Tactics;

    /// <summary>Neuaufstellung mit der Einstellung „automatisch aufstellen“ (<see cref="Club.ApplyAutoLineup"/>).</summary>
    public void ApplyAutoLineup() => _session.Do(game => OwnClub(game).ApplyAutoLineup());

    /// <summary>„Automatisch aufstellen“ ausschalten, ohne die Aufstellung zu ändern (<see cref="Club.AutoLineupEnabled"/>).</summary>
    public void SwitchOffAutoLineup() => _session.Do(game => OwnClub(game).SetAutoLineupEnabled(false));

    /// <summary>„Automatisch aufstellen“ im Taktikbildschirm schalten (<see cref="Club.SetAutoLineup"/>).</summary>
    public void SetAutoLineup(bool on) => _session.Do(game => OwnClub(game).SetAutoLineup(on));

    /// <summary>Alle Plätze leeren (<see cref="Club.ClearLineup"/>).</summary>
    public void ClearLineup() => _session.Do(game => OwnClub(game).ClearLineup());

    /// <summary>Platz leeren (<see cref="Club.ClearLineupSlot"/>).</summary>
    public void ClearLineupSlot(LineupSlot slot, LineupGrid grid) => _session.Do(game => OwnClub(game).ClearLineupSlot(slot, grid));

    /// <summary>Platz im Spiel leeren (<see cref="Club.ClearLineupSlotInMatch"/>).</summary>
    public void ClearLineupSlotInMatch(LineupSlot slot, LineupGrid grid) =>
        _session.Do(game => OwnClub(game).ClearLineupSlotInMatch(slot, grid));

    /// <summary>Klick auf einen Spieler der Kaderliste (<see cref="Club.ClickPlayer"/>); liefert auch die gewählte Reihe danach.</summary>
    public (LineupResult Result, int? Line) ClickPlayer(Player player, int? line, bool right, LineupGrid grid) => _session.Do(game =>
    {
        var selected = line;
        var result = OwnClub(game).ClickPlayer(game.Current(player), ref selected, right, grid);
        return (result, selected);
    });

    /// <summary>Wie <see cref="ClickPlayer"/> im Spiel (<see cref="Club.ClickPlayerInMatch"/>).</summary>
    public (LineupResult Result, int? Line) ClickPlayerInMatch(Player player, int? line, bool right, LineupGrid grid) => _session.Do(game =>
    {
        var selected = line;
        var result = OwnClub(game).ClickPlayerInMatch(game.Current(player), ref selected, right, grid);
        return (result, selected);
    });

    /// <summary>Aufstellung verlassen (<see cref="GameState.OnLineupLeft"/>).</summary>
    public void LeaveLineup() => _session.Do(game => game.OnLineupLeft(OwnClub(game)));

    /// <summary>
    /// Taktikbildschirm verlassen (<see cref="SquadModule.OnTacticsLeft"/>), danach die Neuaufstellung (<see cref="Club.CloseTactics"/>), wenn
    /// „automatisch aufstellen“ dort geschaltet wurde: <paramref name="autoAtOpen"/> ist der Stand davor, sonst null. Beides gilt ganz
    /// oder gar nicht.
    /// </summary>
    public void LeaveTactics(bool? autoAtOpen) => _session.Do(game =>
    {
        game.Squads.OnTacticsLeft(OwnClub(game));
        if (autoAtOpen is { } was)
            OwnClub(game).CloseTactics(was);
    });

    /// <summary>Wie <see cref="LeaveTactics"/> im Spiel: Vereinsfeld 0x26 schreibt erst das Spielende.</summary>
    public void LeaveTacticsInMatch(bool? autoAtOpen) => _session.Do(game =>
    {
        if (autoAtOpen is { } was)
            OwnClub(game).CloseTactics(was);
    });

    /// <summary>Block im Taktikbildschirm wählen (<see cref="GameState.SetTacticsBlock"/>).</summary>
    public void SetTacticsBlock(bool national, int block) => _session.Do(game => game.SetTacticsBlock(national, block));

    /// <summary>Linienwechsel (<see cref="Tactics.LineChange"/>).</summary>
    public void SetLineChange(bool national, LineChangeMode mode) => _session.Do(game => TacticsOf(game, national).LineChange = mode);

    /// <summary>Modus des Einsatzes (<see cref="Tactics.EffortMode"/>).</summary>
    public void SetEffortMode(bool national, TacticMode mode) => _session.Do(game => TacticsOf(game, national).EffortMode = mode);

    /// <summary>Modus des Angriffs (<see cref="Tactics.AttackMode"/>).</summary>
    public void SetAttackMode(bool national, TacticMode mode) => _session.Do(game => TacticsOf(game, national).AttackMode = mode);

    /// <summary>Minuten einer Reihe um <paramref name="step"/> ändern, nur mit Minuten-Vorgabe (<see cref="Tactics.SetMinutes"/>).</summary>
    public void StepMinutes(bool national, int line, bool forwards, int step) => _session.Do(game =>
    {
        var tactics = TacticsOf(game, national);
        if (tactics.MinutesActive)
            tactics.SetMinutes(line, forwards, tactics.Minutes(line, forwards) + step);
    });

    /// <summary>Einsatz eines Blocks um <paramref name="step"/> ändern, wenn der Modus es erlaubt (<see cref="Tactics.SetEffort"/>).</summary>
    public void StepEffort(bool national, int block, ScoreSituation situation, int step) => _session.Do(game =>
    {
        var tactics = TacticsOf(game, national);
        if (Tactics.Editable(tactics.EffortMode))
            tactics.SetEffort(block, situation, tactics.Effort(block, situation) + step);
    });

    /// <summary>Angriff eines Blocks um <paramref name="step"/> ändern, wenn der Modus es erlaubt (<see cref="Tactics.SetAttack"/>).</summary>
    public void StepAttack(bool national, int block, ScoreSituation situation, int step) => _session.Do(game =>
    {
        var tactics = TacticsOf(game, national);
        if (Tactics.Editable(tactics.AttackMode))
            tactics.SetAttack(block, situation, tactics.Attack(block, situation) + step);
    });

    /// <summary>Einheit des Trainingsplans setzen (<see cref="Manager.Training"/>).</summary>
    public void SetTraining(int day, int unit, TrainingKind kind) => _session.Do(game => game.ActiveManager.Training[day, unit] = kind);

    /// <summary>Vertrag im Bildschirm „Verträge“ verhandeln (<see cref="Contracts.Negotiate"/>).</summary>
    public NegotiationResult NegotiateContract(Player player, int years, int salary, bool insured, bool demandFilled) => _session.Do(game =>
        Contracts.Negotiate(game, game.ActiveManager, game.Current(player), years, salary, insured, demandFilled));
}
