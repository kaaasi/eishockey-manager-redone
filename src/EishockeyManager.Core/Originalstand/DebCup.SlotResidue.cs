namespace EishockeyManager.Core;

/// <summary>
/// Plätze des DEB-Pokals hinter dem Endbyte 0xFF (DGROUP 0x5CFB + 0 … 31): Reste früherer Runden.
/// </summary>
/// <remarks>
/// [ORIGINAL] Am dritten Termin einer Runde schreibt 0x34B76 den Sieger einer Paarung auf ihren ersten Platz (gewinnt der zweite
/// Verein, kopiert Datei 0x34D25–0x34D30 Platz 2k + 1 nach 2k); 0x3489D rückt danach die Sieger nach vorn (Platz i = Platz 2i für
/// i &lt; n, Datei 0x348F7–0x3491F), setzt Platz n = 0xFF (Datei 0x3493F) und lost nur die Plätze 0 … n − 1 neu aus. Alles hinter
/// Platz n bleibt stehen. Beleg Verlauf FILE52 TAG07 (Runde 2): Platz 16 = 0xFF, 17 … 31 = 04 07 07 1E 20 09 09 0F 0F 02 02 0B 0B 0A
/// 0A (Sieger und zweiter Verein der Paarungen 8 … 15 der ersten Runde, TAG06). Die Reste führt das Remake als Vereinsindex.
/// </remarks>
public sealed partial class DebCup
{
    /// <summary>Kein Rest bekannt (der Export schreibt 0xFF).</summary>
    private const int NoResidue = -2;

    /// <summary>Platz mit Endbyte 0xFF.</summary>
    private const int EndResidue = -1;

    private readonly int[] _slotResidue = Enumerable.Repeat(NoResidue, Teams).ToArray();

    /// <summary>Import: Plätze des Stands (Vereinsindex, 0xFF als Endbyte).</summary>
    internal void KeepSlotResidue(ReadOnlySpan<byte> slots, int[] clubOf)
    {
        for (var i = 0; i < Teams; i++)
            _slotResidue[i] = slots[i] == OriginalImport.CupSlotEnd ? EndResidue : slots[i] < clubOf.Length ? clubOf[slots[i]] : NoResidue;
    }

    /// <summary>[ORIGINAL] Rundenwechsel 0x34B76/0x3489D auf den Plätzen nachbilden (siehe Klasse), vor der neuen Auslosung.</summary>
    private void AdvanceSlotResidue()
    {
        var ties = _rounds[^1];
        for (var k = 0; k < ties.Count && 2 * k + 1 < Teams; k++)
        {
            _slotResidue[2 * k] = ties[k].Winner ?? ties[k].First;
            _slotResidue[2 * k + 1] = ties[k].Second;
        }
        var n = ties.Count;
        for (var i = 0; i < n && i < Teams / 2; i++)
            _slotResidue[i] = _slotResidue[2 * i];
        if (n < Teams)
            _slotResidue[n] = EndResidue;
    }

    /// <summary>Export: Plätze ab <paramref name="from"/> aus den Resten.</summary>
    private void WriteSlotResidue(Span<byte> slots, int[] slotOf, int from)
    {
        for (var i = from; i < Teams; i++)
            slots[i] = _slotResidue[i] switch
            {
                >= 0 and var club when club < slotOf.Length => (byte)slotOf[club],
                _ => OriginalImport.CupSlotEnd,
            };
    }
}
