namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Aktionen der Oberfläche an Geld, Posteingang, Jugend, Stadion und Werbung des Managers am Zug
/// (<see cref="GameActions.Finances"/>). Jede Methode ist genau eine Aktion der Session (<see cref="GameSession.Do{T}"/>).
/// </summary>
public readonly struct FinanceActions
{
    private readonly GameSession _session;

    internal FinanceActions(GameSession session) => _session = session;

    /// <summary>Auf das Sparbuch einzahlen (<see cref="FinanceModule.DepositToBank"/>).</summary>
    public void DepositToBank(long amount) => _session.Do(game => game.Finances.DepositToBank(game.ActiveManager, amount));

    /// <summary>Von der Bank abheben oder leihen (<see cref="FinanceModule.WithdrawFromBank"/>).</summary>
    public void WithdrawFromBank(long amount) => _session.Do(game => game.Finances.WithdrawFromBank(game.ActiveManager, amount));

    /// <summary>Einem Mitmanager leihen oder zurückzahlen (<see cref="FinanceModule.PayToManager"/>).</summary>
    public void PayToManager(int manager, long amount) => _session.Do(game => game.Finances.PayToManager(game.CurrentManager, manager, amount));

    /// <summary>Von einem Mitmanager leihen (<see cref="FinanceModule.BorrowFromManager"/>).</summary>
    public void BorrowFromManager(int manager, long amount) =>
        _session.Do(game => game.Finances.BorrowFromManager(game.CurrentManager, manager, amount));

    /// <summary>Aktien kaufen (<see cref="FinanceModule.BuyStock"/>).</summary>
    public void BuyStock(int stock, int count) => _session.Do(game => game.Finances.BuyStock(game.ActiveManager, stock, count));

    /// <summary>Aktien verkaufen (<see cref="FinanceModule.SellStock"/>).</summary>
    public void SellStock(int stock, int count) => _session.Do(game => game.Finances.SellStock(game.ActiveManager, stock, count));

    /// <summary>
    /// Frage im Posteingang beantworten (<see cref="FinanceModule.Answer"/>); <paramref name="index"/> zählt in
    /// <see cref="FinanceModule.Inbox"/>.
    /// </summary>
    public void AnswerMessage(int index, bool yes) =>
        _session.Do(game => game.Finances.Answer(game.ActiveManager, game.Finances.Inbox(game.ActiveManager)[index], yes));

    /// <summary>Förderung einer Jugendmannschaft setzen (<see cref="FinanceModule.SetYouthFunding"/>).</summary>
    public void SetYouthFunding(YouthTeamKind kind, long amount) =>
        _session.Do(game => game.Finances.SetYouthFunding(game.ActiveManager, kind, amount));

    /// <summary>Förderung einer Jugendmannschaft um einen Schritt ändern (<see cref="FinanceModule.StepYouthFunding"/>).</summary>
    public void StepYouthFunding(YouthTeamKind kind, bool up) =>
        _session.Do(game => game.Finances.StepYouthFunding(game.ActiveManager, kind, up));

    /// <summary>Eintrittspreis setzen (<see cref="Stadium.TicketPrice"/>).</summary>
    public void SetTicketPrice(int price) => _session.Do(game => game.Finance(game.ActiveManager).Stadium.TicketPrice = price);

    /// <summary>Angebot der Baufirma einholen (<see cref="FinanceModule.QuoteConstruction"/>).</summary>
    public StadiumQuote? QuoteConstruction(StadiumProject project, StadiumFeature feature, int target) =>
        _session.Do(game => game.Finances.QuoteConstruction(game.ActiveManager, project, feature, target));

    /// <summary>Angebot der Baufirma beantworten (<see cref="FinanceModule.AnswerConstruction"/>).</summary>
    public void AnswerConstruction(StadiumQuote quote, bool accept) =>
        _session.Do(game => game.Finances.AnswerConstruction(game.ActiveManager, quote, accept));

    /// <summary>Werbeangebot annehmen (<see cref="FinanceModule.AcceptOffer"/>).</summary>
    public void AcceptOffer(AdSlot slot, int sponsor) => _session.Do(game => game.Finances.AcceptOffer(game.ActiveManager, slot, sponsor));

    /// <summary>Über den abgelaufenen Vertrag einer Werbefläche verhandeln (<see cref="FinanceModule.OpenRenewal"/>).</summary>
    public RenewalOutcome OpenRenewal(AdSlot slot) => _session.Do(game =>
        game.Finances.Ads(game.ActiveManager).ContractAt(slot) is { } contract
            ? game.Finances.OpenRenewal(game.ActiveManager, contract)
            : RenewalOutcome.None);

    /// <summary>Verlängerung des Vertrags einer Werbefläche beantworten (<see cref="FinanceModule.AnswerRenewal"/>).</summary>
    public void AnswerRenewal(AdSlot slot, bool yes) => _session.Do(game =>
    {
        if (game.Finances.Ads(game.ActiveManager).ContractAt(slot) is { } contract)
            game.Finances.AnswerRenewal(game.ActiveManager, contract, yes);
    });
}
