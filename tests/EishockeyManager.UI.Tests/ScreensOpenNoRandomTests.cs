using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// (AGENTS.md §4): Seit die Würfe des Spielkerns aus dem gemeinsamen Strom
/// <see cref="GameState.OriginalRandom"/> kommen, würde jeder Wurf beim bloßen Öffnen eines Bildschirms den Spielverlauf verschieben.
/// Die Probe öffnet und zeichnet jeden Bildschirm einer Menükachel für beide Manager, am Spielstart und nach einigen Spieltagen,
/// und baut das Hauptmenü mehrfach auf: Der Strom steht danach unverändert. Beim bloßen Öffnen zieht auch die Bestenliste (A061)
/// nicht aus dem Strom (eigene Quelle, bewusste Abweichung). Auslosung live (A271, A274) und Zwinkern (A438, A452) ziehen wie im
/// Original aus dem Strom, aber erst mit der Wahl bzw. der gezeigten Minute als Ereignis im Spielkern, nicht beim Öffnen.
/// </summary>
public class ScreensOpenNoRandomTests
{
    private static (ScreenDriver Driver, GameState Game) Start()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        int[] clubs = [2, 14];
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i] });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        return (d, game);
    }

    private static List<string> OpenAll(ScreenDriver d, GameState game)
    {
        var drawn = new List<string>();
        for (var manager = 0; manager < game.Managers.Count; manager++)
        {
            game.CurrentManager = manager;
            var menu = new MainMenuScreen(d.Host);
            d.Host.Show(menu);
            d.Host.Draw(d.Surface);
            foreach (var (tile, factory) in MenuEntries.All.OrderBy(e => e.Key))
            {
                var before = game.OriginalRandom.Capture();
                d.Host.Show(factory(d.Host, menu));
                d.Host.Draw(d.Surface);
                d.Frames(2);
                if (before != game.OriginalRandom.Capture())
                    drawn.Add($"{tile} (Manager {manager})");
                d.Host.Show(menu);
                game.CurrentManager = manager;
            }
        }
        return drawn;
    }

    [GameDataFact]
    public void OpeningAllMenuTileScreens_DrawsNothingFromSharedStream()
    {
        var (d, game) = Start();
        var start = game.OriginalRandom.Capture();
        Assert.Empty(OpenAll(d, game));
        Assert.Equal(start, game.OriginalRandom.Capture()); // auch der wiederholte Aufbau des Hauptmenüs (OnMainMenu, Datei 0x44FBD) zieht nichts

        game.CurrentManager = 0;
        d.Host.Show(new MainMenuScreen(d.Host));
        for (var i = 0; i < 6; i++)
        {
            SquadKeeper.KeepSquads(game);
            d.Advance();
        }
        var later = game.OriginalRandom.Capture();
        Assert.NotEqual(start, later); // die Zeitleiste zieht – nur sie
        Assert.Empty(OpenAll(d, game));
        Assert.Equal(later, game.OriginalRandom.Capture());
    }
}
