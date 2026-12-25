namespace EishockeyManager.Core;

/// <summary>
/// Angenommener Kauf vor der Vertragsverhandlung (Datei 0x4781B–0x4786A). Der neue Kaderplatz trägt schon das Gebot als Preis
/// (+0x2C); Laufzeit und Gehalt, mit denen der Dialog beginnt, stehen in <see cref="Years"/> und <see cref="Salary"/>.
/// </summary>
/// <remarks>
/// [ORIGINAL] Laufzeit und Gehalt des neuen Kaderplatzes aus 0x42CB1 (Aufruf Datei 0x477E7): <see cref="Contracts.PurchaseYears"/>
/// (Gehalt am neuen Platz, A951)
/// und Wert(Gehalt) im Verein des Käufers (<see cref="Contracts.ValueSalary"/>, 0x42F11). [APPROX] Der Zustand lebt nur im
/// Dialog (kein Spielstandsfeld); <see cref="TransferMarket.Sign"/> prüft vor dem Abschluss erneut.
/// </remarks>
public sealed record TransferPurchase(TransferListing Listing, Manager Buyer, long Offer, int Years, int Salary)
{
    /// <summary>
    /// Zufallswerte des neuen Kaderplatzes, gezogen beim Annehmen vor der Verhandlung ([ORIGINAL] Datei 0x477E7 → 0x42CB1 vor 0x4786A).
    /// Null: beim Abschluss ziehen.
    /// </summary>
    public SlotStart? NewSlot { get; init; }

    public Player Player => Listing.Player;
}

public sealed partial class TransferMarket
{
    /// <summary>
    /// „Mach' ich!“ im Verhandlungsfenster nach einem angenommenen Kauf. Steht der Vertrag, zahlt der Käufer, der Spieler
    /// wechselt mit dem verhandelten Vertrag und das Ergebnis ist <see cref="NegotiationResult.Accepted"/>; sonst findet der
    /// Transfer nicht statt (Meldung des Dialogs, dann „Der Transfer findet nicht statt.“). [ORIGINAL] Datei 0x4786A ruft den
    /// Dialog 0x4A1DB mit dem neuen Kaderplatz; die Sperre nach einer gescheiterten Verhandlung zieht das Original
    /// (random(10, 18), 0x4AD3E), sie verfällt mit dem freigegebenen Platz (0x47A51) – das Remake zieht sie ebenso und
    /// verwirft sie. Die Verfügbarkeit (Leihe, Ruhestand, Sperre) prüft der Dialog am neuen Kaderplatz nicht: [ORIGINAL] der
    /// Platz ist frisch angelegt (0x108:0x5C, Datei 0x42CB1).
    /// </summary>
    internal NegotiationResult Sign(GameState game, TransferPurchase purchase, int years, int salary, bool insured,
        bool demandFilled) => Sign(game, purchase, years, salary, insured, demandFilled, out _);

    /// <summary>
    /// Wie <see cref="Sign(GameState, TransferPurchase, int, int, bool, bool)"/>; nach einem Kauf vom Computermarkt liefert
    /// <paramref name="subsidy"/> den gewürfelten Sponsorzuschuss (Datei 0x47A34, nach dem Abzug des Preises).
    /// </summary>
    internal NegotiationResult Sign(GameState game, TransferPurchase purchase, int years, int salary, bool insured,
        bool demandFilled, out SponsorSubsidyOffer? subsidy)
    {
        subsidy = null;
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        var manager = purchase.Buyer;
        var listing = purchase.Listing;
        if (!game.Managers.Contains(manager) || !_listings.Contains(listing) || !IsCurrentListing(game, listing)
            || purchase.Offer > manager.Money || IsSquadFull(game, manager, listing.From))
            return NegotiationResult.Unfair;
        // [ORIGINAL] Datei 0x4786A: der Dialog 0x4A1DB rechnet am neuen Kaderplatz (Wert 0x4A0A7; A951).
        var (result, newYears, newSalaryThirds) = Contracts.NegotiateTerms(game, manager, listing.Player, purchase.Years,
            checked(purchase.Salary * FinanceRules.ThirdsPerMark), years, salary, demandFilled, purchase);
        if (result != NegotiationResult.Accepted)
        {
            _ = ContractRules.LockDays(game.OriginalRandom); // Wurf Datei 0x4AD3E aus dem gemeinsamen Strom
            return result;
        }
        subsidy = Complete(game, listing, manager, purchase.Offer, loan: false, purchase.NewSlot);
        var p = listing.Player;
        p.ContractYears = newYears;
        Contracts.ApplyInsurance(game, manager, p, insured, accepted: true, lockOnFailure: false);
        p.MonthlySalaryThirds = newSalaryThirds;
        return result;
    }

    /// <summary>„Abbruch“ im Verhandlungsfenster nach einem Kauf: nichts ändert sich (Ergebnis 0, ohne Sperre, Datei 0x47874).</summary>
    public static IReadOnlyList<string> NotTakingPlace => Message(TransferResult.Impossible);
}

/// <summary>Werte der Kontoleiste im Transfermarkt (Kontostand, Schulden, Anlagen, Saldo) in DM.</summary>
public readonly record struct TransferAccountBar(long Money, long Debts, long Assets)
{
    /// <summary>Saldo = Kontostand + Anlagen − Schulden (Feld k = 3).</summary>
    public long Balance => Money + Assets - Debts;
}

public sealed partial class TransferModule
{
    /// <summary>
    /// Kontoleiste der Transferliste. [ORIGINAL] Datei 0x463CC (Aufrufer nur 0x465F1, <c>docs/archiv/analyse/re-geld.md</c>):
    /// Kontostand; Schulden = 0x57768 (Modus 0) Σ der eigenen negativen Darlehen bei Managern und Bank
    /// (<see cref="StatisticsModule.TotalDebts"/>); Anlagen = Σ Stückzahl · Kurs (<see cref="FinanceModule.DepotValue"/>) + Σ der positiven Salden gegenüber
    /// jedem anderen Manager und der Bank (Forderungen samt Sparbuch); Saldo = Konto + Anlagen − Schulden.
    /// [ORIGINAL] Anlagen Datei 0x46464–0x46500: Σ Stückzahl · Kurs, dazu für jeden Satz i = 0–4 außer dem eigenen −Feld(i, ich),
    /// wenn negativ – das gespiegelte Darlehensfeld, also der positive Saldo je Partner wie bei <see cref="StatisticsModule.TotalDebts"/>
    /// (A196).
    /// </summary>
    public TransferAccountBar TransferAccount(Manager manager)
    {
        var index = _game.Finances.IndexOf(manager);
        long claims = 0;
        for (var partner = 0; partner < _game.Managers.Count; partner++)
            if (partner != index)
                claims += Math.Max(0, _game.Finances.LoanAmountThirds(index, partner) - _game.Finances.LoanAmountThirds(partner, index));
        claims += Math.Max(0, _game.Finance(manager).Bank.BalanceThirds);
        return new TransferAccountBar(manager.Money, _game.Statistics.TotalDebts(manager), _game.Finances.DepotValue(manager) + FinanceRules.ToMarks(claims));
    }
}
