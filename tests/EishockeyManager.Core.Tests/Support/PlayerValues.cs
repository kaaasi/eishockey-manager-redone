using EishockeyManager.Core;

namespace EishockeyManager.Tests.Support;

/// <summary>
/// Werte eines Spielers für einen Testaufbau setzen; außerhalb von <see cref="Player"/> gibt es keinen Setter. Gemeinsam für Core- und
/// UI-Tests (UI: Link-Datei).
/// </summary>
internal static class PlayerValues
{
    /// <summary>
    /// Setzt die genannten Werte in der Reihenfolge der Parameter; null lässt den Wert stehen (Werte, die null sein dürfen, setzt der
    /// Test über die Methoden des Spielers).
    /// </summary>
    public static Player With(this Player p, int? number = null, int? age = null, int? talent = null, int? condition = null, int? technique = null,
        int? form = null, int? energy = null, int? strain = null, PlayerTrend? trend = null, int? trendScore = null, int? contractYears = null,
        int? monthlySalary = null, int? monthlySalaryThirds = null, int? insurancePremium = null, int? negotiationLock = null,
        ContractNotice? notice = null, int? noticeYears = null, bool? onLoan = null, PlayerLoan? loan = null, Club? unsolicitedOffer = null,
        int? games = null, int? cupGames = null, int? europeGames = null, int? goals = null, int? cupGoals = null, int? europeGoals = null,
        int? clubGamesCarry = null, int? clubCupGamesCarry = null, int? clubGoalsCarry = null, int? assists = null, int? penalties2 = null,
        int? penalties5 = null, int? goalsAgainst = null, int? goalieMinutes = null, int? injuredGames = null, int? injuryKind = null,
        int? suspendedGames = null, int? playedLine = null, int? roleValue = null, int? hiddenSkill1 = null, int? hiddenSkill2 = null)
    {
        Set(number, p.SetNumber);
        Set(age, p.SetAge);
        Set(talent, p.SetTalent);
        Set(condition, p.SetCondition);
        Set(technique, p.SetTechnique);
        Set(form, p.SetForm);
        Set(energy, p.SetEnergy);
        Set(strain, p.SetStrain);
        Set(trend, p.SetTrend);
        Set(trendScore, score => p.TakeSlotTrend(score, p.TrendControl));
        Set(contractYears, p.SetContractYears);
        Set(monthlySalary, p.SetMonthlySalary);
        Set(monthlySalaryThirds, p.SetMonthlySalaryThirds);
        Set(insurancePremium, p.SetInsurancePremium);
        Set(negotiationLock, p.SetNegotiationLock);
        if (notice is not null || noticeYears is not null)
            p.SetNotice(notice ?? p.Notice, noticeYears ?? p.NoticeYears);
        if (onLoan is not null || loan is not null)
            p.SetLoan(onLoan ?? p.OnLoan, loan ?? p.Loan);
        if (unsolicitedOffer is not null)
            p.SetUnsolicitedOffer(unsolicitedOffer);
        Set(games, p.SetGames);
        Set(cupGames, p.SetCupGames);
        Set(europeGames, p.SetEuropeGames);
        Set(goals, p.SetGoals);
        Set(cupGoals, p.SetCupGoals);
        Set(europeGoals, p.SetEuropeGoals);
        Set(clubGamesCarry, p.SetClubGamesCarry);
        Set(clubCupGamesCarry, p.SetClubCupGamesCarry);
        Set(clubGoalsCarry, p.SetClubGoalsCarry);
        Set(assists, p.SetAssists);
        if (penalties2 is not null || penalties5 is not null)
            p.SetPenalties(penalties2 ?? p.Penalties2, penalties5 ?? p.Penalties5);
        Set(goalsAgainst, p.SetGoalsAgainst);
        Set(goalieMinutes, p.SetGoalieMinutes);
        Set(injuredGames, p.SetInjuredGames);
        Set(injuryKind, p.SetInjuryKind);
        Set(suspendedGames, p.SetSuspendedGames);
        Set(playedLine, p.SetPlayedLine);
        Set(roleValue, p.SetRoleValue);
        Set(hiddenSkill1, p.SetHiddenSkill1);
        Set(hiddenSkill2, p.SetHiddenSkill2);
        return p;
    }

    private static void Set<T>(T? value, Action<T> set) where T : struct
    {
        if (value is { } given)
            set(given);
    }
}
