using System.Runtime.CompilerServices;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Strafbanksätze der Managervereine DGROUP 0xD095 + 6 · Manager + 3 · Platz, soweit sie auf leere Kaderplätze wirken: +1 „eingesetzt“
/// (0xD096) und +2 Kaderplatz + 1 (0xD097) des zuletzt eingetragenen Spielers.
/// </summary>
/// <remarks>
/// [ORIGINAL] Eine Strafe trägt nur einen Feldspieler ein (Datei 0x35B73–0x35BF6); für einen Torhüter oder ohne Spieler (0x378C5 = 100)
/// läuft die Zeit auf der Strafbank ohne Eintrag. 0x35691 prüft das beim Freiwerden nicht (Datei 0x35733–0x3579A): Mit Kaderplatz + 1
/// = 0 schreibt es auf Platz −1 des Managersatzes, also auf den 30. Platz (Index 29) des Satzes davor: +0x0A = altes 0xD096, +0x09 Bit 0
/// und +0x0D gelöscht. Danach ist 0xD097 = 0, und bei Platz 0 wird der Satz von Platz 1 dorthin kopiert, ohne ihn zu löschen
/// (Datei 0x357B8–0x35806; ebenso beim Nachrücken Datei 0x3563A–0x35686). Beleg: Verlauf FILE84 Tag 4, zwei Freigaben ohne Eintrag bei
/// Manager 1 (die einzigen der Verläufe FILE52 Tag 1–8 und FILE84 Tag 2–5) → Satz 0 Platz 29 +0x0A = 1; ebenso FILE77, FILE78, A706.
/// Die Sätze stehen nicht im Spielstand und sind nach dem Programmstart 0; das Remake führt sie deshalb je Spiel im Speicher, ein
/// geladener Stand beginnt mit 0.
/// [ABWEICHUNG] Bei Manager 0 liegt Platz −1 vor den Kadersätzen (DGROUP 0x5D98, 0x5D99 und 0x5D9C) in den Paarungen der Oberliga des
/// Spieltags (0x5D7B + 24): Das Original überschreibt dort Vereine laufender Paarungen. Das Remake lässt sie stehen.
/// [APPROX] Steht auf dem 30. Platz ein Spieler (nur nach einer Rückkehr bei 29 Spielern), schreibt das Original auf ihn; das Remake nicht.
/// </remarks>
internal sealed class PenaltyBoxRecord
{
    private static readonly ConditionalWeakTable<GameState, PenaltyBoxRecord?[]> Records = new();

    private readonly GameState _game;
    private readonly int _manager;
    private readonly bool[] _entered = new bool[2];
    private readonly bool[] _dressed = new bool[2];

    private PenaltyBoxRecord(GameState game, int manager) => (_game, _manager) = (game, manager);

    /// <summary>Satz von Manager <paramref name="manager"/> (0–3) im laufenden Spiel.</summary>
    internal static PenaltyBoxRecord Of(GameState game, int manager) =>
        Records.GetValue(game, _ => new PenaltyBoxRecord?[OriginalImport.MarketRecord])[manager] ??= new PenaltyBoxRecord(game, manager);

    /// <summary>Programmstart bzw. Import: alle Sätze 0.</summary>
    internal static void Reset(GameState game) => Records.Remove(game);

    /// <summary>Feldspieler auf Platz <paramref name="slot"/> eingetragen (bis dahin eingesetzt, Datei 0x35BAB–0x35BD4).</summary>
    internal void Enter(int slot) => (_entered[slot], _dressed[slot]) = (true, true);

    /// <summary>Freiwerden von Platz <paramref name="slot"/> (0x35691).</summary>
    internal void Return(int slot)
    {
        if (!_entered[slot] && _manager > 0)
            _game.WriteBeforeFirstSlot(_manager, _dressed[slot]);
        _entered[slot] = false;
        if (slot == 0)
            MoveUp();
    }

    /// <summary>Satz von Platz 1 nach Platz 0 kopieren; Platz 1 bleibt stehen.</summary>
    internal void MoveUp() => (_entered[0], _dressed[0]) = (_entered[1], _dressed[1]);

    /// <summary>Tagesende: noch eingetragene Spieler wieder eingesetzt, 0xD097 = 0 (Datei 0x550DE–0x55194).</summary>
    internal void EndDay() => Array.Clear(_entered);
}

public sealed partial class GameState
{
    /// <summary>
    /// 0x35691 auf Platz −1 des Satzes <paramref name="manager"/> = 30. Platz des Satzes davor (<see cref="PenaltyBoxRecord"/>), in die
    /// Reste des importierten Stands (<see cref="_squadResidue"/>), die der Export auf freie Plätze schreibt.
    /// </summary>
    internal void WriteBeforeFirstSlot(int manager, bool dressed)
    {
        var at = manager * 0x618 - OriginalSaveGame.SquadSlotLength;
        if (!_poolResidueKept || _squadResidue[at + 0x0F] != 0)
            return;
        _squadResidue[at + 0x0A] = (byte)(dressed ? 1 : 0);
        _squadResidue[at + 0x09] &= 0xFE;
        _squadResidue[at + 0x0D] = 0;
    }
}
