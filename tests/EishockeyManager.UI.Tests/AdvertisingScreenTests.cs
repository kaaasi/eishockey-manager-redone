using EishockeyManager.Tests.Support;
using static EishockeyManager.Tests.Support.ScreenDriverClicks;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Bildschirm Werbung mit den Originaldateien (ohne „gamedata“ übersprungen).</summary>
public class AdvertisingScreenTests
{
    [GameDataFact]
    public void SelectBrowseAcceptAndShowInfo()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Werbung");
        var screen = Assert.IsType<AdvertisingScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        var me = game.ActiveManager;

        // festes Angebot von CCH für die Banden, eins für die Sender
        game.Finances.Ads(me).Offers[AdSlotKind.Bande].Clear();
        game.Finances.Ads(me).Offers[AdSlotKind.Fernsehen].Clear();
        game.Finances.Ads(me).Offers[AdSlotKind.Fernsehen][3] = new SponsorOffer(AdSlotKind.Fernsehen, 3, 12, 0, 4_000);
        game.Finances.Ads(me).Offers[AdSlotKind.Bande][1] = new SponsorOffer(AdSlotKind.Bande, 1, 12, 1, 3_454);

        d.Move(AdvertisingScreen.BoardRect(3).X + 5, AdvertisingScreen.BoardRect(3).Y + 5);
        Assert.Equal(new AdSlot(AdSlotKind.Bande, 3), screen.SelectedSlot);
        Assert.Equal(-1, screen.Cursor);
        Click(d, AdvertisingScreen.BoardRect(3));
        Assert.Equal(1, screen.Cursor);
        Assert.NotNull(screen.CurrentOffer());

        var income = game.MonthlyIncome(me);
        Click(d, AdvertisingScreen.AcceptButton);
        Assert.Equal(income + 3_454, game.MonthlyIncome(me));
        Assert.Null(screen.CurrentOffer());

        Click(d, AdvertisingScreen.InfoButton);
        Assert.True(screen.ShowsInfo);
        d.Click(10, 10);
        Assert.False(screen.ShowsInfo);

        Click(d, AdvertisingScreen.TvPanel);
        Assert.Equal(AdSlotKind.Fernsehen, screen.SelectedSlot?.Kind);
        Assert.Equal(3, screen.Cursor);
        Click(d, AdvertisingScreen.ArrowUp);
        Assert.Equal(2, screen.Cursor);

        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }
}
