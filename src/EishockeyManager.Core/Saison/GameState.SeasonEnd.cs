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

    // Kennzeichen des Saisonendes je Manager (Managersatz +0xF3, DGROUP 0x974E) aus dem importierten Stand.
    // [ORIGINAL] Der Tageslauf 0x54C9F setzt das Byte am Tag nach dem 14. April auf 0 (Datei 0x553C8) und danach Bits je Ereignis der
    // Saisonwende: 0x40 (Datei 0x553ED, nach 0x34769, nicht im Modus „nur Fahne“), 0x08/0x10/0x20 (Datei 0x55C09, 0x55D12, 0x55DAD),
    // 0x04 (Datei 0x55F87: Liga-Stufe +0xEB < 2, keine Bits 0x28); der Bildschirm „Saisonende“ 0x26F20 liest es (Datei 0x26FBE).
    // Bits 0x01/0x02 schreibt keine dieser Stellen (FILE14, FILE93: 03). Stände der Folgesaison tragen das Byte der letzten Saisonwende
    // (FILE17, FILE23: 04). [APPROX] Das Remake setzt die Bits nicht selbst; der Import hält das Byte fest, der Export schreibt es, bis
    // das Original es zurücksetzt (Tag nach dem 14. April der Saison des Imports bzw. der folgenden).

    /// <summary>Byte +0xF3 je Manager (Index in <see cref="GameState.Managers"/>) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, int> _seasonEndFlagsResidue = [];

    /// <summary>Saison, in der <see cref="_seasonEndFlagsResidue"/> zuletzt gilt (bis zum Tag nach dem 14. April).</summary>
    private int _seasonEndFlagsSeason;

    /// <summary>Import: Byte +0xF3 des Managers <paramref name="m"/> festhalten.</summary>
    internal void KeepSeasonEndFlags(int m, int flags)
    {
        _seasonEndFlagsResidue[m] = flags;
        _seasonEndFlagsSeason = _game.Season;
    }

    /// <summary>Export: Byte +0xF3 des Managers <paramref name="m"/> (0 nach dem Zurücksetzen bzw. ohne Import).</summary>
    internal int SeasonEndFlags(int m) =>
        _game.Season == _seasonEndFlagsSeason && _game.CurrentDay <= SeasonCalendar.ClubSeasonEnd + 1 && _seasonEndFlagsResidue.TryGetValue(m, out var flags)
            ? flags
            : 0;
}
