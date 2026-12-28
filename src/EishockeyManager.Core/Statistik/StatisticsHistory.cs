namespace EishockeyManager.Core;

/// <summary>Bilanz aus Ligaspielen (2-Punkte-Regel).</summary>
public sealed class MatchBalance
{
    public int PointsPlus { get; internal set; }
    public int PointsMinus { get; internal set; }
    public int GoalsFor { get; internal set; }
    public int GoalsAgainst { get; internal set; }
    public int Wins { get; internal set; }
    public int Losses { get; internal set; }
    public int Draws { get; internal set; }

    internal void Add(int goalsFor, int goalsAgainst)
    {
        GoalsFor += goalsFor;
        GoalsAgainst += goalsAgainst;
        if (goalsFor > goalsAgainst) { Wins++; PointsPlus += 2; }
        else if (goalsFor < goalsAgainst) { Losses++; PointsMinus += 2; }
        else { Draws++; PointsPlus++; PointsMinus++; }
    }

    public MatchBalance Plus(MatchBalance other) => new()
    {
        PointsPlus = PointsPlus + other.PointsPlus, PointsMinus = PointsMinus + other.PointsMinus,
        GoalsFor = GoalsFor + other.GoalsFor, GoalsAgainst = GoalsAgainst + other.GoalsAgainst,
        Wins = Wins + other.Wins, Losses = Losses + other.Losses, Draws = Draws + other.Draws,
    };
}

/// <summary>Eintrag der Ewigen Tabelle eines Vereins.</summary>
public sealed class EternalEntry
{
    public required int Club { get; init; }
    public long Points { get; internal set; }
    public int Championships { get; internal set; }
    public int CupWins { get; internal set; }
    public int EuropeanCupWins { get; internal set; }
}

/// <summary>Abschneiden in der Liga für den Verlauf (Statistiken → Verein) (em.exe kodiert Platz &lt; 50, 0x33–0x35 = Play-Off-Aus, 0x80 = Meister).</summary>
public enum LeagueOutcome
{
    Rank,
    PlayoffQuarterFinal,
    PlayoffSemiFinal,
    PlayoffFinal,
    GermanChampion,
}

/// <summary>Ergebnis eines Pokals für den Verlauf (Statistiken → Verein).</summary>
public enum CupOutcome
{
    NotParticipating,
    Eliminated,
    Winner,
}

/// <summary>Eine Saison eines Managers für den Verlauf (Statistiken → Verein): Verein, Liga, Platz, DEB-Pokal, Europapokal.</summary>
public sealed record ManagerSeasonHistory(
    int Season, int Club, League League, int Rank, LeagueOutcome LeagueOutcome,
    CupOutcome Deb, int DebRound, CupOutcome Europe, bool EuropeFinalRound);

/// <summary>
/// Statistik über Saisons (Paket „wettbewerbe“): Ewige Tabelle der Vereine, Ewige Bilanz und Saisonverlauf je Manager.
/// Fortgeschrieben genau einmal je Saison am Saisonende (<see cref="RecordSeasonStatistics"/>).
/// </summary>
/// <remarks>
/// [ORIGINAL] Punkte der Ewigen Tabelle je Saison (em.exe Datei 0x5667A):
/// Ligaplatz p (0-basiert) → 12 − p, dazu 40 in der Bundesliga bzw. 20 in der 2. Liga; Vereine ohne Liga 0. Die Liga ist die
/// der <b>nächsten</b> Saison (nach Auf- und Abstieg), der Platz der aus der gespielten Saison.
/// Deutscher Meister +15 und als Bundesligist +10; Erster einer unteren Liga +3; DEB-Pokalsieger +25;
/// Europacupsieger +40. Belegt am Video (16:38, nach der ersten Saison): Berliner SC (8. der Oberliga) 5 Punkte,
/// Mannheimer ERC (1. der Bundesliga) 52, Düsseldorfer EG (2., Meister, Europacupsieger) 116.
/// [ORIGINAL] Das Original führt 42 Vereine (Strukturindex 0–41, A197): Die Vereine auf den Plätzen 42–47 rücken nie in die
/// Oberliga nach (re-saisonwechsel.md §3, DOSBox-Beleg) und fehlen in der Ewigen Tabelle (<see cref="SeasonModule.OutsidePlaces"/>).
/// </remarks>
public sealed partial class StatisticsModule
{
    private readonly Dictionary<int, EternalEntry> _eternal = [];
    private readonly Dictionary<int, (MatchBalance Home, MatchBalance Away)> _managerBalance = [];
    private readonly Dictionary<int, List<ManagerSeasonHistory>> _managerHistory = [];

    /// <summary>Saison, für die die Statistik zuletzt fortgeschrieben wurde (Schutz gegen doppelte Buchung).</summary>
    public int StatisticsRecordedSeason { get; private set; } = -1;

    /// <summary>
    /// Ewige Tabelle der Vereine auf den Satzplätzen 0–41 (ohne die Plätze, die nie in die Oberliga nachrücken), sortiert nach Punkten.
    /// [ORIGINAL] em.exe Datei 0x2E36B–0x2E428: Liste der Satzplätze in Satzfolge, dann Tauschsortierung (für jede Stelle i
    /// jede spätere Stelle j: mehr Punkte → tauschen). Bei Gleichstand ist die Folge daher nicht stabil (FILE85: ES WEIßWASSER,
    /// Satz 8, vor KREFELDER EV, Satz 3, beide 52 Punkte).
    /// </summary>
    public IReadOnlyList<EternalEntry> EternalTable
    {
        get
        {
            var neverPromoted = _game.Seasons.OutsidePlaces().Skip(SeasonModule.OutsideDrawPlaces).ToHashSet();
            var clubs = Enumerable.Range(0, NewGame.SelectableClubs).Where(c => !neverPromoted.Contains(c)).ToList();
            var order = _game.Seasons.ClubRecordOrder().Where(clubs.Contains).ToList();
            var list = order.Concat(clubs.Except(order)).Select(Eternal).ToArray();
            for (var i = 0; i < list.Length - 1; i++)
                for (var j = i; j < list.Length; j++)
                    if (list[j].Points > list[i].Points)
                        (list[i], list[j]) = (list[j], list[i]);
            return list;
        }
    }

    /// <summary>Eintrag eines Vereins in der Ewigen Tabelle (0 Punkte, solange er noch keinen hat).</summary>
    public EternalEntry Eternal(int club) =>
        _eternal.TryGetValue(club, out var entry) ? entry : new EternalEntry { Club = club };

    /// <summary>Eintrag eines Vereins zum Schreiben; legt ihn an, wenn er fehlt (Tests der Sortierung).</summary>
    internal EternalEntry EternalEntryFor(int club) =>
        _eternal.TryGetValue(club, out var entry) ? entry : _eternal[club] = new EternalEntry { Club = club };

    /// <summary>Ewige Bilanz eines Managers (Ligaspiele seines jeweiligen Vereins): zu Hause und auswärts.</summary>
    public (MatchBalance Home, MatchBalance Away) ManagerBalance(int manager) =>
        _managerBalance.TryGetValue(manager, out var b) ? b : (new MatchBalance(), new MatchBalance());

    /// <summary>Abgeschlossene Saisons eines Managers (älteste zuerst).</summary>
    public IReadOnlyList<ManagerSeasonHistory> ManagerHistory(int manager) =>
        _managerHistory.TryGetValue(manager, out var list) ? list : [];

    /// <summary>Punkte der Ewigen Tabelle für eine Saison (siehe Klassenbeschreibung).</summary>
    public static int EternalPoints(League? league, int rank0, bool champion, bool cupWinner, bool europeWinner)
    {
        var points = league switch
        {
            League.Bundesliga => 40 + 12 - rank0,
            League.ZweiteLiga => 20 + 12 - rank0,
            League.Oberliga => 12 - rank0,
            _ => 0,
        };
        if (champion)
            points += 15 + (league == League.Bundesliga ? 10 : 0);
        else if (league is League.ZweiteLiga or League.Oberliga && rank0 == 0)
            points += 3;
        if (cupWinner)
            points += 25;
        if (europeWinner)
            points += 40;
        return points;
    }

    /// <summary>
    /// Saisonende (29. April): Ewige Tabelle, Ewige Bilanz der Manager und den Verlauf fortschreiben. Wird aus
    /// <see cref="SeasonModule.FinishSeason"/> nach dem Zwangsabstieg aufgerufen (vorher aus
    /// <c>GameState.Integration.cs</c> davor); ein zweiter Aufruf in derselben Saison ändert nichts.
    /// </summary>
    internal void RecordSeasonStatistics()
    {
        if (StatisticsRecordedSeason == _game.Season || _game.Seasons.CurrentRecord is not { } record)
            return;
        StatisticsRecordedSeason = _game.Season;

        // [ABWEICHUNG] Ohne gespielte Liga (Modus „nur Weltkugel“) bleibt die Ewige Tabelle stehen. Das Original ruft 0x5667A ohne Prüfung des
        // Spielmodus und schreibt jede Saison Punkte und den stehenden Titelträgern einen weiteren Titel gut.
        var worldOnly = _game.National.WorldOnly;
        int? leagueChampion = record.Titles.TryGetValue(Title.GermanChampion, out var c) ? c : null;
        if (!worldOnly || IsOriginalEternalTable)
            AddEternalSeason(record, leagueChampion, worldOnly);

        for (var m = 0; m < _game.Managers.Count; m++)
        {
            var manager = _game.Managers[m];
            if (manager.Dismissed)
                continue;
            var club = manager.ClubIndex;
            if (!_managerBalance.TryGetValue(m, out var balance))
                _managerBalance[m] = balance = (new MatchBalance(), new MatchBalance());
            foreach (var r in _game.Cups.Results.Where(r => r.Involves(club)))
            {
                var (goalsFor, against, home) = r.For(club);
                (home ? balance.Home : balance.Away).Add(goalsFor, against);
            }

            if (!_managerHistory.TryGetValue(m, out var list))
                _managerHistory[m] = list = [];
            var league = _game.Clubs[club].League ?? League.Oberliga;
            var rank = record.FinalTables[league].ToList().IndexOf(club) + 1;
            var outcome = LeagueOutcomeOf(club, leagueChampion);
            if (worldOnly)
                (rank, outcome) = (1, WorldOnlyLeagueOutcome(club, league));
            // [ORIGINAL] Datei 0x55C87–0x55CC4: Byte +0xE6 des Managers, Bit 7 für den Verein in DGROUP 0x387 (Pokalsieger).
            var inDebCup = manager.DebCupStage != Manager.NotInDebCup;
            list.Add(new ManagerSeasonHistory(_game.Season, club, league, rank, outcome,
                _game.Cups.DebCup?.Winner == club ? CupOutcome.Winner : inDebCup ? CupOutcome.Eliminated : CupOutcome.NotParticipating,
                inDebCup ? Math.Clamp(manager.DebCupStage - 1, 0, DebCup.RoundCount) : 0,
                _game.Cups.EuropeanCup is { } ec && ec.Draw.Contains(club) ? (ec.Winner == club ? CupOutcome.Winner : CupOutcome.Eliminated) : CupOutcome.NotParticipating,
                _game.Cups.EuropeanCup?.FinalRound?.Contains(club) ?? false));
        }
    }

    private static readonly ComparisonSwitch s_originalEternalTable = new();

    /// <summary>
    /// [REMAKE] Vergleichsschalter „Ewige Tabelle auch ohne gespielte Liga fortschreiben wie im Original“ (<see cref="ComparisonSwitch"/>;
    /// Datei 0x5667A, <see cref="RecordSeasonStatistics"/>).
    /// </summary>
    public static ComparisonScope OriginalEternalTable() => s_originalEternalTable.Begin();

    /// <summary>Gilt der Vergleichsschalter <see cref="OriginalEternalTable"/> im laufenden Ablauf?</summary>
    public static bool IsOriginalEternalTable => s_originalEternalTable.IsOn;

    /// <summary>Punkte und Titel der abgeschlossenen Saison in der Ewigen Tabelle gutschreiben (Datei 0x5667A).</summary>
    private void AddEternalSeason(SeasonRecord record, int? champion, bool worldOnly)
    {
        var cupWinner = _game.Cups.DebCup?.Winner;
        var europeWinner = _game.Cups.EuropeanCup?.Winner;
        // [ORIGINAL] 0x5667A liest die Titelträger DGROUP 0xD0E6, 0x387 und 0x388 ohne Prüfung des Spielmodus: Im Modus „nur Weltkugel“
        // bekommen die Träger des letzten Stands Punkte und Titel in jeder Saison erneut (TAG06 → TAG07: Sätze 10 und 6 je 77 Punkte und
        // ein Titel).
        if (worldOnly)
        {
            champion = _game.Cups.PreviousTitleHolder(Title.GermanChampion, EuropeanCup.InitialChampion);
            cupWinner = _game.Cups.PreviousTitleHolder(Title.CupWinner, _game.Cups.InitialDebCupWinner);
            europeWinner = _game.Cups.PreviousTitleHolder(Title.EuropeanCupWinner, EuropeanCup.InitialWinner);
        }

        for (var club = 0; club < NewGame.SelectableClubs; club++)
        {
            var played = _game.Clubs[club].League;
            var rank0 = played is { } l ? record.FinalTables[l].ToList().IndexOf(club) : -1;
            // [ORIGINAL] (S-K4): em.exe ruft Datei 0x5667A erst nach dem Austausch (Datei 0x563AF). Die
            // Ligapunkte hängen am neuen Vereinsplatz (Index < 12 → 40, < 24 → 20, > 35 → 0, Datei 0x566B8–0x56718), der Platz am
            // Tabellensatz, der mit dem Verein getauscht wurde (gespielte Saison). DOSBox-Beleg `file14_3`: ES Weißwasser,
            // Aufsteiger als Zweiter der 2. Liga, 51 = 40 + 12 − 1; Krefelder EV (Letzter, in der Oberliga geblieben) 1.
            // [ORIGINAL] A698: Nachrücker in die Oberliga (vorher ohne Liga) bekommen 12 − Platzfeld des mitgewanderten Tabellensatzes,
            // bei Platzfeld 0 dazu 3 (Datei 0x566E4–0x56718, 0x5677A–0x56793, 0x364B7–0x3653A, 0x51115): ohne Ligavergangenheit
            // 12 − 0 + 3 = 15 (Probe FILE14: TEV Miesbach Platzfeld 0, 15 Punkte; FILE13: 0); Rückkehrer behalten ihr altes Platzfeld
            // (<see cref="Club.StoredTableRank"/>, 0 = Platz 1).
            var league = record.NextLeague(club, played);
            if (rank0 < 0)
                rank0 = league is null ? -1 : _game.Clubs[club].StoredTableRank;
            // [ORIGINAL] Ohne Ligaspiele bleibt das Platzfeld 0x8288 jedes Tabellensatzes 0 (= Platz 1): 52, 35 (32 + 3) und 15 Punkte.
            if (worldOnly)
                rank0 = 0;
            var points = EternalPoints(league, Math.Max(0, rank0), champion == club, cupWinner == club, europeWinner == club);
            if (points == 0 && champion != club && cupWinner != club && europeWinner != club)
                continue;
            if (!_eternal.TryGetValue(club, out var entry))
                _eternal[club] = entry = new EternalEntry { Club = club };
            entry.Points += points;
            if (champion == club) entry.Championships++;
            if (cupWinner == club) entry.CupWins++;
            if (europeWinner == club) entry.EuropeanCupWins++;
        }
    }

    /// <summary>
    /// Ligaeintrag des Verlaufs im Modus „nur Weltkugel“. [ORIGINAL] Der Saisonwechsel schreibt ihn ohne Prüfung des Spielmodus (Datei
    /// 0x55B48–0x55C52): Das Platzfeld des letzten Spieltags (0x43BED) ist ohne Ligaspiele 0, also Platz 1. In der Bundesliga
    /// sucht er dann den Vereinssatz auf den Play-off-Plätzen DGROUP 0x5D3B + 13 … 8 (Datei 0x55B91–0x55BD2); dort stehen Nullen, Satz 0 trifft
    /// sofort (0x35 „ENDSPIEL“), jeder andere nie (0x33 „VIERTELFINALE“; Beleg file80-weltkugel TAG06 → TAG07).
    /// [ABWEICHUNG] Ist der Verein der Titelträger des Ausgangsstands (DGROUP 0xD0E6, 0x387), schreibt ihm das Original jede Saison
    /// Meisterschaft und Pokalsieg gut; das Remake nicht, wie in der Ewigen Tabelle (<see cref="RecordSeasonStatistics"/>).
    /// </summary>
    private LeagueOutcome WorldOnlyLeagueOutcome(int club, League league) =>
        league != League.Bundesliga ? LeagueOutcome.Rank
        : _game.Seasons.ClubRecordOrder()[0] == club ? LeagueOutcome.PlayoffFinal
        : LeagueOutcome.PlayoffQuarterFinal;

    private LeagueOutcome LeagueOutcomeOf(int club, int? champion)
    {
        if (champion == club)
            return LeagueOutcome.GermanChampion;
        if (_game.Seasons.Playoffs is not { } playoffs || !playoffs.Seeds.Contains(club))
            return LeagueOutcome.Rank;
        var round = playoffs.Rounds.Select((r, i) => (r, i)).Last(x => x.r.Any(s => s.Involves(club))).i;
        return round switch
        {
            0 => LeagueOutcome.PlayoffQuarterFinal,
            1 => LeagueOutcome.PlayoffSemiFinal,
            _ => LeagueOutcome.PlayoffFinal,
        };
    }
}
