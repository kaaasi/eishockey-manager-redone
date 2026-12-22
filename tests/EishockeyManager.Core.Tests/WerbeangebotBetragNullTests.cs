using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Werbeangebot mit Betrag 0. [ORIGINAL] em.exe 0x3FB47 schreibt bei Bewertung 0 (W = 0) den Betrag
/// random(0, 0) = 0 und dazu Banden, Laufzeit, Option und Bewertung; der Werbebildschirm (Datei 0x2B94A–0x2B972) und der Import
/// zählen einen Eintrag mit Betrag 0 als kein Angebot – wie ein gelöschter (Datei 0x3FDB5 leert nur +0…+3). Nachbildung:
/// tools/reverse-engineering/abgleich/a1146_angebot_betrag0.py. Vorher rot: das Remake legte ein Angebot über 0 DM an, das der
/// Werbebildschirm anbot und das die zweite HOK-Rundreise verlor.
/// </summary>
public class WerbeangebotBetragNullTests
{
    [Fact]
    public void RatingZero_CreatesNoOffer()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        game.Finance(me).SponsorRating = 0;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        foreach (var kind in Enum.GetValues<AdSlotKind>())
        {
            Assert.Empty(game.Finances.Ads(me).Offers[kind]);
            for (var p = 0; p < Sponsor.For(kind).Length; p++)
                Assert.Null(game.Finances.Ads(me).OfferFrom(kind, p));
        }
    }

    /// <summary>Ein altes Angebot des Partners verschwindet, wenn er mit Betrag 0 neu bedient wird (0x3FC73 überschreibt +0…+3).</summary>
    [Fact]
    public void RatingZero_ReplacesOldOfferByNone()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        Assert.NotEmpty(game.Finances.Ads(me).Offers[AdSlotKind.Trikot]);
        game.Finance(me).SponsorRating = 0;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        Assert.Empty(game.Finances.Ads(me).Offers[AdSlotKind.Trikot]);
    }

    /// <summary>Die Würfe bleiben: Laufzeit, Option und Banden werden auch bei Betrag 0 gezogen (0x3FD07–0x3FD8E), Banden je Art.</summary>
    [Fact]
    public void RatingZero_DrawsLikeAnyOffer()
    {
        var a = TestGames.Create(seed: 7);
        var b = TestGames.Create(seed: 7);
        a.Finance(a.ActiveManager).SponsorRating = 0;
        b.Finance(b.ActiveManager).SponsorRating = 0;
        a.Finances.RefreshSponsorOffers(a.ActiveManager, noDice: false);
        // Gegenrechnung: dieselben Würfe in der Reihenfolge von 0x3FB47 ohne Angebot.
        var r = b.OriginalRandom;
        // Arten in der Folge des Originals, zehn Plätze je Art (Fernsehen ab Platz 5 nur der erste Wurf), Bandenwurf je Art.
        foreach (var kind in SponsorRules.OriginalKindOrder)
        {
            for (var p = 0; p < 10; p++)
            {
                if (SquadSetup.Between(r, 0, 2 * p / 3) != 0 || p >= Sponsor.For(kind).Length)
                    continue;
                if (SquadSetup.Between(r, 0, 5) != 0 && SquadSetup.Between(r, 0, 4) <= p)
                    continue;
                var m = SquadSetup.Between(r, 20, 22);
                Assert.Equal(0, SponsorRules.OfferAmountThirds(0, kind, p, m, r));
                SponsorRules.Boards(m, r);
                SponsorRules.Duration(r);
            }
        }
        Assert.Equal(b.OriginalRandom.Next(), a.OriginalRandom.Next());
    }
}
