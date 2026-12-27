using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>Werbung: Angebote, Verträge, monatliche Einnahmen.</summary>
public class SponsorTests
{
    private static (GameState Game, Manager Me) Create()
    {
        var game = TestGames.Create();
        return (game, game.ActiveManager);
    }

    private static void SetOffer(GameState game, Manager me, AdSlotKind kind, int sponsor, int boards, long amount, int months = 12)
    {
        var ads = game.Finances.Ads(me);
        ads.Offers[kind][sponsor] = new SponsorOffer(kind, sponsor, months, boards, amount);
    }

    [Fact]
    public void Partners_MatchTheOriginal()
    {
        Assert.Equal(10, Sponsor.Companies.Count);
        Assert.Equal(5, Sponsor.Stations.Count);
        Assert.Equal("JWE Service GmbH", Sponsor.Companies[0].Name);
        Assert.Equal("premium", Sponsor.Stations[4].Name);
        Assert.All(Sponsor.Companies, c => Assert.NotEmpty(c.Info));
    }

    [Fact]
    public void AcceptOffer_OccupiesBoardsAndRaisesIncome()
    {
        var (game, me) = Create();
        var before = game.MonthlyIncome(me);
        SetOffer(game, me, AdSlotKind.Bande, sponsor: 1, boards: 2, amount: 7_000);

        var contract = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 6), 1);
        Assert.NotNull(contract);
        // (F06/A888): [ORIGINAL] je Bande das erste freie Feld ab Feld 0 (Datei 0x2BAD9,
        // 0x2BADE–0x2BB6D), Betrag je Feld (0x3E657, Datei 0x3E70C–0x3E734); vorher [6, 0] und einmal 7.000.
        // Danach sortiert es nach Betrag, freie Felder links (Datei 0x2BB84–0x2BC91).
        Assert.Equal([5, 6], contract!.Boards);
        Assert.Equal(before + 2 * 7_000, game.MonthlyIncome(me));
        Assert.Null(game.Finances.Ads(me).OfferFrom(AdSlotKind.Bande, 1)); // Angebot verbraucht

        // [ORIGINAL] Datei 0x2BA9D–0x2BAD1: das angeklickte Feld zählt nicht, nur die Zahl freier Felder (vorher „Feld belegt“ → null).
        SetOffer(game, me, AdSlotKind.Bande, sponsor: 2, boards: 1, amount: 3_000);
        Assert.Equal([4], game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 6), 2)!.Boards);
    }

    [Fact]
    public void AcceptOffer_FailsWithoutEnoughFreeBoards()
    {
        var (game, me) = Create();
        for (var b = 0; b < Sponsoring.BoardCount - 1; b++)
        {
            SetOffer(game, me, AdSlotKind.Bande, b, 1, 1_000);
            Assert.NotNull(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, b), b));
        }
        SetOffer(game, me, AdSlotKind.Bande, 9, 2, 5_000);
        Assert.Null(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 6), 9));
    }

    [Fact]
    public void Contracts_PayMonthlyAndExpire()
    {
        var (game, me) = Create();
        SetOffer(game, me, AdSlotKind.Fernsehen, 0, 1, 15_000, months: 1);
        game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Fernsehen), 0);
        var sponsorsBefore = game.Finance(me).Book.Current(FinanceCategory.Sponsoren);

        // bis zum nächsten Monatsersten: Buchung am Monatsletzten, Ablauf am 1.
        var day = game.Finances.FinanceDay + 1;
        while (SeasonCalendar.LayoutDate(day).Day != 1)
            day++;
        game.AdvanceFinanceTo(day);

        var paid = game.Finance(me).Book.Current(FinanceCategory.Sponsoren) - sponsorsBefore;
        Assert.Equal(15_000 + game.Finances.MonthlyBaseIncome(me), paid);
        Assert.Empty(game.Finances.Ads(me).Contracts);
    }

    [Fact]
    public void Offers_AtStartForEveryPartner_WithinTheOriginalEnvelope()
    {
        // Bei einem Spiel über eine Saison bekommt beim Spielstart jede Art und jeder
        // Partner ein Angebot ohne Würfeln (em.exe 0x2A051); Beträge liegen zwischen den Grenzen der Angebotsformel
        // (0x3FC1A) für die beim Start gespeicherte Bewertung (0x97CE).
        // Im ersten Menü ist der Tageswechsel zu Tag 0 gerechnet; dessen Tagesabschluss
        // bewertet neu (0x3F833, Datei 0x55230). Die Angebote tragen weiter die Startbewertung, die aktuelle Bewertung ist die von
        // Tag 0 (vorher: beide gleich, weil Tag 0 erst nach dem ersten Menü lief).
        // Die Startbewertung wird unabhängig von den Angeboten bestimmt – Bewertung des Startzustands, bevor die
        // Wettbewerbe angemeldet sind (InitializeManagerSystems: RenewOffers vor InitializeCompetitions), an einer Kopie ohne
        // Wettbewerbe; für diesen Start hängt sie nicht vom Zufall ab (MinRandom = MaxRandom). Tag 0 bewertet mit Pokal und
        // Europapokal neu, deshalb weicht die aktuelle Bewertung hier ab (67 → 70). [APPROX] Ob das Original die Wettbewerbe
        // ebenfalls erst nach 0x2A03B anmeldet, prüft der Test nicht; er sichert die Reihenfolge des Remakes.
        var setup = new GameSetup { Duration = GameDuration.EineSaison };
        setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = 2 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        var me = game.ActiveManager;
        var ads = game.Finances.Ads(me);
        Assert.Equal(SponsorRating.Compute(game, me), game.Finance(me).SponsorRating);
        var start = SaveGame.Load(SaveGame.Save(game)).Game!;
        // Der Europapokal ist bei den Werbeangeboten schon ausgelost ([ORIGINAL] Datei 0x298B1 vor
        // der Managerschleife mit 0x2A03B), der DEB-Pokal noch nicht (Datei 0x43A8C) – Kopie nur ohne DEB-Pokal (vorher ohne alle
        // Wettbewerbe: 67; Rückschaltprobe: alter Code + dieser Test → rot, 67 ≠ 70).
        start.Seasons.Competitions.RemoveAll(c => c is DebCup);
        var rating = SponsorRating.Compute(start, start.ActiveManager, new MinRandom());
        Assert.Equal(rating, SponsorRating.Compute(start, start.ActiveManager, new MaxRandom()));
        // Vorher wich die Bewertung von Tag 0 ab (67 → 70), weil erst sie den Europapokal sah; jetzt sieht ihn schon die
        // Startbewertung (Verein 2 = deutscher Meister im Europapokal), der DEB-Pokal ändert sie bei diesem Start nicht.
        Assert.Equal(rating, game.Finance(me).SponsorRating);
        Assert.InRange(rating, 0, 100);
        Assert.Equal(Enum.GetValues<AdSlotKind>().Length, ads.Offers.Count);
        foreach (var kind in Enum.GetValues<AdSlotKind>())
        {
            Assert.Equal(Sponsor.For(kind).Count, ads.Offers[kind].Count);
            foreach (var offer in ads.Offers[kind].Values)
            {
                var low = FinanceRules.ToMarks(SponsorRules.OfferAmountThirds(rating, kind, offer.Sponsor, 20, new MinRandom()));
                var high = FinanceRules.ToMarks(SponsorRules.OfferAmountThirds(rating, kind, offer.Sponsor, 22, new MaxRandom()));
                Assert.InRange(offer.MonthlyAmount, low, high);
                Assert.Equal(rating, offer.Rating);
                Assert.Contains(offer.Months, new[] { 12, 24 });
                Assert.Contains(offer.OptionMonths, new[] { 0, 12, 24 });
                Assert.InRange(offer.Boards, 1, 3); // [ORIGINAL] Bandenwurf bei jeder Art in +4 (Datei 0x3FD07–0x3FD37)
            }
        }
    }

    private sealed class MinRandom : RandomSource
    {
        internal override int Next(int minValue, int maxValue) => minValue;
    }

    private sealed class MaxRandom : RandomSource
    {
        internal override int Next(int minValue, int maxValue) => maxValue - 1;
    }
}
