using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Felder vom letzten Spiel in den Vereinssätzen der Länder (far:9657 + 0x3D · Satz, +0x26–0x33 und +0x35–0x3A).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Spielvorbereitung 0x8365 schreibt vor jedem Spiel die Zeile der Automatik (+0x26–0x2B, Grundwert +0x2D, Angriff
/// +0x35–0x3A), das Spielende Modus, Reihen und Feldspieler (+0x2C–0x33) – auch in den Sätzen der Länder (WM, Freundschaftsspiele;
/// FILE14 Sätze 52–63: 3C/28 … , +0x32 = 5), im Modus „nur Weltkugel“ auch in den Satz des Managervereins, der dort den Namen
/// des Landes trägt (FILE11, FILE18–FILE21: +0x32 = 5). Das Remake führt diese Felder nur für Vereine (Tactics). Der Import hält
/// sie je Land bzw. für diesen Satz fest, der Export schreibt sie in den Satz des Landes; die Anzeige „AUTOM.“ des Nationalteams des Bundestrainers überschreibt
/// sie (OriginalExport.League.cs). [APPROX] Länderspiele im Remake schreiben die Felder nicht neu; Remake-eigene Stände schreiben 0.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Bytes +0x26–0x3A des Satzes je Land aus dem importierten Stand (+0x34 Logo schreibt der Export selbst).</summary>
    private readonly Dictionary<int, byte[]> _nationRecordResidue = [];

    /// <summary>Erstes Feld des Rests im Vereinssatz.</summary>
    private const int NationResidueFrom = 0x26;

    /// <summary>Länge des Rests (+0x26–0x3A).</summary>
    private const int NationResidueLength = 0x3B - NationResidueFrom;

    /// <summary>Import: Felder vom letzten Spiel je Land (Sätze 52–63) und im Modus „nur Weltkugel“ des Managervereins.</summary>
    private void KeepNationRecordResidue(OriginalSaveGame save, int[] clubOf)
    {
        _nationRecordResidue.Clear();
        var records = save.Block("far:9657");
        for (var slot = 0; slot < clubOf.Length && slot < OriginalImport.TeamSlots; slot++)
            if (slot >= NationalTeams.First || (National.WorldOnly && Managers.Count > 0 && clubOf[slot] == Managers[0].ClubIndex))
                _nationRecordResidue[clubOf[slot]] =
                    records.AsSpan(slot * OriginalSaveGame.ClubRecordLength + NationResidueFrom, NationResidueLength).ToArray();
    }

    /// <summary>Export: Rest in den Satz eines Landes schreiben, außer +0x34 (Logo).</summary>
    private void WriteNationRecordResidue(Span<byte> record, Club club)
    {
        if (!_nationRecordResidue.TryGetValue(club.Index, out var residue))
            return;
        for (var i = 0; i < NationResidueLength; i++)
            if (NationResidueFrom + i != 0x34)
                record[NationResidueFrom + i] = residue[i];
    }
}
