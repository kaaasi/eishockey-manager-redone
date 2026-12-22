namespace EishockeyManager.Core;

/// <summary>Zuletzt berechnete Einnahmen eines Managers (Managersatz 965B+0x197, DGROUP 0x97F2, Drittel-DM).</summary>
/// <remarks>
/// [ORIGINAL] 0x3E657 („Einnahmen“: Grundeinnahmen, Werbeverträge, Zinsertrag auf Forderungen) schreibt die Summe, nach unten auf 0
/// begrenzt, in 0x97F2 + 0x1AF · Manager (Datei 0x3E7D8–0x3E805). Aufrufer: Tagesabschluss 0x3ED01 am Monatsletzten (Datei
/// 0x3F09E; Verlauf FILE52 Tag 7 = 30. September → 40125 = Grundeinnahmen, <c>docs/analyse/dosbox-debug.md</c> §4) sowie die
/// Anzeigen Finanzen und Statistik (Datei 0x2AF09, 0x2DDE4). Belege: FILE36/FILE39/FILE21 = Grundeinnahmen des Stands, FILE76
/// 133741 = 28140 + 94726 Werbung + 10875 Zinsertrag.
/// [ABWEICHUNG] Das Remake rechnet den Wert nur am Monatsletzten; die Anzeigen ändern keinen Spielzustand (AGENTS.md §4), ein Stand nach
/// dem Öffnen der Finanzen trägt im Original deshalb einen neueren Wert.
/// </remarks>
public sealed partial class ManagerFinance
{
    /// <summary>Zuletzt berechnete Einnahmen in Drittel-DM (0 vor der ersten Berechnung).</summary>
    public long LastIncomeThirds { get; internal set; }
}

public sealed partial class FinanceModule
{
    /// <summary>[ORIGINAL] 0x3E657 am Monatsletzten: Einnahmen festhalten (siehe <see cref="ManagerFinance.LastIncomeThirds"/>).</summary>
    internal void KeepLastIncome(Manager manager) =>
        _game.Finance(manager).LastIncomeThirds = Math.Max(0, MonthlyBaseIncomeThirds(manager) + _game.Finance(manager).Sponsoring.MonthlyIncomeThirds
                                                        + MonthlyReceivableInterestThirds(manager));
}
