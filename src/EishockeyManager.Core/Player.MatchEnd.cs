namespace EishockeyManager.Core;

/// <summary>
/// Felder des Kaderplatzes vom letzten Spiel des Managervereins: Kennzeichen „hat gespielt“ (+0x1A Bit 7) und Energie (+0x1B).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] +0x1B Energie: zu Beginn jedes Spieltags setzt 0x84D7(0) sie für alle Kaderplätze der Manager und des
///   Nationalkaders auf min(0x65 − Belastung / 8, 0x5B) − 1 (Datei 0x86B2–0x86EE, <see cref="MatchEngine.PreparedPlayerEnergy"/>),
///   im Spiel sinkt sie (0x87F7). Sie bleibt bis zum nächsten Spieltag stehen (Verlauf FILE52 TAG01–08: 0x21–0x4B bei den Eingesetzten,
///   90 sonst; FILE01/FILE02 vor dem ersten Spieltag 0).</item>
/// <item>[ORIGINAL] +0x1A Bit 7: die Spielabrechnung 0x544C0 löscht es vor dem Spiel in jedem Kaderplatz und setzt es bei den
///   Eingesetzten mit Aufstellungsplatz (Datei 0x54910–0x54929), das Aufstellen im Spiel bei neu Aufgestellten (0x41533); danach
///   bleibt es stehen (<see cref="LivePlayer.Played"/>).</item>
/// </list>
/// Keines der Felder wirkt auf das nächste Spiel. [APPROX] Ohne festgehaltenes Spiel (Spieler aus einem neuen Spiel des Remakes)
/// schreibt der Export wie bisher 90 nach dem ersten Tag, sonst 0, und kein Kennzeichen.
/// </remarks>
public sealed partial class Player
{
    /// <summary>Kaderplatz +0x1B vom letzten Spiel (null = nicht festgehalten).</summary>
    private int? _matchEnergy;

    /// <summary>Kaderplatz +0x1A Bit 7 vom letzten Spiel.</summary>
    private bool _playedLastMatch;

    /// <summary>Energie am Ende des letzten Spiels bzw. nach der Vorbereitung des letzten Spieltags (Kaderplatz +0x1B).</summary>
    internal int? MatchEnergy => _matchEnergy;

    /// <summary>Kennzeichen „hat gespielt“ im letzten Spiel (Kaderplatz +0x1A Bit 7).</summary>
    internal bool PlayedLastMatch => _playedLastMatch;

    /// <summary>Hält Energie und Kennzeichen vom Ende eines Spiels bzw. aus dem Kaderplatz eines Original-Stands fest.</summary>
    public void RecordMatchSlot(bool played, int energy)
    {
        _playedLastMatch = played;
        _matchEnergy = Math.Clamp(energy, 0, byte.MaxValue);
    }
}
