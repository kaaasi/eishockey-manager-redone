using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="OptionActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogAblaufTests
{
    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleScrolling))]
    public void ToggleScrolling() => SameAsKernel(() => Game(), game => game.ActiveManager.ToggleScrolling(), actions => actions.Options.ToggleScrolling());

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.SetMatchSpeed))]
    public void SetMatchSpeed() => SameAsKernel(() => Game(), game => game.Options.SetMatchSpeed(40), actions => actions.Options.SetMatchSpeed(40));

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleReport))]
    public void ToggleReport() => SameAsKernel(() => Game(), game => game.Options.ToggleReport(ReportKind.Results, League.ZweiteLiga),
        actions => actions.Options.ToggleReport(GameOptions.ReportIndex(ReportKind.Results, League.ZweiteLiga)));

    /// <summary>Darstellung 2 (stehendes Eis), gesperrt am Live-Halt.</summary>
    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.NextLiveMode))]
    public void NextLiveMode()
    {
        foreach (var blocked in new[] { true, false })
            SameAsKernel<object?>(() =>
            {
                var game = Game();
                game.Options.LiveMode = GameOptions.PermanentRinkLiveMode - 1;
                return game;
            }, _ => null, (game, _) => { game.Options.NextLiveMode(blocked); return game.Options.LiveMode; },
            (actions, _) =>
            {
                var mode = actions.Options.NextLiveMode(blocked);
                Assert.Equal(blocked ? 0 : GameOptions.PermanentRinkLiveMode, mode);
                return mode;
            });
    }

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleDebCup))]
    public void ToggleDebCup() => SameAsKernel(() => Game(), game => game.Options.ShowDebCup ^= true, actions => actions.Options.ToggleDebCup());

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleEuropeanCup))]
    public void ToggleEuropeanCup() => SameAsKernel(() => Game(), game => game.Options.ShowEuropeanCup ^= true,
        actions => actions.Options.ToggleEuropeanCup());

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleWorldCup))]
    public void ToggleWorldCup() => SameAsKernel(() => Game(), game => game.ToggleWorldCupOption(), actions => actions.Options.ToggleWorldCup());

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleManagerDayMinuteLoop))]
    public void ToggleManagerDayMinuteLoop() => SameAsKernel(() => Game(), game => game.Options.ManagerDayMinuteLoop ^= true,
        actions => actions.Options.ToggleManagerDayMinuteLoop());

    [Fact, CatalogAction(typeof(OptionActions), nameof(OptionActions.ToggleWatch))]
    public void ToggleWatch() => SameAsKernel(() => Game(), game => game.ToggleWatch(game.Clubs[9]), actions => actions.Options.ToggleWatch(9));
}
