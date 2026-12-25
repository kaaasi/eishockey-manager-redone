namespace EishockeyManager.Core;

/// <summary>Ergebnis einer Vertragsverhandlung (Meldungen aus em.exe, Dialog 0x4A1DB).</summary>
public enum NegotiationResult
{
    /// <summary>Vertrag geändert; der Dialog schließt ohne Meldung.</summary>
    Accepted,

    /// <summary>„… ist nicht an Ihrem Angebot interessiert.“ (DGROUP 0x148D–0x1497, Datei 0x4ACFE).</summary>
    NotInterested,

    /// <summary>„… ist im Moment nicht verhandlungsbereit.“ – Sperre nach einer gescheiterten Verhandlung (0x4A704).</summary>
    NotWilling,

    /// <summary>„… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ (Kaderplatz +0x18 Bit 0x80, 0x4A6C7).</summary>
    Retiring,

    /// <summary>„… ist leider von … nur ausgeliehen.“ (Kaderplatz +0x0C, 0x4A692).</summary>
    Loaned,

    /// <summary>„SOOOO lange verpflichtet sich kein Eishockey-Spieler !“ – mehr als 4 Jahre (0x4AB93).</summary>
    TooLong,

    /// <summary>„So dumm ist … leider nicht...“ – kürzer als der laufende Vertrag (0x4AC75).</summary>
    TooShort,

    /// <summary>„Dieser Betrag ist nicht erlaubt (unfair) !“ – [APPROX] Gehalt unter 1 DM (Eingabe im Video).</summary>
    Unfair,
}

/// <summary>
/// Gehälter und Vertragsverhandlung. Verhandlung nach em.exe 0x4A1DB/0x49A3B (<see cref="ContractRules"/>,
/// <see cref="Negotiate"/>). Startgehalt der Manager-Kader und Gehalt nach einem Kauf = Wert(Gehalt) (<see cref="ValueSalary"/>), nach
/// einer Leihe Wert(Gehalt) · random(90, 115) / 100 (<see cref="LoanSalary"/>, A118), nach der Talentsuche Wert(Gehalt) · 80 / 100
/// (<c>FinanceTalent.cs</c>). [REMAKE] Nur Spieler der Computervereine tragen <see cref="Demand"/> (A120): Computervereine haben im
/// Original keine Kaderplätze und damit kein Gehalt (Poolsatz 0x21 Byte ohne +0x28); ihr Gehalt bucht nichts.
/// </summary>
public static class Contracts
{
    public const int MinYears = 1;

    /// <summary>Längste Laufzeit (<see cref="ContractRules.MaxYears"/>).</summary>
    public const int MaxYears = ContractRules.MaxYears;

    /// <summary>
    /// Laufzeit des neuen Kaderplatzes nach einem Kauf, mit der die Verhandlung beginnt. [ORIGINAL] Datei 0x477E0 übergibt 1 an
    /// 0x42CB1, das +0x0B setzt (0x42E75–0x42E78); FILE07: gekaufter DAFFNER +0x0B = 1 nach „Mach' ich!“ ohne Eingabe.
    /// </summary>
    public const int PurchaseYears = 1;

    /// <summary>Kleinster erlaubter Betrag. Im Video springt eine Eingabe von 0 DM auf 1 DM.</summary>
    public const int MinSalary = 1;

    /// <summary>[REMAKE] Prämie in Prozent des Gehalts, wenn eine Versicherung ohne bekannten Betrag gesetzt wird
    /// (<see cref="Player.Insured"/>, Aufrufer ohne Spielstand; früher auch Migration älterer Spielstände). Das Original kennt nur
    /// den Betrag +0x30.</summary>
    public const int LegacyInsurancePercent = 10;

    /// <summary>Vielfaches der Prämie bei einer Verletzung (Datei 0x7089: +0x30 · 4, Aufrufe 0x7542 Tagesablauf, 0x38D6A Spiel).</summary>
    public const int InjuryPayoutFactor = 4;

    /// <summary>Vielfaches der Prämie, wenn die Verletzung die Laufbahn beendet (+0x0D = 0xFF, Saisonende 0x2772B–0x277DE: · 60).</summary>
    public const int CareerEndPayoutFactor = 60;

    /// <summary>
    /// Gehalt eines Spielers eines Computervereins aus Stärke und Talent, auf 100 DM gerundet; Torhüter verdienen ein Viertel mehr.
    /// [REMAKE] Ohne Gegenstück im Original (A120): Computervereine haben dort keine Kaderplätze und kein Gehaltsfeld; das Remake braucht
    /// einen Wert für den Vertrag (Anzeige, Leihvertrag des Stammvereins), Geld bewegt er nicht. Kaderplätze der Manager bekommen stets
    /// Wert(Gehalt) (<see cref="ValueSalary"/>, <see cref="LoanSalary"/>, Talentsuche). Feldspieler der Stärke 35 liegen bei
    /// 900–1.300 DM, Torhüter bei 1.100–1.600 DM.
    /// </summary>
    public static int Demand(Player p)
    {
        double value = 25 * p.Strength + 50 * p.Talent;
        if (p.Role == Formats.PlayerRole.Goalkeeper)
            value *= 1.25;
        return Math.Max(100, (int)Math.Round(value / 100) * 100);
    }

    /// <summary>
    /// Gehalt bei Spielbeginn für Kaderplätze der Computervereine: die Forderung des Spielers. Kaderplätze der Manager bekommen
    /// danach <see cref="ValueSalary"/> (<see cref="TransferModule.ApplyStartSalaries"/>).
    /// </summary>
    public static int BaseSalary(Player p, RandomSource random) => Demand(p);

    /// <summary>
    /// Start- und Wechselgehalt eines Kaderplatzes des Managers in DM: Wert(Gehalt) (0x118:0x70 Art 1) im Verein des Managers.
    /// [ORIGINAL] Spielstart Datei 0x29EE4–0x29EF3, Kauf Datei 0x42F11–0x42F65 (Kaderplatz aus 0x108:0x5C = 0x42CB1, ohne Leihe),
    /// Listenwechsel Datei 0x497A1. Wert(Gehalt) ist ein Vielfaches von 300 Drittel-DM, also ganze 100 DM. Rein, ohne Zufall.
    /// [ORIGINAL] Tore und Spiele gehen als Zähler je Wettbewerb ein (DGROUP 0xD0BF, A135, spielberechnung.md §17) (wie bei allen Aufrufen von <see cref="PlayerValue"/>).
    /// </summary>
    public static int ValueSalary(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        return Math.Max(MinSalary, SalaryThirds(game, manager, p, null) / 3);
    }

    /// <summary>
    /// Startgehalt nach einem angenommenen Kauf in DM: Wert(Gehalt) des neuen Kaderplatzes im Verein des Käufers. [ORIGINAL] Datei
    /// 0x42F11–0x42F65 rechnet am frisch angelegten Platz (0x42CB1, Aufruf Datei 0x477E7), also mit dessen Tendenz und ohne Spiele
    /// beim Verein (<see cref="PlayerValue.NewSlotInputs"/>; A951). Ohne gezogenen Platz wie
    /// <see cref="ValueSalary(GameState, Manager, Player)"/>.
    /// </summary>
    public static int ValueSalary(GameState game, TransferPurchase purchase)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return Math.Max(MinSalary, SalaryThirds(game, purchase.Buyer, purchase.Player, purchase) / 3);
    }

    /// <summary>
    /// Wert(Gehalt) in Drittel-DM (0x118:0x70 Art 1) im Verein des Managers. Mit <paramref name="purchase"/> (gezogener neuer
    /// Kaderplatz) am neuen Platz statt am Markt-Platz: [ORIGINAL] Datei 0x4786A ruft den Dialog 0x4A1DB mit dem neuen Kaderplatz
    /// (A951), auch beim Kauf von einem Manager noch mit Strafen 0 (VR-01). Zieht keinen Zufall.
    /// </summary>
    private static int SalaryThirds(GameState game, Manager manager, Player p, TransferPurchase? purchase)
    {
        var club = game.Clubs[manager.ClubIndex];
        if (purchase?.NewSlot is not { } start)
            return game.Squads.SalaryValueOf(p, club, manager.Level);
        var inputs = PlayerValue.NewSlotInputs(p, start, club, manager.Level);
        return PlayerValue.Compute(inputs, PlayerValueKind.Salary, PlayerValue.NoDraw);
    }

    /// <summary>
    /// Gehalt eines geliehenen Spielers im Kader des Managers in DM (A118). [ORIGINAL] Die Leihe legt den Kaderplatz mit 0x42CB1 an
    /// (Aufruf Datei 0x477E7 mit Argument [bp−0xC] · 99, [bp−0xC] = Leihe wie bei der Leihgebühr Preis / 3, Datei 0x47564–0x4757F):
    /// +0x28 = Wert(Gehalt) (0x118:0x70 Art 1, Datei 0x42F11) · random(90, 115) / 100 (Datei 0x42F1F–0x42F4D, 32 Bit, abgeschnitten).
    /// Datei 0x4783A sichert +0x28, 0x47907 kopiert den Markt-Platz über den neuen Platz, Datei 0x47929–0x47933 schreibt das gesicherte
    /// Gehalt zurück. Zieht genau einen Wurf aus <paramref name="random"/>. [APPROX] Ganze DM (Drittel abgerundet, mindestens
    /// <see cref="MinSalary"/>); Eingänge von Wert(Gehalt) wie bei <see cref="ValueSalary"/>.
    /// </summary>
    internal static int LoanSalary(GameState game, Manager manager, Player p, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        var club = game.Clubs[manager.ClubIndex];
        long thirds = game.Squads.SalaryValueOf(p, club, manager.Level);
        thirds = thirds * TransferRules.Random16(random, LoanSalaryMinPercent, LoanSalaryMaxPercent) / 100;
        return (int)Math.Max(MinSalary, thirds / 3);
    }

    /// <summary>Grenzen des Zufallsfaktors beim Leihgehalt in Prozent. [ORIGINAL] Datei 0x42F2C/0x42F30: random(0x5A, 0x73).</summary>
    public const int LoanSalaryMinPercent = 90;

    /// <inheritdoc cref="LoanSalaryMinPercent"/>
    public const int LoanSalaryMaxPercent = 115;

    /// <summary>
    /// Startpreis eines Kaderplatzes des Managers in DM: Wert(Preis) (0x118:0x70 Art 0) im Verein des Managers / 3.
    /// [ORIGINAL] Spielstart Datei 0x29EB4 (Kaderplatz +0x2C). Ohne Angebot eines Vereins (+0x09 Bit 0x80) zieht Art 0 keinen
    /// Zufall (0x4A0F9); mit Angebot wirft die Berechnung (bei Spielbeginn gibt es keine Angebote).
    /// </summary>
    internal static long ValuePrice(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        var club = game.Clubs[manager.ClubIndex];
        var noDraw = new OriginalRandom();
        var value = game.Squads.PlayerValueOf(p, club, PlayerValueKind.Price, noDraw, manager.Level) / 3;
        if (noDraw.Capture() != new OriginalRandomState(1, 0))
            throw new InvalidOperationException("Der Startpreis nach 0x118:0x70 Art 0 zieht keinen Zufall.");
        return value;
    }

    /// <summary>Monatliche Versicherungsprämie eines Spielers (Kaderplatz +0x30, <see cref="Player.InsurancePremium"/>).</summary>
    public static int InsurancePremium(Player p) => p.InsurancePremium;

    /// <summary>
    /// Prämie, die das Verhandlungsfenster beim Einschalten einträgt. [ORIGINAL] Datei 0x4AA9C–0x4AABF: Wert(Gehalt) (0x9D36 Art 1)
    /// / 2, in Drittel-DM (ein Vielfaches von 3, es wird nichts abgerundet). [APPROX] Mindestens 1 DM, damit „versichert“ erhalten
    /// bleibt (das Original belegt den Fall Wert 0 nicht). Rein, ohne Zufall.
    /// </summary>
    public static int InsuranceOffer(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        return InsuranceOffer(SalaryThirds(game, manager, p, null));
    }

    /// <summary>
    /// Prämie im Verhandlungsfenster nach einem Kauf: Wert(Gehalt) des neuen Kaderplatzes / 2 ([ORIGINAL] Datei 0x4786A → 0x4A1DB
    /// mit dem neuen Platz, 0x4AA9C; A951). Nach dem Abschluss rechnet <see cref="ApplyInsurance"/> am angelegten Platz gleich.
    /// </summary>
    public static int InsuranceOffer(GameState game, TransferPurchase purchase)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return InsuranceOffer(SalaryThirds(game, purchase.Buyer, purchase.Player, purchase));
    }

    private static int InsuranceOffer(int valueThirds) => Math.Max(1, valueThirds / 2 / 3);

    /// <summary>
    /// Lässt sich die Versicherung im Verhandlungsfenster umschalten? [ORIGINAL] Datei 0x4AA74–0x4AA90: nicht nach einem Abschluss
    /// im Fenster (+0x2C Bit 31, <see cref="Player.InsuranceLocked"/>) und nicht bei einem verletzten Spieler (+0x09 &amp; 3 = 2).
    /// </summary>
    public static bool CanChangeInsurance(Player p) => !p.InsuranceLocked && p.InjuredGames == 0;

    /// <summary>
    /// Versicherung nach „Mach' ich!“ (nicht nach „Abbruch“: 0x4AB6E springt vorbei). <paramref name="insured"/> ist der Stand
    /// im Fenster; ohne <see cref="CanChangeInsurance"/> bleibt er wie beim Öffnen. [ORIGINAL] 0x4AB73–0x4AB8D: neu eingeschaltet →
    /// Bit 31 (<see cref="Player.InsuranceLocked"/>), auch wenn die Verhandlung scheitert; gescheitert → Prämie wie beim Öffnen
    /// (0x4AD54); angenommen → Prämie aus dem Fenster (eingeschaltet: <see cref="InsuranceOffer"/>, ausgeschaltet: 0).
    /// </summary>
    internal static void ApplyInsurance(GameState game, Manager manager, Player p, bool insured, bool accepted, bool lockOnFailure)
    {
        if (!CanChangeInsurance(p))
            insured = p.Insured;
        var added = insured && !p.Insured;
        if (added && (accepted || lockOnFailure))
            p.InsuranceLocked = true;
        if (!accepted)
            return;
        if (added)
            p.InsurancePremium = InsuranceOffer(game, manager, p);
        else if (!insured)
            p.InsurancePremium = 0;
    }

    /// <summary>
    /// Darf über Laufzeit oder Gehalt verhandelt werden? [ORIGINAL] Datei 0x4A692–0x4A770 (beim Anklicken der Felder
    /// „Vertragsdauer“ und „Gehalt / Monat“): ausgeliehen → <see cref="NegotiationResult.Loaned"/>; Ruhestand angekündigt →
    /// <see cref="NegotiationResult.Retiring"/>; Sperre +0x18 und Saisonende nicht erreicht →
    /// <see cref="NegotiationResult.NotWilling"/>. [APPROX] Die Absage <see cref="ContractNotice.Refused"/> des Remakes
    /// gilt wie eine Sperre bis zum Saisonwechsel. null = Verhandlung möglich.
    /// </summary>
    public static NegotiationResult? Availability(GameState game, Player p)
    {
        if (p.OnLoan)
            return NegotiationResult.Loaned;
        if (p.Notice == ContractNotice.Retiring)
            return NegotiationResult.Retiring;
        if (p.Notice == ContractNotice.Refused || p.NegotiationLock > 0 && !game.Transfers.AfterSeasonEnd)
            return NegotiationResult.NotWilling;
        return null;
    }

    /// <summary>
    /// Gehaltsforderung in DM, die nach Eingabe der Laufzeit im Feld „Gehalt / Monat“ steht (<see cref="ContractRules.DemandThirds"/>),
    /// oder null, wenn das Original das Feld nicht füllt (Level 5: DGROUP 0xED8 = 5 − Level = 0, Datei 0x4A9DB). Rein.
    /// </summary>
    public static int? DemandAfterYears(GameState game, Manager manager, Player p, int years) =>
        DemandAfterYears(game, manager, p, years, p.MonthlySalary);

    /// <summary>Wie oben mit ausdrücklichem bisherigem Gehalt.</summary>
    public static int? DemandAfterYears(GameState game, Manager manager, Player p, int years, int currentSalary) =>
        manager.Level >= 5 ? null : ComputedDemandThirds(game, manager, p, years, currentSalary * 3, null) / 3;

    /// <summary>
    /// Forderung nach einem Kauf: bisheriger Vertrag und Wert(Gehalt) des neuen Kaderplatzes (<see cref="TransferPurchase"/>;
    /// [ORIGINAL] Datei 0x4786A ruft 0x4A1DB mit dem neuen Platz, A951).
    /// </summary>
    public static int? DemandAfterYears(GameState game, TransferPurchase purchase, int years)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return purchase.Buyer.Level >= 5
            ? null
            : ComputedDemandThirds(game, purchase.Buyer, purchase.Player, years, purchase.Salary * 3, purchase) / 3;
    }

    /// <summary>
    /// Forderung in Drittel-DM unabhängig vom Level. [ORIGINAL] 0x4A81B–0x4A9A1 rechnet ohne Levelabfrage (einzige Abfrage von
    /// DGROUP 0xED8 in 0x4A9DB, nur für das Füllen des Feldes) und schreibt die Drittel ungeteilt ins Gehaltsfeld; die Anzeige
    /// teilt durch 3 (0x99F:0x02D8).
    /// </summary>
    private static int ComputedDemandThirds(GameState game, Manager manager, Player p, int years, int currentSalaryThirds,
        TransferPurchase? purchase)
    {
        var club = game.Clubs[manager.ClubIndex];
        var value = SalaryThirds(game, manager, p, purchase);
        // [ORIGINAL] Alter aus Kaderplatz 3 des Managers (0x4A93F). A125: Players ist die Platzfolge des Originals (Start
        // Torhüter/Abwehr/Sturm, Kauf nach Spielerart einsortiert Datei 0x42D55 (Stürmer hinten FILE07), Verkauf rückt
        // auf FILE26 Datei 0x425B6, Saisonwechsel unverändert FILE22/FILE23: Platz 3 = DOLL p23 in beiden).
        var age = club.Players.Count > 3 ? club.Players[3].Age : p.Age;
        return ContractRules.DemandThirds(value, game.Transfers.ContractTurnFactor, game.Transfers.ContractSeasonRemaining, years,
            game.Transfers.AfterSeasonEnd, age, currentSalaryThirds);
    }

    /// <summary>
    /// „Mach' ich!“ im Verhandlungsdialog. [ORIGINAL] Datei 0x4AB66–0x4AD7A: mehr als 4 Jahre → <see cref="NegotiationResult.TooLong"/>;
    /// steht die vom Dialog gefüllte Forderung im Gehaltsfeld (<paramref name="demandFilled"/>, nur nach Eingabe der Laufzeit
    /// und ohne spätere Gehaltseingabe) → angenommen; ebenso ohne Eingaben bzw. bei gleicher Laufzeit und mindestens gleichem
    /// Gehalt; kürzere Laufzeit → <see cref="NegotiationResult.TooShort"/>; sonst entscheidet 0x49A3B
    /// (<see cref="ContractRules.Accepts"/>), abgelehnt → <see cref="NegotiationResult.NotInterested"/>. Scheitert die
    /// Verhandlung, ist der Spieler random(10, 18) Tage gesperrt (0x4AD3E). [ORIGINAL]: Würfe der
    /// Annahme (Datei 0x49A3B–0x49D35) und der Sperre (Datei 0x4AD3E) aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/>
    /// (vorher ContractRandom).
    /// </summary>
    /// <param name="years">eingegebene Laufzeit, 0 = nicht eingegeben.</param>
    /// <param name="salary">Gehalt im Feld in DM, 0 = nicht eingegeben.</param>
    internal static NegotiationResult Negotiate(GameState game, Manager manager, Player p, int years, int salary, bool insured,
        bool demandFilled)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(p);
        if (salary < 0 || years < 0)
            return NegotiationResult.Unfair;
        // Eingaben setzen im Original das Anklicken der Felder voraus, das Leihe, Ruhestand und Sperre schon abweist.
        if ((years != 0 || salary != 0) && Availability(game, p) is { } refusal)
            return refusal;
        var (result, newYears, newSalaryThirds) = NegotiateTerms(game, manager, p, CurrentYears(p), p.MonthlySalaryThirds, years,
            salary, demandFilled);
        // Prämie vor dem neuen Gehalt: das Original rechnet sie beim Umschalten im Fenster (0x4AA9C), vor „Mach' ich!“.
        ApplyInsurance(game, manager, p, insured, result == NegotiationResult.Accepted, lockOnFailure: true);
        if (result == NegotiationResult.Accepted)
        {
            p.ContractYears = newYears;
            p.MonthlySalaryThirds = newSalaryThirds;
        }
        else
            p.NegotiationLock = ContractRules.LockDays(game.OriginalRandom);
        return result;
    }

    /// <summary>
    /// Verhandlung ohne Prüfung der Verfügbarkeit gegen einen gegebenen Vertrag (<paramref name="current"/> Jahre,
    /// <paramref name="currentSalaryThirds"/> Drittel-DM); ändert den Spieler nicht. Liefert den neuen Vertrag (Gehalt in Drittel-DM),
    /// wenn er steht. Gemeinsamer Kern von <see cref="Negotiate"/> und dem Kauf (<see cref="TransferMarket.Sign"/>, Datei 0x4786A
    /// ruft denselben Dialog). [ORIGINAL] Das Gehaltsfeld des Dialogs hält Drittel-DM: eine Eingabe steht dort als DM · 3, die
    /// gefüllte Forderung ungeteilt (0x4A9DB); „Mach' ich!“ vergleicht und übernimmt das Feld in Drittel (0x4AB66–0x4AD7A).
    /// </summary>
    /// <param name="salary">eingegebenes Gehalt in DM, 0 = nicht eingegeben.</param>
    internal static (NegotiationResult Result, int Years, int SalaryThirds) NegotiateTerms(GameState game, Manager manager,
        Player p, int current, int currentSalaryThirds, int years, int salary, bool demandFilled,
        TransferPurchase? purchase = null)
    {
        if (salary < 0 || years < 0)
            return (NegotiationResult.Unfair, 0, 0);
        // Gefüllt und unverändert hält das Feld die Forderung ungeteilt; angezeigt (und übergeben) ist sie / 3.
        var demandThirds = demandFilled && years != 0
            ? ComputedDemandThirds(game, manager, p, years, currentSalaryThirds, purchase)
            : (int?)null;
        var fieldThirds = demandThirds is { } d && d / FinanceRules.ThirdsPerMark == salary
            ? d
            : checked(salary * FinanceRules.ThirdsPerMark);
        // [ORIGINAL] 0x4A9A1: Nach dem Saisonende schreibt der Dialog Forderung und Laufzeit
        // auf jedem Level sofort in den Kaderplatz; „Mach' ich!“ vergleicht danach mit diesen Werten (0x4ABD1–0x4AC75).
        // [ORIGINAL] 0x4AD3E→0x4AD54: Bei Ablehnung und Abbruch stellt das Original die beim Öffnen gesicherten Werte zurück
        // (0x4A239–0x4A25F) – das Remake ändert den Spieler dann gar nicht.
        if (game.Transfers.AfterSeasonEnd && years != 0)
            (current, currentSalaryThirds) =
                (years, ComputedDemandThirds(game, manager, p, years, currentSalaryThirds, purchase));
        var result = Decide(game, manager, p, current, currentSalaryThirds, years, fieldThirds, demandFilled, purchase);
        return (result, years == 0 ? current : years, fieldThirds == 0 ? currentSalaryThirds : fieldThirds);
    }

    /// <summary>
    /// Laufzeit, mit der der Dialog rechnet: die bisherige, bei einem Verlängerungsangebot des Spielers die angebotene.
    /// [ORIGINAL] Kaderplatz +0x18 &gt; 99 (Angebot, Tagesablauf) → beim Öffnen +0x0B = +0x18 − 100 (Datei 0x4A3AF); „Mach'
    /// ich!“ ohne Eingaben nimmt das Angebot damit zum bisherigen Gehalt an.
    /// </summary>
    /// <remarks>[ORIGINAL] Ein offenes Angebot verfällt mit random(0, 5) = 0 je Lauf (Datei 0x0767A–0x076E3, Transfer.Squads.cs); das Angebot gilt nur, solange
    /// der Spieler im letzten Vertragsjahr ist. Am Saisonende (Laufzeit 0, Angebot 1 Jahr) ist es das Angebot +0x18 = 101 des
    /// Originals (Datei 0x27D15, <see cref="TransferModule.IsRenewalPending"/>).</remarks>
    public static int CurrentYears(Player p) =>
        p.Notice == ContractNotice.Offered && p.ContractYears <= 1 ? p.NoticeYears : p.ContractYears;

    private static NegotiationResult Decide(GameState game, Manager manager, Player p, int current, int currentSalaryThirds,
        int years, int salaryThirds, bool demandFilled, TransferPurchase? purchase)
    {
        if (years > ContractRules.MaxYears)
            return NegotiationResult.TooLong;
        var accept = demandFilled
                     || years == 0 && (salaryThirds == 0 || current == 0)
                     || years == current && salaryThirds >= currentSalaryThirds;
        var y = years == 0 ? current : years;
        var s = salaryThirds == 0 ? currentSalaryThirds : salaryThirds;
        if (y < current)
            return NegotiationResult.TooShort;
        if (accept)
            return NegotiationResult.Accepted;
        var value = SalaryThirds(game, manager, p, purchase);
        return ContractRules.Accepts(current, currentSalaryThirds, y, s, value, game.Transfers.ContractSeasonRemaining,
            game.Transfers.AfterSeasonEnd, p.Age, game.OriginalRandom)
            ? NegotiationResult.Accepted
            : NegotiationResult.NotInterested;
    }

    /// <summary>Meldung zum Ergebnis einer Verhandlung mit diesem Spieler (Zeilen wie im Original, 0x120:0x4D).</summary>
    public static string[] Message(NegotiationResult result, Player p) => result switch
    {
        NegotiationResult.NotWilling => [p.Name, "ist im Moment", "nicht verhandlungs-", "bereit."],
        NegotiationResult.Retiring => [p.Name, "wird sich mit", "Ablauf des Vertrages", "zur Ruhe setzen."],
        NegotiationResult.Loaned => [p.Name, "ist leider von", p.Loan?.Origin.Name ?? "", "nur ausgeliehen."],
        NegotiationResult.NotInterested => [p.Name, "ist nicht an", "Ihrem Angebot", "interessiert."],
        NegotiationResult.TooShort => ["So dumm", "ist", p.Name, "leider nicht..."],
        NegotiationResult.TooLong => ["SOOOO lange", "verpflichtet", "sich kein", "Eishockey-Spieler !"],
        NegotiationResult.Accepted => [],
        _ => ["Dieser Betrag ist", "nicht erlaubt (unfair) !"],
    };
}
