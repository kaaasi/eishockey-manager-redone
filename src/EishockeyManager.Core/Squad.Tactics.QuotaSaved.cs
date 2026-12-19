namespace EishockeyManager.Core;

/// <summary>
/// Gesicherte umgerechnete Minuten-Vorgabe (DGROUP 0xCC73 + 8 · Satz + 4 · Teil + Reihe).
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x48E62 schreibt beim Verlassen des Taktikbildschirms ohne Bedingung die Umrechnung der Minutenfelder 0xCC43 in
/// den Satz des Managers am Zug (DGROUP 0xA70E, Datei 0x48EEA–0x4901D), auch ohne Minuten-Vorgabe und ohne Minuten (dann
/// 2 3 3 0: FILE06, FILE24, FILE18 Satz 5). Bis zum ersten Verlassen steht dort 0 (FILE01, Verlauf FILE52). Sonst schreibt nur
/// Laden und Sichern (<c>docs/analyse/dosbox-debug.md</c> §4, CC73). Da nur derselbe Bildschirm die Minuten setzt, ist das Feld
/// nach dem ersten Verlassen immer die Umrechnung der aktuellen Minuten (<see cref="MinuteQuota"/>; alle Stände FILE01–FILE84A).
/// Das Remake führt darum nur die Marke „gesichert“: aus dem Import (Feld ≠ 0) oder beim Ändern einer Minute.
/// [ABWEICHUNG] Verlassen ohne Änderung setzt die Marke nicht (Öffnen und Schließen eines Bildschirms ändert im Remake keinen
/// Spielzustand); ein solcher Stand schreibt 0 bis zur ersten Änderung der Minuten.
/// </remarks>
public sealed partial class Tactics
{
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
