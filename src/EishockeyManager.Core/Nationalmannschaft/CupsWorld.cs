using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Spielwerte der zwölf Nationalmannschaften (Datenbank 52–63) aus em.exe.
/// </summary>
/// <remarks>
/// [ORIGINAL] DGROUP 0x4C4E: je Land vier Bytes Kondition Abwehr, Technik Abwehr, Kondition Sturm, Technik Sturm,
/// vom Lader um 2 vermindert (Datei 0x2EFDE ff.); die Datenbankwerte der Nationalteams wirken nicht.
/// Belegt am Video „Stärken Länderteams – Gesamt“ (13:18), dessen Spalten das Mittel aus Abwehr und Sturm zeigen
/// (Bildschirm 0x51206, auf 99 begrenzt): Russland Kondition 99 / Technik 99, Kanada 98 / 93, Schweden 91 / 99,
/// Deutschland 88 / 91.
/// </remarks>
public static class NationalTeamRatings
{
    private static readonly byte[] Raw =
    [
        99, 105, 104, 108, 97, 102, 90, 100, 98, 93, 103, 98, 92, 92, 97, 95, 86, 93, 95, 93, 89, 91, 84, 96,
        90, 87, 80, 80, 69, 73, 84, 88, 89, 87, 92, 88, 73, 84, 75, 78, 82, 84, 66, 82, 102, 99, 94, 97,
    ];

    /// <summary>Kondition und Technik von Abwehr und Sturm der Nationalmannschaft <paramref name="club"/> (52–63).</summary>
    public static (int ConditionDefense, int TechniqueDefense, int ConditionAttack, int TechniqueAttack) Of(int club)
    {
        var i = club - NationalTeams.First;
        if ((uint)i >= 12)
            throw new ArgumentOutOfRangeException(nameof(club));
        return (Raw[4 * i] - 2, Raw[4 * i + 1] - 2, Raw[4 * i + 2] - 2, Raw[4 * i + 3] - 2);
    }

    /// <summary>Kondition und Technik als Mittel aus Abwehr und Sturm (ungerundet, über 99 möglich).</summary>
    public static (double Condition, double Technique) Average(int club)
    {
        var (cd, td, ca, ta) = Of(club);
        return ((cd + ca) / 2.0, (td + ta) / 2.0);
    }
}

/// <summary>
/// Weltmeisterschaft: zwei Gruppen à sechs Länder (jeder gegen jeden), danach Viertelfinale, Halbfinale und
/// Platzierungsspiele. Acht Termine vom 14. bis 28. April, nach der Vereinssaison.
/// </summary>
/// <remarks>
/// Belege aus em.exe (Datei 0x30E7B, Zähler DGROUP 0x7AE):
/// <list type="bullet">
/// <item>[ORIGINAL] Gruppen 0x30427 (Wettbewerb 0): Gruppe g = sechs aufeinanderfolgende Nationalteams ab DGROUP 0x6AD + 6g;
///   Spielplan „abcdef / dafcbe / afcebd / cafbed / eabcdf“ (<see cref="CupGroup"/>), Termine 1–5.</item>
/// <item>[ORIGINAL] Nach dem fünften Termin Viertelfinale (0x30F8B): k-ter der Gruppe 1 gegen (5−k)-ten der Gruppe 2,
///   Gruppe 1 mit Heimrecht – A1–B4, A2–B3, A3–B2, A4–B1.</item>
/// <item>[ORIGINAL] Nach jedem K.-o.-Termin steht der Sieger vorn; Weiterverteilung nach DGROUP 0x12C
///   (9, 13, 10, 14, 11, 15, 12, 16, 17, 19, 18, 20, 21, 23, 22, 24): Termin 7 = Halbfinale (Sieger VF1–VF2, VF3–VF4)
///   und „SPIELE 5.-8.“ (Verlierer VF1–VF2, VF3–VF4); Termin 8 = „ENDSPIEL“, „SPIEL UM 3.PL.“, „SPIEL UM 5.PL.“,
///   „SPIEL UM 7.PL.“. Platz = Spiel · 2 + 1 (Sieger) bzw. + 2 (Verlierer).</item>
/// <item>[ORIGINAL] Der Sieger des Endspiels ist Weltmeister (DGROUP 0xD0F3); das Meisterfoto erscheint für jedes Land
///   (Aufruf 0x31378 ohne Bedingung).</item>
/// <item>[ORIGINAL] Reihenfolge der Länder: Beim Spielstart und zu jeder neuen Saison tauscht das Original 20-mal zwei
///   zufällige Nationalteams (Datei 0x35EDD, je random(52, 63); Aufrufe Datei 0x43A17 und 0x5644E). Die Tausche wirken
///   fort, die Gruppen sind die Plätze 1–6 und 7–12 dieser Reihenfolge.</item>
/// <item>[ORIGINAL] Spielwerte: Vereinsfelder des Landes (<see cref="NationalModule.NationalTeamValues"/>) in der
///   Spielberechnung 0x368B1/0x977F – ohne Bundestrainer werden die Werte Deutschlands vor der WM neu ausgewürfelt, mit
///   Bundestrainer spielt das Land aus dessen Kader und Aufstellung wie ein Managerverein (0x98F8 mit Manager 5,
///   <see cref="MatchEngine.NationalLiveTeam"/>).</item>
/// </list>
/// [ORIGINAL] Unentschieden im K.-o.: schneller Weg random(0, 2) je Seite bis ungleich, Endstand mit Marke + 30 (0x376F0;
/// <see cref="CupMatch"/>, <see cref="MarksOf"/>). [ORIGINAL] Plätze 9–12 nach Gruppenplatz: em.exe kennt dafür keine Reihenfolge (alle Platzcode 0x0B; Datei 0x31266–0x31291, 0x312A5–0x31351, Highscore 0x5D5D7), die Reihenfolge ist ohne Wirkung.
/// </remarks>
public sealed partial class WorldCup : ISeasonCompetition
{
    public const int Teams = 12;
    public const int GroupSize = 6;
    public const int GroupDates = 5;

    /// <summary>[ORIGINAL] Spielnamen der K.-o.-Phase (Texte DGROUP 0x1D2A ff.).</summary>
    public static readonly IReadOnlyList<IReadOnlyList<string>> KnockoutNames =
    [
        ["VIERTELFINALE", "VIERTELFINALE", "VIERTELFINALE", "VIERTELFINALE"],
        ["HALBFINALE", "HALBFINALE", "SPIELE 5.-8.", "SPIELE 5.-8."],
        ["ENDSPIEL", "SPIEL UM 3.PL.", "SPIEL UM 5.PL.", "SPIEL UM 7.PL."],
    ];

    /// <summary>[ORIGINAL] DGROUP 0x12C: neuer Platz (1-basiert) von Platz i nach einem K.-o.-Termin (Sieger gerade, Verlierer ungerade).</summary>
    private static readonly int[] Advance = [9, 13, 10, 14, 11, 15, 12, 16, 17, 19, 18, 20, 21, 23, 22, 24];

    /// <summary>[ORIGINAL] Zahl der Tausche je Saison (Datei 0x35FC9: Schleife bis 0x14).</summary>
    public const int Swaps = 20;

    private readonly List<int> _order = Enumerable.Range(NationalTeams.First, Teams).ToList();
    private readonly List<CupGroup> _groups = [];
    private readonly List<List<KnockoutMatch>> _knockout = [];
    private readonly List<List<int>> _knockoutMarks = [];
    private readonly int?[] _slots = new int?[24];

    public Competition Kind => Competition.WorldCup;
    public DayEvents Days => DayEvents.WorldCup;
    public Title? Title => Core.Title.WorldChampion;

    public IReadOnlyList<CupGroup> Groups => _groups;

    /// <summary>Gespielte K.-o.-Termine: [0] Viertelfinale, [1] Halbfinale + Spiele 5.–8., [2] Endspiel + Platzierungsspiele.</summary>
    public IReadOnlyList<IReadOnlyList<KnockoutMatch>> Knockout => _knockout;

    /// <summary>
    /// Ergebnismarken des Spiels <paramref name="index"/> am K.-o.-Termin <paramref name="stage"/> (0 regulär, 1 Penaltyschießen,
    /// 2 Verlängerung; <see cref="CupMatch"/>). Fehlt der Eintrag, 1 bei Penaltysieger, sonst 0.
    /// </summary>
    public int MarksOf(int stage, int index) =>
        stage < _knockoutMarks.Count && index < _knockoutMarks[stage].Count
            ? _knockoutMarks[stage][index]
            : _knockout[stage][index].PenaltyWinner is null ? 0 : 1;

    public int? Winner { get; private set; }

    /// <summary>Endstand: Platz 1–12 (Vereinsindizes), erst nach dem letzten Termin vollständig.</summary>
    public IReadOnlyList<int> Ranking { get; private set; } = [];

    public IEnumerable<KnockoutMatch> Matches =>
        _groups.SelectMany(g => g.Results).Concat(_knockout.SelectMany(k => k)).OrderBy(m => m.Day);

    public static int DateIndex(int day) => SeasonCalendar.DaysOf(DayEvents.WorldCup).ToList().IndexOf(day);

    /// <summary>
    /// Saisonwechsel: Gruppen aus der Länderreihenfolge, die am 29. April gemischt wurde (<see cref="MixForNextSeason"/>; A825, Spur
    /// national). [ORIGINAL] Der WM-Start 0x30E7B(0) beim Saisonwechsel (Datei 0x565F6) würfelt nicht.
    /// [APPROX] Fehlt die Mischung (Import eines nach dem 29. April gesicherten Original-Stands), mischt das Remake hier aus dem
    /// rand-Strom; das Original mischt nur am 29. April (Datei 0x5644E). Ob ein solcher Stand die schon gemischte Folge trägt, ist
    /// nicht belegt.
    /// </summary>
    internal void StartSeason(GameState game)
    {
        if (_nextOrder is { Count: Teams } next)
        {
            _order.Clear();
            _order.AddRange(next);
            _nextOrder = null;
            StartSeason(game, null);
        }
        else
            StartSeason(game, order => Mix(order, game.OriginalRandom));
    }

    void ISeasonCompetition.StartSeason(GameState game) => StartSeason(game);

    /// <summary>
    /// Am 29. April gemischte Länderreihenfolge der nächsten Saison (<see cref="MixForNextSeason"/>), bis zum Saisonwechsel; sonst
    /// null. <see cref="Order"/> bleibt bis dahin die der laufenden WM (Gruppen, Ausfuhr der Ländersätze).
    /// </summary>
    private List<int>? _nextOrder;

    /// <summary>Lesezugriff auf <see cref="_nextOrder"/>.</summary>
    public IReadOnlyList<int>? NextOrder => _nextOrder;

    /// <summary>
    /// 29. April: Länderreihenfolge der nächsten Saison mischen (A825). [ORIGINAL] Datei 0x5644E ruft 0x35EDD
    /// nach der großen Wanderung 0x9D1B (Datei 0x56448) und vor dem Fenster 0x26F20 (Datei 0x5645D), ohne Modusprüfung; 0x35EDD tauscht
    /// zuerst 20-mal zwei Ländersätze lrandom([0x6AD], [0x6AD] + 11) (Datei 0x35F02/0x35F1D, lrandom 0xBFD5), dann die Ligen
    /// (Datei 0x36013 ff.). Aus dem lrandom-Strom (<see cref="OriginalRandom.LRandom"/>), wie beim Programmstart
    /// (<see cref="OriginalRandom.StartProgram"/>). Ohne WM (Modus „nur Verein“) zieht <see cref="GameState"/> dieselben 40 Würfe
    /// (<see cref="MixThrows"/>).
    /// </summary>
    internal void MixForNextSeason(LRandom random)
    {
        _nextOrder = [.. _order];
        Mix(_nextOrder, random);
    }

    /// <summary>Die 40 Würfe von 0x35EDD ohne WM (siehe <see cref="MixForNextSeason"/>).</summary>
    internal static void MixThrows(LRandom random) => Mix(Enumerable.Range(0, Teams).ToList(), random);

    /// <summary>
    /// [ORIGINAL] Datei 0x35EE3–0x35FC9: 20-mal zwei Plätze lrandom([0x6AD], [0x6AD] + 11) − [0x6AD] tauschen (auch denselben
    /// Platz); [0x6AD] = erster Ländersatz (<see cref="OriginalRandom.FirstCountry"/>).
    /// </summary>
    private static void Mix(IList<int> order, LRandom random)
    {
        const int first = OriginalRandom.FirstCountry;
        for (var n = 0; n < Swaps; n++)
        {
            var a = random.Next(first, first + order.Count - 1) - first;
            var b = random.Next(first, first + order.Count - 1) - first;
            (order[a], order[b]) = (order[b], order[a]);
        }
    }

    /// <param name="mix">Mischung der Länderreihenfolge; null beim Saisonwechsel (schon am 29. April gemischt).</param>
    internal void StartSeason(GameState game, Action<IList<int>>? mix)
    {
        _groups.Clear();
        _knockout.Clear();
        _knockoutMarks.Clear();
        Array.Fill(_slots, null);
        Winner = null;
        Ranking = [];
        mix?.Invoke(_order);
        _groups.Add(new CupGroup(1, _order.Take(GroupSize).ToList()));
        _groups.Add(new CupGroup(2, _order.Skip(GroupSize).ToList()));
        game.National.StartNationalSeason();
    }

    /// <summary>Paarungen (Heim, Gast) eines K.-o.-Termins 0–2 oder leer, solange sie nicht feststehen.</summary>
    public IReadOnlyList<(int Home, int Away)> KnockoutPairings(int stage)
    {
        var list = new List<(int, int)>();
        for (var k = 0; k < 4; k++)
        {
            var at = 8 * stage + 2 * k;
            if (_slots[at] is not { } home || _slots[at + 1] is not { } away)
                return [];
            list.Add((home, away));
        }
        return list;
    }

    private IReadOnlyList<(int Home, int Away)> PairingsOn(int date) =>
        date < GroupDates ? _groups.SelectMany(g => g.Pairings(date)).ToList() : KnockoutPairings(date - GroupDates);

    public (int Opponent, bool Home)? MatchOn(GameState game, int day, int club)
    {
        var date = DateIndex(day);
        if (date < 0 || Winner is not null)
            return null;
        foreach (var (home, away) in PairingsOn(date))
            if (home == club || away == club)
                return (home == club ? away : home, home == club);
        return null;
    }

    /// <summary>
    /// Wie <see cref="Mix(IList{int}, LRandom)"/> mit festgehaltenen Zügen des Startpfads (<see cref="OriginalStartMix.CountryDraws"/>,
    /// schon um den ersten Ländersatz verschoben): je Tausch zwei Plätze; zieht nichts.
    /// </summary>
    internal static void Mix(IList<int> order, IReadOnlyList<int> draws)
    {
        if (draws.Count < Swaps * 2)
            throw new ArgumentException($"Die Mischung braucht {Swaps * 2} Züge, nicht {draws.Count}.", nameof(draws));
        for (var n = 0; n < Swaps; n++)
        {
            var a = draws[2 * n];
            var b = draws[2 * n + 1];
            if ((uint)a >= order.Count || (uint)b >= order.Count)
                throw new ArgumentOutOfRangeException(nameof(draws), $"Festgehaltener Zug außerhalb 0 … {order.Count - 1}.");
            (order[a], order[b]) = (order[b], order[a]);
        }
    }

    /// <summary>[APPROX] Mischung ohne Vormischung vom 29. April (siehe <see cref="StartSeason(GameState)"/>) aus dem rand-Strom.</summary>
    private static void Mix(IList<int> order, RandomSource random)
    {
        for (var n = 0; n < Swaps; n++)
        {
            var a = random.Next(0, order.Count);
            var b = random.Next(0, order.Count);
            (order[a], order[b]) = (order[b], order[a]);
        }
    }

    /// <summary>Reihenfolge der Länder nach den bisherigen Tauschen (Plätze 1–6 = Gruppe 1).</summary>
    public IReadOnlyList<int> Order => _order;

    internal void PlayDay(GameState game, int day, List<SeasonStep> steps)
    {
        var date = DateIndex(day);
        if (date < 0 || Winner is not null)
            return;
        var random = game.OriginalRandom; // Gemeinsamer Strom
        game.National.CountNationalCaps(); // 0x84D7(0) zu Beginn des Termins
        game.National.ClearFriendlyRow(); // jeder Termin überschreibt Platz 0/1 der Zeile 0x5CAB (NationalTeamResidue.cs)
        List<KnockoutMatch> played;
        var reports = new List<(int Home, int Away, MatchReport Report)>(); // A498: Strafen des Termins

        if (date < GroupDates)
        {
            played = [];
            // [ORIGINAL] je Minute alle Paarungen beider Gruppen (0x37A62 Pokalzeile 3,
            // MatchEngine.PlayDate). Spielvorbereitung 0x8365 je Paarung in der Spielberechnung (A494:
            // MatchEngine.PrepareNationalMatch).
            var pairings = _groups.SelectMany(g => g.Pairings(date).Select(p => (Group: g, p.Home, p.Away))).ToList();
            var groupReports = MatchEngine.PlayDate(game, [.. pairings.Select(p =>
                new LiveFixture(game.National.RatedNation(p.Home), game.National.RatedNation(p.Away), MatchCompetition.WorldCup, false, random))]);
            for (var i = 0; i < pairings.Count; i++)
            {
                var (group, home, away) = pairings[i];
                var report = groupReports[i];
                reports.Add((home, away, report));
                var (hg, ag) = (report.HomeGoals, report.AwayGoals);
                var match = new KnockoutMatch(day, home, away, hg, ag);
                group.WritableResults.Add(match);
                played.Add(match);
                // [ORIGINAL] 0x30852 trägt die Tore wie die Tabelle ein (Marke +30 abgezogen, CupGroup.TableGoals).
                game.National.EnterNationalResult(home, away, CupGroup.TableGoals(hg), CupGroup.TableGoals(ag),
                    NationalMatchKind.WorldCupGroup); // 0x50283, Code 8
            }
            // A109: [ORIGINAL] Nach allen Spielen des Termins (0x36B5D, Datei 0x30F65) trägt 0x30852
            // (Datei 0x30F7E, Schleife Gruppe, Paarung) jedes Ergebnis über 0x50283 mit Code 8 ein; dort Tagesform 0x4F527 des
            // Heimlandes (Datei 0x50586), dann des Gastes (Datei 0x5059F). Die WM-Endrunde (Code 10) führt sie nicht nach.
            foreach (var m in played)
            {
                var (homeGoals, awayGoals) = (CupGroup.TableGoals(m.HomeGoals), CupGroup.TableGoals(m.AwayGoals));
                MatchEngine.UpdateDayForm(game.Clubs[m.Home], homeGoals - awayGoals, random);
                MatchEngine.UpdateDayForm(game.Clubs[m.Away], awayGoals - homeGoals, random);
            }
            if (date == GroupDates - 1)
            {
                var tables = GroupTables(game);
                var a = tables[0].Select(r => r.Club.Index).ToList();
                var b = tables[1].Select(r => r.Club.Index).ToList();
                for (var k = 0; k < 4; k++)
                {
                    _slots[2 * k] = a[k];
                    _slots[2 * k + 1] = b[3 - k];
                }
            }
        }
        else
        {
            var stage = date - GroupDates;
            // [ORIGINAL] je Minute alle Paarungen der Runde (0x37A62 Pokalzeile 3,
            // MatchEngine.PlayDate; ohne Merker 0x36FEA immer der schnelle Weg). Spielvorbereitung 0x8365 je Paarung (A494).
            var stagePairings = KnockoutPairings(stage).ToList();
            var nations = stagePairings.Select(p => (Home: game.National.RatedNation(p.Home), Away: game.National.RatedNation(p.Away))).ToList();
            var stageReports = MatchEngine.PlayDate(game, [.. nations.Select(n =>
                new LiveFixture(n.Home, n.Away, MatchCompetition.WorldCup, true, random))]);
            var results = stagePairings.Select((p, i) =>
            {
                reports.Add((p.Home, p.Away, stageReports[i]));
                return CupMatch.FromReport(day, nations[i].Home, nations[i].Away, stageReports[i], worldCup: true);
            }).ToList();
            played = results.Select(r => r.Match).ToList();
            while (_knockoutMarks.Count < _knockout.Count)
                _knockoutMarks.Add(_knockout[_knockoutMarks.Count].Select(m => m.PenaltyWinner is null ? 0 : 1).ToList());
            _knockout.Add(played);
            _knockoutMarks.Add(results.Select(r => r.Marks).ToList());
            foreach (var m in played)
                game.National.EnterNationalResult(m.Home, m.Away, m.HomeGoals, m.AwayGoals, NationalMatchKind.WorldCupKnockout); // Code 10
            for (var k = 0; k < 4; k++)
            {
                _slots[8 * stage + 2 * k] = played[k].Winner;
                _slots[8 * stage + 2 * k + 1] = played[k].Loser;
            }
            if (stage < 2)
                for (var i = 8 * stage; i < 8 * stage + 8; i++)
                    _slots[Advance[i] - 1] = _slots[i];
            else
            {
                Winner = played[0].Winner;
                var tables = GroupTables(game);
                var (a, b) = (tables[0], tables[1]);
                Ranking = Enumerable.Range(16, 8).Select(i => _slots[i]!.Value)
                    .Concat(new[] { a[4], b[4], a[5], b[5] }.Select(r => r.Club.Index)).ToList();
                steps.Add(new TrophyStep(day, Core.Title.WorldChampion, Winner.Value));
                game.National.SetNationalBudget(Ranking);
                game.National.RecordWorldCupRanking(Ranking); // WM-Statistik 0x3ADE1
            }
        }
        game.National.NoteWorldCupPenalties(day, reports); // A498: Schritt (c) der WM-Schleife (CupsNational.WorldCupLoop.cs)
        game.Cups.SettleCupMatches(played); // gemeinsame Spielabrechnung (Nationalteams haben keinen Manager)
        // Eigene Spiele: Vereine der Manager, im Modus „nur Weltkugel“ das Nationalteam des Bundestrainers.
        var managerTeams = game.National.ManagerTeams();
        steps.Add(new MatchesStep(day, Competition.WorldCup, played.Any(m => managerTeams.Contains(m.Home) || managerTeams.Contains(m.Away)),
            date < GroupDates && game.Options.ShowWorldCup ? GroupTables(game) : null));
    }

    /// <summary>Tabellen beider Gruppen nach dem heutigen Stand.</summary>
    private List<IReadOnlyList<TableRow>> GroupTables(GameState game) => [.. _groups.Select(g => g.Table(game.Clubs))];

    void ISeasonCompetition.PlayDay(GameState game, int day, List<SeasonStep> steps) => PlayDay(game, day, steps);
}

/// <summary>
/// Spielstand – Platzierungen aller bisherigen Weltmeisterschaften für die WM-Statistik (em.exe Datei 0x3ADE1).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Das Original führt je Land im Satz DGROUP 0x8257 + 0x50 · Verein ab Feld 0x34 eine Bytefolge mit der
///   Platzierung jeder bisherigen WM (0 beendet die Folge; Datei 0x3B22F–0x3B245). Die WM-Statistik zählt je Platz
///   1 … 8 die Punkte 9 − Platz und zeichnet die Flagge in Spalte k (WM k) und Zeile Platz; Plätze ab 9 zählen nicht
///   (Datei 0x3B1BA–0x3B229).</item>
/// <item>[ORIGINAL] Schreibstelle Datei 0x311CF–0x31351: Länge n der Folge am ersten
///   Land der Platzierungsspiele (DGROUP 0x5D5B); bei n &gt; 15 rücken alle zwölf Folgen um ein Byte nach vorn (die älteste
///   WM entfällt, Datei 0x31202–0x3125C), n = 15. Dann Byte n = 11 für alle zwölf Länder (0x31266–0x31291) und für die vier
///   Platzierungsspiele ab DGROUP 0xCFFB (Paare 0x5D5B/0x5D5C, der Erste des Paares mit dem besseren Platz) Platz i − 0xCFFB + 1 bzw. + 2
///   (0x312A5–0x31351). Höchstens 16 WMs bleiben also stehen, die jüngsten.</item>
/// <item>Das Remake hält dafür je WM die Abschlussreihenfolge aller zwölf Länder (<see cref="WorldCup.Ranking"/>) – daraus
///   folgt dieselbe Platzierung je Land für die Plätze 1 … 8; Plätze 9 … 12 (im Original alle 11) zählen nirgends. Eingetragen
///   wird nach dem Finale, sobald die Reihenfolge feststeht.</item>
/// </list>
/// </remarks>
public sealed partial class NationalModule
{
    /// <summary>Abschlussreihenfolge (Vereinsindizes, Platz 1 zuerst) jeder bisherigen WM, älteste zuerst.</summary>
    private readonly List<int[]> _worldCupRankings = [];

    /// <summary>Abschlussreihenfolgen aller bisherigen Weltmeisterschaften, älteste zuerst.</summary>
    public IReadOnlyList<IReadOnlyList<int>> WorldCupRankings => _worldCupRankings;

    /// <summary>Platz eines Landes (1 …) in WM <paramref name="index"/> oder 0, wenn es dort nicht geführt ist.</summary>
    public int WorldCupPlace(int index, int nation) => Array.IndexOf(_worldCupRankings[index], nation) + 1;

    /// <summary>
    /// [ORIGINAL] WM-Punkte eines Landes: je Teilnahme 9 − Platz für die Plätze 1 … 8 (Datei 0x3B216–0x3B229).
    /// </summary>
    public int WorldCupPoints(int nation) =>
        Enumerable.Range(0, _worldCupRankings.Count).Select(i => WorldCupPlace(i, nation)).Where(p => p is >= 1 and <= 8).Sum(p => 9 - p);

    /// <summary>[ORIGINAL] Höchstzahl gespeicherter WMs (Datei 0x311F8: n &gt; 15 → Folge rückt nach vorn).</summary>
    public const int MaxWorldCupRankings = 16;

    /// <summary>Ende einer WM: ihre Reihenfolge für die WM-Statistik festhalten; ab der 17. WM entfällt die älteste.</summary>
    internal void RecordWorldCupRanking(IReadOnlyList<int> ranking)
    {
        if (_worldCupRankings.Count >= MaxWorldCupRankings)
            _worldCupRankings.RemoveRange(0, _worldCupRankings.Count - MaxWorldCupRankings + 1);
        _worldCupRankings.Add([.. ranking]);
    }

    // Satzfolge der Länder (Vereinssätze 52–63) ohne Weltmeisterschaft und der deutschen Vereine ohne Liga (Sätze 36–47).
    // [ORIGINAL] Die Ländersätze stehen in der Folge, in der der Spielstart sie gemischt hat (0x3672D/0x36169); mit WM folgt der
    // Export der Ordnung der WM (WorldCup.Order). Ohne WM (Modus „nur Verein“) ändert im Spiel nichts die Folge: Im
    // Verlauf FILE52 Tag 1–8 schreibt nur Laden und Sichern 06AC und 026C (docs/analyse/dosbox-debug.md §4). Der Import hält die
    // Folge des Stands fest (FILE10: Land 0x3D, FILE29–FILE31: 0x3A), der Export schreibt sie zurück. [APPROX] Remake-eigene Stände
    // ohne WM schreiben die Indexfolge (Mischung beim Spielstart nicht nachgebaut).
    // [ORIGINAL] Die Sätze 36–47 der deutschen Vereine ohne Liga ordnet nur der Saisonwechsel um (Auf- und Abstieg tauschen
    // Sätze); im Spiel bleiben sie stehen. Der Import hält die Folge fest (FILE14: Serien und Rekorde je Satz, FILE21 Pool 153 +0x1D
    // Satz 37), der Export setzt die Vereine ohne Liga in dieser Folge, danach die übrigen nach Index. Saisonwechsel nach dem Import
    // ordnen sie wie im Original um: Der Absteiger aus der Oberliga übernimmt den Satz seines Nachrückers (OutsidePlaces,
    // Datei 0x36169; A706 → A706N, FILE77 → FILE78). [APPROX] Remake-eigene Stände schreiben die Indexfolge.

    /// <summary>Verein je Ländersatz 52–63 aus dem importierten Stand; null = Indexfolge.</summary>
    private int[]? _nationSlotOrder;

    /// <summary>Folge der Länder für die Ländersätze, ohne WM die des importierten Stands.</summary>
    internal IReadOnlyList<int>? NationSlotOrder => _nationSlotOrder;

    /// <summary>Verein je Satz 36–47 (deutsche Vereine ohne Liga) aus dem importierten Stand; null ohne Import.</summary>
    internal int[]? _outsideSlotOrder;

    /// <summary>Saison des Imports zu <see cref="_outsideSlotOrder"/>: Saisonwechsel ab dieser Saison ordnen die Folge um.</summary>
    internal int _outsideSlotOrderSeason;

    /// <summary>
    /// Folge der deutschen Vereine ohne Liga: die des importierten Stands, umgeordnet durch die Saisonwechsel danach
    /// (<see cref="SeasonModule.OutsidePlaces"/>); null ohne Import.
    /// </summary>
    internal IReadOnlyList<int>? OutsideSlotOrder => _outsideSlotOrder is null ? null : _game.Seasons.OutsidePlaces();

    /// <summary>Import: Verein je Ländersatz (<paramref name="clubOf"/> der Sätze 52–63), nur ohne WM.</summary>
    internal void KeepNationSlotOrder(OriginalSaveGame save, int[] clubOf)
    {
        _outsideSlotOrder = [.. Enumerable.Range(3 * GameState.ClubsPerLeague, OriginalExport.GermanSlots - 3 * GameState.ClubsPerLeague).Select(slot => clubOf[slot])];
        _outsideSlotOrderSeason = _game.Season;
        _nationSlotOrder = null;
        if (OriginalImport.Mode(save) != GameMode.ClubOnly)
            return;
        var order = Enumerable.Range(NationalTeams.First, WorldCup.Teams).Select(slot => clubOf[slot]).ToArray();
        _nationSlotOrder = order.Order().SequenceEqual(Enumerable.Range(NationalTeams.First, WorldCup.Teams)) ? order : null;
    }
}
