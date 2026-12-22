namespace EishockeyManager.Core;

/// <summary>
/// A113: Liga-Spielplan der neuen Saison über die Satzfolge.
/// </summary>
public sealed partial class CompetitionModule
{
    /// <summary>
    /// Saisonwechsel nach <see cref="SeasonModule.AdvanceLeagueSlots"/>: Spielplan je Liga aus der festen Tabelle über die Satzfolge
    /// (<see cref="Schedule.ForSlots"/>, em.exe Datei 0x4E7C7).
    /// [APPROX] Das Original würfelt hier nichts. Das Remake zog bisher je Liga eine Mischung der Mitglieder aus
    /// <see cref="GameState.OriginalRandom"/> (für den festen Plan bedeutungslos); die Züge bleiben, damit die übrigen Spielverläufe (Liga,
    /// Pokale, Transfers) unverändert bleiben.
    /// </summary>
    internal void BuildLeagueSchedules()
    {
        foreach (var league in Enum.GetValues<League>())
        {
            var members = _game.LeagueClubs(league).Select(c => c.Index).ToList();
            for (var i = members.Count - 1; i > 0; i--)
                _game.OriginalRandom.Next(i + 1);
            _game.Schedules[league] = Schedule.ForSlots(_game.Seasons.LeagueSlots(league), rounds: 4);
        }
    }
}
