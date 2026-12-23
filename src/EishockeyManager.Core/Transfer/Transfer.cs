using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Ein Spieler auf der Transferliste.</summary>
public sealed class TransferListing
{
    public required Player Player { get; init; }

    /// <summary>Bisheriger Verein bzw. Nationalteam („vom TSV ERDING“, „aus FRANKREICH“).</summary>
    public required Club From { get; init; }

    /// <summary>Kaufpreis (Ablöse), Anzeige „231.000 DM (K)“.</summary>
    public required long Price { get; set; }

    /// <summary>Leihgebühr für eine Saison, Anzeige „(L)“. Im Video immer ein Drittel des Kaufpreises (abgerundet).</summary>
    public long LoanFee => Price / 3;

    /// <summary>Manager, der den Spieler auf den Markt gesetzt hat, oder null.</summary>
    public Manager? Seller { get; init; }

    /// <summary>[APPROX] Vertragsloser Spieler; From ist nur noch der letzte Verein, die Ablöse ist 0.</summary>
    public bool IsFreeAgent { get; init; }

    /// <summary>
    /// Spieler aus dem Spielerpool (<see cref="TransferMarket.Pool"/>), nicht aus einem Kader; <see cref="From"/> ist der
    /// Poolverein (+0x1D). [ORIGINAL] Listenwechsel 0x494EF.
    /// </summary>
    public bool FromPool { get; init; }

    /// <summary>Spieltag, an dem der Spieler auf den Markt kam.</summary>
    public int ListedDay { get; init; }

    /// <summary>
    /// Sperre nach einem abgelehnten Gebot (Kaderplatz +0x1A des Markt-Satzes): Bit 0x80 und Bit 1 &lt;&lt; Manager.
    /// [ORIGINAL] gesetzt Datei 0x472F4, geprüft beim Anklicken 0x47140 („Angebot wurde bereits abgelehnt.“), gelöst im
    /// Tagesablauf 0x071CC (<see cref="TransferMarket.ReleaseBidLocks"/>).
    /// </summary>
    public int RejectedBy { get; internal set; }

    /// <summary>
    /// Tore bzw. Gegentore (+0x03) und Spiele (+0x06) des Markt-Platzes eines Poolangebots, −1 = wie der Spieler. [ORIGINAL] Der
    /// neue Platz kopiert sie beim Listenwechsel aus dem Poolsatz (+0x1B/+0x1C, 0x42CB1 Datei 0x42E93–0x42EB5); danach zählt nur der
    /// Poolsatz weiter (Transfer.MarketCounters.cs).
    /// </summary>
    public int SlotGoals { get; init; } = -1;

    /// <summary>Laufzeit +0x0B des Markt-Platzes eines Poolangebots (Transfer.MarketContract.cs): 0 beim Listen, 0xFF nach dem Saisonende.</summary>
    public int SlotContract { get; internal set; }

    /// <inheritdoc cref="SlotGoals"/>
    public int SlotGames { get; init; } = -1;

    /// <summary>Statuszeile: „vom TSV ERDING“ bzw. bei Nationalteams „aus FRANKREICH“.</summary>
    public string OriginText => (TransferMarket.IsNationalTeam(From) ? "aus " : "vom ") + From.Name;
}

/// <summary>Angebot eines Computervereins für einen Spieler, den ein Manager auf den Markt gesetzt hat.</summary>
public sealed record TransferBid(TransferListing Listing, Club Buyer)
{
    /// <summary>Bereits gewürfeltes Angebot (z. B. aus einem Altstand oder Test).</summary>
    public TransferBid(TransferListing listing, Club buyer, long amount) : this(listing, buyer)
    {
        Amount = amount;
    }

    /// <summary>Ablöse in DM; erst nach <see cref="TransferMarket.RollBid"/> gültig (vorher 0, daher kein eigenes Speicherfeld).</summary>
    public long Amount { get; internal set; }

    /// <summary>
    /// Ist die Höhe gewürfelt? [ORIGINAL] Der Wurf fällt beim Anklicken des Spielers mit Angebot (Datei 0x47347), nicht beim
    /// Entstehen des Angebots (A731).
    /// </summary>
    public bool IsRolled => Amount > 0;
}

/// <summary>Ergebnis von Kauf, Leihe oder Verkauf (Meldungstexte aus em.exe).</summary>
public enum TransferResult
{
    /// <summary>„Ihr Angebot wurde angenommen !“</summary>
    Accepted,

    /// <summary>„Ihr Angebot wurde abgelehnt.“</summary>
    Rejected,

    /// <summary>„Sie haben nicht genug Geld !“</summary>
    NotEnoughMoney,

    /// <summary>„Schon 29 Mann / im Team.“ (DGROUP 0x127D)</summary>
    SquadFull,

    /// <summary>„Schon 3 Spieler auf dem Transfermarkt.“</summary>
    TooManyOwnListings,

    /// <summary>„Schon 11 Mann auf dem Transfermarkt.“</summary>
    MarketFull,

    /// <summary>„Dieser Betrag ist nicht erlaubt (unfair) !“</summary>
    Unfair,

    /// <summary>„Der Transfer findet nicht statt.“ – z. B. zu wenige Spieler einer Art im Kader.</summary>
    Impossible,

    /// <summary>„Angebot wurde bereits abgelehnt.“ – Sperre nach abgelehntem Gebot (DGROUP 0x1219/0x121D, Datei 0x47B01).</summary>
    AlreadyRejected,

    /// <summary>
    /// Der verkaufende Manager wird gefragt („Nehmen Sie das Angebot (…) für … an ?“, Datei 0x47655–0x47743); Antwort mit
    /// <see cref="TransferMarket.AnswerSeller"/>. (A258).
    /// </summary>
    SellerAsked,

    /// <summary>
    /// „Dieser Spieler hört / am Saisonende auf.“ (DGROUP 0x12BD, Kurzmeldung 0x0C0B8). [ORIGINAL] Datei 0x46DD8: „Verkaufen“ eines
    /// Spielers mit Kaderplatz +0x18 Bit 0x80 (<see cref="ContractNotice.Retiring"/>). (A253).
    /// </summary>
    Retiring,

    /// <summary>
    /// „Dieser Spieler ist / nur ausgeliehen.“ (DGROUP 0x11F1, Kurzmeldung 0x0C0B8). [ORIGINAL] Datei 0x47040–0x470E4: Pool +0x1A
    /// ist nicht der Manager (geliehener Spieler). (A253).
    /// </summary>
    OnlyLoaned,
}

/// <summary>
/// Transfermarkt: Kauf (K), Leihe (L) und Verkauf eigener Spieler.
/// </summary>
/// <remarks>
/// [ORIGINAL] Grenzen aus den Meldungen in em.exe: 29 Mann im Team (<see cref="MaxSquad"/>), 3 eigene und 11 Spieler insgesamt auf dem Markt,
/// Leihgebühr = Kaufpreis / 3 (Datei 0x462EB). Preis, Annahme eines Gebots, Unfair-Grenze, Tageswurf und Höhe der Angebote
/// für eigene Spieler nach Ov 0x118 (<see cref="TransferRules"/>, <c>docs/transfer.md</c>); Wechsel der Liste aus dem
/// Spielerpool nach 0x494EF (<see cref="ChangeList"/>), im Zug jedes Managers an Tagen mit Ereignis (<see cref="ListChangeTurn"/>,
/// 0x54E71) mit bietendem Verein nach 0x059B8.
/// Ein verkaufender Manager wird gefragt (<see cref="AnswerSeller"/>, 0x47655–0x47743); [REMAKE] ohne Oberfläche
/// (<see cref="Buy"/>) eine simulierte Antwort.
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>
    /// Höchstzahl Spieler eines Managers für Kauf und Leihe. [ORIGINAL] em.exe Datei 0x477CD: der Kauf ruft „Kaderplatz
    /// anlegen“ (0x108:0x5C = Datei 0x42CB1) mit Grenze 0x1D; dort wird bei mehr als 28 Spielern des Managers (Zählung
    /// 0xF8:0x75) mit „Schon 29 Mann / im Team.“ (DGROUP 0x127D) abgebrochen. Beleg FILE05 → FILE07: Kölner EC kauft als
    /// 26. Spieler. Die frühere Grenze 22 stammte aus „Schon 22 Mann / im Team !“, der Meldung der Aufstellung
    /// (<see cref="Club.MaxDressed"/>). [ORIGINAL] 0xF8:0x75 ist die Besitzzählung Datei 0x3CCEB (<see cref="GameState.OwnedPlayers"/>:
    /// eigener Kader, verliehene und eigene Spieler auf dem Markt); sie entfällt, wenn der Verein des Spielers (Pool +0x1D) der
    /// des Managers (Managersatz +0x14) ist (Datei 0x42CF7–0x42D1C). Ohne freien der 29 Plätze bricht 0x42CB1 ebenfalls ab
    /// (0x7F; F089), siehe <see cref="IsSquadFull"/>.
    /// </summary>
    public const int MaxSquad = 29;
    public const int MaxOwnListings = 3;
    public const int MaxListings = 11;

    /// <summary>
    /// Größe des Pools vertragsloser Spieler nach dem Saisonwechsel. [REMAKE] Das Original führt keinen solchen
    /// Pool sichtbar; die Grenze hält ihn klein, Überzählige (die ältesten) beenden ihre Laufbahn.
    /// </summary>
    public const int MaxFreeAgents = 60;

    /// <summary>
    /// Mindestbestand je Art, den ein Computerverein für einen Verkauf behält. [REMAKE] Nur für Computervereine (im Original ohne
    /// Kaderplätze). Für Managervereine gibt es keine Grenze: Der Verkaufszweig Datei 0x46FD4–0x470DE prüft nur Ruhestand
    /// (0x46DD8), drei eigene Markt-Plätze (0x47027), Besitz (0x47040) und den vollen Markt (0x42CB1) (A253).
    /// </summary>
    public const int MinGoalkeepers = 2, MinDefenders = 4, MinForwards = 6;

    private readonly List<TransferListing> _listings = [];
    private readonly List<TransferBid> _bids = [];
    private readonly List<TransferListing> _freeAgents = [];

    /// <summary>Vertragslose Spieler, auch wenn die sichtbare Transferliste voll ist.</summary>
    public IEnumerable<Player> FreeAgents => _freeAgents.Select(l => l.Player);

    public IReadOnlyList<TransferListing> Listings => _listings;

    /// <summary>Offene Gebote für Spieler der Manager („ANGEBOT von …“).</summary>
    public IReadOnlyList<TransferBid> Bids => _bids;

    /// <summary>Gespielte Ligaspieltage beim letzten Markt-Teil der Zeitleiste (<see cref="ListChangeTurn"/>, <see cref="CatchUpManagerDay"/>).</summary>
    public int UpdatedDay { get; private set; }

    public static bool IsNationalTeam(Club club) => club.Index is >= 52 and < 64; // ClubCategory.NationalTeam

    /// <summary>
    /// Kaufpreis in DM: Spielerwert 0x118:0x70 (Art 0, ohne Angebot) in Drittel-DM / 3, also ein Vielfaches von 1.000 DM.
    /// [ORIGINAL] Listenpreis = Kaderplatz +0x2C des Markt-Satzes 4, gesetzt mit dem Wert (Spielstart Datei 0x29EB4), angezeigt
    /// als „… DM (K)“ über 0x99F:0x2D8 (Betrag / 3, Datei 0x4628B); Gegenprobe an den Original-Spielständen und den sechs
    /// Videopreisen in <c>TransferOriginalTests</c>.
    /// </summary>
    public static long Price(Player p) => TransferRules.PriceThirds(p) / 3;

    /// <summary>
    /// Saisonende, erste Poolschleife: Gebote verwerfen, Pool altern (<see cref="AgePool"/>). [ORIGINAL] Die Markt-Plätze bleiben: Der
    /// Saisonwechsel (Datei 0x563AF–0x565A7) ruft den Listenwechsel 0x494EF nicht (Aufrufer nur Spielstart Datei 0x43A9F und Hauptweg
    /// 0x54E7C); Belege FILE44 (14.04.1994) → FILE46/FILE44A (10.09.1994) und FILE22 → FILE23: Liste gleich, Alter + 1, nur der eigene
    /// HOHENADL ist in den Kader zurückgekehrt (<see cref="ReturnListedPlayer"/>).
    /// [ORIGINAL] Vertragslose stehen nicht auf der Liste (R204, siehe unten); wer bei Vertragsende einen Managerverein verlässt,
    /// ist ganz verloren (<see cref="GameState"/> Leave in Transfer.SeasonEnd.cs; Pool +0x1A bleibt Manager).
    /// [APPROX] Neue Listing-Identitäten (eine noch gehaltene Referenz aus der Vorsaison ist ungültig), Spieltag des Eintrags 0;
    /// Sperren nach abgelehnten Geboten bleiben am Platz. Die Spieler der Markt-Plätze sind im Remake die Poolspieler selbst: Sie
    /// altern mit dem Pool, Umbenennen und Laufbahnende treffen nur freie Plätze.
    /// </summary>
    internal void EndSeason(GameState game)
    {
        var kept = _listings.Where(l => l.FromPool && l.Seller is null && !l.IsFreeAgent
                                        && SlotOf(l.Player) is { Owner: PoolOwner.Market }).ToList();
        // Neue Listing-Identitäten: Auch eine noch gehaltene Referenz aus der Vorsaison ist ungültig.
        var released = _freeAgents.ToArray();
        _freeAgents.Clear();
        foreach (var old in released)
            Release(old.From, old.Player);
        _listings.Clear();
        _bids.Clear();
        foreach (var slot in _pool.Where(s => s.Owner == PoolOwner.Market && !kept.Any(l => ReferenceEquals(l.Player, s.Player))))
            slot.Owner = PoolOwner.Free;
        foreach (var listing in kept)
            _listings.Add(new TransferListing
            {
                Player = listing.Player,
                // Nominierter eines importierten Stands: der Verein steht seit dem Amtsende wieder am Poolplatz (GameState.ReturnNominatedClubs).
                From = listing.From.Index == NationalTeams.Germany && SlotOf(listing.Player) is { } slot ? game.Clubs[slot.Club] : listing.From,
                Price = listing.Price,
                FromPool = true,
                RejectedBy = listing.RejectedBy,
                SlotGoals = listing.SlotGoals,
                SlotGames = listing.SlotGames,
                SlotContract = listing.SlotContract,
            });
        // [ORIGINAL] R204: Vertragslose kommen nicht auf die Liste. Vertragsende in
        // einem Managerverein (Datei 0x27DE3–0x27E9D) gibt nur den Kaderplatz frei (0x108:0x48 = Datei 0x425B6, ohne Pool +0x1A);
        // der Spieler ist ganz verloren, der Listenwechsel zieht nur Besitzer 6. Beleg FILE44 → FILE46: KJELLBERG weder im Kader
        // noch auf der Liste, Pool +0x1A = 0.
        AgePool(game);
    }

    /// <summary>
    /// Neue Saison nach den Verhandlungen: neue Namen der freien Poolplätze. [ORIGINAL] Datei 0x56467/0x56470 (Art 0, dann Art 1),
    /// nach dem Saisonende 0x26F20 und vor der Sommerpause; die Umverteilung 0x07C7E folgt erst nach den Wettbewerben (Datei 0x56631,
    /// <see cref="DistributePoolAtSeasonChange"/>).
    /// </summary>
    internal void StartSeason(GameState game)
    {
        UpdatedDay = game.PlayedMatchDays;
        if (_pool.Count > 0)
            RenameFreeSlots(game, game.OriginalRandom);
    }

    internal void Release(Club from, Player player)
    {
        player.UnsolicitedOffer = null; // Kaderplatz entfällt samt +0x09 Bit 0x40
        _freeAgents.Add(new TransferListing { Player = player, From = from, Price = 0, IsFreeAgent = true });
    }

    /// <summary>Vertragsloser Spieler verlässt den Pool (Verpflichtung durch einen Computerverein oder Laufbahnende).</summary>
    internal void Sign(Player player)
    {
        foreach (var listing in _freeAgents.Where(l => l.Player == player).ToList())
        {
            _freeAgents.Remove(listing);
            _listings.Remove(listing);
            _bids.RemoveAll(b => b.Listing == listing);
        }
    }

    /// <summary>
    /// Füllt den Markt zu Spielbeginn: Pool (schon vor den Kadern gebaut, <see cref="ReservePool"/>), Startkader in ihre Poolplätze
    /// (<see cref="SeatManagerSquads"/>, nur die vorgemerkten), Umverteilung auf die Ligen
    /// (<see cref="DistributePoolAtStart"/>), dann der Listenwechsel des ersten Saisonstarts
    /// (<see cref="ChangeList"/>; im Mittel 6–7 Spieler, Video 6, FILE05 7).
    /// </summary>
    public void Initialize(GameState game, RandomSource random)
    {
        _listings.Clear();
        _bids.Clear();
        UpdatedDay = game.PlayedMatchDays;
        if (_pool.Count == 0)
            BuildPool(game, random, TransferPoolLayout.Original, new HashSet<string>());
        // Startkader in ihre Poolplätze (Datei 0x5B0BB–0x5B2BE); Import: keine vorgemerkt. A411: auch im
        // Modus „nur Weltkugel“ (BuildPool).
        SeatManagerSquads(game);
        DistributePoolAtStart(game, random); // [ORIGINAL] 0x057E3 vor dem ersten Listenwechsel
        ChangeList(game, random);
    }

    /// <summary>
    /// Markt des Spielstarts aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/>, an der
    /// Stelle des Originals nach Spielvorbereitung und Wanderung: [ORIGINAL] Datei 0x43A83 → 0x057E3
    /// (<see cref="DistributePoolAtStart"/>), Datei 0x43A9F → 0x494EF (<see cref="ChangeList"/>). [ORIGINAL] Zwischen beiden liegt die Auslosung des DEB-Pokals 0x341AB(0, 0) (Datei 0x43A8C;
    /// <see cref="GameState.DrawStartDebCup"/> über <paramref name="afterDistribution"/>).
    /// </summary>
    /// <param name="afterDistribution">Schritt zwischen Verteilen und erstem Listenwechsel (Spielstart: DEB-Pokal auslosen).</param>
    internal void OpenStartMarket(GameState game, Action? afterDistribution = null)
    {
        _listings.Clear();
        _bids.Clear();
        UpdatedDay = game.PlayedMatchDays;
        DistributePoolAtStart(game, game.OriginalRandom);
        afterDistribution?.Invoke();
        ChangeList(game, game.OriginalRandom);
    }

    /// <summary>
    /// Angebotswurf für die Markt-Plätze von <paramref name="seller"/> (<see cref="CatchUpManagerDay"/>) nach dem Original
    /// (<see cref="TransferRules.BidRoll"/>, Datei 0x072DD); bietender Verein nach 0x059B8 (<see cref="UnsolicitedOfferRules.Bidder"/>
    /// mit Europapokal-Schalter 0, Aufruf 0x07364; A257). [ORIGINAL] Die Höhe (<see cref="TransferRules.BidAmountThirds"/>) wird
    /// erst beim Anklicken gewürfelt (<see cref="RollBid"/>, 0x47347, A731). Den Verfall offener Gebote würfelt der Tagesablauf je
    /// Markt-Platz (<c>GameState.DailyRunMarket</c>, Datei 0x07215–0x0726A, T03/A829).
    /// </summary>
    private void AdvanceBids(GameState game, RandomSource random, Manager seller)
    {
        foreach (var listing in _listings.Where(l => l.Seller == seller).ToList())
        {
            var value = game.PlayerValueOf(listing.Player, listing.From, PlayerValueKind.Price, random);
            if (!TransferRules.BidRoll(value, random) || HasOpenNotice(game, listing))
                continue;
            var index = UnsolicitedOfferRules.Bidder(BidderPlayerStrength(listing), foreign: false, game.BidderStrength,
                random, game.ClubRecordOrder());
            if (index < 0)
                continue;
            var buyer = game.Clubs.First(c => c.Index == index);
            _bids.Add(new TransferBid(listing, buyer)); // Höhe erst beim Anklicken (RollBid, A731)
            // [ORIGINAL] Datei 0x07372–0x073C2: Meldung Art 1 „<Verein> ist an <Spieler> interessiert.“ über 0x4B2F6 (Aufruf
            // 0x073AB, dieselben Argumente wie beim unaufgeforderten Angebot 0x07ACC) an den Manager am Zug, ihre Nummer in Pool +0x1E.
            game.NotifyAbout(seller, listing.Player, UnsolicitedOfferRules.MessageText(buyer, listing.Player));
        }
    }

    /// <summary>
    /// Spielerstärke, die 0x059B8 für ein Angebot auf dem Markt misst. [ORIGINAL] Datei 0x0735D–0x07364: Der Tagesablauf übergibt
    /// die Nummer des Markt-Platzes ([bp−2], Platz DGROUP 0x7623 + 0x34 · k) statt der Poolnummer (+0x0F, in si); 0x059B8 liest
    /// damit die Grundwerte +0x15–0x17 des Pooleintrags k (Datei 0x059E2–0x05A34): (Kondition + Technik + Form) / 3 des Pools
    /// (Mitschnitt FILE84 Tag 1 Nr 3715: Satz 15 mit Vereinsstärke gleich der Stärke des Angebots abgelehnt).
    /// [APPROX] Für Platz 0 (Pooleintrag 0, im Remake nicht geführt) nimmt das Remake die Stärke des Spielers selbst.
    /// </summary>
    internal int BidderPlayerStrength(TransferListing listing)
    {
        var k = _listings.IndexOf(listing);
        if (k <= 0 || _pool.FirstOrDefault(s => s.Index == k) is not { } slot)
            return listing.Player.Strength;
        var p = slot.Player;
        return (p.PoolStrengths.Condition + p.PoolStrengths.Technique + (p.PoolForm ?? p.Form)) / 3;
    }

    /// <summary>
    /// [REMAKE] Simulierte Antwort eines verkaufenden Managers ohne Oberfläche (<see cref="Buy"/>): Anteil des geforderten
    /// Betrags, ab dem er annimmt (Mitte zwischen 85 % und 100 %). Kein Zufall, damit der gemeinsame Strom nur Züge des
    /// Originals trägt.
    /// </summary>
    public const double SimulatedSellerShare = 0.925;

    /// <summary>
    /// Offene Meldung zum Spieler des Markt-Platzes? [ORIGINAL] Datei 0x07341–0x07353: Pool +0x1E ≠ 0 (Nummer der offenen
    /// Nachricht, 0x4B2F6/0x4B270) verhindert ein weiteres Angebot. Das Remake prüft zusätzlich das offene Gebot selbst (ein
    /// Gebot ohne Meldung entsteht, wenn der Nachrichtenspeicher voll war; dann ist +0x1E im Original 0 und es würde neu geboten).
    /// [APPROX] Im vollen Speicher bleibt das erste Gebot stehen, statt überschrieben zu werden.
    /// </summary>
    private bool HasOpenNotice(GameState game, TransferListing listing) =>
        game.HasMessageAbout(listing.Player) || _bids.Any(b => b.Listing == listing);

    private static bool IsManaged(GameState game, Club club) => game.IsClubManaged(club.Index);

    /// <summary>
    /// „Schon 29 Mann / im Team.“ beim Kauf oder bei der Leihe eines Spielers aus <paramref name="playerClub"/>. [ORIGINAL]
    /// „Kaderplatz anlegen“ Datei 0x42CB1 mit Grenze 0x1D: Ist der Verein des Spielers (Pool +0x1D) nicht der des Managers
    /// (Datei 0x42CF7–0x42D1C), bricht ein Besitz von mehr als 28 Spielern ab (0xF8:0x75 = 0x3CCEB, Datei 0x42D1E–0x42D44,
    /// <see cref="GameState.OwnedPlayers"/>); sonst nur, wenn keiner der 29 Plätze frei ist. (F089).
    /// </summary>
    public static bool IsSquadFull(GameState game, Manager manager, Club playerClub)
    {
        var club = game.Clubs[manager.ClubIndex];
        return club.Players.Count >= MaxSquad || playerClub != club && game.OwnedPlayers(manager) >= MaxSquad;
    }

    /// <summary>Bleiben nach dem Abgang genug Spieler der Art?</summary>
    public static bool CanLeave(Club club, Player player)
    {
        var minimum = player.Role switch
        {
            PlayerRole.Goalkeeper => MinGoalkeepers,
            PlayerRole.Defender => MinDefenders,
            _ => MinForwards,
        };
        return club.Players.Count(p => p.Role == player.Role) > minimum;
    }

    /// <summary>
    /// Ist der Spieler für diesen Manager nach einem abgelehnten Gebot gesperrt? [ORIGINAL] Datei 0x47140–0x4715E: Bit 0x80
    /// und das Bit des Managers in Kaderplatz +0x1A → „Angebot wurde bereits abgelehnt.“ (geprüft beim Anklicken).
    /// </summary>
    public static bool IsLocked(GameState game, Manager manager, TransferListing listing)
    {
        var bit = ManagerBit(game, manager);
        return (listing.RejectedBy & 0x80) != 0 && (listing.RejectedBy & bit) != 0;
    }

    private static int ManagerBit(GameState game, Manager manager)
    {
        var index = game.Managers.ToList().IndexOf(manager);
        return index is >= 0 and < 7 ? 1 << index : 0;
    }

    /// <summary>
    /// Tagesablauf (nur im Zug von Manager 0, Datei 0x0718F): Ist auf einem Markt-Platz allein Manager 0 gesperrt
    /// (+0x1A &amp; 0x7F = 1), hebt random(0, 2) = 0 seine Sperre auf; Bit 0x80 bleibt (0x071CC–0x07202). Sperren anderer
    /// Manager löst das Original nie (der Vergleich nutzt die Managernummer 0 des Zugs). Der Test 0x07209 (<c>test +0x1A, 0</c>)
    /// ist wirkungslos.
    /// </summary>
    public void ReleaseBidLocks(RandomSource random)
    {
        foreach (var listing in _listings)
            ReleaseBidLock(listing, random);
    }

    /// <summary>Sperrwurf eines Markt-Platzes wie <see cref="ReleaseBidLocks"/> (Datei 0x071CC–0x07202).</summary>
    internal static void ReleaseBidLock(TransferListing listing, RandomSource random)
    {
        if ((listing.RejectedBy & 0x7F) == 1 && TransferRules.Random16(random, 0, 2) == 0)
            listing.RejectedBy ^= 1;
    }

    /// <summary>
    /// Kauf (<paramref name="loan"/> = false) bzw. Leihe eines Spielers zum gebotenen Betrag. Vom Computermarkt nach
    /// <see cref="TransferRules.Accepts"/> (Listenpreis, bei Leihe / 3), abgelehnt → Sperre <see cref="TransferListing.RejectedBy"/>
    /// (0x472F4); wie im Original fällt die Annahme vor der Geldprüfung (0x472C8 vor 0x474F0). Von einem anderen Manager
    /// erst die Geldprüfung, dann die Unfair-Grenze <see cref="TransferRules.IsFair"/> auf dem frischen Wert (0x474F0 vor
    /// 0x47546). [REMAKE] Ohne Oberfläche ersetzt eine simulierte Antwort die Frage an den verkaufenden Manager
    /// (Original 0x47655–0x47743, im Remake <see cref="AnswerSeller"/>): angenommen ab <see cref="SimulatedSellerShare"/> des
    /// geforderten Betrags, ohne Zufall (die Antwort eines Managers zieht im Original nicht); abgelehnt sperrt wie „Nein !“.
    /// Vertragslose Spieler (Ablöse 0) kommen immer.
    /// </summary>
    public TransferResult Buy(GameState game, Manager manager, TransferListing listing, long offer, bool loan)
    {
        var result = Bid(game, manager, listing, offer, loan, out var purchase);
        // Ohne Oberfläche: „Mach' ich!“ ohne Eingaben – der Vertrag des neuen Kaderplatzes steht (Datei 0x4AB66).
        if (purchase is not null && Sign(game, purchase, 0, 0, insured: false, demandFilled: false) != NegotiationResult.Accepted)
            return TransferResult.Impossible;
        return result;
    }

    /// <summary>
    /// Gebot auf einen Eintrag: alle Prüfungen und die Annahme wie <see cref="Buy"/>. Eine Leihe ist damit abgeschlossen; beim
    /// Kauf liefert die Annahme den noch offenen Vertrag (<paramref name="purchase"/>), der mit <see cref="Sign"/> verhandelt
    /// wird. [ORIGINAL] Datei 0x4781B–0x47874: erst nach der Verhandlung 0x4A1DB fließt Geld und wechselt der Spieler; scheitert
    /// sie (auch „Abbruch“), „Der Transfer findet nicht statt.“ (0x47A3E, DGROUP 0x1201). Die Leihe ruft keine Verhandlung
    /// (Bedingung +0x11 = 0 und Leihe = 0, Datei 0x47851–0x4785B).
    /// </summary>
    public TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase) => Bid(game, manager, listing, offer, loan, out purchase, out _);

    /// <summary>
    /// Wie <see cref="Bid(GameState, Manager, TransferListing, long, bool, out TransferPurchase?)"/>; nach einer Leihe vom
    /// Computermarkt liefert <paramref name="subsidy"/> den gewürfelten Sponsorzuschuss (Datei 0x47A34), den die Oberfläche
    /// erfragt (<see cref="GameState.AcceptSponsorSubsidy"/>).
    /// </summary>
    public TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy) =>
        Bid(game, manager, listing, offer, loan, askSeller: false, out purchase, out subsidy, out _);

    /// <summary>
    /// Gebot aus der Oberfläche: wie <see cref="Bid(GameState, Manager, TransferListing, long, bool, out TransferPurchase?, out SponsorSubsidyOffer?)"/>,
    /// aber bei einem verkaufenden Manager <see cref="TransferResult.SellerAsked"/> mit der Frage <paramref name="question"/>
    /// statt der simulierten Antwort (Datei 0x47655–0x47743, A258).
    /// </summary>
    public TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy, out SellerQuestion? question) =>
        Bid(game, manager, listing, offer, loan, askSeller: true, out purchase, out subsidy, out question);

    private TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan, bool askSeller,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy, out SellerQuestion? question)
    {
        purchase = null;
        subsidy = null;
        question = null;
        if (!game.Managers.Contains(manager) || !IsCurrentListing(game, listing)
            || listing.From.Index == manager.ClubIndex && !listing.IsFreeAgent && !listing.FromPool
            || loan && listing.IsFreeAgent
            || loan && listing.FromPool && listing.From.Index == manager.ClubIndex)
            return TransferResult.Impossible;
        var club = game.Clubs[manager.ClubIndex];
        if (offer < 0 || offer == 0 && !listing.IsFreeAgent)
            return TransferResult.Unfair;
        if (IsSquadFull(game, manager, listing.From))
            return TransferResult.SquadFull;
        if (!_listings.Contains(listing) || listing.Seller == manager)
            return TransferResult.Impossible;
        if (IsLocked(game, manager, listing))
            return TransferResult.AlreadyRejected;

        var asked = loan ? listing.LoanFee : listing.Price;
        if (asked < 0)
            return TransferResult.Impossible;
        if (listing.Seller is not null)
        {
            if (offer > manager.Money)
                return TransferResult.NotEnoughMoney;
            var value = game.PlayerValueOf(listing.Player, listing.From, PlayerValueKind.Price, game.OriginalRandom);
            if (!TransferRules.IsFair(value, TransferRules.Thirds(offer), loan))
                return TransferResult.Unfair;
            if (askSeller)
            {
                question = new SellerQuestion(listing, manager, listing.Seller, offer, loan);
                return TransferResult.SellerAsked;
            }
            var ratio = asked == 0 ? 1 : offer / (double)asked;
            if (ratio < SimulatedSellerShare)
            {
                Lock(game, listing, manager);
                return TransferResult.Rejected;
            }
        }
        else if (!listing.IsFreeAgent
                 && !TransferRules.Accepts(TransferRules.Thirds(listing.Price), TransferRules.Thirds(offer), loan, game.OriginalRandom))
        {
            Lock(game, listing, manager);
            return TransferResult.Rejected;
        }
        if (offer > manager.Money)
            return TransferResult.NotEnoughMoney;
        return Close(game, manager, listing, offer, loan, out purchase, out subsidy);
    }

    /// <summary>[ORIGINAL] Datei 0x47AC8–0x47ADD: abgelehntes Gebot sperrt den Markt-Platz für den Bieter (+0x1A |= 0x80 | Bit).</summary>
    private static void Lock(GameState game, TransferListing listing, Manager manager) =>
        listing.RejectedBy |= 0x80 | ManagerBit(game, manager);

    /// <summary>Angenommenes Gebot: Kauf mit offenem Vertrag (<paramref name="purchase"/>) bzw. Leihe abgeschlossen.</summary>
    private TransferResult Close(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy)
    {
        purchase = null;
        subsidy = null;
        if (!loan)
        {
            // [ORIGINAL] Datei 0x477E7: der neue Kaderplatz (0x42CB1) zieht Belastung und Tendenz vor der Verhandlung 0x4786A
            // (A674); Startgehalt (0x42F11) und Verhandlung rechnen an diesem Platz (Wert 0x4A0A7; A951).
            var start = SquadSlotRules.Roll(game.OriginalRandom);
            purchase = new TransferPurchase(listing, manager, offer, Contracts.PurchaseYears, 0) { NewSlot = start };
            purchase = purchase with { Salary = Contracts.ValueSalary(game, purchase) };
            return TransferResult.Accepted;
        }
        subsidy = Complete(game, listing, manager, offer, loan: true);
        return TransferResult.Accepted;
    }

    private SponsorSubsidyOffer? Complete(GameState game, TransferListing listing, Manager manager, long offer, bool loan,
        SlotStart? newSlot = null)
    {
        // [ORIGINAL] (A674, A545): Kauf 0x477E7 legt einen neuen Kaderplatz an (0x42CB1). Ohne Leihe bleibt er
        // (Über-/Unterzahl 0, Belastung und Tendenz neu, Zähler aus dem Pool; vom Manager mit Strafen und Verletzung, 0x4787D–0x478CB);
        // bei der Leihe kopiert 0x47907 den Markt-Platz darüber, verbraucht ist der Zufall (Belastung, Tendenz); das Leihgehalt des
        // neuen Platzes bleibt (Datei 0x4783A, 0x47929 A118, Contracts.LoanSalary).
        var lastImage = LastMarketSlotImage(game); // Markt-Platz 10 vor dem neuen Kaderplatz (Transfer.MarketResidue.cs)
        var start = newSlot ?? SquadSlotRules.Roll(game.OriginalRandom);
        var loanSalary = loan ? Contracts.LoanSalary(game, manager, listing.Player, game.OriginalRandom) : 0;
        if (!loan)
            listing.Player.ApplyNewSlot(start, fromManager: listing.Seller is not null);
        game.Book(manager, FinanceCategory.Transfers, -offer);
        if (listing.Seller is { } seller)
            game.Book(seller, FinanceCategory.Transfers, offer);
        Move(game, listing, game.Clubs[manager.ClubIndex], loan, managerSquad: true, lastImage);
        if (loan)
            listing.Player.MonthlySalary = loanSalary;
        // [ORIGINAL] Datei 0x4781B–0x47833: +0x2C des neuen Kaderplatzes = Gebot (Kauf und Leihe), Bit 31 bleibt.
        listing.Player.PurchasePrice = offer;
        // [ORIGINAL] Datei 0x47A18–0x47A34: nach dem Abzug Frage nach dem Sponsorzuschuss (nur Computermarkt).
        return RollSponsorSubsidy(game, listing, manager, offer);
    }

    /// <summary>Spieler wechselt vom bisherigen Verein in den Kader des Käufers.</summary>
    private void Move(GameState game, TransferListing listing, Club to, bool loan, bool managerSquad, byte[]? lastImage = null)
    {
        var p = listing.Player;
        var from = listing.From;
        if (_listings.Contains(listing))
            ShiftMarketResidue(game, lastImage);
        _listings.Remove(listing);
        _bids.RemoveAll(b => b.Listing == listing);
        if (listing.FromPool)
        {
            if (SlotOf(p) is { } slot)
                slot.Owner = PoolOwner.Taken;
        }
        else if (!listing.IsFreeAgent)
        {
            from.RemovePlayer(p);
            if (listing.Seller is null)
                from.Lineup.FillGaps(from.Players); // Computerverein stellt selbst um, Manager nicht
        }

        p.UnsolicitedOffer = null; // Kaderplatz entfällt samt +0x09 Bit 0x40
        var agreement = loan ? new PlayerLoan(from, p.ContractYears, p.MonthlySalary, p.Insured) : null;
        _freeAgents.Remove(listing);
        PlayerFactory.Join(to, p, loan ? 1 : SquadSetup.StartContractYears, loan, agreement, managerSquad);
    }

    /// <summary>
    /// Setzt einen eigenen Spieler auf den Markt („Verkaufen“): Der Spieler verlässt den Kader (A380).
    /// [ORIGINAL] Datei 0x46FDD–0x470DE: höchstens 3 Markt-Plätze mit Pool +0x1A = Manager (DGROUP 0x11F9 „Schon 3 Spieler …“),
    /// Pool +0x1A muss der Manager sein (sonst 0x11F1); dann Markt-Platz in Satz 4 anlegen (0x108:0x5C, Grenze 0x0A = 11 Plätze),
    /// im alten Kaderplatz „eingesetzt“ +0x0A = 0, den Platz (0x34 Byte, Gehalt, Laufzeit, Kaufpreis) unverändert in den
    /// Markt-Platz kopieren (Datei 0x470C4) und den Kaderplatz freigeben (0x108:0x48, Datei 0x470D6: die folgenden Plätze rücken
    /// auf). Der Pool-Satz behält Besitzer = Manager und Verein (+0x1D). Beleg FILE40 → FILE41 (HOHENADL, re-runde-14 A380).
    /// [ORIGINAL] Listenpreis = +0x2C des Kaderplatzes (<see cref="Player.PurchasePrice"/>, mit dem Platz kopiert, Datei 0x470C4):
    /// HOHENADL FILE40 Kaderplatz +0x2C = 316.000 DM → FILE41 Markt-Platz 316.000 DM, Bild <c>file40_04</c> „316.000 DM (K)“,
    /// Leihgebühr „105.333 DM (L)“ = Preis / 3. [REMAKE] Ohne Kaufpreis (0, Altstände) der Preis aus dem
    /// Spielerwert (<see cref="Price"/>).
    /// [ORIGINAL] Reihenfolge der Prüfungen (A253): Ruhestand +0x18 Bit 0x80 (Datei 0x46DD8,
    /// <see cref="TransferResult.Retiring"/>), drei eigene Markt-Plätze (0x47027), Besitz Pool +0x1A (0x47040,
    /// <see cref="TransferResult.OnlyLoaned"/>), voller Markt (0x42CB1). Eine Mindestbesetzung je Art gibt es nicht. Der Zweig mit Kaderplatz +0x09 Bit 0x40 (Datei 0x46E04, Angebot für den
    /// Spieler) gehört zu <c>Transfer.Unsolicited.cs</c>.
    /// </summary>
    public TransferResult Offer(GameState game, Manager manager, Player player)
    {
        var club = game.Clubs[manager.ClubIndex];
        if (!club.Players.Contains(player))
            return TransferResult.Impossible;
        if (player.Notice == ContractNotice.Retiring)
            return TransferResult.Retiring;
        if (_listings.Any(l => l.Player == player))
            return TransferResult.Impossible;
        if (_listings.Count(l => l.Seller == manager) >= MaxOwnListings)
            return TransferResult.TooManyOwnListings;
        if (player.OnLoan)
            return TransferResult.OnlyLoaned;
        if (_listings.Count >= MaxListings)
            return TransferResult.MarketFull;
        InsertListing(new TransferListing // nach Spielerart (0x42CB1, Transfer.MarketOrder.cs)
        {
            Player = player,
            From = club,
            Price = player.PurchasePrice > 0 ? player.PurchasePrice : Price(player),
            Seller = manager,
            ListedDay = game.PlayedMatchDays,
        });
        club.ForgetDressed(player); // +0x0A = 0 (Datei 0x47093)
        club.RemovePlayer(player); // Platz frei, Aufstellung ohne ihn, Nummern rücken auf (0x425B6)
        return TransferResult.Accepted;
    }

    /// <summary>
    /// Nimmt einen eigenen Spieler vom Markt zurück (Anklicken des eigenen Markt-Platzes ohne offenes Gebot): Er kehrt in den Kader
    /// zurück, nach Spielerart einsortiert (<see cref="PlayerFactory.InsertSlot"/>), nicht eingesetzt, mit unverändertem Vertrag.
    /// [ORIGINAL] Datei 0x47331–0x4733B (Pool +0x1A = Manager, Markt-Platz +0x09 ohne Bit 0x80) → 0x474E4 ([bp−0x11] = 1) →
    /// 0x477A9: Kaderplatz anlegen (0x108:0x5C, Grenze 0x1D, Datei 0x477E7), ohne Vertragsverhandlung (0x4A1DB übersprungen) und
    /// ohne Buchung den Markt-Platz unverändert zurückkopieren (0x34 Byte, Datei 0x47907), Markt-Platz freigeben (0x108:0x48,
    /// Datei 0x47954). Kein freier Kaderplatz (0x7F) → Abbruch über 0x47A3E; das Remake meldet „Schon 29 Mann“
    /// (<see cref="TransferResult.SquadFull"/>, Meldung der Kaderplatz-Anlage 0x42CB1).
    /// Altstände (vor A380 noch im Kader) verlieren nur den Markt-Platz.
    /// </summary>
    public TransferResult Withdraw(TransferListing listing, GameState? game = null)
    {
        if (!_listings.Contains(listing) || listing.Seller is null)
            return TransferResult.Impossible;
        var club = listing.From;
        if (!club.Players.Contains(listing.Player))
        {
            if (club.Players.Count >= MaxSquad)
                return TransferResult.SquadFull;
            PlayerFactory.InsertSlot(club, listing.Player, managerSquad: true);
            club.RenumberPlayers();
        }
        Unlist(listing, game);
        return TransferResult.Accepted;
    }

    /// <summary>Entfernt einen Markt-Platz samt Geboten, ohne den Spieler zu bewegen.</summary>
    internal void Unlist(TransferListing listing, GameState? game)
    {
        if (_listings.Contains(listing))
            ShiftMarketResidue(game);
        _listings.Remove(listing);
        _bids.RemoveAll(b => b.Listing == listing);
    }

    /// <summary>Eigene Spieler auf dem Markt.</summary>
    public TransferListing? ListingOf(Player player) => _listings.FirstOrDefault(l => l.Player == player);

    /// <summary>
    /// Gutschrift beim Annehmen eines Gebots für einen eigenen Spieler auf dem Markt (Kaderplatz +0x09 Bit 0x80).
    /// [ORIGINAL] Datei 0x49332–0x49371 (Angebotsfenster 0x491F9 mit Argument 0, Aufruf 0x473FF), danach 0x4748A: Angebot −
    /// Angebot / 7 · Restlaufzeit (+0x0B) in Drittel-DM (<see cref="UnsolicitedOfferRules.MarketTransferFeeThirds"/>); das
    /// Fenster zeigt diesen Rest als „ABLÖSESUMME“.
    /// </summary>
    public static long TransferFee(TransferBid bid) => FinanceRules.ToMarks(TransferFeeThirds(bid));

    /// <summary><see cref="TransferFee"/> in Drittel-DM, wie sie gutgeschrieben wird.</summary>
    public static long TransferFeeThirds(TransferBid bid) =>
        UnsolicitedOfferRules.MarketTransferFeeThirds(TransferRules.Thirds(bid.Amount), bid.Listing.Player.ContractYears);

    /// <summary>
    /// Gebot annehmen: Spieler wechselt, der Manager erhält die Ablöse (<see cref="TransferFee"/>). Liefert <see cref="TransferResult.Impossible"/>,
    /// wenn das Gebot nicht (mehr) offen oder nicht ausführbar ist; dann ändert sich weder Geld noch Kader.
    /// </summary>
    public TransferResult Accept(GameState game, TransferBid bid)
    {
        // TransferBid ist ein record: Wertgleichheit reicht nicht als Nachweis eines offenen Gebots.
        if (!_bids.Any(open => ReferenceEquals(open, bid)))
            return TransferResult.Impossible;
        RollBid(game, bid); // [REMAKE] Aufrufer ohne Anklicken (Tests, Werkzeuge): Wurf erst hier
        // [ORIGINAL] Datei 0x4740B–0x47428: nach der Antwort im Angebotsfenster Bit 0x80 aus und offene Meldung weg (0x4B270).
        game.RemoveMessagesOf(bid.Listing.Player);
        if (bid.Amount <= 0
            || bid.Listing.Seller is not { } seller || !IsCurrentListing(game, bid.Listing)
            || !game.Clubs.Contains(bid.Buyer) || bid.Buyer == bid.Listing.From
            || IsManaged(game, bid.Buyer) || bid.Buyer.Players.Count >= PlayerFactory.MaxNumber)
        {
            // Offenes, aber nicht mehr ausführbares Gebot (z. B. Mindestbesetzung nach einem anderen Verkauf):
            // verwerfen, damit die Ansicht es nicht kommentarlos erneut vorlegt. [APPROX] Verhalten des Originals offen.
            _bids.RemoveAll(open => ReferenceEquals(open, bid));
            return TransferResult.Impossible;
        }
        // [ORIGINAL] Datei 0x47483: Teamwerte des bietenden Vereins steigen (0x58DC), vor der Gutschrift 0x4748A.
        game.StrengthenBuyer(bid.Buyer, bid.Listing.Player);
        game.BookThirds(seller, FinanceCategory.Transfers, TransferFeeThirds(bid));
        Move(game, bid.Listing, bid.Buyer, loan: false, managerSquad: false); // Bieter ist nie ein Managerverein (oben)
        return TransferResult.Accepted;
    }

    private bool IsCurrentListing(GameState game, TransferListing listing)
    {
        if (!_listings.Contains(listing) || !game.Clubs.Contains(listing.From)
            || listing.Player.OnLoan || listing.Player.Loan is not null)
            return false;
        if (listing.IsFreeAgent)
            return _freeAgents.Contains(listing) && !game.Clubs.Any(c => c.Players.Contains(listing.Player));
        if (listing.FromPool)
            return SlotOf(listing.Player) is { Owner: PoolOwner.Market } && !game.Clubs.Any(c => c.Players.Contains(listing.Player));
        if (listing.Seller is { } seller)
            // A380: Der eigene Markt-Platz steht außerhalb des Kaders (Altstände: noch im Kader). A253: keine Mindestbesetzung.
            return game.Managers.Contains(seller) && seller.ClubIndex == listing.From.Index
                && game.Clubs.Where(c => c != listing.From).All(c => !c.Players.Contains(listing.Player));
        return listing.From.Players.Contains(listing.Player) && CanLeave(listing.From, listing.Player)
            && game.Clubs.Where(c => c != listing.From).All(c => !c.Players.Contains(listing.Player))
            && !IsManaged(game, listing.From);
    }

    /// <summary>
    /// Höhe des Angebots würfeln, wenn der Manager den Spieler mit Angebot anklickt. [ORIGINAL] Datei 0x47347–0x47379 (Klickzweig
    /// der Transferliste 0x465F1, Kaderplatz +0x09 Bit 0x80): Wert mit Angebot (0x49D36, Art 0) und danach
    /// <see cref="TransferRules.BidAmountThirds"/>; das Bit fällt nach der Antwort (0x4740B), das Angebot wird also je Angebot
    /// einmal gewürfelt. Ein bereits gewürfeltes Angebot bleibt unverändert und zieht keinen Zufall (A731).
    /// </summary>
    public void RollBid(GameState game, TransferBid bid)
    {
        if (bid.IsRolled || !_bids.Any(open => ReferenceEquals(open, bid)))
            return;
        var random = game.OriginalRandom;
        var withOffer = PlayerValue.Compute(PlayerValue.Inputs(bid.Listing.Player, bid.Listing.From, bid.Buyer),
            PlayerValueKind.Price, (a, b) => TransferRules.Random16(random, a, b));
        bid.Amount = TransferRules.BidAmountThirds(withOffer, random) / 3;
    }

    /// <summary>
    /// Gebot ablehnen. [ORIGINAL] Datei 0x4740B–0x47428: wie beim Annehmen fallen Bit 0x80 und die offene Meldung des Spielers
    /// (0x4B270).
    /// </summary>
    public void Decline(GameState game, TransferBid bid)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (_bids.Remove(bid))
            game.RemoveMessagesOf(bid.Listing.Player);
    }

    /// <summary>Text der Meldung zum Ergebnis.</summary>
    public static string[] Message(TransferResult result) => result switch
    {
        TransferResult.Accepted => ["Ihr Angebot wurde", "angenommen !"],
        TransferResult.Rejected => ["Ihr Angebot", "wurde abgelehnt."],
        TransferResult.NotEnoughMoney => ["Sie haben nicht", "genug Geld !"],
        TransferResult.SquadFull => ["Schon 29 Mann", "im Team."],
        TransferResult.TooManyOwnListings => ["Schon 3 Spieler auf", "dem Transfermarkt."],
        TransferResult.MarketFull => ["Schon 11 Mann auf", "dem Transfermarkt."],
        TransferResult.Unfair => ["Dieser Betrag ist", "nicht erlaubt (unfair) !"],
        TransferResult.AlreadyRejected => ["Angebot wurde", "bereits abgelehnt."],
        TransferResult.Retiring => ["Dieser Spieler hört", "am Saisonende auf."],
        TransferResult.OnlyLoaned => ["Dieser Spieler ist", "nur ausgeliehen."],
        _ => ["Der Transfer", "findet nicht statt."],
    };
}

public sealed partial class GameState
{
    public TransferMarket TransferMarket { get; } = new();
}
