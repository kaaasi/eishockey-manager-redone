using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Angebote für die beiden Eistafeln. [ABWEICHUNG] Jede Tafel zeigt und nimmt ihre eigene Reihe, die der Angebotswurf 0x3FB47 füllt (3 und
/// 4); der Werbebildschirm des Originals liest für beide die Reihe 3 (em.exe Datei 0x2B3FD, 0x2BA49, 0x2B711).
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

    /// <summary>„Annehmen“ kopiert den Satz aus der Reihe der gewählten Tafel (0x2BC93) und leert nur ihn (0x2BCC4); die andere Reihe bleibt.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void JedeTafel_HatIhreEigeneReihe(bool secondFirst)
    {
        var (game, me, ads) = Create();
        ads.Offers[AdSlotKind.Eisflaeche] = new()
        {
            [2] = new SponsorOffer(AdSlotKind.Eisflaeche, 2, 12, 1, 2_000, 12, 40), [5] = new SponsorOffer(AdSlotKind.Eisflaeche, 5, 24, 1, 5_000),
        };
        ads.Offers[AdSlotKind.Eisflaeche2] = new()
        {
            [2] = new SponsorOffer(AdSlotKind.Eisflaeche2, 2, 24, 1, 3_000, 0, 60), [7] = new SponsorOffer(AdSlotKind.Eisflaeche2, 7, 12, 1, 9_000),
        };
        Assert.Equal((2_000L, 3_000L), (ads.OfferFrom(AdSlotKind.Eisflaeche, 2)!.MonthlyAmount, ads.OfferFrom(AdSlotKind.Eisflaeche2, 2)!.MonthlyAmount));
        Assert.Null(ads.OfferFrom(AdSlotKind.Eisflaeche2, 5));
        Assert.Null(ads.OfferFrom(AdSlotKind.Eisflaeche, 7));

        foreach (var slot in secondFirst ? new[] { Second, First } : [First, Second])
        {
            var expected = slot == First ? (slot.Kind, 2, 2_000L, 12, 12, 40) : (slot.Kind, 2, 3_000L, 24, 0, 60);
            var contract = game.Finances.AcceptOffer(me, slot, 2)!;
            Assert.Equal(expected,
                (contract.Kind, contract.Sponsor, contract.MonthlyAmount, contract.MonthsLeft, contract.OptionMonths, contract.SignedRating));
            Assert.Same(contract, ads.ContractAt(slot));
            Assert.Null(ads.OfferFrom(slot.Kind, 2));
        }
        Assert.Equal(5_000, ads.MonthlyIncome);
        Assert.Equal([5], ads.Offers[AdSlotKind.Eisflaeche].Keys);
        Assert.Equal([7], ads.Offers[AdSlotKind.Eisflaeche2].Keys);
    }

    /// <summary>Der Wurf bleibt der des Originals: fünf Reihen zu zehn Plätzen (0x3FDC6, 0x3FDD0), beide Eistafeln mit eigenen Zügen.</summary>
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
    /// Laufende Verträge und Angebote beider Tafeln überstehen Sichern und Laden unverändert.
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
        foreach (var kind in new[] { AdSlotKind.Eisflaeche, AdSlotKind.Eisflaeche2 })
            for (var p = 0; p < Sponsor.Companies.Count; p++)
                Assert.Equal(ads.OfferFrom(kind, p), again.OfferFrom(kind, p));
        Assert.Equal(8_500, again.MonthlyIncome);
        Assert.Equal((4_000L, 4_500L), (again.ContractAt(First)!.MonthlyAmount, again.ContractAt(Second)!.MonthlyAmount));
    }

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager mit HALLE und MEGAFROST: Jeder Vertrag kommt aus der Reihe seiner Tafel, die ihn danach
    /// nicht mehr führt; die andere Reihe bleibt, und die Annahme zieht keinen Zufall.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_JedeTafelNimmtAusIhrerReihe(bool active)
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
                foreach (var offer in ads.Offers.GetValueOrDefault(slot.Kind)?.Values.ToList() ?? [])
                {
                    var other = ads.Offers[slot == First ? AdSlotKind.Eisflaeche2 : AdSlotKind.Eisflaeche].ToList();
                    using var draws = Draws.Record();
                    if (g.Finances.AcceptOffer(me, slot, offer.Sponsor) is not { } contract)
                        continue;
                    accepted++;
                    Assert.Empty(draws.Entries);
                    Assert.Equal((slot.Kind, offer.MonthlyAmountThirds, offer.Months), (contract.Kind, contract.MonthlyAmountThirds, contract.MonthsLeft));
                    Assert.False(ads.Offers[slot.Kind].ContainsKey(offer.Sponsor));
                    Assert.Equal(other, ads.Offers[slot == First ? AdSlotKind.Eisflaeche2 : AdSlotKind.Eisflaeche]);
                }
            Assert.All(ads.Contracts.Where(c => c.MonthsLeft == 0).ToList(), c => Assert.True(c.OptionMonths > 0));
        });
        Assert.Equal(active, accepted > 2);
    }
}
