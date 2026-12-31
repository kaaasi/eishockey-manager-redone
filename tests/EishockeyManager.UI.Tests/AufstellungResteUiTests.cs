using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Aufstellung und Taktik über die Bildschirme: Farbe des Status und das Verlassen im Halt eines Live-Spiels.</summary>
public sealed class AufstellungResteUiTests
{
    private const int StatusLeft = 185, StatusRight = 215, EffortLeft = 218, EffortRight = 236;

    private static bool Has(ScreenDriver d, int row, int left, int right, byte color)
    {
        var y0 = LineupScreen.FirstRowY + row * LineupScreen.RowPitch;
        return Enumerable.Range(y0, 5).SelectMany(y => Enumerable.Range(left, right - left).Select(x => d.Surface.Pixels[y * Surface.Width + x]))
            .Contains(color);
    }

    private static void AssertInjuredRow(ScreenDriver d, int row, PlayerRole role)
    {
        d.Frame();
        Assert.True(Has(d, row, StatusLeft, StatusRight, 0x10));
        Assert.False(Has(d, row, StatusLeft, StatusRight, TeamUi.RoleColor(role)));
        Assert.True(Has(d, row, EffortLeft, EffortRight, TeamUi.RoleColor(role))); // Spalte E in der Farbe der Zeile
    }

    /// <summary>
    /// [ORIGINAL] „VERL.“ steht in Farbe 0x10 (Datei 0x422E3), die Spalte E dahinter in der Farbe der Zeile (Nachbildung
    /// <c>r36_aufstellung_reste.py</c>, Abschnitt 4). Vorher hatte auch „VERL.“ die Farbe der Zeile.
    /// </summary>
    [GameDataFact]
    public void Verletzt_InFarbe16_Verein()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var rows = TeamUi.Rows(club).ToList();
        var row = rows.FindIndex(p => p.Role == PlayerRole.Defender && club.Lineup.Contains(p));
        d.Host.Show(new LineupScreen(d.Host, d.Host.Current!));
        d.Frame();
        Assert.True(Has(d, row, StatusLeft, StatusRight, TeamUi.RoleColor(PlayerRole.Defender)));
        rows[row].SetInjuredGames(4);
        AssertInjuredRow(d, row, PlayerRole.Defender);
    }

    [GameDataFact]
    public void Verletzt_InFarbe16_Nationalteam()
    {
        var (d, game) = NationalLineupScreenTests.StartWorldOnly();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        d.OpenTile("Aufstellung");
        Assert.IsType<NationalLineupScreen>(d.Host.Current);
        var row = coach.Rows.ToList().FindIndex(p => p.Role == PlayerRole.Forward);
        coach.Rows[row].SetInjuredGames(4);
        AssertInjuredRow(d, row, PlayerRole.Forward);
    }

    /// <summary>
    /// [ORIGINAL] Klick auf den Kopf des Bundestrainer-Landes: Das Verlassen der Aufstellung schreibt die Länderwerte ohne den Bestraften (0x952C, Datei
    /// 0x4151A), das Verlassen der Taktik den Einsatz des laufenden Spiels (0x48E62, Datei 0x4903E).
    /// </summary>
    [GameDataFact]
    public void Nationalteam_VerlassenImHalt_SchreibtDasLaufendeSpiel()
    {
        var (d, game, coach) = NationalCoachLiveInterventionScreenTests.StartWorldCup();
        var (live, match, side) = NationalCoachLiveInterventionScreenTests.RunToCoachMatch(d, coach);
        var team = side == 0 ? match.HomeTeam! : match.AwayTeam!;
        var boxed = team.Squad!.Players.First(p => p is { Dressed: true, Goalie: false, Position: 2 });
        var place = team.Box.Count;
        Assert.InRange(place, 0, 1);
        team.Box.Add(place, 13);
        boxed.Dressed = false;
        boxed.PenaltyMinutes = 5;
        team.Box.Occupants[place] = boxed;

        d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        Assert.IsType<NationalLineupScreen>(LiveIntervention.Current(d.Host));
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        var (defense, attack, _) = MatchEngine.ManagedTeamValues(team.Squad);
        var stored = game.National.NationalTeamValues(coach.Nation);
        Assert.Equal((defense, attack), (stored.Defense, stored.Attack));

        team.Effort = 1;
        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(coach.Tactics.ShownEffort(0, ScoreSituation.Base) + coach.Tactics.ShownEffort(0, ScoreSituation.Tied), team.Effort);
        Assert.NotEqual(1, team.Effort);
    }
}
