using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Lampe 4 (freie Werbefläche) kannte nur eine
/// Eistafel; es gibt aber zwei mit eigener Freigabe. [ORIGINAL] em.exe Datei
/// 0x42C09–0x42C1E (Fläche 9, Überdachung HALLE) und 0x42C20–0x42C35 (Fläche 10, Kühlanlage MEGAFROST) prüfen jede
/// Tafel getrennt.
/// </summary>
public class AdvertisingLampTests
{
    private static ScreenDriver WithAllOtherAdsTaken(int roof, int cooling, params AdSlotKind[] iceContracts)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var finance = game.Finance(me);
        finance.Stadium.SetLevel(StadiumFeature.Ueberdachung, roof);
        finance.Stadium.SetLevel(StadiumFeature.Kuehlanlage, cooling);

        var ads = game.Finances.Ads(me);
        void Take(AdSlot slot, int boards = 1)
        {
            var row = SponsorRules.OfferRow(slot.Kind); // beide Eistafeln lesen eine Reihe (0x2B711)
            ads.Offers[row] = new() { [1] = new SponsorOffer(row, 1, 12, boards, 1_000) };
            Assert.NotNull(game.Finances.AcceptOffer(me, slot, 1));
        }
        foreach (var board in ads.FreeBoards().ToArray())
            Take(new AdSlot(AdSlotKind.Bande, board));
        foreach (var kind in new[] { AdSlotKind.Trikot, AdSlotKind.Fernsehen })
            if (ads.ContractAt(new AdSlot(kind)) is null)
                Take(new AdSlot(kind));
        foreach (var kind in iceContracts)
            Take(new AdSlot(kind));
        d.Move(1, 239);
        return d;
    }

    [GameDataFact]
    public void BothBoardsAvailable_FirstTaken_SecondFree_IsRed()
    {
        var d = WithAllOtherAdsTaken(roof: 2, cooling: 2, AdSlotKind.Eisflaeche);
        Assert.True(PixelVereinTests.LampRed(d, 4));
    }

    [GameDataFact]
    public void OnlySecondBoardAvailable_AndTaken_IsGreen()
    {
        var d = WithAllOtherAdsTaken(roof: 0, cooling: 2, AdSlotKind.Eisflaeche2);
        Assert.False(PixelVereinTests.LampRed(d, 4));
    }

    [GameDataFact]
    public void BothBoardsTaken_IsGreen()
    {
        var d = WithAllOtherAdsTaken(roof: 2, cooling: 2, AdSlotKind.Eisflaeche, AdSlotKind.Eisflaeche2);
        Assert.False(PixelVereinTests.LampRed(d, 4));
    }

    /// <summary>
    /// Kündbare Verträge belegen ihre Fläche: [ORIGINAL] Die Lampe prüft nur den Betrag des Vertrags (0x42BFF–0x42C07), nicht Bit 0x80 der
    /// Option. Erst eine Bande ganz ohne Vertrag macht sie rot.
    /// </summary>
    [GameDataFact]
    public void CancellableContracts_AreGreen_UntilABoardIsEmpty()
    {
        var d = WithAllOtherAdsTaken(roof: 2, cooling: 2, AdSlotKind.Eisflaeche, AdSlotKind.Eisflaeche2);
        var game = d.Host.View.Game;
        game.Finances.MarkContractsCancellable(game.ActiveManager);
        var ads = game.Finances.Ads(game.ActiveManager);
        Assert.Equal(Sponsoring.BoardCount, ads.FreeBoards().Count());
        d.Move(1, 238);
        Assert.False(PixelVereinTests.LampRed(d, 4));

        Assert.True(ads.WritableContracts.Remove(ads.ContractAt(new AdSlot(AdSlotKind.Bande, 3))!));
        d.Move(1, 239);
        Assert.True(PixelVereinTests.LampRed(d, 4));
    }
}
