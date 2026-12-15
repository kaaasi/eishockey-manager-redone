using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Kaderplätze ohne Spieler (+0x0F = 0) der Managersätze 0–3 (DGROUP 0x5DC3 + 0x618 · Satz + 0x34 · Platz) aus dem zuletzt
/// importierten Original-Stand.
/// </summary>
/// <remarks>
/// [ORIGINAL] Das Spiel schreibt Tore auch Plätzen ohne Spieler gut: im Verlauf FILE52 (ein Manager) zählt Satz 1 Platz 18 an Tag 8
/// +0x03 und den Vereinswert +0x22 auf 1, ebenso FILE36–FILE46 Satz 1 Platz 16, 17, 20 (Gutschrift im Spieltag 0x0A3F7/0x1093B,
/// <c>docs/analyse/dosbox-debug.md</c> §4). [APPROX] Das Remake zählt dort nicht und rückt die Reste beim Freigeben eines Platzes
/// (0x425B6) nicht nach; der Export schreibt auf Plätze, die in Remake und Import frei sind, die gelesenen Bytes.
/// </remarks>
public sealed partial class GameState
{
    private const int SquadResidueRecords = 4;

    /// <summary>Kadersätze 0–3 des importierten Stands; nur gültig mit <see cref="_poolResidueKept"/>.</summary>
    private readonly byte[] _squadResidue = new byte[SquadResidueRecords * 0x618];

    /// <summary>Import: Kadersätze 0–3 des Originals festhalten (Block 5DC3).</summary>
    internal void KeepSquadResidue(ReadOnlySpan<byte> squad) => squad[.._squadResidue.Length].CopyTo(_squadResidue);

    /// <summary>Export: freie Plätze, die auch im importierten Stand frei waren, mit dessen Bytes füllen.</summary>
    internal void WriteSquadResidue(Span<byte> squad)
    {
        if (!_poolResidueKept)
            return;
        for (var at = 0; at < _squadResidue.Length; at += OriginalSaveGame.SquadSlotLength)
        {
            if (at % 0x618 + OriginalSaveGame.SquadSlotLength > 0x618)
                continue;
            if (squad[at + 0x0F] != 0 || _squadResidue[at + 0x0F] != 0 || squad.Slice(at, OriginalSaveGame.SquadSlotLength).ContainsAnyExcept((byte)0))
                continue;
            _squadResidue.AsSpan(at, OriginalSaveGame.SquadSlotLength).CopyTo(squad[at..]);
        }
    }
}
