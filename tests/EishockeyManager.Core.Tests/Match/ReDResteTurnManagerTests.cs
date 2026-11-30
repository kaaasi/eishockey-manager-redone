using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Runde 28, Spur re-d-reste (Fortsetzung 1, R28-E2 = A): A912 (#1103), Merker [0xA70E] für das Land des Bundestrainers. Beleg
/// <c>tools/reverse-engineering/abweichungen/a912_verletzungsmerker.py</c> und <c>docs/analyse/re-d-reste.md</c>.
/// </summary>
public class ReDResteTurnManagerTests
{
    private static (GameState Game, LiveTeam Team, TurnManagerRegister Register) NationTeam(bool appoint)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M5", ClubIndex = 5, StartLeague = League.Bundesliga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 1);
        if (appoint)
            game.AppointNationalCoach(game.Managers[0]);
        MatchEngine.EnsureTeamValues(game);
        var nation = game.Clubs[NationalTeams.Germany];
        var other = game.Clubs[NationalTeams.Germany == NationalTeams.First ? NationalTeams.First + 1 : NationalTeams.First];
        var team = MatchEngine.LiveTeamOf(game, nation, other, managed: true, managerMatch: true);
        var register = MatchEngine.TurnManagerOf(game, MatchCompetition.WorldCup, liveDisplay: false);
        team.TurnManager = register;
        register.Manager = 3;
        return (game, team, register);
    }

    /// <summary>
    /// [ORIGINAL] Vereinsfeld 0x16 des Bundestrainer-Landes = 6 (A084); der Energieschritt der Managerpaarung (Datei
    /// 0x08834/0x08A3E) setzt [0xA70E] = 0x16 − 1 = 5 (<c>a912_verletzungsmerker.py</c> Abschnitt 1). Rot vorher: 0.
    /// </summary>
    [Fact]
    public void A912_NationalCoachCountry_SetsTurnManagerFive()
    {
        var (_, team, register) = NationTeam(appoint: true);
        Assert.Equal(NationalCoach.ManagerRecord, team.ManagerSlot);
        OriginalMinutes.DrainEnergy(team, new Random(1));
        Assert.Equal(5, register.Manager);
    }

    /// <summary>Ohne Bundestrainer hat das Land Vereinsfeld 0x16 = 0: [0xA70E] = 0 (Datei 0x35AA8–0x35AC6, Feld 0 → 0).</summary>
    [Fact]
    public void A912_CountryWithoutCoach_SetsTurnManagerZero()
    {
        var (_, team, register) = NationTeam(appoint: false);
        Assert.Null(team.ManagerSlot);
        OriginalMinutes.DrainEnergy(team, new Random(1));
        Assert.Equal(0, register.Manager);
    }

    /// <summary>
    /// [ORIGINAL] Den Wert von Satz 5 rechnet der Tageslauf mit 0x952C(5, 0), solange ein Bundestrainer ernannt ist (Datei
    /// 0x54D76–0x54DAA; <c>a912_verletzungsmerker.py</c> Abschnitt 2: [0, 5] bei 0x9EDA = 0x3C, [0] bei 0x40). Die
    /// Verletzungsprüfung 0x38B8F liest ihn über [0xA70E] (Datei 0x38C1C–0x38C2E). Rot vorher: 0.
    /// </summary>
    [Fact]
    public void A912_ManagerValueOfRecordFive_IsNationalCoachValue()
    {
        var (game, _, register) = NationTeam(appoint: true);
        var expected = MatchEngine.NationalManagerValue(MatchEngine.NationalSquad(game, game.NationalCoach!));
        Assert.NotEqual(0, expected);
        Assert.Equal(expected, register.ManagerValue(NationalCoach.ManagerRecord));

        var (_, _, without) = NationTeam(appoint: false);
        Assert.Equal(0, without.ManagerValue(NationalCoach.ManagerRecord));
    }
}
