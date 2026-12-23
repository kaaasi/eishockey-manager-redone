namespace EishockeyManager.Core;

/// <summary>
/// Vereinsfelder vom Ende des letzten Spiels, die bis zur nächsten Spielvorbereitung im Vereinssatz stehen bleiben.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] 0x2C Bits 0–2 Linienwechsel-Modus: im Spiel 0x80CB (Datei 0x8272/0x8305) und Reihenwechsel 0x8EF2 (Datei
///   0x8F7F); die Spielvorbereitung 0x84D7(0) löscht sie zu Beginn des Spieltags nur bei Computervereinen (Datei 0x8521).</item>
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
/// [APPROX] Das Remake hält die Felder am Spielende fest; dass 0x84D7(0) Minuten und Modus der Computervereine schon zu Beginn
/// des Spieltags löscht, sieht man nur bei Vereinen ohne Spiel an diesem Tag – das Remake lässt deren Felder stehen.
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
    public void RecordMatchEnd(int lineMode, bool favorite, int defenseLineMinutes, int attackLineMinutes, int skaters, int penaltyBox)
    {
        _matchLineMode = lineMode & 7;
        _matchFavorite = favorite;
        _matchDefenseLineMinutes = Math.Clamp(defenseLineMinutes, 0, byte.MaxValue);
        _matchAttackLineMinutes = Math.Clamp(attackLineMinutes, 0, byte.MaxValue);
        _matchSkaters = Math.Clamp(skaters, 0, byte.MaxValue);
        _matchPenaltyBox = penaltyBox & 0xFF;
    }
}
