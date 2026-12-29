namespace EishockeyManager.Core;

/// <summary>
/// Hot-Seat: Bereitschaftsphase vor jeder Tagesverarbeitung. Jeder aktive (nicht entlassene)
/// Manager ist je Tag genau einmal am Zug und bestätigt mit „und tschüß…“ (<see cref="Continue"/>).
/// Erst die Bestätigung des letzten noch offenen Managers spielt den Tag – genau einmal.
/// Infoleiste: Lampe rot = noch nicht bereit (am Zug bzw. noch dran), grün = bereit.
/// </summary>
/// <remarks>
/// [ORIGINAL] A057 (DOSBox-Aufnahme runde-22 Sitzung 1): Ein neuer Tag beginnt beim ersten Manager, danach in
/// Setup-Reihenfolge – zwei Manager, an drei Spieltagen Spieler1 → Spieler2; FILE76 im Zug von Spieler2 gesichert
/// (DGROUP 0xA70E = 1). [APPROX] Mit entlassenem ersten Manager (beginnt beim ersten aktiven) nicht aufgenommen.
/// </remarks>
public sealed partial class GameState
{
    internal readonly HashSet<Manager> _readyManagers = [];

    /// <summary>Hat der Manager für den aktuellen Tag schon „und tschüß…“ bestätigt?</summary>
    public bool IsReady(Manager manager) => _readyManagers.Contains(manager);

    /// <summary>Spielt das nächste <see cref="Continue"/> den Tag (alle anderen aktiven Manager sind bereit)?</summary>
    public bool IsLastTurnOfDay =>
        ActiveManagers.All(m => m == ActiveManager || _readyManagers.Contains(m));

    /// <summary>
    /// „und tschüß…“ des Managers am Zug. Im Hot-Seat gibt es zunächst nur den Zug an den nächsten aktiven Manager
    /// weiter (leere Liste, siehe <see cref="PassTurn"/>). Bestätigt der letzte offene Manager, spielt es den
    /// aktuellen Tag und alle folgenden Tage bis zum nächsten Spiel eines Managers, bis zum Ende der Vereinssaison
    /// oder bis zum Saisonende, und beginnt eine neue Bereitschaftsphase. Liefert, was die Oberfläche zeigen soll.
    /// </summary>
    internal IReadOnlyList<SeasonStep> Continue()
    {
        if (Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
            throw new InvalidOperationException("Die Saison ist zu Ende – zuerst StartNextSeason() aufrufen.");
        Seasons.CompleteSeasonStart(); // offene Verhandlungen am Saisonende enden vor dem ersten Tag wie „Abbruch“
        Finances.LapseOptions(); // Ende des Hauptmenüs 0x44E22 (Datei 0x45996–0x45A4F), vor dem Zug des nächsten Managers und vor den Spielen
        if (PassTurn() || PassNationalTurn()) // Zug des Bundestrainers im Modus 4:
            return [];

        List<SeasonStep> steps;
        try
        {
            steps = Seasons.RunDays();
        }
        finally
        {
            MatchModule.runningSteps = null; // MatchEngine.LiveDriver.cs
        }
        // [ORIGINAL] Nach dem Fenster „Saisonende“ folgt der Saisonwechsel ohne Hauptmenü: Der nächste Zug beginnt erst in der neuen
        // Saison (OpenSeasonTurns), dort zieht 0x44E3F.
        if (Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
            ResetTurns();
        else
            StartTurns();
        return steps;
    }

    /// <summary>
    /// Neue Bereitschaftsphase: niemand bereit, am Zug ist der erste aktive Manager – in der WM-Schleife nur der Bundestrainer.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Die Vereinsmanager haben ihr letztes Menü am 14. April (Schleife Datei 0x55399–0x553A0 nach dem Markierungstag). Danach springt
    /// die Tagesschleife an jedem WM-Tag von Datei 0x55731 direkt nach 0x55570: Dort ruft sie nur das Menü des Bundestrainers auf (Satz 5,
    /// Datei 0x5557F–0x555A3), die Managerschleife 0x54E3F liegt davor.
    /// </remarks>
    internal void StartTurns()
    {
        if (!ResetTurns())
            return;
        if (InWorldCupLoop(CurrentDay))
        {
            _readyManagers.UnionWith(ActiveManagers);
            if (PassNationalTurn())
                return;
            _readyManagers.Clear();
        }
        BeginManagerTurn();
    }

    /// <summary>Manager, die noch im Amt sind (<see cref="SeasonModule.ActiveManagers"/>).</summary>
    private IEnumerable<Manager> ActiveManagers => Seasons.ActiveManagers;

    /// <summary>Zug des Bundestrainers (<see cref="NationalModule.PassNationalTurn"/>).</summary>
    private bool PassNationalTurn() => National.PassNationalTurn();

    /// <summary>Niemand bereit, der erste aktive Manager ist dran, sein Zug beginnt aber noch nicht; false ohne aktiven Manager.</summary>
    private bool ResetTurns()
    {
        _readyManagers.Clear();
        for (var i = 0; i < Managers.Count; i++)
        {
            if (Managers[i].Dismissed)
                continue;
            CurrentManager = i;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Erster Zug der neuen Saison: Tageswechsel zu Tag 0, dann der Zuganfang des ersten Managers. [ORIGINAL] Mitschnitt FILE84 Tag 1:
    /// Nach dem Saisonwechsel folgen Tagesabschluss, Listenwechsel-Wurf 0x54E71 und der eine Zug 0x44E3F des ersten Menüs. Ein
    /// zweiter Aufruf in derselben Saison (Rückkehr aus den Verhandlungen) ändert nichts. Im Modus „nur Weltkugel“ springt der erste
    /// Tag ohne Menü zur WM (<see cref="NationalModule.SkipToWorldCup"/>); dort beginnt der Zug erst mit dem Halt am WM-Tag.
    /// </summary>
    internal void OpenSeasonTurns()
    {
        if (National.WorldOnly || Seasons.DayOpened)
            return;
        Seasons.OpenStartDay();
        BeginManagerTurn();
    }

    /// <summary>
    /// Bestätigung des Managers am Zug. Liefert true, wenn der Zug nur weitergegeben wurde (Tag noch nicht spielen),
    /// false, wenn alle aktiven Manager bereit sind und der Tag gespielt werden soll.
    /// </summary>
    private bool PassTurn()
    {
        if (IsLastTurnOfDay)
            return false;
        _readyManagers.Add(ActiveManager);
        for (var step = 1; step <= Managers.Count; step++)
        {
            var next = (CurrentManager + step) % Managers.Count;
            if (!Managers[next].Dismissed && !_readyManagers.Contains(Managers[next]))
            {
                // Wurf des Listenwechsels von Manager i nach dem Menü von Manager i − 1 (Datei 0x54E3F–0x54EF4)
                if (next > CurrentManager)
                    RollListChangesThrough(CurrentManager, next);
                CurrentManager = next;
                BeginManagerTurn();
                return true;
            }
        }
        return false; // nicht erreichbar: IsLastTurnOfDay war false, also gibt es einen offenen Manager
    }

    /// <summary>
    /// [ORIGINAL] Beginn des Managerzugs Datei 0x44E22: Aufruf Datei 0x450C6 der Neuaufstellung 0x426BC (Stub 0x108:0x4D)
    /// für den Manager am Zug – nur mit der Einstellung „automatisch aufstellen“ (<see cref="Club.ApplyAutoLineup"/>). Der Aufbau des Menüs stellt bei jeder Rückkehr erneut auf
    /// (<see cref="OnMainMenu"/>). [ORIGINAL] Funktionsanfang 0x44E3F: Faktor der Gehaltsforderung je Managerzug
    /// (<see cref="DrawContractTurnFactor"/>).
    /// </summary>
    /// <param name="autoLineup">false: Aufstellung des gesicherten Stands behalten (Import ohne Laden, OriginalImport.cs).</param>
    private void BeginManagerTurn(bool autoLineup = true)
    {
        using var scope = Draws.Scope(DrawScopes.MainMenu);
        DrawContractTurnFactor();
        if (autoLineup)
            Clubs[ActiveManager.ClubIndex].ApplyAutoLineup();
        National.BeginNationalCoachTurn(); // A009 (L8): „nur Weltkugel“ – der Zug von Manager 0 ist der des Bundestrainers
    }
}
