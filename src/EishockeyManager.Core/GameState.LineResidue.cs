using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Reihenbyte +0x15 der Markt-Plätze (Satz 4) und des Nationalkaders (Satz 5) sowie der Preis +0x2C des Nationalkaders aus dem
/// importierten Stand.
/// </summary>
/// <remarks>
/// [ORIGINAL] Kaderplatz +0x15 = Teil (Bit 7) und Reihe + 1. Markt-Plätze und Plätze des Nationalkaders behalten es, auch wenn der
/// Spieler dort nicht aufgestellt ist (FILE26: Markt-Platz 7 = 0x82; FILE19: Nationalkader Platz 25 = 0x83, nicht in der
/// Aufstellung). Wer es dort schreibt, ist nicht belegt (der Markt-Platz entsteht in 0x42CB1 auf einem freien Platz, dessen Reste
/// bleiben, Transfer.MarketResidue.cs). [APPROX] Das Remake führt dort keine Reihe; der Import hält das Byte je Platz mit dem
/// Poolindex fest, der Export schreibt es, solange derselbe Spieler auf dem Platz steht und das Remake keine Reihe schreibt.
/// [APPROX] Ebenso der Preis +0x2C–0x2F eines Platzes im Nationalkader (FILE77, FILE78, A706, A706B, A706BN, A706N: freier Platz 7 =
/// 0x124F80, Rest eines früheren Spielers); das Remake führt dort keinen Preis, wer ihn schreibt, ist nicht gelesen.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Versatz im Block 5DC3 → (Poolindex +0x0F, Byte +0x15) der Sätze 4 und 5.</summary>
    private readonly Dictionary<int, (byte Pool, byte Line)> _lineResidue = [];

    /// <summary>Versatz im Block 5DC3 → (Poolindex +0x0F, Preis +0x2C) des Nationalkaders (Satz 5).</summary>
    private readonly Dictionary<int, (byte Pool, uint Price)> _nationalPriceResidue = [];

    /// <summary>Import: Reihenbyte der Markt-Plätze und des Nationalkaders festhalten.</summary>
    private void KeepLineResidue(ReadOnlySpan<byte> squad)
    {
        _lineResidue.Clear();
        for (var record = OriginalImport.MarketRecord; record <= OriginalImport.NationalRecord; record++)
            for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
            {
                var at = record * 0x618 + k * OriginalSaveGame.SquadSlotLength;
                if (at + OriginalSaveGame.SquadSlotLength <= squad.Length && squad[at + 0x15] != 0 && squad[at + 0x0F] != 0)
                    _lineResidue[at] = (squad[at + 0x0F], squad[at + 0x15]);
            }
        _nationalPriceResidue.Clear();
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var at = OriginalImport.NationalRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength;
            if (at + OriginalSaveGame.SquadSlotLength > squad.Length)
                continue;
            var price = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(squad[(at + 0x2C)..]);
            if (price != 0)
                _nationalPriceResidue[at] = (squad[at + 0x0F], price);
        }
    }

    /// <summary>Export: Reihenbyte zurückschreiben, wo derselbe Spieler steht und das Remake 0 schreibt.</summary>
    private void WriteLineResidue(Span<byte> squad)
    {
        foreach (var (at, (pool, line)) in _lineResidue)
            if (squad[at + 0x0F] == pool && squad[at + 0x15] == 0)
                squad[at + 0x15] = line;
        foreach (var (at, (pool, price)) in _nationalPriceResidue)
            if (squad[at + 0x0F] == pool && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(squad[(at + 0x2C)..]) == 0)
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(squad[(at + 0x2C)..], price);
    }
}
