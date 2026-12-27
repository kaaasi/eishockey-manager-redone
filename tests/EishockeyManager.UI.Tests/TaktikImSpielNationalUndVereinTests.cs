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

    /// <summary>Bis in das erste Live-Spiel eines Managervereins.</summary>
    private static LiveMatchScreen RunToLiveMatch(ScreenDriver d)
    {
        for (var i = 0; d.Host.Current is not LiveMatchScreen; i++)
        {
            Assert.True(i < 5000, "kein Live-Spiel");
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else
                d.Frame();
        }
        d.Frames(300);
        return Assert.IsType<LiveMatchScreen>(d.Host.Current);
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
    /// [ORIGINAL] Der Tageslauf setzt 0x37F vor seinen Spielen auf 0 (Datei 0x54FE8, 0x555C5): Dort steht beim Bundestrainer immer „MANUELL“, gleich
    /// was er gesichert hat und was der Verein des Managers am Zug eingestellt hat. Freundschaftsspiele zeigt das Remake nicht live.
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

    /// <summary>
    /// Vereinsfeld 0x26 (<see cref="Tactics.MatchEffort"/>) im Spiel: Weder der Eingriff noch das Verlassen des Taktikbildschirms schreibt es, beim
    /// angeklickten Team wie bei allen anderen; der geänderte Einsatz steht in der Taktik. [APPROX] Das Original schreibt es auch hier beim
    /// Verlassen (Datei 0x4902B–0x4903E), im Remake erst das Spielende.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LiveSpiel_VerlassenSchreibtFeld26Nicht(bool national)
    {
        ScreenDriver d;
        GameState game;
        LiveMatchScreen live;
        int side;
        Tactics tactics;
        if (national)
        {
            (d, game, var coach) = NationalCoachLiveInterventionScreenTests.StartWorldCup();
            (live, _, side) = NationalCoachLiveInterventionScreenTests.RunToCoachMatch(d, coach);
            tactics = game.National.NationFieldTactics(NationalTeams.Germany);
            Assert.Same(coach.Tactics, tactics);
        }
        else
        {
            (d, game, _) = ThreeManagers();
            live = RunToLiveMatch(d);
            var match = live.Session.Shown[0];
            side = match.HomeTeam!.Managed ? 0 : 1;
            tactics = (side == 0 ? match.Home : match.Away).Tactics;
        }
        tactics.EffortMode = TacticMode.Semi;
        tactics.SetEffort(0, ScoreSituation.Base, 50);
        tactics.SetEffort(0, ScoreSituation.Tied, 10);
        tactics.RecordMatchFields(33, 2); // das Verlassen außerhalb des Spiels schriebe 50 + Zuschlag
        (int, int)[] Fields() => [.. game.Clubs.Select(c => c.Tactics).Append(game.National.NationFieldTactics(NationalTeams.Germany))
            .Select(t => (t.MatchEffort, t.MatchAttack))];
        var before = Fields();

        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        Assert.True(Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host)).InMatch);
        var arrows = TacticsScreen.SituationArrows(ScoreSituation.Tied, attack: false);
        d.Click(arrows.X + 4, arrows.Y + 2);
        Assert.NotEqual(10, tactics.Effort(0, ScoreSituation.Tied)); // der Klick kam an
        Assert.Equal(before, Fields());
        d.RightClick(5, 5);

        Assert.Same(live, d.Host.Current);
        Assert.Equal((33, 2), (tactics.MatchEffort, tactics.MatchAttack));
        Assert.Equal(before, Fields());
    }

    /// <summary>Verschiedene Blöcke je Zug: Manager 0–2 → 1, 2, 3, Bundestrainer (Zug 5) → 0.</summary>
    private static void SetBlocks(GameState game)
    {
        for (var turn = 0; turn < 3; turn++)
            game.Squads.SetTacticsBlockOfTurn(turn, turn + 1);
        game.Squads.SetTacticsBlockOfTurn(GameState.NationalCoachTurn, 0);
    }

    private static int[] Blocks(GameState game) => [.. new[] { 0, 1, 2, GameState.NationalCoachTurn }.Select(game.Squads.TacticsBlockOfTurn)];

    private static void ClickTab(ScreenDriver d, int block) =>
        d.Click(TacticsScreen.BlockTab(block).X + 4, TacticsScreen.BlockTab(block).Y + 4);

    /// <summary>[ORIGINAL] Datei 0x4832A/0x48570: Jeder Zug liest und schreibt seinen eigenen Block, im Spiel (Verein, Nationalteam) wie im Menü.</summary>
    [GameDataTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Block_JeZug(bool national, bool inMatch)
    {
        for (var turn = 0; turn < 3; turn++)
        {
            var (d, game, _) = ThreeManagers();
            SetBlocks(game);
            game.CurrentManager = turn;
            var back = d.Host.Current!;
            var mode = InterventionMode.Tactics;
            var screen = (national, inMatch) switch
            {
                (true, true) => LiveIntervention.OpenNational(d.Host, back, mode),
                (true, false) => TacticsScreen.ForNational(d.Host, back, () => back),
                (false, true) => LiveIntervention.Open(d.Host, back, mode),
                _ => new TacticsScreen(d.Host, back),
            };
            d.Host.Show(screen);
            d.Frame();
            var tactics = Assert.IsType<TacticsScreen>(screen);
            var expected = Blocks(game);
            var slot = national ? 3 : turn;
            Assert.Equal(expected[slot], tactics.Block);

            var chosen = (expected[slot] + 2) % 4;
            ClickTab(d, chosen);
            Assert.Equal(chosen, tactics.Block);
            expected[slot] = chosen;
            Assert.Equal(expected, Blocks(d.Game));
        }
    }

    /// <summary>
    /// Ganzer Weg im Live-Spiel: Der Eingriff gehört dem Manager des angeklickten Vereins, auch wenn ein anderer am Zug ist (Datei 0x5434C). Die
    /// Wahl bleibt nach dem Spiel im Taktikbildschirm dieses Managers stehen.
    /// </summary>
    [GameDataFact]
    public void Verein_LiveSpiel_BlockDesManagersDesAngeklicktenVereins()
    {
        var (d, game, _) = ThreeManagers();
        SetBlocks(game);
        var live = RunToLiveMatch(d);
        var match = live.Session.Shown[0];
        var side = match.HomeTeam!.Managed ? 0 : 1;
        var clicked = side == 0 ? match.Home : match.Away;
        var manager = game.Managers.ToList().FindIndex(m => m.ClubIndex == clicked.Index);
        game.CurrentManager = (manager + 1) % 3;

        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        var tactics = Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));
        Assert.Equal(manager, game.CurrentManager);
        Assert.Equal(manager + 1, tactics.Block);
        ClickTab(d, 0);
        d.RightClick(5, 5);

        Assert.Same(live, d.Host.Current);
        Assert.Equal((manager + 1) % 3, game.CurrentManager);
        var expected = new[] { 1, 2, 3, 0 };
        expected[manager] = 0;
        Assert.Equal(expected, Blocks(game));
        game.CurrentManager = manager;
        Assert.Equal(0, new TacticsScreen(d.Host, live).Block);
    }
}
