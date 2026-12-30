namespace EishockeyManager.Core;

/// <summary>Werte der Kontoleiste im Transfermarkt (Kontostand, Schulden, Anlagen, Saldo) in DM.</summary>
public readonly record struct TransferAccountBar(long Money, long Debts, long Assets)
{
    /// <summary>Saldo = Kontostand + Anlagen − Schulden (Feld k = 3).</summary>
    public long Balance => Money + Assets - Debts;
}
