using System.Reflection;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>Der Test deckt diese Aktion des Katalogs ab (<see cref="KatalogAbdeckungTests"/>).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CatalogActionAttribute(Type catalog, string action) : Attribute
{
    public Type Catalog { get; } = catalog;
    public string Action { get; } = action;
}

/// <summary>
/// Aufbau und Prüfung für die Tests des Aktionskatalogs (<see cref="GameActions"/>, ohne Originaldaten): Eine Aktion ist genau eine
/// Transaktion der Session und ergibt denselben Spielstand wie der direkte Aufruf des Spielkerns, auch mit Verweisen aus dem Stand vor
/// einem Rücksprung.
/// </summary>
internal static class KatalogProbe
{
    /// <summary>Synthetischer Spielstand mit zwei Managern (Vereine 2 und 5) und vollem Konto.</summary>
    public static GameState Game(int seed = 7)
    {
        var setup = new GameSetup { DebCup = false };
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 5 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        foreach (var manager in game.Managers)
            manager.SetMoney(50_000_000);
        return game;
    }

    public static Club OwnClub(GameState game) => game.Clubs[game.ActiveManager.ClubIndex];

    /// <summary>Verkäuflicher Stürmer des Vereins.</summary>
    public static Player Forward(Club club) =>
        club.Players.First(p => p.Role == Formats.PlayerRole.Forward && !p.OnLoan && p.UnsolicitedOffer is null && p.Available);

    /// <summary>
    /// Vergleicht <paramref name="action"/> über die Session mit dem direkten Aufruf <paramref name="kernel"/>: gleiches Ergebnis (als Werte,
    /// nicht als Verweise), gleicher Spielstand, genau eine Transaktion. Zweiter Lauf: <paramref name="pick"/> liefert die Verweise vor
    /// einem Rücksprung, die Aktion läuft danach auf dem neuen Objekt. <paramref name="changes"/>: ändert die Aktion den Spielstand?
    /// </summary>
    public static void SameAsKernel<T>(Func<GameState> create, Func<GameState, T> pick, Func<GameState, T, object?> kernel,
        Func<GameActions, T, object?> action, bool changes = true)
    {
        foreach (var rollback in new[] { false, true })
        {
            // Nach einem Rücksprung ist der Stand frisch geladen (Mengen in der Folge des Ladens); der direkte Aufruf beginnt dann ebenso.
            var direct = rollback ? SaveGame.Load(SaveGame.Save(create())).Game! : create();
            var picked = pick(direct);
            var before = SaveGame.Save(direct);
            var result = kernel(direct, picked);
            var after = SaveGame.Save(direct);
            Assert.Equal(changes, !before.AsSpan().SequenceEqual(after));

            var session = new GameSession(create());
            picked = pick(session.Game);
            if (rollback)
                Rollback(session);
            Assert.Equal(before, SaveGame.Save(session.Game));
            Assert.Equal(result, action(session.Actions, picked));
            Assert.Equal(1, session.Commits);
            Assert.Equal(rollback ? 1 : 0, session.Rollbacks);
            Assert.Equal(after, SaveGame.Save(session.Game));
        }
    }

    /// <summary>Wie oben ohne Verweise und ohne Ergebnis.</summary>
    public static void SameAsKernel(Func<GameState> create, Action<GameState> kernel, Action<GameActions> action, bool changes = true) =>
        SameAsKernel<object?>(create, _ => null, (game, _) => { kernel(game); return null; }, (actions, _) => { action(actions); return null; },
            changes);

    /// <summary>
    /// Mehrteilige Aktion mit Fehler im zweiten Teil: Der erste hat schon geschrieben (<paramref name="firstPart"/> ändert den Stand), danach
    /// springt die Session ganz zurück. <paramref name="create"/> baut einen Stand, an dem nur der zweite Teil scheitert.
    /// </summary>
    public static void RollsBackCompletely(Func<GameState> create, Action<GameState> firstPart, Action<GameActions> action)
    {
        var direct = create();
        var before = SaveGame.Save(direct);
        firstPart(direct);
        Assert.NotEqual(before, SaveGame.Save(direct));

        var session = new GameSession(create());
        var game = session.Game;
        Assert.Throws<InvalidOperationException>(() => action(session.Actions));
        Assert.Equal((0, 1), (session.Commits, session.Rollbacks));
        Assert.NotSame(game, session.Game);
        Assert.Equal(before, SaveGame.Save(session.Game));
        Assert.NotEqual(before, SaveGame.Save(game)); // das verworfene Objekt trägt den halben Stand
    }

    /// <summary>
    /// Lässt nur die Neuaufstellung von Verein bzw. Bundestrainer scheitern: Die Menge der Eingesetzten lässt sich lesen und speichern, wirft
    /// aber beim Eintragen.
    /// </summary>
    public static void BreakAutoLineup<T>(object team) =>
        team.GetType().GetField("_dressed", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(team, new HashSet<T>(new FailingComparer<T>()));

    private sealed class FailingComparer<T> : IEqualityComparer<T>
    {
        public bool Equals(T? x, T? y) => throw new InvalidOperationException("Neuaufstellung scheitert");

        public int GetHashCode(T value) => throw new InvalidOperationException("Neuaufstellung scheitert");
    }

    /// <summary>Eine gescheiterte Aktion: Der Spielstand ist danach ein neues Objekt mit denselben Werten.</summary>
    public static void Rollback(GameSession session)
    {
        var game = session.Game;
        Assert.Throws<InvalidOperationException>(() => session.Do(_ => throw new InvalidOperationException("Probe")));
        Assert.NotSame(game, session.Game);
    }
}
