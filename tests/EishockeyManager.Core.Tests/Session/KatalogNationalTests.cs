using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="NationalActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogNationalTests
{
    private static NationalCoach Coach(GameState game) => game.National.NationalCoach!;

    /// <summary>Bundestrainer mit nominiertem Kader, leerer Aufstellung und ausgeschalteter Einstellung „automatisch aufstellen“.</summary>
    private static GameState Appointed()
    {
        var game = Game();
        game.National.AppointNationalCoach(game.Managers[0]);
        game.National.AutoNominate();
        Coach(game).SetAutoLineup(false);
        Coach(game).ClearFormation();
        return game;
    }

    /// <summary>Stand, in dem beide Teile des Verlassens wirken: Feld 0x26 ist alt, die Aufstellung leer, die Einstellung an.</summary>
    private static GameState TacticsOpen()
    {
        var game = Appointed();
        Coach(game).Tactics.EffortMode = TacticMode.Semi;
        Coach(game).Tactics.SetEffort(0, ScoreSituation.Base, 33);
        Coach(game).SetAutoLineup(true);
        return game;
    }

    /// <summary>Bundestrainer mit aufgestelltem Kader.</summary>
    private static GameState Lined()
    {
        var game = Appointed();
        Coach(game).SetAutoLineup(true);
        Coach(game).CloseTactics(false);
        Assert.NotNull(Coach(game).Formation[Slot]);
        return game;
    }

    private static readonly LineupSlot Slot = LineupSlot.Forward(1, 0);

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.AutoNominate))]
    public void AutoNominate() => SameAsKernel(() => { var game = Game(); game.National.AppointNationalCoach(game.Managers[0]); return game; },
        game => game.National.AutoNominate(), actions => actions.National.AutoNominate());

    /// <summary>Entlassen und wieder aufnehmen; der Klick meint die Zeile der Kandidatenliste.</summary>
    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ToggleNomination))]
    public void ToggleNomination()
    {
        SameAsKernel(Appointed, game => game.National.NationalSquadList().First(m => Coach(game).Contains(m.Player)).Player,
            (game, player) => { Assert.Equal(NominationResult.Removed, game.National.ToggleNomination(player)); return null; },
            (actions, player) => { actions.National.ToggleNomination(player); return null; });
        SameAsKernel(() =>
        {
            var game = Appointed();
            game.National.ToggleNomination(Coach(game).Rows[0]);
            return game;
        }, game => game.National.NationalSquadList().First(m => !Coach(game).Contains(m.Player) && !m.Player.IsForeigner).Player,
            (game, player) => { Assert.Equal(NominationResult.Added, game.National.ToggleNomination(player)); return null; },
            (actions, player) => { actions.National.ToggleNomination(player); return null; });
    }

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ClearFormation))]
    public void ClearFormation() => SameAsKernel(Lined, game => Coach(game).ClearFormation(), actions => actions.National.ClearFormation());

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ClearSlot))]
    public void ClearSlot() => SameAsKernel(Lined, game => Coach(game).ClearSlot(Slot), actions => actions.National.ClearSlot(Slot));

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ClearSlotInMatch))]
    public void ClearSlotInMatch() => SameAsKernel(Lined, game => Coach(game).ClearSlotInMatch(Slot), actions => actions.National.ClearSlotInMatch(Slot));

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ClickPlayer))]
    public void ClickPlayer()
    {
        SameAsKernel(Lined, game => Coach(game).Formation[Slot]!,
            (game, player) => { int? line = null; return (Coach(game).ClickPlayer(player, ref line, false), line); },
            (actions, player) => actions.National.ClickPlayer(player, null, false));
        SameAsKernel(Appointed, game => Coach(game).Rows.First(p => p.Role == Formats.PlayerRole.Forward),
            (game, player) => { int? line = 2; return (Coach(game).ClickPlayer(player, ref line, false), line); },
            (actions, player) => actions.National.ClickPlayer(player, 2, false));
    }

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ClickPlayerInMatch))]
    public void ClickPlayerInMatch() => SameAsKernel(Lined, game => Coach(game).Formation[Slot]!,
        (game, player) => { int? line = 0; return (Coach(game).ClickPlayerInMatch(player, ref line, false), line); },
        (actions, player) => actions.National.ClickPlayerInMatch(player, 0, false, null));

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.SwitchOffAutoLineup))]
    public void SwitchOffAutoLineup() => SameAsKernel(Lined, game => Coach(game).SwitchOffAutoLineup(), actions => actions.National.SwitchOffAutoLineup());

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.LeaveLineup))]
    public void LeaveLineup() => SameAsKernel(Lined, game => game.National.OnNationalLineupLeft(), actions => actions.National.LeaveLineup());

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.PlayFriendly))]
    public void PlayFriendly() => SameAsKernel<object?>(Lined, _ => null, (game, _) => game.National.PlayFriendly(NationalTeams.First, true),
        (actions, _) =>
        {
            var result = actions.National.PlayFriendly(NationalTeams.First, true);
            Assert.Equal(FriendlyResult.Played, result);
            return result;
        });

    /// <summary>Modus „nur Weltkugel“: Das Laden schaltet „WM-Spiele“ wieder ein.</summary>
    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.ReappointCoachAfterLoad))]
    public void ReappointCoachAfterLoad() => SameAsKernel(() =>
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.ToggleClubCompetitions();
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 7);
        game.Continue(); // Sprung zum ersten WM-Tag, Ernennung
        Assert.NotNull(game.National.NationalCoach);
        game.Options.ShowWorldCup = false;
        return game;
    }, game => game.National.ReappointNationalCoachAfterLoad(), actions => actions.National.ReappointCoachAfterLoad());

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.SetAutoLineup))]
    public void SetAutoLineup() => SameAsKernel(Appointed, game => Coach(game).SetAutoLineup(true), actions => actions.National.SetAutoLineup(true));

    [Fact, CatalogAction(typeof(NationalActions), nameof(NationalActions.LeaveTactics))]
    public void LeaveTactics()
    {
        SameAsKernel(TacticsOpen, game => { game.Squads.OnNationalTacticsLeft(); Coach(game).CloseTactics(false); },
            actions => actions.National.LeaveTactics(false));
        SameAsKernel(TacticsOpen, game => game.Squads.OnNationalTacticsLeft(), actions => actions.National.LeaveTactics(null));
    }

    /// <summary>Wie beim Verein: Scheitert die Neuaufstellung nach dem Schreiben des Felds 0x26, bleibt auch davon nichts.</summary>
    [Fact]
    public void LeaveTactics_FehlerInDerNeuaufstellung_SpringtGanzZurueck() => RollsBackCompletely(() =>
        {
            var game = TacticsOpen();
            BreakAutoLineup<Player>(Coach(game));
            return game;
        }, game => game.Squads.OnNationalTacticsLeft(), actions => actions.National.LeaveTactics(false));
}
