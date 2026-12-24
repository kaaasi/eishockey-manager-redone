namespace EishockeyManager.Core;

public sealed partial class MatchModule
{
    // Tore des Vereinssatzes 0 in einer Managerpaarung, die das Original einem freien Managersatz gutschreibt
    // (ScorerRegister).

    /// <summary>[ORIGINAL] DGROUP 0xE2A7, nach dem Programmstart 0 (siehe <see cref="ScorerRegister"/>).</summary>
    private readonly ScorerRegister _scorerRegister = new();

    /// <summary>Gemeinsamer Merker [0xE2A7] aller Paarungen (Torschütze 0x541D9).</summary>
    internal ScorerRegister ScorerRegister => _scorerRegister;

    /// <summary>
    /// Managersatz, dem 0x541D9 die Tore von <paramref name="club"/> gutschreibt, wenn der Verein keinen Manager hat: [ORIGINAL] der
    /// erste Satz m mit Feld 965B + 0x14 = Vereinssatz; die freien Sätze <see cref="GameState.Managers"/>.Count … 3 tragen 0, die Sätze 4/5
    /// 0xFD (<c>OriginalExport.Managers.cs</c>). Also nur der Verein auf Vereinssatz 0 und nur, wenn ein Satz 1–3 frei ist; null sonst.
    /// </summary>
    internal int? VacantScorerRecord(Club club)
    {
        if (_game.Managers.Count >= OriginalImport.MarketRecord || _game.Managers.Any(m => m.ClubIndex == club.Index))
            return null;
        var first = Enum.GetValues<League>()[0];
        var order = OriginalExport.LeagueOrder(_game, first);
        return order.Count > 0 && order[0] == club.Index ? _game.Managers.Count : null;
    }
}
