namespace EishockeyManager.Core;

/// <summary>
/// Eine Torchance einer Anzeigereihe: Minute (1 … 70), Seite (0 Heim, 1 Gast), Tor oder vergeben. A456: in der Managerpaarung
/// Namen von Schütze und Vorlage aus 0x541D9 (<c>OriginalMinutes.ScoringPlayers</c>), auch bei vergebener Chance.
/// <paramref name="Silent"/>: gezählt, aber ohne Szene und Meldung, weil der Managerverein keinen Eingesetzten mehr hat
/// ([ORIGINAL] Datei 0x53D73–0x53D89).
/// </summary>
public readonly record struct ScoreboardChance(int Minute, int Side, bool Goal, string? Shooter = null, string? Assist = null,
    bool Silent = false);

/// <summary>
/// Tormeldung einer Paarung ohne Anzeigereihe (A832): Minute, Vereine und Spielstand nach dem Tor.
/// </summary>
public readonly record struct GoalNotice(int Minute, int HomeClub, int AwayClub, int HomeGoals, int AwayGoals);

/// <summary>Eine Strafe einer Anzeigereihe: Minute, Seite und Minuten (2 oder 5).</summary>
public readonly record struct ScoreboardPenalty(int Minute, int Side, int Minutes);
