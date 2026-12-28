using System.Reflection;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Verhandlungen ohne Fenster: eine Laufzeit, dann ein Gehalt eingeben und „Mach' ich!“, wie
/// <see cref="Contracts.Negotiate(GameState, Manager, Player, int, int, bool, bool)"/>. 0 = nicht eingegeben.
/// </summary>
internal static class Negotiations
{
    public static NegotiationResult Sign(this TransferMarket market, GameState game, TransferPurchase purchase, int years, int salary,
        bool insured, bool demandFilled) => market.Sign(game, purchase, years, salary, insured, demandFilled, out _);

    public static NegotiationResult Sign(this TransferMarket market, GameState game, TransferPurchase purchase, int years, int salary,
        bool insured, bool demandFilled, out SponsorSubsidyOffer? subsidy) =>
        market.Sign(game, purchase, Contracts.FieldsOf(purchase.Fields, f => Contracts.EnterYears(game, purchase, f, years), years, salary,
            demandFilled), insured, out subsidy);

    public static (NegotiationResult Result, ContractRenewal Outcome)? NegotiateRenewal(this TransferModule transfers, Manager manager,
        Player p, int years, int salary, bool insured, bool demandFilled)
    {
        var game = (GameState)typeof(GameModule).GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfers)!;
        return transfers.NegotiateRenewal(manager, p, Contracts.FieldsOf(Contracts.OpenFields(p),
            f => Contracts.EnterYears(game, manager, p, f, years), years, salary, demandFilled), insured);
    }
}
