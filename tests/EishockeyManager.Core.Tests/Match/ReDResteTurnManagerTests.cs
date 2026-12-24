using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// (Fortsetzung 1): A912, Merker [0xA70E] für das Land des Bundestrainers. Beleg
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
            game.National.AppointNationalCoach(game.Managers[0]);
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
        OriginalMinutes.DrainEnergy(team, OriginalRandom.FromSeed(1));
        Assert.Equal(5, register.Manager);
    }

    /// <summary>Ohne Bundestrainer hat das Land Vereinsfeld 0x16 = 0: [0xA70E] = 0 (Datei 0x35AA8–0x35AC6, Feld 0 → 0).</summary>
    [Fact]
    public void A912_CountryWithoutCoach_SetsTurnManagerZero()
    {
        var (_, team, register) = NationTeam(appoint: false);
        Assert.Null(team.ManagerSlot);
        OriginalMinutes.DrainEnergy(team, OriginalRandom.FromSeed(1));
        Assert.Equal(0, register.Manager);
    }

    /// <summary>
    /// [ORIGINAL] Der Tageslauf rechnet Satz 5 zwar mit 0x952C(5, 0) (Datei 0x54D76–0x54DAA), Schalter 0 überspringt aber das Schreiben
    /// des Managerwerts (Datei 0x09672–0x09676): Managersatz 5 +0xF0 ist an allen Originalständen 0, auch mitten in der WM. Die
    /// Verletzungsprüfung 0x38B8F liest ihn über [0xA70E] (Datei 0x38C1C–0x38C2E), der Verletzungswurf ebenso (Mitschnitt TAG07 →
    /// AUTO08, random(0, 1400)).
    /// </summary>
    [Fact]
    public void A912_ManagerValueOfRecordFive_StaysZero()
    {
        var (game, _, register) = NationTeam(appoint: true);
        Assert.NotEqual(0, MatchEngine.ManagedTeamValues(MatchEngine.NationalSquad(game, game.National.NationalCoach!)).ManagerValue);
        Assert.Equal(0, register.ManagerValue(NationalCoach.ManagerRecord));

        var (_, _, without) = NationTeam(appoint: false);
        Assert.Equal(0, without.ManagerValue(NationalCoach.ManagerRecord));
    }
}
