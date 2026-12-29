namespace EishockeyManager.Core;

/// <summary>Abschluss einer Saison und Start der nächsten.</summary>
public sealed partial class SeasonModule
{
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
        _game.Squads.ValidateSeasonSquads(); // vor jeder Änderung des Saisonendes
        foreach (var competition in Competitions)
            if (competition is { Title: { } title, Winner: { } winner })
                record.WritableTitles[title] = winner;
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.SinglePremiums, _game);
        // [ORIGINAL] Kennungen bester Torhüter und Topscorer: 0xC8:0x20(1) = 0x25E30 für jeden Manager (Datei 0x5576B–0x55791,
        // Ergebnis in [bp-0x12 + 2 · Manager]) vor dem Saisonwechsel der Jugendteams, dem Austausch und dem Fenster
        // „Saisonende“ – also vor jeder Jugend am Saisonende. Ein Jugendspieler, der einen freien Poolplatz übernimmt, behält dessen
        // Saisonstatistik (0x06D7F schreibt Pool +0x1B/+0x1C/+0x1F nicht, 0x42CB1 kopiert sie in den Kaderplatz;
        // tools/reverse-engineering/abgleich/r33_jugend_poolplatz.py); die Kennungen der späteren Manager hängen davon nicht ab.
        var managers = _game.Managers;
        var rankingPremiums = managers.ToDictionary(m => m, RankingPremiumEvents);
        _game.National.ReturnNominatedClubs(_game.National.NationalCoach?.Squad ?? []); // [ORIGINAL] Datei 0x557A5–0x557E3 (CupsNational.GameState.cs)
        // [ORIGINAL] Saisonwechsel der Jugendteams je Manager (0x3A13B, Datei 0x55889 in der Managerschleife
        // Datei 0x55861–0x55DC1) vor dem Zwangsabstieg und vor dem Fenster (Datei 0x5645D), das die Junioren-Stärke für die Jugend
        // am Saisonende liest (SeasonFlow.Youth.cs). Vorher erst im Saisonwechsel (StartFinanceSeason).
        SeasonEndYouthTeams();
        BookCupWinnerPremium(record);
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
        // [ABWEICHUNG] Die Handbuchfrage (Kopierschutz 0x4CD46) am Anfang von 0x5667A entfällt samt ihrer Züge: nach der zehnten Saison immer,
        // ab der zwölften bei random(0, 5) = 0 (Datei 0x56687–0x566B0).
        _game.Statistics.RecordSeasonStatistics();
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.Drift, _game);
        // [ORIGINAL] T03/A843/A935: große Wanderung der Teamwerte nach der Ewigen Tabelle (Datei 0x563AF) und vor
        // der Mischung (Datei 0x56448 vor 0x5644E), in der Satzfolge nach den Tauschen von Auf- und Absteigern
        // (SeasonFlow.LeagueSlots.cs, SeasonEndDriftOrder).
        using (Draws.Scope(DrawScopes.Drift))
            DriftSeasonEnd(record);
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.NationMix, _game);
        // A825: [ORIGINAL] 0x35EDD mischt am 29. April zuerst die Länder (Datei 0x5644E, 0x35EE3–0x35FC9: 40 Würfe
        // aus lrandom, ohne Modusprüfung; CupsWorld.cs), danach die Ligen (Datei 0x36013 ff.).
        using (Draws.Scope(DrawScopes.CountryMix))
        {
            if (_game.Cups.WorldCup is { } worldCup)
                worldCup.MixForNextSeason(_game.OriginalRandom.LRandom);
            else
                Core.WorldCup.MixThrows(_game.OriginalRandom.LRandom);
        }
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.LeagueMix, _game);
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
        var worldOnly = _game.National.WorldOnly;
        if (worldOnly && managers.FirstOrDefault() is { } first && record.LeftOberliga.Contains(first.ClubIndex))
        {
            first.SetMoney(OberligaKeptMoney);
            first.AddSeasonEndFlags([SeasonEvent.Relegation, SeasonEvent.Promotion]); // Doppeltausch, FILE93: 03
        }
        // [ORIGINAL] Spielende nach dem Kalenderjahr: Jahr DGROUP 0x5A18 = Endjahr 0x5A14 (1994, 1996, 1998; Datei 0x5641A–0x56429). Die Zahl
        // der Rückblicke taugt nicht: Ein importierter Stand hat keine aus der Zeit davor.
        var lastSeason = SeasonLimit is { } limit && _game.Season - GameState.FirstSeason + 1 >= limit;
        // [ORIGINAL] Managerschleife von 0x26F20 (Datei 0x26FB0–0x279FA, bis [0x386]): je Manager Prämien und Jugend, im Zug von
        // Manager 0 die erste Poolschleife (Altern, Laufzeit − 1, Rückkehr von Leihe und Markt), dann im Zug jedes Managers die zweite
        // (Laufbahnende und Neuanlage). [APPROX] Endet das Spiel mit dieser Saison, entfallen die Poolschleifen: Das Original
        // schreibt die Bestenliste vorher (Datei 0x5642E), das Remake liest den Stand danach.
        for (var i = 0; i < managers.Count && !worldOnly; i++)
        {
            if (!managers[i].Dismissed)
                FinishManagerSeason(record, i, forced.Contains(i), rankingPremiums[managers[i]]);
            if (lastSeason)
                continue;
            if (i == 0)
                EndSquads();
            _game.Transfers.TransferMarket.RunPoolTurn(_game, i);
        }
        // [REMAKE] Im Modus „nur Weltkugel“ läuft die Managerschleife nicht; nur die Computerkader wechseln die Saison.
        if ((worldOnly || managers.Count == 0) && !lastSeason)
            EndSquads();
        if (!lastSeason)
            _game.FollowReportLeagues(worldOnly ? null : record.NextLeague);

        WritableHistory.Add(record);
        Phase = lastSeason ? SeasonPhase.GameOver : SeasonPhase.SeasonOver;

        void EndSquads() => _game.Squads.EndSquadSeason();
    }

    /// <summary>
    /// Pokalprämie der Manager. [ORIGINAL] Datei 0x55CC4–0x55D02 in der Managerschleife Datei 0x55861–0x55DCC: 500.000 DM für den Verein in
    /// DGROUP 0x387 sofort aufs Konto (0x97EA), vor der Schuldenprüfung des Zwangsabstiegs (Datei 0x55F17–0x55F34); das Fenster „Saisonende“
    /// zählt sie nur noch in der Zeile „Erhaltene Prämien“ mit. Alle übrigen Prämien bucht erst das Fenster.
    /// </summary>
    private void BookCupWinnerPremium(SeasonRecord record)
    {
        if (record.Titles.TryGetValue(Title.CupWinner, out var winner))
            _game.BookForClub(winner, FinanceCategory.Praemien, FinanceModule.CupWinnerPremium);
    }

    /// <summary>Anteil der Saisonprämie, der schon vor dem Fenster „Saisonende“ auf dem Konto steht (Pokalsieg).</summary>
    public static long EarlyPremium(IReadOnlyCollection<SeasonEvent> events) =>
        events.Contains(SeasonEvent.CupWinner) ? FinanceModule.CupWinnerPremium : 0;

    /// <summary>
    /// Stieg der Verein in einer Aufstiegsrunde mit doppeltem Platz auf und gleich wieder ab? Er steht dann auf dem Platz eines anderen
    /// Vereins derselben unteren Liga (<see cref="SeasonRecord.InnerMoves"/>).
    /// </summary>
    private static bool MovedUpAndDown(SeasonRecord record, int club, League league) =>
        record.InnerMoves.Any(m => m.Club == club && m.Slot != club && m.Lower == league);

    /// <summary>Fenster „Saisonende“ eines Managers: Ereignisse, Prämien, Jugend ([ORIGINAL] Datei 0x26FB0–0x27320).</summary>
    private void FinishManagerSeason(SeasonRecord record, int i, bool forced, IReadOnlyList<SeasonEvent> rankingPremiums)
    {
        var manager = _game.Managers[i];
        var club = _game.Clubs[manager.ClubIndex];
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
        // [ORIGINAL] Doppelter Platz (beide Zwangsabsteiger derselbe Platz): Der erste Tausch bringt den Aufsteiger auf den Platz des
        // Zwangsabsteigers (Bit 0x01), der zweite nimmt ihn dort als Absteiger (Bit 0x02) wieder herunter (Datei 0x56287–0x56339).
        if (!forced && MovedUpAndDown(record, club.Index, league))
            events.AddRange([SeasonEvent.Promotion, SeasonEvent.Relegation]);
        if (KeptInOberliga(record, club.Index))
        {
            events.Add(SeasonEvent.Relegation);
            manager.SetMoney(OberligaKeptMoney);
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
        manager.AddSeasonEndFlags(events);
        var premiumEvents = PremiumEvents(record, club.Index, events); // ohne Aufstieg beim Doppeltausch
        var premium = FinanceModule.SeasonPremium(league, rank, premiumEvents);
        // [ORIGINAL] A582, Datei 0x2713F: im Zweig der Aufstiegsprämie (Bit 1 ohne Bit 2, 0x270A8) werden alle Werbeverträge „kündbar“.
        if (premiumEvents.Contains(SeasonEvent.Promotion))
            _game.Finances.MarkContractsCancellable(manager);
        // Die Pokalprämie steht schon auf dem Konto (BookCupWinnerPremium).
        if (premium - EarlyPremium(premiumEvents) is > 0 and var rest)
            _game.Book(manager, FinanceCategory.Praemien, rest); // Finanzbuch „Prämien“
        // Jugend am Saisonende mit Ereignissymbol 9 je Neuzugang, nach den Prämien (Datei 0x2728C–0x2730F).
        var careerEnds = club.HasCareerEnd; // vor der Jugend und den Poolschleifen dieses Zugs
        events.AddRange(SeasonEndYouthEvents(manager));
        if (careerEnds)
            events.Add(SeasonEvent.CareerEnded);
        record.WritableManagers.Add(new ManagerSeasonResult(i, club.Index, league, rank, premium, events));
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
    /// (Datei 0x2714F, Symbol 8, ohne Prämie). Die Anzeige leitet das Bit aus der Abschlusstabelle, dem Verein und dem Modus ab, damit es auch
    /// für frühere Rückblicke gilt; <see cref="Manager.SeasonEndFlags"/> trägt das Byte des letzten Saisonendes für den Export. Das Original
    /// setzt es am 13. April; bis zum 29. April ändert sich die Tabelle nicht (Ligaspiele ruhen).
    /// [ORIGINAL] 0x5CCB steht am Markierungstag nach „Gesamt“: Die Ansicht Heim/Auswärts sortiert beim Verlassen wieder nach Gesamt
    /// (Datei 0x50256). [APPROX] Nur die Reihenfolge vollständig gleichstehender Vereine kann davon abhängen, wie
    /// oft die Ansicht gewechselt wurde; das Remake nimmt die Abschlusstabelle „Gesamt“.
    /// </remarks>
    public bool HasTopFiveStatus(SeasonRecord record, ManagerSeasonResult result) =>
        _game.National.Mode != GameMode.ClubOnly && record.IsTopFive(result.Club);

    /// <summary>
    /// Nach dem Bildschirm „Saisonende“: Auf-/Abstieg anwenden, neue Spielpläne, Kalender auf den 10. September. Ohne Oberfläche: Die
    /// Verhandlungen der ausgelaufenen Verträge enden wie „Abbruch“.
    /// </summary>
    internal void StartNextSeason()
    {
        StartNextSeasonWithRenewals();
        CompleteSeasonStart();
    }

    /// <summary>
    /// Saisonwechsel aus der Oberfläche, erster Teil: wie <see cref="StartNextSeason"/>, hält aber bei den ausgelaufenen Verträgen der
    /// Manager an (<see cref="TransferModule.PendingRenewals"/>, Phase <see cref="SeasonPhase.Renewals"/>), bis der Bildschirm sie verhandelt hat und
    /// <see cref="ReturnToFirstActiveManager"/> den Rest rechnet.
    /// </summary>
    internal void StartNextSeasonWithRenewals()
    {
        if (Phase != SeasonPhase.SeasonOver || CurrentRecord is not { } record)
            throw new InvalidOperationException("Die Saison ist noch nicht zu Ende.");
        using var scope = Draws.Scope(DrawScopes.SeasonChange);

        _game.Squads.ValidateSeasonSquads();
        var clubsBySlot = _game.KeepFinishedSeason(record); // Reste für den Export (GameState.SlotNumbers.cs)
        CatchUpSeasonEndYouth(); // nur Spielstände vor Schema 50 vom Bildschirm „Saisonende“ (SeasonFlow.Youth.cs)

        foreach (var club in _game.Clubs)
            if (club.Index < NewGame.SelectableClubs)
                club.SetLeague(record.NextLeague(club.Index, club.League));
        AdvanceLeagueSlots(record); // S-K6: am 29. April gebildete Satzfolge übernehmen, Datei 0x5644E (SeasonFlow.LeagueSlots.cs)

        _game.Cups.BuildLeagueSchedules(); // A113: Spielplan über die neue Satzfolge (Season.cs)

        _game.Season++;
        _game.National.ClearNationalForm(); // Bilanzzeichen leeren, em.exe 0x55EBA (CupsNational.TeamInfo.cs)
        _game.Cups.PlayedMatchDays = 0;
        _game.Cups.WritableResults.Clear();
        PlayoffResults.Clear();
        Playoffs = null;
        WritableRelegationGroups.Clear();
        CurrentRecord = null;
        _game.CurrentDay = 0;
        Phase = SeasonPhase.Renewals;
        _game.Cups.ClearWorldCupSlotResidue();
        _game.Squads.ClearGoalsAgainstResidue();
        _game.MoveSlotNumbers(clubsBySlot);
        _game.OnNewSeasonManager();
        _game.Squads.BeginSquadRenewals();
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
            _game.Transfers.ResolveRenewals();
            Phase = SeasonPhase.Running;
            _game.OnNewSeasonTeam();
        }
        _game.OpenSeasonTurns(); // Tag 0 der neuen Saison vor dem ersten Menü
    }

    /// <summary>
    /// Ausgeschiedene Manager (<see cref="Manager.Dismissed"/>, nur aus älteren Spielständen): Sind alle ausgeschieden, endet das
    /// Spiel; sonst geht der Zug an den nächsten aktiven Manager. [ORIGINAL] Keine Entlassung wegen Schulden: Sie wirken wie im Original
    /// über den Zwangsabstieg am 29. April (<c>SeasonFlow.Zwangsabstieg.cs</c>) und die Kontogrenze im Monatsabschluss.
    /// </summary>
    private void CheckDismissed()
    {
        if (_game.Managers.Count > 0 && _game.Managers.All(m => m.Dismissed))
        {
            Phase = SeasonPhase.GameOver;
            return;
        }
        while (_game.ActiveManager.Dismissed)
            _game.CurrentManager = (_game.CurrentManager + 1) % _game.Managers.Count;
    }
}
