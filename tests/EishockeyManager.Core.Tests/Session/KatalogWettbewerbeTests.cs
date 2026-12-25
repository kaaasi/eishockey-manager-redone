using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="CupActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogWettbewerbeTests
{
    [Fact, CatalogAction(typeof(CupActions), nameof(CupActions.DrawDebCupLive))]
    public void DrawDebCupLive() => SameAsKernel<object?>(() => Game(), _ => null, (game, _) => string.Join(",", game.Cups.OnDebCupDrawLive(16)),
        (actions, _) => string.Join(",", actions.Cups.DrawDebCupLive(16)));
}
