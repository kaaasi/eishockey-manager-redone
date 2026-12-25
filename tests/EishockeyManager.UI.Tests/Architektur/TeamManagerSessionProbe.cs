using EishockeyManager.Core;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Aufbau und Prüfschritte für die Aktionstests der Bildschirme „Team“ und „Manager“ (ohne Originaldaten): Eine Eingabe ist genau
/// dann eine Aktion der Session, wenn <see cref="GameSession.Commits"/> um eins steigt. Ein direkter Aufruf am Spielstand vorbei
/// ließe den Zähler stehen.
/// </summary>
internal static class TeamManagerSessionProbe
{
    /// <summary>Synthetischer Spielstand: Manager A (Verein 2) und, falls gewünscht, B (Verein 5); auf Wunsch im Modus „nur Weltkugel“.</summary>
    public static GameState NewGame(int seed = 7, int managers = 2, bool worldOnly = false)
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup { DebCup = false };
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        if (managers > 1)
            setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 5 });
        if (worldOnly)
            setup.ToggleClubCompetitions();
        return Core.NewGame.Create(Formats.ClubDatabase.Parse(data), setup, seed);
    }

    public sealed class Back(ScreenHost host) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) { }
    }

    public static (ScreenHost Host, Back Back) Host(GameState? game = null)
    {
        var host = new ScreenHost(null!) { Session = new GameSession(game ?? NewGame()) };
        var back = new Back(host);
        host.Show(back);
        return (host, back);
    }

    public static InputState Click(int x, int y) => new() { MouseX = x, MouseY = y, LeftClick = true, LeftDown = true };

    /// <summary>Linksklick in die Mitte der Fläche.</summary>
    public static InputState Click(Rect r) => Click(r.X + r.W / 2, r.Y + r.H / 2);

    public static InputState Press(Key key) => new() { Keys = { key } };

    /// <summary>Maus ohne Taste (Loslassen gehaltener Pfeile).</summary>
    public static InputState Release => new() { MouseX = 0, MouseY = 0 };

    /// <summary>
    /// Die Eingabe ist genau eine Aktion der Session; mit <paramref name="changes"/> hat sie den Spielstand auch geändert (Vergleich
    /// des gespeicherten Stands vorher und nachher).
    /// </summary>
    public static void OneAction(ScreenHost host, InputState input, bool changes = true)
    {
        var commits = host.Session!.Commits;
        var before = SaveGame.Save(host.View.Game);
        host.Update(input);
        Assert.Equal(commits + 1, host.Session.Commits);
        if (changes)
            Assert.NotEqual(before, SaveGame.Save(host.View.Game));
    }

    /// <summary>Bilder ohne Taste, bis kein Wert mehr rollt; auch das ist keine Aktion.</summary>
    public static void Settle(ScreenHost host)
    {
        while (host.Current is RollingScreen { IsRolling: true })
            NoAction(host, Release);
    }

    /// <summary>Die Eingabe ist keine Aktion (Fenster öffnen, Auswahl, Blättern).</summary>
    public static void NoAction(ScreenHost host, InputState input)
    {
        var commits = host.Session!.Commits;
        host.Update(input);
        Assert.Equal(commits, host.Session.Commits);
    }

    public static Club OwnClub(ScreenHost host) => host.View.Game.Clubs[host.View.Game.ActiveManager.ClubIndex];
}
