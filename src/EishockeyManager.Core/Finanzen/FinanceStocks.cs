namespace EishockeyManager.Core;

/// <summary>
/// Eine der vier Aktien der Börse (kb\152: Herrenhäuser, Play Time, Software 2000, KRON Soft).
/// [ORIGINAL] Datensatz in em.exe: Kursverlauf und Kurs DGROUP <c>0xD0F4 + 0x48·Aktie</c> (36 Wörter in Drittel-DM,
/// das letzte ist der aktuelle Kurs <c>0xD13A</c>), Basiswert <c>0x1FD + 4·Aktie</c>, Restdauer der Tendenz
/// <c>0xA891 + Aktie</c>, Tendenz <c>0xA895 + Aktie</c> (<c>docs/finanzen-rekonstruktion.md</c>, Abschnitt Börse).
/// </summary>
public sealed class Stock
{
    /// <summary>[ORIGINAL] Länge des Kursverlaufs: 36 Tage (DGROUP 0xD0F4, 0x48 Byte je Aktie), letzter Wert = Kurs.</summary>
    public const int HistoryLength = 36;

    public required string Name { get; init; }

    /// <summary>Aktueller Kurs in DM (im Original Drittel-DM, immer ein Vielfaches von 3).</summary>
    public int Price { get; internal set; }

    /// <summary>
    /// [ORIGINAL] Basiswert (DGROUP 0x1FD, 32 Bit) in Hundertstel-DM: Zielkurs = Basiswert / 100. Wächst täglich um
    /// 3/10.000 und springt bei seltenen Kursereignissen.
    /// </summary>
    public long Base { get; internal set; }

    /// <summary>[ORIGINAL] Tendenz (DGROUP 0xA895): 0 = fallend (−1 DM je Tag), 2 = steigend (+1 DM); zu Programmstart 0.</summary>
    public int Direction { get; internal set; }

    /// <summary>[ORIGINAL] Restliche Tage der Tendenz (DGROUP 0xA891); bei 0 wird eine neue ausgewürfelt.</summary>
    public int Countdown { get; internal set; }

    /// <summary>Kursverlauf in DM, ältester Wert zuerst (höchstens <see cref="HistoryLength"/> Einträge, letzter = Kurs).</summary>
    public IReadOnlyList<int> History => WritableHistory;

    /// <summary>Schreibzugriff des Kerns auf <see cref="History"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(History))]
    internal List<int> WritableHistory { get; } = [];

    internal void Record()
    {
        WritableHistory.Add(Price);
        if (History.Count > HistoryLength)
            WritableHistory.RemoveAt(0);
    }
}

/// <summary>Aktienbesitz eines Managers an einer Aktie.</summary>
public sealed class StockHolding
{
    public int Count { get; internal set; }

    /// <summary>
    /// Summe der Kaufpreise des aktuellen Bestands in Drittel-DM. [ORIGINAL] DGROUP 0xD214 + 32 · Manager + 8 · Aktie, +0, 32 Bit.
    /// </summary>
    public long PurchaseCostThirds { get; internal set; }

    /// <summary>Summe der Kaufpreise in DM („Kauf:“, <see cref="PurchaseCostThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public long PurchaseCost
    {
        get => FinanceRules.ToMarks(PurchaseCostThirds);
        internal set => PurchaseCostThirds = value * FinanceRules.ThirdsPerMark;
    }
}

/// <summary>Börse mit vier Aktien.</summary>
public sealed class StockMarket
{
    /// <summary>
    /// [ORIGINAL] Namen wie in em.exe (DGROUP 0x1DC5 ff.) und Basiswerte zu Programmstart (DGROUP 0x1FD:
    /// 10.000 / 11.000 / 13.500 / 17.000, also Zielkurse 100 / 110 / 135 / 170 DM).
    /// </summary>
    internal static readonly (string Name, long Base)[] Defaults =
    [
        ("Herrenhäuser", 10_000),
        ("Play Time", 11_000),
        ("Software 2000", 13_500),
        ("KRON Soft", 17_000),
    ];

    /// <summary>[ORIGINAL] Börsentage vor Spielbeginn (Spielstart 0x43AD5: 90 Aufrufe der Tagesrechnung).</summary>
    public const int StartDays = 90;

    /// <summary>[ORIGINAL] Kurs, ab dem die Aktie geteilt wird (Tagesrechnung 0x57BBE: über 2.000 DM → 1.000 DM).</summary>
    public const int SplitAbove = 2_000;

    public required IReadOnlyList<Stock> Stocks { get; init; }

    /// <summary>
    /// [ORIGINAL] Spielstart (em.exe 0x43AA4–0x43AE0): Kurs = Basiswert / 50 Drittel-DM (66 / 73 / 90 / 113 DM), dann
    /// 90 Börsentage. Danach ist der ganze Verlauf (36 Tage) gefüllt; die Startkurse sind ausgewürfelt (FILE01:
    /// 84 / 119 / 135 / 147 DM, folge01: 98 / 96 / 134 / 126 DM).
    /// </summary>
    internal static StockMarket Create(RandomSource random)
    {
        var market = new StockMarket
        {
            Stocks = Defaults.Select(d => new Stock { Name = d.Name, Base = d.Base, Price = (int)(d.Base / 50 / 3) }).ToList(),
        };
        for (var day = 0; day < StartDays; day++)
            market.Advance(random);
        return market;
    }

    /// <summary>
    /// [ORIGINAL] Tagesrechnung der Börse (em.exe Overlay 0x138, Einsprung 0x2F, Datei 0x5784A–0x57C63), Reihenfolge der
    /// Zufallszahlen wie im Original. <paramref name="split"/> erhält den Index jeder Aktie, die geteilt wurde (der
    /// Aufrufer verdoppelt die Stückzahlen der Manager).
    /// </summary>
    internal void Advance(RandomSource random, Action<int>? split = null)
    {
        int Between(int min, int max) => SquadSetup.Between(random, Math.Min(min, max), Math.Max(min, max));
        int Sign() => Between(0, 1) * 2 - 1;

        // Basiswert wächst um 3/10.000 je Tag (0x57854–0x57897).
        foreach (var stock in Stocks)
            stock.Base += stock.Base * 3 / 10_000;

        for (var i = 0; i < Stocks.Count; i++)
        {
            var stock = Stocks[i];
            long v = stock.Price;
            var target = stock.Base / 100;
            v += stock.Direction - 1;
            if (v < 10)
                v = 10;

            // Tendenz: 0 (fallend) oder 2 (steigend) für random(2, 8) bzw. random(2, 9) Tage (0x57926–0x5799B).
            if (stock.Countdown != 0)
                stock.Countdown--;
            if (stock.Countdown == 0)
            {
                do
                    stock.Direction = Between(0, 2);
                while (stock.Direction == 1);
                stock.Countdown = Between(2, 8 + (stock.Direction > 0 ? 1 : 0));
            }

            // Großes Kursereignis mit Wahrscheinlichkeit 1/(401 − 50·i): ±(v/5 … v/2), zur Hälfte mit neuem
            // Basiswert v·100 ± 15 (0x5799F–0x57A5C).
            if (Between(0, 400 - 50 * i) == 0)
            {
                var amount = Between((int)(v / 5), (int)(v / 2));
                v += amount * Sign();
                if (Between(0, 1) == 0)
                    stock.Base = v * 100 + 15 * Sign();
            }

            // Kleines Ereignis mit Wahrscheinlichkeit 1/(23 − 2·i): ±(2 … 10) DM, zu einem Viertel auch der Basiswert
            // um ±(2 … 10) Hundertstel (0x57A60–0x57AEE).
            if (Between(0, 22 - 2 * i) == 0)
            {
                v += Between(2, 10) * Sign();
                if (Between(0, 3) == 0)
                    stock.Base += Between(2, 10) * Sign();
            }

            // Rauschen: zur Hälfte −1, 0 oder +1 DM (0x57AF2–0x57B17).
            if (Between(0, 1) != 0)
                v += Between(0, 2) - 1;

            // Rückzug zum Zielkurs: über dem Ziel (sonst zu 50 %) bremst eine steigende Tendenz, unter dem Ziel eine
            // fallende (0x57B1A–0x57B8D). Vergleiche vorzeichenlos wie im Original.
            if (((uint)v > (uint)target || Between(0, 1) != 0) && stock.Direction == 2)
                v--;
            if (((uint)v < (uint)target || Between(0, 1) != 0) && stock.Direction == 0)
                v++;

            // Aktienteilung: über 2.000 DM fällt der Kurs auf 1.000 DM, die Stückzahlen verdoppeln sich (0x57BBE–0x57C2E).
            if (v > SplitAbove)
            {
                v = SplitAbove / 2;
                split?.Invoke(i);
            }

            // Gespeichert wird v·3 als 16-Bit-Wort (0x57C30–0x57C50); der nächste Tag liest es vorzeichenlos.
            stock.Price = (ushort)(v * 3) / 3;
            stock.Record();
        }
    }
}

public sealed partial class FinanceModule
{
    /// <summary>
    /// Ein Börsentag (Tagesabschluss 0x3ED4A): Kurse weiterrechnen; bei einer Aktienteilung verdoppelt das Original die
    /// Stückzahlen aller Manager (0x57BD7–0x57C2E, Kaufpreise bleiben).
    /// </summary>
    internal void AdvanceStocks() =>
        Stocks.Advance(_game.OriginalRandom, i =>
        {
            foreach (var manager in _game.Managers)
                _game.Finance(manager).Holdings[i].Count *= 2;
        });

    /// <summary>
    /// Höchstwert „kaufen“: [ORIGINAL] em.exe Datei 0x596F2–0x5972E: Konto / Kurs, 0 bei Konto ≤ 0 (Datei 0x59737).
    /// [ABWEICHUNG] Kurs 0: Das Original teilt auch dann (Laufzeit-Division Datei 0x0227C, `div bx` Datei 0x0231A); INT 0
    /// endet im Handler Datei 0x01F74 mit „Divide error“ (DGROUP 0x2F) und Programmende (Rückgabe 3, Datei 0x02088). Ein
    /// Absturz ist kein nachbildbares Verhalten; das Remake liefert 0, also kein Kauf an diesem Tag.
    /// </summary>
    public long MaxStockPurchase(Manager manager, int stockIndex)
    {
        var price = Stocks.Stocks[stockIndex].Price;
        return price == 0 ? 0 : Math.Max(0, manager.Money) / price;
    }

    /// <summary>
    /// Kauft Aktien. [ORIGINAL] em.exe Datei 0x596C2 ff. (Höchstwert links = Konto / Kurs, 0 bei Konto ≤ 0) und
    /// Buchung Datei 0x5915F–0x5952D: w = Stückzahl · Kurs, Kosten w + 1,5 % Gebühr; Konto −= Kosten, Kaufpreis += Kosten.
    /// Der Höchstwert rechnet die Gebühr nicht ein, das Konto kann dadurch knapp ins Minus gehen.
    /// Liefert die Zahl der gekauften Stücke.
    /// </summary>
    internal int BuyStock(Manager manager, int stockIndex, int count)
    {
        var stock = Stocks.Stocks[stockIndex];
        count = (int)Math.Min(count, MaxStockPurchase(manager, stockIndex));
        if (count <= 0)
            return 0;
        var value = (long)count * stock.Price * FinanceRules.ThirdsPerMark;
        var cost = value + FinanceRules.StockFeeThirds(value);
        var holding = _game.Finance(manager).Holdings[stockIndex];
        holding.Count += count;
        holding.PurchaseCostThirds += cost;
        manager.AddMoneyThirds(-cost);
        return count;
    }

    /// <summary>
    /// Verkauft Aktien. [ORIGINAL] em.exe Datei 0x5915F–0x5952D: Konto += w − 1,5 % Gebühr; der Kaufpreis des Rests ist
    /// Kaufpreis · ⌊(Zahl − v) · 100 / Zahl⌋ / 100 (ganze Prozent). Erlös minus abgegangener Kaufpreis geht ins
    /// Finanzbuch „Aktien“ (Remake-Kategorie).
    /// </summary>
    internal int SellStock(Manager manager, int stockIndex, int count)
    {
        var stock = Stocks.Stocks[stockIndex];
        var holding = _game.Finance(manager).Holdings[stockIndex];
        count = Math.Min(count, holding.Count);
        if (count <= 0)
            return 0;
        // [ORIGINAL] Beträge in Drittel-DM (Kurs · 3, Gebühr und Kaufpreis-Anteil auf Drittel abgeschnitten).
        var value = (long)count * stock.Price * FinanceRules.ThirdsPerMark;
        var revenue = value - FinanceRules.StockFeeThirds(value);
        var rest = holding.PurchaseCostThirds * ((holding.Count - count) * 100L / holding.Count) / 100;
        var cost = holding.PurchaseCostThirds - rest;
        holding.Count -= count;
        holding.PurchaseCostThirds = rest;
        manager.AddMoneyThirds(cost); // neutrale Rückgabe des abgegangenen Kaufpreises; Gewinn/Verlust bucht BookThirds
        _game.BookThirds(manager, FinanceCategory.Aktien, revenue - cost);
        return count;
    }

    /// <summary>Summe der Kaufpreise aller Aktien eines Managers.</summary>
    public long DepotPurchaseCost(Manager manager) => FinanceRules.ToMarks(_game.Finance(manager).Holdings.Sum(h => h.PurchaseCostThirds));

    /// <summary>Aktueller Wert aller Aktien eines Managers.</summary>
    public long DepotValue(Manager manager) =>
        _game.Finance(manager).Holdings.Select((h, i) => (long)h.Count * Stocks.Stocks[i].Price).Sum();

    // [REMAKE] Vergleichsschalter „Börsentag je Manager wie im Original“ für den Verlaufsvergleich mit dem Original
    // (Szenario verlauf-tag, Tests). Das Original ruft den Börsentag 0x5784A im Tagesabschluss 0x3ED01 jedes Managers
    // (nach den Baufirmen, Datei 0x3ED4A), mit zwei Managern also zweimal je Kalendertag. Das Spiel rechnet ihn bewusst nur im
    // Tagesabschluss des letzten Managers (DayClose, docs/finanzen-rekonstruktion.md); dadurch läuft der
    // rand-Strom mit mehreren Managern ab dem ersten Tagesabschluss auseinander, und ein Verlauf mit zwei Managern lässt sich nach
    // dem ersten Tag nicht mehr Zug für Zug vergleichen. Der Schalter gilt nur innerhalb von StockDayPerManager
    // für den laufenden Ablauf (AsyncLocal{T}, parallel laufende Tests sehen sich nicht), ist kein Spielstandsfeld
    // und hat keine Einstellung im Spiel.

    private static readonly AsyncLocal<bool> s_stockDayPerManager = new();

    /// <summary>
    /// Rechnet bis zum Ende des Bereichs den Börsentag im Tagesabschluss jedes Managers wie im Original
    /// (<c>using var _ = FinanceModule.StockDayPerManager();</c>). Verschachtelt: der äußere Bereich bleibt danach wirksam.
    /// </summary>
    public static StockDayScope StockDayPerManager()
    {
        var previous = s_stockDayPerManager.Value;
        s_stockDayPerManager.Value = true;
        return new StockDayScope(previous);
    }

    /// <summary>Gilt der Vergleichsschalter im laufenden Ablauf?</summary>
    public static bool IsStockDayPerManager => s_stockDayPerManager.Value;

    /// <summary>Börsentag im Tagesabschluss des Managers <paramref name="index"/>?</summary>
    internal bool StockDayInDayClose(int index) => index == _game.Managers.Count - 1 || s_stockDayPerManager.Value;

    /// <summary>
    /// Ende des Bereichs aus <see cref="StockDayPerManager"/>. Ein bedingter Bereich nimmt <c>StockDayScope?</c> mit <c>null</c>, nicht
    /// <c>default</c>: dessen <see cref="Dispose"/> schaltet einen äußeren Bereich aus.
    /// </summary>
    public readonly struct StockDayScope : IDisposable
    {
        private readonly bool _previous;

        internal StockDayScope(bool previous) => _previous = previous;

        /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
        public void Dispose() => s_stockDayPerManager.Value = _previous;
    }

    /// <summary>
    /// Börse. Die eigene Quelle <c>FinanceRandom</c> ist entfernt – Werbeangebote, Bewertung,
    /// Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/>. [ORIGINAL] Das
    /// neue Spiel rechnet die 90 Börsentage des Spielstarts nach dem ersten Listenwechsel (Datei 0x43AD5–0x43AE0 nach 0x43A9F;
    /// <see cref="CreateStartStocks"/>); der Import eines Originalspielstands übernimmt die Kurse aus der Datei, Laden aus dem
    /// Spielstand. [REMAKE] Die Abfrage legt nichts an (reine Lesesicht, <c>docs/analyse/p8-session.md</c> F4 A) und wirft, wenn
    /// keiner dieser Wege die Börse gesetzt hat.
    /// </summary>
    public StockMarket Stocks =>
        _stocks ?? throw new InvalidOperationException("Die Börse ist nicht angelegt (Spielstart, Import oder Laden).");

    private StockMarket? _stocks;

    internal void SetStocks(StockMarket stocks) => _stocks = stocks;

    /// <summary>Ist die Börse angelegt? Laden lehnt einen Stand ohne Börse als beschädigt ab.</summary>
    internal bool HasStocks => _stocks is not null;

    /// <summary>Spielstart: Kurse = Basiswert / 50, dann 90 Börsentage aus dem Strom ([ORIGINAL] Datei 0x43AA4–0x43AE0).</summary>
    internal void CreateStartStocks() => _stocks = StockMarket.Create(_game.OriginalRandom);

    /// <summary>
    /// Finanzen am Ende des Spielstarts: Börse, dann die Werbebewertung des letzten Managers <paramref name="last"/>
    /// (<paramref name="beforeRating"/>: Stromstand für Tests).
    /// [ORIGINAL] Datei 0x54CC2–0x54CEB: Der Tageslauf 0x54C9F eines neuen Spiels bewertet zuerst den Verein des letzten Managers mit
    /// 0x3F833 und schreibt das Ergebnis nach 0x97CE – in jedem Spielmodus, vor dem Sprung zur WM. DGROUP 0xA70E steht noch auf dem letzten
    /// Platz: Der Listenwechsel davor setzt es auf 0xA70D (Datei 0x49812), das die Managerschleife zuletzt geschrieben hat (Datei 0x29B69).
    /// </summary>
    internal void FinishGameStart(Manager? last, Action? beforeRating)
    {
        CreateStartStocks(); // Datei 0x43AA4–0x43AE0: Startkurse, 90 Börsentage 0x5784A
        beforeRating?.Invoke();
        if (last is not null)
            UpdateSponsorRating(last);
    }

    /// <summary>Letzter abgerechneter Tag (−1 = noch keiner).</summary>
    public int FinanceDay { get; internal set; } = -1;
}
