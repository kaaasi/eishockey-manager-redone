using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Bytes der Poolsätze far:8253 (33 Byte je Platz), die das Remake nicht führt, aus dem zuletzt importierten Original-Stand: Reste
/// eines früheren Namens hinter dem Nullbyte (+0x00–0x11), Ausländerkennung (+0x13) und Zähler +0x19.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Name: Das Original setzt einen neuen Namen mit Kopieren bis zum Nullbyte ein; die Bytes dahinter bleiben vom
///   früheren Namen stehen (TAG01 Pool 31 und 110, FILE10, FILE12–FILE14). Der Export schreibt den Namen und dahinter den Rest des
///   importierten Satzes – das ist das Kopieren über den gelesenen Satz. [APPROX] Benennt das Remake einen Platz mehrmals um, steht
///   dahinter weiter der gelesene Rest, nicht der des Zwischennamens.</item>
/// <item>[ORIGINAL] +0x13 Ausländerkennung: Leser nur die Farbe der Kandidatenliste des Bundestrainers (Datei 0x3C603: ≠ 0 →
///   Farbe 3). Die Datenbank führt je Spieler Name[19] und das Ausländer-Byte (Vereinsdatenbank 0x04AE); ein aus der Datenbank kopierter
///   Satz trägt das Byte auf +0x13. Belegt: FILE01 nur die Ausländer des Managerkaders (Pool 102, 106), freie Poolplätze mit
///   Ausländernamen 0 (Pool 110, 130, 146 …). Kein direkter Schreiber im Spielcode; im Verlauf FILE52 Tag 1–8 nie geschrieben
///   (<c>docs/analyse/dosbox-debug.md</c> §4, 8253[3]+13). [APPROX] Remake-eigene Stände schreiben 0 (Kopie beim Spielstart nicht
///   nachgebaut).</item>
/// <item>Satz 0 ganz: [ORIGINAL] Das Spiel schreibt Tore eines Platzes ohne Spieler dem Poolindex 0 gut (TAG03–TAG08
///   +0x1B = 2, FILE36–FILE46): Tore des Vereinssatzes 0 auf dem ersten freien Managersatz (<see cref="CountVacantGoal"/>). Der
///   Export schreibt den gelesenen und so fortgezählten Satz.</item>
/// <item>[ORIGINAL] +0x19: Zähler der Nationalspieler (FILE19 1, FILE20 8 bei den 29 Nominierten); auf 0 gesetzt, wenn ein Platz
///   einen neuen Spieler bekommt (Datei 0x279AE Saisonende, 0x5B096 Poolaufbau). [APPROX] Das Remake zählt ihn nicht und setzt ihn
///   bei einem neuen Spieler des Platzes nicht zurück; der Export schreibt den gelesenen Wert.</item>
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
            e[0x13] = _poolResidue[i, 0x13];
            e[0x19] = _poolResidue[i, 0x19];
        }
    }
}
