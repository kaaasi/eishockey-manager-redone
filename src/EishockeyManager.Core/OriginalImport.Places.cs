using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Platzliste DGROUP 0x5CCB je Liga aus einem HOK, das vor dem ersten Ligaspieltag gesichert ist (Vereinsindizes des Remakes),
    /// sonst leer. Gilt nur in der Saison <see cref="_importedPlaceListSeason"/>.
    /// </summary>
    private Dictionary<int, List<int>> _importedPlaceList = [];

    private int _importedPlaceListSeason;

    /// <summary>
    /// Ausgangsreihenfolge der Tabelle aus dem Import (<see cref="LeagueTable"/>, Gleichstand vor dem ersten Spieltag) oder null.
    /// [ORIGINAL] em.exe behält die Platzliste 0x5CCB über den Saisonwechsel und sortiert sie nach jedem Spieltag mit dem
    /// Tauschverfahren 0x50B45 (Ausgangsreihenfolge = Liste des Vortags). Vor dem ersten Spieltag ist sie die Abschlusstabelle der
    /// Vorsaison nach Auf- und Abstieg; der Import führt keine Vorsaison (<c>History</c> N) und übernimmt sie deshalb. FILE85
    /// (10.09.1994): 1. Liga KREFELDER EV, EC HEDOS MÜNCHEN, ESV KAUFBEUREN, … – vorher ordnete das Remake nach dem Vereinsindex
    /// (EISBÄREN BERLIN vorn).
    /// </summary>
    internal IReadOnlyList<int>? ImportedPlaceList(League league) =>
        Season == _importedPlaceListSeason && _importedPlaceList.TryGetValue((int)league, out var list) ? list : null;

    /// <summary>
    /// Übernimmt die Platzliste 0x5CCB (Liga · 12 + Platz, Vereinssatz des Originals; Abbildung <paramref name="clubOf"/>) je Liga,
    /// deren nächster Spieltag (DGROUP 0x7A9) der erste ist. Ein Stand mit gespielten Ligaspieltagen braucht sie nicht: Die Tabelle
    /// folgt dort den übernommenen Ergebnissen.
    /// </summary>
    private void ApplyStartPlaces(OriginalSaveGame save, int[] clubOf)
    {
        _importedPlaceList = [];
        _importedPlaceListSeason = Season;
        var places = save.Block("5CCB");
        foreach (var league in Enum.GetValues<League>())
        {
            if (Schedules[league].Count == 0 || OriginalImport.NextMatchDay(save, league) != 1)
                continue;
            var members = LeagueClubs(league).Select(c => c.Index).ToHashSet();
            var list = new List<int>();
            for (var i = 0; i < ClubsPerLeague; i++)
                if (places[(int)league * ClubsPerLeague + i] is var slot && slot < clubOf.Length && clubOf[slot] is var club
                    && members.Contains(club) && !list.Contains(club))
                    list.Add(club);
            if (list.Count == members.Count)
                _importedPlaceList[(int)league] = list;
        }
    }
}
