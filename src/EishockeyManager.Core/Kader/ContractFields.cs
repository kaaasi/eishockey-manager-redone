namespace EishockeyManager.Core;

/// <summary>
/// Felder des Verhandlungsfensters (em.exe 0x4A1DB) samt Laufzeit und Gehalt des Kaderplatzes, mit denen „Mach' ich!“ vergleicht. Beträge in
/// Drittel-DM wie im Original. Unveränderlich; der Spieler ändert sich erst mit <see cref="Contracts.Negotiate(GameState, Manager, Player, ContractFields, bool)"/>.
/// </summary>
/// <remarks>
/// [ORIGINAL] Beim Öffnen stehen Laufzeit [bp−0x14] und Gehalt [bp−0x10] schon auf den Werten des Kaderplatzes (Datei 0x4A398–0x4A3D0). Eine 0 im
/// Feld entsteht nur durch die Eingabe „0“ (0x0BAFB liefert dafür 0 mit nicht leerem Text); „Mach' ich!“ ersetzt sie durch den Wert des
/// Platzes (Datei 0x4AC3F–0x4AC6D).
/// </remarks>
/// <param name="Years">Laufzeit im Feld in Jahren.</param>
/// <param name="SalaryThirds">Gehalt im Feld.</param>
/// <param name="DemandFilled">Merker [bp−2]: Die letzte Eingabe war eine Laufzeit, die Forderung dazu ist berechnet (Datei 0x4A9EE).</param>
/// <param name="SlotYears">Laufzeit des Kaderplatzes (+0x0B); nach dem Saisonende die zuletzt eingegebene.</param>
/// <param name="SlotSalaryThirds">Gehalt des Kaderplatzes (+0x28); nach dem Saisonende die Forderung zur zuletzt eingegebenen Laufzeit.</param>
public sealed record ContractFields(int Years, int SalaryThirds, bool DemandFilled, int SlotYears, int SlotSalaryThirds)
{
    /// <summary>Fenster nach dem Öffnen (Datei 0x4A398–0x4A3D0).</summary>
    public static ContractFields Open(int years, int salaryThirds) => new(years, salaryThirds, false, years, salaryThirds);

    /// <summary>
    /// Eingabe der Laufzeit übernehmen; null = leere Eingabe. [ORIGINAL] Leer: Laufzeit des Kaderplatzes, das Gehaltsfeld bleibt, Merker
    /// gelöscht (Datei 0x4A806–0x4A818, 0x4AA6D). Sonst rechnet das Fenster die Forderung, auch für „0“: Nach dem Saisonende schreibt es sie samt
    /// Laufzeit in den Kaderplatz (Datei 0x4A9A1–0x4A9AF), unter Level 5 ins Gehaltsfeld (Datei 0x4A9DB–0x4A9EB), dann Merker setzen.
    /// </summary>
    /// <param name="years">Eingabe.</param>
    /// <param name="demandThirds">Forderung zu einer Laufzeit (<see cref="ContractRules.DemandThirds"/>).</param>
    /// <param name="fillSalary">Level unter 5: Forderung ins Gehaltsfeld.</param>
    /// <param name="afterSeason">Nach dem Saisonende (Tageszähler &gt; 232).</param>
    internal ContractFields EnterYears(int? years, Func<int, int> demandThirds, bool fillSalary, bool afterSeason)
    {
        if (years is not { } y)
            return this with { Years = SlotYears, DemandFilled = false };
        var demand = demandThirds(y);
        var next = this with { Years = y, DemandFilled = true, SalaryThirds = fillSalary ? demand : SalaryThirds };
        return afterSeason ? next with { SlotYears = y, SlotSalaryThirds = demand } : next;
    }

    /// <summary>
    /// Eingabe des Gehalts in DM übernehmen; null = leere Eingabe. [ORIGINAL] Leer: Gehalt des Kaderplatzes auf das Drittel genau (Datei
    /// 0x4AA5A–0x4AA6A), sonst DM · 3; der Merker fällt immer (Datei 0x4AA6D).
    /// </summary>
    public ContractFields EnterSalary(int? marks) => this with
    {
        SalaryThirds = marks is { } m ? checked(m * FinanceRules.ThirdsPerMark) : SlotSalaryThirds,
        DemandFilled = false,
    };

    /// <summary>
    /// „Mach' ich!“, soweit es ohne den Spieler entschieden ist; Ergebnis null = 0x49A3B wird mit Laufzeit und Gehalt gefragt.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x4AB93–0x4ACC5, in dieser Folge (nachgebildet mit <c>vertragsfenster.py</c>):
    /// <list type="number">
    /// <item>Laufzeit über 4 → <see cref="NegotiationResult.TooLong"/>.</item>
    /// <item>Angenommen ohne Prüfung (0x4ABF4–0x4AC3C): Forderung steht (<see cref="DemandFilled"/>); Laufzeit und Gehalt 0; Laufzeit 0 bei
    ///   Laufzeit 0 des Platzes; gleiche Laufzeit und mindestens gleiches Gehalt, in Dritteln verglichen – also auch der unveränderte Vertrag.</item>
    /// <item>Eine 0 im Feld wird zum Wert des Platzes (0x4AC3F–0x4AC6D), erst nach dem Vergleich: Gehalt „0“ geht mit dem bisherigen Gehalt an
    ///   0x49A3B.</item>
    /// <item>Kürzer als bisher → <see cref="NegotiationResult.TooShort"/> (0x4AC75), auch zur Forderung.</item>
    /// </list>
    /// </remarks>
    internal (NegotiationResult? Result, int Years, int SalaryThirds) Settle()
    {
        var years = Years == 0 ? SlotYears : Years;
        var salary = SalaryThirds == 0 ? SlotSalaryThirds : SalaryThirds;
        if (Years > ContractRules.MaxYears)
            return (NegotiationResult.TooLong, years, salary);
        if (years < SlotYears)
            return (NegotiationResult.TooShort, years, salary);
        var accepted = DemandFilled || Years == 0 && (SalaryThirds == 0 || SlotYears == 0)
                       || Years == SlotYears && SalaryThirds >= SlotSalaryThirds;
        return (accepted ? NegotiationResult.Accepted : null, years, salary);
    }
}
