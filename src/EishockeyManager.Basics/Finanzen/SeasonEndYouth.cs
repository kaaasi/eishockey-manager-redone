namespace EishockeyManager.Core;

/// <summary>Laufende Talentsuche des „Spions“.</summary>
public sealed class TalentSearch
{
    /// <summary>
    /// Restzähler (1 … 16). [ORIGINAL] Managersatz +0xEC (DGROUP 0x9747 + 0x1AF · Manager); 0 = keine Suche (im Remake
    /// <c>null</c> statt eines Objekts mit 0).
    /// </summary>
    public required int TicksLeft { get; set; }
}

/// <summary>Werte der Jugend am Saisonende (<see cref="FinanceModule.JoinSeasonEndYouth"/>).</summary>
public static class SeasonEndYouth
{
    /// <summary>Höchstzahl je Manager und Saison. [ORIGINAL] random(0, 2), Datei 0x2728C–0x27293.</summary>
    public const int MaxCount = 2;

    /// <summary>Bis zu diesem Jahr (einschließlich) kommt niemand. [ORIGINAL] Vergleich mit 0x7CA, Datei 0x272BD.</summary>
    public const int LastYearWithout = 1994;

    /// <summary>Gehalt in Prozent von Wert(Gehalt). [ORIGINAL] drittes Argument 60 an 0x06D7F, Datei 0x272D8–0x272DE.</summary>
    public const int SalaryPercent = 60;
}
