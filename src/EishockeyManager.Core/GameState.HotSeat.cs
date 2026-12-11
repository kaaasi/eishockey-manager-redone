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
    private readonly HashSet<Manager> _readyManagers = [];

    /// <summary>Hat der Manager für den aktuellen Tag schon „und tschüß…“ bestätigt?</summary>
    public bool IsReady(Manager manager) => _readyManagers.Contains(manager);

    /// <summary>Spielt das nächste <see cref="Continue"/> den Tag (alle anderen aktiven Manager sind bereit)?</summary>
    public bool IsLastTurnOfDay =>
        ActiveManagers.All(m => m == ActiveManager || _readyManagers.Contains(m));

    /// <summary>Neue Bereitschaftsphase: niemand bereit, am Zug ist der erste aktive Manager.</summary>
    public void StartTurns()
    {
        _readyManagers.Clear();
        for (var i = 0; i < Managers.Count; i++)
        {
            if (Managers[i].Dismissed)
                continue;
            CurrentManager = i;
            BeginManagerTurn();
            return;
        }
    }

    /// <summary>
    /// Zugstand eines geladenen Original-Spielstands: Ein Tag beginnt beim ersten aktiven Manager und folgt der Setup-Reihenfolge
    /// (A057), also haben alle aktiven Manager vor dem Manager am Zug (DGROUP 0xA70E) schon abgegeben. [ORIGINAL] FILE85 (Manager 1
    /// am Zug): ein Klick auf das Vereinslogo spielt den Tag, Manager 0 kommt erst am nächsten Tag (docs/analyse/dosbox-pixel.md, „Ablauf“).
    /// </summary>
    internal void MarkEarlierManagersReady(int current)
    {
        _readyManagers.Clear();
        for (var i = 0; i < current; i++)
            if (!Managers[i].Dismissed)
                _readyManagers.Add(Managers[i]);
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
    private void BeginManagerTurn()
    {
        DrawContractTurnFactor();
        Clubs[ActiveManager.ClubIndex].ApplyAutoLineup();
        BeginNationalCoachTurn(); // A009 (L8): „nur Weltkugel“ – der Zug von Manager 0 ist der des Bundestrainers
    }
}
