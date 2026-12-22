namespace EishockeyManager.Core;

/// <summary>„Automatisch aufstellen“ im gesicherten Zug umgeschaltet (DGROUP 0x375 + 2 · Satz ≠ 0x376 + 2 · Satz).</summary>
/// <remarks>
/// [ORIGINAL] 0x375 + 2 · Satz ist die aktuelle Einstellung, 0x376 + 2 · Satz die vom Spieltag gesicherte (Datei 0x54FDC); der
/// Tageslauf holt am Ereignistag vor den Managerzügen 0x375 := 0x376 zurück (Datei 0x54D84–0x54D9E). Ein Stand, in dessen Zug die
/// Einstellung umgeschaltet wurde, trägt beide Werte (FILE06, FILE24, FILE32, FILE33: Satz 0 = 0/1; FILE47: Satz 5 = 0/1). Das
/// Remake führt einen Wert je Manager und übernimmt beim Import den gesicherten (OriginalImport.Tactics.cs). Der Import hält den
/// aktuellen Wert fest; der Export schreibt ihn, solange der Tag des Imports läuft und das Remake den gesicherten Wert führt.
/// Das Laden am Ereignistag (<see cref="ResumeTurnAfterLoad"/>) verwirft ihn wie das Original. [APPROX] Nach dem Laden an einem Tag
/// ohne Ereignis zeigt das Original 0x375 bis zum nächsten Ereignistag; das Remake schreibt es nur bis zum Tageswechsel.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Aktueller und gesicherter Wert je Satz (0–5) mit 0x375 ≠ 0x376 aus dem importierten Stand.</summary>
    private readonly Dictionary<int, (byte Current, byte Saved)> _autoLineupResidue = [];

    /// <summary>Saison und Tag, für die <see cref="_autoLineupResidue"/> gilt.</summary>
    private (int Season, int Day) _autoLineupResidueAt;

    /// <summary>Import: Sätze mit umgeschalteter Einstellung festhalten.</summary>
    private void KeepAutoLineupResidue(byte[] block)
    {
        _autoLineupResidue.Clear();
        for (var r = 0; 2 * r + 1 < block.Length; r++)
            if (block[2 * r] != block[2 * r + 1])
                _autoLineupResidue[r] = (block[2 * r], block[2 * r + 1]);
        _autoLineupResidueAt = (Season, Seasons.CurrentDay);
    }

    /// <summary>
    /// Laden am Ereignistag: 0x375 := 0x376 (Datei 0x54D84–0x54D9E); nach dem Tageswechsel des Markierungstags nur für die Sätze der
    /// Manager (Datei 0x552E3–0x55329, <paramref name="managersOnly"/>).
    /// </summary>
    private void DropAutoLineupResidue(bool managersOnly = false)
    {
        foreach (var r in _autoLineupResidue.Keys.Where(r => !managersOnly || r < Managers.Count).ToList())
            _autoLineupResidue.Remove(r);
    }

    /// <summary>Export: aktuellen Wert der umgeschalteten Sätze schreiben (nach den Einstellungen des Remakes).</summary>
    private void WriteAutoLineupResidue(byte[] block)
    {
        if (_autoLineupResidueAt != (Season, Seasons.CurrentDay))
            return;
        foreach (var (r, (current, saved)) in _autoLineupResidue)
            if (2 * r + 1 < block.Length && block[2 * r + 1] == saved && block[2 * r] == saved)
                block[2 * r] = current;
    }
}
