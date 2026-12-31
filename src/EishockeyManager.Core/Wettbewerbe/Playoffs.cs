namespace EishockeyManager.Core;

/// <summary>
/// Spiel außerhalb der Ligatabelle (Play-Off, Pokal …) mit dem Endstand samt Penaltytoren; <paramref name="PenaltyWinner"/> nennt den
/// Sieger eines Penaltyschießens. Ein Gleichstand mit Sieger bleibt im schnellen Weg möglich; in Play-offs aus Spielständen bis 0.91
/// ist er der Stand vor dem Penaltyschießen.
/// </summary>
public sealed record KnockoutMatch(int Day, int Home, int Away, int HomeGoals, int AwayGoals, int? PenaltyWinner = null)
{
    public int Winner => HomeGoals > AwayGoals ? Home : HomeGoals < AwayGoals ? Away : PenaltyWinner ?? Home;
    public int Loser => Winner == Home ? Away : Home;
    public bool Involves(int club) => Home == club || Away == club;

    /// <summary>
    /// Spiel mit Sieger nach der Berechnung des Originals (<see cref="MatchEngine.PlayWithEvents"/>, mit Verlängerung und
    /// Penaltyschießen: Minutenweg [ORIGINAL] 0x3901B, schneller Weg der Pokale [ORIGINAL] 0x376F0).
    /// </summary>
    internal static KnockoutMatch Play(GameState game, int day, Club home, Club away, MatchCompetition competition, RandomSource random) =>
        PlayWithMarks(game, day, home, away, competition, random).Match;

    /// <summary>
    /// Wie <see cref="Play(GameState, int, Club, Club, MatchCompetition, RandomSource)"/>, dazu die Marken des Spiels für
    /// <see cref="PlayoffSeries.Marks"/> (<see cref="PlayoffSeries.MarksFromReport"/>).
    /// </summary>
    internal static (KnockoutMatch Match, int Marks) PlayWithMarks(GameState game, int day, Club home, Club away,
        MatchCompetition competition, RandomSource random)
    {
        var report = MatchEngine.PlayWithEvents(game, home, away, competition, knockOut: true, random);
        return FromReport(day, home, away, report);
    }

    /// <summary>
    /// Endstand und Marken eines gerechneten Play-off-Spiels (wie <see cref="PlayWithMarks"/>). [ORIGINAL] Nach einem Penaltyschießen
    /// stehen die Treffer im Ergebnis (Datei 0x39770–0x397B3), im schnellen Weg der Zusatzwurf (Datei 0x3775D–0x3779F). Der Play-off-Tag
    /// kopiert dieses Ergebnis nach DGROUP 0xCCB2 (Datei 0x31B0E–0x31B4D) für „Play-Off Spiele“, 0x315E9 trägt es ohne Marken in die
    /// Begegnungstabelle ein (0x50283). Bleibt der Zusatzwurf gleich, gewinnt der Gast (0x3166E).
    /// </summary>
    public static (KnockoutMatch Match, int Marks) FromReport(int day, Club home, Club away, MatchReport report)
    {
        if (!report.Forfeit && report.HomeGoals == report.AwayGoals && report.ShootoutHomeWins is null)
            throw new InvalidOperationException("K.-o.-Spiel unentschieden ohne Penaltyschießen.");
        return (CupMatch.FromReport(day, home, away, report).Match, PlayoffSeries.MarksFromReport(report));
    }
}

/// <summary>
/// Play-Off-Serie zweier Vereine: wer zuerst <see cref="WinsNeeded"/> Spiele gewinnt. <see cref="HomeClub"/> ist der erste
/// Verein der Paarung (Platz 2k, Heimrecht in Spiel 1): im Viertelfinale der besser Platzierte, danach der Sieger der oberen
/// Paarung der Vorrunde (<see cref="Playoffs"/>, Tabelle DGROUP 0x144) – er kann schlechter platziert sein.
/// </summary>
public sealed class PlayoffSeries(int homeClub, int awayClub)
{
    /// <summary>„Best of five“: drei Siege entscheiden die Serie. [ORIGINAL] Datei 0x315E9 (Siege DGROUP 0xCCA4, nach drei Siegen Ergebnis 100 = nicht ausgetragen; spielberechnung.md §14). Die 15 Termine im Kalender sind drei Runden à höchstens fünf Spiele.</summary>
    public const int WinsNeeded = 3;

    /// <summary>Erster Verein der Paarung (Platz 2k), Heimrecht in Spiel 1, 3, 5. Bis Schema 43 <c>HigherSeed</c>.</summary>
    public int HomeClub { get; } = homeClub;

    /// <summary>Zweiter Verein der Paarung (Platz 2k + 1), Heimrecht in Spiel 2 und 4. Bis Schema 43 <c>LowerSeed</c>.</summary>
    public int AwayClub { get; } = awayClub;
    public IReadOnlyList<KnockoutMatch> Games => WritableGames;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Games"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Games))]
    internal List<KnockoutMatch> WritableGames { get; } = [];

    /// <summary>
    /// Marken je Spiel in <see cref="Games"/> (A612): im Original + 30 je Marke in einem Torbyte des
    /// Spiels (DGROUP 0xCCB2 + 14 · Spiel + Platz). [ORIGINAL] Bedeutung (em.exe, <c>docs/formate/spielstand-original.md</c>
    /// „Marken der Play-off-Spiele“): Buchführung des Gleichstands, ohne Wirkung auf die Wertung – 0x315E9 zieht sie vor dem
    /// Siegvergleich ab (Schleife 0x31622–0x31631), und nach dem Spieltag liest sie niemand mehr. 0x32AA3 setzt eine Marke auf das
    /// Heimbyte jeder offenen Paarung mit Gleichstand; der schnelle Weg (0x376F0–0x377A3) setzt danach eine zweite und würfelt
    /// random(0, 2) je Seite dazu. Zwei Marken = nach 60 Minuten unentschieden; eine Marke im schnellen Weg = Zusatzwurf, den der
    /// Gleichstand einer noch nicht gerechneten Paarung desselben Termins auslöste (die erste offene Paarung der Runde, FILE22/FILE44).
    /// </summary>
    internal List<int> Marks { get; } = [];

    /// <summary>
    /// Marken des Spiels <paramref name="index"/>; fehlt der Eintrag (Spielstand vor Schema 55), 2 bei Penaltysieger
    /// (Gleichstand nach 60 Minuten, siehe <see cref="MarksFromReport"/>), sonst 0.
    /// </summary>
    public int MarksOf(int index) =>
        index < Marks.Count ? Marks[index] : Games[index].PenaltyWinner is null ? 0 : TieMarks;

    /// <summary>Trägt ein gespieltes Spiel mit seinen Marken ein.</summary>
    internal void Add(KnockoutMatch match, int marks)
    {
        while (Marks.Count < Games.Count)
            Marks.Add(MarksOf(Marks.Count));
        WritableGames.Add(match);
        Marks.Add(marks);
    }

    /// <summary>Marken eines Spiels mit Gleichstand nach 60 Minuten.</summary>
    public const int TieMarks = 2;

    /// <summary>
    /// Marken eines im Remake gespielten Play-off-Spiels. [ORIGINAL] Schneller Weg, Gleichstand: 0x32AA3 (Schalter 0) + 30, dann
    /// 0x37761 + 30 – zwei Marken (FILE44: Viertelfinale 2–7 Spiel 3 „2:4“, Halbfinale 2 Spiel 3 „5:3“ mit 0x40/0x3F). Minutenweg,
    /// Penaltyschießen: 0x32AA3 nach 60 Minuten (Schalter 0) und nach der Verlängerung (Schalter 1, Datei 0x32D72) je + 30, 0x3901B
    /// nimmt eine ab (0x39088) und setzt sie wieder (0x39789) – zwei Marken. [ORIGINAL] Minutenweg, Tor in der Verlängerung: eine
    /// Marke wie beim Pokal (<see cref="CupMatch.FromReport"/>): die Verlängerung zieht die Marken ab (Datei 0x381FF–0x3824B), 0x38402
    /// schreibt den Stand ohne Marken + Tor mit Heim + 30 (C07, A924; Beleg <c>c07_marken.py</c> Zeile 2). Die eine Marke des schnellen Wegs (Zusatzwurf der ersten offenen Paarung, siehe
    /// <see cref="Marks"/>) kennt der Bericht nicht, sie setzt der Termin (<see cref="Playoffs.PlayDate"/>; Verlauf FILE94 TAG57); die
    /// Zusatztore dieses Wurfs rechnet <see cref="OriginalMinutes.FastCupResultWithTie"/> auch bei ungleichem Ergebnis dazu.
    /// </summary>
    public static int MarksFromReport(MatchReport report) =>
        report.Forfeit ? 0
        : report.ShootoutGoals is not null || report.ShootoutHomeWins is not null ? TieMarks
        : report.Overtime ? report.HomeGoals == report.AwayGoals ? TieMarks : 1
        : 0;

    public int Wins(int club) => Games.Count(g => g.Winner == club);
    public bool IsDecided => Wins(HomeClub) >= WinsNeeded || Wins(AwayClub) >= WinsNeeded;
    public int? Winner => Wins(HomeClub) >= WinsNeeded ? HomeClub : Wins(AwayClub) >= WinsNeeded ? AwayClub : null;
    public bool Involves(int club) => HomeClub == club || AwayClub == club;

    /// <summary>
    /// Heimrecht: Heim und Gast tauschen nach jedem Spiel. [ORIGINAL] Datei 0x31505 (spielberechnung.md §14), Aufruf nach jedem der
    /// ersten vier Spiele (0x316C9): Spiel 1, 3, 5 beim ersten Verein der Paarung (Platz 2k in DGROUP 0x5D3B; im Viertelfinale der
    /// besser Platzierte, danach der Sieger der oberen Paarung, siehe <see cref="Playoffs"/>). Am HOK geprüft (FILE22/FILE44,
    /// <c>OriginalImport.Playoffs.cs</c>).
    /// </summary>
    public (int Home, int Away) NextPairing => Games.Count % 2 == 0 ? (HomeClub, AwayClub) : (AwayClub, HomeClub);
}

/// <summary>
/// Play-Offs der Bundesliga um die Deutsche Meisterschaft.
/// [ORIGINAL] Datei 0x31934 (Setzung aus 0x5CCB), 0x31BB0 (drei Runden 8 → 4 → 2), 0x31CBF (Meister); spielberechnung.md §14:
/// die ersten acht der Hauptrunde, Viertelfinale 1–8, 2–7, 3–6, 4–5, Halbfinale, Finale.
/// [ORIGINAL] Paarungen der nächsten Runde: Die Setzung 0x319AC–0x319D4 legt die Viertelfinals auf die Plätze 0/1 (1–8),
/// 2/3 (2–7), 4/5 (3–6), 6/7 (4–5) von DGROUP 0x5D3B; der Sieger steht nach dem fünften Spiel auf dem geraden Platz (0x316BF).
/// Beim Rundenwechsel kopiert 0x31BED–0x31C07 jeden Platz i nach 0x5D3A + Tabelle DGROUP 0x144[i] (Datei 0x16DD0 + 0x144 =
/// 09 18 0B 18 0A 18 0C 18 0D 18 0E 18): Sieger von Platz 0 → 8, 4 → 9, 2 → 10, 6 → 11, 8 → 12, 10 → 13, Verlierer → 23.
/// Halbfinale also Sieger 1–8 gegen Sieger 3–6 und Sieger 2–7 gegen Sieger 4–5, Endspiel Sieger der Plätze 8/9 gegen 10/11.
/// Heimrecht in Spiel 1 hat der kleinere Platz (2k, siehe <see cref="PlayoffSeries.NextPairing"/>), also der Sieger der oberen
/// Paarung – nicht der besser Platzierte (FILE44: Halbfinale SB Rosenheim – ESV Kaufbeuren). <see cref="Rounds"/> führt die
/// Serien in Platzfolge (Runde 0: Plätze 0, 2, 4, 6; Runde 1: 8, 10; Runde 2: 12). Je Runde fünf Termine
/// (Texte im Original: „VIERTELFINALE“, „HALBFINALE“, „Play-Off Spiele“, „Deutsche Meisterschaft“).
/// </summary>
public sealed partial class Playoffs
{
    public const int Teams = 8;
    public const int DatesPerRound = 5;

    /// <summary>[ORIGINAL] Anfang der Runde in der Platztabelle, DGROUP 0xCFFA.</summary>
    internal static readonly int[] RoundSlots = [0, 8, 12];

    internal static readonly string[] RoundNames = ["Viertelfinale", "Halbfinale", "Endspiel"];

    private readonly List<List<PlayoffSeries>> _rounds = [];

    /// <param name="seeds">Die acht Teilnehmer nach Platzierung der Hauptrunde (Platz 1 zuerst).</param>
    public Playoffs(IReadOnlyList<int> seeds)
    {
        if (seeds.Count != Teams)
            throw new ArgumentException("Die Play-Offs brauchen acht Vereine.", nameof(seeds));
        Seeds = seeds;
        // [ORIGINAL] Platz 2i = 0x5CCB[i], 2i + 1 = 0x5CCB[7 − i] (0x319AC–0x319D4).
        _rounds.Add([
            new(seeds[0], seeds[7]), new(seeds[1], seeds[6]),
            new(seeds[2], seeds[5]), new(seeds[3], seeds[4]),
        ]);
    }

    public IReadOnlyList<int> Seeds { get; }
    public IReadOnlyList<IReadOnlyList<PlayoffSeries>> Rounds => _rounds;

    /// <summary>
    /// Deutscher Meister nach dem letzten Endspieltermin, vorher null. [ORIGINAL] DGROUP 0xD0E6 und das Siegerfoto schreibt der Play-off-Tag
    /// 0x31934 erst am fünften Termin der dritten Runde (0xCCA3 = 4 und 0x7B0 = 2, Datei 0x31C8F–0x31CCA), auch wenn die Serie schon
    /// nach drei oder vier Spielen entschieden ist.
    /// </summary>
    public int? Champion => DatesPlayed >= RoundNames.Length * DatesPerRound ? _rounds[^1][0].Winner : null;

    /// <summary>Gespielte Termine (0–15); jede Runde belegt fünf, auch nach entschiedenen Serien.</summary>
    public int DatesPlayed { get; internal set; }

    /// <summary>Legt im Tageswechsel die Runde des Termins <paramref name="dateIndex"/> an, sobald die vorige entschieden ist.</summary>
    internal void PrepareDate(int dateIndex) => Prepare(dateIndex / DatesPerRound);

    /// <summary>Legt die nächste Runde an, sobald alle Serien der vorigen entschieden sind (nur im Tageswechsel).</summary>
    private void Prepare(int round)
    {
        while (_rounds.Count <= round && NextRound() is { } next)
            _rounds.Add(next);
    }

    /// <summary>Paarungen der nächsten Runde, sobald alle Serien der letzten angelegten entschieden sind; sonst null. Ändert nichts.</summary>
    private List<PlayoffSeries>? NextRound()
    {
        if (_rounds.Count >= 3 || !_rounds[^1].All(s => s.IsDecided))
            return null;
        var winners = _rounds[^1].Select(s => s.Winner!.Value).ToList();
        // [ORIGINAL] Tabelle DGROUP 0x144: Serie k der nächsten Runde = Sieger der Serie k (kleinerer Platz, Heimrecht in Spiel 1)
        // gegen Sieger der Serie k + Serienzahl / 2 (Viertelfinale: Plätze 0/4 → 8/9, 2/6 → 10/11; Halbfinale: 8/10 → 12/13).
        var half = winners.Count / 2;
        return [.. Enumerable.Range(0, half).Select(k => new PlayoffSeries(winners[k], winners[k + half]))];
    }

    /// <summary>
    /// Serie, in der ein Verein am Play-Off-Termin <paramref name="dateIndex"/> (0–14) spielt, oder null. Reine Abfrage: Ist die Runde
    /// des Termins noch nicht angelegt, die vorige aber entschieden, antwortet sie mit den Paarungen, die <see cref="PlayDate"/> anlegen
    /// wird (dieselbe Rechnung, <see cref="NextRound"/>).
    /// </summary>
    public PlayoffSeries? SeriesOn(int dateIndex, int club)
    {
        var round = dateIndex / DatesPerRound;
        var series = round < _rounds.Count ? _rounds[round] : round == _rounds.Count ? NextRound() : null;
        return series?.FirstOrDefault(s => s.Involves(club) && !s.IsDecided);
    }

    /// <summary>
    /// Spielt alle offenen Serien der Runde dieses Termins je ein Spiel weiter, dazu die Gruppenspiele der Aufstiegsrunden
    /// <paramref name="groups"/> an diesem Termin (<see cref="RelegationGroup.RecordDate"/>). [ORIGINAL] Beide laufen in einem Aufruf von
    /// 0x36B5D mit Maske 0xC (Datei 0x31A3C, 0x31ACC): Vorbereitung und jede Minute rechnen erst die Pokalzeile 2 (Serien in Platzfolge),
    /// dann die Zeile 3 (Gruppe 1, Gruppe 2) aus dem gemeinsamen Zufall (Verlauf FILE94 TAG55, TAG57).
    /// </summary>
    internal IReadOnlyList<KnockoutMatch> PlayDate(int dateIndex, int day, GameState game, RandomSource random,
        IReadOnlyList<RelegationGroup>? groups = null)
    {
        var clubs = game.Clubs;
        var round = dateIndex / DatesPerRound;
        Prepare(round);
        if (round >= _rounds.Count)
            return [];
        DatesPlayed = dateIndex + 1;
        // [ORIGINAL] Je Minute alle Paarungen des Termins (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate); jedes Spiel der Serien
        // wird eingetragen, sobald es gerechnet ist.
        var open = _rounds[round].Where(s => !s.IsDecided).ToList();
        var matches = new KnockoutMatch[open.Count];
        var groupMatches = (groups ?? []).Select(g => (Group: g, Matches: g.MatchesOn(dateIndex))).Where(g => g.Matches.Count > 0).ToList();
        if (groupMatches.Count > 0)
            game.Cups.KeepGroupDate([.. groupMatches.SelectMany(g => g.Matches)], RoundSlots[round]);
        var fixtures = open.Select(s => new LiveFixture(clubs[s.NextPairing.Home], clubs[s.NextPairing.Away], MatchCompetition.Playoff, true, random))
            .Concat(groupMatches.SelectMany(g => g.Matches).Select(m =>
                new LiveFixture(clubs[m.Home], clubs[m.Away], MatchCompetition.Relegation, false, random)))
            .ToList();
        var reports = MatchEngine.PlayDate(game, fixtures, (i, report) =>
        {
            if (i >= open.Count)
                return;
            var (home, away) = open[i].NextPairing;
            var (match, marks) = KnockoutMatch.FromReport(day, clubs[home], clubs[away], report);
            // [ORIGINAL] Zusatzwurf des schnellen Wegs für die erste offene Paarung: eine Marke (Datei 0x37761).
            if (marks == 0 && report is { FastCupPath: true, Forfeit: false } && MatchEngine.FirstPlayoffPairingOfDate(game, clubs[home], clubs[away]))
                marks = 1;
            open[i].Add(match, marks);
            matches[i] = match;
        });
        var next = open.Count;
        foreach (var (group, pairings) in groupMatches)
        {
            group.RecordDate([.. reports.Skip(next).Take(pairings.Count)]);
            next += pairings.Count;
        }
        return matches;
    }
}

/// <summary>
/// Aufstiegsrunde zwischen zwei Ligen: die zwei Letzten der oberen und die zwei Ersten der unteren Liga
/// spielen in einer Gruppe je zweimal gegeneinander; die beiden Ersten spielen in der nächsten Saison oben.
/// Belegt im Video für 2. Liga/Oberliga (1994/95: BK Oldenburg und EC Harz Braunlage steigen auf, SC Riessersee
/// und SC Memmingen ab; 1995/96 bleiben beide Zweitligisten). Die Saisonende-Bildschirme zeigen auch zwischen
/// Bundesliga und 2. Liga mal zwei, mal einen Wechsel – daher hier dasselbe Verfahren.
/// </summary>
public sealed partial class RelegationGroup
{
    /// <summary>
    /// Play-Off-Termine (Index 0–14) der sechs Gruppenspieltage (A142). [ORIGINAL] Der Play-Off-Tag Datei 0x31A0A (Kalendermarke
    /// 0x40, Datei 0x55063) spielt die Aufstiegsrunde nur bei Spiel DGROUP 0xCCA3 ∈ {0, 2} der laufenden Play-Off-Runde
    /// (Datei 0x31A2C–0x31A3A, Maske 0xC statt 4), Gruppenspieltag 2 · DGROUP 0x7B0 + (0xCCA3 = 2) (Datei 0x31A44–0x31A5A);
    /// jede Play-Off-Runde belegt fünf Termine, auch nach entschiedenen Serien (Ergebnis 100). Ebenso die Infoleiste
    /// (Datei 0x44B91–0x44BC2). Termine: 6.2., 10.2., 20.2., 25.2., 22.3., 29.3. – wie die Übersicht „Aufstieg 2.Liga“
    /// im Video (<c>folge07_03307</c>).
    /// </summary>
    public static readonly IReadOnlyList<int> DateIndices = [0, 2, 5, 7, 10, 12];

    /// <summary>
    /// [ORIGINAL] Paarungen: Vierergruppen-Tabelle DGROUP 0x324 („abcd“, „dabc“, „acbd“) über Datei 0x4E7C7 (Aufruf Datei
    /// 0x3068B: n = [DGROUP 0x4DD8 + 2 · Wettbewerb] + 1 = 4, Spieltag 1 … 6, Schleife Datei 0x3071D–0x3074C; ab Spieltag 4
    /// dieselben Zeilen mit getauschtem Heimrecht), Buchstabe = Platz in <see cref="Clubs"/> (DGROUP 0xCFF4 + 8 + 4 · Gruppe, Datei 0x30511). Video
    /// <c>folge07_03307</c>: Berliner SC – EA Kempten, ECD Sauerland – SC Riessersee (6.2.), SC Riessersee – Berliner SC,
    /// EA Kempten – ECD Sauerland (10.2.), Berliner SC – ECD Sauerland (20.2.). Die Auslosung zieht keinen Zufall (0x30427; Verlauf FILE94 TAG54).
    /// </summary>
    internal RelegationGroup(League upper, IReadOnlyList<int> clubs)
    {
        Upper = upper;
        Clubs = clubs;
        var group = new CupGroup(0, clubs);
        Rounds = Enumerable.Range(0, group.RoundCount).Select(r => new MatchDay(r + 1, group.Pairings(r).ToList())).ToList();
    }

    /// <summary>Obere Liga (Bundesliga oder 2. Liga).</summary>
    public League Upper { get; }
    public League Lower => Upper + 1;

    /// <summary>Teilnehmer: zuerst die beiden Letzten der oberen Liga, dann die beiden Ersten der unteren.</summary>
    public IReadOnlyList<int> Clubs { get; }
    public IReadOnlyList<MatchDay> Rounds { get; private set; }
    public IReadOnlyList<MatchResult> Results => WritableResults;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Results"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Results))]
    internal List<MatchResult> WritableResults { get; } = [];

    public int PlayedRounds { get; private set; }
    public bool IsFinished => PlayedRounds >= Rounds.Count;

    public static int RoundOn(int dateIndex) => DateIndices.IndexOf(dateIndex);

    public (int Home, int Away)? MatchOn(int dateIndex, int club)
    {
        var round = RoundOn(dateIndex);
        if (round < 0 || round != PlayedRounds)
            return null;
        foreach (var m in Rounds[round].Matches)
            if (m.Home == club || m.Away == club)
                return m;
        return null;
    }

    /// <summary>Paarungen am Play-off-Termin <paramref name="dateIndex"/>; leer ohne Gruppenspieltag.</summary>
    internal IReadOnlyList<(int Home, int Away)> MatchesOn(int dateIndex) =>
        RoundOn(dateIndex) is >= 0 and var round && round == PlayedRounds ? Rounds[round].Matches : [];

    /// <summary>Trägt den nächsten Gruppenspieltag ein (Berichte in der Folge von <see cref="MatchesOn"/>, <see cref="Playoffs.PlayDate"/>).</summary>
    internal void RecordDate(IReadOnlyList<MatchReport> reports)
    {
        WritableResults.AddRange(Rounds[PlayedRounds].Matches.Select((m, i) =>
            new MatchResult(Upper, PlayedRounds + 1, m.Home, m.Away, reports[i].HomeGoals, reports[i].AwayGoals)));
        PlayedRounds++;
    }

    /// <summary>
    /// Tabelle der Gruppe. [ORIGINAL] em.exe 0x30852 mit Wettbewerb 1 (Aufruf 0x38691 nach jedem Spieltag, Code
    /// DGROUP 0xD0C2 = 1): Punkte, Tore und Sortierung wie die Pokalgruppen (<see cref="CupGroup.Standings"/>).
    /// Ausgangsreihenfolge = Plätze 0x30427 (Datei 0x30511): die beiden Letzten der oberen Liga, dann die beiden Ersten
    /// der unteren (DGROUP 0x5CCB + 10/11 bzw. + 12/13 je Liga) – wie <see cref="Clubs"/>.
    /// </summary>
    public IReadOnlyList<TableRow> Table(IReadOnlyList<Club> clubs) =>
        CupGroup.Standings(clubs, Clubs, Results.GroupBy(r => r.MatchDay)
            .Select(day => day.Select(r => (r.Home, r.Away, r.HomeGoals, r.AwayGoals))));

    /// <summary>Die beiden Vereine, die in der nächsten Saison in der oberen Liga spielen.</summary>
    public IReadOnlyList<int> Qualified(IReadOnlyList<Club> clubs) => Table(clubs).Take(2).Select(r => r.Club.Index).ToList();
}
