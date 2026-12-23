using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Bytes der Poolsätze far:8253 (33 Byte je Platz), die das Remake nicht führt, aus dem zuletzt importierten Original-Stand: Reste
/// eines früheren Namens hinter dem Nullbyte (+0x00–0x11) und Satz 0. Ausländerkennung (+0x13) und Länderspiele (+0x19) führt der
/// Spieler (<see cref="Player.IsForeigner"/>, <see cref="Player.Caps"/>); der Export schreibt sie von dort.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Name: Das Original setzt einen neuen Namen mit Kopieren bis zum Nullbyte ein; die Bytes dahinter bleiben vom
///   früheren Namen stehen (TAG01 Pool 31 und 110, FILE10, FILE12–FILE14). Der Export schreibt den Namen und dahinter den Rest des
///   importierten Satzes – das ist das Kopieren über den gelesenen Satz. [APPROX] Benennt das Remake einen Platz mehrmals um, steht
///   dahinter weiter der gelesene Rest, nicht der des Zwischennamens.</item>
/// <item>Satz 0 ganz: [ORIGINAL] Das Spiel schreibt Tore eines Platzes ohne Spieler dem Poolindex 0 gut (TAG03–TAG08
///   +0x1B = 2, FILE36–FILE46): Tore des Vereinssatzes 0 auf dem ersten freien Managersatz (<see cref="CountVacantGoal"/>). Der
///   Export schreibt den gelesenen und so fortgezählten Satz.</item>
/// </list>
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Poolsätze des importierten Stands (Platz × Byte); nur gültig mit <see cref="_poolResidueKept"/>.</summary>
    private readonly byte[,] _poolResidue = new byte[TransferPoolRules.Size, OriginalSaveGame.PoolRecordLength];

    /// <summary>Stammt der Spielstand aus einem Original-Stand (Import)? Remake-eigene Stände haben keine Reste.</summary>
    private bool _poolResidueKept;

    /// <summary>Import: Poolsätze des Originals festhalten (Block far:8253).</summary>
    internal void KeepPoolResidue(ReadOnlySpan<byte> pool)
    {
        for (var i = 0; i < TransferPoolRules.Size; i++)
            for (var b = 0; b < OriginalSaveGame.PoolRecordLength; b++)
                _poolResidue[i, b] = pool[i * OriginalSaveGame.PoolRecordLength + b];
        _poolResidueKept = true;
    }

    /// <summary>Byte <paramref name="offset"/> des Poolsatzes <paramref name="index"/> im importierten Stand, ohne Import 0.</summary>
    internal byte KeptPoolByte(int index, int offset) => _poolResidueKept ? _poolResidue[index, offset] : (byte)0;

    /// <summary>Export: Reste in die geschriebenen Poolsätze eintragen (nach Namen und Werten, siehe Klasse).</summary>
    internal void WritePoolResidue(Span<byte> pool)
    {
        if (!_poolResidueKept)
            return;
        // Satz 0 gehört keinem Spieler (Platz ohne Spieler: Poolindex 0); das Original zählt dort Tore, die 0x541D9 einem Platz ohne
        // Spieler gutschreibt (Verlauf FILE52 Tag 3, docs/analyse/dosbox-debug.md §4, 8253[0]+1B; CountVacantGoal).
        for (var b = 0; b < OriginalSaveGame.PoolRecordLength; b++)
            pool[b] = _poolResidue[0, b];
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            var e = pool.Slice(i * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
            var end = e[..0x12].IndexOf((byte)0);
            for (var b = end + 1; end >= 0 && b < 0x12; b++)
                e[b] = _poolResidue[i, b];
        }
    }
}
