using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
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
        var game = NationalTurnGame();
        var d = FlowTests.CreateDriver();
        d.Host.Start(game);
        var session = d.Host.Session!;
        var commits = session.Commits;

        // WM-Kader: „auto“ nimmt den Kader als eine Aktion auf.
        d.Host.Show(new NationalSquadScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var button = NationalSquadScreen.ButtonRect(1);
        d.Click(button.X + 2, button.Y + 2);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(NationalCoach.AutoSquad.Sum(), game.National.NationalCoach!.Squad.Count);
        d.Press(Key.Escape);

        // Einzelnominierung: Klick auf einen Kandidaten schaltet ihn als eine Aktion um.
        d.Host.Show(new NationalSquadScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var squadScreen = (NationalSquadScreen)d.Host.Current!;
        // Der Kader ist voll: ein Mitglied lässt sich herausnehmen und wieder aufnehmen.
        var index = squadScreen.Candidates.ToList().FindIndex(c => game.National.NationalCoach!.Contains(c.Player));
        Assert.InRange(index, 0, NationalSquadScreen.Rows - 1);
        var candidateY = NationalSquadScreen.List.Y + index * NationalSquadScreen.RowPitch + 2;
        var count = game.National.NationalCoach!.Squad.Count;
        commits = session.Commits;
        d.Click(NationalSquadScreen.List.X + 5, candidateY);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Equal(count - 1, game.National.NationalCoach!.Squad.Count);
        d.Click(NationalSquadScreen.List.X + 5, candidateY);
        Assert.Equal(commits + 2, session.Commits);
        Assert.Equal(count, game.National.NationalCoach!.Squad.Count);
        d.Press(Key.Escape);

        // Markierung zum Zusehen (Info-Fenster): Klick auf den dritten Knopf ist eine Aktion.
        var watched = game.Clubs.First(c => c.Index != game.National.NationalCoach!.Nation && c.League == League.Bundesliga).Index;
        var window = new TeamInfoWindow();
        window.Show(watched);
        var mode = game.Clubs[watched].WatchMode;
        commits = session.Commits;
        window.Update(new InputState { MouseX = TeamInfoWindow.WatchButton.X + 5, MouseY = TeamInfoWindow.WatchButton.Y + 5, LeftClick = true },
            d.Host.Actions);
        Assert.Equal(commits + 1, session.Commits);
        Assert.NotEqual(mode, game.Clubs[watched].WatchMode);

        // Nationalaufstellung: jede Eingabe, die den Stand ändert, ist eine Aktion.
        d.Host.Show(new NationalLineupScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        commits = session.Commits;
        d.Type("c"); // Aufstellung leeren
        Assert.Equal(commits + 1, session.Commits);
        Assert.All(LineupSlot.All, x => Assert.Null(game.National.NationalCoach!.Formation[x]));
        var rows = game.National.NationalCoach!.Rows;
        var skater = rows.ToList().FindIndex(p => p.Role != PlayerRole.Goalkeeper);
        var rowY = LineupScreen.FirstRowY + skater * LineupScreen.RowPitch;
        commits = session.Commits;
        var line = LineupScreen.BlockBox(0);
        d.Click(line.X + 5, line.Y + 5); // Reihe wählen: nur Anzeige
        Assert.Equal(commits, session.Commits);
        d.Click(LineupScreen.Window.X + 40, rowY); // Spieler einsetzen
        Assert.Equal(commits + 1, session.Commits);
        Assert.Single(LineupSlot.All, x => game.National.NationalCoach!.Formation[x] is not null);
        var slot = LineupSlot.All.First(x => game.National.NationalCoach!.Formation[x] is not null);
        var slotButton = LineupScreen.SlotButton(slot, game.National.NationalCoach!.Formation.SixthSkaterOpen);
        d.Click(slotButton.X + 2, slotButton.Y + 2); // Platz leeren
        Assert.Equal(commits + 2, session.Commits);
        Assert.All(LineupSlot.All, x => Assert.Null(game.National.NationalCoach!.Formation[x]));
        d.Press(Key.Escape); // Verlassen schreibt die Länderwerte
        Assert.Equal(commits + 3, session.Commits);
        Assert.Equal(0, session.Rollbacks);
        d.Host.Show(new MainMenuScreen(d.Host));

        // Auslosung live: „Aber klar“ zieht die Aufdeckreihenfolge als eine Aktion.
        var live = new DebCupDrawLiveScreen(d.Host, 0, Enumerable.Range(0, 8).ToList(), new MainMenuScreen(d.Host));
        d.Host.Show(live);
        d.Frame();
        commits = session.Commits;
        d.Click(DebCupDrawLiveScreen.YesButton.X + 5, DebCupDrawLiveScreen.YesButton.Y + 5);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Equal(8, live.Order.Count);
        d.Host.Show(new MainMenuScreen(d.Host));
        commits = session.Commits;

        // Freundschaftsspiel: Wahl (keine Aktion), Spiel (eine Aktion mit Buchung und Code 0xD).
        d.Host.Show(new FriendliesScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var coach = game.National.NationalCoach!;
        var screen = (FriendliesScreen)d.Host.Current!;
        var i = screen.Nations.ToList().FindIndex(n => n != coach.Nation);
        var tile = FriendliesScreen.Tile(i);
        var account = game.National.NationalAccount;
        commits = session.Commits;
        d.Click(tile.X + 5, tile.Y + 5);
        Assert.Equal(commits, session.Commits);
        d.Click(tile.X + 5, tile.Y + 5);
        Assert.Equal(commits + 1, session.Commits);
        Assert.Single(coach.Friendlies);
        Assert.True(game.National.NationalAccount < account);
        Assert.False(CompetitionCode.IsMainMenu(game));
    }

    private static GameState NationalTurnGame()
    {
        var database = Formats.ClubDatabase.Load(TestGameData.Load());
        var club = NewGame.Create(database, new GameSetup { Managers = { new ManagerSetup { Name = "X", ClubIndex = 0 } } }, 1)
            .Clubs.Where(c => c.League == League.Bundesliga).MaxBy(c => c.Strength)!.Index;
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "LetsShow", Head = 3, ClubIndex = club });
        var game = NewGame.Create(database, setup, 1994);
        ManagedSquads.PlayAtTopStrength(game);
        for (var guard = 0; !game.National.NationalTurn; guard++)
        {
            Assert.True(guard < 3000, "Kein Zug des Bundestrainers");
            foreach (var m in game.Managers)
                m.Money = Math.Max(m.Money, 10_000_000);
            game.Seasons.Continue();
        }
        return game;
    }

    /// <summary>
    /// Das Freundschaftsspiel (Buchung, Spiel und Code 0xD in einer Aktion) läuft innerhalb der Transaktion der Session: bricht die
    /// umgebende Aktion danach ab, stellt der Rücksprung den Stand davor her – ohne Spiel, ohne Buchung, ohne Code 0xD. Ein Fehler
    /// mitten in <see cref="NationalModule.PlayFriendly"/> lässt sich mit gültigem Spielstand nicht auslösen.
    /// </summary>
    [GameDataFact]
    public void Freundschaftsspiel_AbbruchNachDerAktion_RuecksprungAufDenStandDavor()
    {
        var game = NationalTurnGame();
        var d = FlowTests.CreateDriver();
        d.Host.Start(game);
        var session = d.Host.Session!;
        d.Host.Show(new FriendliesScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Frame();
        var coach = game.National.NationalCoach!;
        var screen = (FriendliesScreen)d.Host.Current!;
        var tile = FriendliesScreen.Tile(screen.Nations.ToList().FindIndex(n => n != coach.Nation));
        d.Click(tile.X + 5, tile.Y + 5); // Wahl
        var before = SaveGame.Save(game);
        var original = session.Game;
        var commits = session.Commits;

        Assert.Throws<InvalidOperationException>(() => session.Do(_ =>
        {
            d.Click(tile.X + 5, tile.Y + 5); // Spiel
            Assert.Single(session.Game.National.NationalCoach!.Friendlies);
            Assert.False(CompetitionCode.IsMainMenu(session.Game));
            throw new InvalidOperationException("Abbruch");
        }));

        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(commits, session.Commits);
        Assert.NotSame(original, session.Game);
        Assert.Equal(before, SaveGame.Save(session.Game));
        Assert.Empty(session.Game.National.NationalCoach!.Friendlies);
        Assert.True(CompetitionCode.IsMainMenu(session.Game));
    }
}
