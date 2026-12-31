using System.Runtime.CompilerServices;

namespace EishockeyManager.Core;

public static partial class MatchEngine
{
    private sealed class TurnManagerDay
    {
        public int Day;
        public MatchCompetition Competition;
        public TurnManagerRegister Register = null!;
    }

    private static readonly ConditionalWeakTable<GameState, TurnManagerDay> TurnManagerDays = new();

    /// <summary>Merker [0xA70E] des laufenden Spieltagsablaufs (neu mit 0 an einem anderen Tag oder in einem anderen Spieltagsablauf, <see cref="LiveScoreboard.SameRun"/>).</summary>
    internal static TurnManagerRegister TurnManagerOf(GameState game, MatchCompetition competition, bool liveDisplay)
    {
        var day = TurnManagerDays.GetValue(game, _ => new TurnManagerDay { Day = -1 });
        if (day.Day != game.CurrentDay || !LiveScoreboard.SameRun(day.Competition, competition))
        {
            day.Day = game.CurrentDay;
            day.Competition = competition;
            day.Register = new TurnManagerRegister(m => StoredManagerValue(game, m), liveDisplay);
        }
        // [ORIGINAL] 0x5A56 gilt für den ganzen Ablauf, sobald eine Paarung eine Reihe hat (0x544C0, Datei 0x54C63). Paarung für Paarung
        // gerechnet kann die erste Reihe nach Paarungen ohne Reihe kommen; der Merker darf dann nicht auf dem Wert der ersten bleiben.
        day.Register.LiveDisplay |= liveDisplay;
        return day.Register;
    }

    /// <summary>
    /// [ORIGINAL] DGROUP 0x974B + 0x1AF · m aus 0x952C (wie der Wert der Strafen, <see cref="LiveTeamOf"/>); ohne Satz 0 (A082).
    /// A912: Satz 5 immer 0 (0x952C(5, 0) im Tageslauf, Datei 0x54D76–0x54DAA, schreibt ihn nicht; <see cref="NationalManagerValue"/>).
    /// </summary>
    private static int StoredManagerValue(GameState game, int manager)
    {
        if (manager == NationalCoach.ManagerRecord)
            return NationalManagerValue;
        if (manager < 0 || manager >= game.Managers.Count)
            return 0;
        var club = game.Clubs.FirstOrDefault(c => c.Index == game.Managers[manager].ClubIndex);
        return club is { Players.Count: > 0 }
            ? ClubManagerValue(club, nineOrMore: !game.Finances.IsShortHanded(club))
            : 0;
    }
}
