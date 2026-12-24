namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche am Transfermarkt und an Verträgen mit Vereinswechsel (<see cref="GameActions.Transfers"/>). Jede
/// Methode ist genau eine Aktion der Session (<see cref="GameSession.Do{T}"/>) für den Manager am Zug. Übergebene Verweise löst sie im
/// laufenden Spielstand neu auf (<see cref="TransferReferences"/>); was es dort nicht gibt, geht unverändert an den Spielkern, der es abweist.
/// </summary>
public readonly struct TransferActions
{
    private readonly GameSession _session;

    internal TransferActions(GameSession session) => _session = session;

    /// <summary>Gebot auf den eigenen Spieler anklicken (<see cref="TransferMarket.RollBid"/>).</summary>
    public void RollBid(TransferBid bid) => _session.Do(game => game.Transfers.TransferMarket.RollBid(game, game.Find(bid) ?? bid));

    /// <summary>Gebot annehmen (<see cref="TransferMarket.Accept"/>).</summary>
    public TransferResult AcceptBid(TransferBid bid) =>
        _session.Do(game => game.Transfers.TransferMarket.Accept(game, game.Find(bid) ?? bid));

    /// <summary>Gebot ablehnen (<see cref="TransferMarket.Decline"/>).</summary>
    public void DeclineBid(TransferBid bid) => _session.Do(game => game.Transfers.TransferMarket.Decline(game, game.Find(bid) ?? bid));

    /// <summary>Eigenen Spieler auf den Markt setzen (<see cref="TransferMarket.Offer"/>).</summary>
    public TransferResult Offer(Player player) =>
        _session.Do(game => game.Transfers.TransferMarket.Offer(game, game.ActiveManager, game.Current(player)));

    /// <summary>Eigenen Spieler vom Markt nehmen (<see cref="TransferMarket.Withdraw"/>).</summary>
    public TransferResult Withdraw(TransferListing listing) =>
        _session.Do(game => game.Transfers.TransferMarket.Withdraw(game.Find(listing) ?? listing, game));

    /// <summary>
    /// Kauf- oder Leihgebot auf einen Eintrag (<see cref="TransferMarket.Bid(GameState, Manager, TransferListing, long, bool, out TransferPurchase?, out SponsorSubsidyOffer?, out SellerQuestion?)"/>).
    /// </summary>
    public (TransferResult Result, TransferPurchase? Purchase, SponsorSubsidyOffer? Subsidy, SellerQuestion? Question) Bid(
        TransferListing listing, long amount, bool loan) => _session.Do(game =>
    {
        var result = game.Transfers.TransferMarket.Bid(game, game.ActiveManager, game.Find(listing) ?? listing, amount, loan,
            out var purchase, out var subsidy, out var question);
        return (result, purchase, subsidy, question);
    });

    /// <summary>Antwort des verkaufenden Managers (<see cref="TransferMarket.AnswerSeller"/>).</summary>
    public (TransferResult Result, TransferPurchase? Purchase, SponsorSubsidyOffer? Subsidy) AnswerSeller(SellerQuestion question,
        bool accept) => _session.Do(game =>
    {
        var result = game.Transfers.TransferMarket.AnswerSeller(game, game.Find(question) ?? question, accept, out var purchase,
            out var subsidy);
        return (result, purchase, subsidy);
    });

    /// <summary>
    /// Vertrag nach einem angenommenen Kauf (<see cref="TransferMarket.Sign(GameState, TransferPurchase, int, int, bool, bool, out SponsorSubsidyOffer?)"/>).
    /// </summary>
    public (NegotiationResult Result, SponsorSubsidyOffer? Subsidy) Sign(TransferPurchase purchase, int years, int salary, bool insured,
        bool demandFilled) => _session.Do(game =>
    {
        var result = game.Transfers.TransferMarket.Sign(game, game.Find(purchase) ?? purchase, years, salary, insured, demandFilled,
            out var subsidy);
        return (result, subsidy);
    });

    /// <summary>Sponsorzuschuss annehmen (<see cref="TransferModule.AcceptSponsorSubsidy"/>).</summary>
    public void AcceptSponsorSubsidy(SponsorSubsidyOffer offer) =>
        _session.Do(game => game.Transfers.AcceptSponsorSubsidy(game.Find(offer) ?? offer));

    /// <summary>Unaufgefordertes Angebot für einen Spieler öffnen (<see cref="TransferModule.OpenUnsolicitedOffer"/>).</summary>
    public UnsolicitedOffer? OpenUnsolicitedOffer(Player player) =>
        _session.Do(game => game.Transfers.OpenUnsolicitedOffer(game.ActiveManager, game.Current(player)));

    /// <summary>Unaufgefordertes Angebot annehmen (<see cref="TransferModule.AcceptUnsolicitedOffer"/>).</summary>
    public TransferResult AcceptUnsolicitedOffer(UnsolicitedOffer offer) =>
        _session.Do(game => game.Transfers.AcceptUnsolicitedOffer(game.Find(offer) ?? offer));

    /// <summary>Talentsuche beauftragen (<see cref="TalentScout.Search"/>).</summary>
    public TalentSearchStart SearchTalent() => _session.Do(game => TalentScout.Search(game, game.ActiveManager));

    /// <summary>
    /// Verhandlung am Saisonende (<see cref="TransferModule.NegotiateRenewal"/>) für den Manager mit Nummer <paramref name="manager"/>.
    /// </summary>
    public (NegotiationResult Result, ContractRenewal Outcome)? NegotiateRenewal(int manager, Player player, int years, int salary,
        bool insured, bool demandFilled) => _session.Do(game =>
        game.Transfers.NegotiateRenewal(game.Managers[manager], game.Current(player), years, salary, insured, demandFilled));

    /// <summary>„Abbruch“ in der Verhandlung am Saisonende (<see cref="TransferModule.CancelRenewal"/>).</summary>
    public ContractRenewal? CancelRenewal(int manager, Player player) =>
        _session.Do(game => game.Transfers.CancelRenewal(game.Managers[manager], game.Current(player)));
}
