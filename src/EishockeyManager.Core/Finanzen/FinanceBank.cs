namespace EishockeyManager.Core;

/// <summary>Bankverbindung eines Managers: Kredit und Sparbuch (Bildschirm Finanzen, Kasten „BANK“).</summary>
public sealed class BankAccount
{
    /// <summary>
    /// Offener Kredit in Drittel-DM (positiv = Schulden bei der Bank). [ORIGINAL] Darlehensliste 965B+0x19B + 4 · 4, negativer
    /// Saldo, 32 Bit Drittel-DM.
    /// </summary>
    public long CreditThirds { get; internal set; }

    /// <summary>Guthaben auf dem Sparbuch in Drittel-DM ([ORIGINAL] positiver Saldo desselben Felds).</summary>
    public long SavingsThirds { get; internal set; }

    /// <summary>Offener Kredit in DM (<see cref="CreditThirds"/> / 3, gegen null abgeschnitten); Setzen nimmt ganze DM.</summary>
    public long Credit
    {
        get => FinanceRules.ToMarks(CreditThirds);
        internal set => CreditThirds = value * FinanceRules.ThirdsPerMark;
    }

    /// <summary>Sparbuch in DM (<see cref="SavingsThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public long Savings
    {
        get => FinanceRules.ToMarks(SavingsThirds);
        internal set => SavingsThirds = value * FinanceRules.ThirdsPerMark;
    }

    /// <summary>Saldo bei der Bank in Drittel-DM: Sparbuch minus Kredit ([ORIGINAL] ein Feld, 965B+0x19B + 4 · 4).</summary>
    public long BalanceThirds => SavingsThirds - CreditThirds;

    /// <summary>Saldo bei der Bank in DM (Anzeige unter dem Bankbild, <see cref="BalanceThirds"/> / 3).</summary>
    public long Balance => FinanceRules.ToMarks(BalanceThirds);

    /// <summary>
    /// Zinsen pro Monat: positiv = Einnahme (Sparbuch), negativ = Ausgabe (Kredit). Gebucht werden sie über das
    /// Zinskonto des Tagesabschlusses (<c>FinanceMonthly.cs</c>) aufs Konto, nicht aufs Sparbuch.
    /// </summary>
    public long MonthlyInterest =>
        (long)Math.Round(Savings * FinanceRules.SavingsRate) - (long)Math.Round(Credit * FinanceRules.CreditRate);
}

/// <summary>Kredit zwischen zwei Managern („Untereinander“, nur mit mehreren Managern).</summary>
public sealed class ManagerLoan
{
    public required int Lender { get; init; }
    public required int Borrower { get; init; }

    /// <summary>Offener Betrag in Drittel-DM ([ORIGINAL] Darlehensliste 965B+0x19B + 4 · i, 32 Bit Drittel-DM).</summary>
    public long AmountThirds { get; internal set; }

    /// <summary>Offener Betrag in DM (<see cref="AmountThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public long Amount
    {
        get => FinanceRules.ToMarks(AmountThirds);
        internal set => AmountThirds = value * FinanceRules.ThirdsPerMark;
    }
}

public sealed partial class FinanceModule
{
    /// <summary>Alle Kredite zwischen Managern.</summary>
    internal List<ManagerLoan> ManagerLoans { get; } = [];

    /// <summary>
    /// Geld von der Bank holen: zuerst vom Sparbuch abheben, den Rest als Kredit (höchstens <see cref="MaxWithdrawal"/>).
    /// Liefert den tatsächlich gutgeschriebenen Betrag.
    /// </summary>
    internal long WithdrawFromBank(Manager manager, long amount)
    {
        amount = Math.Min(amount, MaxWithdrawal(manager));
        if (amount <= 0)
            return 0;
        // [ORIGINAL] Eingabe in DM, gerechnet in Drittel-DM (Betrag · 3 auf Bankfeld und Konto, Datei 0x59269 ff.).
        var bank = _game.Finance(manager).Bank;
        var thirds = amount * FinanceRules.ThirdsPerMark;
        var fromSavings = Math.Min(thirds, bank.SavingsThirds);
        var fromCredit = Math.Max(0, Math.Min(thirds - fromSavings,
            FinanceRules.CreditLimit * FinanceRules.ThirdsPerMark - bank.CreditThirds));
        bank.SavingsThirds -= fromSavings;
        bank.CreditThirds += fromCredit;
        manager.AddMoneyThirds(fromSavings + fromCredit);
        return FinanceRules.ToMarks(fromSavings + fromCredit);
    }

    /// <summary>
    /// Geld zur Bank bringen: zuerst den Kredit tilgen, den Rest aufs Sparbuch. Nur vorhandenes Geld (kein Dispo).
    /// Liefert den tatsächlich eingezahlten Betrag.
    /// </summary>
    internal long DepositToBank(Manager manager, long amount)
    {
        amount = Math.Min(amount, Math.Max(0, manager.Money));
        if (amount <= 0)
            return 0;
        var bank = _game.Finance(manager).Bank;
        var thirds = amount * FinanceRules.ThirdsPerMark;
        var repay = Math.Min(thirds, bank.CreditThirds);
        bank.CreditThirds -= repay;
        bank.SavingsThirds += thirds - repay;
        manager.AddMoneyThirds(-thirds);
        return amount;
    }

    /// <summary>
    /// Höchstbetrag, der in einer Buchung von der Bank geholt werden kann.
    /// [ORIGINAL] em.exe Datei 0x5977C–0x598DC (Auswahl Bank, links): 6.000.000 Drittel-DM minus Schuld bei der Bank, mindestens
    /// das Sparbuch – also max(2 Mio. DM − Kredit, Sparbuch), nicht Sparbuch plus freier Kreditrahmen (G4).
    /// </summary>
    public long MaxWithdrawal(Manager manager)
    {
        var balance = _game.Finance(manager).Bank.BalanceThirds;
        return FinanceRules.ToMarks(Math.Max(0,
            Math.Max(FinanceRules.CreditLimit * FinanceRules.ThirdsPerMark - Math.Max(0, -balance), balance)));
    }

    /// <summary>
    /// Vorgabe des Betragsbalkens für „von der Bank holen“: das Sparbuch, ohne Sparbuch keine Vorgabe.
    /// [ORIGINAL] em.exe Datei 0x59872–0x598DC (Darlehensfeld gegenüber der Bank &gt; 0).
    /// </summary>
    public long? WithdrawalDefault(Manager manager) => _game.Finance(manager).Bank.Balance is > 0 and var savings ? savings : null;

    /// <summary>
    /// Höchstbetrag, der zur Bank gebracht werden kann: das eigene Konto, nur wenn es positiv ist.
    /// [ORIGINAL] em.exe Datei 0x598DF–0x5997B (Auswahl Bank, rechts).
    /// </summary>
    public static long MaxDeposit(Manager manager) => Math.Max(0, manager.Money);

    /// <summary>
    /// Vorgabe für „zur Bank bringen“: der Kredit, höchstens das Konto; ohne Kredit oder ohne Guthaben keine Vorgabe.
    /// [ORIGINAL] em.exe Datei 0x59994–0x59A12.
    /// </summary>
    public long? DepositDefault(Manager manager)
    {
        var credit = -_game.Finance(manager).Bank.Balance;
        return manager.Money > 0 && credit > 0 ? Math.Min(credit, manager.Money) : null;
    }

    /// <summary>Forderung von <paramref name="self"/> an <paramref name="other"/> minus Schuld bei ihm (Darlehensfeld im Original).</summary>
    public long ManagerLoanNet(int self, int other) => FinanceRules.ToMarks(ManagerLoanNetThirds(self, other));

    /// <summary><see cref="ManagerLoanNet"/> in Drittel-DM.</summary>
    public long ManagerLoanNetThirds(int self, int other) => LoanAmountThirds(self, other) - LoanAmountThirds(other, self);

    /// <summary>
    /// Höchstbetrag, den <paramref name="self"/> an <paramref name="other"/> zahlen kann (Tilgung und neue Forderung).
    /// [ORIGINAL] em.exe Datei 0x598DF–0x5997B, rechts: nur bei eigenem Konto &gt; 0, min(1 Mio. DM − was der andere mir
    /// schuldet, eigenes Konto); eine eigene Schuld beim anderen erhöht die Grenze nicht (Abzug nur, wenn das Darlehensfeld
    /// &gt; 0 ist, Datei 0x59924).
    /// </summary>
    public long MaxLendToManager(int self, int other)
    {
        var money = _game.Managers[self].Money;
        if (self == other || money <= 0)
            return 0;
        return Math.Max(0, Math.Min(FinanceRules.ManagerLoanLimit - Math.Max(0, ManagerLoanNet(self, other)), money));
    }

    /// <summary>
    /// Höchstbetrag, den <paramref name="self"/> von <paramref name="other"/> holen kann (Forderung einziehen und leihen).
    /// [ORIGINAL] em.exe Datei 0x5977C–0x598DC, links: nur wenn das Konto des anderen &gt; 0 ist, min(1 Mio. DM − was ich ihm
    /// schulde, sein Konto); mindestens die eigene Forderung an ihn (die auch bei leerem Konto des anderen eingezogen wird).
    /// </summary>
    public long MaxBorrowFromManager(int self, int other)
    {
        if (self == other)
            return 0;
        var money = _game.Managers[other].Money;
        var limit = money > 0 ? Math.Min(FinanceRules.ManagerLoanLimit - Math.Max(0, ManagerLoanNet(other, self)), money) : 0;
        return Math.Max(0, Math.Max(limit, ManagerLoanNet(self, other)));
    }

    /// <summary>
    /// Vorgabe für „von einem Mitmanager holen“: die eigene Forderung an ihn, sonst keine.
    /// [ORIGINAL] em.exe Datei 0x59872–0x598DC.
    /// </summary>
    public long? BorrowDefault(int self, int other) => ManagerLoanNet(self, other) is > 0 and var claim ? claim : null;

    /// <summary>
    /// Vorgabe für „an einen Mitmanager zahlen“: die eigene Schuld bei ihm, höchstens das eigene Konto; ohne Schuld oder
    /// ohne Guthaben keine. [ORIGINAL] em.exe Datei 0x59994–0x59A12.
    /// </summary>
    public long? LendDefault(int self, int other)
    {
        var debt = ManagerLoanNet(other, self);
        var money = _game.Managers[self].Money;
        return money > 0 && debt > 0 ? Math.Min(debt, money) : null;
    }

    /// <summary>Offener Betrag, den <paramref name="borrower"/> dem <paramref name="lender"/> schuldet.</summary>
    public long LoanAmount(int lender, int borrower) => FinanceRules.ToMarks(LoanAmountThirds(lender, borrower));

    /// <summary><see cref="LoanAmount"/> in Drittel-DM.</summary>
    public long LoanAmountThirds(int lender, int borrower) =>
        ManagerLoans.Where(l => l.Lender == lender && l.Borrower == borrower).Sum(l => l.AmountThirds);

    /// <summary>Forderungen eines Managers an andere Manager in Drittel-DM.</summary>
    public long ManagerReceivablesThirds(Manager manager)
    {
        var index = IndexOf(manager);
        return ManagerLoans.Where(l => l.Lender == index).Sum(l => l.AmountThirds);
    }

    /// <summary>Schulden eines Managers bei anderen Managern in Drittel-DM.</summary>
    public long ManagerDebtsThirds(Manager manager)
    {
        var index = IndexOf(manager);
        return ManagerLoans.Where(l => l.Borrower == index).Sum(l => l.AmountThirds);
    }

    /// <summary>Forderungen eines Managers an andere Manager.</summary>
    public long ManagerReceivables(Manager manager) => FinanceRules.ToMarks(ManagerReceivablesThirds(manager));

    /// <summary>Schulden eines Managers bei anderen Managern.</summary>
    public long ManagerDebts(Manager manager) => FinanceRules.ToMarks(ManagerDebtsThirds(manager));

    /// <summary>
    /// Geld an einen anderen Manager geben: zuerst eigene Schulden bei ihm tilgen, den Rest verleihen.
    /// Liefert den bewegten Betrag. [ORIGINAL] em.exe Datei 0x59184–0x59266 (rechts): Konto −= v, Konto des anderen += v,
    /// eigenes Darlehensfeld += v, seines −= v.
    /// </summary>
    internal long PayToManager(int from, int to, long amount)
    {
        amount = Math.Min(amount, MaxLendToManager(from, to));
        if (amount <= 0)
            return 0;
        ShiftLoan(from, to, amount);
        return amount;
    }

    /// <summary>
    /// Geld von einem Mitmanager holen: zuerst die eigene Forderung an ihn einziehen, den Rest leihen – im lokalen Spiel
    /// sofort und ohne seine Zustimmung (docs/archiv/analyse/re-geld.md). Liefert den bewegten Betrag.
    /// [ORIGINAL] em.exe Datei 0x59269–0x5932B (links): Konto += v, Konto des anderen −= v (darf negativ werden),
    /// eigenes Darlehensfeld −= v, seines += v; der Mitmanager wird nicht gefragt.
    /// </summary>
    internal long BorrowFromManager(int self, int other, long amount)
    {
        amount = Math.Min(amount, MaxBorrowFromManager(self, other));
        if (amount <= 0)
            return 0;
        ShiftLoan(other, self, amount);
        return amount;
    }

    /// <summary>
    /// <paramref name="payer"/> zahlt <paramref name="amount"/> an <paramref name="payee"/>: zuerst sinkt die Schuld des
    /// Zahlers beim Empfänger, der Rest wird Forderung des Zahlers. Neutrale Umbuchung (kein Finanzbuch).
    /// </summary>
    private void ShiftLoan(int payer, int payee, long amount)
    {
        // [ORIGINAL] Eingabe in DM, Konten und Darlehensfelder in Drittel-DM (Datei 0x59184–0x5932B).
        amount *= FinanceRules.ThirdsPerMark;
        _game.Managers[payer].AddMoneyThirds(-amount);
        _game.Managers[payee].AddMoneyThirds(amount);
        var debt = ManagerLoans.FirstOrDefault(l => l.Lender == payee && l.Borrower == payer);
        if (debt is not null)
        {
            var repaid = Math.Min(amount, debt.AmountThirds);
            debt.AmountThirds -= repaid;
            amount -= repaid;
            if (debt.AmountThirds == 0)
                ManagerLoans.Remove(debt);
        }
        if (amount <= 0)
            return;
        var claim = ManagerLoans.FirstOrDefault(l => l.Lender == payer && l.Borrower == payee);
        if (claim is null)
            ManagerLoans.Add(claim = new ManagerLoan { Lender = payer, Borrower = payee });
        claim.AmountThirds += amount;
    }

    /// <summary>Zinsen pro Monat zwischen zwei Managern aus Sicht von <paramref name="self"/> (positiv = Einnahme).</summary>
    public long ManagerLoanInterest(int self, int other) =>
        (long)Math.Round(LoanAmount(self, other) * FinanceRules.ManagerLoanRate)
        - (long)Math.Round(LoanAmount(other, self) * FinanceRules.ManagerLoanRate);

    /// <summary>Forderungen des Managers an andere Manager minus seine Schulden bei ihnen.</summary>
    public long ManagerLoanBalance(Manager manager)
    {
        return FinanceRules.ToMarks(ManagerReceivablesThirds(manager) - ManagerDebtsThirds(manager));
    }

    /// <summary>
    /// Verleiht Geld nach Annahme einer Kreditanfrage (<see cref="RequestLoan"/>; nur noch für den späteren Netzwerkmodus,
    /// Entscheidung E2). Wie <see cref="PayToManager"/>: eine Schuld des Verleihers beim anderen wird zuerst getilgt.
    /// </summary>
    internal long LendBetweenManagers(int lender, int borrower, long amount) => PayToManager(lender, borrower, amount);

    public int IndexOf(Manager manager)
    {
        for (var i = 0; i < _game.Managers.Count; i++)
            if (ReferenceEquals(_game.Managers[i], manager))
                return i;
        throw new ArgumentException("Manager gehört nicht zu diesem Spiel.", nameof(manager));
    }

    /// <summary>
    /// Zeilen 3/4 und 6/7 der Finanzübersicht wie im Original ([ORIGINAL] em.exe Datei 0x57F96, Schleife über die Sätze i = 0–4 in
    /// 0x57ECF + 0x90 ff.): Zeile 3 = Σ der Darlehen mit den <b>anderen</b> Managern (DGROUP 0x97F6 + 4 · i, vorzeichenbehaftet:
    /// negativ = ich schulde i; Satz des eigenen Managers und nicht vorhandener Manager entfallen), Zeile 4 = Σ ihrer Monatszinsen
    /// (Datei 0x57C64: Darlehen · 25 / 1000, je Satz abgeschnitten), Zeile 6 = Darlehen Bank (Satz 4 = DGROUP 0x9806, ein Saldo),
    /// Zeile 7 = dessen Monatszins (0x57C64, Satz 4: Saldo · 1 / 100, bei negativem Saldo · 4 / 100, abgeschnitten).
    /// [APPROX] Das Remake führt Sparbuch und Kredit getrennt; als Saldo gilt <see cref="BankAccount.Balance"/> (Sparbuch − Kredit).
    /// </summary>
    public FinanceOverviewValues FinanceOverviewLoans(Manager manager)
    {
        var me = IndexOf(manager);
        long sum = 0, interest = 0;
        for (var i = 0; i < _game.Managers.Count; i++)
        {
            if (i == me)
                continue;
            var loan = LoanAmountThirds(me, i) - LoanAmountThirds(i, me);
            sum += loan;
            interest += loan * 25 / 1000;
        }
        // [ORIGINAL] Felder und Zinsen in Drittel-DM, die Anzeige teilt je Zeile durch 3 (0x99F:0x02D8).
        var balance = _game.Finance(manager).Bank.BalanceThirds;
        return new FinanceOverviewValues(FinanceRules.ToMarks(sum), FinanceRules.ToMarks(interest), FinanceRules.ToMarks(balance),
            FinanceRules.ToMarks(balance * (balance < 0 ? 4 : 1) / 100));
    }
}

/// <summary>
/// Werte der Übersicht rechts im Bildschirm Finanzen, Zeilen „Untereinander“ und „Bank“ (A-Nummer).
/// <paramref name="ManagerLoans"/> / <paramref name="ManagerInterest"/> = Zeilen 3/4, <paramref name="BankLoan"/> /
/// <paramref name="BankInterest"/> = Zeilen 6/7.
/// </summary>
public readonly record struct FinanceOverviewValues(long ManagerLoans, long ManagerInterest, long BankLoan, long BankInterest);
