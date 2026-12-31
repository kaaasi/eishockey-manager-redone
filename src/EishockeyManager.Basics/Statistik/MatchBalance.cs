namespace EishockeyManager.Core;

/// <summary>Bilanz aus Ligaspielen (2-Punkte-Regel).</summary>
public sealed class MatchBalance
{
    public int PointsPlus { get; internal set; }
    public int PointsMinus { get; internal set; }
    public int GoalsFor { get; internal set; }
    public int GoalsAgainst { get; internal set; }
    public int Wins { get; internal set; }
    public int Losses { get; internal set; }
    public int Draws { get; internal set; }

    internal void Add(int goalsFor, int goalsAgainst)
    {
        GoalsFor += goalsFor;
        GoalsAgainst += goalsAgainst;
        if (goalsFor > goalsAgainst) { Wins++; PointsPlus += 2; }
        else if (goalsFor < goalsAgainst) { Losses++; PointsMinus += 2; }
        else { Draws++; PointsPlus++; PointsMinus++; }
    }

    public MatchBalance Plus(MatchBalance other) => new()
    {
        PointsPlus = PointsPlus + other.PointsPlus, PointsMinus = PointsMinus + other.PointsMinus,
        GoalsFor = GoalsFor + other.GoalsFor, GoalsAgainst = GoalsAgainst + other.GoalsAgainst,
        Wins = Wins + other.Wins, Losses = Losses + other.Losses, Draws = Draws + other.Draws,
    };
}

/// <summary>Eintrag der Ewigen Tabelle eines Vereins.</summary>
public sealed class EternalEntry
{
    public required int Club { get; init; }
    public long Points { get; internal set; }
    public int Championships { get; internal set; }
    public int CupWins { get; internal set; }
    public int EuropeanCupWins { get; internal set; }
}

/// <summary>Abschneiden in der Liga für den Verlauf (Statistiken → Verein) (em.exe kodiert Platz &lt; 50, 0x33–0x35 = Play-Off-Aus, 0x80 = Meister).</summary>
public enum LeagueOutcome
{
    Rank,
    PlayoffQuarterFinal,
    PlayoffSemiFinal,
    PlayoffFinal,
    GermanChampion,
}

/// <summary>Ergebnis eines Pokals für den Verlauf (Statistiken → Verein).</summary>
public enum CupOutcome
{
    NotParticipating,
    Eliminated,
    Winner,
}

/// <summary>Eine Saison eines Managers für den Verlauf (Statistiken → Verein): Verein, Liga, Platz, DEB-Pokal, Europapokal.</summary>
public sealed record ManagerSeasonHistory(
    int Season, int Club, League League, int Rank, LeagueOutcome LeagueOutcome,
    CupOutcome Deb, int DebRound, CupOutcome Europe, bool EuropeFinalRound);

/// <summary>Platz einer Saison des Spiels im Verlauf eines Managers; <paramref name="Entry"/> fehlt für Saisons vor seinem Einstieg.</summary>
public sealed record ManagerSeason(int Season, ManagerSeasonHistory? Entry);
