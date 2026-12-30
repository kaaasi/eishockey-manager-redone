using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Kauf, Gebote, Zuschlag und Meldungen des Transfermarkts.</summary>
public sealed partial class TransferMarket
{
    /// <summary>
    /// Kauf (<paramref name="loan"/> = false) bzw. Leihe eines Spielers zum gebotenen Betrag. Vom Computermarkt nach
    /// <see cref="TransferRules.Accepts"/> (Listenpreis, bei Leihe / 3), abgelehnt → Sperre <see cref="TransferListing.RejectedBy"/>
    /// (0x472F4); wie im Original fällt die Annahme vor der Geldprüfung (0x472C8 vor 0x474F0), der volle Kader zuletzt (<see cref="Close"/>). Von einem anderen Manager
    /// erst die Geldprüfung, dann die Unfair-Grenze <see cref="TransferRules.IsFair"/> auf dem frischen Wert (0x474F0 vor
    /// 0x47546). [REMAKE] Ohne Oberfläche ersetzt eine simulierte Antwort die Frage an den verkaufenden Manager
    /// (Original 0x47655–0x47743, im Remake <see cref="AnswerSeller"/>): angenommen ab <see cref="SimulatedSellerShare"/> des
    /// geforderten Betrags, ohne Zufall (die Antwort eines Managers zieht im Original nicht); abgelehnt sperrt wie „Nein !“.
    /// Vertragslose Spieler (Ablöse 0) kommen immer.
    /// </summary>
    internal TransferResult Buy(GameState game, Manager manager, TransferListing listing, long offer, bool loan)
    {
        var result = Bid(game, manager, listing, offer, loan, out var purchase);
        // Ohne Oberfläche: „Mach' ich!“ ohne Eingaben – der Vertrag des neuen Kaderplatzes steht (Datei 0x4AB66).
        if (purchase is not null && Sign(game, purchase, purchase.Fields, insured: false, out _) != NegotiationResult.Accepted)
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
    internal TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase) => Bid(game, manager, listing, offer, loan, out purchase, out _);

    /// <summary>
    /// Wie <see cref="Bid(GameState, Manager, TransferListing, long, bool, out TransferPurchase?)"/>; nach einer Leihe vom
    /// Computermarkt liefert <paramref name="subsidy"/> den gewürfelten Sponsorzuschuss (Datei 0x47A34), den die Oberfläche
    /// erfragt (<see cref="TransferModule.AcceptSponsorSubsidy"/>).
    /// </summary>
    internal TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy) =>
        Bid(game, manager, listing, offer, loan, askSeller: false, out purchase, out subsidy, out _);

    /// <summary>
    /// Gebot aus der Oberfläche: wie <see cref="Bid(GameState, Manager, TransferListing, long, bool, out TransferPurchase?, out SponsorSubsidyOffer?)"/>,
    /// aber bei einem verkaufenden Manager <see cref="TransferResult.SellerAsked"/> mit der Frage <paramref name="question"/>
    /// statt der simulierten Antwort (Datei 0x47655–0x47743, A258).
    /// </summary>
    internal TransferResult Bid(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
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
            || loan && listing.IsFreeAgent)
            return TransferResult.Impossible;
        var club = game.Clubs[manager.ClubIndex];
        if (offer < 0 || offer == 0 && !listing.IsFreeAgent)
            return TransferResult.Unfair;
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
            var value = game.Squads.PlayerValueOf(listing.Player, listing.From, PlayerValueKind.Price, game.OriginalRandom);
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

    /// <summary>
    /// Angenommenes Gebot: Kauf mit offenem Vertrag (<paramref name="purchase"/>) bzw. Leihe abgeschlossen. [ORIGINAL] Erst hier prüft 0x42CB1
    /// den Kader (Datei 0x477E7, „Schon 29 Mann im Team.“), also nach der Annahme durch Spieler oder Manager und nach der Geldprüfung, vor
    /// den Würfen des neuen Platzes. Danach folgen weder Sperre noch „Der Transfer findet nicht statt.“ (0x4784C, 0x47A42).
    /// </summary>
    private TransferResult Close(GameState game, Manager manager, TransferListing listing, long offer, bool loan,
        out TransferPurchase? purchase, out SponsorSubsidyOffer? subsidy)
    {
        purchase = null;
        subsidy = null;
        if (IsSquadFull(game, manager, listing.From))
            return TransferResult.SquadFull;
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
        var lastImage = LastMarketSlotImage(game); // Markt-Platz 10 vor dem neuen Kaderplatz (SquadResidue.cs)
        var start = newSlot ?? SquadSlotRules.Roll(game.OriginalRandom);
        var loanSalary = loan ? Contracts.LoanSalary(game, manager, listing.Player, game.OriginalRandom) : 0;
        if (!loan)
            listing.Player.ApplyNewSlot(start, fromManager: listing.Seller is not null);
        game.Book(manager, FinanceCategory.Transfers, -offer);
        if (listing.Seller is { } seller)
            game.Book(seller, FinanceCategory.Transfers, offer);
        Move(game, listing, game.Clubs[manager.ClubIndex], loan, managerSquad: true, lastImage);
        if (loan)
            listing.Player.SetMonthlySalary(loanSalary);
        // [ORIGINAL] Datei 0x4781B–0x47833: +0x2C des neuen Kaderplatzes = Gebot (Kauf und Leihe), Bit 31 bleibt.
        listing.Player.SetPurchasePrice(offer);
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
        SetPoolClub(p, to);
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

        p.SetUnsolicitedOffer(null); // Kaderplatz entfällt samt +0x09 Bit 0x40
        game.Transfers.DropOpenMessage(p); // [ORIGINAL] mit dem Markt-Platz fällt die offene Meldung (0x425B6, Datei 0x42617–0x42635)
        var agreement = loan ? new PlayerLoan(from, p.ContractYears, p.MonthlySalary, p.Insured, FromMarket: listing.Seller is null) : null;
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
    internal TransferResult Offer(GameState game, Manager manager, Player player)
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
        InsertListing(new TransferListing // nach Spielerart (0x42CB1, Transfer.MarketSlot.cs)
        {
            Player = player,
            From = club,
            Price = player.PurchasePrice > 0 ? player.PurchasePrice : Price(player),
            Seller = manager,
            ListedDay = game.Cups.PlayedMatchDays,
        });
        // [ORIGINAL] 0x425B6 löscht beim Freigeben des Kaderplatzes die offene Meldung (Pool +0x1E, Datei 0x42617–0x42635); der Platz auf dem
        // Markt behält sein +0x18. Eine stehen gebliebene Meldung verhinderte sonst jedes Gebot (0x0734E).
        game.Transfers.DropOpenMessage(player);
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
    /// Datei 0x47954). [ABWEICHUNG] Bei 29 Spielern bleibt er mit „Schon 29 Mann“ auf dem Markt (<see cref="TransferResult.SquadFull"/>); im
    /// Original steht danach ein 30. im Kader (<see cref="IsSquadFull"/>).
    /// Altstände (vor A380 noch im Kader) verlieren nur den Markt-Platz.
    /// </summary>
    internal TransferResult Withdraw(TransferListing listing, GameState? game = null)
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
    internal TransferResult Accept(GameState game, TransferBid bid)
    {
        // TransferBid ist ein record: Wertgleichheit reicht nicht als Nachweis eines offenen Gebots.
        if (!_bids.Any(open => ReferenceEquals(open, bid)))
            return TransferResult.Impossible;
        RollBid(game, bid); // [REMAKE] Aufrufer ohne Anklicken (Tests, Werkzeuge): Wurf erst hier
        // [ORIGINAL] Datei 0x4740B–0x47428: nach der Antwort im Angebotsfenster Bit 0x80 aus und offene Meldung weg (0x4B270).
        game.Transfers.DropOpenMessage(bid.Listing.Player);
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
        game.Transfers.StrengthenBuyer(bid.Buyer, bid.Listing.Player);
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
    internal void RollBid(GameState game, TransferBid bid)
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
    internal void Decline(GameState game, TransferBid bid)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (_bids.Remove(bid))
            game.Transfers.DropOpenMessage(bid.Listing.Player);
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
