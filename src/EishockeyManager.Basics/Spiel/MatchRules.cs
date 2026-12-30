namespace EishockeyManager.Core;

/// <summary>Art eines Ereignisses der Minutenrechnung.</summary>
public enum MatchEventKind
{
    Goal,
    Penalty,

    /// <summary>Verletzung im Spiel (0x38B8F, Ereignis 4 der Szene 0x53C57).</summary>
    Injury,
}

/// <summary>Rahmen eines Spiels für die Minutenrechnung.</summary>
/// <param name="WorldCup">WM-Spiel (<c>[0x12B]</c> = 1).</param>
/// <param name="Playoff">Wettbewerbscode 1 (Play-off/Aufstieg): Torbudget halbiert, je Minute + 1.</param>
/// <param name="KnockOut">Bei Gleichstand nach 60 Minuten Verlängerung 61–65 und 66–70 (Prüfung 0xE8:0x70).</param>
/// <param name="ManagerMatch">Managerpaarung (0x130:0x4D): Energie, Reihenwechsel, Taktik je Minute (0x37F9B ff.).</param>
/// <param name="League">Ligaspiel (Wettbewerbscode 7): Minuten und Gegentore der Torhüter (0x874D, 0xA3F7).</param>
public readonly record struct MatchRules(bool WorldCup = false, bool Playoff = false, bool KnockOut = false, bool ManagerMatch = false,
    bool League = false);
