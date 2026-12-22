namespace EishockeyManager.Core;

/// <summary>
/// A113: Liga-Spielplan der neuen Saison über die Satzfolge.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Saisonwechsel nach <see cref="AdvanceLeagueSlots"/>: Spielplan je Liga aus der festen Tabelle über die Satzfolge
    /// (<see cref="Schedule.ForSlots"/>, em.exe Datei 0x4E7C7). [ORIGINAL] Ohne Zufall (Mitschnitt FILE84 Tag 1: kein Zug zwischen
    /// Saisonende 0x26F20 und neuen Namen 0x5ACA0).
    /// </summary>
    private void BuildLeagueSchedules()
    {
        foreach (var league in Enum.GetValues<League>())
            Schedules[league] = Schedule.ForSlots(LeagueSlots(league), rounds: 4);
    }
}
