namespace EishockeyManager.Core;

/// <summary>
/// Zufallswerte eines neuen Kaderplatzes in der Reihenfolge von „Kaderplatz anlegen“ (Datei 0x42CB1): Belastung +0x13, dann
/// Tendenz +0x0E und Steuerbyte +0x14.
/// </summary>
public readonly record struct SlotStart(int Strain, int TrendScore, int TrendControl);
