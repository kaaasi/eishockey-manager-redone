namespace EishockeyManager.Core;

/// <summary>Abschnitt der laufenden Saison.</summary>
public enum SeasonPhase
{
    /// <summary>Hauptrunde, Play-Offs, Pokale.</summary>
    Running,

    /// <summary>Vereinssaison beendet (ab 14. April): Infoleiste zeigt „Saisonende“, nur noch WM-Termine.</summary>
    ClubSeasonOver,

    /// <summary>Saisonende erreicht (29. April): Bildschirm „Saisonende“, danach <see cref="GameState.StartNextSeason"/>.</summary>
    SeasonOver,

    /// <summary>Gewählte Spieldauer abgelaufen oder alle Manager entlassen.</summary>
    GameOver,

    /// <summary>
    /// Saisonwechsel, Verhandlungen der ausgelaufenen Verträge (<see cref="GameState.StartNextSeasonWithRenewals"/>); neue Namen im
    /// Pool, Sommerpause und Wettbewerbe folgen erst danach (<see cref="GameState.CompleteSeasonStart"/>).
    /// </summary>
    Renewals,
}

/// <summary>
/// Saisonablauf über mehrere Jahre: Zeitleiste Tag für Tag nach dem Kalender des Originals, Play-Offs,
/// Aufstiegsrunden, Auf- und Abstieg, neue Saison, Spielende.
/// </summary>
/// <remarks>
/// „und tschüß…“ (<see cref="Continue"/>) spielt den aktuellen Tag und läuft dann Tag für Tag weiter – auch über
/// spielfreie Tage –, bis wieder ein Verein eines Managers spielt. Das Hauptmenü zeigt also immer das Datum des
/// <b>nächsten</b> eigenen Spiels (Beleg: Video, Saison 1995/96 springt vom 44. Spieltag direkt zum 14. April,
/// weil BK Oldenburg weder Play-Offs noch Aufstiegsrunde spielt).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Tag seit Saisonbeginn, den das Hauptmenü zeigt (Tag des nächsten eigenen Spiels).</summary>
    public int CurrentDay { get; private set; }

    public SeasonPhase Phase { get; private set; } = SeasonPhase.Running;

    public bool IsGameOver => Phase == SeasonPhase.GameOver;

    /// <summary>Play-Offs der laufenden Saison (ab Ende der Hauptrunde).</summary>
    public Playoffs? Playoffs { get; private set; }

    /// <summary>Aufstiegsrunden Bundesliga/2. Liga und 2. Liga/Oberliga (ab Ende der Hauptrunde).</summary>
    public List<RelegationGroup> RelegationGroups { get; } = [];

    /// <summary>Alle Spiele der Play-Offs dieser Saison.</summary>
    public List<KnockoutMatch> PlayoffResults { get; } = [];

    /// <summary>Abgeschlossene Saisons, älteste zuerst.</summary>
    public List<SeasonRecord> History { get; } = [];

    /// <summary>Ergebnis der gerade beendeten Saison (ab Ende der Vereinssaison bis zum Start der nächsten).</summary>
    public SeasonRecord? CurrentRecord { get; private set; }

    /// <summary>Weitere Wettbewerbe (DEB-Pokal, Europapokal, WM), siehe <see cref="ISeasonCompetition"/>.</summary>
    public List<ISeasonCompetition> Competitions { get; } = [];

    /// <summary>Manager, die noch im Spiel sind.</summary>
    public IEnumerable<Manager> ActiveManagers => Managers.Where(m => !m.Dismissed);

    /// <summary>Anzahl der Saisons laut Spielvorbereitung oder null (unbegrenzt).</summary>
    public int? SeasonLimit => Setup.Duration switch
    {
        GameDuration.EineSaison => 1,
        GameDuration.DreiSaisons => 3,
        GameDuration.FuenfSaisons => 5,
        _ => null,
    };

    /// <summary>Nummer des nächsten Ligaspieltags, wenn heute ein Ligaspieltag ist (Infoleiste „n.Spieltag“).</summary>
    public int? UpcomingLeagueMatchDay =>
        Phase == SeasonPhase.Running && !RegularSeasonOver && SeasonCalendar.Events(CurrentDay).HasFlag(DayEvents.League)
            ? PlayedMatchDays + 1
            : null;

    /// <summary>
    /// Nächstes Spiel eines Vereins für die Infoleiste: heute, sonst das nächste Ligaspiel; null nach der Vereinssaison
    /// oder ohne weiteres Spiel.
    /// </summary>
    public (Club Opponent, bool Home, Competition Competition)? UpcomingMatch(int club)
    {
        // Das Nationalteam des Bundestrainers spielt die WM nach der Vereinssaison.
        if (Phase != SeasonPhase.Running && !(Phase == SeasonPhase.ClubSeasonOver && NationalCoach?.Nation == club))
            return null;
        if (MatchOn(CurrentDay, club) is { } today)
            return (Clubs[today.Opponent], today.Home, today.Competition);
        return NextLeagueMatch(club) is { } league ? (league.Opponent, league.Home, Competition.League) : null;
    }

    /// <summary>Spiel eines Vereins an einem Tag (nur für heute und Tage, deren Paarungen schon feststehen).</summary>
    public (int Opponent, bool Home, Competition Competition)? MatchOn(int day, int club)
    {
        var events = SeasonCalendar.Events(day);
        if (events == DayEvents.SeasonEnd)
            return null;

        if (events.HasFlag(DayEvents.League) && SeasonCalendar.LeagueMatchDays(LeagueMatchDays).ToList().IndexOf(day) == PlayedMatchDays
            && NextLeagueMatch(club) is { } league)
            return (league.Opponent.Index, league.Home, Competition.League);

        if (events.HasFlag(DayEvents.Playoffs))
        {
            var index = PlayoffDateIndex(day);
            if (Playoffs?.SeriesOn(index, club) is { } series)
            {
                var (home, away) = series.NextPairing;
                return (home == club ? away : home, home == club, Competition.Playoffs);
            }
            foreach (var group in RelegationGroups)
                if (group.MatchOn(index, club) is { } m)
                    return (m.Home == club ? m.Away : m.Home, m.Home == club, Competition.Relegation);
        }

        foreach (var competition in Competitions)
            if ((events & competition.Days) != 0 && competition.MatchOn(this, day, club) is { } c)
                return (c.Opponent, c.Home, competition.Kind);
        return null;
    }

    private static int PlayoffDateIndex(int day) => SeasonCalendar.DaysOf(DayEvents.Playoffs).ToList().IndexOf(day);

    internal bool ManagerPlaysOn(int day) =>
        ActiveManagers.Any(m => MatchOn(day, m.ClubIndex) is not null) || NationalCoachPlaysOn(day); // Bundestrainer:

    /// <summary>
    /// „und tschüß…“ des Managers am Zug. Im Hot-Seat gibt es zunächst nur den Zug an den nächsten aktiven Manager
    /// weiter (leere Liste, siehe <c>GameState.HotSeat.cs</c>). Bestätigt der letzte offene Manager, spielt es den
    /// aktuellen Tag und alle folgenden Tage bis zum nächsten Spiel eines Managers, bis zum Ende der Vereinssaison
    /// oder bis zum Saisonende, und beginnt eine neue Bereitschaftsphase. Liefert, was die Oberfläche zeigen soll.
    /// </summary>
    public IReadOnlyList<SeasonStep> Continue()
    {
        if (Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
            throw new InvalidOperationException("Die Saison ist zu Ende – zuerst StartNextSeason() aufrufen.");
        CompleteSeasonStart(); // offene Verhandlungen am Saisonende enden vor dem ersten Tag wie „Abbruch“
        if (PassTurn() || PassNationalTurn()) // Zug des Bundestrainers im Modus 4:
            return [];

        List<SeasonStep> steps;
        try
        {
            steps = RunDays();
        }
        finally
        {
            runningSteps = null; // MatchEngine.LiveDriver.cs
        }
        // [ORIGINAL] Nach dem Fenster „Saisonende“ folgt der Saisonwechsel ohne Hauptmenü: Der nächste Zug beginnt erst in der neuen
        // Saison (OpenSeasonTurns), dort zieht 0x44E3F.
        if (Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
            ResetTurns();
        else
            StartTurns();
        return steps;
    }

    private List<SeasonStep> RunDays()
    {
        var steps = new List<SeasonStep>();
        runningSteps = steps; // Schritte vor einem Live-Halt, MatchEngine.LiveDriver.cs
        // Im Modus „nur Weltkugel“ springt der erste Tag der Saison zur WM.
        if (SkipToWorldCup())
        {
            // [ORIGINAL] Datei 0x54CEE–0x54D38 zählt ohne Tageslauf bis zum ersten WM-Tag; der Halt
            // dort ist der gesicherte Stand (FILE11, FILE21), sein Tageswechsel gilt als gerechnet. OpenWorldOnlyLoopDay rechnet an
            // diesem Tag nichts (Schritte (c)/(d) erst ab dem Tag danach).
            OpenDay(CurrentDay);
            return steps;
        }
        var turnsTaken = true; // der erste Tag ist der des Halts: Seine Managerzüge sind gelaufen
        while (true)
        {
            ProcessDay(CurrentDay, steps, turnsTaken);
            turnsTaken = false;
            if (Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
                return steps;
            CurrentDay++;
            // Der Tageswechsel nach den Spielen des Vortags (Tagesabschluss, Takt, Listenwechsel) liegt im Original
            // vor den Managermenüs des neuen Tages (Datei 0x55204–0x552D3, dann 0x54E3F–0x54EF4) – also vor dem Halt.
            OpenDay(CurrentDay);
            // Nach der Vereinssaison hält das Original am 14. April an („Saisonende“ in der Infoleiste)
            if (Phase == SeasonPhase.ClubSeasonOver && CurrentDay == SeasonCalendar.ClubSeasonEnd + 1)
                return steps;
            if (CurrentDay != SeasonCalendar.SeasonEnd && ManagerPlaysOn(CurrentDay))
                return steps;
        }
    }

    // ---- Anschlusspunkte für andere Pakete (in deren eigener partial-Datei implementieren) -------------

    /// <summary>
    /// Jeder Tag der Zeitleiste nach den Managermenüs, bevor dessen Spiele ausgetragen werden. Der Tageswechsel
    /// davor läuft in <see cref="OnDayOpen"/>.
    /// </summary>
    partial void OnDayManager(int day);

    /// <summary>
    /// Tageswechsel zum Tag <paramref name="day"/> vor dessen Managermenüs (Tagesabschluss, Takt 0x07169,
    /// Listenwechsel). [ORIGINAL] Datei 0x55204–0x552D3 nach den Spielen des Vortags, Züge Datei 0x54E3F–0x54EF4 vor dem Menü 0x44E22.
    /// </summary>
    partial void OnDayOpen(int day);

    /// <summary>
    /// Ist der Tageswechsel zu <see cref="CurrentDay"/> schon gerechnet (<see cref="OpenDay"/>)? Die Zeitleiste rechnet ihn vor dem
    /// Halt; nur Spielstände vor Schema 45 holen ihn vor den Spielen des Tages nach (R725-05).
    /// [ORIGINAL] Tag 0: Spiel und Saison beginnen mit Index 0 (Datei 0x565A1) und dem
    /// Zähler aus DGROUP 0x6AF (Datei 0x565A7–0x565B0, 0x43A93; [0x6AF] = 0, FILE14: Zähler 1), der erste Tageswechsel läuft vor dem ersten Menü (Datei 0x54D41 → 0x55073 → 0x55204,
    /// Zähler 1 = 10. September; FILE01: 1/1) mit Tagesabschluss 0x3ED01/0x3F833 je Manager (<see cref="OpenStartDay"/>).
    /// </summary>
    public bool DayOpened { get; private set; }

    private void OpenDay(int day)
    {
        if (DayOpened)
            return;
        DayOpened = true;
        RecordDayRunMonth(day); // DGROUP 0xA8A0 (GameState.MatchDayFields.cs)
        OnDayOpen(day);
    }

    /// <summary>
    /// Tageswechsel zu Tag 0 vor dem ersten Menü eines neuen Spiels bzw. einer neuen Saison. [ORIGINAL] Spiel- und
    /// Saisonstart setzen Index 0xA969 auf 0 und Zähler DGROUP 0x3B7 auf [0x6AF] (Datei 0x565A1, 0x565A7–0x565B0, 0x43A93; [0x6AF] = 0, also
    /// Zähler 0); das Tagesbyte des Index 0 ist 0, der
    /// Hauptweg springt bei Datei 0x54D5C nach 0x55073 und von dort ohne Menü zum Tageswechsel Datei 0x55204 (Zähler 1, Tagesabschluss
    /// je Manager, Takt nicht: Zähler 1 ≢ 0, 4), danach Neuaufstellungen und Listenwechsel-Wurf von Manager 0 vor dessen Menü.
    /// Im Modus „nur Weltkugel“ nicht (Datei 0x54CEE: eigener Weg zur WM, <see cref="SkipToWorldCup"/>).
    /// </summary>
    internal void OpenStartDay()
    {
        if (!WorldOnly && CurrentDay == 0 && Phase == SeasonPhase.Running)
            OpenDay(0);
    }

    /// <summary>Neue Saison hat begonnen (Finanzbuch, Stadion …).</summary>
    partial void OnNewSeasonManager();

    /// <summary>Neue Saison hat begonnen (Alter, Verträge, Talente …).</summary>
    partial void OnNewSeasonTeam();

    /// <summary>
    /// [ORIGINAL] Merker „Managerverein spielt“ (em.exe Datei 0x36FEA–0x3700B, geprüft bei 0x37028; Sätze DGROUP 0xA729 + m
    /// gelöscht 0x32AA3, gesetzt 0x545A6/0x547C7, zurückgesetzt 0x54FF3): wird <b>einmal je Tag</b> vor den ersten Spielen
    /// gebildet und gilt nur innerhalb dieses Tages (statisch je Thread, damit nicht im Spielstand: SaveGame speichert alle Instanzfelder). Nur gesetzt, wenn
    /// <see cref="GameOptions.ManagerDayMinuteLoop"/> an ist; <c>MatchEngine.PlayWithEvents</c> liest nur diesen Wert
    /// (nicht je Paarung neu über <see cref="ManagerPlaysOn"/>, das mit dem Spielfortschritt kippt).
    /// </summary>
    [ThreadStatic]
    internal static bool ManagerDayFlag;

    private void ProcessDay(int day, List<SeasonStep> steps) => ProcessDay(day, steps, turnsTaken: false);

    /// <param name="turnsTaken">Hat die Zeitleiste an diesem Tag gehalten und sind die Managerzüge gelaufen (Würfe des
    /// Listenwechsels bis zum letzten aktiven Manager schon beim Weitergeben, <see cref="RollListChangesThrough"/>)?</param>
    private void ProcessDay(int day, List<SeasonStep> steps, bool turnsTaken)
    {
        ManagerDayFlag = false;
        try
        {
            OpenDay(day);
            DayOpened = false;
            if (turnsTaken && Phase == SeasonPhase.Running)
                AgeMessagesAfterMenus();
            using (Draws.Scope(DrawScopes.ListChange))
                MainPathRemainingListChanges(day, turnsTaken);
            ProcessDayCore(day, steps);
        }
        finally
        {
            ManagerDayFlag = false;
        }
    }

    private void ProcessDayCore(int day, List<SeasonStep> steps)
    {
        var youthDone = TakeYouthOfDayDone();
        OnDayManager(day);
        CleanLineups();
        CheckDismissed();
        if (Phase == SeasonPhase.GameOver)
        {
            // [REMAKE] (SW-02; nur noch mit ausgeschiedenen Managern aus älteren Spielständen): Sind am
            // 29. April alle Manager ausgeschieden, schließt die Saison noch ab (Titel, Austausch, Ewige Tabelle, Chronik) – wie
            // beim Ausscheiden eines Teils der Manager; ausgeschiedene Manager erhalten weder Platz noch Prämie. Kein
            // SeasonEndStep: die Oberfläche zeigt direkt das Spielende.
            if (day == SeasonCalendar.SeasonEnd)
            {
                FinishSeason();
                Phase = SeasonPhase.GameOver;
            }
            return;
        }
        using (Draws.Scope(DrawScopes.Youth))
            YouthAfterMenus(day, youthDone); // (A384/A670): nach den Menüs, vor den Spielen
        MarkShortHandedClubs(); // Wertung 0:2/2:0 vor den Spielen des Tages
        ManagerDayFlag = Options.ManagerDayMinuteLoop && ManagerPlaysOn(day); // Merker vor den ersten Spielen des Tages

        var events = SeasonCalendar.Events(day);
        if (day == SeasonCalendar.ClubSeasonEnd)
        {
            FinishClubSeason();
            return;
        }
        if (day == SeasonCalendar.SeasonEnd)
        {
            using (Draws.Scope(DrawScopes.SeasonChange))
                FinishSeason();
            steps.Add(new SeasonEndStep(day));
            return;
        }

        using var matchDay = Draws.Scope(DrawScopes.MatchDay);
        if (events.HasFlag(DayEvents.League) && !RegularSeasonOver)
        {
            PlayNextMatchDay();
            steps.Add(new MatchesStep(day, Competition.League, ManagerInvolved: true));
            if (LeagueTablesAfterMatchDay(day) is { } tables) // Tabellenseiten nach dem Spieltag (MatchDayTables.cs)
                steps.Add(tables);
            if (RegularSeasonOver)
                StartPlayoffs();
        }

        if (events.HasFlag(DayEvents.Playoffs))
            PlayPlayoffDay(day, steps);

        foreach (var competition in Competitions)
            if ((events & competition.Days) != 0)
                competition.PlayDay(this, day, steps);
    }

    /// <summary>Nach dem letzten Spieltag der Hauptrunde: Play-Offs und Aufstiegsrunden aus den Abschlusstabellen.</summary>
    private void StartPlayoffs()
    {
        var tables = FinalTables();
        Playoffs = new Playoffs(tables[League.Bundesliga].Take(Playoffs.Teams).ToList());
        ClearFriendlyRow(); // 0x31934(0) → 0x30427 (GameState.WorldCupRow.cs)
        RelegationGroups.Clear();
        foreach (var upper in new[] { League.Bundesliga, League.ZweiteLiga })
        {
            var top = tables[upper];
            var bottom = tables[upper + 1];
            RelegationGroups.Add(new RelegationGroup(upper, [top[^2], top[^1], bottom[0], bottom[1]], OriginalRandom));
        }
    }

    /// <summary>Abschlusstabellen der Hauptrunde (Vereinsindizes, Platz 1 zuerst).</summary>
    /// <remarks>Im Modus „nur Weltkugel“ ohne Vorsaison gilt die Startordnung des Originals (<see cref="WorldOnlyStartTable"/>, A671).</remarks>
    public Dictionary<League, IReadOnlyList<int>> FinalTables() =>
        Enum.GetValues<League>().ToDictionary(l => l,
            l => (WorldOnly ? ImportedPlaceList(l)?.Order.ToList() : null) ?? WorldOnlyStartTable(l) ?? LeagueTable.Compute(this, l, TableView.Gesamt, PlayedMatchDays).Select(r => r.Club.Index).ToList());

    private void PlayPlayoffDay(int day, List<SeasonStep> steps)
    {
        var index = PlayoffDateIndex(day);
        if (Playoffs is null || index < 0)
            return;
        if (index == 0)
            steps.Add(new BannerStep(day, "Play-Off / Aufstiegsrunden"));

        var managerClubs = ActiveManagers.Select(m => m.ClubIndex).ToHashSet();
        bool Involves(int home, int away) => managerClubs.Contains(home) || managerClubs.Contains(away);

        var hadChampion = Playoffs.Champion is not null;
        var playoffGames = Playoffs.PlayDate(index, day, this, OriginalRandom);
        PlayoffResults.AddRange(playoffGames);
        var relegationGames = RelegationGroups.SelectMany(g => g.PlayDate(index, this, OriginalRandom)).ToList();
        SettlePostseasonMatches(playoffGames.Select(g => (g.Home, g.Away)) // gemeinsame Spielabrechnung
            .Concat(relegationGames.Select(g => (g.Home, g.Away))));
        // [ORIGINAL] Begegnungstabellen auch für Play-offs (Datei 0x3165B, nur gespielte Spiele) und Aufstiegsrunden (0x30942,
        // Wettbewerb 1, Tore wie die Tabelle über CupGroup.TableGoals) (A111).
        RecordMeetings(playoffGames);
        foreach (var g in relegationGames)
            RecordMeeting(g.Home, g.Away, CupGroup.TableGoals(g.HomeGoals), CupGroup.TableGoals(g.AwayGoals));

        var playoffInvolved = playoffGames.Any(g => Involves(g.Home, g.Away));
        var relegationInvolved = relegationGames.Any(g => Involves(g.Home, g.Away));
        if (playoffInvolved)
            steps.Add(new MatchesStep(day, Competition.Playoffs, true));
        if (relegationInvolved)
            steps.Add(new MatchesStep(day, Competition.Relegation, true));
        if (!playoffInvolved && !relegationInvolved && playoffGames.Count + relegationGames.Count > 0)
            steps.Add(new MatchesStep(day, Competition.Playoffs, false));
        if (!hadChampion && Playoffs.Champion is { } champion)
            steps.Add(new TrophyStep(day, Title.GermanChampion, champion));
    }

    /// <summary>13. April: Auf- und Abstieg stehen fest.</summary>
    private void FinishClubSeason()
    {
        var tables = FinalTables();
        var record = new SeasonRecord { Season = Season, FinalTables = tables };
        if (Playoffs?.Champion is { } champion)
            record.Titles[Title.GermanChampion] = champion;

        // [ORIGINAL] Reihenfolge der Gruppentabelle (Datei 0x56157–0x5636D): em.exe paart den nächsten Aufsteiger unter
        // den ersten beiden mit dem nächsten Absteiger unter den Plätzen 3 und 4 (Tausch 0x36169) – Grundlage der
        // Startordnung der Folgesaison (LeagueTable.SuccessorOrder). Zwangsabstieg: 29. April
        // (SeasonFlow.Zwangsabstieg.cs).
        foreach (var group in RelegationGroups)
            RecordRelegationGroup(record, group, group.Table(Clubs).Select(r => r.Club.Index).ToList());

        // Oberliga-Austausch (Tauschgruppe 2) erst am 29. April in FinishSeason (T03/A661).

        CurrentRecord = record;
        Phase = SeasonPhase.ClubSeasonOver;
    }

    /// <summary>Stellen in <see cref="FinishSeason"/>, an denen <see cref="SeasonEndObserver"/> gerufen wird (nur Tests).</summary>
    internal enum SeasonEndCheckpoint
    {
        /// <summary>Nach den Titeln, vor den Kennungen bester Torhüter und Topscorer (Datei 0x5576B–0x55791).</summary>
        SinglePremiums,
        /// <summary>Nach der Ewigen Tabelle, vor der großen Wanderung (Datei 0x56448).</summary>
        Drift,
        /// <summary>Nach der Wanderung, vor den 40 Würfen der Länder (Datei 0x5644E, 0x35EE3–0x35FC9).</summary>
        NationMix,
        /// <summary>Nach den Ländern, vor der Ligamischung (Datei 0x36013 ff.).</summary>
        LeagueMix,
        /// <summary>Vor der ersten Poolschleife im Zug von Manager 0 (Datei 0x2743B), nach dessen Prämien und Jugend.</summary>
        SquadRun,
    }

    /// <summary>
    /// Nur Tests: wird in <see cref="FinishSeason"/> an den Stellen <see cref="SeasonEndCheckpoint"/> gerufen (Stromstand
    /// und Teamwerte dort). Je Thread, damit parallele Tests sich nicht stören; kein Teil des Spielstands.
    /// </summary>
    [ThreadStatic]
    internal static Action<SeasonEndCheckpoint, GameState>? SeasonEndObserver;

    /// <summary>29. April: Titel, Prämien, Ereignisse; Spielende nach der gewählten Dauer.</summary>
    private void FinishSeason()
    {
        if (CurrentRecord is null)
            FinishClubSeason();
        var record = CurrentRecord!;
        ValidateSeasonSquads(); // vor jeder Änderung des Saisonendes
        foreach (var competition in Competitions)
            if (competition is { Title: { } title, Winner: { } winner })
                record.Titles[title] = winner;
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.SinglePremiums, this);
        // [ORIGINAL] Kennungen bester Torhüter und Topscorer: 0xC8:0x20(1) = 0x25E30 für jeden Manager (Datei 0x5576B–0x55791,
        // Ergebnis in [bp-0x12 + 2 · Manager]) vor dem Saisonwechsel der Jugendteams, dem Austausch und dem Fenster
        // „Saisonende“ – also vor jeder Jugend am Saisonende. Ein Jugendspieler, der einen freien Poolplatz übernimmt, behält dessen
        // Saisonstatistik (0x06D7F schreibt Pool +0x1B/+0x1C/+0x1F nicht, 0x42CB1 kopiert sie in den Kaderplatz;
        // tools/reverse-engineering/abgleich/r33_jugend_poolplatz.py); die Kennungen der späteren Manager hängen davon nicht ab.
        var rankingPremiums = Managers.ToDictionary(m => m, RankingPremiumEvents);
        ReturnNominatedClubs(NationalCoach?.Squad ?? []); // [ORIGINAL] Datei 0x557A5–0x557E3 (CupsNational.GameState.cs)
        // [ORIGINAL] Saisonwechsel der Jugendteams je Manager (0x3A13B, Datei 0x55889 in der Managerschleife
        // Datei 0x55861–0x55DC1) vor dem Zwangsabstieg und vor dem Fenster (Datei 0x5645D), das die Junioren-Stärke für die Jugend
        // am Saisonende liest (SeasonFlow.SeasonEndYouth.cs). Vorher erst im Saisonwechsel (StartFinanceSeason).
        SeasonEndYouthTeams();
        var forced = ApplyForcedRelegation(record); // (S-K3): Statusbit 0x04, nach den Titelbits
        // Oberliga-Austausch wie em.exe (SeasonFlow.Oberliga.cs).
        // [ORIGINAL] T03/A661 (docs/archiv/analyse/re-abweichungen.md T03): Der Zug random(36, 41) (Datei 0x56275) und die
        // Tausche 0x36169 der Gruppe 2 stehen am 29. April im Austausch aller Gruppen (Datei 0x56137–0x5636D) nach dem
        // Zwangsabstieg und vor Ewiger Tabelle, Wanderung und Mischung; zwischen Datei 0x56130 und 0x56476 schreibt nichts Tageszähler
        // oder Tagesindex. April (FinishClubSeason).
        // [ORIGINAL] auch im Modus „nur Weltkugel“ (A163, docs/archiv/analyse/re-runde-13.md): Datei 0x56238–0x56284
        // ohne Modusprüfung über die ungespielte Platzliste DGROUP 0x5CCB (= Startordnung, LeagueTable.StartOrder). Ohne Ligaspiele
        // gibt es keine Aufstiegsrunden, zwischen 1. Liga, 2. Liga und Oberliga wechselt niemand. Spielstände FILE20 → FILE21:
        // HEC HEILBRONN und EC BAD TÖLZ (Plätze 34/35) gehen, EHC STRAUBING und ESV KÖNIGSBRUNN (Plätze 37/41) rücken nach;
        // 1. und 2. Liga mit denselben zwölf Namen. [ORIGINAL] A671: Steht im Modus 1 der (nie geführte) Verein des Managers auf den
        // letzten beiden Plätzen, bleibt er wie in den anderen Modi (Doppeltausch; Vereinsfeld +0x16 = 1 auch im Modus 1, FILE18/54).
        // Beleg FILE92 → FILE93: Managerverein (Platz 12) bleibt auf Platz 12, EC BAD TÖLZ (Platz 11) geht, REV BREMERHAVEN rückt nach.
        // [APPROX] Spielstände aus der Zeit zwischen 13. und 29. April, die älter als diese Regel sind, haben schon gezogen: dann nicht erneut.
        if (record.LeftOberliga.Count == 0)
        {
            using (Draws.Scope(DrawScopes.SeasonChangeExchange))
                ExchangeOberliga(record.FinalTables[League.Oberliga], record);
        }
        // [ORIGINAL] Ewige Tabelle nach dem Austausch (Datei 0x563AF ruft 0x5667A), mit der Liga der nächsten Saison
        // (StatisticsHistory.cs). Ewige Bilanz und Verlauf hängen nicht am Austausch.
        RecordSeasonStatistics();
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.Drift, this);
        // [ORIGINAL] T03/A843/A935: große Wanderung der Teamwerte nach der Ewigen Tabelle (Datei 0x563AF) und vor
        // der Mischung (Datei 0x56448 vor 0x5644E), in der Satzfolge nach den Tauschen von Auf- und Absteigern
        // (SeasonFlow.LeagueSlots.cs, SeasonEndDriftOrder).
        using (Draws.Scope(DrawScopes.Drift))
            DriftSeasonEnd(record);
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.NationMix, this);
        // A825: [ORIGINAL] 0x35EDD mischt am 29. April zuerst die Länder (Datei 0x5644E, 0x35EE3–0x35FC9: 40 Würfe
        // aus lrandom, ohne Modusprüfung; CupsWorld.cs), danach die Ligen (Datei 0x36013 ff.).
        using (Draws.Scope(DrawScopes.CountryMix))
        {
            if (WorldCup is { } worldCup)
                worldCup.MixForNextSeason(OriginalRandom.LRandom);
            else
                Core.WorldCup.MixThrows(OriginalRandom.LRandom);
        }
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.LeagueMix, this);
        // [ORIGINAL] Ligamischung am 29. April nach Austausch und Ewiger Tabelle, vor dem Fenster mit den Prämien (Datei 0x5644E vor
        // 0x5645D, SeasonFlow.LeagueSlots.cs), im selben Aufruf 0x35EDD hinter den Ländern. Zieht
        // 3 · 55 · 2 Würfe aus lrandom (die Länder stehen deshalb davor).
        using (Draws.Scope(DrawScopes.LeagueMix))
            PrepareNextLeagueSlots(record);

        // Im Modus „nur Weltkugel“ führt kein Manager einen Verein durch die Saison –
        // kein Platz, keine Prämie (Prämien gibt es nur aus der Vereinssaison).
        // [ORIGINAL] A671: Das Konto von Satz 0 setzt Datei 0x56287–0x56334 trotzdem auf 400.000 DM, wenn sein Verein in der Oberliga
        // Letzter oder Vorletzter ist – die Prüfung (Vereinsfeld 0x16, Datei 0x296EC) kennt den Modus nicht. Ohne Spiele (Modus ohne
        // Vereinssaison) gilt die Startordnung der Tabelle (WorldOnlyStartTable). Beleg FILE92 → FILE93
        // (tools/reverse-engineering/abgleich/a671_konto.py): Managersatz Oberliga-Platz 12, Konto 1.200.000 Drittel gesetzt, nach vier
        // Monatsabschlüssen genau 357.600 Drittel = 119.200 DM; ohne das Setzen wären es 219.200 DM.
        if (WorldOnly && Managers.Count > 0 && record.LeftOberliga.Contains(Managers[0].ClubIndex))
            Managers[0].Money = OberligaKeptMoney;
        var lastSeason = SeasonLimit is { } limit && History.Count + 1 >= limit;
        // [ORIGINAL] Managerschleife von 0x26F20 (Datei 0x26FB0–0x279FA, bis [0x386]): je Manager Prämien und Jugend, im Zug von
        // Manager 0 die erste Poolschleife (Altern, Laufzeit − 1, Rückkehr von Leihe und Markt), dann im Zug jedes Managers die zweite
        // (Laufbahnende und Neuanlage). [APPROX] Endet das Spiel mit dieser Saison, entfallen die Poolschleifen: Das Original
        // schreibt die Bestenliste vorher (Datei 0x5642E), das Remake liest den Stand danach.
        for (var i = 0; i < Managers.Count && !WorldOnly; i++)
        {
            if (!Managers[i].Dismissed)
                FinishManagerSeason(record, i, forced.Contains(i), rankingPremiums[Managers[i]]);
            if (lastSeason)
                continue;
            if (i == 0)
                EndSquadSeason();
            TransferMarket.RunPoolTurn(this, i);
        }
        // [REMAKE] Im Modus „nur Weltkugel“ läuft die Managerschleife nicht; nur die Computerkader wechseln die Saison.
        if ((WorldOnly || Managers.Count == 0) && !lastSeason)
            EndSquadSeason();

        History.Add(record);
        Phase = lastSeason ? SeasonPhase.GameOver : SeasonPhase.SeasonOver;
    }

    /// <summary>Fenster „Saisonende“ eines Managers: Ereignisse, Prämien, Jugend ([ORIGINAL] Datei 0x26FB0–0x27320).</summary>
    private void FinishManagerSeason(SeasonRecord record, int i, bool forced, IReadOnlyList<SeasonEvent> rankingPremiums)
    {
        var manager = Managers[i];
        var club = Clubs[manager.ClubIndex];
        var league = club.League ?? League.Oberliga;
        var rank = record.FinalTables[league].ToList().IndexOf(club.Index) + 1;
        var events = new List<SeasonEvent>();
        // [ORIGINAL] (K3, Datei 0x56287–0x56334; DOSBox-Beleg `file16_9`) Bit 0x04 unterdrückt beide Pfeile, Symbol 0.
        if (forced)
            events.Add(SeasonEvent.ForcedRelegation);
        else if (record.PromotedInto.Values.Any(l => l.Contains(club.Index)))
            events.Add(SeasonEvent.Promotion);
        if (!forced && record.RelegatedInto.Values.Any(l => l.Contains(club.Index)))
            events.Add(SeasonEvent.Relegation);
        // [ORIGINAL] Datei 0x562C1–0x56334 (DOSBox-Beleg `file13_15`): Bleibt der Verein als Letzter oder
        // Vorletzter in der Oberliga, setzt em.exe Bit 0x02 und Bit 0x01 (Pfeil hoch, Pfeil runter) und das Konto auf
        // 400.000 DM – gesetzt, nicht gebucht (neutral, kein Finanzbuch), vor den Prämien des Fensters (Datei 0x5645D).
        // [ORIGINAL] E5 (re-runde-12.md, Datei 0x5629D–0x562DE): ohne Kontoprüfung – Guthaben wird gekürzt, Schulden
        // gehoben; nur Gruppe 2 (Datei 0x562C6), nie Bundesliga/2. Liga. Bit 0x04 (Zwangsabstieg) prüft das Remake hier
        // nicht: in der Oberliga nicht erreichbar (re-saisonwechsel.md Abschnitt 2). Tests: SaisonwechselKontoTests.
        if (KeptInOberliga(record, club.Index))
        {
            events.Add(SeasonEvent.Relegation);
            manager.Money = OberligaKeptMoney;
        }
        foreach (var (title, winner) in record.Titles)
        {
            if (winner != club.Index)
                continue;
            // Ausdrückliche Zuordnung: Der WM-Titel geht an ein Nationalteam, nie an einen
            // Managerverein, und bringt dem Verein keine Prämie.
            switch (title)
            {
                case Title.GermanChampion: events.Add(SeasonEvent.GermanChampion); break;
                case Title.CupWinner: events.Add(SeasonEvent.CupWinner); break;
                case Title.EuropeanCupWinner: events.Add(SeasonEvent.EuropeanCupWinner); break;
                case Title.WorldChampion: break;
            }
        }
        // Einzelprämien; Fair-Play über die Liga der nächsten Saison (S-K6-c, SeasonFlow.FairPlay.cs)
        events.AddRange(SeasonEndSinglePremiums(record, manager, rankingPremiums));
        var premiumEvents = PremiumEvents(record, club.Index, events); // ohne Aufstieg beim Doppeltausch
        var premium = SeasonPremium(league, rank, premiumEvents);
        // [ORIGINAL] A582, Datei 0x2713F: im Zweig der Aufstiegsprämie (Bit 1 ohne Bit 2, 0x270A8) werden alle Werbeverträge „kündbar“.
        if (premiumEvents.Contains(SeasonEvent.Promotion))
            MarkContractsCancellable(manager);
        if (premium > 0)
            Book(manager, FinanceCategory.Praemien, premium); // Finanzbuch „Prämien“
        // Jugend am Saisonende mit Ereignissymbol 9 je Neuzugang, nach den Prämien (Datei 0x2728C–0x2730F).
        events.AddRange(SeasonEndYouthEvents(manager));
        record.Managers.Add(new ManagerSeasonResult(i, club.Index, league, rank, premium, events));
    }

    /// <summary>
    /// Statusbit 0x40 „Verein unter den ersten fünf der 1. Liga“ eines Managers am Saisonende (Symbol 8, Fenster „Saisonende“).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x553A2–0x553F2: Am Markierungstag des Hauptwegs (13. April; die Markierung 255 am Ende der WM-Schleife führt
    /// bei Datei 0x55743 in den Saisonwechsel) ruft das Original
    /// <c>0xE8:0x93(0x7F)</c> (Datei 0x34769), löscht dann das Statusbyte jedes Managers (DGROUP 0x974E + 0x1AF · Manager) und setzt
    /// Bit 0x40, wenn sein Verein auf den Plätzen 1–5 der Tabelle der 1. Liga steht (DGROUP 0x5CCB) – nicht im Spielmodus 2 (0x553DB).
    /// Das gilt für jeden Manager, nicht nur für den höchstplatzierten (der wird Bundestrainer). Das Bit wirkt nur in der Anzeige
    /// (Datei 0x2714F, Symbol 8, ohne Prämie). Das Remake hält kein Statusbyte: Das Bit leitet sich aus der Abschlusstabelle, dem Verein und
    /// dem Modus ab, die schon im Spielstand liegen – es ist kein neuer Zustand und braucht keine Schemaänderung. Das Original leitet es
    /// am 13. April ab; bis zum 29. April ändert sich die Tabelle nicht (Ligaspiele ruhen).
    /// [ORIGINAL] 0x5CCB steht am Markierungstag nach „Gesamt“: Die Ansicht Heim/Auswärts sortiert beim Verlassen wieder nach Gesamt
    /// (Datei 0x50256). [APPROX] Nur die Reihenfolge vollständig gleichstehender Vereine kann davon abhängen, wie
    /// oft die Ansicht gewechselt wurde; das Remake nimmt die Abschlusstabelle „Gesamt“.
    /// </remarks>
    public bool HasTopFiveStatus(SeasonRecord record, ManagerSeasonResult result) =>
        Mode != GameMode.ClubOnly && record.IsTopFive(result.Club);

    /// <summary>
    /// Nach dem Bildschirm „Saisonende“: Auf-/Abstieg anwenden, neue Spielpläne, Kalender auf den 10. September. Ohne Oberfläche: Die
    /// Verhandlungen der ausgelaufenen Verträge enden wie „Abbruch“.
    /// </summary>
    public void StartNextSeason()
    {
        StartNextSeasonWithRenewals();
        CompleteSeasonStart();
    }

    /// <summary>
    /// Saisonwechsel aus der Oberfläche, erster Teil: wie <see cref="StartNextSeason"/>, hält aber bei den ausgelaufenen Verträgen der
    /// Manager an (<see cref="PendingRenewals"/>, Phase <see cref="SeasonPhase.Renewals"/>), bis der Bildschirm sie verhandelt hat und
    /// <see cref="ReturnToFirstActiveManager"/> den Rest rechnet.
    /// </summary>
    public void StartNextSeasonWithRenewals()
    {
        if (Phase != SeasonPhase.SeasonOver || CurrentRecord is not { } record)
            throw new InvalidOperationException("Die Saison ist noch nicht zu Ende.");
        using var scope = Draws.Scope(DrawScopes.SeasonChange);

        ValidateSeasonSquads();
        var recordFill = RecordFillClubs();
        CatchUpSeasonEndYouth(); // nur Spielstände vor Schema 50 vom Bildschirm „Saisonende“ (SeasonFlow.SeasonEndYouth.cs)

        foreach (var club in Clubs)
            if (club.Index < NewGame.SelectableClubs)
                club.League = record.NextLeague(club.Index, club.League);
        AdvanceLeagueSlots(record); // S-K6: am 29. April gebildete Satzfolge übernehmen, Datei 0x5644E (SeasonFlow.LeagueSlots.cs)

        BuildLeagueSchedules(); // A113: Spielplan über die neue Satzfolge (GameState.Spielplan.cs)

        Season++;
        ClearNationalForm(); // Bilanzzeichen leeren, em.exe 0x55EBA (CupsNational.TeamInfo.cs)
        PlayedMatchDays = 0;
        Results.Clear();
        PlayoffResults.Clear();
        Playoffs = null;
        RelegationGroups.Clear();
        CurrentRecord = null;
        CurrentDay = 0;
        Phase = SeasonPhase.Renewals;
        ClearSeasonChangeResidue();
        MoveRecordFill(recordFill);
        OnNewSeasonManager();
        BeginSquadRenewals();
    }

    /// <summary>
    /// Zweiter Teil des Saisonwechsels nach den Verhandlungen: noch offene enden wie „Abbruch“, dann neue Namen im Pool, Sommerpause,
    /// Wettbewerbe, Umverteilung, Werbung und Tag 0 vor dem ersten Menü. [ORIGINAL] Die Verhandlungen gehören zu 0x26F20 (ab Datei
    /// 0x27B64); wer dort geht, fehlt schon in der Sommerpause (Gehälter, Datei 0x56512) und in der Umverteilung (Kadergrößen,
    /// Datei 0x56631). Außerhalb der Phase <see cref="SeasonPhase.Renewals"/> ohne Wirkung.
    /// </summary>
    internal void CompleteSeasonStart()
    {
        if (Phase != SeasonPhase.Renewals)
            return;
        using (Draws.Scope(DrawScopes.SeasonChange))
        {
            ResolveRenewals();
            Phase = SeasonPhase.Running;
            OnNewSeasonTeam();
        }
        OpenSeasonTurns(); // Tag 0 der neuen Saison vor dem ersten Menü
    }

    /// <summary>
    /// Ausgeschiedene Manager (<see cref="Manager.Dismissed"/>, nur aus älteren Spielständen): Sind alle ausgeschieden, endet das
    /// Spiel; sonst geht der Zug an den nächsten aktiven Manager. [ORIGINAL] Keine Entlassung wegen Schulden: Sie wirken wie im Original
    /// über den Zwangsabstieg am 29. April (<c>SeasonFlow.Zwangsabstieg.cs</c>) und die Kontogrenze im Monatsabschluss.
    /// </summary>
    private void CheckDismissed()
    {
        if (Managers.Count > 0 && Managers.All(m => m.Dismissed))
        {
            Phase = SeasonPhase.GameOver;
            return;
        }
        while (ActiveManager.Dismissed)
            CurrentManager = (CurrentManager + 1) % Managers.Count;
    }
}

