using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Eine Zeile der Stärken-Tabelle.</summary>
public sealed record StrengthRow(Club Club, int Condition, int Technique, int Form, int Average, int Sum, int Trend);

/// <summary>
/// Stärken der Vereine einer Liga oder der Länderteams (Hauptmenü → Stärken).
/// </summary>
/// <remarks>
/// [ORIGINAL] em.exe Datei 0x51206: Je Verein Kondition (Vereinsfeld 0x18/0x19), Technik (0x1A/0x1B) und Form
/// (0x1C/0x1D) für Abwehr bzw. Sturm. „Gesamt“ zeigt das Mittel aus Abwehr und Sturm, „Abwehr“/„Sturm“ den
/// jeweiligen Wert; jede Spalte auf 0–99 begrenzt (0x120:0x52). „Mittel“ = (Kondition + Technik + Form) / 3 der
/// ungerundeten Summen. Sortiert absteigend nach dieser Summe (stabil in Datenbankreihenfolge).
/// Belegt am Video (13:18): Russland Gesamt 99 99 51 → Mittel 85, Kanada 98 93 53 → 81.
/// <list type="bullet">
/// <item>[ORIGINAL] Gelesen werden die Vereinsfelder 0x18 + k (Kondition, Datei 0x5149A), 0x1A + k (Technik, 0x514BD) und
///   0x1C + k (Form, 0x514E3) für k = 0 (Abwehr), 1 (Sturm), der Trendbalken aus Vereinsfeld 0x17 (Tagesform, 0x51900) –
/// keine Spielerwerte (A200, A201; <c>docs/spielberechnung.md</c> §21).</item>
/// <item>Computervereine: [ORIGINAL] Teamwerte des Laders 0x2EF1B samt Wanderung 0x9D1B (<see cref="MatchEngine.ClubFieldValues"/>,
///   dieselben Werte wie in der Minutenrechnung).</item>
/// <item>Managervereine: [ORIGINAL] 0x952C schreibt die Felder 0x18–0x1D im Tageslauf 0x54F9C–0x54FBF für jeden Manager aus
///   Reihe 0–2 der Aufstellung (<see cref="MatchEngine.LineupTeamValues"/>), ebenso beim Öffnen der Stärken für alle Manager und den
///   Bundestrainer (Datei 0x5121C–0x5123A, Nachbildung <c>b29_staerken.py</c>), daher die aktuelle Aufstellung. [APPROX] Ohne Aufstellung die
///   Felder des Laders.</item>
/// <item>Länderteams: Kondition und Technik aus <see cref="NationalModule.NationalRatings"/> (DGROUP 0x4C4E, Deutschland vor der
///   WM neu ausgewürfelt), Form und Tagesform aus den Feldern des Vereinsplatzes (<see cref="NationalModule.NationalTeamValues"/>).
///   Land des Bundestrainers: dieselben Felder, geschrieben von 0x952C aus seiner Aufstellung (A009,
///   <c>NationalModule.UpdateNationalTeamValues</c>); in der Stärketabelle beim Öffnen neu gerechnet (Datei 0x5122A). [ABWEICHUNG] Das
///   Original speichert die Werte dabei; hier zeigt der Bildschirm sie nur, weil Öffnen keinen Spielzustand ändert.</item>
/// <item>[ORIGINAL] Vor dem ersten Spiel: die Werte des Laders 0x2EF1B, der beim Programmstart läuft (Datei 0x439BB vor 0x43A61);
///   das Remake zieht sie in <see cref="NewGame.Create"/> (<see cref="MatchEngine.LoadTeamValues(GameState)"/>). DOSBox
///   <c>nur-weltkugel/27</c> zeigt vor dem ersten WM-Spiel Form 46 … 54 (Abweichung B29/A700, Probe
///   <c>StrengthBalanceFaceScreenTests.Strength_BeforeFirstMatch_ShowsLoadedForm</c>). Nur Aufbauten ohne
///   <see cref="NewGame.Create"/> zeigen bis zum ersten Bedarf Streuung 0, Form und Tagesform 50
///   (<see cref="MatchEngine.TeamValuesOf"/>).</item>
/// </list>
/// </remarks>
public static class StrengthTable
{
    /// <summary>
    /// Zeilen der Stärken-Ansicht absteigend nach Summe. Mit <paramref name="exchangeSort"/> wie das Original (Datei 0x51429–0x515A1):
    /// Liste in der Folge von <paramref name="clubs"/> (dort die Satzfolge), dann für jede Stelle i jede spätere Stelle j: größere
    /// Summe → tauschen; bei Gleichstand nicht stabil (FILE85 Oberliga: ESC WOLFSBURG vor EC KASSEL, beide 45). Ohne den Schalter
    /// stabil nach der Folge von <paramref name="clubs"/>. <paramref name="currentCoachLineup"/>: Land des Bundestrainers aus seiner aktuellen
    /// Aufstellung statt aus den gespeicherten Feldern (Bildschirm „Stärken“).
    /// </summary>
    public static IReadOnlyList<StrengthRow> Compute(GameState game, IEnumerable<Club> clubs, StrengthView view, bool exchangeSort = false,
        bool currentCoachLineup = false)
    {
        var rows = new List<(StrengthRow Row, int Order)>();
        var order = 0;
        foreach (var club in clubs)
        {
            var (defense, attack) = (currentCoachLineup ? CoachValues(game, club) : null) ?? FieldValues(game, club);
            var parts = view switch
            {
                StrengthView.Abwehr => new[] { defense },
                StrengthView.Sturm => [attack],
                _ => [defense, attack],
            };
            var div = parts.Length;
            int Sum(Func<(double C, double T, double F), double> f) => (int)parts.Sum(f);
            var c = Sum(p => p.C);
            var t = Sum(p => p.T);
            var f = Sum(p => p.F);
            var sum = c + t + f;
            // [ORIGINAL] Trendbalken = Vereinsfeld 0x17 (Datei 0x51900), begrenzt wie 0x4F527 auf 47 … 53.
            var trend = Math.Clamp(MatchEngine.TeamValuesOf(club).DayForm, MatchEngine.DayFormMin, MatchEngine.DayFormMax);
            rows.Add((new StrengthRow(club, Clamp(c / div), Clamp(t / div), Clamp(f / div), sum / 3 / div, sum, trend), order++));
        }
        if (!exchangeSort)
            return rows.OrderByDescending(r => r.Row.Sum).ThenBy(r => r.Order).Select(r => r.Row).ToList();
        var list = rows.Select(r => r.Row).ToArray();
        for (var i = 0; i < list.Length - 1; i++)
            for (var j = i + 1; j < list.Length; j++)
                if (list[i].Sum < list[j].Sum)
                    (list[i], list[j]) = (list[j], list[i]);
        return list;
    }

    private static int Clamp(int v) => Math.Clamp(v, 0, 99);

    /// <summary>
    /// [ORIGINAL] 0x952C(5, 0) beim Öffnen (Datei 0x5122A–0x51236): Werte des Bundestrainers aus seiner aktuellen Aufstellung; <c>null</c> für
    /// jedes andere Team. Bedingungen wie <c>NationalModule.UpdateNationalTeamValues</c>.
    /// </summary>
    private static ((double C, double T, double F) Defense, (double C, double T, double F) Attack)? CoachValues(GameState game, Club club)
    {
        if (game.National.NationalCoach is not { Nation: NationalTeams.Germany, Squad.Count: > 0 } coach || coach.Nation != club.Index)
            return null;
        var (d, a) = MatchEngine.NationLineupValues(coach.TeamValueFormation(), game.National.NationFieldTactics(coach.Nation));
        return ((d.Condition, d.Technique, d.Form), (a.Condition, a.Technique, a.Form));
    }

    /// <summary>
    /// (Kondition, Technik, Form) für Abwehr und Sturm aus den Vereinsfeldern 0x18–0x1D – wie die Stärketabelle
    /// (<see cref="Compute"/>) und für die Finanzen (Zuschauer <c>SpectatorRules.Strength</c>, Datei 0x4D316).
    /// </summary>
    public static ((double C, double T, double F) Defense, (double C, double T, double F) Attack) TeamValues(GameState game, Club club) => FieldValues(game, club);

    /// <summary>(Kondition, Technik, Form) für Abwehr und Sturm aus den Vereinsfeldern 0x18–0x1D (siehe Klassenbeschreibung).</summary>
    private static ((double C, double T, double F) Defense, (double C, double T, double F) Attack) FieldValues(GameState game, Club club)
    {
        if (club.Index is >= NationalTeams.First and <= NationalTeams.Last)
        {
            // A009: [ORIGINAL] Auch das Land des Bundestrainers zeigt die gespeicherten Felder
            // 0x18–0x1D, die 0x952C mit Manager 5 aus dessen Aufstellung schreibt (NationalModule.UpdateNationalTeamValues), nicht
            // die aktuelle Aufstellung (Datei 0x5149A–0x514E3 liest nur die Vereinsfelder).
            return Of(game.National.NationalTeamValuesOf(club));
        }
        if (game.Seasons.IsClubActivelyManaged(club.Index) && club.Lineup.Count > 0)
            return Of(MatchEngine.ClubLineupTeamValues(club));
        var (defense, attack) = MatchEngine.ClubFieldValues(club);
        return ((defense.Condition, defense.Technique, defense.Form), (attack.Condition, attack.Technique, attack.Form));

        static ((double, double, double), (double, double, double)) Of((PartValues D, PartValues A, int) v) =>
            ((v.D.Condition, v.D.Technique, v.D.Form), (v.A.Condition, v.A.Technique, v.A.Form));
    }
}
