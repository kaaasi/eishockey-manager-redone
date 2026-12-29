namespace EishockeyManager.Core;

/// <summary>
/// Unaufgeforderte Angebote für Spieler im Kader eines Managers (Kaderplatz +0x09 Bit 0x40, Verein in +0x16) und das
/// Angebotsfenster 0x491F9 (auch für Angebote zu Spielern auf dem Markt, Bit 0x80)..
/// Beträge in Drittel-DM wie <see cref="TransferRules"/>; Fundstellen in <c>docs/transfer.md</c>.
/// </summary>
public static class UnsolicitedOfferRules
{
    /// <summary>Erster Verein der Europapokal-Gegner (Index &gt; 0x3F): höheres Angebot, Spieler verlässt die Liga.</summary>
    public const int FirstForeignClub = 0x40;

    /// <summary>
    /// [ORIGINAL] Meldung „$ ist an $^interessiert.^“ (Datei 0x19787): Verein und Spieler in der ersten Zeile, „interessiert.“ in
    /// der zweiten (`file37a_1`: „EC HEDOS MÜNCHEN ist an SCHIFFL“ / „interessiert.“; B07, Trennung an „^“).
    /// </summary>
    public static string[] MessageText(Club buyer, Player player) => [$"{buyer.Name} ist an {player.Name}", "interessiert."];

    /// <summary>
    /// Tageswurf je Kaderplatz. [ORIGINAL] Datei 0x079DE–0x07A54 (Schalter DGROUP 0x4860 = 0): w = Wert(Preis) / 10000;
    /// random(0, 200) &lt; w, dann random(0, 450) = 0. Der zweite Wurf fällt nur nach dem ersten.
    /// </summary>
    internal static bool Roll(int valueThirds, RandomSource random) =>
        TransferRules.Random16(random, 0, 200) < valueThirds / 10000 && TransferRules.Random16(random, 0, 450) == 0;

    /// <summary>
    /// Bietet ein Europapokal-Gegner? [ORIGINAL] Datei 0x07A61–0x07A7E: w &gt; 90 und random(0, 10) = 0 (der Wurf nur bei w &gt; 90).
    /// </summary>
    internal static bool Foreign(int valueThirds, RandomSource random) =>
        valueThirds / 10000 > 90 && TransferRules.Random16(random, 0, 10) == 0;

    /// <summary>
    /// Höhe des Angebots, gewürfelt beim Anklicken. [ORIGINAL] Datei 0x46E0E–0x46E84: V = Wert(Preis);
    /// V · random(87, 125) bzw. bei einem Verein &gt; 0x3F V · random(112, 155), / 30000 · 300 (also volle 100 DM).
    /// </summary>
    internal static int AmountThirds(int valueThirds, bool foreignBuyer, RandomSource random)
    {
        var factor = foreignBuyer ? TransferRules.Random16(random, 112, 155) : TransferRules.Random16(random, 87, 125);
        return unchecked(valueThirds * factor) / 30000 * 300;
    }

    /// <summary>
    /// Ablösesumme im Angebotsfenster bei einem Angebot für einen Spieler auf dem Markt. [ORIGINAL] Datei 0x49332–0x49371
    /// (Argument 4 = 0, Aufruf 0x473FF): Angebot − Angebot / 7 · Restlaufzeit (+0x0B); der Rest wird gutgeschrieben. Beim
    /// unaufgeforderten Angebot (Argument 1, Aufruf 0x46EA5) bleibt der Betrag, die Zeile zeigt „keine“.
    /// </summary>
    public static int MarketTransferFeeThirds(int offerThirds, int contractYears) =>
        offerThirds - offerThirds / 7 * contractYears;

    /// <summary>
    /// Bietender Verein. [ORIGINAL] Datei 0x059B8 (0x238:0x1838): Bereich 0 … 42, bei einem Europapokal-Gegner 64 … 149;
    /// Spielerstärke s = (Grundstärken +0x15 + +0x16 + +0x17) / 3; Schleife: Verein c = random(Bereich); Managerverein
    /// (+0x16 ≠ 0) → neuer Versuch ohne zweiten Wurf; Vereinsstärke = (Kondition + Technik von Abwehr und Sturm + 100) / 6
    /// (Felder 0x18–0x1B); nach mehr als 300 Versuchen angenommen, sonst wenn |Vereinsstärke − s| &lt; random(2, 10 · t) mit
    /// t = 1, ab Versuch 100 t = 2, ab 200 t = 3.
    /// Das Original übergibt die Nummer des Kaderplatzes statt der Poolnummer (Datei 0x07A81), misst also die Grundstärken eines fremden
    /// Pooleintrags (<see cref="TransferMarket.SlotNumberStrength"/>; Mitschnitt FILE73 TAG02 Nr 30879: Verein 30 angenommen).
    /// Ohne passenden Verein im Bereich (synthetische Spielstände) liefert das Remake nach 10.000 Versuchen −1.
    /// [ORIGINAL] Der Wurf ist eine Satznummer (Vereinssatz DGROUP 0x9657 + 0x3D · Satz): Mit <paramref name="recordOrder"/>
    /// (<see cref="SeasonModule.ClubRecordOrder"/>) wird sie auf den Verein dieses Satzes abgebildet – nach der Ligamischung ist
    /// das nicht der Verein mit diesem Index (Mitschnitt FILE84 Tag 1 Nr 3700: Satz 3 = KÖLNER EC, Managerverein, kein zweiter
    /// Wurf). Ohne Liste gilt Satz = Vereinsindex.
    /// </summary>
    internal static int Bidder(int playerStrength, bool foreign, Func<int, int?> clubStrength, RandomSource random,
        IReadOnlyList<int>? recordOrder = null)
    {
        var (lo, hi) = foreign ? (FirstForeignClub, 149) : (0, 42);
        var tolerance = 1;
        for (var attempt = 0; attempt < 10_000; )
        {
            var club = TransferRules.Random16(random, lo, hi);
            if (recordOrder is not null && club < recordOrder.Count)
                club = recordOrder[club];
            if (clubStrength(club) is { } strength
                && (attempt > 300 || Math.Abs(strength - playerStrength) < TransferRules.Random16(random, 2, tolerance * 10)))
                return club;
            attempt++;
            if (attempt == 100)
                tolerance = 2;
            if (attempt == 200)
                tolerance = 3;
        }
        return -1;
    }

    /// <summary>Vereinsstärke im Sinne von 0x059B8: (Kondition und Technik von Abwehr und Sturm + 100) / 6.</summary>
    public static int ClubStrength(Club club)
    {
        var v = club.Strength;
        var t = club.TeamValues;
        var sum = 4 * v + (t?.DefenseCondition ?? 0) + (t?.AttackCondition ?? 0) + (t?.DefenseTechnique ?? 0)
            + (t?.AttackTechnique ?? 0);
        return (sum + 100) / 6;
    }
}

/// <summary>Offenes Angebotsfenster eines unaufgeforderten Angebots (Bit 0x40 ist beim Öffnen schon gelöscht).</summary>
public sealed record UnsolicitedOffer(Manager Manager, Player Player, Club Buyer, long Amount);

public sealed partial class TransferModule
{
    /// <summary>Offene Meldung zum Spieler (Pool +0x1E ≠ 0, <see cref="FinanceModule.HasMessageAbout"/>)?</summary>
    internal bool HasOpenMessage(Player player) => _game.Finances.HasMessageAbout(player);

    /// <summary>Offene Meldung des Spielers löschen (0x4B270, <see cref="FinanceModule.RemoveMessagesOf"/>).</summary>
    internal void DropOpenMessage(Player player) => _game.Finances.RemoveMessagesOf(player);

    /// <summary>
    /// Am Takttag im Lauf jedes Managers (Tagesablauf 0x07169, Datei 0x07972–0x07AEF): bis zum Saisonende (Tageszähler &lt; 233)
    /// je Kaderplatz ohne Leihe (+0x0C) und ohne Rücktritt (+0x18 Bit 0x80) der Wurf <see cref="UnsolicitedOfferRules.Roll"/>;
    /// ohne offene Meldung des Spielers (Pool +0x1E) → +0x09 |= 0x40, Verein nach <see cref="UnsolicitedOfferRules.Bidder"/>
    /// und die Meldung „… ist an … interessiert.“ (0x14CF:0x39, Vorlage DGROUP 0x29B7).
    /// Offene Meldung (<see cref="FinanceModule.HasMessageAbout"/>) ist jede zu diesem Spieler, auch die zu seinem Verlängerungsangebot;
    /// passte sie nicht mehr in den vollen Speicher, ist +0x1E = 0 und ein neues Angebot ersetzt das alte. Rücktritt = Ankündigung
    /// <see cref="ContractNotice.Retiring"/>.
    /// [ORIGINAL] (A248, A726): Würfe aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/> – zweite Schleife
    /// über die Kaderplätze des Managers nach den Verträgen (Datei 0x07996–0x07AEF: Wert 0x079EC, random 0x07A1E, 0x07A34, 0x07A6E,
    /// Verein 0x07A85), gerufen aus <see cref="AnnounceContractEnds"/>. Der Verfall offener Angebote liegt in der ersten Schleife
    /// (<see cref="ExpireUnsolicitedOffer"/>).
    /// mit <paramref name="only"/> nur die Kaderplätze dieses Managers (0x07169 je Manager).
    /// </summary>
    internal void RollUnsolicitedOffers(Manager? only = null)
    {
        if (AfterSeasonEnd)
            return;
        foreach (var manager in _game.Seasons.ActiveManagers.Where(m => only is null || m == only))
        {
            var club = _game.Clubs[manager.ClubIndex];
            var slots = club.Players.ToArray(); // Kaderplatz = Stelle (Datei 0x07996–0x079AB)
            for (var k = 0; k < slots.Length; k++)
            {
                var p = slots[k];
                if (p.OnLoan || p.Notice == ContractNotice.Retiring)
                    continue;
                var value = _game.Squads.PlayerValueOf(p, club, PlayerValueKind.Price, _game.OriginalRandom, manager.Level);
                if (!UnsolicitedOfferRules.Roll(value, _game.OriginalRandom) || HasOpenMessage(p))
                    continue;
                var foreign = UnsolicitedOfferRules.Foreign(value, _game.OriginalRandom);
                var buyer = UnsolicitedOfferRules.Bidder(TransferMarket.SlotNumberStrength(k, p), foreign, BidderStrength,
                    _game.OriginalRandom, _game.Seasons.ClubRecordOrder());
                if (buyer < 0)
                    continue;
                var bidder = _game.Clubs.First(c => c.Index == buyer);
                p.SetUnsolicitedOffer(bidder);
                foreach (var m in _game.Managers.Where(m => m.ClubIndex == club.Index && !m.Dismissed))
                    _game.Finances.NotifyAbout(m, p, UnsolicitedOfferRules.MessageText(bidder, p));
            }
        }
    }

    /// <summary>
    /// Verfall eines offenen unaufgeforderten Angebots im Tagesablauf. [ORIGINAL] Datei 0x07626–0x07673: random(0, 3) fällt für
    /// jeden Kaderplatz (0x0762D); nur bei 0 und offenem Angebot (+0x09 &gt; 0x1F, Meldung Pool +0x1E) werden +0x09 Bit 0x40 und
    /// die Meldung gelöscht (0x4B270). (A248): Wurf aus <see cref="GameState.OriginalRandom"/>, auch ohne offenes Angebot.
    /// [ABWEICHUNG] Das Angebot verfällt auch ohne Meldung (voller Nachrichtenspeicher); im Original bliebe es dann ungesehen stehen, bis ein
    /// neues es ersetzt oder die Saison endet (Datei 0x07654).
    /// </summary>
    private void ExpireUnsolicitedOffer(Player p)
    {
        if (TransferRules.Random16(_game.OriginalRandom, 0, 3) != 0 || p.UnsolicitedOffer is null)
            return;
        p.SetUnsolicitedOffer(null);
        DropOpenMessage(p);
    }

    /// <summary>Stärke eines Vereins für <see cref="UnsolicitedOfferRules.Bidder"/>; null = Managerverein bzw. unbekannt.</summary>
    internal int? BidderStrength(int index) =>
        _game.Seasons.IsClubManaged(index) || _game.Clubs.FirstOrDefault(c => c.Index == index) is not { } club
            ? null
            : UnsolicitedOfferRules.ClubStrength(club);

    /// <summary>
    /// Anklicken eines Spielers mit Angebot im eigenen Kader der Transferliste. [ORIGINAL] Datei 0x46E04–0x46ED2: Höhe nach
    /// <see cref="UnsolicitedOfferRules.AmountThirds"/>, Bit 0x40 und die Meldung werden vor der Antwort gelöscht – das Angebot
    /// verfällt also auch bei „Behalten“. Liefert null ohne Angebot. [ORIGINAL]: Wert(Preis) und
    /// Faktor (Datei 0x46E0E–0x46E84) aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/> (vorher ContractRandom).
    /// </summary>
    internal UnsolicitedOffer? OpenUnsolicitedOffer(Manager manager, Player player)
    {
        var club = _game.Clubs[manager.ClubIndex];
        if (player.UnsolicitedOffer is not { } buyer || !club.Players.Contains(player))
            return null;
        player.SetUnsolicitedOffer(null);
        DropOpenMessage(player);
        var value = _game.Squads.PlayerValueOf(player, club, PlayerValueKind.Price, _game.OriginalRandom, manager.Level);
        var amount = UnsolicitedOfferRules.AmountThirds(value, buyer.Index >= UnsolicitedOfferRules.FirstForeignClub,
            _game.OriginalRandom) / 3;
        return new UnsolicitedOffer(manager, player, buyer, amount);
    }

    /// <summary>
    /// „Verkaufen“ im Angebotsfenster. [ORIGINAL] Datei 0x46F3C–0x46FCF: Konto + Angebot (ohne Abzug), Kaderplatz entfernt
    /// (0x108:0x48), Pool +0x1D = Verein; bei Verein &lt; 0x40 steigen dessen Teamwerte (0x18:0x175C = Datei 0x058DC,
    /// <see cref="StrengthenBuyer"/>); danach Besitzer 6 (Pool).
    /// [REMAKE] Ein voller Computerkader bzw. ein Europapokal-Gegner gibt den Spieler in den Pool der Vertragslosen.
    /// </summary>
    internal TransferResult AcceptUnsolicitedOffer(UnsolicitedOffer offer)
    {
        var club = _game.Clubs[offer.Manager.ClubIndex];
        var p = offer.Player;
        if (!_game.Managers.Contains(offer.Manager) || !club.Players.Contains(p) || p.OnLoan)
            return TransferResult.Impossible;
        if (TransferMarket.ListingOf(p) is { } listing)
            TransferMarket.Unlist(listing, _game); // Altstand vor A380: Spieler noch im Kader
        _game.Book(offer.Manager, FinanceCategory.Transfers, offer.Amount);
        club.RemovePlayer(p);
        p.SetUnsolicitedOffer(null);
        DropOpenMessage(p);
        var buyer = offer.Buyer;
        TransferMarket.SetPoolClub(p, buyer);
        if (buyer.Index < UnsolicitedOfferRules.FirstForeignClub)
            StrengthenBuyer(buyer, p);
        if (buyer.Index < UnsolicitedOfferRules.FirstForeignClub && !TransferMarket.IsNationalTeam(buyer)
            && buyer.Players.Count < PlayerFactory.MaxNumber && !_game.Seasons.IsClubManaged(buyer.Index))
            PlayerFactory.Join(buyer, p, SquadSetup.StartContractYears, loan: false, managerSquad: false);
        else
            TransferMarket.Release(club, p);
        return TransferResult.Accepted;
    }
}

/// <summary>
/// Offene Frage an einen verkaufenden Manager (A258). [ORIGINAL] Datei 0x47655–0x47743: Text
/// DGROUP 0xD98 „Nehmen Sie das Angebot (“ + Betrag + 0x14D5 „ DM)“, Zeile 2 0xD9C „für “ + Name + 0xDA0 „ an ?“, Knöpfe
/// 0x12D5 „Na gut.“ / 0x12D9 „Nein !“, Meldung/Frage 0x4C246 (Stub 0x120:0x7A) an den Besitzer des Spielers (Pool +0x1A).
/// </summary>
/// <param name="Listing">Markt-Eintrag des Verkäufers.</param>
/// <param name="Buyer">Bietender Manager.</param>
/// <param name="Seller">Gefragter Manager.</param>
/// <param name="Offer">Gebot in DM (Ablöse bzw. Leihgebühr).</param>
/// <param name="Loan">Leihe statt Kauf.</param>
public sealed record SellerQuestion(TransferListing Listing, Manager Buyer, Manager Seller, long Offer, bool Loan);

public sealed partial class TransferMarket
{
    /// <summary>
    /// Antwort des verkaufenden Managers auf <paramref name="question"/>. [ORIGINAL] „Na gut.“ (Datei 0x4774A): angenommen, weiter
    /// wie beim Computermarkt (Kaderplatz 0x477E7, Verhandlung, Geld). „Nein !“: Meldung DGROUP 0x1209 und Sperre des Markt-Platzes
    /// für den Bieter (0x47AC8–0x47ADD). [APPROX] Zwischen Frage und Antwort prüft das Remake Eintrag, Kader und Geld erneut (im
    /// Original ändert sich dazwischen nichts).
    /// </summary>
    internal TransferResult AnswerSeller(GameState game, SellerQuestion question, bool accept, out TransferPurchase? purchase,
        out SponsorSubsidyOffer? subsidy)
    {
        purchase = null;
        subsidy = null;
        var (listing, buyer) = (question.Listing, question.Buyer);
        if (!game.Managers.Contains(buyer) || !_listings.Contains(listing) || listing.Seller != question.Seller
            || !IsCurrentListing(game, listing))
            return TransferResult.Impossible;
        if (!accept)
        {
            Lock(game, listing, buyer);
            return TransferResult.Rejected;
        }
        if (question.Offer > buyer.Money)
            return TransferResult.NotEnoughMoney;
        return Close(game, buyer, listing, question.Offer, question.Loan, out purchase, out subsidy);
    }
}
