namespace EishockeyManager.Core;

/// <summary>Teamwerte eines Nationalteams zum Anzeigen: gespeicherte Vereinsfelder oder die aktuelle Aufstellung des Bundestrainers.</summary>
public static partial class MatchEngine
{
    /// <summary>Kondition und Technik aus <paramref name="ratings"/> (Vereinsfelder 0x18–0x1B), Form und Tagesform aus dem Vereinsplatz.</summary>
    internal static (PartValues Defense, PartValues Attack, int DayForm) StoredNationValues(Club team, (int Cd, int Td, int Ca, int Ta) ratings)
    {
        var loaded = TeamValuesOf(team);
        return (new PartValues(ratings.Cd, ratings.Td, loaded.DefenseForm), new PartValues(ratings.Ca, ratings.Ta, loaded.AttackForm), loaded.DayForm);
    }

    /// <summary>
    /// Werte, die 0x952C(5, 0) aus <paramref name="lineup"/> in die Vereinsfelder schriebe (Neuzählung wie <see cref="NationLineupValues"/>),
    /// ohne sie zu speichern.
    /// </summary>
    internal static (PartValues Defense, PartValues Attack, int DayForm) ShownNationValues(Club team, Lineup lineup, Tactics fields)
    {
        var squad = LineupSquad(lineup);
        CountOutsideMatch(squad, fields);
        var (defense, attack, _) = ManagedTeamValues(squad);
        return (defense, attack, TeamValuesOf(team).DayForm);
    }
}
