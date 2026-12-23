using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Tore des Vereinssatzes 0 in einer Managerpaarung, die das Original einem freien Managersatz gutschreibt
/// (<see cref="ScorerRegister"/>).
/// </summary>
public sealed partial class GameState
{
    /// <summary>[ORIGINAL] DGROUP 0xE2A7, nach dem Programmstart 0 (siehe <see cref="ScorerRegister"/>).</summary>
    private readonly ScorerRegister _scorerRegister = new();

    /// <summary>Gemeinsamer Merker [0xE2A7] aller Paarungen (Torschütze 0x541D9).</summary>
    internal ScorerRegister ScorerRegister => _scorerRegister;

    /// <summary>
    /// Managersatz, dem 0x541D9 die Tore von <paramref name="club"/> gutschreibt, wenn der Verein keinen Manager hat: [ORIGINAL] der
    /// erste Satz m mit Feld 965B + 0x14 = Vereinssatz; die freien Sätze <see cref="Managers"/>.Count … 3 tragen 0, die Sätze 4/5
    /// 0xFD (<c>OriginalExport.Managers.cs</c>). Also nur der Verein auf Vereinssatz 0 und nur, wenn ein Satz 1–3 frei ist; null sonst.
    /// </summary>
    internal int? VacantScorerRecord(Club club)
    {
        if (Managers.Count >= OriginalImport.MarketRecord || Managers.Any(m => m.ClubIndex == club.Index))
            return null;
        var first = Enum.GetValues<League>()[0];
        var order = OriginalExport.LeagueOrder(this, first);
        return order.Count > 0 && order[0] == club.Index ? Managers.Count : null;
    }

    /// <summary>
    /// Tor auf dem freien Managersatz <paramref name="goal"/>.Record, Kaderplatz [0xE2A7]. [ORIGINAL] Datei 0x542AC–0x54333: Kaderplatz
    /// +0x22 (Wort) und +0x03 je Wettbewerb (Grenze 0xFF), in Wettbewerb 0 auch Poolsatz +0x1B des Platzes (Grenze 0xFF); der Platz
    /// hat keinen Spieler (+0x0F = 0), es zählt also Poolsatz 0. Geschrieben in die Reste des importierten Stands
    /// (<see cref="_squadResidue"/>, <see cref="_poolResidue"/>), die der Export auf freie Plätze bzw. Poolsatz 0 schreibt.
    /// [APPROX] Ohne importierten Stand (Spielstart im Remake) zählt nichts; ein freier Satz mit Spielerresten zählt wie ein leerer.
    /// </summary>
    internal void CountVacantGoal(VacantGoal goal, CompetitionSlot competition)
    {
        if (!_poolResidueKept || goal.Record >= SquadResidueRecords || goal.Slot is < 0 or >= OriginalSaveGame.SquadSlotsPerManager)
            return;
        var at = goal.Record * 0x618 + goal.Slot * OriginalSaveGame.SquadSlotLength;
        var c = (int)competition;
        var pool = _squadResidue[at + 0x0F];
        if (competition == CompetitionSlot.League && _poolResidue[pool, 0x1B] < 0xFF)
            _poolResidue[pool, 0x1B]++;
        var word = at + 0x22 + 2 * c;
        var value = _squadResidue[word] | (_squadResidue[word + 1] << 8);
        if (value < 0xFF)
        {
            value++;
            _squadResidue[word] = (byte)value;
            _squadResidue[word + 1] = (byte)(value >> 8);
        }
        if (_squadResidue[at + 0x03 + c] < 0xFF)
            _squadResidue[at + 0x03 + c]++;
    }
}
