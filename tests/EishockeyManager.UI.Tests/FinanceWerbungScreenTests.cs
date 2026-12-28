using EishockeyManager.Tests.Support;
using static EishockeyManager.Tests.Support.ScreenDriverClicks;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// im Werbebildschirm: zwei Eistafeln als eigene Flächen (HALLE bzw. MEGAFROST) und die
/// Verhandlung über einen abgelaufenen Vertrag mit Option beim Klick (em.exe 0x2B75F).
/// </summary>
public class FinanceWerbungScreenTests
{
    private static (ScreenDriver Driver, AdvertisingScreen Screen, GameState Game, Core.Manager Me) Open()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Werbung");
        var screen = Assert.IsType<AdvertisingScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        return (d, screen, game, game.ActiveManager);
    }

    [GameDataFact]
    public void IceBoards_AreTwoSlots_LockedWithoutHallOrMegafrost()
    {
        var (d, screen, game, me) = Open();
        var stadium = game.Finance(me).Stadium;
        stadium.SetLevel(StadiumFeature.Ueberdachung, 1);
        stadium.SetLevel(StadiumFeature.Kuehlanlage, 2);
        game.Finances.Ads(me).Offers[AdSlotKind.Eisflaeche].Clear();
        game.Finances.Ads(me).Offers[AdSlotKind.Eisflaeche2].Clear();
        game.Finances.Ads(me).Offers[AdSlotKind.Eisflaeche][0] = new SponsorOffer(AdSlotKind.Eisflaeche, 0, 12, 1, 2_000);
        game.Finances.Ads(me).Offers[AdSlotKind.Eisflaeche2][0] = new SponsorOffer(AdSlotKind.Eisflaeche2, 0, 12, 1, 2_500);

        Click(d, AdvertisingScreen.IceBoardRect(0));
        // gesperrte Tafel bleibt ohne Auswahl, em.exe 0x2B56A–0x2B5D3 und 0x2B6D6–0x2B70E.
        Assert.Null(screen.SelectedSlot);
        Click(d, AdvertisingScreen.ArrowDown);
        Assert.Null(screen.CurrentOffer());

        Click(d, AdvertisingScreen.IceBoardRect(1));
        Assert.Equal(new AdSlot(AdSlotKind.Eisflaeche2), screen.SelectedSlot);
        // [ABWEICHUNG] Die zweite Tafel zeigt ihre eigene Reihe 4; das Original liest für beide die Reihe 3 (0x2B3FD, 0x2BA49, 0x2B711).
        Assert.Equal(2_500, screen.CurrentOffer()!.MonthlyAmount);
        Assert.Contains(screen.PanelTexts(), t => t.Text == ": 2.500 DM  pro Monat");
        Click(d, AdvertisingScreen.AcceptButton);
        Assert.NotNull(game.Finances.Ads(me).ContractAt(new AdSlot(AdSlotKind.Eisflaeche2)));
        Assert.Null(game.Finances.Ads(me).ContractAt(new AdSlot(AdSlotKind.Eisflaeche)));

        // „Annehmen“ leert nur die Reihe der gewählten Tafel (0x2BCC4), die andere behält ihr Angebot.
        stadium.SetLevel(StadiumFeature.Ueberdachung, 2);
        Click(d, AdvertisingScreen.IceBoardRect(0));
        Assert.Equal(new AdSlot(AdSlotKind.Eisflaeche), screen.SelectedSlot);
        Assert.Equal(2_000, screen.CurrentOffer()!.MonthlyAmount);
    }

    [GameDataFact]
    public void ClickOnExpiredOptionContract_AsksOrDeclines()
    {
        var (d, screen, game, me) = Open();
        var ads = game.Finances.Ads(me);
        var tv = new SponsorContract { Kind = AdSlotKind.Fernsehen, Sponsor = 1, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = 0 };
        ads.WritableContracts.Add(tv);

        Click(d, AdvertisingScreen.TvPanel);
        Assert.Same(tv, screen.RenewalQuestion);
        Click(d, AdvertisingScreen.YesButton);
        Assert.Null(screen.RenewalQuestion);
        Assert.Equal((12, 0), (tv.MonthsLeft, tv.OptionMonths));

        var shirt = new SponsorContract { Kind = AdSlotKind.Trikot, Sponsor = 2, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = 100 };
        ads.WritableContracts.Add(shirt);
        Click(d, AdvertisingScreen.JerseyPanel);
        Assert.Null(screen.RenewalQuestion);
        Assert.Equal(["Die Firma", "Korona Soft", "wird den Vertrag", "nicht verlängern."], screen.MessageLines);
        Assert.DoesNotContain(shirt, ads.Contracts);
        d.Click(10, 10);
        Assert.Empty(screen.MessageLines);
    }
}
