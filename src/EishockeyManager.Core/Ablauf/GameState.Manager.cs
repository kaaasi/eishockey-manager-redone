namespace EishockeyManager.Core;

/// <summary>Finanzdaten eines Managers. Weitere Teile in eigenen Finance*-Dateien.</summary>
public sealed partial class ManagerFinance
{
    public FinanceBook Book { get; } = new();
    public BankAccount Bank { get; } = new();

    /// <summary>Aktienbesitz, Index wie <see cref="StockMarket.Stocks"/>.</summary>
    public IReadOnlyList<StockHolding> Holdings => WritableHoldings;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Holdings"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Holdings))]
    internal StockHolding[] WritableHoldings { get; } = [new(), new(), new(), new()];

    public required Stadium Stadium { get; init; }

    /// <summary>Zuschauer und Einnahmen des letzten Heimspiels (für Statistik und Anzeige).</summary>
    public (int Spectators, long Income)? LastHomeGame { get; internal set; }
}

public sealed partial class Manager
{
    /// <summary>Finanzdaten; über <see cref="GameState.Finance"/> angelegt.</summary>
    public ManagerFinance? FinanceData { get; private set; }

    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(finance))]
    internal ManagerFinance? SetFinanceData(ManagerFinance? finance) => FinanceData = finance;

    /// <summary>
    /// Managerbyte DGROUP 0x9744 + 0x1AF · m („eine Saison, ein Manager“). [ORIGINAL] A847: Datei 0x29D23 setzt es beim Spielstart
    /// auf 1, wenn das Spielende 1994 und genau ein Manager ist (einziger Schreiber); die Bestenliste liest es als viertes Pokalbyte
    /// (Datei 0x5D351, 4 Bytes ab 0x9741) und zählt 150 Summenpunkte. [REMAKE] Ältere Spielstände kennen es nicht: false.
    /// </summary>
    public bool OneSeasonFlag { get; private set; }

    internal void SetOneSeasonFlag(bool value) => OneSeasonFlag = value;
}

/// <summary>
/// Spielstand – Teil des Pakets „manager“: Finanzen, Börse und die tägliche Abrechnung.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Börse. Die eigene Quelle <c>FinanceRandom</c> ist entfernt – Werbeangebote, Bewertung,
    /// Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom <see cref="OriginalRandom"/>. [ORIGINAL] Das
    /// neue Spiel rechnet die 90 Börsentage des Spielstarts nach dem ersten Listenwechsel (Datei 0x43AD5–0x43AE0 nach 0x43A9F;
    /// <see cref="CreateStartStocks"/>); der Import eines Originalspielstands übernimmt die Kurse aus der Datei, Laden aus dem
    /// Spielstand. [REMAKE] Die Abfrage legt nichts an (reine Lesesicht, <c>docs/analyse/p8-session.md</c> F4 A) und wirft, wenn
    /// keiner dieser Wege die Börse gesetzt hat.
    /// </summary>
    public StockMarket Stocks
    {
        get => Finances._stocks ?? throw new InvalidOperationException("Die Börse ist nicht angelegt (Spielstart, Import oder Laden).");
        internal set => Finances._stocks = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Ist die Börse angelegt? Laden lehnt einen Stand ohne Börse als beschädigt ab.</summary>
    internal bool HasStocks => Finances._stocks is not null;

    /// <summary>Spielstart: Kurse = Basiswert / 50, dann 90 Börsentage aus dem Strom ([ORIGINAL] Datei 0x43AA4–0x43AE0).</summary>
    internal void CreateStartStocks() => Finances._stocks = StockMarket.Create(OriginalRandom);

    /// <summary>
    /// Finanzdaten eines Managers. [REMAKE] Die Abfrage legt nichts an (reine Lesesicht, <c>docs/analyse/p8-session.md</c> F4 A);
    /// angelegt werden sie an festen Stellen (<see cref="CreateFinance"/>): Spielstart, neuer Manager, Import, Laden.
    /// </summary>
    public ManagerFinance Finance(Manager manager) =>
        manager.FinanceData ?? throw new InvalidOperationException($"Die Finanzdaten von {manager.Name} sind nicht angelegt.");

    /// <summary>Legt die Finanzdaten aller Manager an, die noch keine haben (Spielstart, neuer Manager, Import, Laden).</summary>
    internal void CreateFinance()
    {
        foreach (var manager in Managers)
            CreateFinance(manager);
    }

    /// <summary>
    /// Legt die Finanzdaten eines Managers an, falls sie fehlen: Stadion nach der Liga des Vereins, Kostenliga, Jugendteams nach der
    /// Start-Liga (<see cref="StartLeagueOf"/>). Ohne Zufall.
    /// </summary>
    internal ManagerFinance CreateFinance(Manager manager) =>
        manager.FinanceData ?? manager.SetFinanceData(new ManagerFinance
        {
            Stadium = Stadium.ForLeague(Clubs[manager.ClubIndex].League, Setup.Duration == GameDuration.EineSaison),
            CostLeague = Clubs[manager.ClubIndex].League ?? League.Oberliga,
            WritableYouth = YouthTeam.StartTeams(StartLeagueOf(manager)), // (FinanceYouth.cs)
        });

    /// <summary>
    /// Start-Liga eines Managers aus der Spielvorbereitung ([ORIGINAL] DGROUP 0x11A; im Remake je Manager,
    /// <see cref="ManagerSetup.StartLeague"/>). [REMAKE] Ohne Eintrag in <see cref="Setup"/> (Tests, alte Spielstände)
    /// die Liga des Vereins, sonst Oberliga.
    /// </summary>
    private League StartLeagueOf(Manager manager)
    {
        var i = Managers.ToList().IndexOf(manager);
        if (i >= 0 && i < Setup.Managers.Count)
            return Setup.Managers[i].StartLeague;
        return Clubs[manager.ClubIndex].League ?? League.Oberliga;
    }

    /// <summary>Bucht einen Betrag in ganzen DM auf das Konto und ins Finanzbuch.</summary>
    internal void Book(Manager manager, FinanceCategory category, long amount) =>
        BookThirds(manager, category, amount * FinanceRules.ThirdsPerMark);

    /// <summary>Bucht einen Betrag in Drittel-DM auf das Konto und ins Finanzbuch (Einheit des Originals).</summary>
    internal void BookThirds(Manager manager, FinanceCategory category, long thirds)
    {
        manager.AddMoneyThirds(thirds);
        Finance(manager).Book.AddThirds(category, thirds);
    }

    /// <summary>
    /// Anzeige „Einnahmen“ (Werbung, Statistik): Grundeinnahmen, Werbeverträge, Zinsertrag auf Forderungen.
    /// [ORIGINAL] em.exe 0x3E657 mit Flag 1.
    /// </summary>
    public long MonthlyIncome(Manager manager) => FinanceRules.ToMarks(
        Finances.MonthlyBaseIncomeThirds(manager) + Finance(manager).Sponsoring.MonthlyIncomeThirds + Finances.MonthlyReceivableInterestThirds(manager));

    /// <summary>
    /// Anzeige „Ausgaben“: Grundausgaben, Gehälter, Versicherungen, Stadionunterhalt, Jugendförderung, 8,5 Trainingstage
    /// (<see cref="FinanceRules.MonthlyTrainingExpenseThirds"/>), Kreditzinsen und 10 % eines negativen Kontostands.
    /// [ORIGINAL] 0x3E811 mit Flags 1, 1.
    /// </summary>
    public long MonthlyExpenses(Manager manager)
    {
        // [ORIGINAL] Summe in Drittel-DM, die Anzeige teilt einmal durch 3 (0x99F:0x02D8).
        var club = Clubs[manager.ClubIndex];
        var expenses = Finances.MonthlyBaseExpensesThirds(manager) + FinanceRules.MonthlyWagesThirds(this, club)
            + FinanceRules.MonthlyInsuranceThirds(this, club) + Finance(manager).Stadium.MonthlyUpkeepThirds
            + RecurringExpenses(manager) * FinanceRules.ThirdsPerMark
            + FinanceRules.MonthlyTrainingExpenseThirds(manager.Training.RawCostPerTrainingDay) + Finances.MonthlyDebtInterestThirds(manager)
            + (manager.MoneyThirds < 0 ? -manager.MoneyThirds / 10 : 0);
        return FinanceRules.ToMarks(Math.Max(0, expenses));
    }

    /// <summary>
    /// Nach einem Ligaspieltag: alle Tage seit der letzten Abrechnung bis heute abrechnen und die Heimspiele
    /// der Managervereine auswerten. Wird von <see cref="PlayNextMatchDay"/> aufgerufen.
    /// </summary>
    internal void SettleFinances(IEnumerable<MatchResult> results)
    {
        AdvanceFinanceTo(Day);
        foreach (var result in results)
            SettleHomeMatch(result.Home, result.Away, result.MatchDay, leagueMatch: true);
    }

    /// <summary>
    /// Gemeinsame Spielabrechnung für alle Wettbewerbe (Liga, Play-Offs, Aufstiegsrunde, Pokale über
    /// <see cref="ISeasonCompetition"/>): Zuschauer und Eintritt für jeden Manager des Heimvereins, genau einmal je
    /// ausgetragenem Spiel. <paramref name="tableMatchDay"/> = Ligaspieltag, dessen Vortabelle die Nachfrage
    /// bestimmt; nach der Hauptrunde die Abschlusstabelle. <paramref name="importance"/> = Wettbewerbsbonus der
    /// Zuschauerformel (0 Liga, 1 DEB-Pokal und Play-Off/Aufstieg, 2 Europapokal).
    /// [ORIGINAL] em.exe 0x3F7DE: Konto += Zuschauer × Eintritt; eine Gastronomie-Einnahme gibt es im Original nicht.
    /// „Weniger als neun Spieler“ für beide Vereine und die Zuschauerstatistik der
    /// Ligaheimspiele (<paramref name="leagueMatch"/>) in <see cref="FinanceModule.SettleMatchGate"/>.
    /// </summary>
    internal void SettleHomeMatch(int home, int away, int tableMatchDay, int importance = 0, bool leagueMatch = false) =>
        Finances.SettleMatchGate(home, away, tableMatchDay, importance, leagueMatch);

    /// <summary>Spiele der Play-Offs und Aufstiegsrunden eines Termins abrechnen (nach der Hauptrunde, Bonus 1).</summary>
    internal void SettlePostseasonMatches(IEnumerable<(int Home, int Away)> matches)
    {
        foreach (var (home, away) in matches)
            SettleHomeMatch(home, away, Cups.PlayedMatchDays + 1, importance: 1);
    }

    /// <summary>Rechnet alle Tage bis einschließlich <paramref name="day"/> ab (Monats-, Wochen- und Tageswechsel).</summary>
    internal void AdvanceFinanceTo(int day) => AdvanceFinance(day, clubDay: true);

    /// <summary>
    /// Gemeinsamer Kern des Tageswechsels der Finanzen. <paramref name="clubDay"/>: Tageslauf des Hauptwegs mit Talentsuche
    /// (0x06FA5, Datei 0x5528A); false für die WM-Schleife (Datei 0x55570–0x55740 ruft sie nicht). Die Jugendteams rechnet <c>ProcessDayCore</c> nach den Menüs (A384/A670). Sonst gleich, damit beide Wege nicht auseinanderlaufen.
    /// </summary>
    internal void AdvanceFinance(int day, bool clubDay) => AdvanceFinance(day, clubDay, deferLastStadiumWeek: false);

    /// <summary>
    /// Tageswechsel der Finanzen im Hauptweg (<c>OnDayOpen</c>): wie <see cref="AdvanceFinanceTo"/>, aber der Stadionbau des letzten
    /// Tages bleibt offen. Liefert true, wenn er fällig ist; dann baut <see cref="MainPathDailyRunAndBuild"/> je Manager nach dessen
    /// Tageslauf 0x07169. [ORIGINAL] Datei 0x55298–0x552D3 (tagesabschluss/hauptweg.py): je Manager 0x07169 (Datei 0x552A6), dann am
    /// Zähler ≡ 0 sein Stadionbau 0x3D316 (Datei 0x552C3), hinter Talentsuche und kleiner Wanderung.
    /// </summary>
    internal bool AdvanceMainPathFinance(int day) => AdvanceFinance(day, clubDay: true, deferLastStadiumWeek: true);

    private bool AdvanceFinance(int day, bool clubDay, bool deferLastStadiumWeek)
    {
        var stadiumWeekDue = false;
        // Ladeeigenheit des Markierungstags (GameState.LoadQuirk.cs): Der Finanztag läuft dem Tag um den Ladeversatz voraus.
        var target = FinanceTarget(day);
        while (Finances.FinanceDay < target)
        {
            Finances.FinanceDay++;
            var date = SeasonCalendar.LayoutDate(Finances.FinanceDay);
            Finances.ExpireMessages();
            // Jugendteams (0x39DEC) nicht im Tageswechsel: (A384/A670) – sie laufen nach den Menüs
            // vor den Ligaspielen (Datei 0x55003–0x5502C, YouthAfterMenus in ProcessDayCore).
            // [ORIGINAL] Tagesabschluss 0x3ED01: Zinskonto, Werbeangebote (Monatsletzter, Monatsmitte), am 1.
            // Restlaufzeiten der Werbeverträge (0x3EF52), am Monatsletzten der Monatsabschluss (0x3F02C);
            // danach die Werbebewertung neu (0x5569F). Zuerst die „beleidigten“ Baufirmen (0x3ED19).
            // auch an Tag 0 (10. September, Zähler 1) – der erste Tageswechsel des Spiels und
            // jeder Saison läuft vor dem ersten Menü (Datei 0x54D5C → 0x55073 → 0x55204, je Manager 0x3ED01/0x3F833 bei Datei
            // 0x5522B/0x55230). Vorher als Näherung erst ab Tag 1.
            // [ORIGINAL] (SG-01, tools/reverse-engineering/tagesabschluss/hauptweg.py): je Manager in einer
            // Schleife erst der Tagesabschluss 0x3ED01, dann die Werbebewertung 0x3F833, dann der nächste Manager (Hauptweg Datei
            // 0x55217–0x55251, WM-Schleife Datei 0x55683–0x5571F). Vorher Baufirmen, Zins, Angebote und Bewertungen je für alle.
            Finances.RecordRankSlots();
            for (var i = 0; i < Managers.Count; i++)
            {
                DayClose(date, i);
                Finances.UpdateSponsorRating(Managers[i]);
                // [ORIGINAL] WM-Schleife: Stadionbau 0x3D316 am Zähler ≡ 0 je Manager direkt nach seiner Bewertung (Datei 0x556B5–0x556CD).
                if (!clubDay && DayCounter.Of(Finances.FinanceDay) % 7 == 0)
                    WeeklyManagerFinances(Managers[i]);
            }
            // [ORIGINAL] Tageslauf 0x54C9F, Datei 0x5528A: Talentsuche an Tagen mit Zähler 0x3B7 ≡ 0, 4 (mod 7) nach der Schleife des
            // Tagesabschlusses (vor davor).
            if (clubDay)
                Finances.DailyTalentSearch(Finances.FinanceDay);
            // [ORIGINAL] Stadionbau 0x3D316 am Tageszähler 0x3B7 ≡ 0 (mod 7) nach dem Weiterzählen, im Tageslauf also Zähler
            // DayCounter.Of(Tag) – samstags, vorher montags. Nach dem Monatsabschluss des Tagesabschlusses (0x3F02C in 0x3ED01).
            // [ORIGINAL] Hauptweg: Das Original baut je Manager nach dessen Tageslauf 0x07169 (Datei
            // 0x552A6–0x552C3, hinter der kleinen Wanderung 0x09D1B); der Bau würfelt die Stadionschäden 0x3CFA0 (Datei 0x3D330). Den
            // letzten Tag baut deshalb MainPathDailyRunAndBuild (AdvanceMainPathFinance); nachgeholte Tage davor ohne Tageslauf bauen hier.
            if (clubDay && DayCounter.Of(Finances.FinanceDay) % 7 == 0)
            {
                if (deferLastStadiumWeek && Finances.FinanceDay == target)
                    stadiumWeekDue = true;
                else
                    WeeklyFinances();
            }
        }
        return stadiumWeekDue;
    }

    /// <summary>Saisonwechsel für die neue Saison: Finanzbuch umstellen, Tageszähler zurücksetzen.</summary>
    internal void StartFinanceSeason()
    {
        foreach (var manager in Managers)
        {
            Finance(manager).Book.NewSeason();
            // [ORIGINAL] 0x563C0: Kostenstufe = Liga der neuen Saison.
            Finance(manager).CostLeague = Clubs[manager.ClubIndex].League ?? League.Oberliga;
            // Saisonwechsel der Jugendteams (0x3A13B, Datei 0x55889) am 29. April in FinishSeason.
        }
        Finances.FinanceDay = -1;
    }

    /// <summary>
    /// [ORIGINAL] 0x5664D: zu Saisonbeginn neue Werbeangebote (gewürfelt, gespeicherte Bewertung), nach der Sommerpause
    /// (Datei 0x56650 hinter der Schleife 0x564D2–0x56593, vorher in <see cref="StartFinanceSeason"/>).
    /// [ORIGINAL] Datei 0x56636–0x56661: In derselben Managerschleife trägt 0x5D90D(1) vor den Angeboten jedes Managers alle
    /// Manager in die Bestenliste ein (<see cref="HighscoreRules.AddSeasonChangeEntries"/>); die Bewertung, die das dabei
    /// speichert, nehmen die Angebote dieses Managers.
    /// </summary>
    internal void StartSponsorSeason()
    {
        using var scope = Draws.Scope(DrawScopes.HighscoreSponsors);
        var entries = new List<HighscoreEntry>();
        foreach (var manager in Managers)
        {
            HighscoreRules.AddSeasonChangeEntries(this, manager, entries);
            Finances.RefreshSponsorOffers(manager, noDice: false);
        }
        s_seasonChangeHighscore.AddOrUpdate(this, entries);
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameState, List<HighscoreEntry>> s_seasonChangeHighscore = new();

    /// <summary>
    /// Einträge in die Bestenliste beim letzten Saisonwechsel in der Reihenfolge des Originals (je Manager am Zug alle Manager),
    /// Kennung 0. Die Oberfläche fügt sie in die Liste ein und speichert sie (Datei <c>high\h.&lt;Schlüssel&gt;</c>). Kein
    /// Spielstandsfeld (außerhalb der Instanz abgelegt, damit Spielstand und Schema unberührt bleiben); nach dem Laden leer.
    /// Ein Feld im Spielstand würde die Liste doppelt führen: Die Bestenliste ist eine eigene Datei des Originals (<c>high\h.&lt;Schlüssel&gt;</c>)
    /// und gehört nicht zum Spielstand. Ein Rückruf bräuchte einen Eintrag je Oberfläche und verlöre die Einträge ohne Empfänger genauso;
    /// die Liste hier bleibt bis zum nächsten Saisonwechsel lesbar und lässt sich ohne Oberfläche prüfen.
    /// </summary>
    public IReadOnlyList<HighscoreEntry> SeasonChangeHighscoreEntries =>
        s_seasonChangeHighscore.TryGetValue(this, out var entries) ? entries : [];

    internal void WeeklyFinances()
    {
        foreach (var manager in Managers)
            WeeklyManagerFinances(manager);
    }

    /// <summary>
    /// Tagesabschluss 0x3ED01 eines Managers ([ORIGINAL] Datei 0x3ED01–0x3F184, tagesabschluss/hauptweg.py): Baufirmen (11 Würfe,
    /// Datei 0x3ED20), Zinskonto, Werbeangebote mit Preis der Talentsuche (Monatsletzter, Monatsmitte; 0x3FB47, Datei 0x3EEB2/0x3EEC7),
    /// am 1. die Restlaufzeiten der Werbeverträge (0x3EF52), am Monatsletzten der Monatsabschluss (0x3F02C). Der Börsentag 0x5784A
    /// ruft das Original nach den Baufirmen (Datei 0x3ED4A) in jedem Tagesabschluss; im Remake nur in dem des letzten Managers,
    /// also einmal je Kalendertag (Entscheidung des Nutzers, <c>docs/finanzen-rekonstruktion.md</c>), an derselben Stelle der
    /// Zugfolge (mit einem Manager zugleich wie im Original; Mitschnitt FILE52 Tag 1: 0x579B2 nach den 11 Zügen 0x3ED20, vor
    /// 0x3F8F3). Aufrufer:
    /// Hauptweg und WM-Schleife (<see cref="AdvanceFinance"/>), Sommerpause (<see cref="RunSummerDay"/>).
    /// </summary>
    private void DayClose(DateOnly date, int i)
    {
        var manager = Managers[i];
        Finances.ForgiveBuilders(manager);
        if (Finances.StockDayInDayClose(i)) // Vergleichsschalter FinanceStocks.cs
            Finances.AdvanceStocks();
        Finances.AccrueDailyInterest(date, i);
        Finances.DailySponsorOffers(date, manager);
        if (date.Day == 1)
            Finances.CountDownSponsorContracts(manager);
        if (date.Day == DateTime.DaysInMonth(date.Year, date.Month))
        {
            Finances.KeepLastIncome(manager); // [ORIGINAL] 0x3E657 im Tagesabschluss (Datei 0x3F09E), vor dem Monatsabschluss
            MonthlyFinances(manager);
        }
    }

    /// <summary>Monatsabschluss 0x3F02C eines Managers (Sommerpause je Manager verschränkt A526).</summary>
    private void MonthlyFinances(Manager manager)
    {
        {
            var club = Clubs[manager.ClubIndex];
            BookThirds(manager, FinanceCategory.Gehaelter, -FinanceRules.MonthlyWagesThirds(this, club)); // A380: samt eigener Transferliste
            var insurance = FinanceRules.MonthlyInsuranceThirds(this, club);
            if (insurance > 0)
                BookThirds(manager, FinanceCategory.Versicherung, -insurance);
            // [ORIGINAL] Monatsabschluss 0x3F02C: Grundausgaben und Stadionunterhalt (Finanzbuch „Unterhalt“),
            // Grundeinnahmen („Sponsoren“), danach das Zinskonto des Tagesabschlusses.
            BookThirds(manager, FinanceCategory.Unterhalt, -(Finances.MonthlyBaseExpensesThirds(manager) + Finance(manager).Stadium.MonthlyUpkeepThirds));
            BookThirds(manager, FinanceCategory.Sponsoren, Finances.MonthlyBaseIncomeThirds(manager));
            MonthlyManagerFinances(manager);
            Finances.BookAccruedInterest(manager);
        }
    }

    // Erweiterungspunkte für weitere Teile des Pakets (Werbung, Stadionbau, Jugend …).
    private long RecurringExpenses(Manager manager) => Finance(manager).YouthFunding;
    /// <summary>
    /// Stadionbau 0x3D316 eines Managers: zuerst die Stadionschäden 0x3CFA0 (Datei 0x3D330, <see cref="FinanceModule.WeeklyStadiumDamage"/>),
    /// dann der Baufortschritt. Aufrufer: Hauptweg (<see cref="MainPathDailyRunAndBuild"/>), WM-Schleife, Sommerpause.
    /// </summary>
    private void WeeklyManagerFinances(Manager manager)
    {
        Finances.WeeklyStadiumDamage(manager);
        foreach (var done in Finances.AdvanceConstruction(manager))
            Finances.ConstructionCompleted(manager, done);
    }

    private void MonthlyManagerFinances(Manager manager)
    {
        Finances.BookSponsoring(manager);
        Finances.SettleYouth(manager);
    }
}
