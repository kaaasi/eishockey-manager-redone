using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regressionstests zu den Finanzbefunden
/// NP-01 (Werbebewertung 0x3F833), NP-02 (Werbeflächen, Angebote, Vertragsende) und NP-03
/// (Monatsabschluss am Monatsletzten).
/// </summary>
public class FinanceWerbungTests
{
    private sealed class MinRandom : RandomSource
    {
        internal override int Next(int minValue, int maxValue) => minValue;
    }

    private sealed class MaxRandom : RandomSource
    {
        internal override int Next(int minValue, int maxValue) => maxValue - 1;
    }

    /// <summary>Tag der Zeitleiste zu einem Datum der Saison (Layout 10.09.1989 – 29.04.1990).</summary>
    private static int DayOf(int month, int day)
    {
        var start = SeasonCalendar.LayoutDate(0);
        return new DateOnly(month >= 9 ? start.Year : start.Year + 1, month, day).DayNumber - start.DayNumber;
    }

    // ---- Monatsabschluss -------------------------------------------------------------------

    /// <summary>Nach dem 31. Januar ist die Januarabrechnung gebucht, nicht erst am 1. Februar (0x3F02C).</summary>
    [Fact]
    public void MonthlySettlement_RunsOnLastDayOfMonth()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        game.AdvanceFinanceTo(DayOf(1, 30));
        var before = game.Finance(me).Book.Current(FinanceCategory.Gehaelter);
        game.AdvanceFinanceTo(DayOf(1, 31));
        var afterLastDay = game.Finance(me).Book.Current(FinanceCategory.Gehaelter);
        Assert.True(afterLastDay < before, "Am 31. Januar keine Gehälter gebucht.");
        game.AdvanceFinanceTo(DayOf(2, 1));
        Assert.Equal(afterLastDay, game.Finance(me).Book.Current(FinanceCategory.Gehaelter));
    }

    // ---- Bewertung -------------------------------------------------------------------------

    /// <summary>
    /// Die Wettbewerbsterme sind 0/1 für „gerade im Wettbewerb“, keine ewigen Titelzähler. Bundesliga (t = 0)
    /// ohne laufende Wettbewerbe: 2 · (80 · 0 + 170) = 340, nicht 2 · (240 + 170) = 820 bei drei Meistertiteln.
    /// </summary>
    [Fact]
    public void CompetitionTerms_AreCurrentParticipation_NotEternalTitles()
    {
        Assert.Equal(340, SponsorRating.CompetitionScore(0, inChampionship: false, inCup: false, cupRound: 0, inEurope: false, europeRound: 0));
        Assert.Equal(2 * (80 + 170), SponsorRating.CompetitionScore(0, inChampionship: true, inCup: false, cupRound: 0, inEurope: false, europeRound: 0));
        // Pokal ausgelost (Pokalrunde 2), nicht mehr dabei: 32 · (0 − 2) = −64; dabei: 32 · (3 − 2) = 32.
        Assert.Equal(2 * 170 - 64, SponsorRating.CompetitionScore(0, false, inCup: false, cupRound: 2, false, 0));
        Assert.Equal(2 * 170 + 32, SponsorRating.CompetitionScore(0, false, inCup: true, cupRound: 2, false, 0));
        // Europapokal: 47 · (Runde + 1).
        Assert.Equal(170 + 47 * 4, SponsorRating.CompetitionScore(1, false, false, 0, inEurope: true, europeRound: 3));
    }

    /// <summary>
    /// am Spielstand: Ewige Meistertitel ändern die Bewertung nicht (gleicher Zufall). 2. Liga ohne Kader, damit
    /// die Bewertung unter der Kappung 100 bleibt (vorher +3 · 80 / 12 · 85 / 100).
    /// </summary>
    [Fact]
    public void Rating_IgnoresEternalChampionships()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Z", Head = 0, ClubIndex = 14, StartLeague = League.ZweiteLiga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        var me = game.ActiveManager;
        Assert.Equal(League.ZweiteLiga, game.Clubs[me.ClubIndex].League);
        game.Clubs[me.ClubIndex].WritablePlayers.Clear();
        var plain = SponsorRating.Compute(game, me, OriginalRandom.FromSeed(1));
        // Ewige Tabelle hat keinen Setter: Eintrag wie nach drei Meisterschaften anlegen.
        var eternal = (Dictionary<int, EternalEntry>)typeof(StatisticsModule)
            .GetField("_eternal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(game.Statistics)!;
        eternal[me.ClubIndex] = new EternalEntry { Club = me.ClubIndex, Championships = 3, CupWins = 2, EuropeanCupWins = 1 };
        Assert.Equal(3, game.Statistics.Eternal(me.ClubIndex).Championships);
        Assert.Equal(plain, SponsorRating.Compute(game, me, OriginalRandom.FromSeed(1)));
    }

    /// <summary>
    /// Star-Spieler, wenn Wert/7000 > Ø(Wert/5500) · rnd(35, 55)/10 (0x3FA24–0x3FAC3). Drei Spieler mit
    /// Wert/5500 = 100 und Wert/7000 = 78: Schwelle mindestens 350 → kein Star (vorher 3).
    /// </summary>
    [Fact]
    public void Stars_CompareWithSquadAverage()
    {
        long[] values = [550_000, 550_000, 550_000];
        Assert.Equal(78, values[0] / 7000);
        Assert.Equal(0, SponsorRating.StarCount(values, new MinRandom()));
        // Ein Ausreißer zählt erst bei genug Spielern: Ø = (5 · 1 + 909) / 6 = 152, Schwelle 532 < 5.000.000/7000 = 714.
        long[] mixed = [10_000, 10_000, 10_000, 10_000, 10_000, 5_000_000];
        Assert.Equal(1, SponsorRating.StarCount(mixed, new MinRandom()));
    }

    /// <summary>
    /// Ende in 16 Bit ohne Vorzeichen, nur nach oben auf 100 gekappt (0x3FAC5–0x3FB2E). S = −12 in der Oberliga
    /// (2 − Liga = 0): 65.524 / 12 = 5.460; · 85 = 464.100 → 16 Bit 5.348; / 100 = 53 (nicht 0).
    /// </summary>
    [Fact]
    public void Finish_WrapsInSixteenBits()
    {
        Assert.Equal(53, SponsorRating.Finish(-12, tier: 2));
        // Bundesliga: (5.460 + 20) · 85 = 465.800 → 16 Bit 7.048; / 100 = 70.
        Assert.Equal(70, SponsorRating.Finish(-12, tier: 0));
        Assert.Equal(100, SponsorRating.Finish(12_000, tier: 0));
        Assert.Equal(8, SponsorRating.Finish(126, tier: 2));
    }

    // ---- Werbeflächen und Angebote ---------------------------------------------------------

    /// <summary>
    /// Faktoren DGROUP 0x4F05 = 8, 20, 32, 15, 15: Fernsehen 32 mit Partner + 3. R = 50, m = 20, p = 0,
    /// Zufall minimal: 10.000 · 32/10 · (65 + 24) · 6/100 · 90/100 = 153.792 Drittel (vorher 52.650).
    /// </summary>
    [Fact]
    public void OfferAmount_TelevisionFactor32WithPartnerOffset()
    {
        Assert.Equal(153_792, SponsorRules.OfferAmountThirds(50, AdSlotKind.Fernsehen, 0, 20, new MinRandom()));
        // Trikot 20 ohne Versatz: 10.000 · 20/10 · 65 · 6/100 · 90/100 = 70.200.
        Assert.Equal(70_200, SponsorRules.OfferAmountThirds(50, AdSlotKind.Trikot, 0, 20, new MinRandom()));
        // Eisfläche 15, beide Tafeln.
        Assert.Equal(52_650, SponsorRules.OfferAmountThirds(50, AdSlotKind.Eisflaeche, 0, 20, new MinRandom()));
        Assert.Equal(52_650, SponsorRules.OfferAmountThirds(50, AdSlotKind.Eisflaeche2, 0, 20, new MinRandom()));
    }

    /// <summary>Eisfläche als zwei Felder – nur mit Überdachung HALLE bzw. Kühlanlage MEGAFROST (0x2B56A).</summary>
    [Fact]
    public void IceSlots_RequireHallAndMegafrost()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var stadium = game.Finance(me).Stadium;
        stadium.SetLevel(StadiumFeature.Ueberdachung, 1);
        stadium.SetLevel(StadiumFeature.Kuehlanlage, 1);
        Assert.False(game.Finances.IsAdSlotAvailable(me, new AdSlot(AdSlotKind.Eisflaeche)));
        Assert.False(game.Finances.IsAdSlotAvailable(me, new AdSlot(AdSlotKind.Eisflaeche2)));
        stadium.SetLevel(StadiumFeature.Ueberdachung, 2);
        Assert.True(game.Finances.IsAdSlotAvailable(me, new AdSlot(AdSlotKind.Eisflaeche)));
        Assert.False(game.Finances.IsAdSlotAvailable(me, new AdSlot(AdSlotKind.Eisflaeche2)));
        stadium.SetLevel(StadiumFeature.Kuehlanlage, 2);
        Assert.True(game.Finances.IsAdSlotAvailable(me, new AdSlot(AdSlotKind.Eisflaeche2)));

        stadium.SetLevel(StadiumFeature.Ueberdachung, 0);
        game.Finances.Ads(me).Offers[AdSlotKind.Eisflaeche] = new() { [0] = new SponsorOffer(AdSlotKind.Eisflaeche, 0, 12, 1, 1_000) };
        Assert.Null(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Eisflaeche), 0));
    }

    /// <summary>
    /// Startangebote ohne Würfeln nur bei Spieldauer eine Saison (0x2A051); sonst würfelt auch der Start –
    /// Partner 9 bleibt mit Wahrscheinlichkeit 6/7 beim (leeren) alten Angebot.
    /// </summary>
    [Fact]
    public void StartOffers_DicedUnlessOneSeasonGame()
    {
        int MissingPartnerNine(GameDuration duration)
        {
            var missing = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var setup = new GameSetup { Duration = duration };
                setup.Managers.Add(new ManagerSetup { Name = "T", Head = 0, ClubIndex = 2 });
                var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
                if (game.Finances.Ads(game.ActiveManager).OfferFrom(AdSlotKind.Bande, 9) is null)
                    missing++;
            }
            return missing;
        }
        Assert.Equal(0, MissingPartnerNine(GameDuration.EineSaison));
        Assert.True(MissingPartnerNine(GameDuration.Unbegrenzt) >= 10);
    }

    /// <summary>Erneuerung am Monatsletzten und am Tag ⌊Monatslänge/2⌋ (0x3EE6B): Januar 15. und 31., nicht 1.</summary>
    [Fact]
    public void OfferDays_LastDayAndMidMonth()
    {
        Assert.True(SponsorRules.IsOfferDay(new DateOnly(1990, 1, 15)));
        Assert.True(SponsorRules.IsOfferDay(new DateOnly(1990, 1, 31)));
        Assert.False(SponsorRules.IsOfferDay(new DateOnly(1990, 1, 1)));
        Assert.True(SponsorRules.IsOfferDay(new DateOnly(1990, 2, 14)));
        Assert.True(SponsorRules.IsOfferDay(new DateOnly(1990, 2, 28)));
    }

    /// <summary>
    /// Der Angebotsbetrag nutzt die gespeicherte Bewertung (Feld 0x97CE), sie wird nicht neu berechnet.
    /// Bewertung 1 statt 0 – bei 0 ist der Betrag 0, und ein Angebot mit Betrag 0
    /// gilt wie im Original als keins ([ORIGINAL] 0x3FB47 Datei 0x3FC73, Werbebildschirm Datei 0x2B96A; WerbeangebotBetragNullTests).
    /// </summary>
    [Fact]
    public void Offers_UseStoredRating()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        Assert.NotEqual(1, SponsorRating.Compute(game, me)); // Vorbedingung: gespeicherter Wert ≠ berechneter
        game.Finance(me).SponsorRating = 1;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        var offer = game.Finances.Ads(me).OfferFrom(AdSlotKind.Bande, 0)!;
        Assert.Equal(1, offer.Rating);
        Assert.InRange(offer.MonthlyAmount, 1, FinanceRules.ToMarks(SponsorRules.OfferAmountThirds(1, AdSlotKind.Bande, 0, 22, new MaxRandom())));

        game.Finance(me).SponsorRating = 0;
        game.Finances.RefreshSponsorOffers(me, noDice: true);
        Assert.Null(game.Finances.Ads(me).OfferFrom(AdSlotKind.Bande, 0));
    }

    /// <summary>
    /// Laufzeit −1 am 1. (0x3EF52), Buchung am Monatsletzten. Ein 12-Monats-Vertrag ohne Option zahlt zwölfmal und
    /// endet still; ein Vertrag mit Option zahlt nach Ablauf weiter und meldet nur „bittet Sie an den Verhandlungstisch“.
    /// </summary>
    [Fact]
    public void Contracts_DecrementOnFirst_BookOnLastDay_OptionKeepsPaying()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = game.Finances.Ads(me);
        ads.Offers[AdSlotKind.Trikot] = new() { [3] = new SponsorOffer(AdSlotKind.Trikot, 3, 2, 1, 9_000) };
        ads.Offers[AdSlotKind.Fernsehen] = new() { [1] = new SponsorOffer(AdSlotKind.Fernsehen, 1, 2, 1, 6_000, OptionMonths: 12) };
        var shirt = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Trikot), 3)!;
        var tv = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Fernsehen), 1)!;
        game.Finance(me).WritableInbox.Clear();

        var start = game.Finances.FinanceDay;
        // In Drittel-DM verglichen: Buchsumme und Grundeinnahme runden getrennt auf volle DM ab.
        var sponsors = game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren);
        game.AdvanceFinanceTo(DayOf(9, 29));
        Assert.Equal(sponsors, game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren));
        game.AdvanceFinanceTo(DayOf(9, 30));
        var september = game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren) - sponsors - game.Finances.MonthlyBaseIncomeThirds(me);
        Assert.Equal(15_000 * FinanceRules.ThirdsPerMark, september);
        game.AdvanceFinanceTo(DayOf(10, 1));
        Assert.Equal((1, 1), (shirt.MonthsLeft, tv.MonthsLeft));
        game.AdvanceFinanceTo(DayOf(11, 1));
        Assert.DoesNotContain(shirt, ads.Contracts);
        Assert.Contains(tv, ads.Contracts);
        Assert.Equal(0, tv.MonthsLeft);
        Assert.True(game.Finances.AwaitsRenewal(tv));
        var message = Assert.Single(game.Finances.Inbox(me));
        Assert.Equal(MessageKind.Info, message.Kind);
        Assert.Equal(["Ein Werbepartner mit Verlängerungsoption", "bittet Sie an den Verhandlungstisch."], message.Lines);

        var beforeNovember = game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren);
        game.AdvanceFinanceTo(DayOf(11, 30));
        Assert.Equal(6_000 * FinanceRules.ThirdsPerMark + game.Finances.MonthlyBaseIncomeThirds(me),
            game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren) - beforeNovember);
        Assert.True(start < DayOf(9, 29));
        Assert.Equal(DayOf(1, 31) + 1, DayOf(2, 1));
    }

    /// <summary>
    /// Verhandlung erst beim Klick im Werbebildschirm, Frage nur bei rnd(90, 120) · Bewertung_alt / 100 &lt;
    /// Bewertung_neu (0x2B773). Bewertung bei Abschluss 50, jetzt 40: höchstens 45 &lt; 40 nie → immer Absage.
    /// </summary>
    [Fact]
    public void Renewal_OnlyIfRatingRoseEnough()
    {
        Assert.False(SponsorRules.RenewalOffered(50, 40, new MinRandom()));
        Assert.False(SponsorRules.RenewalOffered(50, 40, new MaxRandom()));
        Assert.True(SponsorRules.RenewalOffered(50, 46, new MinRandom()));
        Assert.False(SponsorRules.RenewalOffered(50, 60, new MaxRandom()));
        Assert.True(SponsorRules.RenewalOffered(50, 61, new MaxRandom()));
    }

    /// <summary>Absage löscht den Vertrag; Zusage verlängert um die Option, die danach entfällt.</summary>
    [Fact]
    public void Renewal_AnswerExtendsOrDeletes()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = game.Finances.Ads(me);
        var contract = new SponsorContract { Kind = AdSlotKind.Fernsehen, Sponsor = 2, Boards = [], MonthlyAmount = 7_000, OptionMonths = 24, SignedRating = 0 };
        ads.WritableContracts.Add(contract);
        Assert.True(game.Finances.AwaitsRenewal(contract));
        var outcome = game.Finances.OpenRenewal(me, contract);
        Assert.Equal(RenewalOutcome.Question, outcome);
        Assert.True(game.Finances.AnswerRenewal(me, contract, yes: true));
        Assert.Equal((24, 0), (contract.MonthsLeft, contract.OptionMonths));
        Assert.False(game.Finances.AwaitsRenewal(contract));

        var second = new SponsorContract { Kind = AdSlotKind.Trikot, Sponsor = 1, Boards = [], MonthlyAmount = 7_000, OptionMonths = 12, SignedRating = 100 };
        ads.WritableContracts.Add(second);
        Assert.Equal(RenewalOutcome.Declined, game.Finances.OpenRenewal(me, second));
        Assert.DoesNotContain(second, ads.Contracts);
    }

    /// <summary>
    /// Zusage bei einem kündbaren Vertrag: [ORIGINAL] 0x2B88C löscht das ganze Feld +6, also auch „Kündbar.“ (Bit 0x80). Die verlängerte Fläche
    /// ist nicht mehr frei. Die Restlaufzeit ist die Option ohne das Bit (im Original 140 statt 12 Monate, 0x2B825).
    /// </summary>
    [Theory]
    [InlineData(AdSlotKind.Fernsehen)]
    [InlineData(AdSlotKind.Bande)]
    public void Renewal_Yes_ClearsCancellable(AdSlotKind kind)
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = game.Finances.Ads(me);
        var slot = new AdSlot(kind);
        var contract = new SponsorContract
        {
            Kind = kind, Sponsor = 2, Boards = kind == AdSlotKind.Bande ? [0] : [], MonthlyAmount = 7_000, OptionMonths = 12, Cancellable = true,
        };
        ads.WritableContracts.Add(contract);
        Assert.True(ads.IsFree(slot));
        Assert.Equal(RenewalOutcome.Question, game.Finances.OpenRenewal(me, contract));
        Assert.True(game.Finances.AnswerRenewal(me, contract, yes: true));
        Assert.Equal((12, 0, false), (contract.MonthsLeft, contract.OptionMonths, contract.Cancellable));
        Assert.False(ads.IsFree(slot));
    }

    // ---- Spielstand ------------------------------------------------------------------------------

    // ---- Mehrsaisonprobe -------------------------------------------------------------------------

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiv und aktiv): Der aktive Manager baut HALLE und MEGAFROST, nimmt nach jedem
    /// Schritt jedes mögliche Angebot an und verhandelt jeden abgelaufenen Vertrag mit Option (Ja). Geprüft wird: Bewertung
    /// stets 0–100; „Sponsoren“ bucht nur am Monatsletzten und genau die vorgemerkten Einnahmen; Verträge nur auf nutzbaren
    /// Flächen, Restlaufzeit ≥ 0, auf Verhandlung wartend nur mit Option.
    /// Ob in einem Lauf ein Vertrag mit Option ausläuft, hängt vom Zufall ab; die Verhandlung prüft
    /// <see cref="ActiveManager_NegotiatesOptions_AcrossSeeds"/> über mehrere Seeds, diese Probe je Seed die Regeln.
    /// </summary>
    [Theory]
    // Passiv Saat 1 statt 3: Angebote hängen an der offenen Meldung (Datei 0x0784E, 0x076AA), anderer Zufallsverlauf; bei 3 fehlt eine Saison mit
    // fünf vergleichbaren Monatsabschlüssen (Vorbedingung), unter 1–20 erfüllen sie 1, 4, 6 und 17 passiv und aktiv.
    // Passiv Saat 10 statt 1: Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); unter 1–24 erfüllen
    // 10, 13 und 24 die Vorbedingung.
    // Passiv Saat 1 statt 10: Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf;
    // unter 1–10 erfüllt nur 1 die Vorbedingung.
    [InlineData(false, 1)]
    [InlineData(true, 3)]
    [InlineData(true, 16)]
    public void FourSeasonChanges_SponsoringStaysConsistent(bool active, int seed) => RunSponsoringProbe(active, seed);

    /// <summary>
    /// Der aktive Manager verhandelt über mehrere Seeds mindestens eine Option. Robust gegen geänderten
    /// Zufallsverbrauch: Es genügt ein Seed aus sechs (u. a. 16, 18, 20 verhandeln).
    /// </summary>
    [Fact]
    public void ActiveManager_NegotiatesOptions_AcrossSeeds()
    {
        var negotiated = Enumerable.Range(15, 6).Sum(seed => RunSponsoringProbe(true, seed));
        Assert.True(negotiated > 0, "in keinem der Seeds 15–20 eine Verhandlung über eine Option");
    }

    private static int RunSponsoringProbe(bool active, int seed)
    {
        var game = TestGames.Create(seed);
        var me = game.ActiveManager;
        if (active)
        {
            game.Finance(me).Stadium.SetLevel(StadiumFeature.Ueberdachung, 2);
            game.Finance(me).Stadium.SetLevel(StadiumFeature.Kuehlanlage, 2);
        }
        var lastDay = game.Finances.FinanceDay;
        var lastSeason = game.Season;
        var lastSponsors = game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren);
        var bookings = 0;
        var compared = new Dictionary<int, int>(); // je Saison verglichene Monatsabschlüsse
        var signed = 0;
        var negotiated = 0;
        var damaged = false;

        RngTwinProbeTests.Run(game, active, g =>
        {
            var finance = g.Finance(me);
            Assert.InRange(finance.SponsorRating, 0, 100);
            var sponsors = finance.Book.CurrentThirds(FinanceCategory.Sponsoren);
            if (g.Season == lastSeason && sponsors != lastSponsors)
            {
                var monthEnds = Enumerable.Range(lastDay + 1, Math.Max(0, g.Finances.FinanceDay - lastDay))
                    .Select(SeasonCalendar.LayoutDate).Count(d => d.Day == DateTime.DaysInMonth(d.Year, d.Month));
                Assert.True(monthEnds > 0, $"Sponsoren gebucht ohne Monatsletzten (Tage {lastDay + 1}–{g.Finances.FinanceDay}).");
                bookings++;
                // Vorgemerkte Einnahmen (0x3E657 unmittelbar vor dem Monatsabschluss, ohne Forderungen an Mitmanager) = Buchung in Drittel-DM
                if (monthEnds == 1)
                {
                    Assert.Equal((g.Season, g.Finances.FinanceDay, finance.LastIncomeThirds),
                        (g.Season, g.Finances.FinanceDay, sponsors - lastSponsors));
                    compared[g.Season] = compared.GetValueOrDefault(g.Season) + 1;
                }
            }
            (lastDay, lastSeason, lastSponsors) = (g.Finances.FinanceDay, g.Season, sponsors);

            // Die Stadionschäden 0x3CFA0 (Datei 0x3D330) können HALLE bzw.
            // MEGAFROST um eine Stufe senken; ein Vertrag auf der Eisfläche läuft dann weiter (Annahme prüft die Fläche, die Laufzeit
            // nicht). Die Fläche wird deshalb nur geprüft, solange beide Stufen nie gesunken sind.
            damaged |= active && (finance.Stadium.Level(StadiumFeature.Ueberdachung) < 2 || finance.Stadium.Level(StadiumFeature.Kuehlanlage) < 2);
            foreach (var contract in finance.Sponsoring.Contracts)
            {
                Assert.True(contract.MonthsLeft >= 0);
                Assert.True(contract.MonthsLeft > 0 || contract.OptionMonths > 0, "abgelaufener Vertrag ohne Option");
                Assert.True(damaged || g.Finances.IsAdSlotAvailable(me, new AdSlot(contract.Kind, contract.Boards.FirstOrDefault())));
            }
            if (!active)
                return;
            foreach (var contract in finance.Sponsoring.Contracts.Where(g.Finances.AwaitsRenewal).ToList())
            {
                negotiated++;
                if (g.Finances.OpenRenewal(me, contract) == RenewalOutcome.Question)
                    Assert.True(g.Finances.AnswerRenewal(me, contract, yes: true));
                Assert.False(g.Finances.AwaitsRenewal(contract));
            }
            foreach (var kind in Enum.GetValues<AdSlotKind>())
                foreach (var offer in finance.Sponsoring.Offers.GetValueOrDefault(kind)?.Values.ToList() ?? [])
                {
                    var slot = kind == AdSlotKind.Bande ? new AdSlot(kind, finance.Sponsoring.FreeBoards().FirstOrDefault(-1)) : new AdSlot(kind);
                    if (slot.Index >= 0 && g.Finances.AcceptOffer(me, slot, offer.Sponsor) is not null)
                        signed++;
                }
        });

        Assert.True(bookings > 4, $"nur {bookings} Schritte mit Monatsbuchung");
        Assert.True(compared.Count == 4 && compared.Values.All(n => n >= 5), "verglichen: " + string.Join(", ", compared));
        if (active)
        {
            Assert.True(signed > 10, $"nur {signed} Verträge");
            Assert.Contains(game.Finances.Ads(me).Contracts, c => c.Kind is AdSlotKind.Eisflaeche or AdSlotKind.Eisflaeche2);
        }
        else
            Assert.Empty(game.Finances.Ads(me).Contracts);
        return negotiated;
    }
}
