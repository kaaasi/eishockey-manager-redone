namespace EishockeyManager.Core;

/// <summary>
/// Monatliche Grundeinnahmen und Grundausgaben nach dem Original (Belege in
/// <c>docs/finanzen-rekonstruktion.md</c>). Das Original rechnet in Drittel-DM; die Positionen werden in Drittel-DM
/// gebildet und gebucht (<see cref="GameState.BookThirds"/>), DM nur für die Anzeige (abgeschnitten wie im Original).
/// </summary>
public static partial class FinanceRules
{
    /// <summary>Interne Geldeinheit des Originals: ein Drittel DM (Ausgabefunktion 99F:02D8).</summary>
    public const int ThirdsPerMark = 3;

    /// <summary>
    /// Startkonto in DM. [ORIGINAL] em.exe 0x29BD5: 1.200.000 + 150.000 · (5 − Level) Drittel
    /// = 400.000 + 50.000 · (5 − Level) DM (Karriere-Video Level 3: 500.000 DM, UI-Video Level 5: 400.000 DM).
    /// </summary>
    public static long StartMoney(int level) => ToMarks(StartMoneyThirds(level));

    /// <summary>Startkonto in Drittel-DM. [ORIGINAL] em.exe 0x29BD5: 1.200.000 + 150.000 · (5 − Level).</summary>
    public static long StartMoneyThirds(int level) => 1_200_000L + 150_000L * (ManagerSetup.LevelCount - 1 - level);

    /// <summary>
    /// [ORIGINAL] em.exe Datei 0x3E819 ff.: Sockel der Monatsausgaben 130.000 Drittel minus 10.000 je Stufe
    /// „5 − Level“ minus 20 × Ligawert (DGROUP 0x52C2: 2400, 1800, 990 für Bundesliga, 2. Liga, Oberliga).
    /// </summary>
    private static readonly long[] LeagueExpenseFactor = [2400, 1800, 990];

    /// <summary>
    /// [ORIGINAL] 0x3E9A1 ff.: 175.000 × (Preisindex − 25) / 100 × (2 − Start-Liga) Drittel; Preisindex DGROUP 0x2BC = 100.
    /// In der 2. Liga werden zusätzlich 60.000 Drittel abgezogen (0x3E9F0).
    /// </summary>
    public const int PriceIndex = 100;

    /// <summary>Grundausgaben pro Monat in Drittel-DM (ohne Gehälter, Stadion, Jugend). [ORIGINAL] 0x3E811.</summary>
    public static long MonthlyBaseExpenseThirds(int level, League league)
    {
        var tier = (int)league;
        var thirds = 130_000L - 10_000L * (ManagerSetup.LevelCount - 1 - level) - 20L * LeagueExpenseFactor[tier];
        thirds += 175_000L * (PriceIndex - 25) / 100 * (2 - tier);
        if (league == League.ZweiteLiga)
            thirds -= 60_000;
        return thirds;
    }

    /// <summary>
    /// Grundeinnahmen pro Monat in Drittel-DM. [ORIGINAL] 0x3E657: 5 × Spielerzahl × Summe der vier Teamwerte
    /// (Kondition und Technik, Abwehr und Sturm; Vereinsfelder 0x18–0x1B). Belegt am Video: ESC Wolfsburg
    /// 20 Spieler, Teamwerte 122 → 12.200 Drittel = 4.066 DM; Berliner SC 119 → 3.966 DM.
    /// </summary>
    public static long MonthlyBaseIncomeThirds(int players, int teamValueSum) => 5L * players * teamValueSum;

    /// <summary>
    /// Summe der vier Teamwerte eines Vereins. [ORIGINAL] 0x3E657 liest die Vereinsfelder 0x18–0x1B (Kondition und
    /// Technik je Abwehr und Sturm), nicht die Spieler (A035); im Remake Datenbankstärke + Abweichung
    /// (<see cref="MatchEngine.TeamValuesOf"/>, Lader 0x2EF1B beim Spielstart Datei 0x439BB, Wanderung 0x9D1B, 
    /// A505). [REMAKE] Für den Sturm gilt wie im Lader die Vereinsstärke (Datenbankbyte 0); ohne Teamwerte (nur Spielstände vor
    /// Schema 12) zählen die Abweichungen 0.
    /// </summary>
    public static int TeamValueSum(GameState game, Club club)
    {
        _ = game;
        var v = MatchEngine.TeamValuesOf(club);
        return 4 * club.Strength + v.DefenseCondition + v.AttackCondition + v.DefenseTechnique + v.AttackTechnique;
    }

    /// <summary>Drittel-DM → DM wie die Anzeige des Originals (abgeschnitten, Vorzeichen bleibt).</summary>
    public static long ToMarks(long thirds) => thirds / ThirdsPerMark;

    /// <summary>
    /// Trainingsanteil der Anzeige „Ausgaben“ in Drittel-DM aus den Kosten je Trainingstag X (Managerfeld 0x97EE).
    /// [ORIGINAL] em.exe 0x3E86B–0x3E8B5 (nur mit Flag 1): X um 3 nach links geschoben (0:0x52A) plus X/2, also
    /// 8,5 Trainingstage = 4,25 Wochen à zwei Trainingstage.
    /// </summary>
    public static long MonthlyTrainingExpenseThirds(long costPerTrainingDayThirds) =>
        8 * costPerTrainingDayThirds + costPerTrainingDayThirds / 2;

    /// <summary>
    /// Grenze des Kontostands in DM. [ORIGINAL] em.exe 0x3F10E–0x3F165: am Monatsabschluss auf ±500.000.000 Drittel
    /// begrenzt.
    /// </summary>
    public const long BalanceLimit = BalanceLimitThirds / ThirdsPerMark;

    /// <summary>Grenze des Kontostands in Drittel-DM. [ORIGINAL] em.exe 0x3F10E–0x3F165.</summary>
    public const long BalanceLimitThirds = 500_000_000L;
}

public sealed partial class ManagerFinance
{
    /// <summary>
    /// Liga des Vereins als „Stufe“ der Kosten ([ORIGINAL] Manager-Feld 0x9746): bei Spielbeginn gesetzt und am
    /// Saisonende aus dem Vereinsindex neu bestimmt (Datei 0x563C0), also die Liga der kommenden Saison.
    /// </summary>
    public League CostLeague { get; internal set; } = League.Oberliga;

    /// <summary>
    /// Zinskonto in Drittel-DM: täglich aufgelaufene Zinsen (Sparbuch, Kredite, Überziehung), gebucht am
    /// Monatsletzten. [ORIGINAL] DGROUP 0x2A0 + 4 × Manager, Tagesabschluss 0x3ED01, Monatsabschluss 0x3F0DA.
    /// </summary>
    public long InterestAccrualThirds { get; internal set; }

    /// <summary>Anteil des Zinskontos, der auf Manager-Kredite entfällt (nur für das Finanzbuch).</summary>
    public long ManagerLoanAccrualThirds { get; internal set; }

    // Zuletzt berechnete Einnahmen eines Managers (Managersatz 965B+0x197, DGROUP 0x97F2, Drittel-DM).
    // [ORIGINAL] 0x3E657 („Einnahmen“: Grundeinnahmen, Werbeverträge, Zinsertrag auf Forderungen) schreibt die Summe, nach unten auf 0
    // begrenzt, in 0x97F2 + 0x1AF · Manager (Datei 0x3E7D8–0x3E805). Aufrufer: Tagesabschluss 0x3ED01 am Monatsletzten (Datei
    // 0x3F09E; Verlauf FILE52 Tag 7 = 30. September → 40125 = Grundeinnahmen, docs/analyse/dosbox-debug.md §4) sowie die
    // Anzeigen Finanzen und Statistik (Datei 0x2AF09, 0x2DDE4). Der Monatsabschluss ruft ohne Zinsertrag (Argument 0, Datei 0x3F09A;
    // Abfrage Datei 0x3E7CF–0x3E7D3), die Zinsen bucht er getrennt. Belege: FILE36/FILE39/FILE21 = Grundeinnahmen des Stands; FILE76
    // 133741 = 28140 + 94726 Werbung + 10875 Zinsertrag stammt aus einer Anzeige.
    // [ABWEICHUNG] Das Remake rechnet den Wert nur am Monatsletzten; die Anzeigen ändern keinen Spielzustand (AGENTS.md §4), ein Stand nach
    // dem Öffnen der Finanzen trägt im Original deshalb einen neueren Wert.

    /// <summary>Zuletzt berechnete Einnahmen in Drittel-DM (0 vor der ersten Berechnung).</summary>
    public long LastIncomeThirds { get; internal set; }
}

public sealed partial class FinanceModule
{
    /// <summary>Spieler, für die der Manager Gehalt zahlt: Kader (Spieler auf dem Transfermarkt bleiben im Kader).</summary>
    private static int PaidPlayers(Club club) => club.Players.Count;

    /// <summary>Grundeinnahmen des Monats in DM (Teamwerte × Spielerzahl). [ORIGINAL] 0x3E657.</summary>
    public long MonthlyBaseIncome(Manager manager) => FinanceRules.ToMarks(MonthlyBaseIncomeThirds(manager));

    /// <summary>Grundeinnahmen des Monats in Drittel-DM. [ORIGINAL] 0x3E657.</summary>
    public long MonthlyBaseIncomeThirds(Manager manager)
    {
        var club = _game.Clubs[manager.ClubIndex];
        return FinanceRules.MonthlyBaseIncomeThirds(PaidPlayers(club), FinanceRules.TeamValueSum(_game, club));
    }

    /// <summary>Grundausgaben des Monats in DM (Level, Start-Liga). [ORIGINAL] 0x3E811.</summary>
    public long MonthlyBaseExpenses(Manager manager) => FinanceRules.ToMarks(MonthlyBaseExpensesThirds(manager));

    /// <summary>Grundausgaben des Monats in Drittel-DM. [ORIGINAL] 0x3E811.</summary>
    public long MonthlyBaseExpensesThirds(Manager manager) =>
        FinanceRules.MonthlyBaseExpenseThirds(manager.Level, _game.Finance(manager).CostLeague);

    /// <summary>
    /// Zinsertrag auf Forderungen pro Monat in DM, wie die Anzeige „Einnahmen“: 2,5 % auf Manager-Kredite,
    /// 1 % auf das Sparbuch. [ORIGINAL] 0x3E73B ff. (Flag 1).
    /// </summary>
    public long MonthlyReceivableInterest(Manager manager) => FinanceRules.ToMarks(MonthlyReceivableInterestThirds(manager));

    /// <summary><see cref="MonthlyReceivableInterest"/> in Drittel-DM (Prozente auf die Drittel-Beträge, abgeschnitten).</summary>
    public long MonthlyReceivableInterestThirds(Manager manager) =>
        ManagerLoans.Where(l => l.Lender == IndexOf(manager)).Sum(l => l.AmountThirds * 25 / 1000)
        + _game.Finance(manager).Bank.SavingsThirds * 10 / 1000;

    /// <summary>
    /// Kreditzinsen pro Monat in DM, wie die Anzeige „Ausgaben“: 4 % Bankkredit, 2,5 % Manager-Kredite.
    /// [ORIGINAL] 0x57768 (Modus 1) mit 0x57C64.
    /// </summary>
    public long MonthlyDebtInterest(Manager manager) => FinanceRules.ToMarks(MonthlyDebtInterestThirds(manager));

    /// <summary><see cref="MonthlyDebtInterest"/> in Drittel-DM (Prozente auf die Drittel-Beträge, abgeschnitten).</summary>
    public long MonthlyDebtInterestThirds(Manager manager) =>
        ManagerLoans.Where(l => l.Borrower == IndexOf(manager)).Sum(l => l.AmountThirds * 25 / 1000)
        + _game.Finance(manager).Bank.CreditThirds * 4 / 100;

    /// <summary>
    /// Täglicher Zinslauf eines Managers (Teil des Tagesabschlusses 0x3ED01 je Manager, <see cref="GameState.DayClose"/>): (Zinsertrag
    /// [2 % Manager, 1 % Sparbuch] − Kreditzinsen − 10 % eines negativen Kontostands) / (Tage des Monats + 1) in Drittel-DM aufs
    /// Zinskonto. [ORIGINAL] 0x3ED4F–0x3EE6B.
    /// </summary>
    internal void AccrueDailyInterest(DateOnly date, int i)
    {
        var days = DateTime.DaysInMonth(date.Year, date.Month) + 1;
        {
            var manager = _game.Managers[i];
            var finance = _game.Finance(manager);
            // [ORIGINAL] Prozente auf die Drittel-DM-Einträge der Darlehensliste, je Eintrag abgeschnitten (Datei 0x3ED8C–0x3EE37).
            var receivables = ManagerLoans.Where(l => l.Lender == i).Sum(l => l.AmountThirds * 2 / 100);
            var managerDebts = ManagerLoans.Where(l => l.Borrower == i).Sum(l => l.AmountThirds * 25 / 1000);
            var bank = finance.Bank.SavingsThirds * 1 / 100 - finance.Bank.CreditThirds * 4 / 100;
            var overdraftThirds = manager.MoneyThirds < 0 ? manager.MoneyThirds / 10 : 0;
            // [ORIGINAL] Eine Summe über alle Teile ([bp-4]), einmal geteilt (Datei 0x3EE52, Aufruf 0x227C), nach DGROUP 0x2A0.
            finance.InterestAccrualThirds += (receivables - managerDebts + bank + overdraftThirds) / days;
            // [APPROX] Das Original führt nur das eine Zinskonto; den Anteil der Manager-Kredite (Finanzbuch „Manager-Kredite“)
            // trennt das Remake für die Anzeige mit eigener Teilung ab.
            finance.ManagerLoanAccrualThirds += (receivables - managerDebts) / days;
        }
    }

    /// <summary>Monatsletzter ([ORIGINAL] 0x3F02C bei Tag = Monatslänge): Zinskonto buchen (Finanzbuch „Zinsen“ bzw. „Manager-Kredite“) und leeren.</summary>
    internal void BookAccruedInterest(Manager manager)
    {
        var finance = _game.Finance(manager);
        var total = finance.InterestAccrualThirds;
        var managers = finance.ManagerLoanAccrualThirds;
        if (managers != 0)
            _game.BookThirds(manager, FinanceCategory.ManagerKredite, managers);
        if (total - managers != 0)
            _game.BookThirds(manager, FinanceCategory.Zinsen, total - managers);
        finance.InterestAccrualThirds = 0;
        finance.ManagerLoanAccrualThirds = 0;
        // [ORIGINAL] 0x3F10E: Begrenzung nach Einnahmen, Ausgaben und Zinsen; keine Buchung (kein Aufwand/Ertrag).
        manager.SetMoneyThirds(Math.Clamp(manager.MoneyThirds, -FinanceRules.BalanceLimitThirds, FinanceRules.BalanceLimitThirds));
    }

    /// <summary>
    /// [ORIGINAL] 0x3E657 am Monatsletzten: Einnahmen ohne Zinsertrag festhalten (Argument 0, Datei 0x3F09A–0x3F09E;
    /// <see cref="ManagerFinance.LastIncomeThirds"/>).
    /// </summary>
    internal void KeepLastIncome(Manager manager) =>
        _game.Finance(manager).LastIncomeThirds = Math.Max(0, MonthlyBaseIncomeThirds(manager) + _game.Finance(manager).Sponsoring.MonthlyIncomeThirds);

    /// <summary>
    /// [ORIGINAL] Pokalprämie 500.000 DM: em.exe Datei 0x55CD3–0x55D02 prüft den Verein gegen DGROUP 0x387 und bucht
    /// 0x0016E360 = 1.500.000 Drittel-DM. 0x387 ist der DEB-Pokalsieger (Titelbild 0x350B6: 0xD0E6 Deutscher Meister,
    /// 0x387 DEB-Pokalsieger, 0x388 Europacupsieger). Der Deutsche Meister bekommt nur ein Statusbit (0x55BE4), kein Geld.
    /// Karriere-Video: Pokalsieg 600.000 DM (500.000 + ein 100.000er), Deutscher Meister 200.000 DM (zwei 100.000er).
    /// </summary>
    public const long CupWinnerPremium = 500_000;

    /// <summary>
    /// [ORIGINAL] Einzelprämie: Datei 0x271A9/0x271EF/0x2723C bucht jeweils 0x000493E0 = 300.000 Drittel-DM = 100.000 DM:
    /// Symbol 12 bester Torhüter der eigenen Liga im Kader, Symbol 3 Topscorer der eigenen Liga im Kader (Rangliste
    /// 0xC8:0x20), Symbol 13 Fair-Play-Erster (0xE0:0x20 sortiert die Liga nach Strafminuten).
    /// als <see cref="SeasonEvent.BestGoalie"/>, <see cref="SeasonEvent.TopScorer"/> und
    /// <see cref="SeasonEvent.FairPlay"/> (<see cref="StatisticsModule.SinglePremiumEvents"/>); gebucht mit den übrigen Prämien in
    /// <see cref="SeasonPremium"/>. [ORIGINAL] Datei 0x271A9 ff. erhöht dazu den Prämienzähler des Managers (DGROUP
    /// 0xE289 + 4 · Manager) – im Remake das Finanzbuch „Prämien“ über <see cref="GameState.Book"/>.
    /// </summary>
    public const long SinglePremium = 100_000;

    /// <summary>
    /// [ORIGINAL] Aufstieg (Statusbit 1 gesetzt, Bit 2 nicht gesetzt): Datei 0x270A8–0x27124.
    /// Nach Umstellung auf Liga 0: 0x0016E360 / 3 = 500.000 DM, sonst 0x000DBBA0 / 3 = 300.000 DM.
    /// </summary>
    public static long PromotionPremium(League from) => from switch
    {
        League.ZweiteLiga => 500_000,
        League.Oberliga => 300_000,
        _ => 0,
    };

    /// <summary>
    /// Tabellenprämie: gibt es im Original nicht. [ORIGINAL] Karriere-Video 0:35:54 „1. Platz der Zweite Liga, Prämien:
    /// keine“; die 100.000 DM bei 0x2723C sind die Fair-Play-Prämie (siehe <see cref="SinglePremium"/>).
    /// </summary>
    public static long Premium(League league, int rank) => 0;

    /// <summary>
    /// Prämien nach tatsächlichen Ereignissen, gemeinsam genau einmal über Book gebucht. Deutscher Meister und
    /// Europapokalsieg bringen im Original kein Geld; je Einzelprämie (bester Torhüter,
    /// Topscorer, Fair-Play) <see cref="SinglePremium"/>.
    /// </summary>
    public static long SeasonPremium(League league, int rank, IReadOnlyCollection<SeasonEvent> events)
    {
        var result = Premium(league, rank);
        if (events.Contains(SeasonEvent.Promotion)) result += PromotionPremium(league);
        if (events.Contains(SeasonEvent.CupWinner)) result += CupWinnerPremium;
        result += SinglePremium * events.Count(e => e is SeasonEvent.BestGoalie or SeasonEvent.TopScorer or SeasonEvent.FairPlay);
        return result;
    }

    /// <summary>Byte DGROUP 0xA8A0: Monat (0–11) beim letzten Tageslauf.</summary>
    /// <remarks>
    /// [ORIGINAL] Der Tageslauf 0x54C9F kopiert den Monat DGROUP 0x5A1C (0-basiert) nach 0xA8A0: im Hauptweg zu Beginn (Datei 0x54D3E),
    /// in der WM-Schleife (Datei 0x55573) und nach dem Weiterzählen des Tageszählers (Datei 0x564D5); sonst schreibt niemand das Byte.
    /// In den Ständen aus dem Spiel ist es darum der Monat des Spieltags (FILE16A 1, FILE36 10, FILE44 3). Die mit
    /// <c>emtool hok patch</c> verschobenen Stände FILE13 und FILE16 tragen noch den Monat vor dem Verschieben (8, Datum Januar);
    /// der Import übernimmt das Byte, der nächste Tageswechsel setzt es wie das Original neu.
    /// </remarks>
    internal int DayRunMonth => _dayRunMonth;

    private int _dayRunMonth;

    internal void SetDayRunMonth(int month) => _dayRunMonth = month;

    /// <summary>[ORIGINAL] Tageslauf zum Tag <paramref name="day"/>: 0xA8A0 = Monat des Tags.</summary>
    internal void RecordDayRunMonth(int day) => _dayRunMonth = SeasonCalendar.LayoutDate(_game.FinanceTarget(day)).Month - 1;
}
