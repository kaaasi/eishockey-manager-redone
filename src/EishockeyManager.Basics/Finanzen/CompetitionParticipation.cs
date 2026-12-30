namespace EishockeyManager.Core;

/// <summary>Teilnahme eines Vereins an den laufenden Wettbewerben, wie sie die Werbebewertung abfragt.</summary>
public readonly record struct CompetitionParticipation(bool Championship, bool Cup, int CupRound, bool Europe, int EuropeRound);
