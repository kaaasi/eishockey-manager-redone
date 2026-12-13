using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Import der in em.exe gedeuteten Restfelder (Gegenstück <c>OriginalExport.Fields.cs</c>).</summary>
public sealed partial class GameState
{
    /// <summary>
    /// Restfelder: [ORIGINAL] DGROUP 0xA88D + p: Heimverein der gezeichneten Anzeigereihe (<c>GameState.MatchDayFields.cs</c>); 0xFF bleibt
    /// leer, 0 vor dem ersten Spieltagsablauf (Spielstart, Tageszähler 0x3B7 = 1 vor dem ersten Spiel) bleibt 0.
    /// </summary>
    private void ApplyInterpretedFields(OriginalSaveGame save, int[] clubOf)
    {
        var rows = save.Block("A88D");
        for (var p = 0; p < rows.Length; p++)
            SetShownRowHome(p, rows[p] switch
            {
                0xFF => ShownRowEmpty,
                var slot when slot < clubOf.Length => clubOf[slot],
                _ => ShownRowEmpty,
            });
        if (rows.AsSpan().IndexOfAnyExcept((byte)0) < 0)
            for (var p = 0; p < rows.Length; p++)
                SetShownRowHome(p, ShownRowNeverSet);
        // [ORIGINAL] DGROUP 0x22C: Sicherung des Schalters „WM-Spiele“ (GameState.MatchDayFields.cs).
        WorldCupOptionSaved = save.Block("021D")[0x22C - 0x21D] != 0;
        // [ORIGINAL] DGROUP 0x38B: Unterlegener des letzten DEB-Pokal-Endspiels, 0 vor dem ersten (GameState.MatchDayFields.cs).
        var runnerUp = save.Block("038B")[0];
        DebCupRunnerUp = runnerUp == 0 || runnerUp >= clubOf.Length ? NoDebCupFinal : clubOf[runnerUp];
        // [ORIGINAL] DGROUP 0xCAE3 + Zug: gewählter Block des Taktikbildschirms (GameState.MatchDayFields.cs).
        var blocks = save.Block("CAE3");
        for (var turn = 0; turn < blocks.Length; turn++)
            SetTacticsBlockOfTurn(turn, blocks[turn]);
        // [ORIGINAL] DGROUP 0xA8A0: Monat des letzten Tageslaufs (GameState.MatchDayFields.cs).
        DayRunMonth = save.Block("A8A0")[0];
        // [ORIGINAL] DGROUP 0x5CAB/0x5CAC vor dem ersten WM-Termin: Tore des letzten Freundschaftsspiels (GameState.WorldCupRow.cs).
        var row = save.Block("5C4B");
        var slots = OriginalImport.CupSlots(save, 3);
        FriendlyRow = save.Block("07A9")[5] == 0 && (row[0x60] | row[0x61]) != 0
            ? new FriendlyMatch(slots[0] < clubOf.Length ? clubOf[slots[0]] : 0, slots[1] < clubOf.Length ? clubOf[slots[1]] : 0,
                row[0x60], row[0x61], 0)
            : null;
        // [ORIGINAL] Managersatz +0xF0 (DGROUP 0x974B + 0x1AF · m): gespeicherter Managerwert (Manager.HokFields.cs).
        var records = save.Block("965B");
        for (var m = 0; m < Managers.Count; m++)
            Managers[m].StoredManagerValue = records[m * OriginalSaveGame.ManagerRecordLength + 0xF0];
    }
}
