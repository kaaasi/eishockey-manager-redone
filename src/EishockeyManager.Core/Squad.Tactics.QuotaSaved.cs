namespace EishockeyManager.Core;

/// <summary>
/// Gesicherte umgerechnete Minuten-Vorgabe (DGROUP 0xCC73 + 8 · Satz + 4 · Teil + Reihe).
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x48E62 schreibt beim Verlassen des Taktikbildschirms ohne Bedingung die Umrechnung der Minutenfelder 0xCC43 in
/// den Satz des Managers am Zug (DGROUP 0xA70E, Datei 0x48EEA–0x4901D), auch ohne Minuten-Vorgabe und ohne Minuten (dann
/// 2 3 3 0: FILE06, FILE24, FILE18 Satz 5). Bis zum ersten Verlassen steht dort 0 (FILE01, Verlauf FILE52). Sonst schreibt nur
/// Laden und Sichern (<c>docs/analyse/dosbox-debug.md</c> §4, CC73). Die Spielberechnung liest das Feld (Datei 0x09140);
/// <see cref="MinuteQuota"/> rechnet es aus den Minuten, die nur derselbe Bildschirm setzt – gleich, sobald einmal gesichert.
/// </remarks>
public sealed partial class Tactics
{
    /// <summary>Gesicherte Umrechnung je Teil · 4 + Reihe; leer, solange der Taktikbildschirm nicht verlassen wurde.</summary>
    private readonly int[] _savedMinuteQuota = new int[2 * Blocks];

    /// <summary>Byte <paramref name="index"/> (4 · Teil + Reihe) der gesicherten Umrechnung (DGROUP 0xCC73 + 8 · Satz).</summary>
    internal int SavedMinuteQuota(int index) => _savedMinuteQuota[index];

    /// <summary>Import: gesicherte Umrechnung des Stands (8 Byte des Satzes).</summary>
    internal void KeepSavedMinuteQuota(ReadOnlySpan<byte> quota)
    {
        for (var i = 0; i < _savedMinuteQuota.Length; i++)
            _savedMinuteQuota[i] = quota[i];
    }

    /// <summary>[ORIGINAL] Verlassen des Taktikbildschirms (0x48E62): Umrechnung der Minuten sichern (siehe Klasse).</summary>
    internal void SaveMinuteQuota()
    {
        for (var part = 0; part < 2; part++)
        {
            var quota = MinuteQuotas(part == 1);
            for (var line = 0; line < Blocks; line++)
                _savedMinuteQuota[Blocks * part + line] = quota[line];
        }
    }
}
