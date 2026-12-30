namespace EishockeyManager.Core;

/// <summary>Modus der Wanderung <see cref="MatchEngine.DriftTeamValues"/> (em.exe 0x9D1B; jedes Argument ≠ 1 wirkt als 3).</summary>
public enum TeamValueDrift
{
    /// <summary>Tageslauf, zweimal je Woche: kleiner Schritt, begrenzt auf 1 … 99.</summary>
    Weekly = 1,

    /// <summary>Spielstart und Saisonwechsel (Argument 10): großer Schritt, begrenzt auf die Grenzen der Liga.</summary>
    Season = 3,
}

/// <summary>
/// Teamwerte eines Vereins aus dem Lader der Datenbank (em.exe Datei 0x2EF1B, Ov 0xE0 Offset 0x4D3B), gespeichert als
/// Abweichung vom Datenbankwert (Kondition, Technik) bzw. als Wert (Form, Tagesform)..
/// </summary>
/// <param name="DefenseCondition">Vereinsfeld 0x18 minus Datenbankwert: −random(0, v/10) + random(0, v/10).</param>
/// <param name="AttackCondition">Vereinsfeld 0x19 minus Datenbankwert.</param>
/// <param name="DefenseTechnique">Vereinsfeld 0x1A minus Datenbankwert.</param>
/// <param name="AttackTechnique">Vereinsfeld 0x1B minus Datenbankwert.</param>
/// <param name="DefenseForm">Vereinsfeld 0x1C: random(45, 55), Europapokal-Gegner (Index &gt; 64) 5 weniger.</param>
/// <param name="AttackForm">Vereinsfeld 0x1D wie 0x1C.</param>
/// <param name="DayForm">Vereinsfeld 0x17: random(47, 53), nach jedem Ligaspiel nachgeführt (0x4F527).</param>
public readonly record struct ClubTeamValues(
    int DefenseCondition, int AttackCondition, int DefenseTechnique, int AttackTechnique,
    int DefenseForm, int AttackForm, int DayForm);
