namespace EishockeyManager.Core;

public sealed partial class Club
{
    /// <summary>
    /// Strafminuten des Vereins in den Ligaspielen dieser Saison (Fair-Play-Tabelle). [ORIGINAL] DGROUP 0x82A1 + 0x50 ·
    /// Verein (Wort): Datei 0x35967–0x35986 addiert bei jeder Strafe (Code &amp; 7 = 2 bzw. 5 Minuten) nur am
    /// Ligaspieltag (Wettbewerbscode DGROUP 0xD0C2 = 7); Datei 0x5647A–0x56497 setzt die Werte der Vereine 0–63 nach den
    /// Prämien des Saisonendes auf 0.
    /// </summary>
    public int LeaguePenaltyMinutes { get; private set; }

    internal void SetLeaguePenaltyMinutes(int minutes) => LeaguePenaltyMinutes = minutes;

    internal void AddLeaguePenaltyMinutes(int minutes) => LeaguePenaltyMinutes += minutes;

    private static void SwapLeaguePenaltyMinutes(Club a, Club b) =>
        (a.LeaguePenaltyMinutes, b.LeaguePenaltyMinutes) = (b.LeaguePenaltyMinutes, a.LeaguePenaltyMinutes);
}

/// <summary>Zeile der Fair-Play-Tabelle: Platz, Verein, Strafminuten und Ligaspiele.</summary>
public sealed record FairPlayRow(int Rank, Club Club, int PenaltyMinutes, int Games)
{
    /// <summary>
    /// [ORIGINAL] „PRO SPIEL“ in Hundertsteln (Datei 0x2A4B5–0x2A4FA): Strafminuten · 100 / Spiele, ohne Spiele durch 1.
    /// </summary>
    public int PerGameHundredths => PenaltyMinutes * 100 / Math.Max(1, Games);
}

public sealed partial class StatisticsModule
{
    /// <summary>
    /// Strafminuten eines Ligaspiels gutschreiben (Aufruf aus <see cref="GameState.PlayNextMatchDay"/>). [ORIGINAL] Datei 0x35967:
    /// nur am Ligaspieltag; Pokale, Play-Offs, Relegation und WM zählen nicht.
    /// </summary>
    internal static void CountLeaguePenalties(Club home, Club away, MatchReport report)
    {
        home.AddLeaguePenaltyMinutes(report.HomePenaltyMinutes);
        away.AddLeaguePenaltyMinutes(report.AwayPenaltyMinutes);
    }

    /// <summary>[ORIGINAL] Neue Saison: Strafminuten aller Vereine auf 0 (Datei 0x5647A, nach den Prämien 0x5645D).</summary>
    internal void ResetLeaguePenalties()
    {
        foreach (var club in _game.Clubs)
            club.SetLeaguePenaltyMinutes(0);
    }

    /// <summary>
    /// Ligaspiele eines Vereins in dieser Saison. [ORIGINAL] Datei 0x2A4C1–0x2A4DD: Vereinsstatistik +0 (Heimspiele) +
    /// +1 (Auswärtsspiele), DGROUP 0x8278 + 0x50 · Verein; im Remake die gespielten Ligaspiele in <see cref="CompetitionModule.Results"/>.
    /// </summary>
    public int LeagueGames(Club club) => _game.Cups.Results.Count(r => r.Involves(club.Index));

    /// <summary>
    /// Fair-Play-Tabelle einer Liga. [ORIGINAL] em.exe Ov 0xE0, Datei 0x2A1E0 (<c>0xE0:0x20</c>): die zwölf Vereine ab
    /// DGROUP 0x7C0 + Liga in Indexfolge, Austauschsortierung aufsteigend nach Strafminuten (Datei 0x2A21D–0x2A292:
    /// Tausch nur bei echt mehr Minuten). Bei Gleichstand um Platz 1 steht der Verein mit dem kleineren Index vorn
    /// (das entscheidet die Fair-Play-Prämie); dahinter ist die Sortierung nicht stabil und wird genau so nachgebildet.
    /// [ORIGINAL] Indexfolge = Satzfolge der Liga nach der Ligamischung Datei 0x35EDD (<see cref="SeasonModule.LeagueSlots"/>, S-K6,
    /// vorher als Näherung Vereinsindex, A194).
    /// </summary>
    public IReadOnlyList<FairPlayRow> FairPlayTable(League league)
    {
        var order = _game.Seasons.LeagueSlots(league).Select(i => _game.Clubs[i]).ToList();
        for (var i = 0; i < order.Count; i++)
            for (var j = i + 1; j < order.Count; j++)
                if (order[i].LeaguePenaltyMinutes > order[j].LeaguePenaltyMinutes)
                    (order[i], order[j]) = (order[j], order[i]);
        return order.Select((c, i) => new FairPlayRow(i + 1, c, c.LeaguePenaltyMinutes, LeagueGames(c))).ToList();
    }

    /// <summary>
    /// Einzelprämien eines Managers am Saisonende in der Reihenfolge des Fensters „Saisonende“ (Datei 0x27184–0x2725D):
    /// bester Torhüter (Symbol 12), Topscorer (Symbol 3), Fair-Play-Erster (Symbol 13). Je Ereignis
    /// <see cref="FinanceModule.SinglePremium"/> über <see cref="FinanceModule.SeasonPremium"/>.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Torhüter und Topscorer: Kennungen aus <c>0xC8:0x20(1)</c> je Manager (Datei 0x5576E), beide
    ///   aus der Liga des Managers (<see cref="PlayerStatistics"/>).</item>
    /// <item>[ORIGINAL] Fair-Play: <c>0xE0:0x20(0)</c> (Datei 0x27213) liefert 1, wenn der Erste der Fair-Play-Tabelle der
    ///   eigenen Liga der Verein des Managers ist (Vereinsfeld 0x16 = Manager + 1, Datei 0x2A29D–0x2A2CC).</item>
    /// </list>
    /// </summary>
    public IReadOnlyList<SeasonEvent> SinglePremiumEvents(Manager manager, League league)
    {
        var events = new List<SeasonEvent>();
        if (PlayerStatistics.BestGoalie(_game, league) is { } goalie && goalie.Club.Index == manager.ClubIndex)
            events.Add(SeasonEvent.BestGoalie);
        if (PlayerStatistics.TopScorer(_game, league) is { } scorer && scorer.Club.Index == manager.ClubIndex)
            events.Add(SeasonEvent.TopScorer);
        if (FairPlayTable(league) is [var first, ..] && first.Club.Index == manager.ClubIndex)
            events.Add(SeasonEvent.FairPlay);
        return events;
    }
}

public sealed partial class Club
{
    /// <summary>
    /// Laufende Serien des Vereins (<see cref="Series"/>). [ORIGINAL] Keine Schreibstelle außer 0x50283 (Ligaergebnis) und
    /// dem Tausch der Vereinssätze 0x36554–0x36593: die Serien laufen über das Saisonende hinweg weiter.
    /// </summary>
    public IReadOnlyList<int> SeriesCurrent => WritableSeriesCurrent;

    /// <summary>Schreibzugriff des Kerns auf <see cref="SeriesCurrent"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(SeriesCurrent))]
    internal int[] WritableSeriesCurrent { get; init; } = new int[Series.Count];
}

public sealed partial class Manager
{
    /// <summary>
    /// Rekordserien des Managers (in Klammern hinter der laufenden Serie). [ORIGINAL] DGROUP 0xBABB + 0x15 · Manager;
    /// außer 0x50D4B keine Schreibstelle – die Rekorde gelten für das ganze Spiel, auch über einen Vereinswechsel.
    /// </summary>
    public IReadOnlyList<int> SeriesRecords => WritableSeriesRecords;

    /// <summary>Schreibzugriff des Kerns auf <see cref="SeriesRecords"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(SeriesRecords))]
    internal int[] WritableSeriesRecords { get; init; } = new int[Series.Count];

    /// <summary>
    /// Über-/Unterzahl der Saison (<see cref="PowerPlay"/>, Managerfelder DGROUP 0x97D2 + 2 · k, k = 0 … 5).
    /// </summary>
    public IReadOnlyList<int> PowerPlayCounts => WritablePowerPlayCounts;

    /// <summary>Schreibzugriff des Kerns auf <see cref="PowerPlayCounts"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(PowerPlayCounts))]
    internal int[] WritablePowerPlayCounts { get; init; } = new int[PowerPlay.Count];
}

/// <summary>Werte des Bildschirms „Totale“ für einen Manager (alles nur gelesen).</summary>
public sealed partial class StatisticsModule
{
    /// <summary>
    /// Ligaergebnis in die Serien beider Vereine eintragen (Aufruf aus <see cref="GameState.PlayNextMatchDay"/>). [ORIGINAL]
    /// 0x50283 (Datei 0x50443–0x50AB4), nur bei Wettbewerbscode DGROUP 0xD0C2 = 7 (Liga) oder 8 (WM-Gruppe, aus
    /// <see cref="NationalModule.EnterNationalResult"/>); bei jedem anderen Code springt 0x50283 nach der Begegnungstabelle ans Ende
    /// (Datei 0x5030D–0x5031B). DEB-Pokal (Code 6, Datei 0x35E7C), Play-offs und Aufstiegsrunden (Code 1, Datei 0x31AB7),
    /// Europapokal, WM-Endrunde und Freundschaftsspiele zählen also keine Serien.
    /// </summary>
    internal static void CountSeries(Club home, Club away, int homeGoals, int awayGoals)
    {
        Series.Enter(home.WritableSeriesCurrent, homeGoals, awayGoals, home: true);
        Series.Enter(away.WritableSeriesCurrent, awayGoals, homeGoals, home: false);
    }

    /// <summary>Rekordserien aller Manager nach einem Ligaspieltag fortschreiben. [ORIGINAL] Datei 0x50CDB–0x50D65.</summary>
    internal void UpdateSeriesRecords()
    {
        foreach (var manager in _game.Managers)
            Series.UpdateRecords(manager.WritableSeriesRecords, _game.Clubs[manager.ClubIndex].WritableSeriesCurrent);
    }

    /// <summary>[ORIGINAL] Saisonwechsel Datei 0x5588E–0x558B2: Über-/Unterzahl-Zähler aller Manager auf 0.</summary>
    internal void ResetPowerPlayStatistics()
    {
        foreach (var manager in _game.Managers)
            Array.Clear(manager.WritablePowerPlayCounts);
    }

    /// <summary>
    /// „TORE/SPIEL“ bzw. „GEGENTORE/SPIEL“ in Zehnteln. [ORIGINAL] 0x2ECA0: Ligatabelle des Vereins (DGROUP 0x8270 + 0x50 ·
    /// Verein: Tore +0/+1, Gegentore +4/+5, Spiele +8/+9 für Heim/Auswärts), Gesamt = Summe beider; Wert = Tore · 10 /
    /// Spiele (LDIV), ohne Spiel 0. Im Remake die Ligaergebnisse der Saison (<see cref="CompetitionModule.Results"/>).
    /// </summary>
    public int GoalsPerGameTenths(Club club, SeriesColumn column, bool against)
    {
        var games = 0;
        var goals = 0;
        foreach (var result in _game.Cups.Results.Where(r => r.Involves(club.Index)))
        {
            var (goalsFor, goalsAgainst, home) = result.For(club.Index);
            if (column == SeriesColumn.Home && !home || column == SeriesColumn.Away && home)
                continue;
            games++;
            goals += against ? goalsAgainst : goalsFor;
        }
        return games == 0 ? 0 : goals * 10 / games;
    }

    /// <summary>
    /// „BENÖTIGTER SCHNITT“: Zuschauer je Heimspiel, die den Monatsfehlbetrag decken. [ORIGINAL] 0x3EB30:
    /// (Ausgaben 0x3E811(1, 1) − Einnahmen 0x3E657(1)) in Drittel-DM · 12 / 23 · [0x7A1] / [0x79D] (= 1 / 3) / Eintritt
    /// (Managerfeld 0x973F), negativ → 0. [APPROX] Ausgaben und Einnahmen liefert das Remake in DM
    /// (<see cref="GameState.MonthlyExpenses"/>, <see cref="GameState.MonthlyIncome"/>); sie werden mal 3 als Drittel genommen, die Rundung
    /// der Einzelposten kann den Wert um wenige Zuschauer verschieben.
    /// </summary>
    public long RequiredAverage(Manager manager)
    {
        var thirds = (_game.MonthlyExpenses(manager) - _game.MonthlyIncome(manager)) * 3;
        var price = Math.Max(1, _game.Finance(manager).Stadium.TicketPrice);
        var value = thirds * 12 / 23 * 1 / 3 / price;
        return Math.Max(0, value);
    }

    /// <summary>
    /// „SCHULDEN GESAMT“ in DM. [ORIGINAL] 0x57768 mit (0, 0x63) (Datei 0x5777F–0x57834): Summe der negativen Darlehensfelder
    /// des eigenen Satzes (+0x19B + 4 · i) gegenüber allen anderen Managern (i &lt; Managerzahl) und der Bank (i = 4). Das Original
    /// führt je Partner ein Feld, gespiegelt im Satz des anderen (Buchung Datei 0x591E2–0x5932B; Bank: FILE08 Manager 0 Eintrag 4
    /// = −2.103.000, Satz 4 Eintrag 0 = +2.103.000) – also schon den Saldo: im Remake <see cref="FinanceModule.ManagerLoanNet"/> (Kredite
    /// zwischen zwei Managern verrechnet, <c>ShiftLoan</c> hält nur eine Richtung) und <see cref="BankAccount.Balance"/>
    /// (Sparbuch − Kredit). (A196); bis dahin als Näherung geführt.
    /// </summary>
    public long TotalDebts(Manager manager)
    {
        var index = _game.Finances.IndexOf(manager);
        long debts = 0;
        for (var partner = 0; partner < _game.Managers.Count; partner++)
            if (partner != index)
                debts += Math.Max(0, _game.Finances.LoanAmountThirds(partner, index) - _game.Finances.LoanAmountThirds(index, partner));
        debts += Math.Max(0, -_game.Finance(manager).Bank.BalanceThirds);
        return FinanceRules.ToMarks(debts); // [ORIGINAL] Summe der Drittel-DM-Felder, Anzeige / 3
    }
}

public sealed partial class ManagerFinance
{
    /// <summary>
    /// Zuschauerstatistik nur lesen (Bildschirm „Totale“): ohne angelegte Statistik eine leere, ohne sie im Zustand
    /// anzulegen (<see cref="HomeStatistics"/> legt sie beim ersten Zugriff an).
    /// </summary>
    public StadiumStatistics HomeStatisticsReadOnly => _homeStatistics ?? new StadiumStatistics();
}
