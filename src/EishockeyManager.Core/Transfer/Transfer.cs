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
    /// Poolsatz weiter (Transfer.MarketSlot.cs).
    /// </summary>
    public int SlotGoals { get; init; } = -1;

    /// <summary>Laufzeit +0x0B des Markt-Platzes eines Poolangebots (Transfer.MarketSlot.cs): 0 beim Listen, 0xFF nach dem Saisonende.</summary>
    public int SlotContract { get; internal set; }

    /// <inheritdoc cref="SlotGoals"/>
    public int SlotGames { get; init; } = -1;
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
    /// (<see cref="Club.MaxDressed"/>). [ORIGINAL] 0xF8:0x75 ist die Besitzzählung Datei 0x3CCEB (<see cref="FinanceModule.OwnedPlayers"/>:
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
    /// Steht der Spieler des Eintrags auf einem Poolplatz der Nationalspieler? [ORIGINAL] Datei 0x46BDD: nur der Platz (ab 0xB4) zählt. Ein
    /// Ligaspieler, den der Listenwechsel ins Ausland schickte, gehört nicht dazu (VALLIERE „von FRANKREICH“, `file40_07`).
    /// </summary>
    public bool IsNationalPlayer(TransferListing listing) => SlotOf(listing.Player)?.Index >= PoolLayout.FirstNational;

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
                // Nominierter eines importierten Stands: der Verein steht seit dem Amtsende wieder am Poolplatz (NationalModule.ReturnNominatedClubs).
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
        UpdatedDay = game.Cups.PlayedMatchDays;
        if (_pool.Count > 0)
            RenameFreeSlots(game, game.OriginalRandom);
    }

    internal void Release(Club from, Player player)
    {
        player.SetUnsolicitedOffer(null); // Kaderplatz entfällt samt +0x09 Bit 0x40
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
    internal void Initialize(GameState game, RandomSource random)
    {
        _listings.Clear();
        _bids.Clear();
        UpdatedDay = game.Cups.PlayedMatchDays;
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
    /// <see cref="CompetitionModule.DrawStartDebCup"/> über <paramref name="afterDistribution"/>).
    /// </summary>
    /// <param name="afterDistribution">Schritt zwischen Verteilen und erstem Listenwechsel (Spielstart: DEB-Pokal auslosen).</param>
    internal void OpenStartMarket(GameState game, Action? afterDistribution = null)
    {
        _listings.Clear();
        _bids.Clear();
        UpdatedDay = game.Cups.PlayedMatchDays;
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
            var value = game.Squads.PlayerValueOf(listing.Player, listing.From, PlayerValueKind.Price, random);
            if (!TransferRules.BidRoll(value, random) || game.Transfers.HasOpenMessage(listing.Player))
                continue;
            var index = UnsolicitedOfferRules.Bidder(BidderPlayerStrength(listing), foreign: false, game.Transfers.BidderStrength,
                random, game.Seasons.ClubRecordOrder());
            if (index < 0)
                continue;
            var buyer = game.Clubs.First(c => c.Index == index);
            // [ORIGINAL] Datei 0x07355–0x0736E: Nur die offene Meldung verhindert ein Gebot (0x0734E); ein älteres ohne Meldung (nach einem
            // gescheiterten Kauf oder bei vollem Speicher) ersetzt das neue, Bit 0x80 und Verein +0x16 gibt es je Markt-Platz einmal.
            _bids.RemoveAll(b => b.Listing == listing);
            _bids.Add(new TransferBid(listing, buyer)); // Höhe erst beim Anklicken (RollBid, A731)
            // [ORIGINAL] Datei 0x07372–0x073C2: Meldung Art 1 „<Verein> ist an <Spieler> interessiert.“ über 0x4B2F6 (Aufruf
            // 0x073AB, dieselben Argumente wie beim unaufgeforderten Angebot 0x07ACC) an den Manager am Zug, ihre Nummer in Pool +0x1E.
            game.Finances.NotifyAbout(seller, listing.Player, UnsolicitedOfferRules.MessageText(buyer, listing.Player));
        }
    }

    /// <summary>
    /// Spielerstärke, die 0x059B8 für ein Angebot auf dem Markt misst. [ORIGINAL] Datei 0x0735D–0x07364: Der Tagesablauf übergibt
    /// die Nummer des Markt-Platzes ([bp−2], Platz DGROUP 0x7623 + 0x34 · k) statt der Poolnummer (+0x0F, in si); 0x059B8 liest
    /// damit die Grundwerte +0x15–0x17 des Pooleintrags k (Datei 0x059E2–0x05A34): (Kondition + Technik + Form) / 3 des Pools
    /// (Mitschnitt FILE84 Tag 1 Nr 3715: Satz 15 mit Vereinsstärke gleich der Stärke des Angebots abgelehnt).
    /// </summary>
    internal int BidderPlayerStrength(TransferListing listing) => SlotNumberStrength(_listings.IndexOf(listing), listing.Player);

    /// <summary>
    /// Stärke des Pooleintrags mit der Nummer eines Platzes, wie 0x059B8 sie liest (<see cref="BidderPlayerStrength"/>,
    /// <see cref="TransferModule.RollUnsolicitedOffers"/>). [ORIGINAL] Pooleintrag 0 hat keine Grundwerte (+0x15–0x17 = 0 in allen Ständen): Für den
    /// ersten Platz passt kein Verein, das Original nimmt erst nach mehr als 300 Versuchen den nächsten. [REMAKE] Ohne Pool
    /// (synthetische Spielstände) die Stärke von <paramref name="player"/>.
    /// </summary>
    internal int SlotNumberStrength(int k, Player player)
    {
        if (k == 0 && _pool.Count > 0)
            return 0;
        if (_pool.FirstOrDefault(s => s.Index == k) is not { } slot)
            return player.Strength;
        var p = slot.Player;
        return (p.PoolStrengths.Condition + p.PoolStrengths.Technique + (p.PoolForm ?? p.Form)) / 3;
    }

    /// <summary>
    /// [REMAKE] Simulierte Antwort eines verkaufenden Managers ohne Oberfläche (<see cref="Buy"/>): Anteil des geforderten
    /// Betrags, ab dem er annimmt (Mitte zwischen 85 % und 100 %). Kein Zufall, damit der gemeinsame Strom nur Züge des
    /// Originals trägt.
    /// </summary>
    public const double SimulatedSellerShare = 0.925;

    private static bool IsManaged(GameState game, Club club) => game.Seasons.IsClubManaged(club.Index);

    /// <summary>
    /// „Schon 29 Mann / im Team.“ beim Kauf oder bei der Leihe eines Spielers aus <paramref name="playerClub"/>. [ORIGINAL]
    /// „Kaderplatz anlegen“ Datei 0x42CB1 mit Grenze 0x1D: Ist der Verein des Spielers (Pool +0x1D) nicht der des Managers
    /// (Datei 0x42CF7–0x42D1C), bricht ein Besitz von mehr als 28 Spielern ab (0xF8:0x75 = 0x3CCEB, Datei 0x42D1E–0x42D44,
    /// <see cref="FinanceModule.OwnedPlayers"/>). Steht der Poolsatz schon beim eigenen Verein, entfällt diese Zählung.
    /// [ABWEICHUNG] Mehr als 29 Kaderplätze gibt es im Remake auch dann nicht: Das Original sucht in diesem Fall ohne Grenze einen Platz
    /// (Datei 0x42D55–0x42DA1) und legt den 30. Spieler auf den 30. Platz des Satzes, an der eigenen Regel vorbei. (F089).
    /// </summary>
    public static bool IsSquadFull(GameState game, Manager manager, Club playerClub)
    {
        var club = game.Clubs[manager.ClubIndex];
        return club.Players.Count >= MaxSquad || playerClub != club && game.Finances.OwnedPlayers(manager) >= MaxSquad;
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
    internal void ReleaseBidLocks(RandomSource random)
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
}

public sealed partial class TransferModule
{
    public TransferMarket TransferMarket { get; } = new();
}
