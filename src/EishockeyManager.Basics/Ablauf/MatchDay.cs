namespace EishockeyManager.Core;

/// <summary>Ein Spieltag: Paarungen (Heim, Gast) als Vereinsindizes.</summary>
public sealed record MatchDay(int Number, IReadOnlyList<(int Home, int Away)> Matches);
