using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Platzliste DGROUP 0x5CCB je Liga aus dem HOK (Vereinsindizes des Remakes) mit der Zahl der Spieltage, nach denen sie gilt.
    /// Gilt nur in der Saison <see cref="_importedPlaceListSeason"/>.
    /// </summary>
    private Dictionary<int, List<int>> _importedPlaceList = [];

    /// <summary>Gespielte Spieltage je Liga beim Import (nächster Spieltag DGROUP 0x7A9 − 1), zu <see cref="_importedPlaceList"/>.</summary>
    private Dictionary<int, int> _importedPlaceListPlayed = [];

    private int _importedPlaceListSeason;

    /// <summary>
    /// Platzliste aus dem Import und die Zahl der Spieltage, nach denen sie gilt (<see cref="LeagueTable"/>), oder null.
    /// [ORIGINAL] em.exe behält die Platzliste 0x5CCB über den Saisonwechsel und sortiert sie nach jedem Spieltag mit dem
    /// Tauschverfahren 0x50B45 (Ausgangsreihenfolge = Liste des Vortags). Vor dem ersten Spieltag ist sie die Abschlusstabelle der
    /// Vorsaison nach Auf- und Abstieg; der Import führt keine Vorsaison (<c>History</c> N) und übernimmt sie deshalb. FILE85
    /// (10.09.1994): 1. Liga KREFELDER EV, EC HEDOS MÜNCHEN, ESV KAUFBEUREN, … – vorher ordnete das Remake nach dem Vereinsindex
    /// (EISBÄREN BERLIN vorn). Nach gespielten Spieltagen hängt die Folge gleichstehender Vereine von der Ausgangsreihenfolge ab,
    /// die das HOK nicht führt (Modus „nur Fahne“ mischt die Ligen beim Programmstart, NewGame.StartOrder): FILE31 (nach dem ersten
    /// Spieltag) Plätze 7/8 = Verein 2 vor 3 wie die Liste von FILE30 – vorher ordnete das Remake nach dem Vereinsindex getauscht.
    /// Die Tabelle sortiert deshalb ab der Liste des Imports weiter.
    /// </summary>
    internal (IReadOnlyList<int> Order, int Played)? ImportedPlaceList(League league) =>
        Season == _importedPlaceListSeason && _importedPlaceList.TryGetValue((int)league, out var list)
            ? (list, _importedPlaceListPlayed.GetValueOrDefault((int)league))
            : null;

    /// <summary>Übernimmt die Platzliste 0x5CCB (Liga · 12 + Platz, Vereinssatz des Originals; Abbildung <paramref name="clubOf"/>) je Liga.</summary>
    private void ApplyStartPlaces(OriginalSaveGame save, int[] clubOf)
    {
        _importedPlaceList = [];
        _importedPlaceListPlayed = [];
        _importedPlaceListSeason = Season;
        var places = save.Block("5CCB");
        foreach (var league in Enum.GetValues<League>())
        {
            if (Schedules[league].Count == 0)
                continue;
            var members = LeagueClubs(league).Select(c => c.Index).ToHashSet();
            var list = new List<int>();
            for (var i = 0; i < ClubsPerLeague; i++)
                if (places[(int)league * ClubsPerLeague + i] is var slot && slot < clubOf.Length && clubOf[slot] is var club
                    && members.Contains(club) && !list.Contains(club))
                    list.Add(club);
            if (list.Count != members.Count)
                continue;
            _importedPlaceList[(int)league] = list;
            _importedPlaceListPlayed[(int)league] = Math.Max(0, OriginalImport.NextMatchDay(save, league) - 1);
        }
    }
}
