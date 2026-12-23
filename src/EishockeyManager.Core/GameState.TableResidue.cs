using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Tabellensätze (DGROUP 0x825A + 0x50 · Satz) der Vereine ohne Liga und der Länder: Reste früherer Saisons bzw. Wettbewerbe.
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Spieltage schreiben Punkte, Tore, Spiele, Siege und Niederlagen nur in die Sätze der Ligavereine; ein Verein, der
/// die Ligen verlässt, behält die Werte seiner letzten Saison (FILE17 Satz 36, FILE44B Satz 38/39: Punkte und Tore der Vorsaison).
/// Die Länder tragen dort im Modus „nur Weltkugel“ ihre WM-Gruppentabellen samt Bilanz der Gruppe (FILE20, FILE48). Der Import hält die Sätze dieser Vereine
/// fest (je Verein), der Export schreibt sie unter die Felder, die er selbst führt (Bilanz außer bei den Ländern, Tabellenfeld,
/// Platzfelder, Strafminuten). [APPROX] Steigt ein Verein im Remake aus den Ligen ab, steht dort der Rest des importierten Stands (bzw. 0), nicht
/// die Werte seiner letzten Saison. Die laufende WM-Gruppe schreibt <see cref="WorldCup.ExportTables"/> darüber.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Tabellensatz je Verein ohne Liga (Satz 36–63) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, byte[]> _tableResidue = [];

    /// <summary>Import: Tabellensätze der Vereine ohne Liga festhalten (<paramref name="clubOf"/> je Satz).</summary>
    private void KeepTableResidue(OriginalSaveGame save, int[] clubOf)
    {
        _tableResidue.Clear();
        var table = save.Block("8257");
        for (var slot = 3 * ClubsPerLeague; slot < OriginalImport.TeamSlots; slot++)
        {
            // Der Block endet 3 Byte vor dem Ende des letzten Satzes (Block 0x8257, Sätze ab 0x825A).
            var at = OriginalImport.TableField(0x825A, slot);
            _tableResidue[clubOf[slot]] = table.AsSpan(at, Math.Min(OriginalImport.TableRecordLength, table.Length - at)).ToArray();
        }
    }

    /// <summary>Export: Reste in die Sätze der Vereine ohne Liga schreiben (vor Bilanz und Tabellenfeld).</summary>
    private void WriteTableResidue(byte[] table, int[] slotOf)
    {
        foreach (var (club, record) in _tableResidue)
            if (club < Clubs.Count && Clubs[club].League is null && slotOf[club] < OriginalImport.TeamSlots)
            {
                var at = OriginalImport.TableField(0x825A, slotOf[club]);
                record.AsSpan(0, Math.Min(record.Length, table.Length - at)).CopyTo(table.AsSpan(at));
            }
    }
}
