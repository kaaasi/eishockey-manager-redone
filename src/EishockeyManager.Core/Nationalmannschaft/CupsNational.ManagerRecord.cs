namespace EishockeyManager.Core;

/// <summary>
/// Managersatz des Bundestrainers (Manager 5, DGROUP 0x965B + 5 · 0x1AF) für die Minutenrechnung (A424, A097).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Das Land des Bundestrainers hat Vereinsfeld 0x16 = 6 (Manager 5 + 1, Datei 0x55494). Die Zähler der Über- und
///   Unterzahl schreibt die Minutenrechnung in den Satz 0x94AC + 0x1AF · Vereinsfeld 0x16 (<c>docs/spielberechnung.md</c> §18),
///   für das Land also in DGROUP 0x97D2 + 5 · 0x1AF = Satz des Bundestrainers. Der Satz 5 hat dieselbe Form wie die Sätze der
///   Vereinsmanager (<see cref="Manager.PowerPlayCounts"/>).</item>
/// <item>[ORIGINAL] Den Managerwert DGROUP 0x974B + 5 · 0x1AF schreibt niemand (0x952C mit Manager 5 nur mit Schalter 0, Datei 0x09672;
///   <see cref="MatchEngine.NationalManagerValue"/>), er bleibt 0; die Verletzungen im Spiel 0x38B8F lesen ihn für Satz 5, solange der Verein
///   des Bundestrainers DGROUP 0x9EDA ≤ 0x3F ist (Datei 0x38BE3–0x38BF0) – also mit Amt (Land 54), ohne Amt steht dort 0xFD
///   (Datei 0x5580E).</item>
/// <item>[ORIGINAL] Das Original leert den Satz 5 weder bei der Ernennung noch beim Saisonwechsel: FILE19 <c>1,0,0,1,3,5</c> →
///   FILE20 <c>1,0,0,90,3,5</c> → FILE21 (14.04.1995, neues Amt, Kader leer) <c>1,0,0,90,3,5</c>. Zwischen zwei Ämtern führt
///   <see cref="GameState"/> die Zähler (unten in dieser Datei); Import und Export übernehmen sie.</item>
/// </list>
/// </remarks>
public sealed partial class NationalCoach
{
    /// <summary>[ORIGINAL] Satz des Bundestrainers in den Verletzungen 0x38B8F (Schleife Datei 0x38BC0–0x38BF0: Manager 0 … 5).</summary>
    public const int ManagerRecord = 5;

    /// <summary>Über-/Unterzahl-Zähler des Satzes 5 (DGROUP 0x97D2 + 5 · 0x1AF, je Art ein Wort; <see cref="PowerPlay"/>).</summary>
    internal int[] PowerPlayCounts { get; private set; } = new int[PowerPlay.Count];
}

/// <summary>Über-/Unterzahl-Zähler des Satzes 5 (DGROUP 0x97D2 + 5 · 0x1AF) zwischen zwei Ämtern des Bundestrainers.</summary>
/// <remarks>
/// [ORIGINAL] Die Minutenrechnung zählt im Satz 5, solange das Land Vereinsfeld 0x16 = 6 trägt (<see cref="NationalCoach.PowerPlayCounts"/>).
/// Der Saisonwechsel leert nur den Satz des Managers am Zug DGROUP 0xA70E (Datei 0x5588E–0x558B2), die Ernennung (Datei 0x55440 ff.)
/// den Satz 5 gar nicht: FILE19 <c>1,0,0,1,3,5</c> → FILE20 <c>1,0,0,90,3,5</c> → FILE21 (neues Amt, Kader leer) <c>1,0,0,90,3,5</c>.
/// Das Remake legt den Bundestrainer je Amt neu an; hier stehen die Zähler ohne laufendes Amt, das neue Amt übernimmt sie.
/// </remarks>
public sealed partial class NationalModule
{
    private readonly int[] _nationalPowerPlayResidue = new int[PowerPlay.Count];

    /// <summary>Zähler des Satzes 5: beim Bundestrainer im Amt, sonst der Stand des letzten Amts.</summary>
    internal int[] NationalPowerPlayCounts => NationalCoach?.PowerPlayCounts ?? _nationalPowerPlayResidue;

    /// <summary>[ORIGINAL] Amtsende: die Zähler bleiben im Satz 5 stehen (siehe Klasse).</summary>
    internal void KeepNationalPowerPlay(NationalCoach coach) =>
        Array.Copy(coach.PowerPlayCounts, _nationalPowerPlayResidue, _nationalPowerPlayResidue.Length);

    /// <summary>[ORIGINAL] Ernennung: das neue Amt zählt im Satz 5 weiter (siehe Klasse).</summary>
    internal void HandNationalPowerPlayToCoach(NationalCoach coach) =>
        Array.Copy(_nationalPowerPlayResidue, coach.PowerPlayCounts, _nationalPowerPlayResidue.Length);

    /// <summary>Import: Zähler des Satzes 5 aus dem Spielstand (für das laufende und jedes spätere Amt).</summary>
    private void SetNationalPowerPlayResidue(ReadOnlySpan<int> counts) => counts.CopyTo(_nationalPowerPlayResidue);
}
