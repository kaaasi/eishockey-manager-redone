using EishockeyManager.Core;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// <see cref="ScreenHost.Session"/> und die Signaturen nach <c>docs/analyse/p8-session.md</c> F3 B: Der Host führt den Spielstand in
/// einer <see cref="GameSession"/>, <see cref="ScreenHost.Game"/> folgt ihr (Übergangsweg), die alten Signaturen
/// <c>Update(InputState)</c>/<c>Draw(Surface)</c> rufen die neuen, und die Musterbildschirme ändern den Spielstand nur über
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
        public override void Update(InputState input) { }

        public override void Draw(Surface surface) { }
    }

    /// <summary>Bildschirm nur mit den neuen Signaturen: merkt sich, was der Host über den Übergangsweg übergibt.</summary>
    private sealed class NewSignatures(ScreenHost host) : Screen(host)
    {
        public GameSession? UpdateSession { get; private set; }
        public GameState? DrawGame { get; private set; }

        public override void Update(InputState input, GameActions actions) => UpdateSession = actions.Session;

        public override void Draw(Surface surface, GameView view) => DrawGame = view.Game;
    }

    [Fact]
    public void GameSetzen_LegtSessionAn_ErsetztUndBeendet()
    {
        var host = new ScreenHost(null!);
        Assert.Null(host.Session);
        Assert.False(host.View.HasGame);

        var first = NewGame();
        host.Game = first;
        var session = host.Session;
        Assert.NotNull(session);
        Assert.Same(first, host.Game);
        Assert.Same(first, host.View.Game);

        host.Game = first; // dasselbe Objekt: kein Ersetzen
        Assert.Equal(0, session.Replacements);

        var second = NewGame(8);
        host.Game = second; // Laden/Import/neues Spiel: dieselbe Session, neuer Stand
        Assert.Same(session, host.Session);
        Assert.Same(second, host.Game);
        Assert.Equal(1, session.Replacements);

        host.Game = null; // Spielende
        Assert.True(session.Ended);
        Assert.Null(host.Game);
        Assert.False(host.View.HasGame);

        host.Game = first;
        Assert.False(session.Ended);
        Assert.Same(first, host.Game);
    }

    [Fact]
    public void AlteSignaturen_RufenDieNeuen_MitSessionDesHosts()
    {
        var host = new ScreenHost(null!) { Game = NewGame() };
        var screen = new NewSignatures(host);
        host.Show(screen);
        host.Update(new InputState());
        host.Draw(new Surface());
        Assert.Same(host.Session, screen.UpdateSession);
        Assert.Same(host.Game, screen.DrawGame);
    }

    /// <summary>
    /// Fehler in einer Aktion der Oberfläche → Rücksprung: <see cref="ScreenHost.Game"/> ist danach das wiederhergestellte Objekt mit
    /// dem Stand von vorher, und der Trainingsbildschirm liest seinen Plan aus ihm.
    /// </summary>
    [Fact]
    public void FehlerInAktion_HostFolgtDemRuecksprung()
    {
        var host = new ScreenHost(null!) { Game = NewGame() };
        var before = SaveGame.Save(host.Game!);
        var old = host.Game!;
        var training = new TrainingScreen(host, new Back(host));
        var kind = old.ActiveManager.Training[0, 0] == TrainingKind.Special ? TrainingKind.Free : TrainingKind.Special;

        Assert.Throws<InvalidOperationException>(() => host.Actions.Do(game =>
        {
            game.ActiveManager.Training[0, 0] = kind;
            throw new InvalidOperationException("Fehler in der Aktion");
        }));

        Assert.NotSame(old, host.Game);
        Assert.Equal(before, SaveGame.Save(host.Game!));
        Assert.Same(host.Game!.ActiveManager.Training, training.Plan);
        Assert.NotEqual(kind, training.Plan[0, 0]);
    }

    /// <summary>Ein Rücksprung der Session ist kein neues Spiel: das Zwischenbild bleibt bei „Laden“ (kein Seitenwechsel).</summary>
    [Fact]
    public void Ruecksprung_IstFuerZwischenbildKeinNeuesSpiel()
    {
        var host = new ScreenHost(null!) { Game = NewGame() };
        var transition = new ScreenTransition();
        transition.Observe(host, TimeSpan.Zero);
        Assert.True(transition.PageFlip);
        transition.PageFlip = false;

        Assert.Throws<InvalidOperationException>(() => host.Actions.Do(_ => throw new InvalidOperationException()));
        transition.Observe(host, TimeSpan.FromSeconds(1));
        Assert.False(transition.PageFlip);

        host.Game = NewGame(9); // neues Spiel
        transition.Observe(host, TimeSpan.FromSeconds(2));
        Assert.True(transition.PageFlip);
    }

    /// <summary>Muster Jugend: der Klick in den Förderbalken ist genau eine Aktion der Session.</summary>
    [Fact]
    public void Jugend_FoerderungUeberSession()
    {
        var host = new ScreenHost(null!) { Game = NewGame() };
        var screen = new YouthScreen(host, new Back(host));
        host.Show(screen);
        var youth = host.Game!.Finance(host.Game.ActiveManager).Youth[1];
        var before = youth.Funding;
        var bar = YouthScreen.Bar(1);
        var input = new InputState { MouseX = bar.X + YouthTeam.BarPixels + 1, MouseY = bar.Y + 5, LeftClick = true, LeftDown = true };

        host.Update(input);

        Assert.Equal(1, host.Session!.Commits);
        Assert.NotEqual(before, host.Game!.Finance(host.Game.ActiveManager).Youth[1].Funding);
        Assert.Same(screen, host.Current);
    }

    /// <summary>Muster Training: Überstreichen setzt jede geänderte Einheit mit genau einer Aktion, unveränderte ohne.</summary>
    [Fact]
    public void Training_UeberstreichenUeberSession()
    {
        var host = new ScreenHost(null!) { Game = NewGame() };
        var screen = new TrainingScreen(host, new Back(host));
        host.Show(screen);
        var bar = TrainingScreen.KindIcon(TrainingKind.Free);
        host.Update(new InputState { MouseX = bar.X + 2, MouseY = bar.Y + 2, LeftClick = true, LeftDown = true });
        Assert.Equal(TrainingKind.Free, screen.Selected);
        Assert.Equal(0, host.Session!.Commits);

        var plan = host.Game!.ActiveManager.Training;
        plan[0, 0] = TrainingKind.Special;
        var hit = TrainingScreen.UnitHit(0, 0);
        for (var frame = 0; frame < 3; frame++)
            host.Update(new InputState { MouseX = hit.X + 3, MouseY = hit.Y + 3, LeftDown = true });

        Assert.Equal(TrainingKind.Free, host.Game.ActiveManager.Training[0, 0]);
        Assert.Equal(1, host.Session.Commits);
    }
}
