namespace EishockeyManager.Core;

/// <summary>
/// Verbindet die Pakete „manager“ und „mannschaft“ mit der Zeitleiste des Pakets „saison“
/// (<see cref="SeasonModule"/> ruft die Anschlusspunkte <c>On…</c> auf). Die Pakete wurden parallel entwickelt; hier laufen sie zusammen.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Spielstart nach der Kaderanlage: Börse, Werbeangebote und Trainingspläne für alle Manager vorbereiten,
    /// Pokalwettbewerbe anmelden.
    /// Verarbeitet keinen Tag; die Bildschirme lesen danach ausschließlich den vorhandenen Zustand.
    /// </summary>
    /// <param name="startMix">Ergebnis des Startpfads (<see cref="OriginalRandom.StartProgram"/>) mit der Länderreihenfolge der ersten WM.</param>
    /// <param name="drawsAtOriginalPlace">Neues Spiel: <see cref="NewGame.Create(ClubDatabase, GameSetup, int)"/> lost Europapokal und
    /// DEB-Pokal an den Stellen des Originals aus (<see cref="CompetitionModule.DrawStartEuropeanCup"/>,
    /// <see cref="CompetitionModule.DrawStartDebCup"/>) und würfelt dort auch Werbeangebote und Börse; hier wird dann nicht gezogen.</param>
    internal void InitializeManagerSystems(OriginalStartMix startMix, bool drawsAtOriginalPlace)
    {
        Squads.BindLineupOwners(); // A936: „automatisch aufstellen“ je Manager (Squad.AutoLineup.Manager.cs)
        // Startgehalt der Kaderplätze der Manager = Wert(Gehalt) (0x29EE4). 
        // Tendenz und +0x19 würfelt der Spielstart schon im Poolaufbau (Datei 0x5B1CD–0x5B245); hier nur noch für Plätze
        // ohne Steuerbyte (Import, „nur Weltkugel“).
        Transfers.ApplyStartSalaries();
        // Das neue Spiel würfelt Werbeangebote (Datei 0x2A03B–0x2A061) und Börse (Datei 0x43AD5) an den
        // Stellen des Originals (NewGame.Create); hier nur noch für den Import eines Originalspielstands. Dort legt diese Stelle
        // auch die Finanzdaten an (NewGame.Create legt sie in der Managerschleife an).
        if (!drawsAtOriginalPlace)
            Finances.CreateStartStocks();
        foreach (var manager in Managers)
        {
            CreateFinance(manager);
            if (!drawsAtOriginalPlace)
                Finances.RenewOffers(manager);
            Squads.PrepareTraining(manager);
        }

        // DEB-Pokal (später Europapokal, WM) nach dem Spielmodus anmelden und auslosen.
        Cups.InitializeCompetitions(startMix, drawsAtOriginalPlace);

        // Managervereine zum Zusehen markieren (Datei 0x298EA, GameState.Watch.cs).
        MarkStartWatches();

        // automatische Aufstellung der Managervereine beim Spielstart (Datei 0x28165).
        Squads.ApplyAutoLineups();
        // Teamwert der Aufstellung beim Spielstart (Club.ReferenceRating) nach der Neuaufstellung der
        // Managervereine neu schreiben. Das Feld ist Teil des Spielstands, wird aber nicht mehr gelesen (Konzept K3).
        foreach (var club in Clubs)
            if (Seasons.IsClubManaged(club.Index))
                club.UpdateReferenceRating();
    }

    /// <summary>
    /// Tageswechsel zum Tag <paramref name="day"/> vor den Managermenüs: im Original nach den Spielen des Vortags
    /// (Hauptweg Datei 0x55204–0x552D3, WM-Schleife Schritt (c) und (d) Datei 0x5561A–0x55740), dann die Tage mit Ereignis vor den
    /// Zügen (Datei 0x54D68–0x54DBA) und je Zug (Datei 0x54E3F–0x54EF4) der Listenwechsel (Datei 0x54E71) vor dem Menü 0x44E22 (Datei 0x54EB2).
    /// </summary>
    internal void OnDayOpen(int day)
    {
        // Im Modus „nur Weltkugel“ gibt es keine Vereinssaison – keine Finanzen,
        // kein Training, kein Markt, keine Vertragsmeldungen, keine Ligastatistik (Datei 0x54CEE: kein Tageslauf).
        if (!National.WorldOnly)
            OpenClubSeasonDay(day);
        else
            National.OpenWorldOnlyLoopDay(day); // Auch Modus 1 läuft durch die WM-Schleife (CupsNational.WorldCupLoop.cs)
        // Play-offs: Runde des Termins anlegen, sobald die vorige entschieden ist – vor dem Halt, an dem die Abfrage „spielt ein
        // Manager?“ sie bisher anlegte; Abfragen (Infoleiste, MatchOn) legen nichts an.
        if (EventsOf(day).HasFlag(DayEvents.Playoffs) && ActiveManagers.Any())
            Seasons.Playoffs?.PrepareDate(SeasonModule.PlayoffDateIndex(day));
        if (HasMainPathMenus(day))
            Finances.SortMessages(); // Datei 0x54EA9, unmittelbar vor dem Menü von Manager 0
    }

    /// <summary>
    /// Jeder Tag der Zeitleiste nach den Managermenüs, bevor dessen Spiele ausgetragen werden. Der Tageswechsel davor läuft in
    /// <see cref="OnDayOpen"/>.
    /// </summary>
    internal void OnDayManager(int day)
    {
        National.OnReopenedMarkerDayManager(day); // nach dem Laden am Markierungstag: Ernennung und Würfe nach den Menüs (OriginalImport.National.cs)
        // A009: Länderwerte aus der Aufstellung des Bundestrainers (0x952C mit Manager 5,
        // Tageslauf Datei 0x54F9C–0x54FBF und nach dem Menü an WM-Tagen Datei 0x555D6) – vor der Ernennung des Tages wie im
        // Original (Ernennung erst nach dem Tag, Datei 0x553A2): Die Berechnung folgt nach den Menüs, also nach dem Takt des Tages
        // (OnDayOpen), wie im Original; nach der Ernennung im Modus 4 nur noch in der WM-Schleife.
        if (National.WorldOnly)
            National.UpdateNationalTeamValues(); // Modus 1: Schritt (a) der Schleife ([APPROX] vor dem ersten WM-Tag kein Tageslauf im Original)
        else if (InWorldCupLoop(day))
            National.WorldCupLoopStepA(day);
        else if (National.IsWorldCupEntryDay(day))
            National.OnDayWorldCupEntry(day);
        else
            // [ORIGINAL] 0x952C(5, 1) nach den Zügen, Datei 0x54F9C–0x54FBF; die Neuaufstellung von Satz 5 an Tagen mit
            // Ereignis liegt vor den Menüs (A009, Datei 0x54D41–0x54DAA; MainPathEventDayLineups).
            National.OnDayNationalTeam();

        // Am 13. April (Markierung 255 nach dem Hauptweg) im Modus 4 den Bundestrainer ernennen, dann die Werte Deutschlands ohne
        // Bundestrainer neu auswürfeln. [ORIGINAL] Nur dieser Markierungstag führt über Datei 0x553BB nach 0x553FF/0x554CF; die
        // Markierung 255 am Ende der WM-Schleife (29. April) springt bei Datei 0x55743 in den Saisonwechsel (Mitschnitt FILE84
        // Tag 1: Würfe an 0x554FD/0x5552A/0x55557 nur am 15./16. April, keine am 29. April).
        if (day == SeasonCalendar.ClubSeasonEnd)
            National.OnNationalMarkerDay();
    }

    /// <summary>Tag der WM-Schleife (<see cref="NationalModule.InWorldCupLoop"/>)?</summary>
    private bool InWorldCupLoop(int day) => National.InWorldCupLoop(day);

    /// <summary>Tageswechsel der Vereinssaison (Finanzen, Takt mit Training, Markt und Verträgen, Listenwechsel).</summary>
    private void OpenClubSeasonDay(int day)
    {
        // offene Verhandlungen am Saisonende enden vor dem ersten Tag wie „Abbruch“ (0x27D91).
        Transfers.ResolveRenewals();

        // Nach dem 13. April läuft im Original jeder Tag in
        // der WM-Schleife (Datei 0x55570–0x55740, siehe CupsNational.WorldCupLoop.cs) – mit und ohne Bundestrainer: eigener
        // Tagesabschluss, kein Training und kein Markt außer nach den WM-Spielen der Tage ≡ 0/4, keine kleine Wanderung, kein
        // 0x952C des Hauptwegs, keine Neuaufstellung „Tag mit Ereignis“. Ausgenommen der erste Tag (siehe unten).
        if (InWorldCupLoop(day))
        {
            National.OpenWorldCupLoopDay(day);
            return;
        }
        // Der Tageswechsel nach den Spielen des 13. April (Zähler 217) gehört im Original noch
        // zum Hauptweg (Datei 0x55204–0x552D3), erst danach beginnt die Schleife (Datei 0x552D5); siehe OnDayWorldCupEntry.

        // Finanzen: Tages-, Wochen- und Monatswechsel bis einschließlich heute. [ORIGINAL] Tagesabschluss 0x3ED01/0x3F833 je
        // Manager direkt nach dem Weiterzählen (Datei 0x5522B/0x55230), vor dem Takt.
        // Den Stadionbau des Tages rechnet MainPathDailyRunAndBuild je Manager nach 0x07169 (Datei 0x552C3).
        bool stadiumWeek;
        using (Draws.Scope(DrawScopes.DayClose))
            stadiumWeek = AdvanceMainPathFinance(day);

        // Ewige Tabelle, Ewige Bilanz und Verlauf schreibt
        // FinishSeason nach Zwangsabstieg und Austausch fort (em.exe Datei 0x563AF).

        // Kleine Wanderung der Teamwerte zweimal je Woche (0x5525A–0x55292): Datei 0x55204 zählt DGROUP 0x3B7 nach den Spielen des Vortags weiter, Talentsuche, Wanderung und
        // 0x07169 (Datei 0x55253–0x552D3) prüfen den neuen Stand = Tag + 1 (DayCounter); ebenso TalentScout.IsTick und die
        // Heilung (PlayerInjuries.IsHealingDay).
        if (MatchEngine.IsDriftDay(DayCounter.Of(day)))
            using (Draws.Scope(DrawScopes.Drift))
                MatchEngine.DriftTeamValues(this, TeamValueDrift.Weekly);

        // Die Heilung der Managerkader und ihrer Markt-Plätze rechnet 0x07169 je Manager (MainPathDailyRun);
        // [APPROX] Spieler ohne Kaderplatz eines Managers (Computervereine, Vertragslose) heilen weiter am Heiltag.
        using (Draws.Scope(DrawScopes.Tick))
            HealUnmanaged(day);

        // Training, Markt (Verfall, Gebote, Angebote), Verträge, Heilung und Aufstellung nur am Takttag, je Manager
        // (0x07169, Datei 0x552A6; GameState.DailyRun.cs). Vorher als Näherung Training Mi/So, Markt und Verträge täglich.
        using (Draws.Scope(DrawScopes.Tick))
            MainPathDailyRunAndBuild(day, stadiumWeek);

        // An Tagen mit Ereignis vor den Zügen und am Markierungstag je Satz die Neuaufstellung (Datei 0x54D68–0x54DBA, 0x426BC bei
        // 0x54D9E; Datei 0x552D5–0x55329).
        using (Draws.Scope(DrawScopes.Lineups))
            MainPathEventDayLineups(day);

        // Listenwechsel 0x494EF in den Managerzügen der Tage mit Ereignis (Datei 0x54E71; nicht am Eintrittstag).
        using (Draws.Scope(DrawScopes.ListChange))
            MainPathListChanges(day);
    }

    /// <summary>Neue Saison: Finanzbuch umstellen, Tageszähler der Finanzen zurücksetzen.</summary>
    internal void OnNewSeasonManager()
    {
        EndLoadCounterOffset(); // Datei 0x26F55 setzt den Zähler fest (GameState.LoadQuirk.cs)
        StartFinanceSeason();
        Finances.StartStadiumStatisticsSeason(); // (0x55A86)
        // Saisonzähler löschen erst nach den Poolschleifen des Saisonendes (Datei 0x27A0C, SquadModule.EndSquadSeason).
        Transfers.CarryGamesForClub(); // A226: Spiele beim Verein (+0x1C) vor dem Zurücksetzen übertragen
        Matches.ResetMatchCounters(); // Spielerzähler je Saison (MatchEngine.Live.cs)
        Statistics.ResetLeaguePenalties(); // Strafminuten der Fair-Play-Tabelle (StatisticsClub.cs, 0x5647A)
        Statistics.ResetPowerPlayStatistics(); // Über-/Unterzahl je Manager (StatisticsClub.cs, 0x5588E)
        // Große Wanderung der Teamwerte (0x56448): (T03/A843/A935) am 29. April in FinishSeason vor der
        // Mischung (SeasonFlow.LeagueSlots.cs, DriftSeasonEnd), nicht mehr hier nach dem Ligawechsel.
    }

    /// <summary>
    /// Neue Saison nach den Verhandlungen des Saisonendes: neue Namen im Pool, Sommerpause, Wettbewerbe, Werbung.
    /// Das Training beginnt mit Tag 0 neu (Tageslauf <see cref="ManagerSquadRun"/>).
    /// </summary>
    internal void OnNewSeasonTeam()
    {
        Transfers.TransferMarket.StartSeason(this); // neue Namen im Pool
        // Sommerpause wie im Original berechnet: zwischen Saisonende und erstem Tag
        // (Datei 0x564D2–0x56593) nach dem Saisonende der Kader (0x26F20, Datei 0x5645D) und vor den Werbeangeboten des
        // Saisonbeginns (0x3FB47, Datei 0x56650): je Kalendertag Stadionbau, Tagesabschluss 0x3ED01 und Heilung.
        RunSummerBreak();
        // [ORIGINAL] Datei 0x565F6–0x56609: WM, Europapokal und DEB-Pokal beginnen nach der Sommerpause (Tagesabschluss Aufruf
        // 0x56512) und vor Bestenliste und Werbung (0x56647, 0x56650); die Sommerpause zieht selbst aus dem gemeinsamen Strom.
        Cups.StartCompetitionSeasons(); // (Cups.GameState.cs)
        // [ORIGINAL] Datei 0x56631 ruft 0x07C7E nach den Wettbewerben und vor Bestenliste und Werbung, auch im Modus „nur
        // Weltkugel“ (Mitschnitt TAG06 → TAG07: 398 Züge an 0x054D9 und 78 in 0x07C7E nach der Auslosung des DEB-Pokals).
        Transfers.TransferMarket.DistributePoolAtSeasonChange(this, OriginalRandom);
        StartSponsorSeason();
    }
}
