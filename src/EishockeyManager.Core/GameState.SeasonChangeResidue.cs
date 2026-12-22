namespace EishockeyManager.Core;

/// <summary>Reste des importierten Stands, die der Saisonwechsel des Originals ändert (nur für den Export).</summary>
/// <remarks>
/// [ORIGINAL] Belegt mit FILE84 → TAG01 (Verlauf Tag 1):
/// <list type="bullet">
/// <item>Gegner der Vereinsrekorde ohne Wert (AB7B +0xF94): eine Satznummer, die der Satztausch 0x36169 wie jeden Vereinsindex
///   mitführt (über 0x36146); alle Füllbytes 4 stehen danach auf 3, dem neuen Satz desselben Vereins.</item>
/// <item>K.-o.-Plätze der WM bzw. Aufstiegsrunde (5CFB +0x60–0x7F): nach dem Saisonwechsel leer (0xFF).</item>
/// <item>Poolsatz +0x1B der Torhüter in Managerkadern (Gegentore aus der Rangliste): im letzten Managerzug 0 (Datei
///   0x276D1).</item>
/// <item>Neuer Name eines Poolplatzes: 0x5ACA0 schreibt 0x14 Byte (Datei 0x5AED6–0x5AEFC), hinter dem Nullbyte bleibt kein Rest des
///   früheren Namens.</item>
/// </list>
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Verein je Satznummer vor dem Saisonwechsel; null ohne Import (dann gibt es keine Füllbytes).</summary>
    private int[]? RecordFillClubs()
    {
        if (_recordOpponentFill is null)
            return null;
        var clubs = new int[Clubs.Count];
        var slotOf = OriginalExport.Slots(this);
        for (var club = 0; club < slotOf.Length; club++)
            clubs[slotOf[club]] = club;
        return clubs;
    }

    /// <summary>Füllbytes der Rekordgegner auf die Sätze der neuen Saison umschreiben.</summary>
    private void MoveRecordFill(int[]? clubsBefore)
    {
        if (_recordOpponentFill is not { } fill || clubsBefore is null)
            return;
        var slotOf = OriginalExport.Slots(this);
        for (var i = 0; i < fill.Length; i++)
            if (fill[i] < clubsBefore.Length)
                fill[i] = (byte)slotOf[clubsBefore[fill[i]]];
    }

    private void ClearSeasonChangeResidue()
    {
        if (_groupResidue is not null)
            _groupResidue[Array.IndexOf(GroupResidueBlocks, "5CFB")].AsSpan(0x60, 32).Fill(0xFF);
        for (var i = 1; i < TransferPoolRules.Size; i++)
            _poolResidue[i, 0x1B] = 0;
    }

    /// <summary>Poolplatz <paramref name="index"/> hat einen neuen Namen: kein Rest hinter dem Nullbyte.</summary>
    internal void ClearPoolNameResidue(int index)
    {
        if (index < TransferPoolRules.Size)
            for (var b = 0; b < 0x12; b++)
                _poolResidue[index, b] = 0;
    }
}
