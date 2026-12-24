using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// [ORIGINAL] DGROUP 0xA88D + p: Heimverein der gezeichneten Anzeigereihe (Feld in <c>MatchDayTables.cs</c>,
    /// Regel in <c>GameState.MatchDayFields.cs</c>); 0xFF bleibt leer, 0 vor dem ersten Spieltagsablauf (Spielstart, Tageszähler 0x3B7 = 1 vor dem ersten Spiel) bleibt 0.
    /// </summary>
    private void ApplyShownRows(OriginalSaveGame save, int[] clubOf)
    {
        var rows = save.Block("A88D");
        for (var p = 0; p < rows.Length; p++)
            SetShownRowHome(p, rows[p] switch
            {
                0xFF => ShownRowEmpty,
                var slot when slot < clubOf.Length => clubOf[slot],
                _ => ShownRowEmpty,
            });
        if (rows.AsSpan().IndexOfAnyExcept((byte)0) < 0)
            for (var p = 0; p < rows.Length; p++)
                SetShownRowHome(p, ShownRowNeverSet);
    }

    /// <summary>
    /// [ORIGINAL] DGROUP 0x38B: Unterlegener des letzten DEB-Pokal-Endspiels, 0 vor dem ersten (Feld in CupsDeb.cs, Regel in
    /// GameState.MatchDayFields.cs).
    /// </summary>
    private void ApplyDebCupRunnerUp(OriginalSaveGame save, int[] clubOf)
    {
        var runnerUp = save.Block("038B")[0];
        DebCupRunnerUp = runnerUp == 0 || runnerUp >= clubOf.Length ? NoDebCupFinal : clubOf[runnerUp];
    }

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
            if (Cups.Schedules[league].Count == 0)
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

    /// <summary>
    /// Spielplan: feste Tabelle 0x4E7C7, Buchstabe = Platz in der Satzfolge der Liga (re-nachtrag.md §4). <see cref="Schedule.Rounds"/>
    /// ordnet nach Vereinsindex; über die Platznummern 0–11 gerechnet und auf die Vereine der Satzfolge abgebildet ergibt sich
    /// genau der Plan des Originals.
    /// </summary>
    private void ApplySchedules(int[] clubOf)
    {
        foreach (var league in Enum.GetValues<League>())
        {
            var slots = Enumerable.Range((int)league * ClubsPerLeague, ClubsPerLeague).Select(s => clubOf[s]).ToArray();
            Cups.Schedules[league] = Schedule.Rounds(Enumerable.Range(0, ClubsPerLeague).ToList(), rounds: 4)
                .Select(d => new MatchDay(d.Number, d.Matches.Select(p => (slots[p.Home], slots[p.Away])).ToList()))
                .ToList();
        }
    }

    /// <summary>
    /// Ersetzt die berechneten Ergebnisse eines Ligaspieltags durch die des HOK (Paarung k = Paarung k des Plans). Steht für den
    /// Spieltag in allen drei Ligen nur 0:0, hat das Original ihn nicht eingetragen (Stand mit vorgestelltem Tageszähler, FILE16A:
    /// die Tabellensätze 0x825A zählen dort 2 Spiele bei 43 Spieltagen); dann entfallen seine Ergebnisse, damit die Tabelle
    /// der des Originals gleicht. [APPROX] 18 Spiele 0:0 an einem Spieltag kommen im Spiel nicht vor.
    /// </summary>
    private void SubstituteLeagueResults(OriginalSaveGame save, int matchDay)
    {
        var block = save.Block("A0CB");
        if (Enum.GetValues<League>().All(l => block.AsSpan(OriginalImport.ResultsPerLeague * (int)l + 12 * (matchDay - 1), 12)
                .IndexOfAnyExcept((byte)0) < 0))
        {
            Cups.Results.RemoveAll(r => r.MatchDay == matchDay);
            return;
        }
        foreach (var (league, days) in Cups.Schedules)
        {
            if (matchDay > days.Count)
                continue;
            var matches = days[matchDay - 1].Matches;
            for (var k = 0; k < matches.Count; k++)
            {
                var (home, away) = matches[k];
                var index = Cups.Results.FindIndex(r => r.League == league && r.MatchDay == matchDay && r.Home == home && r.Away == away);
                if (index < 0)
                    throw new InvalidOperationException($"Ergebnis {league} Spieltag {matchDay} Paarung {k} fehlt.");
                var (hg, ag) = OriginalImport.LeagueResult(save, league, matchDay, k);
                Cups.Results[index] = Cups.Results[index] with { HomeGoals = hg, AwayGoals = ag };
            }
        }
    }
}
