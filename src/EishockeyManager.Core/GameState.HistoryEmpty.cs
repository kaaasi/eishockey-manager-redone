using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Leerer Saisonverlauf eines im laufenden Spiel hinzugekommenen Managers (Managersatz 965B +0x18, 50 Einträge zu 4 Byte).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Spielvorbereitung richtet einen über „Neuer“ hinzugekommenen Manager ein und setzt dabei das Ligabyte aller 50
/// Einträge seines Saisonverlaufs auf 0xFF (Datei 0x29913–0x29938, Manager DGROUP 0xA70E); die Manager des Spielstarts behalten 0
/// (FILE01, FILE64). Die Anzeige überspringt solche Einträge (<see cref="OriginalImport.HistoryEmpty"/>). Belege FILE65, FILE84B
/// (Satz 1: 50 × 0xFF), FILE85/F85TAG (49 × 0xFF nach dem ersten Saisonwechsel).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Manager (Index in <see cref="Managers"/>), deren freie Verlaufseinträge das Ligabyte 0xFF tragen.</summary>
    private readonly HashSet<int> _historyEmptyManagers = [];

    /// <summary>Hinzugekommener Manager: freie Einträge seines Saisonverlaufs als leer kennzeichnen.</summary>
    internal void MarkHistoryEmpty(int manager) => _historyEmptyManagers.Add(manager);

    /// <summary>Import: Manager, in deren Verlauf hinter den abgelaufenen Saisons ein leerer Eintrag steht.</summary>
    private void KeepHistoryEmpty(OriginalSaveGame save)
    {
        _historyEmptyManagers.Clear();
        var records = save.Block("965B");
        for (var m = 0; m < Managers.Count; m++)
            if (records[m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * (OriginalImport.HistoryEntries - 1)]
                == OriginalImport.HistoryEmpty)
                _historyEmptyManagers.Add(m);
    }

    /// <summary>Export: Ligabyte aller Einträge auf 0xFF; die Einträge abgelaufener Saisons schreibt der Export danach darüber.</summary>
    private void WriteHistoryEmpty(Span<byte> records)
    {
        foreach (var m in _historyEmptyManagers.Where(m => m < Managers.Count))
            for (var i = 0; i < OriginalImport.HistoryEntries; i++)
                records[m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i] = OriginalImport.HistoryEmpty;
    }
}
