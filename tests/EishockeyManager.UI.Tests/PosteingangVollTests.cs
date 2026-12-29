using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Voller Nachrichtenspeicher (<see cref="FinanceModule.MessageCapacity"/>) bei einem Manager: Leiste und Posteingang zeigen jede Nachricht.</summary>
public class PosteingangVollTests
{
    private static ScreenDriver WithFullInbox(out List<Message> expected)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Game;
        while (game.Finances.Notify(game.ActiveManager, $"Meldung {game.Finances.MessagesStored}", "Zeile zwei") is not null)
        {
        }
        expected = [.. game.Finances.Inbox(game.ActiveManager).Reverse()];
        Assert.Equal(40, expected.Count);
        return d;
    }

    [GameDataFact]
    public void Leiste_BlaettertDurchAlle()
    {
        var d = WithFullInbox(out var expected);
        var inbox = d.Game.Finances.Inbox(d.Game.ActiveManager);
        var up = new InputState { MouseX = NewsBar.ScrollUp.X + 5, MouseY = NewsBar.ScrollUp.Y + 5, LeftClick = true };
        var shown = new List<Message> { inbox[NewsBar.Shown(d.Game)] };
        for (var i = 0; i < 45; i++) // über das Ende hinaus bleibt die letzte stehen
        {
            Assert.True(NewsBar.Update(d.Host, d.Host.Current!, up));
            shown.Add(inbox[NewsBar.Shown(d.Game)]);
        }
        Assert.Equal(expected, shown.Distinct());
    }

    [GameDataFact]
    public void Posteingang_SiebenSeiten()
    {
        var d = WithFullInbox(out var expected);
        var screen = new InboxScreen(d.Host, d.Host.Current!);
        d.Host.Show(screen);
        var shown = new List<Message>(screen.Page);
        for (var page = 1; page < 7; page++)
        {
            d.Press(Key.PageDown);
            Assert.Equal(page < 6 ? InboxScreen.PerPage : 40 - 6 * InboxScreen.PerPage, screen.Page.Count);
            shown.AddRange(screen.Page);
        }
        Assert.Equal(expected, shown);
        var last = screen.Page.ToList();
        d.Press(Key.PageDown);
        Assert.Equal(last, screen.Page);
    }
}
