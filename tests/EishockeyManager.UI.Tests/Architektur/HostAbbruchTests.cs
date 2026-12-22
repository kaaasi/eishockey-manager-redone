using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Abbruch am Host: Wirft ein Bildschirm, während ein Live-Tag an einem Halt wartet, bricht <see cref="ScreenHost.Update"/> den Tag ab
/// (<see cref="LiveRun.Abort"/>), auch ohne <see cref="LiveIntervention.Act{T}(LiveRun, Func{T})"/>. Die Session steht danach bytegleich
/// auf dem Stand vor dem Tag und außerhalb jeder Transaktion; der Teilzustand der Aktion ist verworfen.
/// </summary>
public sealed class HostAbbruchTests
{
    /// <summary>Bildschirm, dessen Eingabe eine Aktion mit Teilzustand ausführt und dann wirft (wie ein fehlerhafter Eingriffsbildschirm).</summary>
    private sealed class FailingScreen(ScreenHost host, int manager) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) =>
            actions.Do(game =>
            {
                game.CurrentManager = manager + 1;
                throw new InvalidOperationException("Fehler im Bildschirm");
            });
    }

    [GameDataFact]
    public void FehlerEinesBildschirmsAmHalt_BrichtDenTagAb()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.Options.MatchSpeed = 0;
        var session = d.Host.Session!;
        var before = SaveGame.Save(session.Game);
        var manager = session.Game.CurrentManager;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        for (var i = 0; i < 300; i++)
            d.Frame();
        var run = live.Session.Run;
        Assert.NotNull(run.Day);
        Assert.Same(run, session.CurrentLive);
        Assert.True(session.InTransaction);
        var game = session.Game;

        d.Host.Show(new FailingScreen(d.Host, manager));
        var error = Assert.Throws<InvalidOperationException>(() => d.Frame());

        Assert.Equal("Fehler im Bildschirm", error.Message);
        Assert.True(run.Aborted);
        Assert.True(run.Completed);
        Assert.False(session.InTransaction);
        Assert.Equal(1, session.Rollbacks);
        Assert.NotSame(game, session.Game);
        Assert.Equal(before, SaveGame.Save(session.Game));
    }

    /// <summary>Bildschirm, dessen Zeichnen wirft.</summary>
    private sealed class FailingDrawScreen(ScreenHost host) : Screen(host)
    {
        public override void Draw(Surface surface, GameView view) => throw new InvalidOperationException("Fehler beim Zeichnen");
    }

    /// <summary>Fehler beim Zeichnen am Halt: wie bei der Eingabe endet der Tag, der Stand ist bytegleich der von vorher.</summary>
    [GameDataFact]
    public void FehlerBeimZeichnenAmHalt_BrichtDenTagAb()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.Options.MatchSpeed = 0;
        var session = d.Host.Session!;
        var before = SaveGame.Save(session.Game);
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        for (var i = 0; i < 300; i++)
            d.Frame();
        var run = live.Session.Run;
        Assert.NotNull(run.Day);
        Assert.NotEqual(before, SaveGame.Save(session.Game));

        d.Host.Show(new FailingDrawScreen(d.Host));
        var error = Assert.Throws<InvalidOperationException>(() => d.Host.Draw(new Surface()));

        Assert.Equal("Fehler beim Zeichnen", error.Message);
        Assert.True(run.Aborted);
        Assert.Null(run.Day);
        Assert.False(session.InTransaction);
        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(before, SaveGame.Save(session.Game));
    }

    /// <summary>Fehler beim Zeichnen ohne Live-Tag: keine Transaktion offen, kein Rücksprung, der Spielstand bleibt dasselbe Objekt.</summary>
    [GameDataFact]
    public void FehlerBeimZeichnenOhneLiveTag_LaesstDenStandStehen()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var session = d.Host.Session!;
        var game = session.Game;
        d.Host.Show(new FailingDrawScreen(d.Host));

        Assert.Throws<InvalidOperationException>(() => d.Host.Draw(new Surface()));

        Assert.Same(game, session.Game);
        Assert.Equal(0, session.Rollbacks);
        Assert.False(session.InTransaction);
    }

    /// <summary>Ohne wartenden Live-Tag wirft der Host nur weiter; die Aktion springt über ihren eigenen Rückfallpunkt zurück.</summary>
    [GameDataFact]
    public void FehlerOhneLiveTag_NurRuecksprungDerAktion()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var session = d.Host.Session!;
        var before = SaveGame.Save(session.Game);
        d.Host.Show(new FailingScreen(d.Host, session.Game.CurrentManager));

        Assert.Throws<InvalidOperationException>(() => d.Frame());

        Assert.Null(session.CurrentLive);
        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(before, SaveGame.Save(session.Game));
    }
}
