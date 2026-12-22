namespace EishockeyManager.Core;

/// <summary>Werte der Kontoleiste im Transfermarkt (Kontostand, Schulden, Anlagen, Saldo) in DM.</summary>
public readonly record struct TransferAccountBar(long Money, long Debts, long Assets)
{
    /// <summary>Saldo = Kontostand + Anlagen − Schulden (Feld k = 3).</summary>
    public long Balance => Money + Assets - Debts;
}

public sealed partial class TransferModule
{
    /// <summary>
    /// Kontoleiste der Transferliste. [ORIGINAL] Datei 0x463CC (Aufrufer nur 0x465F1, <c>docs/archiv/analyse/re-geld.md</c>):
    /// Kontostand; Schulden = 0x57768 (Modus 0) Σ der eigenen negativen Darlehen bei Managern und Bank
    /// (<see cref="StatisticsModule.TotalDebts"/>); Anlagen = Σ Stückzahl · Kurs (<see cref="FinanceModule.DepotValue"/>) + Σ der positiven Salden gegenüber
    /// jedem anderen Manager und der Bank (Forderungen samt Sparbuch); Saldo = Konto + Anlagen − Schulden.
    /// [ORIGINAL] Anlagen Datei 0x46464–0x46500: Σ Stückzahl · Kurs, dazu für jeden Satz i = 0–4 außer dem eigenen −Feld(i, ich),
    /// wenn negativ – das gespiegelte Darlehensfeld, also der positive Saldo je Partner wie bei <see cref="StatisticsModule.TotalDebts"/>
    /// (A196).
    /// </summary>
    public TransferAccountBar TransferAccount(Manager manager)
    {
        var index = _game.Finances.IndexOf(manager);
        long claims = 0;
        for (var partner = 0; partner < _game.Managers.Count; partner++)
            if (partner != index)
                claims += Math.Max(0, _game.Finances.LoanAmountThirds(index, partner) - _game.Finances.LoanAmountThirds(partner, index));
        claims += Math.Max(0, _game.Finance(manager).Bank.BalanceThirds);
        return new TransferAccountBar(manager.Money, _game.Statistics.TotalDebts(manager), _game.Finances.DepotValue(manager) + FinanceRules.ToMarks(claims));
    }
}
