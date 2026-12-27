using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Taktik während des Spiels: „automatisch aufstellen“ des Bundestrainers (DGROUP 0x37F, Datei 0x47CA0, 0x5434C) und der gewählte Block je Zug
/// (DGROUP 0xCAE3 + Zug, Datei 0x4832A, 0x48570). Mehrere Manager, damit Zug, Verein und Bundestrainer auseinanderfallen.
/// </summary>
public class TaktikImSpielNationalUndVereinTests
{
    /// <summary>Spiel mit drei Managern; der zweite ist Bundestrainer mit Kader.</summary>
    private static (ScreenDriver Driver, GameState Game, NationalCoach Coach) ThreeManagers()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var (name, club) in new[] { ("A", 2), ("B", 5), ("C", 8) })
            setup.Managers.Add(new ManagerSetup { Name = name, Head = setup.Managers.Count, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 1993);
        game.National.AppointNationalCoach(game.Managers[1]);
        game.National.AutoNominate();
        game.Options.MatchSpeed = 0;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        return (d, game, game.National.NationalCoach!);
    }

    /// <summary>Schrift im Modusfeld des Torwartwechsels: Bildpunkte, die nicht Hintergrund sind (die Farbe ist im Spiel anders, 0x47F5E).</summary>
    private static bool[] ModeText(ScreenDriver d, Screen screen)
    {
        screen.Draw(d.Surface, d.Host.View);
        var r = TacticsScreen.GoalieField;
        return [.. from y in Enumerable.Range(r.Y + 2, r.H - 3)
                   from x in Enumerable.Range(r.X + 1, r.W - 2)
                   select d.Surface.Pixels[y * Surface.Width + x] != 4];
    }

    /// <summary>Soll-Schrift „AUTOM.“ bzw. „MANUELL“ aus dem Taktikbildschirm des Vereins außerhalb des Spiels.</summary>
    private static bool[] Expected(ScreenDriver d, bool auto)
    {
        var club = d.Game.Clubs[d.Game.ActiveManager.ClubIndex];
        var before = club.AutoLineupEnabled;
        club.SetAutoLineupEnabled(auto);
        var text = ModeText(d, new TacticsScreen(d.Host, d.Host.Current!));
        club.SetAutoLineupEnabled(before);
        return text;
    }

    /// <summary>
    /// [ORIGINAL] Der Tageslauf setzt 0x37F vor den Spielen auf 0 (Datei 0x54FE8, 0x555C5): Im Spiel steht beim Bundestrainer immer „MANUELL“, gleich
    /// was er gesichert hat und was der Verein des Managers am Zug eingestellt hat.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, true, true)]
    [InlineData(0, true, false)]
    [InlineData(1, true, true)]
    [InlineData(1, false, true)]
    [InlineData(2, true, false)]
    [InlineData(2, false, false)]
    public void Nationalteam_ImSpiel_ZeigtManuell(int turn, bool club, bool coachAuto)
    {
        var (d, game, coach) = ThreeManagers();
        game.CurrentManager = turn;
        game.Clubs[game.ActiveManager.ClubIndex].SetAutoLineupEnabled(club);
        coach.SetAutoLineup(coachAuto);
        var (auto, manual) = (Expected(d, true), Expected(d, false));
        Assert.NotEqual(auto, manual);

        var back = d.Host.Current!;
        Assert.Equal(manual, ModeText(d, TacticsScreen.ForNational(d.Host, back, () => back, inMatch: true)));
        // Außerhalb des Spiels gilt die Einstellung des Bundestrainers, beim Verein die des Managers am Zug.
        Assert.Equal(coachAuto ? auto : manual, ModeText(d, TacticsScreen.ForNational(d.Host, back, () => back)));
        Assert.Equal(club ? auto : manual, ModeText(d, new TacticsScreen(d.Host, back)));
    }

    /// <summary>Ganzer Weg im WM-Spiel: Rechtsklick auf das Wappen, Anzeige, Verlassen. Verein und Bundestrainer bleiben, wie sie sind.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nationalteam_LiveSpiel_VerlassenStelltNiemandenNeuAuf(bool clubAuto)
    {
        var (d, game, coach) = NationalCoachLiveInterventionScreenTests.StartWorldCup();
        var (live, _, side) = NationalCoachLiveInterventionScreenTests.RunToCoachMatch(d, coach);
        var club = game.Clubs[game.Managers[coach.Manager].ClubIndex];
        club.ClearLineup(); // eine Neuaufstellung würde auffallen
        club.SetAutoLineupEnabled(clubAuto);
        var coachAuto = coach.AutoLineupEnabled;
        var formation = LineupSlot.All.Select(s => coach.Formation[s]).ToArray();
        var manual = Expected(d, false);

        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        var tactics = Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        Assert.True(tactics.InMatch);
        Assert.Equal(manual, ModeText(d, tactics));
        d.Click(TacticsScreen.GoalieArrows.X + 4, TacticsScreen.GoalieArrows.Y + 2);
        Assert.Equal(manual, ModeText(d, tactics));
        d.RightClick(5, 5);

        Assert.Same(live, d.Host.Current);
        Assert.Equal(clubAuto, club.AutoLineupEnabled);
        Assert.Equal(coachAuto, coach.AutoLineupEnabled);
        Assert.Equal(0, club.Lineup.Count);
        Assert.Equal(formation, LineupSlot.All.Select(s => coach.Formation[s]));
    }
}
