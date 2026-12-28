namespace EishockeyManager.Core;

/// <summary>
/// Managerwechsel am Saisonende als Ereignis im Spielkern (AGENTS.md §4): Bildschirme setzen
/// <see cref="GameState.CurrentManager"/> nicht beim Öffnen oder Zeichnen, sondern lösen diese Methoden aus ihrer Eingabe aus.
/// </summary>
/// <remarks>
/// [ORIGINAL] Das Saisonende läuft im Original je Manager in einer Schleife (em.exe Datei 0x26FB0–0x279FA Prämien/Altern,
/// ab 0x27B64 die Verhandlungen); das Fenster „Ereignisse“ folgt Datei 0x5645D → 0x26F20.
/// [ORIGINAL] Zeiger auf den Manager am Zug (DGROUP 0xA70E, Kopie 0xA70D) im Fenster „Saisonende“ Datei 0x26F20:
/// Schleife 1 (Seiten mit Prämien und Ereignissen) setzt beide am Anfang jeder Runde auf den Manager i (Datei 0x26FB0–0x26FB3),
/// also bevor dessen Seite erscheint; Zählung ab 0 bis [0x386] (Datei 0x279ED–0x279FA), im Modus „nur Weltkugel“
/// ([0xD0B9] = 1) ab [0x386], also gar nicht (Datei 0x26F2F–0x26FAA). Kurzzeitige Umstellungen auf den Besitzer eines Spielers
/// (Datei 0x2756B) setzt dieselbe Runde zurück (Datei 0x27636, 0x279DA–0x279DD). Die Verhandlungen setzen beide wieder je
/// Manager (Datei 0x27B64–0x27B76); übersprungen wird ohne Anzeige, wer keinen belegten Kaderplatz hat (0x4BE17 = 0,
/// Datei 0x27BC6) oder keinen auslaufenden Vertrag (Merker [bp−0x18] aus der Platzschleife Datei 0x27B96–0x27BB6, geprüft
/// Datei 0x27BCF–0x27BD8). Nach dem Fenster setzt der Saisonwechsel beide auf 0 (Datei 0x564E1–0x564F2), die Zugfolge beginnt vorn.
/// Das Remake stellt <see cref="GameState.CurrentManager"/> an denselben Stellen um: Seite i (<see cref="ShowSeasonEndManager"/>),
/// nächste Verhandlung (<see cref="SwitchToRenewalManager"/>; Manager ohne Verhandlung zeigt auch das Original nicht),
/// danach der erste Manager (<see cref="ReturnToFirstActiveManager"/>).
/// [APPROX] Entlassene Manager: Das Original zählt alle [0x386] Manager; das Remake führt Entlassene (Entlassung selbst ist
/// umgesetzt, SeasonFlow.Zwangsabstieg.cs) ohne Seite und beginnt beim ersten nicht entlassenen.
/// </remarks>
public sealed partial class SeasonModule
{
    /// <summary>
    /// Fenster „Saisonende“ zeigt das Ergebnis des Managers <paramref name="index"/> der letzten Saison (begrenzt auf den
    /// letzten): dieser Manager ist am Zug.
    /// </summary>
    internal void ShowSeasonEndManager(int index)
    {
        var managers = History[^1].Managers;
        if (managers.Count > 0)
            _game.CurrentManager = managers[Math.Clamp(index, 0, managers.Count - 1)].Manager;
    }

    /// <summary>Verhandlung am Saisonende: der Manager mit dem Index <paramref name="managerIndex"/> ist am Zug.</summary>
    internal void SwitchToRenewalManager(int managerIndex) => _game.CurrentManager = managerIndex;

    /// <summary>Nach dem Saisonende: wieder der erste aktive Manager am Zug.</summary>
    internal void ReturnToFirstActiveManager()
    {
        _game.CurrentManager = _game.Managers.ToList().IndexOf(ActiveManagers.First());
        CompleteSeasonStart(); // Rest des Saisonwechsels nach den Verhandlungen
    }

    /// <summary>
    /// 13. April: Kennzeichen zurücksetzen, Bit 0x40 für die ersten fünf der 1. Liga (<see cref="Manager.SeasonEndFlags"/>); nicht im Modus
    /// „nur Weltkugel“.
    /// </summary>
    private void ResetSeasonEndFlags(SeasonRecord record)
    {
        var mode = _game.National.Mode;
        if (mode == GameMode.WorldOnly)
            return;
        var topFiveCounts = mode != GameMode.ClubOnly;
        foreach (var manager in _game.Managers)
            manager.SetSeasonEndFlags(topFiveCounts && record.IsTopFive(manager.ClubIndex) ? 0x40 : 0);
    }
}

/// <summary>Kennzeichen des Saisonendes (Managersatz +0xF3, DGROUP 0x974E + 0x1AF · Manager).</summary>
/// <remarks>
/// [ORIGINAL] Der Tageslauf 0x54C9F löscht das Byte nach dem 13. April (Datei 0x553C8) und setzt danach Bits je Ereignis: 0x40 unter den ersten
/// fünf der 1. Liga (Datei 0x553ED, nicht im Modus „nur Fahne“), am 29. April 0x08 Meister, 0x10 Pokalsieger (Datei 0x55C09, 0x55D12),
/// 0x04 Zwangsabstieg (Datei 0x55F87), im Austausch über Vereinsfeld +0x16 0x02 beim Absteiger (Datei 0x562C1) und 0x01 beim Aufsteiger (Datei
/// 0x56334), beide nicht mit 0x04 und beide beim Verein, der in der Oberliga bleibt (FILE14, FILE93: 03). 0x20 Europapokalsieger (Datei
/// 0x55DAD, wenn der Verein in dieser Saison im Europapokal gespielt hat: Stufe +0xE7 weder 0 noch 30). Das Byte steht bis zum nächsten 13.
/// April (FILE17, FILE23, FILE84 → TAG01: 04). Gelesen wird es im Fenster „Saisonende“ (Datei 0x26FBE), das im Remake dieselben Ereignisse aus dem
/// Rückblick zeigt.
/// [ORIGINAL] Der Modus „nur Weltkugel“ springt am Löschen und am Bit 0x40 vorbei (Datei 0x54CEE–0x54D38 → 0x553FF). [APPROX] Dort fehlen
/// 0x08/0x10 der stehenden Titelträger.
/// </remarks>
public sealed partial class Manager
{
    /// <summary>Byte +0xF3 (siehe Klasse), 0 vor dem ersten Saisonende.</summary>
    public int SeasonEndFlags { get; private set; }

    internal void SetSeasonEndFlags(int flags) => SeasonEndFlags = flags;

    /// <summary>Setzt die Bits der Ereignisse des 29. April dazu.</summary>
    internal void AddSeasonEndFlags(IEnumerable<SeasonEvent> events)
    {
        foreach (var e in events)
            SeasonEndFlags |= e switch
            {
                SeasonEvent.Promotion => 0x01,
                SeasonEvent.Relegation => 0x02,
                SeasonEvent.ForcedRelegation => 0x04,
                SeasonEvent.GermanChampion => 0x08,
                SeasonEvent.CupWinner => 0x10,
                SeasonEvent.EuropeanCupWinner => 0x20,
                _ => 0,
            };
    }
}
