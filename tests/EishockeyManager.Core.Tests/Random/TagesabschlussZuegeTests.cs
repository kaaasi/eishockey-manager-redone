using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zugfolge im Tagesabschluss und im Takt gegen den Mitschnitt des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file52/mitschnitt/tag01/zuege-original.tsv.gz</c>, ein Manager):
/// <list type="bullet">
/// <item>0x3ED01: 11 Züge random(0, 10) der Baufirmen (Datei 0x3ED20), danach der Börsentag 0x5784A (Datei 0x3ED4A, erster Zug
///   random(0, 400) an 0x579B2), danach die Werbebewertung 0x3F833 (Nr 27148–27178).</item>
/// <item>0x3F833 zieht random(32, 32), random(47, 47) und random(12, 12) (Datei 0x3F8F3, 0x3F909, 0x3F996) vor random(35, 55).</item>
/// <item>Verletzung außerhalb des Spiels: +0x32 nach dem Ereignisbyte des Vortags (Datei 0x0743E; Nr 27861 random(0, 312)).</item>
/// </list>
/// </summary>
public class TagesabschlussZuegeTests
{
    [Fact]
    public void Tagesabschluss_BoersentagNachDenBaufirmenVorDerWerbebewertung()
    {
        var game = TestGames.Create();
        Assert.Single(game.Managers);
        using var log = Draws.Record();
        TestSeason.PlayMatchDay(game);
        TestSeason.PlayMatchDay(game);

        var close = log.Entries.Where(e => e.Scope.StartsWith(DrawScopes.DayClose, StringComparison.Ordinal)).ToList();
        // Ein Durchlauf: 11 Baufirmen, Börsentag (Tendenz random(0, 2)/random(2, 8) an 0x57950/0x5798D möglich, dann
        // random(0, 400) der ersten Aktie), Werbebewertung ab random(32, 32).
        Assert.All(close.Take(11), e => Assert.Equal((0, 10), (e.Low, e.High)));
        var stock = close.FindIndex(e => e is { Low: 0, High: 400 });
        var rating = close.FindIndex(e => e is { Low: 32, High: 32 });
        Assert.InRange(stock, 11, 13);
        Assert.True(rating > stock, $"Werbebewertung an Zug {rating}, Börsentag an Zug {stock}");
    }

    [Fact]
    public void Werbebewertung_ZiehtDieFaktorenVorDerSternschleife()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        SponsorRating.Compute(game, game.Managers[0]);

        var bounds = log.Entries.Select(e => (e.Low, e.High)).ToList();
        Assert.Equal([(32, 32), (47, 47), (12, 12)], bounds.Take(3));
        Assert.DoesNotContain((32, 32), bounds.Skip(3));
    }

    /// <summary>
    /// [ORIGINAL] 0x3FB47: nach m = random(20, 22) (Datei 0x3FC22) und dem Betrag (0x3FC4A) der Bandenwurf random(0, m − 15)
    /// (0x3FD11) für jede Art, nicht nur die Bande (Mitschnitt FILE52 Tag 7, Nr 26977–26990).
    /// </summary>
    [Fact]
    public void Werbeangebote_BandenwurfFuerJedeArt()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        game.Finances.RefreshSponsorOffers(game.Managers[0], noDice: true);

        var draws = log.Entries.ToList();
        var offers = 0;
        for (var i = 0; i + 2 < draws.Count; i++)
        {
            if (draws[i] is not { Low: 20, High: 22 })
                continue;
            offers++;
            Assert.Equal((0, draws[i].Value - 15), (draws[i + 2].Low, draws[i + 2].High));
        }
        Assert.True(offers > Sponsor.For(AdSlotKind.Bande).Length, $"{offers} Angebote");
    }

    /// <summary>
    /// [ORIGINAL] 0x3FB47: zehn Partnerplätze je Art, auch beim Fernsehen (fünf Sender); der Wurf random(0, 2p/3) (Datei 0x3FBBF)
    /// fällt auch für die Plätze 5–9 des Fernsehens (Mitschnitt FILE52 Tag 7, Nr 27049). Je Art genau ein Wurf random(0, 6)
    /// für Platz 9; der Bandenwurf random(0, m − 15) mit m = 21 steht zwei Züge nach random(20, 22) und zählt nicht.
    /// </summary>
    [Fact]
    public void Werbeangebote_ZehnPartnerplaetzeAuchBeimFernsehen()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        game.Finances.RefreshSponsorOffers(game.Managers[0], noDice: false);

        var draws = log.Entries.ToList();
        var lastPartner = draws.Where((e, i) => e is { Low: 0, High: 6 } && !(i >= 2 && draws[i - 2] is { Low: 20, High: 22 }))
            .Count();
        Assert.Equal(Enum.GetValues<AdSlotKind>().Length, lastPartner);
        Assert.DoesNotContain(game.Finances.Ads(game.Managers[0]).Offers[AdSlotKind.Fernsehen].Keys, p => p >= Sponsor.For(AdSlotKind.Fernsehen).Length);
    }

    /// <summary>
    /// [ORIGINAL] 0x3FB47 rechnet die Arten in der Folge der Angebotstabelle: Bande, Trikot, Fernsehen, Eistafeln (Mitschnitt FILE52
    /// Tag 2, Nr 28352). Die Zugfolge lässt sich nur mit dieser Folge nachlesen: beim Fernsehen entfällt ab Platz 5 nach
    /// random(0, 2p/3) = 0 der Wurf random(0, 5 − W/200), bei den übrigen Arten nicht.
    /// </summary>
    [Fact]
    public void Werbeangebote_ArtenInDerReihenfolgeDesOriginals()
    {
        var game = TestGames.Create();
        var manager = game.Managers[0];
        game.Finances.UpdateSponsorRating(manager);
        var w = 10 * game.Finance(manager).SponsorRating;
        var drawsAt = game.OriginalRandom.Capture();
        using var log = Draws.Record();
        game.Finances.RefreshSponsorOffers(manager, noDice: false);
        var draws = log.Entries.Select(e => (e.Low, e.High, e.Value)).ToList();

        Assert.True(Parses(draws, SponsorRules.OriginalKindOrder, w));
        AdSlotKind[] remakeOrder = [AdSlotKind.Bande, AdSlotKind.Eisflaeche, AdSlotKind.Trikot, AdSlotKind.Fernsehen, AdSlotKind.Eisflaeche2];
        Assert.False(Parses(draws, remakeOrder, w), $"Zugfolge ab Zustand {drawsAt} trennt die Reihenfolgen nicht");
    }

    /// <summary>Liest die Züge von 0x3FB47 mit der Artfolge <paramref name="order"/> nach; false, wenn eine Grenze nicht passt.</summary>
    private static bool Parses(List<(int Low, int High, int Value)> draws, AdSlotKind[] order, int w)
    {
        var i = 0;
        bool Next(int low, int high, out int value)
        {
            value = 0;
            if (i >= draws.Count || draws[i].Low != low || draws[i].High != high)
                return false;
            value = draws[i++].Value;
            return true;
        }

        foreach (var kind in order)
        {
            for (var p = 0; p < 10; p++)
            {
                if (!Next(0, 2 * p / 3, out var first))
                    return false;
                if (first != 0)
                    continue;
                if (kind == AdSlotKind.Fernsehen && p >= 5)
                    continue;
                if (!Next(0, 5 - w / 200, out var keep))
                    return false;
                if (keep != 0)
                {
                    if (!Next(0, 4, out var cut))
                        return false;
                    if (cut <= p)
                        continue;
                }
                if (!Next(20, 22, out var m) || i >= draws.Count)
                    return false;
                i++; // Betrag
                if (!Next(0, m - 15, out var boards))
                    return false;
                if (boards == 0 && !Next(2, 3, out _))
                    return false;
                if (!Next(1, 2, out var years) || !Next(0, 7, out var option))
                    return false;
                if (option == 0 && !Next(1, 3 - years, out _))
                    return false;
            }
        }
        return i == draws.Count;
    }

    [Theory]
    [InlineData(3, 0x32)] // 13. September (Ligaspieltag), Vortag ohne Ereignis
    [InlineData(1, 0)] // 11. September, Vortag 10. September Ligaspieltag
    [InlineData(0, 0x32)] // Saisonstart: [0x828 + 0] = 0
    public void VerletzungAusserhalbDesSpiels_ZuschlagNachDemVortag(int day, int bonus)
    {
        Assert.Equal(30 * 2 + 0x140 - 2 * 50 + bonus + 100, TransferModule.InjuryOutsideMatchLimit(day, strain: 50, difficulty: 2));
    }
}
