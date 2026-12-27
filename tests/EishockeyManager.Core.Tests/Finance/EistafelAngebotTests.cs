using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Angebote für die beiden Eistafeln: Der Werbebildschirm liest für beide die Angebotsreihe 3 (em.exe Datei 0x2B3FD, 0x2BA49, 0x2B711). Der
/// Angebotswurf 0x3FB47 füllt auch die Reihe 4, die niemand liest.
/// </summary>
public class EistafelAngebotTests
{
    private static readonly AdSlot First = new(AdSlotKind.Eisflaeche), Second = new(AdSlotKind.Eisflaeche2);

    private static (GameState Game, Manager Me, Sponsoring Ads) Create(int seed = 3)
    {
        var game = TestGames.Create(seed);
        var me = game.ActiveManager;
        game.Finance(me).Stadium.SetLevel(StadiumFeature.Ueberdachung, 2);
        game.Finance(me).Stadium.SetLevel(StadiumFeature.Kuehlanlage, 2);
        return (game, me, game.Finances.Ads(me));
    }

    /// <summary>„Annehmen“ kopiert den Satz der Reihe 3 auf die gewählte Tafel (0x2BC93) und leert ihn (0x2BCC4): Die andere Tafel hat ihn dann auch nicht mehr.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BeideTafeln_TeilenEineReihe(bool secondFirst)
    {
        var (game, me, ads) = Create();
        ads.Offers[AdSlotKind.Eisflaeche] = new()
        {
            [2] = new SponsorOffer(AdSlotKind.Eisflaeche, 2, 12, 1, 2_000, 12, 40), [5] = new SponsorOffer(AdSlotKind.Eisflaeche, 5, 24, 1, 5_000),
        };
        ads.Offers[AdSlotKind.Eisflaeche2] = new() { [7] = new SponsorOffer(AdSlotKind.Eisflaeche2, 7, 12, 1, 9_000) };
        Assert.Equal(ads.OfferFrom(AdSlotKind.Eisflaeche, 2), ads.OfferFrom(AdSlotKind.Eisflaeche2, 2));
        Assert.Null(ads.OfferFrom(AdSlotKind.Eisflaeche2, 7));

        var (taken, other) = secondFirst ? (Second, First) : (First, Second);
        var contract = game.Finances.AcceptOffer(me, taken, 2)!;
        Assert.Equal((taken.Kind, 2, 2_000L, 12, 12, 40),
            (contract.Kind, contract.Sponsor, contract.MonthlyAmount, contract.MonthsLeft, contract.OptionMonths, contract.SignedRating));
        Assert.Same(contract, ads.ContractAt(taken));
        Assert.Null(ads.ContractAt(other));
        Assert.Null(ads.OfferFrom(other.Kind, 2));
        Assert.Null(game.Finances.AcceptOffer(me, other, 2));
        Assert.Null(game.Finances.AcceptOffer(me, Second, 7));
        Assert.Equal(5_000, game.Finances.AcceptOffer(me, other, 5)!.MonthlyAmount);
        Assert.Equal(7_000, ads.MonthlyIncome);
        Assert.Equal([7], ads.Offers[AdSlotKind.Eisflaeche2].Keys);
    }

    /// <summary>Der Wurf bleibt der des Originals: fünf Reihen zu zehn Plätzen (0x3FDC6, 0x3FDD0), die ungelesene Reihe 4 eingeschlossen.</summary>
    [Fact]
    public void Wurf_FuelltWeiterFuenfReihen()
    {
        var (game, me, ads) = Create();
        game.Finance(me).SponsorRating = 50;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        Assert.Equal(Enumerable.Range(0, 10), ads.Offers[AdSlotKind.Eisflaeche].Keys);
        Assert.Equal(Enumerable.Range(0, 10), ads.Offers[AdSlotKind.Eisflaeche2].Keys);
        Assert.NotEqual(ads.Offers[AdSlotKind.Eisflaeche].Values.Select(o => o.MonthlyAmountThirds),
            ads.Offers[AdSlotKind.Eisflaeche2].Values.Select(o => o.MonthlyAmountThirds));
    }

    /// <summary>
    /// Laufende Verträge beider Tafeln überstehen Sichern und Laden mit unveränderter Einnahme, auch wenn der zweite noch aus der eigenen Reihe
    /// der zweiten Tafel stammt.
    /// </summary>
    [Fact]
    public void LaufendeVertraege_BleibenBeimLaden()
    {
        var (game, _, ads) = Create();
        ads.WritableContracts.Add(new SponsorContract { Kind = AdSlotKind.Eisflaeche, Sponsor = 1, Boards = [], MonthlyAmount = 4_000, MonthsLeft = 5 });
        ads.WritableContracts.Add(new SponsorContract { Kind = AdSlotKind.Eisflaeche2, Sponsor = 1, Boards = [], MonthlyAmount = 4_500, MonthsLeft = 7 });
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        var again = loaded.Game!.Finances.Ads(loaded.Game.ActiveManager);
        Assert.Equal(8_500, again.MonthlyIncome);
        Assert.Equal((4_000L, 4_500L), (again.ContractAt(First)!.MonthlyAmount, again.ContractAt(Second)!.MonthlyAmount));
    }

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager mit HALLE und MEGAFROST: Jeder Vertrag der zweiten Tafel kommt aus der Reihe 3, die ihn
    /// danach nicht mehr führt; die Annahme zieht keinen Zufall.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_ZweiteTafelNimmtAusDerGemeinsamenReihe(bool active)
    {
        var (game, me, ads) = Create(16);
        var accepted = 0;
        RngTwinProbeTests.Run(game, active, g =>
        {
            if (!active)
            {
                Assert.Empty(ads.Contracts);
                return;
            }
            foreach (var slot in new[] { Second, First })
                foreach (var offer in ads.Offers.GetValueOrDefault(AdSlotKind.Eisflaeche)?.Values.ToList() ?? [])
                {
                    using var draws = Draws.Record();
                    if (g.Finances.AcceptOffer(me, slot, offer.Sponsor) is not { } contract)
                        continue;
                    accepted++;
                    Assert.Empty(draws.Entries);
                    Assert.Equal((slot.Kind, offer.MonthlyAmountThirds, offer.Months), (contract.Kind, contract.MonthlyAmountThirds, contract.MonthsLeft));
                    Assert.False(ads.Offers[AdSlotKind.Eisflaeche].ContainsKey(offer.Sponsor));
                }
            Assert.All(ads.Contracts.Where(c => c.MonthsLeft == 0).ToList(), c => Assert.True(c.OptionMonths > 0));
        });
        Assert.Equal(active, accepted > 2);
    }
}
