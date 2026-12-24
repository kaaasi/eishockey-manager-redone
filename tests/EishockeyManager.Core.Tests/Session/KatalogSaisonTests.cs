using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Aktionskatalog <see cref="SeasonActions"/>: jede Aktion über die Session wie der direkte Aufruf (<see cref="KatalogProbe"/>).</summary>
public sealed class KatalogSaisonTests
{
    /// <summary>Stand nach dem letzten Tag der Saison (Zeitleiste) und derselbe in den Verhandlungen des Saisonwechsels.</summary>
    private static readonly Lazy<(byte[] Over, byte[] Renewals)> SeasonEnd = new(() =>
    {
        var game = Game();
        for (var step = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; step++)
        {
            Assert.True(step < 1_000, "Saison endet nicht");
            game.Continue();
        }
        var over = SaveGame.Save(game);
        game.Seasons.StartNextSeasonWithRenewals();
        return (over, SaveGame.Save(game));
    });

    private static GameState Over() => SaveGame.Load(SeasonEnd.Value.Over).Game!;

    private static GameState Renewals() => SaveGame.Load(SeasonEnd.Value.Renewals).Game!;

    [Fact, CatalogAction(typeof(SeasonActions), nameof(SeasonActions.ShowSeasonEndManager))]
    public void ShowSeasonEndManager()
    {
        SameAsKernel(() => { var game = Over(); game.CurrentManager = 0; return game; }, game => game.Seasons.ShowSeasonEndManager(1),
            actions => actions.Seasons.ShowSeasonEndManager(1));
        SameAsKernel(() => { var game = Over(); game.CurrentManager = 1; return game; }, game => game.Seasons.ShowSeasonEndManager(0),
            actions => actions.Seasons.ShowSeasonEndManager(0));
    }

    [Fact, CatalogAction(typeof(SeasonActions), nameof(SeasonActions.StartNextSeasonWithRenewals))]
    public void StartNextSeasonWithRenewals() => SameAsKernel(Over, game => game.Seasons.StartNextSeasonWithRenewals(),
        actions => actions.Seasons.StartNextSeasonWithRenewals());

    [Fact, CatalogAction(typeof(SeasonActions), nameof(SeasonActions.SwitchToRenewalManager))]
    public void SwitchToRenewalManager() => SameAsKernel(() => Game(), game => game.Seasons.SwitchToRenewalManager(1),
        actions => actions.Seasons.SwitchToRenewalManager(1));

    /// <summary>Samt den Einträgen der Bestenliste, die der Bildschirm danach liest.</summary>
    [Fact, CatalogAction(typeof(SeasonActions), nameof(SeasonActions.ReturnToFirstActiveManager))]
    public void ReturnToFirstActiveManager()
    {
        SameAsKernel<object?>(Renewals, _ => null,
            (game, _) => { game.Seasons.ReturnToFirstActiveManager(); return string.Join("; ", game.SeasonChangeHighscoreEntries); },
            (actions, _) => { actions.Seasons.ReturnToFirstActiveManager(); return string.Join("; ", actions.View.Game.SeasonChangeHighscoreEntries); });
        // Beide Teile des Wechsels an einem Objekt wie im Bildschirm: Die Einträge überdauern die Aktionen.
        var direct = Over();
        direct.Seasons.StartNextSeason();
        var session = new GameSession(Over());
        session.Actions.Seasons.StartNextSeasonWithRenewals();
        foreach (var manager in session.Game.Managers)
            foreach (var player in session.Game.Transfers.PendingRenewals(manager).ToList())
                session.Game.Transfers.CancelRenewal(manager, player);
        session.Actions.Seasons.ReturnToFirstActiveManager();
        Assert.Equal(direct.SeasonChangeHighscoreEntries.Count, session.Game.SeasonChangeHighscoreEntries.Count);
    }

    /// <summary>Angenommen; abgelehnt (Verein vergeben) bleibt der Stand gleich und es gibt keinen Rücksprung.</summary>
    [Fact, CatalogAction(typeof(SeasonActions), nameof(SeasonActions.TryAddManagers))]
    public void TryAddManagers()
    {
        // Je Aufruf neue Zeilen: Der Kern übernimmt die Objekte in die Spielvorbereitung.
        static ManagerSetup[] Rows(int secondClub) =>
            [new() { Name = "C", Head = 2, ClubIndex = 8 }, new() { Name = "D", Head = 3, ClubIndex = secondClub }];
        SameAsKernel<object?>(() => Game(), _ => null, (game, _) => game.Seasons.AddManagers(Rows(9)).Count == 2,
            (actions, _) => actions.Seasons.TryAddManagers(Rows(9)));

        const int taken = 5;
        Assert.Throws<ArgumentException>(() => Game().Seasons.AddManagers(Rows(taken)));
        SameAsKernel<object?>(() => Game(), _ => null, (_, _) => false, (actions, _) => actions.Seasons.TryAddManagers(Rows(taken)), changes: false);
    }
}
