namespace EishockeyManager.Core;

/// <summary>
/// Trainingsarten in der Reihenfolge der Leiste unten in kb\5 (Bildchen 29 × 20 bei x = 26 + 30·Art, y = 218).
/// Das Original zeigt nur Bildchen; die Namen hier sind nach den Bildchen gewählt. Wirkungen: siehe
/// <see cref="TrainingRules.Load"/>.
/// </summary>
public enum TrainingKind : byte
{
    /// <summary>Pinguin vor jubelnder Kulisse – das einzige Training, das Geld kostet; steigert die Wirkung der Woche.</summary>
    Special = 0,

    /// <summary>Strand – frei.</summary>
    Free = 1,

    /// <summary>Tor mit Puck und kleinem Schläger.</summary>
    GoalDrill = 2,

    /// <summary>Hantel – Kraft (Kondition).</summary>
    Weights = 3,

    /// <summary>Kreisende Pfeile vor dem Tor – Spielzüge (Technik).</summary>
    Combinations = 4,

    /// <summary>Spielfeld mit Mittelkreis.</summary>
    Scrimmage = 5,

    /// <summary>Tor mit großem Schläger – Torschuss.</summary>
    Shooting = 6,

    /// <summary>Schlittschuh – Eislaufen (Kondition).</summary>
    Skating = 7,

    /// <summary>Bande mit Bögen.</summary>
    Boards = 8,
}

/// <summary>Änderungen eines Trainingstags: Kondition, Technik, versteckte Fähigkeiten, Erholung, Wochenbonus in %.</summary>
public readonly record struct TrainingOutcome(int Condition, int Technique, int Skill1, int Skill2, int Recovery, int Bonus);
