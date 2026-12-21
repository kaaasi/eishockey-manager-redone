using EishockeyManager.Core;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// <see cref="ScreenHost.Session"/> und die Signaturen nach <c>docs/analyse/p8-session.md</c> F3 B: Der Host führt den Spielstand in
/// einer <see cref="GameSession"/>, <see cref="ScreenHost.View"/> folgt ihr, der Host übergibt Bildschirmen Aktionen und Lesesicht
/// der Session, und die Musterbildschirme ändern den Spielstand nur über
/// <see cref="GameActions"/> (ohne Originaldaten).
/// </summary>
public sealed class SessionHostTests
{
    private static GameState NewGame(int seed = 7)
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        return Core.NewGame.Create(Formats.ClubDatabase.Parse(data), setup, seed);
    }

    private sealed class Back(ScreenHost host) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) { }

        public override void Draw(Surface surface, GameView view) { }
    }

    /// <summary>Bildschirm nur mit den neuen Signaturen: merkt sich, was der Host übergibt.</summary>
    private sealed class NewSignatures(ScreenHost host) : Screen(host)
    {
        public GameSession? UpdateSession { get; private set; }
        public GameState? DrawGame { get; private set; }

        public override void Update(InputState input, GameActions actions) => UpdateSession = actions.Session;

        public override void Draw(Surface surface, GameView view) => DrawGame = view.Game;
    }

    [Fact]
    public void Start_LegtSessionAn_ErsetztUndBeendet()
    {
        var host = new ScreenHost(null!);
        Assert.Null(host.Session);
        Assert.False(host.View.HasGame);

        var first = NewGame();
        host.Start(first);
        var session = host.Session;
        Assert.NotNull(session);
        Assert.Same(first, host.View.GameOrNull);
        Assert.Same(first, host.View.Game);

        host.Start(first); // dasselbe Objekt: kein Ersetzen
        Assert.Equal(0, session.Replacements);

        var second = NewGame(8);
        host.Start(second); // Laden/Import/neues Spiel: dieselbe Session, neuer Stand
        Assert.Same(session, host.Session);
        Assert.Same(second, host.View.GameOrNull);
        Assert.Equal(1, session.Replacements);

        host.EndGame(); // Spielende
        Assert.True(session.Ended);
        Assert.Null(host.View.GameOrNull);
        Assert.False(host.View.HasGame);

        host.Start(first);
        Assert.False(session.Ended);
        Assert.Same(first, host.View.GameOrNull);
    }

    [Fact]
    public void HostUebergibtAktionenUndSicht_DerSession()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var screen = new NewSignatures(host);
        host.Show(screen);
        host.Update(new InputState());
        host.Draw(new Surface());
        Assert.Same(host.Session, screen.UpdateSession);
        Assert.Same(host.View.GameOrNull, screen.DrawGame);
    }

    /// <summary>
    /// Fehler in einer Aktion der Oberfläche → Rücksprung: <see cref="ScreenHost.View"/> zeigt danach das wiederhergestellte Objekt mit
    /// dem Stand von vorher, und der Trainingsbildschirm liest seinen Plan aus ihm.
    /// </summary>
    [Fact]
    public void FehlerInAktion_HostFolgtDemRuecksprung()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var before = SaveGame.Save(host.View.Game);
        var old = host.View.Game;
        var training = new TrainingScreen(host, new Back(host));
        var kind = old.ActiveManager.Training[0, 0] == TrainingKind.Special ? TrainingKind.Free : TrainingKind.Special;

        Assert.Throws<InvalidOperationException>(() => host.Actions.Do(game =>
        {
            game.ActiveManager.Training[0, 0] = kind;
            throw new InvalidOperationException("Fehler in der Aktion");
        }));

        Assert.NotSame(old, host.View.GameOrNull);
        Assert.Equal(before, SaveGame.Save(host.View.Game));
        Assert.Same(host.View.Game.ActiveManager.Training, training.Plan);
        Assert.NotEqual(kind, training.Plan[0, 0]);
    }

    /// <summary>Ein Rücksprung der Session ist kein neues Spiel: das Zwischenbild bleibt bei „Laden“ (kein Seitenwechsel).</summary>
    [Fact]
    public void Ruecksprung_IstFuerZwischenbildKeinNeuesSpiel()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var transition = new ScreenTransition();
        transition.Observe(host, TimeSpan.Zero);
        Assert.True(transition.PageFlip);
        transition.PageFlip = false;

        Assert.Throws<InvalidOperationException>(() => host.Actions.Do(_ => throw new InvalidOperationException()));
        transition.Observe(host, TimeSpan.FromSeconds(1));
        Assert.False(transition.PageFlip);

        host.Start(NewGame(9)); // neues Spiel
        transition.Observe(host, TimeSpan.FromSeconds(2));
        Assert.True(transition.PageFlip);
    }

    /// <summary>Muster Jugend: der Klick in den Förderbalken ist genau eine Aktion der Session.</summary>
    [Fact]
    public void Jugend_FoerderungUeberSession()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var screen = new YouthScreen(host, new Back(host));
        host.Show(screen);
        var youth = host.View.Game.Finance(host.View.Game.ActiveManager).Youth[1];
        var before = youth.Funding;
        var bar = YouthScreen.Bar(1);
        var input = new InputState { MouseX = bar.X + YouthTeam.BarPixels + 1, MouseY = bar.Y + 5, LeftClick = true, LeftDown = true };

        host.Update(input);

        Assert.Equal(1, host.Session!.Commits);
        Assert.NotEqual(before, host.View.Game.Finance(host.View.Game.ActiveManager).Youth[1].Funding);
        Assert.Same(screen, host.Current);
    }

    /// <summary>Muster Training: Überstreichen setzt jede geänderte Einheit mit genau einer Aktion, unveränderte ohne.</summary>
    [Fact]
    public void Training_UeberstreichenUeberSession()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var screen = new TrainingScreen(host, new Back(host));
        host.Show(screen);
        var bar = TrainingScreen.KindIcon(TrainingKind.Free);
        host.Update(new InputState { MouseX = bar.X + 2, MouseY = bar.Y + 2, LeftClick = true, LeftDown = true });
        Assert.Equal(TrainingKind.Free, screen.Selected);
        Assert.Equal(0, host.Session!.Commits);

        var plan = host.View.Game.ActiveManager.Training;
        plan[0, 0] = TrainingKind.Special;
        var hit = TrainingScreen.UnitHit(0, 0);
        for (var frame = 0; frame < 3; frame++)
            host.Update(new InputState { MouseX = hit.X + 3, MouseY = hit.Y + 3, LeftDown = true });

        Assert.Equal(TrainingKind.Free, host.View.Game.ActiveManager.Training[0, 0]);
        Assert.Equal(1, host.Session.Commits);
    }
}
