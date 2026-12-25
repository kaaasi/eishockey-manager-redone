using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="FinanceActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogFinanzenTests
{
    private static Manager Me(GameState game) => game.ActiveManager;

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.DepositToBank))]
    public void DepositToBank() => SameAsKernel(() => Game(), game => game.Finances.DepositToBank(Me(game), 12_000),
        actions => actions.Finances.DepositToBank(12_000));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.WithdrawFromBank))]
    public void WithdrawFromBank() => SameAsKernel(() => Game(), game => game.Finances.WithdrawFromBank(Me(game), 12_000),
        actions => actions.Finances.WithdrawFromBank(12_000));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.PayToManager))]
    public void PayToManager() => SameAsKernel(() => Game(), game => game.Finances.PayToManager(0, 1, 12_000),
        actions => actions.Finances.PayToManager(1, 12_000));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.BorrowFromManager))]
    public void BorrowFromManager() => SameAsKernel(() => Game(), game => game.Finances.BorrowFromManager(0, 1, 12_000),
        actions => actions.Finances.BorrowFromManager(1, 12_000));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.BuyStock))]
    public void BuyStock() => SameAsKernel(() => Game(), game => game.Finances.BuyStock(Me(game), 2, 7), actions => actions.Finances.BuyStock(2, 7));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.SellStock))]
    public void SellStock() => SameAsKernel(() =>
    {
        var game = Game();
        Assert.Equal(7, game.Finances.BuyStock(Me(game), 2, 7));
        return game;
    }, game => game.Finances.SellStock(Me(game), 2, 5), actions => actions.Finances.SellStock(2, 5));

    /// <summary>Kreditanfrage zwischen zwei anderen Nachrichten: Ja leiht das Geld, Nein erledigt nur die Frage.</summary>
    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.AnswerMessage))]
    public void AnswerMessage()
    {
        static GameState Asked()
        {
            var game = Game();
            game.Finance(Me(game)).WritableInbox.Clear();
            game.Finances.Notify(Me(game), "Erste");
            Assert.NotNull(game.Finances.RequestLoan(borrower: 1, lender: 0, 9_000));
            game.Finances.Notify(Me(game), "Dritte");
            return game;
        }
        foreach (var yes in new[] { true, false })
            SameAsKernel(Asked, game => Assert.True(game.Finances.Answer(Me(game), game.Finances.Inbox(Me(game)).Single(m => m.IsQuestion), yes)),
                actions => actions.Finances.AnswerMessage(1, yes));
    }

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.SetYouthFunding))]
    public void SetYouthFunding() => SameAsKernel(() => Game(),
        game => game.Finances.SetYouthFunding(Me(game), YouthTeamKind.Jugend, YouthTeam.FundingStep(YouthTeamKind.Jugend) * 3),
        actions => actions.Finances.SetYouthFunding(YouthTeamKind.Jugend, YouthTeam.FundingStep(YouthTeamKind.Jugend) * 3));

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.StepYouthFunding))]
    public void StepYouthFunding()
    {
        foreach (var up in new[] { true, false })
            SameAsKernel(() =>
            {
                var game = Game();
                game.Finances.SetYouthFunding(Me(game), YouthTeamKind.Junioren, YouthTeam.FundingStep(YouthTeamKind.Junioren) * 2);
                return game;
            }, game => game.Finances.StepYouthFunding(Me(game), YouthTeamKind.Junioren, up),
            actions => actions.Finances.StepYouthFunding(YouthTeamKind.Junioren, up));
    }

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.SetTicketPrice))]
    public void SetTicketPrice() => SameAsKernel(() => Game(), game => game.Finance(Me(game)).Stadium.TicketPrice = 27,
        actions => actions.Finances.SetTicketPrice(27));

    private static int NextLevel(GameState game) => game.Finance(Me(game)).Stadium.Level(StadiumFeature.Anzeigetafel) + 1;

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.QuoteConstruction))]
    public void QuoteConstruction() => SameAsKernel(() => Game(), NextLevel,
        (game, target) => game.Finances.QuoteConstruction(Me(game), StadiumProject.Feature, StadiumFeature.Anzeigetafel, target),
        (actions, target) => actions.Finances.QuoteConstruction(StadiumProject.Feature, StadiumFeature.Anzeigetafel, target));

    /// <summary>„Ja.“ baut; „Nein.“ ändert nichts mehr, bleibt aber eine Aktion.</summary>
    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.AnswerConstruction))]
    public void AnswerConstruction()
    {
        static StadiumQuote Quote(GameState game)
        {
            var target = NextLevel(game);
            var cost = game.Finance(Me(game)).Stadium.Cost(StadiumProject.Feature, StadiumFeature.Anzeigetafel, target)!.Value;
            return new StadiumQuote(StadiumProject.Feature, StadiumFeature.Anzeigetafel, target, cost, 5, 3);
        }
        foreach (var accept in new[] { true, false })
            SameAsKernel(() => Game(), Quote, (game, quote) => { game.Finances.AnswerConstruction(Me(game), quote, accept); return null; },
                (actions, quote) => { actions.Finances.AnswerConstruction(quote, accept); return null; }, changes: accept);
    }

    private static readonly AdSlot Shirt = new(AdSlotKind.Trikot);

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.AcceptOffer))]
    public void AcceptOffer() => SameAsKernel(() =>
    {
        var game = Game();
        game.Finances.Ads(Me(game)).Offers[AdSlotKind.Trikot] = new() { [1] = new SponsorOffer(AdSlotKind.Trikot, 1, 1, 1, 8_000, OptionMonths: 24) };
        return game;
    }, game => Assert.NotNull(game.Finances.AcceptOffer(Me(game), Shirt, 1)), actions => actions.Finances.AcceptOffer(Shirt, 1));

    private static GameState Expired(int rating)
    {
        var game = Game();
        game.Finances.Ads(Me(game)).WritableContracts.Add(new SponsorContract
        {
            Kind = AdSlotKind.Trikot, Sponsor = 1, Boards = [], MonthlyAmount = 7_000, OptionMonths = 24, SignedRating = rating,
        });
        return game;
    }

    /// <summary>Frage, Absage und eine Fläche ohne Vertrag.</summary>
    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.OpenRenewal))]
    public void OpenRenewal()
    {
        foreach (var (rating, expected) in new[] { (0, RenewalOutcome.Question), (100, RenewalOutcome.Declined) })
            SameAsKernel<object?>(() => Expired(rating), _ => null,
                (game, _) => game.Finances.OpenRenewal(Me(game), game.Finances.Ads(Me(game)).ContractAt(Shirt)!),
                (actions, _) =>
                {
                    var outcome = actions.Finances.OpenRenewal(Shirt);
                    Assert.Equal(expected, outcome);
                    return outcome;
                });
        SameAsKernel<object?>(() => Game(), _ => null, (_, _) => RenewalOutcome.None, (actions, _) => actions.Finances.OpenRenewal(Shirt), changes: false);
    }

    [Fact, CatalogAction(typeof(FinanceActions), nameof(FinanceActions.AnswerRenewal))]
    public void AnswerRenewal()
    {
        foreach (var yes in new[] { true, false })
            SameAsKernel(() => Expired(0), game => Assert.True(game.Finances.AnswerRenewal(Me(game), game.Finances.Ads(Me(game)).ContractAt(Shirt)!, yes)),
                actions => actions.Finances.AnswerRenewal(Shirt, yes));
        SameAsKernel(() => Game(), _ => { }, actions => actions.Finances.AnswerRenewal(Shirt, true), changes: false); // Fläche ohne Vertrag
    }
}
