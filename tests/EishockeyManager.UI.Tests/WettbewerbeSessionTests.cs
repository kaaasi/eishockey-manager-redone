using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Aktionen der Bildschirme des Bundestrainers laufen als Aktionen der Session (ein Rückfallpunkt je Eingabe, gleicher Zustand wie
/// ohne Session).
/// </summary>
public class WettbewerbeSessionTests
{
    [GameDataFact]
    public void BundestrainerAktionen_LaufenUeberDieSession()
    {
        var database = Formats.ClubDatabase.Load(TestGameData.Load());
        var club = NewGame.Create(database, new GameSetup { Managers = { new ManagerSetup { Name = "X", ClubIndex = 0 } } }, 1)
            .Clubs.Where(c => c.League == League.Bundesliga).MaxBy(c => c.Strength)!.Index;
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "LetsShow", Head = 3, ClubIndex = club });
        var game = NewGame.Create(database, setup, 1994);
        ManagedSquads.PlayAtTopStrength(game);
        for (var guard = 0; !game.NationalTurn; guard++)
        {
            Assert.True(guard < 3000, "Kein Zug des Bundestrainers");
            foreach (var m in game.Managers)
                m.Money = Math.Max(m.Money, 10_000_000);
            game.Continue();
        }

        var d = FlowTests.CreateDriver();
        d.Host.Game = game;
        var session = d.Host.Session!;
        var commits = session.Commits;

        // WM-Kader: „auto“ nimmt den Kader als eine Aktion auf.
        d.Host.Show(new NationalSquadScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var button = NationalSquadScreen.ButtonRect(1);
        d.Click(button.X + 2, button.Y + 2);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(NationalCoach.AutoSquad.Sum(), game.NationalCoach!.Squad.Count);
        d.Press(Key.Escape);

        // Freundschaftsspiel: Wahl (keine Aktion), Spiel (eine Aktion mit Buchung und Code 0xD).
        d.Host.Show(new FriendliesScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var coach = game.NationalCoach!;
        var screen = (FriendliesScreen)d.Host.Current!;
        var i = screen.Nations.ToList().FindIndex(n => n != coach.Nation);
        var tile = FriendliesScreen.Tile(i);
        var account = game.NationalAccount;
        commits = session.Commits;
        d.Click(tile.X + 5, tile.Y + 5);
        Assert.Equal(commits, session.Commits);
        d.Click(tile.X + 5, tile.Y + 5);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Single(coach.Friendlies);
        Assert.True(game.NationalAccount < account);
        Assert.False(CompetitionCode.IsMainMenu(game));
    }
}
