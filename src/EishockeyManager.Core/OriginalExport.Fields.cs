using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Export der in em.exe gedeuteten Restfelder (Gegenstück <c>OriginalImport.Fields.cs</c>).</summary>
public sealed partial class GameState
{
    private void WriteInterpretedFields(OriginalSaveWriter w, int[] slotOf)
    {
        // [ORIGINAL] DGROUP 0xA88D + p: Heimverein der gezeichneten Anzeigereihe (GameState.MatchDayFields.cs).
        var rows = w.Block("A88D");
        for (var p = 0; p < rows.Length; p++)
            rows[p] = ShownRowHome(p) switch
            {
                ShownRowNeverSet => 0,
                ShownRowEmpty => 0xFF,
                var club => (byte)slotOf[club],
            };
        // [ORIGINAL] DGROUP 0x22C: Sicherung des Schalters „WM-Spiele“ (GameState.MatchDayFields.cs).
        w.Block("021D")[0x22C - 0x21D] = (byte)(WorldCupOptionSaved ? 1 : 0);
        // [ORIGINAL] DGROUP 0x38B: Unterlegener des letzten DEB-Pokal-Endspiels (GameState.MatchDayFields.cs).
        w.Block("038B")[0] = DebCupRunnerUp == NoDebCupFinal ? (byte)0 : (byte)slotOf[DebCupRunnerUp];
        // [ORIGINAL] DGROUP 0xCAE3 + Zug: gewählter Block des Taktikbildschirms (GameState.MatchDayFields.cs).
        var blocks = w.Block("CAE3");
        for (var turn = 0; turn < blocks.Length; turn++)
            blocks[turn] = (byte)TacticsBlockOfTurn(turn);
        // [ORIGINAL] Managersatz +0xF0 (DGROUP 0x974B + 0x1AF · m): gespeicherter Managerwert (Manager.HokFields.cs).
        for (var m = 0; m < Managers.Count; m++)
            w.Block("965B")[m * OriginalSaveGame.ManagerRecordLength + Manager.StoredManagerValueField] = (byte)Managers[m].StoredManagerValue;
    }
}
