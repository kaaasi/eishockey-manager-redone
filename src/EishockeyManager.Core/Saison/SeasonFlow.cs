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
    public int CurrentDay { get; internal set; }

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
            ? Cups.PlayedMatchDays + 1
            : null;

    /// <summary>
    /// Nächstes Spiel eines Vereins für die Infoleiste: heute, sonst das nächste Ligaspiel; null nach der Vereinssaison
    /// oder ohne weiteres Spiel.
    /// </summary>
    public (Club Opponent, bool Home, Competition Competition)? UpcomingMatch(int club)
    {
        // Das Nationalteam des Bundestrainers spielt die WM nach der Vereinssaison.
        if (Phase != SeasonPhase.Running && !(Phase == SeasonPhase.ClubSeasonOver && National.NationalCoach?.Nation == club))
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

        if (events.HasFlag(DayEvents.League) && SeasonCalendar.LeagueMatchDays(LeagueMatchDays).ToList().IndexOf(day) == Cups.PlayedMatchDays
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
        ActiveManagers.Any(m => MatchOn(day, m.ClubIndex) is not null) || National.NationalCoachPlaysOn(day); // Bundestrainer:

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
        if (PassTurn() || National.PassNationalTurn()) // Zug des Bundestrainers im Modus 4:
            return [];

        List<SeasonStep> steps;
        try
        {
            steps = RunDays();
        }
        finally
        {
            MatchModule.runningSteps = null; // MatchEngine.LiveDriver.cs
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
        MatchModule.runningSteps = steps; // Schritte vor einem Live-Halt, MatchEngine.LiveDriver.cs
        // Im Modus „nur Weltkugel“ springt der erste Tag der Saison zur WM.
        if (National.SkipToWorldCup())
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
    /// Im Modus „nur Weltkugel“ nicht (Datei 0x54CEE: eigener Weg zur WM, <see cref="NationalModule.SkipToWorldCup"/>).
    /// </summary>
    internal void OpenStartDay()
    {
        if (!National.WorldOnly && CurrentDay == 0 && Phase == SeasonPhase.Running)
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
                Finances.AgeMessagesAfterMenus();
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
        Squads.CleanLineups();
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
        Finances.MarkShortHandedClubs(); // Wertung 0:2/2:0 vor den Spielen des Tages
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
            if (Cups.LeagueTablesAfterMatchDay(day) is { } tables) // Tabellenseiten nach dem Spieltag (MatchDayTables.cs)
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
        ClearFriendlyRow(); // 0x31934(0) → 0x30427 (CompetitionResidue.cs)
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
            l => (National.WorldOnly ? ImportedPlaceList(l)?.Order.ToList() : null) ?? WorldOnlyStartTable(l) ?? LeagueTable.Compute(this, l, TableView.Gesamt, Cups.PlayedMatchDays).Select(r => r.Club.Index).ToList());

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
        Cups.RecordMeetings(playoffGames);
        foreach (var g in relegationGames)
            Cups.RecordMeeting(g.Home, g.Away, CupGroup.TableGoals(g.HomeGoals), CupGroup.TableGoals(g.AwayGoals));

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
}
