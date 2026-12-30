namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche an den Spieloptionen und an der Markierung zum Zusehen (<see cref="GameActions.Options"/>). Jede
/// Methode ist genau eine Aktion der Session (<see cref="GameSession.Do{T}"/>).
/// </summary>
public readonly struct OptionActions
{
    private readonly GameSession _session;

    internal OptionActions(GameSession session) => _session = session;

    /// <summary>Spielgeschwindigkeit setzen (<see cref="GameOptions.SetMatchSpeed"/>).</summary>
    public void SetMatchSpeed(int speed) => _session.Do(game => game.Options.SetMatchSpeed(speed));

    /// <summary>Feld der Meldungsmatrix umschalten (<see cref="GameOptions.Reports"/>).</summary>
    public void ToggleReport(int index) => _session.Do(game => game.Options.WritableReports[index] ^= true);

    /// <summary>Nächste Darstellung der Torszenen (<see cref="GameOptions.NextLiveMode"/>); liefert die neue.</summary>
    public int NextLiveMode(bool permanentRinkBlocked) => _session.Do(game =>
    {
        game.Options.NextLiveMode(permanentRinkBlocked);
        return game.Options.LiveMode;
    });

    /// <summary>Schalter „DEB-Pokal“ (<see cref="GameOptions.ShowDebCup"/>).</summary>
    public void ToggleDebCup() => _session.Do(game => game.Options.ShowDebCup = !game.Options.ShowDebCup);

    /// <summary>Schalter „Europapokal“ (<see cref="GameOptions.ShowEuropeanCup"/>).</summary>
    public void ToggleEuropeanCup() => _session.Do(game => game.Options.ShowEuropeanCup = !game.Options.ShowEuropeanCup);

    /// <summary>Schalter „WM-Spiele“ samt Markierung Deutschlands (<see cref="GameState.ToggleWorldCupOption"/>).</summary>
    public void ToggleWorldCup() => _session.Do(game => game.ToggleWorldCupOption());

    /// <summary>Schalter „Ganzer Tag“ (<see cref="GameOptions.ManagerDayMinuteLoop"/>).</summary>
    public void ToggleManagerDayMinuteLoop() =>
        _session.Do(game => game.Options.ManagerDayMinuteLoop = !game.Options.ManagerDayMinuteLoop);

    /// <summary>Schalter „Scrolling“ des Managers am Zug (<see cref="Manager.Scrolling"/>).</summary>
    public void ToggleScrolling() => _session.Do(game => game.ActiveManager.ToggleScrolling());

    /// <summary>Markierung zum Zusehen eines Vereins oder Nationalteams umschalten (<see cref="GameState.ToggleWatch"/>).</summary>
    public void ToggleWatch(int club) => _session.Do(game => game.ToggleWatch(game.Clubs[club]));
}
