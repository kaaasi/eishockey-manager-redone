using EishockeyManager.Tests.Support;
using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="SquadActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogKaderTests
{
    /// <summary>Aufgestellter Kader ohne „automatisch aufstellen“.</summary>
    private static GameState Lined()
    {
        var game = Game();
        OwnClub(game).AutoLineup();
        OwnClub(game).SetAutoLineupEnabled(false);
        return game;
    }

    /// <summary>Leere Aufstellung ohne „automatisch aufstellen“.</summary>
    private static GameState Empty()
    {
        var game = Lined();
        OwnClub(game).ClearLineup();
        return game;
    }

    private static LineupGrid Grid(GameState game) => LineupGrid.Build(OwnClub(game).Lineup);

    private static LineupSlot Placed(GameState game) => LineupSlot.All.First(s => !s.IsSixthSkater && OwnClub(game).Lineup[s] is not null);

    /// <summary>Für den eigenen Verein und das Nationalteam (Bundestrainer am Zug).</summary>
    private static void BothTactics(Action<Tactics>? prepare, Action<Tactics> kernel, Action<GameActions, bool> action)
    {
        foreach (var national in new[] { false, true })
        {
            Tactics Of(GameState game) => national ? game.National.NationalCoach!.Tactics : OwnClub(game).Tactics;
            SameAsKernel(() =>
            {
                var game = Game();
                game.National.AppointNationalCoach(game.Managers[0]);
                prepare?.Invoke(Of(game));
                return game;
            }, game => kernel(Of(game)), actions => action(actions, national));
        }
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ApplyAutoLineup))]
    public void ApplyAutoLineup() => SameAsKernel(() => { var game = Empty(); OwnClub(game).SetAutoLineupEnabled(true); return game; },
        game => OwnClub(game).ApplyAutoLineup(), actions => actions.Squads.ApplyAutoLineup());

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SwitchOffAutoLineup))]
    public void SwitchOffAutoLineup() => SameAsKernel(() => Game(), game => OwnClub(game).SetAutoLineupEnabled(false),
        actions => actions.Squads.SwitchOffAutoLineup());

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetAutoLineup))]
    public void SetAutoLineup() => SameAsKernel(Lined, game => OwnClub(game).SetAutoLineup(true), actions => actions.Squads.SetAutoLineup(true));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ClearLineup))]
    public void ClearLineup() => SameAsKernel(Lined, game => OwnClub(game).ClearLineup(), actions => actions.Squads.ClearLineup());

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ClearLineupSlot))]
    public void ClearLineupSlot() => SameAsKernel(Lined, game => (Slot: Placed(game), Grid: Grid(game)),
        (game, p) => { OwnClub(game).ClearLineupSlot(p.Slot, p.Grid); return null; },
        (actions, p) => { actions.Squads.ClearLineupSlot(p.Slot, p.Grid); return null; });

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ClearLineupSlotInMatch))]
    public void ClearLineupSlotInMatch() => SameAsKernel(Lined, game => (Slot: Placed(game), Grid: Grid(game)),
        (game, p) => { OwnClub(game).ClearLineupSlotInMatch(p.Slot, p.Grid); return null; },
        (actions, p) => { actions.Squads.ClearLineupSlotInMatch(p.Slot, p.Grid); return null; });

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ClickPlayer))]
    public void ClickPlayer()
    {
        SameAsKernel(Empty, game => (Player: Forward(OwnClub(game)), Grid: Grid(game)),
            (game, p) => { int? line = 1; return (OwnClub(game).ClickPlayer(p.Player, ref line, false, p.Grid), line); },
            (actions, p) => actions.Squads.ClickPlayer(p.Player, 1, false, p.Grid));
        // Aufgestellter Spieler: Er kommt heraus, seine Reihe ist gewählt.
        SameAsKernel(Lined, game => (Player: OwnClub(game).Lineup[LineupSlot.Forward(1, 0)]!, Grid: Grid(game)),
            (game, p) => { int? line = null; return (OwnClub(game).ClickPlayer(p.Player, ref line, false, p.Grid), line); },
            (actions, p) => actions.Squads.ClickPlayer(p.Player, null, false, p.Grid));
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.ClickPlayerInMatch))]
    public void ClickPlayerInMatch() => SameAsKernel(Lined, game => (Player: OwnClub(game).Lineup[LineupSlot.Forward(1, 0)]!, Grid: Grid(game)),
        (game, p) => { int? line = 0; return (OwnClub(game).ClickPlayerInMatch(p.Player, ref line, false, p.Grid), line); },
        (actions, p) => actions.Squads.ClickPlayerInMatch(p.Player, 0, false, p.Grid));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.LeaveLineup))]
    public void LeaveLineup() => SameAsKernel(Empty, game => game.OnLineupLeft(OwnClub(game)), actions => actions.Squads.LeaveLineup());

    /// <summary>Stand, in dem beide Teile des Verlassens wirken: Feld 0x26 ist alt, die Aufstellung leer, die Einstellung an.</summary>
    private static GameState TacticsOpen()
    {
        var game = Empty();
        var tactics = OwnClub(game).Tactics;
        tactics.EffortMode = TacticMode.Semi;
        tactics.SetEffort(0, ScoreSituation.Base, 33);
        OwnClub(game).SetAutoLineupEnabled(true);
        return game;
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.LeaveTactics))]
    public void LeaveTactics()
    {
        SameAsKernel(TacticsOpen, game => { game.Squads.OnTacticsLeft(OwnClub(game)); OwnClub(game).CloseTactics(false); },
            actions => actions.Squads.LeaveTactics(false));
        SameAsKernel(TacticsOpen, game => game.Squads.OnTacticsLeft(OwnClub(game)), actions => actions.Squads.LeaveTactics(null));
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetTacticsBlock))]
    public void SetTacticsBlock()
    {
        foreach (var national in new[] { false, true })
            SameAsKernel(() => Game(), game =>
            {
                game.SetTacticsBlock(national, 2);
                if (!national)
                    OwnClub(game).Tactics.SelectTab(2);
            }, actions => actions.Squads.SetTacticsBlock(national, 2));
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetLineChange))]
    public void SetLineChange() => BothTactics(null, t => t.LineChange = LineChangeMode.MinutesPreset,
        (actions, national) => actions.Squads.SetLineChange(national, LineChangeMode.MinutesPreset));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetEffortMode))]
    public void SetEffortMode() => BothTactics(t => t.RecordAutoLine(50, 50), t => t.SwitchEffortMode(TacticMode.Semi, 0),
        (actions, national) => actions.Squads.SetEffortMode(national, TacticMode.Semi));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetAttackMode))]
    public void SetAttackMode() => BothTactics(t => t.RecordAutoLine(50, 50), t => t.SwitchAttackMode(TacticMode.Semi, 0),
        (actions, national) => actions.Squads.SetAttackMode(national, TacticMode.Semi));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.StepMinutes))]
    public void StepMinutes()
    {
        BothTactics(t => t.LineChange = LineChangeMode.MinutesPreset, t => t.SetMinutes(2, true, t.Minutes(2, true) + 1),
            (actions, national) => actions.Squads.StepMinutes(national, 2, true, 1));
        SameAsKernel(() => Game(), _ => { }, actions => actions.Squads.StepMinutes(false, 2, true, 1), changes: false); // ohne Vorgabe gesperrt
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.StepEffort))]
    public void StepEffort()
    {
        BothTactics(t => t.EffortMode = TacticMode.Semi, t => { t.SetEffort(1, ScoreSituation.Tied, t.Effort(1, ScoreSituation.Tied) + 1); t.StoreShownLine(1); },
            (actions, national) => actions.Squads.StepEffort(national, 1, ScoreSituation.Tied, 1));
        SameAsKernel(() => Game(), _ => { }, actions => actions.Squads.StepEffort(false, 1, ScoreSituation.Tied, 1), changes: false); // „AUTOM.“
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.StepAttack))]
    public void StepAttack()
    {
        BothTactics(t => t.AttackMode = TacticMode.Semi, t => { t.SetAttack(1, ScoreSituation.Tied, t.Attack(1, ScoreSituation.Tied) + 1); t.StoreShownLine(1); },
            (actions, national) => actions.Squads.StepAttack(national, 1, ScoreSituation.Tied, 1));
        SameAsKernel(() => Game(), _ => { }, actions => actions.Squads.StepAttack(false, 1, ScoreSituation.Tied, 1), changes: false); // „AUTOM.“
    }

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.SetTraining))]
    public void SetTraining() => SameAsKernel(() => Game(), game => game.ActiveManager.Training[3, 2] = (TrainingKind)5,
        actions => actions.Squads.SetTraining(3, 2, (TrainingKind)5));

    [Fact, CatalogAction(typeof(SquadActions), nameof(SquadActions.NegotiateContract))]
    public void NegotiateContract() => SameAsKernel(() => Game(), game => Forward(OwnClub(game)),
        (game, player) => Contracts.Negotiate(game, game.ActiveManager, player, 3, player.MonthlySalary * 2, false, false),
        (actions, player) => actions.Squads.NegotiateContract(player,
            Contracts.EnterYears(actions.View.Game, actions.View.Game.ActiveManager, player, Contracts.OpenFields(player), 3)
                .EnterSalary(player.MonthlySalary * 2), false));

    /// <summary>„Abbruch“ (ohne Felder) verbraucht ein Verlängerungsangebot.</summary>
    [Fact]
    public void NegotiateContract_Cancelled() => SameAsKernel(() =>
        {
            var game = Game();
            var player = Forward(OwnClub(game));
            player.With(notice: ContractNotice.Offered, noticeYears: 2, contractYears: 1);
            return game;
        }, game => Forward(OwnClub(game)),
        (game, player) => { Contracts.CancelNegotiation(game, player); return player.Notice; },
        (actions, player) => { Assert.Null(actions.Squads.NegotiateContract(player, null, false)); return actions.View.Game.Current(player).Notice; });

    /// <summary>
    /// Verlassen der Taktik ist zweiteilig (Feld 0x26, dann Neuaufstellung): Scheitert die Neuaufstellung, bleibt auch vom ersten Teil nichts.
    /// </summary>
    [Fact]
    public void LeaveTactics_FehlerInDerNeuaufstellung_SpringtGanzZurueck() => RollsBackCompletely(() =>
        {
            var game = TacticsOpen();
            BreakAutoLineup<int>(OwnClub(game));
            return game;
        }, game => game.Squads.OnTacticsLeft(OwnClub(game)), actions => actions.Squads.LeaveTactics(false));
}
