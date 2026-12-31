namespace EishockeyManager.Core;

/// <summary>
/// Vereinsfelder vom Ende des letzten Spiels, die bis zur nächsten Spielvorbereitung im Vereinssatz stehen bleiben.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] 0x2C Bits 0–2 Linienwechsel-Modus: im Spiel 0x80CB (Datei 0x8272/0x8305) und Reihenwechsel 0x8EF2 (Datei
///   0x8F7F); die Spielvorbereitung 0x84D7(0) löscht sie zu Beginn des Spieltags nur bei Computervereinen (Datei 0x8507–0x8521). Ein
///   Verein mit Manager behält sie, solange kein Spiel sie schreibt („Voll manuell“, Datei 0x8F54).</item>
/// <item>[ORIGINAL] 0x2C Bit 7 Favorit: 0x8365 setzt es, wenn die doppelte eigene Stärke nicht kleiner als die gegnerische ist
///   (Datei 0x83D6–0x83EC).</item>
/// <item>[ORIGINAL] 0x2F/0x31 Minuten der Reihe auf dem Eis je Teil (Gegenstück zu den Reihen 0x2E/0x30): Reihenwechsel 0x87F7
///   (Datei 0x8924, 0x8C3C), 0 bei 0x84D7(0) (Datei 0x853F) und beim Wechsel (Datei 0x91CF).</item>
/// <item>[ORIGINAL] 0x32 Feldspieler auf dem Eis und 0x33 Strafbank (zwei Uhren, Bits 0–2 und 4–6 mit Marken): 0x8365 setzt 5 und
///   0 (Datei 0x84C2/0x84CC), das Spiel ändert sie (Strafen 0x35540–0x35963, Torhüter heraus 0x80CB, Neuzählung 0x38A36).</item>
/// </list>
/// Beleg: Verlauf FILE52 TAG01–08 (nach jedem Spieltag 0x32 = 5 bei fast allen Vereinen, 4 mit Strafbank 0x33 = 1 bzw. 2, Favoriten
/// mit Bit 7, Minuten nur in Managerpaarungen); beim Spielstart alle 0 (FILE01, FILE02). Keines der Felder wirkt auf das nächste
/// Spiel, die Vorbereitung schreibt sie neu; das Remake führt sie für Import und Export.
/// Zu Beginn jedes Spieltags setzt 0x84D7(0) die Felder aller Vereine zurück, auch derer ohne Spiel
/// (<see cref="BeginMatchDay"/>; Beleg FILE84 → TAG01: +0x2C 3 → 0 bei einem Verein ohne WM-Spiel).
/// </remarks>
public sealed partial class Tactics
{
    /// <summary>Vereinsfeld 0x2C Bits 0–2 am Ende des letzten Spiels.</summary>
    private int _matchLineMode;

    /// <summary>Vereinsfeld 0x2C Bit 7 (Favorit) aus der Vorbereitung des letzten Spiels.</summary>
    private bool _matchFavorite;

    /// <summary>Vereinsfeld 0x2F am Ende des letzten Spiels.</summary>
    private int _matchDefenseLineMinutes;

    /// <summary>Vereinsfeld 0x31 am Ende des letzten Spiels.</summary>
    private int _matchAttackLineMinutes;

    /// <summary>Vereinsfeld 0x32 am Ende des letzten Spiels (0 vor dem ersten Spiel).</summary>
    private int _matchSkaters;

    /// <summary>Vereinsfeld 0x33 am Ende des letzten Spiels.</summary>
    private int _matchPenaltyBox;

    /// <summary>Linienwechsel-Modus am Ende des letzten Spiels (Vereinsfeld 0x2C, Bits 0–2).</summary>
    internal int MatchLineMode => _matchLineMode;

    /// <summary>Favorit in der Vorbereitung des letzten Spiels (Vereinsfeld 0x2C, Bit 7).</summary>
    internal bool MatchFavorite => _matchFavorite;

    /// <summary>Minuten der Reihe auf dem Eis am Ende des letzten Spiels je Teil (Vereinsfelder 0x2F/0x31).</summary>
    public int MatchLineMinutes(int part) => part == 0 ? _matchDefenseLineMinutes : _matchAttackLineMinutes;

    /// <summary>Feldspieler auf dem Eis am Ende des letzten Spiels (Vereinsfeld 0x32).</summary>
    internal int MatchSkaters => _matchSkaters;

    /// <summary>Strafbank am Ende des letzten Spiels (Vereinsfeld 0x33, <see cref="PenaltyBox.State"/>).</summary>
    internal int MatchPenaltyBox => _matchPenaltyBox;

    /// <summary>Hält die Felder vom Ende eines Spiels fest (siehe Klasse); Werte außerhalb eines Bytes werden begrenzt.</summary>
    internal void RecordMatchEnd(int lineMode, bool favorite, int defenseLineMinutes, int attackLineMinutes, int skaters, int penaltyBox,
        bool goaliePulled)
    {
        RecordGoaliePulled(goaliePulled);
        _matchLineMode = lineMode & 7;
        _matchFavorite = favorite;
        _matchDefenseLineMinutes = Math.Clamp(defenseLineMinutes, 0, byte.MaxValue);
        _matchAttackLineMinutes = Math.Clamp(attackLineMinutes, 0, byte.MaxValue);
        _matchSkaters = Math.Clamp(skaters, 0, byte.MaxValue);
        _matchPenaltyBox = penaltyBox & 0xFF;
    }

    /// <summary>
    /// Hält das Ergebnis der Neuzählung 0x38A36 außerhalb des Spiels fest (<see cref="MatchEngine.WriteClubLineupValues"/>): Abwehrreihe 0x2E,
    /// Feldspieler 0x32 und Torhüter draußen 0x2C Bit 3; die übrigen Felder vom letzten Spiel bleiben.
    /// </summary>
    internal void RecordRecount(int defenseLine, int skaters, bool goaliePulled)
    {
        RecordMatchLines(defenseLine, MatchAttackLine);
        RecordPenaltyBox(skaters, _matchPenaltyBox, goaliePulled);
    }

    /// <summary>Hält nur Feldspieler 0x32, Strafbank 0x33 und Torhüter draußen 0x2C Bit 3 fest.</summary>
    internal void RecordPenaltyBox(int skaters, int penaltyBox, bool goaliePulled)
    {
        RecordGoaliePulled(goaliePulled);
        _matchSkaters = Math.Clamp(skaters, 0, byte.MaxValue);
        _matchPenaltyBox = penaltyBox & 0xFF;
    }

    /// <summary>Was die Neuzählung 0x38A36 aus dem Vereinssatz liest: Reihen auf dem Eis 0x2E/0x30 und Strafbank 0x33.</summary>
    internal (int DefenseLine, int AttackLine, int PenaltyBox) RecountFields => (_matchDefenseLine, _matchAttackLine, _matchPenaltyBox);

    /// <summary>
    /// [ORIGINAL] 0x84D7(0) für einen Vereinssatz (Datei 0x84F7–0x857D): Linienwechsel-Modus 0 ohne Manager (+0x16 = 0), Minuten der
    /// Reihen 0; mit herausgenommenem Torhüter (Bit 3) Abwehrreihe 2 – an jedem Spieltag, bis die Vorbereitung 0x8365 des nächsten
    /// Spiels das Bit löscht (<see cref="StartMatchAfterPulledGoalie"/>).
    /// </summary>
    internal void BeginMatchDay(bool managed)
    {
        if (!managed)
            _matchLineMode = 0;
        _matchDefenseLineMinutes = _matchAttackLineMinutes = 0;
        if (_goaliePulledAtEnd)
            RecordMatchLines(2, MatchAttackLine);
    }

    // Einsatz und Angriff eines Vereins nach seinem letzten Spiel.
    // [ORIGINAL] Vereinsfeld 0x26 (Einsatz) und Vereinsfeld 0x2C Bits 4–6 (Angriff) bleiben im Vereinssatz zwischen den Spielen
    // stehen. Die Spielvorbereitung 0x8365 liest 0x26 über die Stärke 0x368B1 (Datei 0x9C66: Kondition − (100 − Einsatz ·
    // Kondition / 100) / 4) und schreibt danach 0x26 neu; die Angriffsbits schreibt sie nicht (Datei 0x8481–0x84BD) – die
    // schreiben nur 0x939A (gerade Minuten der Managerpaarung, Datei 0x9506) und das Live-Spiel 0x38D96. Ein Computerverein
    // spielt deshalb ohne Manager mit dem Angriff aus seinem letzten Managerspiel (FILE03: die drei Kölner Gegner 5/4/6, alle
    // anderen 0; docs/archiv/analyse/belastung-staerke.md §5). Beim Spielstart stehen beide Felder auf 0 (FILE02).

    /// <summary>Vereinsfeld 0x26 nach dem letzten Spiel (0 … 100).</summary>
    private int _matchEffort;

    /// <summary>Vereinsfeld 0x2C Bits 4–6 nach dem letzten Spiel (0 … 7).</summary>
    private int _matchAttack;

    /// <summary>Einsatz am Ende des letzten Spiels (Vereinsfeld 0x26).</summary>
    public int MatchEffort => _matchEffort;

    /// <summary>Angriff am Ende des letzten Spiels (Vereinsfeld 0x2C, Bits 4–6).</summary>
    public int MatchAttack => _matchAttack;

    /// <summary>Hält Einsatz und Angriff am Ende eines Spiels fest (Vereinsfelder 0x26 und 0x2C, siehe Klasse).</summary>
    internal void RecordMatchFields(int effort, int attack)
    {
        _matchEffort = Math.Clamp(effort, 0, MaxEffort);
        _matchAttack = Math.Clamp(attack, 0, MaxAttack);
    }

    /// <summary>
    /// [ORIGINAL] Grundwert des Einsatzes der Automatik (Datei 0x8400–0x841C): 60, wenn die doppelten Stärken weniger als
    /// <see cref="EvenMatchLimit"/> auseinanderliegen, sonst 40. 0x8365 setzt Vereinsfeld 0x26 = 0x2D = Grundwert, ohne den
    /// Zuschlag „Unentschieden“ (Datei 0x8473–0x847D).
    /// </summary>
    public static int PreparedEffort(int ownStrength, int opponentStrength) =>
        AutoEffort(ownStrength, opponentStrength, ScoreSituation.Base);

    // Reihe auf dem Eis je Teil nach dem letzten Spiel eines Vereins.
    // [ORIGINAL] Vereinsfelder 0x2E (Abwehr) und 0x30 (Sturm) bleiben im Vereinssatz zwischen den Spielen stehen: Die
    // Spielvorbereitung 0x84D7 (Datei 0x84EB–0x857D, Argument 0) setzt je Verein nur die Minuten auf dem Eis 0x2F/0x31 auf 0
    // (Datei 0x853F) und bei Computervereinen den Wechselmodus 0x2C Bits 0–2 (Datei 0x8521), die Reihen nicht. Geschrieben werden
    // sie nur im Reihenwechsel 0x8EF2 (Datei 0x91CF/0x91E3, Managerpaarungen), im Eingriffsmenü 0x38D96 (Datei 0x38FAA,
    // mov [es:bx+0x2e+2·Teil],al; Remake MatchEngine.Intervention.cs, landet über KeepMatchFields im Feld), in
    // der Neuzählung 0x388F6 (Datei 0x38A2A) und bei gesetztem 0x2C Bit 3 in 0x84D7 selbst (Datei 0x857D; für jeden Verein, auch
    // Managervereine, und nicht an 0x16 gebunden). Beleg: DOSBox `runde-19`, KÖLNER EC in FILE50 mit 0/2 beginnt Spieltag
    // 2 mit Abwehr 0 und Sturm 2 bis Minute 3 (docs/archiv/analyse/abgleich-dosbox.md §4.1). Beim Spielstart stehen beide Felder
    // aller Vereine auf 0 (FILE02).

    /// <summary>Vereinsfeld 0x2E nach dem letzten Spiel (0 … 3).</summary>
    private int _matchDefenseLine;

    /// <summary>Vereinsfeld 0x30 nach dem letzten Spiel (0 … 3).</summary>
    private int _matchAttackLine;

    /// <summary>Abwehrreihe auf dem Eis am Ende des letzten Spiels (Vereinsfeld 0x2E).</summary>
    public int MatchDefenseLine => _matchDefenseLine;

    /// <summary>Sturmreihe auf dem Eis am Ende des letzten Spiels (Vereinsfeld 0x30).</summary>
    public int MatchAttackLine => _matchAttackLine;

    /// <summary>Hält die Reihen auf dem Eis am Ende eines Spiels fest (Vereinsfelder 0x2E/0x30, siehe Klasse).</summary>
    internal void RecordMatchLines(int defenseLine, int attackLine)
    {
        _matchDefenseLine = Math.Clamp(defenseLine, 0, MaxLine);
        _matchAttackLine = Math.Clamp(attackLine, 0, MaxLine);
    }

    /// <summary>Höchste Reihe (vierte Reihe = 3, <c>LiveSquad.HasFourthLine</c>).</summary>
    private const int MaxLine = 3;

    // A838: Vereinsfeld 0x2C Bit 3 „Torhüter draußen“ zwischen den Spielen.
    // [ORIGINAL] Bit 3 bleibt nach dem Spiel stehen (gesetzt im Spiel von 0x80CB, Datei 0x82AF/0x8342, und der Neuzählung
    // 0x38A36, Datei 0x38B6F; gelöscht ebenda und in der Spielvorbereitung 0x8365, Datei 0x844E/0x84C7). Der Spieltag 0x36B5D ruft
    // vor den Vorbereitungen (Datei 0x36C4F vor 0x36D12) 0x84D7(0) für alle Vereine: mit gesetztem Bit 3 Abwehrreihe 0x2E = 2
    // (Datei 0x855D–0x857D), für jeden Verein, nicht nur Computervereine (Abfrage nicht an 0x16 gebunden). Ein Verein, dessen
    // letztes Spiel mit herausgenommenem Torhüter endete, beginnt sein nächstes Spiel also mit Abwehrreihe 2; danach löscht 0x8365
    // das Bit. Einen Managerverein erreicht das nicht: Vor den Spielen zählt 0x952C die Feldspieler neu (Datei 0x54FBF → 0x9567 → 0x38A36) und
    // löscht das Bit, außer die Aufstellung hat selbst sechs Feldspieler ohne Torhüter (MatchEngine.OutsideRecount.cs). HOK-Import und -Export übernehmen das Bit (OriginalImport.National.cs, OriginalExport.Squads.cs).

    /// <summary>Vereinsfeld 0x2C Bit 3 am Ende des letzten Spiels.</summary>
    private bool _goaliePulledAtEnd;

    /// <summary>Torhüter am Ende des letzten Spiels draußen (Vereinsfeld 0x2C Bit 3).</summary>
    public bool GoaliePulledAtEnd => _goaliePulledAtEnd;

    /// <summary>Hält Bit 3 am Ende eines Spiels fest.</summary>
    internal void RecordGoaliePulled(bool pulled) => _goaliePulledAtEnd = pulled;

    /// <summary>
    /// Spieltagsbeginn 0x84D7(0) und Vorbereitung 0x8365 für das nächste Spiel des Vereins: mit gesetztem Bit 3 Abwehrreihe 2,
    /// danach Bit 3 gelöscht (siehe Klasse).
    /// </summary>
    internal void StartMatchAfterPulledGoalie()
    {
        if (!_goaliePulledAtEnd)
            return;
        RecordMatchLines(2, MatchAttackLine);
        _goaliePulledAtEnd = false;
    }

    // Gesicherte umgerechnete Minuten-Vorgabe (DGROUP 0xCC73 + 8 · Satz + 4 · Teil + Reihe).
    // [ORIGINAL] 0x48E62 schreibt beim Verlassen des Taktikbildschirms ohne Bedingung die Umrechnung der Minutenfelder 0xCC43 in
    // den Satz des Managers am Zug (DGROUP 0xA70E, Datei 0x48EEA–0x4901D), auch ohne Minuten-Vorgabe und ohne Minuten (dann
    // 2 3 3 0: FILE06, FILE24, FILE18 Satz 5). Bis zum ersten Verlassen steht dort 0 (FILE01, Verlauf FILE52). Sonst schreibt nur
    // Laden und Sichern (docs/analyse/dosbox-debug.md §4, CC73). Da nur derselbe Bildschirm die Minuten setzt, ist das Feld
    // nach dem ersten Verlassen immer die Umrechnung der aktuellen Minuten (MinuteQuota; alle Stände FILE01–FILE84A).
    // Das Remake führt darum nur die Marke „gesichert“: aus dem Import (Feld ≠ 0) oder beim Ändern einer Minute.
    // [ABWEICHUNG] Verlassen ohne Änderung setzt die Marke nicht (Öffnen und Schließen eines Bildschirms ändert im Remake keinen
    // Spielzustand); ein solcher Stand schreibt 0 bis zur ersten Änderung der Minuten.

    /// <summary>Steht in 0xCC73 die Umrechnung (der Taktikbildschirm wurde einmal verlassen)?</summary>
    private bool _minuteQuotaSaved;

    /// <summary>Byte <paramref name="index"/> (4 · Teil + Reihe) des Felds 0xCC73 + 8 · Satz.</summary>
    internal int SavedMinuteQuota(int index) =>
        _minuteQuotaSaved ? MinuteQuotas(index >= Blocks)[index % Blocks] : 0;

    /// <summary>Import: Marke aus dem Feld des Stands (8 Byte des Satzes).</summary>
    internal void KeepSavedMinuteQuota(ReadOnlySpan<byte> quota) => _minuteQuotaSaved = quota.ContainsAnyExcept((byte)0);

    /// <summary>Die Minuten setzt nur der Taktikbildschirm, der beim Verlassen die Umrechnung sichert.</summary>
    private void MarkMinuteQuotaSaved() => _minuteQuotaSaved = true;
}
