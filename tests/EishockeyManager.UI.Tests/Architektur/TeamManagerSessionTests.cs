using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Bildschirme „Team“ und „Manager“ auf der Session (<c>docs/analyse/p8-muster.md</c>): nur die neuen Signaturen, und jede Änderung am
/// Spielstand aus der Eingabe ist eine Aktion der <see cref="GameSession"/> (Zähler <see cref="GameSession.Commits"/>); mehrteilige
/// Aktionen springen bei einem Fehler als Ganzes zurück (ohne Originaldaten).
/// </summary>
public sealed class TeamManagerSessionTests
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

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
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 5 });
        return Core.NewGame.Create(Formats.ClubDatabase.Parse(data), setup, seed);
    }

    private sealed class Back(ScreenHost host) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) { }
    }

    private static (ScreenHost Host, Back Back) Host()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(NewGame()) };
        var back = new Back(host);
        host.Show(back);
        return (host, back);
    }

    private static InputState Click(int x, int y) => new() { MouseX = x, MouseY = y, LeftClick = true, LeftDown = true };

    private static bool Overrides(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, Declared, parameters) is { } m && m.GetBaseDefinition().DeclaringType == typeof(Screen);

    /// <summary>Kein Bildschirm der Gruppe überschreibt noch die alten Signaturen <c>Update(InputState)</c>/<c>Draw(Surface)</c>.</summary>
    [Fact]
    public void Gruppe_NurNeueSignaturen()
    {
        string[] namespaces = [typeof(TacticsScreen).Namespace!, typeof(FinanceScreen).Namespace!];
        var screens = ScreenReflection.AllScreenTypes().Where(t => namespaces.Contains(t.Namespace)).ToList();
        Assert.Contains(typeof(TransferScreen), screens);
        Assert.Contains(typeof(StadiumScreen), screens);
        var old = screens
            .Where(t => Overrides(t, nameof(Screen.Update), typeof(InputState)) || Overrides(t, nameof(Screen.Draw), typeof(Surface)))
            .Select(t => t.Name)
            .ToList();
        Assert.True(old.Count == 0, string.Join(", ", old));
    }

    /// <summary>Finanzen: Einzahlen aufs Sparbuch (Auswahl, Seite, Betrag, Buchungszeile) ist genau eine Aktion.</summary>
    [Fact]
    public void Finanzen_BuchungUeberSession()
    {
        var (host, back) = Host();
        var screen = new FinanceScreen(host, back);
        host.Show(screen);
        var game = host.View.Game;
        var bank = game.Finance(game.ActiveManager).Bank.Balance;
        var money = game.ActiveManager.Money;

        host.Update(Click(50, 30)); // Bank wählen
        host.Update(Click(200, 99)); // rechte Seite: einzahlen
        host.Update(Click(200, 94)); // Betrag im Balken
        Assert.Equal(0, host.Session!.Commits);
        Assert.True(screen.Amount > 0);
        host.Update(Click(200, 80)); // Buchungszeile

        Assert.Equal(1, host.Session.Commits);
        Assert.True(host.View.Game.ActiveManager.Money < money);
        Assert.NotEqual(bank, host.View.Game.Finance(host.View.Game.ActiveManager).Bank.Balance);
    }

    /// <summary>Stadion: der Pfeil am Eintrittspreis ist genau eine Aktion, ein Klick daneben keine.</summary>
    [Fact]
    public void Stadion_EintrittspreisUeberSession()
    {
        var (host, back) = Host();
        host.Show(new StadiumScreen(host, back));
        var stadium = host.View.Game.Finance(host.View.Game.ActiveManager).Stadium;
        stadium.TicketPrice = (Stadium.MinTicketPrice + Stadium.MaxTicketPrice) / 2;
        var before = stadium.TicketPrice;

        host.Update(Click(StadiumScreen.TicketUp.X + 1, StadiumScreen.TicketUp.Y + 1));
        host.Update(new InputState { MouseX = 0, MouseY = 0 }); // loslassen

        Assert.Equal(1, host.Session!.Commits);
        Assert.NotEqual(before, host.View.Game.Finance(host.View.Game.ActiveManager).Stadium.TicketPrice);
    }

    /// <summary>Taktik: Blockreiter und Pfeil je eine Aktion; Verlassen (Ereignis und Neuaufstellung) ebenfalls eine.</summary>
    [Fact]
    public void Taktik_KlicksUndVerlassenUeberSession()
    {
        var (host, back) = Host();
        var screen = new TacticsScreen(host, back);
        host.Show(screen);
        var tab = TacticsScreen.BlockTab(2);
        host.Update(Click(tab.X + 2, tab.Y + 2));
        Assert.Equal(2, screen.Block);
        Assert.Equal(1, host.Session!.Commits);

        var club = host.View.Game.Clubs[host.View.Game.ActiveManager.ClubIndex];
        var mode = club.Tactics.EffortMode;
        var arrows = TacticsScreen.EffortArrows;
        // Obere Hälfte = voriger Wert; am ersten Wert die untere Hälfte (nächster Wert).
        var first = Array.IndexOf(Enum.GetValues(mode.GetType()), mode) == 0;
        host.Update(Click(arrows.X + 1, first ? arrows.Bottom - 2 : arrows.Y + 1));
        Assert.Equal(2, host.Session.Commits);
        Assert.NotEqual(mode, host.View.Game.Clubs[host.View.Game.ActiveManager.ClubIndex].Tactics.EffortMode);

        TeamManagerSessionProbe.Settle(host);
        host.Update(new InputState { RightClick = true });
        Assert.Equal(3, host.Session.Commits);
        Assert.Same(back, host.Current);
    }

    /// <summary>
    /// Taktik des Nationalteams: Verlassen ist eine mehrteilige Aktion (Ereignis beim Verlassen, dann Neuaufstellung). Scheitert
    /// der zweite Teil, springt die Session auch über den ersten zurück.
    /// </summary>
    [Fact]
    public void Taktik_VerlassenSpringtBeiFehlerGanzZurueck()
    {
        var (host, back) = Host();
        var game = host.View.Game;
        game.National.AppointNationalCoach(game.Managers[0]);
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.SetAutoLineup(false);
        coach.Tactics.EffortMode = TacticMode.Semi;
        coach.Tactics.SetEffort(0, ScoreSituation.Base, 33);
        host.Show(TacticsScreen.ForNational(host, back, () => back));
        host.Update(Click(TacticsScreen.GoalieArrows.X + 1, TacticsScreen.GoalieArrows.Y + 1)); // Einstellung umschalten
        TeamManagerSessionProbe.Settle(host);
        Assert.True(coach.AutoLineupEnabled);
        // Die Menge der Eingesetzten wirft beim Eintragen: Erst die Neuaufstellung scheitert.
        typeof(NationalCoach).GetField("_dressed", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(coach, new HashSet<Player>(new FailingComparer()));
        var before = SaveGame.Save(host.View.Game);

        Assert.Throws<InvalidOperationException>(() => host.Update(new InputState { RightClick = true }));

        Assert.Equal(1, host.Session!.Rollbacks);
        Assert.NotSame(game, host.View.GameOrNull);
        Assert.Equal(before, SaveGame.Save(host.View.Game));
        Assert.NotEqual(before, SaveGame.Save(game)); // der erste Teil hatte schon geschrieben
    }

    private sealed class FailingComparer : IEqualityComparer<Player>
    {
        public bool Equals(Player? x, Player? y) => throw new InvalidOperationException("Neuaufstellung scheitert");

        public int GetHashCode(Player player) => throw new InvalidOperationException("Neuaufstellung scheitert");
    }

    /// <summary>Aufstellung: Löschen (Taste C) und Verlassen je eine Aktion.</summary>
    [Fact]
    public void Aufstellung_LoeschenUndVerlassenUeberSession()
    {
        var (host, back) = Host();
        var game = host.View.Game;
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        club.SetAutoLineupEnabled(false);
        club.ApplyAutoLineup();
        Assert.Contains(LineupSlot.All, slot => club.Lineup[slot] is not null);
        host.Show(new LineupScreen(host, back));

        host.Update(new InputState { Text = "c" });
        Assert.Equal(1, host.Session!.Commits);
        var cleared = host.View.Game.Clubs[game.ActiveManager.ClubIndex].Lineup;
        Assert.All(LineupSlot.All, slot => Assert.Null(cleared[slot]));

        host.Update(new InputState { Keys = { Key.Escape } });
        Assert.Equal(2, host.Session.Commits);
        Assert.Same(back, host.Current);
    }

    /// <summary>Transferliste: Verlassen (Neuaufstellung 0x426BC) ist eine Aktion.</summary>
    [Fact]
    public void Transfer_VerlassenUeberSession()
    {
        var (host, back) = Host();
        host.Show(new TransferScreen(host, back));
        Assert.Equal(0, host.Session!.Commits);

        host.Update(new InputState { RightClick = true });

        Assert.Equal(1, host.Session.Commits);
        Assert.Same(back, host.Current);
    }
}
