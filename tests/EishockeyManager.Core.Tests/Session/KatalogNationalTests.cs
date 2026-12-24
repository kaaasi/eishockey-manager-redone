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
