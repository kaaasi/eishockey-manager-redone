namespace EishockeyManager.Core;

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
    internal void SetNationalPowerPlayResidue(ReadOnlySpan<int> counts) => counts.CopyTo(_nationalPowerPlayResidue);
}
