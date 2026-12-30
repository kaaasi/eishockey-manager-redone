namespace EishockeyManager.Core;

/// <summary>
/// Werte der Übersicht rechts im Bildschirm Finanzen, Zeilen „Untereinander“ und „Bank“ (A-Nummer).
/// <paramref name="ManagerLoans"/> / <paramref name="ManagerInterest"/> = Zeilen 3/4, <paramref name="BankLoan"/> /
/// <paramref name="BankInterest"/> = Zeilen 6/7.
/// </summary>
public readonly record struct FinanceOverviewValues(long ManagerLoans, long ManagerInterest, long BankLoan, long BankInterest);
