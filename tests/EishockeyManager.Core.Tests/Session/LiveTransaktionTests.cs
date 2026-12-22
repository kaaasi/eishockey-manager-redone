using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>
/// Live-Tag als Transaktion der Session (<see cref="LiveRun"/>, <c>docs/analyse/p8-session.md</c> F5 A, V4): Der Tageswechsel läuft auf
/// eigenem Thread mit Rückfallpunkt; Minuten, Eingriffe und Abbruch gehören zu ihm.
/// </summary>
public sealed class LiveTransaktionTests
{
    private const int ManagedClub = 2;

    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M", Head = 0, ClubIndex = ManagedClub });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>Treibt einen Live-Tag wie der Live-Bildschirm ohne Eingriff: jede Minute, dann zurückgeben.</summary>
    private static IReadOnlyList<SeasonStep> Drive(LiveRun run)
    {
        while (!run.Completed)
        {
            while (run.Step())
            {
            }
            run.Release();
        }
        return run.Steps!;
    }

    /// <summary>„Tag weiter“ über die Session, bis ein Tag an einer Managerpaarung anhält; die Tage davor laufen ohne Halt durch.</summary>
    private static LiveRun StartUntilHalt(GameSession session, GameState twin)
    {
        for (var day = 0; day < 40; day++)
        {
            var run = session.StartLive();
            if (run.Day is not null)
                return run;
            twin.Seasons.Continue();
            Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
        }
        throw new InvalidOperationException("Kein Live-Halt in 40 Tagen.");
    }

    /// <summary>Ohne Eingriff ist der Live-Tag über die Session gleich wie <see cref="SeasonModule.Continue"/> ohne Anzeige.</summary>
    [Fact]
    public void LiveTag_GleichWieOhneAnzeige()
    {
        var session = new GameSession(NewGame(1));
        var twin = NewGame(1);
        var halts = 0;
        for (var i = 0; i < 10; i++)
        {
            var run = session.StartLive(_ => halts++);
            var steps = Drive(run);
            var twinSteps = twin.Seasons.Continue();
            Assert.Equal(twinSteps.Count, steps.Count);
            Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
            Assert.False(run.Aborted);
        }
        Assert.True(halts > 0);
        Assert.Equal(0, session.Rollbacks);
    }

    /// <summary>
    /// Abbruch an einem Halt nach 25 Minuten und einem Eingriff: Die Session springt auf den Stand vor dem Tag zurück (bytegleich),
    /// <see cref="LiveRun.Aborted"/> ist gesetzt, und der nächste Tag läuft wie beim Zwilling ohne Abbruch.
    /// </summary>
    [Fact]
    public void Abbruch_SpringtAufStandVorDemTag()
    {
        var session = new GameSession(NewGame(4));
        var twin = NewGame(4);
        var before = SaveGame.Save(session.Game);
        var run = StartUntilHalt(session, twin);
        before = SaveGame.Save(twin);
        for (var i = 0; i < 25; i++)
            Assert.True(run.Step());
        var match = run.Day!.Matches.First(m => m.Row is not null && (m.Home.Index == ManagedClub || m.Away.Index == ManagedClub));
        Assert.False(run.BeginIntervention(match.TeamOf(ManagedClub)!, match.Home.Index == ManagedClub ? match.Home : match.Away));
        Assert.True(run.Intervening);

        run.Abort();

        Assert.True(run.Completed);
        Assert.True(run.Aborted);
        Assert.Empty(run.Steps!);
        Assert.Equal(1, session.Rollbacks);
        Assert.False(session.InTransaction);
        Assert.Equal(before, SaveGame.Save(session.Game));
        Drive(session.StartLive());
        twin.Seasons.Continue();
        Assert.Equal(SaveGame.Save(twin), SaveGame.Save(session.Game));
    }

    /// <summary>
    /// Eingriff an einem Halt: <see cref="LiveRun.BeginIntervention"/> setzt den Manager des Vereins am Zug, <see cref="LiveRun.EndIntervention"/>
    /// übernimmt die (unveränderte) Aufstellung und setzt ihn zurück; beides gehört zur Transaktion des Tags (kein eigener Rückfallpunkt).
    /// Ein Verein ohne Manager beginnt keinen Eingriff.
    /// </summary>
    [Fact]
    public void Eingriff_GehoertZumTag()
    {
        var session = new GameSession(NewGame(4));
        var run = StartUntilHalt(session, NewGame(4));
        var match = run.Day!.Matches.First(m => m.Row is not null && (m.Home.Index == ManagedClub || m.Away.Index == ManagedClub));
        var own = match.Home.Index == ManagedClub ? match.Home : match.Away;
        var other = match.Home.Index == ManagedClub ? match.Away : match.Home;
        var current = session.Game.CurrentManager;

        Assert.Null(run.BeginIntervention(match.TeamOf(other.Index)!, other));
        Assert.False(run.Intervening);
        Assert.False(run.EndIntervention());

        Assert.False(run.BeginIntervention(match.TeamOf(ManagedClub)!, own));
        Assert.Equal(0, session.Game.CurrentManager);
        Assert.Throws<InvalidOperationException>(() => run.BeginIntervention(match.TeamOf(ManagedClub)!, own));
        Assert.True(run.EndIntervention());
        Assert.Equal(current, session.Game.CurrentManager);
        Assert.True(session.InTransaction);

        Drive(run);
        Assert.False(run.Aborted);
        Assert.Equal(0, session.Rollbacks);
        Assert.Throws<InvalidOperationException>(() => run.BeginIntervention(match.TeamOf(ManagedClub)!, own));
    }

    /// <summary>Ein Fehler im Spielkern während des Live-Tags springt zurück und kommt beim Aufrufer an.</summary>
    [Fact]
    public void FehlerImSpielkern_SpringtZurueck()
    {
        var session = new GameSession(NewGame(4));
        var twin = NewGame(4);
        var run = StartUntilHalt(session, twin);
        run.Release();
        Assert.True(run.Completed || run.Day is not null);
        Drive(run);
        twin.Seasons.Continue();

        var before = SaveGame.Save(session.Game);
        var failing = false;
        for (var i = 0; i < 40 && !failing; i++)
        {
            before = SaveGame.Save(session.Game);
            var error = Record.Exception(() =>
                Drive(session.StartLive(_ => throw new InvalidOperationException("Fehler am Halt"))));
            if (error is null)
                continue;
            failing = true;
            Assert.IsType<InvalidOperationException>(error);
            Assert.Equal("Fehler am Halt", error.InnerException!.Message);
        }
        Assert.True(failing);
        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(before, SaveGame.Save(session.Game));
    }
}
