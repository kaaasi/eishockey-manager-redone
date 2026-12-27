using System.Reflection;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// F06 (A888, Banden je Feld) und F08 (A512 Baufirmen, A526 Sommerpause je Manager,
/// A509 Bau ohne Ziel). Belege: docs/archiv/analyse/re-abweichungen.md Abschnitte F06 und F08. Gegen den alten Stand rot.
/// </summary>
public class BoardContractConstructionTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    private static GameState TwoManagers(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 0, StartLeague = League.Bundesliga });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 1, StartLeague = League.Bundesliga });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void Call(object owner, string method, params object[] args) =>
        (owner.GetType().GetMethod(method, Private, args.Select(a => a.GetType()).ToArray())
            ?? throw new InvalidOperationException($"{method} fehlt")).Invoke(owner, args);

    private static Sponsoring Boards(GameState game, Manager me, params SponsorContract[] contracts)
    {
        var ads = game.Finances.Ads(me);
        ads.WritableContracts.Clear();
        ads.WritableContracts.AddRange(contracts);
        ads.Offers[AdSlotKind.Bande] = new() { [6] = new SponsorOffer(AdSlotKind.Bande, 6, 12, 1, 900) };
        return ads;
    }

    private static bool Offended(Stadium stadium, int p) => p switch
    {
        Stadium.SeatsProject => stadium.IsOffended(StadiumProject.Sitzplaetze, default),
        Stadium.StandingProject => stadium.IsOffended(StadiumProject.Stehplaetze, default),
        _ => stadium.IsOffended(StadiumProject.Feature, (StadiumFeature)p),
    };

    private static SponsorContract Board(int sponsor, long amount, bool cancellable, params int[] boards) =>
        new() { Kind = AdSlotKind.Bande, Sponsor = sponsor, Boards = boards, MonthlyAmount = amount, MonthsLeft = 12, Cancellable = cancellable };

    // ---- F06 / A888 ------------------------------------------------------------------------------

    /// <summary>[ORIGINAL] 0x3E657 (Datei 0x3E70C–0x3E734): Bandenvertrag über zwei Felder zu je 300 bringt 600 (vorher 300).</summary>
    [Fact]
    public void BoardContract_PaysPerField()
    {
        var game = TestGames.Create(3);
        var ads = Boards(game, game.ActiveManager, Board(1, 300, false, 0, 1));
        Assert.Equal(600, ads.MonthlyIncome);
        ads.WritableContracts.Add(new SponsorContract { Kind = AdSlotKind.Trikot, Sponsor = 2, Boards = [], MonthlyAmount = 1_000 });
        Assert.Equal(1_600, ads.MonthlyIncome);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x2BAD9/0x2BADE–0x2BB6D: Felder 0/1 kündbar (Nr 1), 2 fest, 3 … 6 frei; Klick auf Feld 3, Angebot über eine
    /// Bande → Feld 0 neu, Feld 1 alt mit seinem Betrag, Feld 3 frei; Einnahme 900 + 300 + 500. Nach dem Sortieren (0x2BB84–0x2BC91) stehen
    /// die drei Verträge nach Betrag auf den Feldern 4 (300), 5 (500) und 6 (900).
    /// </summary>
    [Fact]
    public void BoardOffer_TakesFirstFreeOrCancellableFieldFromZero()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = Boards(game, me, Board(1, 300, true, 0, 1), Board(2, 500, false, 2));
        var contract = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 3), 6);
        Assert.NotNull(contract);
        Assert.Equal([6], contract.Boards);
        Assert.Equal(6, ads.ContractAt(new AdSlot(AdSlotKind.Bande, 6))!.Sponsor);
        Assert.Equal(2, ads.ContractAt(new AdSlot(AdSlotKind.Bande, 5))!.Sponsor);
        var rest = ads.ContractAt(new AdSlot(AdSlotKind.Bande, 4))!;
        Assert.Equal([4], rest.Boards);
        Assert.Equal((1, 300L, true), (rest.Sponsor, rest.MonthlyAmount, rest.Cancellable));
        Assert.Null(ads.ContractAt(new AdSlot(AdSlotKind.Bande, 3)));
        Assert.Equal(1_700, ads.MonthlyIncome);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x2BA9D–0x2BAD1, Knopf 0x2BF86–0x2BFD2: Das Original prüft nicht, ob das angeklickte Feld frei ist, nur die
    /// Zahl freier oder kündbarer Felder. Klick auf das fest belegte Feld 0 → angenommen, nach dem Sortieren (0x2BB84–0x2BC91) auf Feld 6.
    /// </summary>
    [Fact]
    public void BoardOffer_ClickOnFixedField_AcceptedIntoFirstFree()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = Boards(game, me, Board(1, 300, false, 0, 1));
        var contract = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 0), 6);
        Assert.NotNull(contract);
        Assert.Equal([6], contract.Boards);
        Assert.Equal([4, 5], ads.ContractAt(new AdSlot(AdSlotKind.Bande, 4))!.Boards);
    }

    /// <summary>Knopf 0x2BF86: Banden des Angebots &gt; freie oder kündbare Felder → keine Annahme.</summary>
    [Fact]
    public void BoardOffer_TooFewFreeFields_Rejected()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var ads = Boards(game, me, Board(1, 300, false, 0, 1, 2, 3, 4, 5));
        ads.Offers[AdSlotKind.Bande] = new() { [6] = new SponsorOffer(AdSlotKind.Bande, 6, 12, 2, 900) };
        Assert.Null(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 6), 6));
    }

    // ---- F08 / A512, A526, A509 ------------------------------------------------------------------

    /// <summary>[ORIGINAL] Datei 0x3ED19–0x3ED48: random(0, 10) für alle 11 Projekte, auch ohne gesetzten Merker (vorher 0 Würfe).</summary>
    [Fact]
    public void ForgiveBuilders_DrawsElevenTimesWithoutFlags()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var replica = OriginalRandom.FromState(game.OriginalRandom.Capture());
        game.Finances.ForgiveBuilders(me);
        for (var p = 0; p < Stadium.ProjectCount; p++)
            SquadSetup.Between(replica, 0, 10);
        Assert.Equal(replica.Next(), game.OriginalRandom.Next());
    }

    /// <summary>
    /// [ORIGINAL] Sommerschleife Datei 0x564D2–0x56593 (f08_sommerpause.py): je Tag und je Manager verschränkt – Baufirmen, Werbeangebote
    /// und Talentsuche von Manager 0, dann dieselben von Manager 1, danach die Börse (einmal je Tag). Orakel am 15. Mai (Angebotstag)
    /// aus den Einzelteilen in dieser Folge; vorher erst die Baufirmen aller, dann die Angebote aller.
    /// </summary>
    [Fact]
    public void SummerDay_InterleavesPerManager()
    {
        var counter = GameState.SummerBreakCounters().First(c => SeasonCalendar.LayoutDate(c - 1) is { Month: 5, Day: 15 });
        var date = SeasonCalendar.LayoutDate(counter - 1);
        Assert.NotEqual(0, counter % 7); // kein Bautag
        var game = TwoManagers(5);
        var oracle = TwoManagers(5);
        foreach (var g in new[] { game, oracle })
            foreach (var m in g.Managers)
                for (var p = 0; p < Stadium.ProjectCount; p++)
                    g.Finance(m).Stadium.SetOffended(p, true);

        Call(game, "RunSummerDay", counter);

        foreach (var m in oracle.Managers)
        {
            oracle.Finances.ForgiveBuilders(m);
            if (m == oracle.Managers[^1])
                oracle.Finances.AdvanceStocks(); // [ORIGINAL] Börsentag 0x3ED4A nach den Baufirmen, im Remake im letzten Tagesabschluss
            oracle.Finances.RefreshSponsorOffers(m, noDice: false);
            Call(oracle.Finances, "RollTalentSearchPrice", m);
        }

        Assert.True(SponsorRules.IsOfferDay(date));
        for (var i = 0; i < 2; i++)
        {
            for (var p = 0; p < Stadium.ProjectCount; p++)
                Assert.Equal(Offended(oracle.Finance(oracle.Managers[i]).Stadium, p), Offended(game.Finance(game.Managers[i]).Stadium, p));
            Assert.Equal(
                oracle.Finances.Ads(oracle.Managers[i]).Offers[AdSlotKind.Bande].Values.Select(o => o.MonthlyAmount),
                game.Finances.Ads(game.Managers[i]).Offers[AdSlotKind.Bande].Values.Select(o => o.MonthlyAmount));
        }
        Assert.Equal(oracle.OriginalRandom.Next(), game.OriginalRandom.Next());
    }

    /// <summary>
    /// [ORIGINAL] A509, Datei 0x3D316 (Meldung 0x4B2BA aus Datei 0x3D447; f08_stadionbau.py): Restwoche 0 ohne Ziel setzt Stufe = 0
    /// bzw. Plätze = 0 und meldet (vorher blieb die Stufe).
    /// </summary>
    [Fact]
    public void Construction_WithoutTarget_SetsLevelToZero()
    {
        var game = TestGames.Create(3);
        var stadium = game.Finance(game.ActiveManager).Stadium;
        stadium.Begin(StadiumProject.Feature, (StadiumFeature)4, 5, 1);
        stadium.AdvanceWeek();
        Assert.Equal(5, stadium.Level((StadiumFeature)4));
        stadium.ImportConstruction(4, 0, 1);
        stadium.ImportConstruction(Stadium.SeatsProject, 0, 1);
        var done = stadium.AdvanceWeek();
        Assert.Equal(0, stadium.Level((StadiumFeature)4));
        Assert.Equal(0, stadium.Seats);
        Assert.Equal(2, done.Count);
    }

    // ---- Mehrsaisonprobe (Geld) --------------------------------------------------------------------

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiv/aktiv, zwei Manager): Der aktive Manager nimmt jedes Bandenangebot an, das passt
    /// (Klick auf Feld 0). Je Schritt belegen die Bandenverträge höchstens sieben verschiedene Felder, die Werbeeinnahme ist die Summe
    /// Betrag · Felder; aktiv entsteht mindestens ein Vertrag über mehrere Felder; zwei gleiche Läufe ergeben denselben Abdruck.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_BoardsPerFieldAndSummerPerManager(bool active)
    {
        (string Print, long Sponsors, int MultiField) Run()
        {
            // Startwert 9: Der Tagesabschluss je Manager, verschränkte Liga- und Pokaltermine (0x37A62) und Stadionschäden je
            // Manager (0x3CFA0, Datei 0x3D330) ergeben zusammen einen anderen Zufallsverlauf als jede Änderung allein; bei 8
            // schließt der aktive Manager keinen Bandenvertrag über mehrere Felder (Vorbedingung, Zusicherung unten), bei 9
            // dagegen passiv und aktiv. Die Probe hängt an der Saat.
            var game = TwoManagers(9);
            var me = game.Managers[0];
            long sponsors = 0;
            var multiField = 0;
            var print = RngTwinProbeTests.Run(game, active, afterStep: g =>
            {
                var ads = g.Finances.Ads(me);
                if (active && ads.Offers.TryGetValue(AdSlotKind.Bande, out var offers))
                    foreach (var offer in offers.Values.ToArray())
                        if (g.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 0), offer.Sponsor) is { Boards.Count: > 1 })
                            multiField++;
                var boards = ads.Contracts.Where(c => c.Kind == AdSlotKind.Bande).SelectMany(c => c.Boards).ToList();
                Assert.Equal(boards.Count, boards.Distinct().Count());
                Assert.All(boards, b => Assert.InRange(b, 0, Sponsoring.BoardCount - 1));
                Assert.Equal(ads.Contracts.Sum(c => c.MonthlyAmountThirds * Math.Max(1, c.Boards.Count)), ads.MonthlyIncomeThirds);
            }, beforeChange: g => sponsors += g.Finance(me).Book.Current(FinanceCategory.Sponsoren));
            return (print, sponsors, multiField);
        }

        var run = Run();
        Assert.Equal(run, Run());
        if (active)
            Assert.True(run.MultiField > 0, "kein Bandenvertrag über mehrere Felder");
        else
            Assert.Equal(0, run.MultiField);
        Assert.True(run.Sponsors > 0);
    }
}
