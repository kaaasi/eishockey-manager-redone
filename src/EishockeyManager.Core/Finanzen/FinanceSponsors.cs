namespace EishockeyManager.Core;

/// <summary>
/// Werbeflächen im Bildschirm Werbung (kb\151). [ORIGINAL] Das Original führt elf Flächen je Manager (Verträge DGROUP
/// 0xC15B + 0x6E · Manager, 10 Byte je Fläche): 0–6 Banden, 7 Trikot, 8 Fernsehen, 9 und 10 die beiden Tafeln auf
/// dem Eis; Angebote je Art k (0xC313 + 0x1F4 · Manager + 0x64 · k): 0 Bande, 1 Trikot, 2 Fernsehen, 3 und 4 Eis
/// (Lesen der Art 4: <see cref="Sponsoring.OfferFrom"/>).
/// </summary>
public enum AdSlotKind
{
    /// <summary>Sieben Bandenfelder oben.</summary>
    Bande,

    /// <summary>Erste Tafel auf dem Eis (Fläche 9): nur mit Überdachung HALLE (0x2B56A).</summary>
    Eisflaeche,

    /// <summary>Trikotwerbung (Spieler links).</summary>
    Trikot,

    /// <summary>Fernsehvertrag (Fernseher links unten), fünf Sender.</summary>
    Fernsehen,

    /// <summary>Zweite Tafel auf dem Eis (Fläche 10): nur mit Kühlanlage 'MEGAFROST' (0x2B579).</summary>
    Eisflaeche2,
}

/// <summary>Werbefläche: Art und – bei Banden – Feld 0–6.</summary>
public readonly record struct AdSlot(AdSlotKind Kind, int Index = 0)
{
    public override string ToString() => Kind == AdSlotKind.Bande ? $"Bande {Index + 1}" : Kind.ToString();
}

/// <summary>Werbepartner: zehn Firmen (Bande, Eis, Trikot) und fünf Fernsehsender. Texte aus em.exe.</summary>
public sealed record Sponsor(string Name, bool IsTelevision, string InfoTitle, IReadOnlyList<string> Info)
{
    public static readonly IReadOnlyList<Sponsor> Companies =
    [
        new("JWE Service GmbH", false, "J.W.E. Service GmbH",
            ["Telekommunikation vom Fachbetrieb.", "Telefone, Anrufbeantworter, Telefax", "Beratung - Verkauf - Installation", "Telefon/Fax: 0511/602094"]),
        // [ORIGINAL] Aufteilung Titel/Zeilen bei CCH und KRON wie bei JWE und Herrenhäuser: Zeigertabelle DGROUP 0x10A1, je Firma 5 Zeiger, Zeile 0 = Titel (Datei 0x2BD79).
        new("CCH", false, "Computer Center Holstein",
            ["Ihr Lieferant fuer PCs und PC Zubehoer", "Max-Planck-Str. 9", "2420 Eutin", "Tel.: 04521-74300"]),
        new("Korona Soft", false, "", ["Der Computerspiele Blitzversand", "Tel.: 05241-1828"]),
        new("PC Games", false, "",
            ["Jeden Monat neu! Spieletests, Insiderberichte und alles", "rund um MS-DOS kompatible Rachnersysteme!", "Jeden Monat neu mit randvoller Coverdisk an Ihrem Kiosk!"]),
        new("Amiga Games", false, "",
            ["Jeden Monat neu! Spieletests, Insiderberichte und alles", "rund um den Amiga! Jeden Monat neu mit randvoller", "Coverdisk an Ihrem Kiosk!"]),
        new("Rushware", false, "", ["Deutschlands Top Computer- und Videospiel Vertrieb", "Rushware - Online with the trend"]),
        new("Herrenhäuser", false, "Herrenhäuser Brauerei Hannover",
            ["Gegr. 1868. Bedeutendste Privatbrauerei Norddeutschlands.", "Seit vielen Generationen in Privatbesitz.", "Produkte: Pils und Diplomat.", "Das Pils, das noch 90 Tage reift."]),
        new("Play Time", false, "", ["Monatlich erscheinende Fachzeitschrift für alle", "Computer- und Videospielsysteme"]),
        new("Software 2000", false, "", ["Publisher für anspruchsvolle Software", "Hotline : 04521-800444", "Mailbox : 04521-800447"]),
        new("KRON Soft", false, "KrOn Software",
            ["Gegr. 1988. Bescheidendstes Programmierteam Deutschlands.", "Besteht aus: Werner Krahe und Jens Onnen.", "Würden uns freuen, wenn Sie dieses", "Spielchen ORIGINAL (legal) erworben haben..."]),
    ];

    internal static readonly IReadOnlyList<Sponsor> Stations =
    [
        new("ARB", true, "", []),
        new("4 SAT", true, "", []),
        new("SET 1", true, "", []),
        new("LTR minus", true, "", []),
        new("premium", true, "", []),
    ];

    /// <summary>Mögliche Partner einer Werbefläche (Fernsehen: Sender, sonst Firmen).</summary>
    public static IReadOnlyList<Sponsor> For(AdSlotKind kind) => kind == AdSlotKind.Fernsehen ? Stations : Companies;
}

/// <summary>
/// Angebot eines Partners für eine Art von Werbefläche. <paramref name="OptionMonths"/> = Verlängerungsoption
/// (0 = keine): nach Ablauf bittet der Partner an den Verhandlungstisch. <paramref name="Rating"/> = Bewertung des
/// Vereins beim Angebot ([ORIGINAL] Feld +8 = W / 10, 0x3FDA4); sie entscheidet später über die Verlängerung.
/// </summary>
public sealed record SponsorOffer(AdSlotKind Kind, int Sponsor, int Months, int Boards, long MonthlyAmount, int OptionMonths = 0, int Rating = 0)
{
    /// <summary>Monatsbetrag in Drittel-DM ([ORIGINAL] Angebotsfeld +0, 32 Bit, 0x3FB47); der Konstruktor nimmt ganze DM.</summary>
    public long MonthlyAmountThirds { get; init; } = MonthlyAmount * FinanceRules.ThirdsPerMark;

    /// <summary>Monatsbetrag in DM wie die Anzeige des Originals (<see cref="MonthlyAmountThirds"/> / 3).</summary>
    public long MonthlyAmount
    {
        get => FinanceRules.ToMarks(MonthlyAmountThirds);
        init => MonthlyAmountThirds = value * FinanceRules.ThirdsPerMark;
    }
}

/// <summary>Laufender Werbevertrag.</summary>
public sealed class SponsorContract
{
    public required AdSlotKind Kind { get; init; }
    public required int Sponsor { get; init; }

    /// <summary>Belegte Bandenfelder (nur bei <see cref="AdSlotKind.Bande"/>).</summary>
    public required IReadOnlyList<int> Boards
    {
        get => _boards;
        init => _boards = value as int[] ?? [.. value];
    }

    [StateName(nameof(Boards))]
    private int[] _boards = [];

    /// <summary>Felder nach dem Sortieren der Banden (<see cref="Sponsoring.SortBoards"/>).</summary>
    internal void MoveTo(int[] boards) => _boards = boards;

    /// <summary>
    /// Monatsbetrag – bei Banden je Feld. [ORIGINAL] F06/A888 (Datei 0x2BAD4–0x2BB80, docs/archiv/analyse/re-abweichungen.md F06): Jede
    /// Bande ist ein eigener Satz mit dem Betrag des Angebots; ein Vertrag über n Banden bringt n · Betrag. Einheit Drittel-DM
    /// (Vertragsfeld +0, 32 Bit).
    /// </summary>
    public long MonthlyAmountThirds { get; init; }

    /// <summary>Monatsbetrag in DM wie die Anzeige des Originals (<see cref="MonthlyAmountThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public long MonthlyAmount
    {
        get => FinanceRules.ToMarks(MonthlyAmountThirds);
        init => MonthlyAmountThirds = value * FinanceRules.ThirdsPerMark;
    }

    /// <summary>Monatseinnahme des Vertrags in Drittel-DM: Betrag · Zahl der Felder (Banden), sonst Betrag. [ORIGINAL] 0x3E657 (Datei 0x3E70C–0x3E734).</summary>
    public long MonthlyIncomeThirds => MonthlyAmountThirds * (Kind == AdSlotKind.Bande ? Boards.Count : 1);

    /// <summary>Monatseinnahme des Vertrags in DM.</summary>
    public long MonthlyIncome => FinanceRules.ToMarks(MonthlyIncomeThirds);

    public int MonthsLeft { get; internal set; }

    /// <summary>Verlängerungsoption in Monaten (0 = keine). [ORIGINAL] Vertragsfeld +6 (0x3FD52); nach der Verhandlung 0.</summary>
    public int OptionMonths { get; internal set; }

    /// <summary>Bewertung des Vereins beim Angebot ([ORIGINAL] Vertragsfeld +8), Maßstab der Verlängerung (0x2B773).</summary>
    public int SignedRating { get; init; }

    /// <summary>
    /// „Kündbar.“ ([ORIGINAL] Bit 0x80 des Vertragsfeldes +6): Beim Aufstieg setzt em.exe 0x2713F es in allen elf Verträgen. Solche
    /// Verträge zählen im Werbebildschirm als freie Fläche bzw. freie Bande (0x2BAF3, 0x2BECD) und werden beim Annehmen eines
    /// Angebots überschrieben (0x2BB3E); sie zahlen bis dahin weiter.
    /// </summary>
    public bool Cancellable { get; internal set; }

    public Sponsor Partner => Core.Sponsor.For(Kind)[Sponsor];

    public bool Covers(AdSlot slot) => slot.Kind == Kind && (Kind != AdSlotKind.Bande || Boards.Contains(slot.Index));
}

/// <summary>Werbung eines Managers: Verträge und aktuelle Angebote.</summary>
public sealed partial class Sponsoring
{
    public const int BoardCount = 7;

    public IReadOnlyList<SponsorContract> Contracts => WritableContracts;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Contracts"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Contracts))]
    internal List<SponsorContract> WritableContracts { get; } = [];

    /// <summary>Angebote je Art der Werbefläche, Schlüssel = Partnerindex.</summary>
    internal Dictionary<AdSlotKind, Dictionary<int, SponsorOffer>> Offers { get; } = [];

    /// <summary>[ORIGINAL] 0x3E657: Summe +0 aller elf Felder (Datei 0x3E70C–0x3E734), bei Banden also Betrag je Feld (F06/A888).</summary>
    public long MonthlyIncome => FinanceRules.ToMarks(MonthlyIncomeThirds);

    /// <summary>Summe der Monatseinnahmen aller Verträge in Drittel-DM.</summary>
    public long MonthlyIncomeThirds => Contracts.Sum(c => c.MonthlyIncomeThirds);

    public SponsorContract? ContractAt(AdSlot slot) => Contracts.FirstOrDefault(c => c.Covers(slot));

    /// <summary>Fläche ohne Vertrag oder mit „kündbarem“ Vertrag ([ORIGINAL] 0x2BAF3/0x2BECD, <see cref="SponsorContract.Cancellable"/>).</summary>
    public bool IsFree(AdSlot slot) => ContractAt(slot) is not { Cancellable: false };

    /// <summary>
    /// Angebot eines Partners für eine Fläche dieser Art. [ABWEICHUNG] Die zweite Eistafel liest ihre eigene Reihe 4. Der Werbebildschirm des Originals
    /// setzt für beide Eistafeln [bp−0x2F] = 2 (Datei 0x2B3FD, 0x2BA49) und liest für beide die Reihe 3 (0x2B711, 0x2B96A, 0x2BE6F); die Reihe 4
    /// füllt der Wurf 0x3FB47 mit eigenen Zügen, gelesen wird sie dort nie – ein Fehler des Originals.
    /// </summary>
    public SponsorOffer? OfferFrom(AdSlotKind kind, int sponsor) =>
        Offers.TryGetValue(kind, out var byKind) && byKind.TryGetValue(sponsor, out var offer) ? offer : null;

    public IEnumerable<int> FreeBoards() =>
        Enumerable.Range(0, BoardCount).Where(b => IsFree(new AdSlot(AdSlotKind.Bande, b)));

    /// <summary>
    /// Sortiert die sieben Bandenfelder aufsteigend nach Betrag, freie Felder (Betrag 0) nach links. [ORIGINAL] Datei 0x2BB84–0x2BC91, nur nach
    /// „Annehmen“ einer Bande: Feld i gegen jedes Feld j &gt; i, getauscht wird der ganze Satz bei Betrag i &gt; Betrag j, wiederholt bis zu einem
    /// Durchgang ohne Tausch. Die Folge bei gleichem Betrag hängt an diesem Verfahren (nicht stabil), deshalb ist es genau so nachgebaut.
    /// Beleg im Spielstand: FILE76, der erste Vertrag (34.468) steht hinter dem zweiten (2 × 30.129).
    /// </summary>
    internal void SortBoards()
    {
        var fields = Enumerable.Range(0, BoardCount).Select(b => ContractAt(new AdSlot(AdSlotKind.Bande, b))).ToArray();
        bool swapped;
        do
        {
            swapped = false;
            for (var i = 0; i < BoardCount; i++)
                for (var j = i + 1; j < BoardCount; j++)
                    if ((fields[i]?.MonthlyAmountThirds ?? 0) > (fields[j]?.MonthlyAmountThirds ?? 0))
                    {
                        (fields[i], fields[j]) = (fields[j], fields[i]);
                        swapped = true;
                    }
        }
        while (swapped);
        foreach (var contract in WritableContracts.Where(c => c.Kind == AdSlotKind.Bande))
            contract.MoveTo([.. Enumerable.Range(0, BoardCount).Where(b => ReferenceEquals(fields[b], contract))]);
    }
}

/// <summary>
/// Werbeangebote nach dem Original. [ORIGINAL] em.exe 0x3FB47 (Einsprung 0x100:0x5C): je Art und
/// Partner ein Angebot aus der Bewertung des Vereins (<see cref="SponsorRating"/>), am Spielstart, am Monatsersten
/// und zur Monatsmitte. Belege: docs/finanzen-rekonstruktion.md.
/// </summary>
public static class SponsorRules
{
    /// <summary>
    /// Faktor je Art (DGROUP 0x4F05 = 8, 20, 32, 15, 15, /10): Bande 8, Trikot 20, Fernsehen 32, beide Eistafeln 15.
    /// </summary>
    public static int KindFactor(AdSlotKind kind) => kind switch
    {
        AdSlotKind.Bande => 8,
        AdSlotKind.Trikot => 20,
        AdSlotKind.Fernsehen => 32,
        _ => 15,
    };

    /// <summary>
    /// Arten in der Reihenfolge des Originals (Art 0–4 der Angebotstabelle DGROUP 0xC313 + 100 · Art; Faktoren DGROUP 0x4F05):
    /// Bande, Trikot, Fernsehen, erste und zweite Eistafel. [ORIGINAL] 0x3FB47 rechnet die Arten in dieser Folge (Schleife Datei
    /// 0x3FDCF–0x3FDD5; Mitschnitt FILE52 Tag 2, Nr 28352: Fernsehen vor den Eistafeln).
    /// </summary>
    internal static readonly AdSlotKind[] OriginalKindOrder =
        [AdSlotKind.Bande, AdSlotKind.Trikot, AdSlotKind.Fernsehen, AdSlotKind.Eisflaeche, AdSlotKind.Eisflaeche2];

    /// <summary>Partnerversatz im Betrag: Art 2 (Fernsehen) zählt den Partner um 3 höher (0x3FC81).</summary>
    public static int PartnerOffset(AdSlotKind kind) => kind == AdSlotKind.Fernsehen ? 3 : 0;

    /// <summary>Konjunktur-Faktor (DGROUP 0x2C0 = 110): Beträge × (110 − 20) / 100.</summary>
    public const int Economy = 110;

    /// <summary>
    /// Monatsbetrag eines Angebots in Drittel-DM (0x3FC1A ff.): random(W·m, 13·(W·m/10)) × Faktor/10
    /// × (65 + 8·(p + 3·[Fernsehen])) × 6 / 100 × (110 − 20) / 100 mit W = 10 × Bewertung und m = random(20, 22).
    /// </summary>
    internal static long OfferAmountThirds(int rating, AdSlotKind kind, int partner, int m, RandomSource random)
    {
        var wm = 10L * rating * m;
        long amount = SquadSetup.Between(random, (int)wm, (int)(13 * (wm / 10)));
        amount = amount * KindFactor(kind) / 10;
        var p = partner + PartnerOffset(kind);
        amount = amount * (65 + 8 * p) * 6 / 100;
        return amount * (Economy - 20) / 100;
    }

    /// <summary>Laufzeit 12 oder 24 Monate (0x3FD3C), Option mit 1/8: 12 × random(1, 3 − Laufzeit/12) Monate (0x3FD52).</summary>
    internal static (int Months, int OptionMonths) Duration(RandomSource random)
    {
        var years = SquadSetup.Between(random, 1, 2);
        var option = SquadSetup.Between(random, 0, 7) == 0 ? 12 * SquadSetup.Between(random, 1, 3 - years) : 0;
        return (12 * years, option);
    }

    /// <summary>Bandenfelder: random(2, 3) mit Wahrscheinlichkeit 1/(m − 14), sonst 1 (0x3FD07).</summary>
    internal static int Boards(int m, RandomSource random) =>
        SquadSetup.Between(random, 0, m - 15) == 0 ? SquadSetup.Between(random, 2, 3) : 1;

    /// <summary>
    /// Tage der Angebotserneuerung. [ORIGINAL] 0x3EE6B–0x3EEA2: Tag = Monatslänge (DGROUP 0x393) oder
    /// Tag = ⌊Monatslänge / 2⌋, also Monatsletzter und Monatsmitte.
    /// </summary>
    public static bool IsOfferDay(DateOnly date)
    {
        var days = DateTime.DaysInMonth(date.Year, date.Month);
        return date.Day == days || date.Day == days / 2;
    }

    /// <summary>
    /// Verlängerung eines Vertrags mit Option. [ORIGINAL] 0x2B773–0x2B7C3, beim Klick im Werbebildschirm:
    /// Frage nur bei random(90, 120) · Bewertung_alt / 100 &lt; Bewertung_neu, sonst Absage.
    /// </summary>
    internal static bool RenewalOffered(int signedRating, int currentRating, RandomSource random) =>
        (long)SquadSetup.Between(random, 90, 120) * signedRating / 100 < currentRating;
}

/// <summary>Ergebnis eines Klicks auf einen abgelaufenen Vertrag mit Option.</summary>
public enum RenewalOutcome
{
    /// <summary>Kein Vertrag, der auf Verhandlung wartet.</summary>
    None,

    /// <summary>„Möchten Sie den Vertrag mit … verlängern ?“ – Antwort mit <see cref="FinanceModule.AnswerRenewal"/>.</summary>
    Question,

    /// <summary>„Die Firma … wird den Vertrag nicht verlängern.“ – Vertrag gelöscht.</summary>
    Declined,
}

public sealed partial class ManagerFinance
{
    public Sponsoring Sponsoring { get; } = new();

    /// <summary>
    /// Gespeicherte Werbebewertung ([ORIGINAL] Manager-Feld 0x97CE): beim Spielstart (0x2A03B) und nach jedem
    /// Tagesabschluss (0x5569F) neu berechnet; die Angebote rechnen mit diesem Wert (0x3FB5A). −1 = noch nicht berechnet
    /// (Spielstände vor Schema 7).
    /// </summary>
    public int SponsorRating { get; internal set; } = -1;
}

public sealed partial class FinanceModule
{
    /// <summary>Werbung eines Managers; Angebote entstehen beim Spielstart und Monatswechsel.</summary>
    public Sponsoring Ads(Manager manager) => _game.Finance(manager).Sponsoring;

    /// <summary>
    /// Angebote beim Spielstart ([ORIGINAL] 0x2A03B–0x2A061): Bewertung berechnen und speichern, dann Angebote; ohne
    /// Würfeln nur bei einem Spiel über eine Saison (Spielende 1994, 0x2A051), sonst wie eine Erneuerung.
    /// </summary>
    internal void RenewOffers(Manager manager)
    {
        UpdateSponsorRating(manager);
        RefreshSponsorOffers(manager, noDice: _game.Setup.Duration == GameDuration.EineSaison);
    }

    /// <summary>Werbebewertung neu berechnen und speichern ([ORIGINAL] 0x100:0x57 schreibt 0x97CE).</summary>
    internal int UpdateSponsorRating(Manager manager) =>
        _game.Finance(manager).SponsorRating = SponsorRating.Compute(_game, manager);

    /// <summary>
    /// Angebote erneuern ([ORIGINAL] 0x3FB47) mit der gespeicherten Bewertung (W = 10 · 0x97CE). Ohne
    /// <paramref name="noDice"/> wird Partner p nur mit Wahrscheinlichkeit 1/(⌊2p/3⌋ + 1) neu bedient (sonst bleibt sein
    /// Angebot); danach fällt das Angebot aus, wenn random(0, 5 − W/200) ≠ 0 und random(0, 4) ≤ p. Fernsehen hat nur
    /// fünf Sender (Partner ≥ 5 gelöscht, 0x3FBDA). [ORIGINAL] Auch Partner mit laufendem Vertrag dieser Art werden
    /// bedient: 0x3FB47–0x3FDD8 liest nur die Angebotstabelle (DGROUP 0xC313 + 500 · Manager + 100 · Art + 10 · Partner),
    /// keinen Vertrag (A039).
    /// </summary>
    internal void RefreshSponsorOffers(Manager manager, bool noDice)
    {
        var finance = _game.Finance(manager);
        var sponsoring = finance.Sponsoring;
        if (finance.SponsorRating < 0)
            UpdateSponsorRating(manager);
        var rating = finance.SponsorRating;
        var w = 10 * rating;
        foreach (var kind in SponsorRules.OriginalKindOrder)
        {
            var offers = sponsoring.Offers.TryGetValue(kind, out var existing) ? existing : sponsoring.Offers[kind] = [];
            var partners = Sponsor.For(kind);
            // [ORIGINAL] Datei 0x3FB71–0x3FDC3: zehn Partnerplätze je Art, auch beim Fernsehen; dort fallen die Plätze ab 5 erst
            // nach dem Wurf random(0, 2p/3) weg (Datei 0x3FBDA–0x3FBE5; Mitschnitt FILE52 Tag 7, Nr 27049 random(0, 3) an 0x3FBBF).
            // Ohne Würfel (Datei 0x3FBCD) springt das Original an der Löschung vorbei und rechnet auch diese Plätze ganz.
            for (var p = 0; p < Sponsor.Companies.Count; p++)
            {
                if (!noDice)
                {
                    if (SquadSetup.Between(_game.OriginalRandom, 0, 2 * p / 3) != 0)
                        continue;
                    if (p >= partners.Count)
                    {
                        offers.Remove(p);
                        sponsoring.ClearOfferAmount(kind, p); // Datei 0x3FBDA → 0x3FDB5: nur der Betrag
                        continue;
                    }
                    if (SquadSetup.Between(_game.OriginalRandom, 0, 5 - w / 200) != 0 && SquadSetup.Between(_game.OriginalRandom, 0, 4) <= p)
                    {
                        sponsoring.RetireOffer(offers, p); // Rest bleibt (ManagerResidue.cs)
                        continue;
                    }
                }
                var m = SquadSetup.Between(_game.OriginalRandom, 20, 22);
                var amount = SponsorRules.OfferAmountThirds(rating, kind, p, m, _game.OriginalRandom);
                // [ORIGINAL] Datei 0x3FD07–0x3FD37: der Bandenwurf fällt für jede Art (Mitschnitt FILE52 Tag 7, Nr 26979 random(0, 7)
                // an 0x3FD11 vor random(1, 2) an 0x3FD44), das Ergebnis steht bei jeder Art in Feld +4 (Verlauf FILE52 TAG07:
                // Angebot 10 und 40 mit 2). Gelesen wird es nur bei der Bande (Annahme, Anzeige, Prämie).
                var boards = SponsorRules.Boards(m, _game.OriginalRandom);
                var (months, option) = SponsorRules.Duration(_game.OriginalRandom);
                // [ORIGINAL] Bei Bewertung 0 schreibt 0x3FB47 Betrag 0 (Datei 0x3FC73) samt Banden, Laufzeit und
                // Option; Werbebildschirm (Datei 0x2B96A–0x2B972) und Import zählen Betrag 0 als kein Angebot
                // (a1146_angebot_betrag0.py). Die Würfe oben bleiben, das Angebot entfällt.
                // [APPROX] Ohne Würfel legt das Original auch für die Fernsehplätze 5–9 ein Angebot ab (kein Sender, nie angezeigt);
                // das Remake zieht dieselben Würfe und verwirft es.
                if (amount == 0 || p >= partners.Count)
                {
                    offers.Remove(p);
                    sponsoring.KeepOfferBytes(new SponsorOffer(kind, p, months, boards, 0, option, rating));
                    continue;
                }
                offers[p] = new SponsorOffer(kind, p, months, boards, 0, option, rating) { MonthlyAmountThirds = amount };
            }
            // Nach Partner geordnet neu aufbauen: Die Reihenfolge eines Dictionary hängt sonst von früheren
            // Entnahmen ab (wiederverwendete Plätze) und wäre nach Sichern und Laden eine andere.
            sponsoring.Offers[kind] = offers.OrderBy(o => o.Key).ToDictionary();
        }
    }

    /// <summary>
    /// Tagesabschluss der Werbung eines Managers ([ORIGINAL] 0x3EE6B): am Monatsletzten und zur Monatsmitte neue Angebote;
    /// je Manager verschränkt (<see cref="GameState.DayClose"/>; Sommerpause A526, Hauptweg und WM-Schleife).
    /// </summary>
    internal void DailySponsorOffers(DateOnly date, Manager manager)
    {
        if (!SponsorRules.IsOfferDay(date))
            return;
        RefreshSponsorOffers(manager, noDice: false);
        RollTalentSearchPrice(manager); // [ORIGINAL] Datei 0x3EEAB, direkt nach 0x3FB47(0)
    }

    /// <summary>
    /// Werbefläche nutzbar? [ORIGINAL] 0x2B56A–0x2B587: Eistafel 1 nur mit Überdachung HALLE (Stufe 2), Eistafel 2 nur
    /// mit Kühlanlage 'MEGAFROST' (Stufe 2); sonst bleibt die Fläche im Werbebildschirm gesperrt.
    /// </summary>
    public bool IsAdSlotAvailable(Manager manager, AdSlot slot)
    {
        var stadium = _game.Finance(manager).Stadium;
        return slot.Kind switch
        {
            AdSlotKind.Eisflaeche => stadium.Level(StadiumFeature.Ueberdachung) == 2,
            AdSlotKind.Eisflaeche2 => stadium.Level(StadiumFeature.Kuehlanlage) == 2,
            _ => true,
        };
    }

    /// <summary>
    /// Nimmt ein Angebot für eine Werbefläche an. Liefert den Vertrag oder null, wenn die Fläche belegt oder gesperrt ist bzw.
    /// nicht genug Bandenfelder frei sind.
    /// [ORIGINAL] F06/A888 (docs/archiv/analyse/re-abweichungen.md F06): Bei Banden prüft das Original nur die Zahl der freien oder kündbaren
    /// Felder 0 … 6 (Knopf „annehmen“ Datei 0x2BF86–0x2BFD2, Zählung 0x2BEAF–0x2BEFD), nicht das angeklickte Feld (Klick Datei
    /// 0x2BA9D–0x2BAD1), und kopiert das Angebot je Bande in das erste freie oder kündbare Feld ab Feld 0 (Datei 0x2BAD9, Suche
    /// 0x2BADE–0x2BB6D) – ohne Rücksicht auf das angeklickte Feld. Danach sortiert es die Felder (<see cref="Sponsoring.SortBoards"/>).
    /// </summary>
    internal SponsorContract? AcceptOffer(Manager manager, AdSlot slot, int sponsor)
    {
        var sponsoring = Ads(manager);
        var offer = sponsoring.OfferFrom(slot.Kind, sponsor);
        if (offer is null || !IsAdSlotAvailable(manager, slot) || slot.Kind != AdSlotKind.Bande && !sponsoring.IsFree(slot))
            return null;

        int[] boards = [];
        if (slot.Kind == AdSlotKind.Bande)
        {
            boards = sponsoring.FreeBoards().Take(offer.Boards).ToArray();
            if (boards.Length < offer.Boards)
                return null;
        }

        // [ORIGINAL] 0x2BB3E: Das Angebot überschreibt die Flächen eines kündbaren Vertrags feldweise. Das Remake führt eine Bande mit
        // mehreren Feldern als einen Vertrag; der Rest bleibt mit den übrigen Feldern und seinem Betrag je Feld bestehen (F06/A888).
        OverwriteCancellable(sponsoring, slot.Kind == AdSlotKind.Bande ? boards.Select(b => new AdSlot(slot.Kind, b)) : [slot]);

        var contract = new SponsorContract
        {
            Kind = slot.Kind,
            Sponsor = sponsor,
            Boards = boards,
            MonthlyAmountThirds = offer.MonthlyAmountThirds,
            MonthsLeft = offer.Months,
            OptionMonths = offer.OptionMonths,
            SignedRating = offer.Rating,
        };
        sponsoring.WritableContracts.Add(contract);
        if (slot.Kind == AdSlotKind.Bande)
            sponsoring.SortBoards();
        sponsoring.RetireOffer(sponsoring.Offers[slot.Kind], sponsor); // [ORIGINAL] Annahme leert nur den Betrag (Datei 0x2BCC4)
        return contract;
    }

    private static void OverwriteCancellable(Sponsoring sponsoring, IEnumerable<AdSlot> slots)
    {
        foreach (var slot in slots)
        {
            if (sponsoring.ContractAt(slot) is not { Cancellable: true } old)
                continue;
            sponsoring.WritableContracts.Remove(old);
            if (old.Kind != AdSlotKind.Bande || old.Boards.Where(b => b != slot.Index).ToArray() is not { Length: > 0 } rest)
                continue;
            sponsoring.WritableContracts.Add(new SponsorContract
            {
                Kind = old.Kind, Sponsor = old.Sponsor, Boards = rest, MonthlyAmountThirds = old.MonthlyAmountThirds, MonthsLeft = old.MonthsLeft,
                OptionMonths = old.OptionMonths, SignedRating = old.SignedRating, Cancellable = true,
            });
        }
    }

    /// <summary>
    /// Aufstieg: alle Werbeverträge des Managers werden „kündbar“ ([ORIGINAL] em.exe 0x2713F in der Schleife über 11 Verträge, hinter der
    /// Aufstiegsprämie 0x270A8).
    /// </summary>
    internal void MarkContractsCancellable(Manager manager)
    {
        foreach (var contract in _game.Finance(manager).Sponsoring.Contracts)
            contract.Cancellable = true;
    }

    /// <summary>
    /// Monatsletzter: Werbeeinnahmen aller Verträge buchen ([ORIGINAL] 0x3E70C in den Einnahmen des Monatsabschlusses
    /// 0x3F02C), auch abgelaufener Verträge mit Option, solange sie stehen (<see cref="LapseOptions"/>); Summe in Drittel-DM wie im Original.
    /// </summary>
    internal void BookSponsoring(Manager manager)
    {
        var income = Ads(manager).MonthlyIncomeThirds;
        if (income != 0)
            _game.BookThirds(manager, FinanceCategory.Sponsoren, income);
    }

    /// <summary>
    /// Monatserster: Restlaufzeiten herunterzählen ([ORIGINAL] 0x3EF52–0x3F010). Bei 0 endet ein Vertrag ohne Option
    /// still; mit Option bleibt er bis zum Ende des nächsten Zugs (<see cref="LapseOptions"/>), und der Manager bekommt einmal
    /// die Meldung „Ein Werbepartner mit Verlängerungsoption / bittet Sie an den Verhandlungstisch.“ – die Frage kommt erst im Werbebildschirm.
    /// </summary>
    internal void CountDownSponsorContracts(Manager manager)
    {
        var sponsoring = Ads(manager);
        var notified = false;
        foreach (var contract in sponsoring.Contracts.ToList())
        {
            if (contract.MonthsLeft <= 0)
                continue;
            if (--contract.MonthsLeft > 0)
                continue;
            if (contract.OptionMonths <= 0)
                sponsoring.WritableContracts.Remove(contract);
            else if (!notified)
            {
                notified = true;
                // [ORIGINAL] Datei 0x3EFED–0x3F00B: Restlaufzeit 1 statt 3.
                Notify(manager, "Ein Werbepartner mit Verlängerungsoption", "bittet Sie an den Verhandlungstisch.")?.LimitDays(1);
            }
        }
    }

    /// <summary>Abgelaufener Vertrag mit Option, über den noch nicht verhandelt wurde.</summary>
    public bool AwaitsRenewal(SponsorContract contract) => contract.MonthsLeft <= 0 && contract.OptionMonths > 0;

    /// <summary>
    /// Verträge, die am Ende des laufenden Zugs verfallen (<see cref="LapseOptions"/>): abgelaufen mit Option und nicht verhandelt. Im Zug des
    /// Bundestrainers keine ([ORIGINAL] Datei 0x459A2–0x459AB: nur mit Manager am Zug &lt; Zahl der Manager).
    /// </summary>
    public IReadOnlyList<SponsorContract> OptionsLapsingThisTurn() =>
        _game.National.NationalCoachMenu ? [] : [.. Ads(_game.ActiveManager).Contracts.Where(AwaitsRenewal)];

    /// <summary>
    /// Zugende des Managers am Zug: Verträge mit Restlaufzeit 0 und Option ≠ 0 verfallen. [ORIGINAL] Datei 0x45996–0x45A4F, als Letztes im Hauptmenü
    /// 0x44E22 nach „weiter“ (nicht beim Rücksprung aus einem Bildschirm, 0x4596A–0x4596C): je Fläche Betrag und Option 0. Reihenfolge: Die
    /// Restlaufzeit wird am Monatsersten im Tageswechsel vor den Menüs 0 (<see cref="CountDownSponsorContracts"/>), gebucht wird frühestens am
    /// Monatsletzten danach (<see cref="BookSponsoring"/>); ein verfallener Vertrag zahlt also nicht mehr. Vor den Tagen ohne Menü (Sommerpause)
    /// verfällt nichts. Zieht keinen Zufall und legt keine Nachricht ab; den Hinweis davor zeigt das Hauptmenü.
    /// </summary>
    internal void LapseOptions()
    {
        foreach (var contract in OptionsLapsingThisTurn())
            Ads(_game.ActiveManager).WritableContracts.Remove(contract);
    }

    /// <summary>
    /// Klick auf einen abgelaufenen Vertrag mit Option im Werbebildschirm ([ORIGINAL] 0x2B75F–0x2B889): zuerst
    /// random(90, 120), dann die Bewertung neu berechnen und speichern (0x2B7A6). Frage nur, wenn
    /// <see cref="SponsorRules.RenewalOffered"/>; sonst Absage, Vertrag gelöscht.
    /// </summary>
    internal RenewalOutcome OpenRenewal(Manager manager, SponsorContract contract)
    {
        var sponsoring = _game.Finance(manager).Sponsoring;
        if (!sponsoring.Contracts.Contains(contract) || !AwaitsRenewal(contract))
            return RenewalOutcome.None;
        var factor = SquadSetup.Between(_game.OriginalRandom, 90, 120);
        var current = UpdateSponsorRating(manager);
        if ((long)factor * contract.SignedRating / 100 < current)
            return RenewalOutcome.Question;
        contract.OptionMonths = 0;
        sponsoring.WritableContracts.Remove(contract);
        return RenewalOutcome.Declined;
    }

    /// <summary>
    /// Antwort auf „Möchten Sie den Vertrag mit … verlängern ?“ ([ORIGINAL] 0x2B81E–0x2B88C): Ja verlängert um die
    /// Option (Restlaufzeit = Option, Option danach 0), Nein löscht den Vertrag. 0x2B88C löscht das ganze Feld +6, der verlängerte
    /// Vertrag ist also nicht mehr kündbar.
    /// </summary>
    internal bool AnswerRenewal(Manager manager, SponsorContract contract, bool yes)
    {
        var sponsoring = _game.Finance(manager).Sponsoring;
        if (!sponsoring.Contracts.Contains(contract) || !AwaitsRenewal(contract))
            return false;
        if (yes)
        {
            // [ABWEICHUNG] Das Original kopiert Feld +6 samt Bit 0x80 (0x2B825–0x2B829): Ein kündbarer Vertrag mit Option 12 liefe 140 Monate,
            // 128 Monate Einnahmen aus dem Nichts. Hier gilt nur die vereinbarte Option.
            contract.MonthsLeft = contract.OptionMonths;
            contract.Cancellable = false;
        }
        else
            sponsoring.WritableContracts.Remove(contract);
        contract.OptionMonths = 0;
        return true;
    }
}
