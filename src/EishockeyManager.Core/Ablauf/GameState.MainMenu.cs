namespace EishockeyManager.Core;

/// <summary>
/// Spielstand: Kennzeichen „neue Nachricht“ je Manager.
/// </summary>
public sealed partial class Manager
{
    /// <summary>
    /// [ORIGINAL] Kennzeichen „neue Nachricht“ DGROUP 0x5A50 + Manager: gesetzt beim Ablegen jeder Nachricht (Datei 0x4B5E6),
    /// gelöscht beim Aufbau des Hauptmenüs, das dann die Nachrichtenleiste zeigt (Datei 0x4527C–0x45291).
    /// </summary>
    private bool _newMessage;

    /// <summary>Liegt eine neue Nachricht vor, die das nächste Hauptmenü mit der Nachrichtenleiste meldet?</summary>
    public bool HasNewMessage => _newMessage;

    internal void MarkNewMessage() => _newMessage = true;

    internal bool TakeNewMessage()
    {
        var had = _newMessage;
        _newMessage = false;
        return had;
    }

    /// <summary>Kennzeichen „neue Nachricht“ aus dem Import (DGROUP 0x5A50 + Manager).</summary>
    internal void SetNewMessage(bool value) => _newMessage = value;
}

/// <summary>
/// Spielstand – was das Hauptmenü des Originals beim Aufbau am Spielzustand ändert
/// (Hauptmenü Datei 0x44E22, Prüfung <c>docs/archiv/analyse/re-runde-12.md</c> E4). Es geschieht als Ereignis im Spielkern:
/// Der Zug beginnt in <see cref="BeginManagerTurn"/> (Funktionsanfang 0x44E22), jeder Aufbau des Menüs meldet sich über
/// <see cref="OnMainMenu"/> (Datei 0x44FBD); der Bildschirm zeichnet nur.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// [ORIGINAL] Am Funktionsanfang des Hauptmenüs (Datei 0x44E22; Zufallsaufruf 0x44E3F, Schreiben 0x44E46), einmal je
    /// Managerzug: DGROUP 0xE1A4 = random(0x55, 0x73).
    /// Nach dem Laden (Einstieg Datei 0x44E6D) wird nicht neu gezogen. (A533): Der Wurf kommt aus dem
    /// gemeinsamen Strom <see cref="OriginalRandom"/> (0x0C037 über 0x38:0x847), nur am Zuganfang (<see cref="BeginManagerTurn"/>,
    /// <see cref="BeginFirstTurn"/>) – nie beim Aufbau oder Zeichnen des Menüs (<see cref="OnMainMenu"/> zieht nichts).
    /// </summary>
    internal void DrawContractTurnFactor() => Transfers._contractTurnFactor = ContractRules.TurnFactor(OriginalRandom);

    /// <summary>
    /// Erster Managerzug eines neuen Spiels. [ORIGINAL] Der erste Menüaufbau beginnt am Funktionsanfang 0x44E22 und zieht
    /// (Aufruf 0x38:0x847 bei 0x44E3F) den Faktor der Gehaltsforderung wie jeder Zug; <see cref="BeginManagerTurn"/> läuft sonst nur aus
    /// <see cref="StartTurns"/> und <see cref="PassTurn"/>, der erste Tag eines neuen Spiels nutzte dann den abgeleiteten Ersatzwert.
    /// Zieht nur diesen einen Wurf aus <see cref="OriginalRandom"/> (keine Aufstellung: die macht der erste Aufbau des Menüs).
    /// </summary>
    internal void BeginFirstTurn()
    {
        Seasons.OpenStartDay(); // Tageswechsel zu Tag 0 vor dem ersten Menü (Datei 0x54D5C → 0x55204)
        DrawContractTurnFactor();
    }

    /// <summary>
    /// Das Hauptmenü wird für <paramref name="manager"/> aufgebaut (erster Aufbau eines Zugs, Rückkehr aus einem Unterbildschirm,
    /// Laden). [ORIGINAL] Datei 0x44FBD ff.: Neuaufstellung 0x426BC mit „automatisch aufstellen“ (Datei 0x450C6, bei jedem Aufbau,
    /// nicht nur am Zuganfang) und Kennzeichen „neue Nachricht“ (Datei 0x4527C–0x45291): ist es gesetzt, wird es gelöscht und die
    /// Leiste gezeigt. Liefert, ob die Nachrichtenleiste erscheint. Genau einmal je Aufbau aufrufen; Zeichnen ändert nichts.
    /// [ORIGINAL] Im Zug des Bundestrainers (DGROUP 0xA70E = 5) entfällt beides (Datei 0x45270–0x45277): Das Kennzeichen des Vereinsmanagers
    /// bleibt für dessen nächstes Menü stehen.
    /// </summary>
    /// <param name="manager">Manager am Zug.</param>
    /// <param name="isReturn">
    /// Rückkehr ins Menü desselben Zugs (Datei 0x45961/0x4596C → 0x44FBD) statt erster Aufbau. Beide Wege laufen ab 0x44FBD gleich;
    /// der Faktor des Zugs (Datei 0x44E3F/0x44E46) ist schon in <see cref="BeginManagerTurn"/> gezogen. Im Zug des Bundestrainers
    /// beginnt ein Aufbau ohne Rücksprung (Laden) den Zug neu (A009, <see cref="NationalModule.OnNationalCoachMenu"/>).
    /// </param>
    internal bool OnMainMenu(Manager manager, bool isReturn)
    {
        if (!Managers.Contains(manager))
            throw new ArgumentException("Manager gehört nicht zu diesem Spiel.", nameof(manager));
        Clubs[manager.ClubIndex].ApplyAutoLineup();
        // A009: Neuaufstellung von Satz 5 im Zug des Bundestrainers
        return !National.OnNationalCoachMenu(isReturn) && manager.TakeNewMessage();
    }
}
