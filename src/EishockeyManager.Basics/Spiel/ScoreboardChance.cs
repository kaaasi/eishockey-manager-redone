namespace EishockeyManager.Core;

/// <summary>
/// Eine Torchance einer Anzeigereihe: Minute (1 … 70), Seite (0 Heim, 1 Gast), Tor oder vergeben. A456: in der Managerpaarung
/// Namen von Schütze und Vorlage aus 0x541D9 (<see cref="OriginalMinutes.ScoringPlayers"/>), auch bei vergebener Chance.
/// </summary>
public readonly record struct ScoreboardChance(int Minute, int Side, bool Goal, string? Shooter = null, string? Assist = null);

/// <summary>
/// Tormeldung einer Paarung ohne Anzeigereihe (A832): Minute, Vereine und Spielstand nach dem Tor.
/// </summary>
public readonly record struct GoalNotice(int Minute, int HomeClub, int AwayClub, int HomeGoals, int AwayGoals);

/// <summary>Eine Strafe einer Anzeigereihe: Minute, Seite und Minuten (2 oder 5).</summary>
public readonly record struct ScoreboardPenalty(int Minute, int Side, int Minutes);
