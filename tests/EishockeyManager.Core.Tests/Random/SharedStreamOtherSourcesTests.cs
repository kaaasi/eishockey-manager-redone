using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Die übrigen eigenen Zufallsquellen entfallen („alle Stellen“), die Stellen ziehen aus dem
/// gemeinsamen Strom <see cref="GameState.OriginalRandom"/> an der Stelle des Originals. Jede Probe rechnet die Würfe mit einer Kopie des
/// Stroms nach (Fundstellen in em.exe). Vorher rot: gezogen wurde aus <c>CupRandom</c> (Saat aus einem Wurf des Stroms nach
/// der Spielvorbereitung, ohne Gegenstück) bzw. <c>ContractRandom</c> und <c>FinanceRandom</c> (Saat aus Saison und Managern).
/// </summary>
public class SharedStreamOtherSourcesTests
{
    private sealed record Steps(Dictionary<NewGame.StartStep, OriginalRandomState> Stream, Dictionary<int, int> StrengthAtEuropeDraw);

    private static (GameState Game, Steps Steps) Create(int seed, Action<GameSetup>? configure, params int[] clubs)
    {
        var setup = new GameSetup();
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.Managers.Add(new ManagerSetup { Name = $"Trainer {i}", Head = i, ClubIndex = club });
        configure?.Invoke(setup);
        var steps = new Steps([], []);
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed, (step, g) =>
        {
            steps.Stream[step] = g.OriginalRandom.Capture();
            if (step == NewGame.StartStep.EuropeanCup)
                foreach (var club in g.Clubs.Where(c => c.Index >= EuropeanCup.FirstOpponent))
                    steps.StrengthAtEuropeDraw[club.Index] = SpectatorRules.Strength(g, club);
        });
        return (game, steps);
    }

    /// <summary>Auslosung 0x341AB(1, 0) nachgerechnet: Datei 0x343C9 (Verein), 0x34401–0x3441C (schwach), 0x3441E–0x344D0 (doppelt), 0x345DD (deutsche Teilnehmer).</summary>
    private static List<int> SimulateEuropeDraw(RandomSource sim, IReadOnlyDictionary<int, int> strength, int clubCount, IReadOnlyList<int> germans)
    {
        var draw = new List<int>();
        for (var slot = 0; slot < EuropeanCup.Teams; slot++)
        {
            while (true)
            {
                var club = sim.Next(EuropeanCup.FirstOpponent, Math.Min(EuropeanCup.LastOpponent, clubCount - 1) + 1);
                if (strength[club] < EuropeanCup.WeakOpponent && sim.Next(0, 4) != 0)
                    continue; // schwacher Gegner: der Wurf fällt vor der Prüfung auf Doppelte
                if (draw.Contains(club))
                    continue;
                draw.Add(club);
                break;
            }
        }
        foreach (var german in germans)
        {
            int slot;
            do slot = sim.Next(0, EuropeanCup.Teams);
            while (draw[slot] < EuropeanCup.FirstOpponent);
            draw[slot] = german;
        }
        return draw;
    }

    /// <summary>Auslosung 0x341AB(0, 0) nachgerechnet: Managerplätze Datei 0x342D7, Vereine Datei 0x343C9 (random(0, DGROUP 0x7CB)).</summary>
    private static List<int> SimulateDebDraw(RandomSource sim, GameState game)
    {
        var slots = new int?[DebCup.Teams];
        var managerClubs = game.Seasons.ActiveManagers.Select(m => m.ClubIndex).Distinct().ToList();
        foreach (var club in managerClubs)
        {
            int slot;
            do slot = sim.Next(0, DebCup.Teams);
            while (slots[slot] is not null);
            slots[slot] = club;
        }
        var pool = Enum.GetValues<League>().SelectMany(game.Seasons.LeagueSlots).ToList(); // Vereinssätze 0–35
        for (var slot = 0; slot < DebCup.Teams; slot++)
        {
            if (slots[slot] is not null)
                continue;
            int club;
            do club = pool[sim.Next(pool.Count)];
            while (slots.Contains(club) || managerClubs.Contains(club));
            slots[slot] = club;
        }
        return slots.Select(s => s!.Value).ToList();
    }

    /// <summary>
    /// Spielstart: Der Europapokal wird in der Spielvorbereitung nach dem Poolaufbau und vor der Managerschleife ausgelost (Datei
    /// 0x298B1 → 0x3139F(0) → 0x30427(2) → 0x341AB(1, 0)) – mit den Teamwerten vor der Wanderung (Datei 0x43A73). Vorher: nach der
    /// Spielvorbereitung aus <c>CupRandom</c>; zwischen Pool und Managerschleife zog nichts.
    /// </summary>
    [Fact]
    public void GameStart_EuropeanCup_DrawnAfterPoolBeforeManagers()
    {
        var (game, steps) = Create(3, null, 2, 14);
        var sim = OriginalRandom.FromState(steps.Stream[NewGame.StartStep.EuropeanCup]);
        var expected = SimulateEuropeDraw(sim, steps.StrengthAtEuropeDraw, game.Clubs.Count, [EuropeanCup.InitialChampion]);

        Assert.Equal(expected, game.Cups.EuropeanCup!.Draw);
        Assert.Equal(sim.Capture(), steps.Stream[NewGame.StartStep.Managers]);
    }

    /// <summary>
    /// Spielstart: Die erste Runde des DEB-Pokals wird zwischen dem Verteilen des Pools (Datei 0x43A83 → 0x057E3) und dem ersten
    /// Listenwechsel (Datei 0x43A9F → 0x494EF) ausgelost (Datei 0x43A8C → 0x341AB(0, 0)). Vorher: vor der Wanderung aus
    /// <c>CupRandom</c>.
    /// </summary>
    [Fact]
    public void GameStart_DebCup_DrawnBetweenPoolDistributionAndFirstListing()
    {
        var (game, steps) = Create(3, null, 2, 14);
        var sim = OriginalRandom.FromState(steps.Stream[NewGame.StartStep.DebCup]);
        var expected = SimulateDebDraw(sim, game);

        Assert.Equal(expected, game.Cups.DebCup!.Draw);
        Assert.Equal(sim.Capture(), steps.Stream[NewGame.StartStep.Listing]);
        Assert.NotEqual(steps.Stream[NewGame.StartStep.Market], steps.Stream[NewGame.StartStep.DebCup]); // 0x057E3 zieht davor
        Assert.NotEqual(steps.Stream[NewGame.StartStep.Listing], steps.Stream[NewGame.StartStep.Turn]); // 0x494EF danach
    }

    /// <summary>
    /// Die Auslosungen des Originals prüfen den Spielmodus nicht (0x3139F, 0x30427, 0x341AB; nur die Anzeige 0x33B83 bei Datei
    /// 0x33BAB): Ohne WM und ohne DEB-Pokal zieht der Spielstart dieselben Würfe, die übrige Folge bleibt gleich.
    /// </summary>
    [Fact]
    public void GameStart_DisabledCups_DrawTheSameRolls()
    {
        var (on, a) = Create(3, null, 2, 14);
        var (off, b) = Create(3, s =>
        {
            s.EuropeAndWorldCup = false;
            s.DebCup = false;
        }, 2, 14);

        Assert.NotNull(off.Cups.EuropeanCup);
        Assert.Null(off.Cups.WorldCup);
        Assert.Null(off.Cups.DebCup);
        Assert.NotEqual(b.Stream[NewGame.StartStep.EuropeanCup], b.Stream[NewGame.StartStep.Managers]);
        Assert.NotEqual(b.Stream[NewGame.StartStep.DebCup], b.Stream[NewGame.StartStep.Listing]);
        foreach (var step in a.Stream.Keys)
            Assert.Equal(a.Stream[step], b.Stream[step]);
        Assert.Equal(on.OriginalRandom.Capture(), off.OriginalRandom.Capture());
    }

    /// <summary>
    /// Saisonwechsel: Wettbewerbe in der Reihenfolge des Originals – WM (Datei 0x565F6, ohne Würfe), Europapokal (Datei 0x565FF),
    /// DEB-Pokal (Datei 0x56609) – aus dem gemeinsamen Strom. Vorher DEB-Pokal vor Europapokal aus <c>CupRandom</c>.
    /// Angepasst für A825: Die Länder mischt 0x35EDD schon am 29. April (Datei 0x5644E,
    /// <see cref="WorldCup.MixForNextSeason"/>); vorher erwartete dieser Test die 40 Würfe hier ([APPROX] des Remakes).
    /// </summary>
    [Fact]
    public void SeasonStart_Cups_DrawInOriginalOrderFromSharedStream()
    {
        var (game, _) = Create(5, null, 2);
        game.Cups.WorldCup!.MixForNextSeason(new LRandom(1)); // Stand nach dem 29. April (lrandom, eigene Quelle: der rand-Strom bleibt)
        var strength = game.Clubs.Where(c => c.Index >= EuropeanCup.FirstOpponent).ToDictionary(c => c.Index, c => SpectatorRules.Strength(game, c));
        var sim = OriginalRandom.FromState(game.OriginalRandom.Capture());
        var order = game.Cups.WorldCup.NextOrder!.ToList();
        var europe = SimulateEuropeDraw(sim, strength, game.Clubs.Count, EuropeanCup.Entrants(game));
        var deb = SimulateDebDraw(sim, game);

        game.Cups.StartCompetitionSeasons();

        Assert.Equal(order, game.Cups.WorldCup.Order);
        Assert.Equal(europe, game.Cups.EuropeanCup!.Draw);
        Assert.Equal(deb, game.Cups.DebCup!.Draw);
        Assert.Equal(sim.Capture(), game.OriginalRandom.Capture());
    }

    /// <summary>
    /// Pokalspiele ziehen aus dem gemeinsamen Strom (Spielrechnung aus den Original-Strömen): Ein lrandom-Zug mehr vor dem
    /// Pokaltag gibt andere Ergebnisse. Vorher (eigene Quelle <c>CupRandom</c>) blieben sie gleich.
    /// </summary>
    [Theory]
    [InlineData(Competition.DebCup)]
    [InlineData(Competition.EuropeanCup)]
    public void CupMatches_FollowSharedStream(Competition kind)
    {
        static List<(int, int, int, int)> Results(GameState g, Competition kind) =>
            (kind == Competition.DebCup ? g.Cups.DebCup!.Matches : g.Cups.EuropeanCup!.Matches).Select(m => (m.Home, m.Away, m.HomeGoals, m.AwayGoals)).ToList();
        static void ToCupDay(GameState g, Competition kind)
        {
            for (var guard = 0; guard < 400; guard++)
            {
                var days = SeasonCalendar.DaysOf(kind == Competition.DebCup ? DayEvents.DebCup : DayEvents.EuropeanCup);
                if (days.Contains(g.CurrentDay))
                    return;
                g.Continue();
            }
            throw new InvalidOperationException("Kein Pokaltag gefunden.");
        }

        var (a, _) = Create(4, null, 2);
        var (b, _) = Create(4, null, 2);
        ToCupDay(a, kind);
        ToCupDay(b, kind);
        Assert.Equal(a.OriginalRandom.Capture(), b.OriginalRandom.Capture());
        // [ORIGINAL] Die Spielrechnung zieht aus lrandom (0x9F5C, 0xA484, 0x35818; schneller Weg 0x3731F): ein Zug mehr dort.
        _ = b.OriginalRandom.LRandom.Next(0, 1);
        a.Continue();
        b.Continue();

        Assert.NotEmpty(Results(a, kind));
        Assert.NotEqual(Results(a, kind), Results(b, kind));
    }

    // ---- ContractRandom ----------------------------------------------------------------------------------------------

    private static int R(RandomSource random, int a, int b) => TransferRules.Random16(random, a, b);

    /// <summary>
    /// Verhandlung „Mach' ich!“ (Datei 0x4AB66): Annahme 0x49A3B (random(85, 115), random(W − 6, W + 4)) und Sperre random(10, 18)
    /// (Datei 0x4AD3E) ziehen aus dem gemeinsamen Strom; die Quelle der Computerkader bleibt unberührt. Vorher aus
    /// <c>ContractRandom</c>; der Strom blieb stehen.
    /// </summary>
    [Fact]
    public void Negotiation_AcceptanceAndLock_DrawFromSharedStream()
    {
        var (game, _) = Create(3, null, 2);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var p = club.Players.First(x => x.Role == Formats.PlayerRole.Forward);
        p.SetContractYears(2);
        var value = game.Squads.PlayerValueOf(p, club, PlayerValueKind.Salary, OriginalRandom.FromSeed(0), manager.Level);
        var offer = Math.Max(1, value / 30); // weit unter dem Wert: 0x49A3B lehnt nach seinen Würfen ab
        var sim = OriginalRandom.FromState(game.OriginalRandom.Capture());
        var computer = game.Transfers.ComputerSquadRandom.Capture();
        var accepted = ContractRules.Accepts(2, p.MonthlySalary * 3, 3, offer * 3, value, game.Transfers.ContractSeasonRemaining, false, p.Age, sim);

        var result = Contracts.Negotiate(game, manager, p, 3, offer, false, demandFilled: false);

        Assert.False(accepted);
        Assert.Equal(NegotiationResult.NotInterested, result);
        Assert.Equal(R(sim, 10, 18), p.NegotiationLock);
        Assert.Equal(sim.Capture(), game.OriginalRandom.Capture());
        Assert.Equal(computer, game.Transfers.ComputerSquadRandom.Capture());
    }

    /// <summary>
    /// Anklicken eines unaufgeforderten Angebots (Datei 0x46E04–0x46ED2): Wert(Preis) und Faktor random(87, 125) bzw.
    /// random(112, 155) aus dem gemeinsamen Strom. Vorher aus <c>ContractRandom</c>.
    /// </summary>
    [Fact]
    public void UnsolicitedOffer_Amount_DrawsFromSharedStream()
    {
        var (game, _) = Create(3, null, 2);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var p = club.Players.First(x => x.Role == Formats.PlayerRole.Forward);
        var buyer = game.Clubs[20];
        p.SetUnsolicitedOffer(buyer);
        var sim = OriginalRandom.FromState(game.OriginalRandom.Capture());
        var computer = game.Transfers.ComputerSquadRandom.Capture();
        var value = game.Squads.PlayerValueOf(p, club, PlayerValueKind.Price, sim, manager.Level);
        var expected = UnsolicitedOfferRules.AmountThirds(value, false, sim) / 3;

        var offer = game.Transfers.OpenUnsolicitedOffer(manager, p);

        Assert.Equal(expected, offer!.Amount);
        Assert.Equal(sim.Capture(), game.OriginalRandom.Capture());
        Assert.NotEqual(OriginalRandom.FromState(sim.Capture()).Next(), OriginalRandom.FromState(computer).Next()); // Probe: zwei verschiedene Folgen
        Assert.Equal(computer, game.Transfers.ComputerSquadRandom.Capture());
    }

    // ---- FinanceRandom, A464 Rest -------------------------------------------------------------------------------------

    /// <summary>Werbeangebote 0x3FB47 nachgerechnet (Würfe in der Reihenfolge von <see cref="FinanceModule.RefreshSponsorOffers"/>).</summary>
    private static List<(AdSlotKind Kind, int Partner, int Months, int Boards, long Amount, int Option)> SimulateOffers(RandomSource sim, int rating)
    {
        var offers = new List<(AdSlotKind, int, int, int, long, int)>();
        var w = 10 * rating;
        // [ORIGINAL] Arten in der Folge der Angebotstabelle, zehn Plätze je Art, Bandenwurf je Art (Datei 0x3FB47–0x3FDD8).
        foreach (var kind in SponsorRules.OriginalKindOrder)
            for (var p = 0; p < 10; p++)
            {
                if (SquadSetup.Between(sim, 0, 2 * p / 3) != 0 || p >= Sponsor.For(kind).Count)
                    continue;
                if (SquadSetup.Between(sim, 0, 5 - w / 200) != 0 && SquadSetup.Between(sim, 0, 4) <= p)
                    continue;
                var m = SquadSetup.Between(sim, 20, 22);
                var amount = SponsorRules.OfferAmountThirds(rating, kind, p, m, sim);
                var boards = SponsorRules.Boards(m, sim); // [ORIGINAL] bei jeder Art in +4 (Verlauf FILE52 TAG07)
                var (months, option) = SponsorRules.Duration(sim);
                offers.Add((kind, p, months, boards, FinanceRules.ToMarks(amount), option));
            }
        return offers;
    }

    /// <summary>
    /// Spielstart, A464 Rest: Werbebewertung 0x3F833 (Datei 0x2A03B) und Werbeangebote 0x3FB47 (Datei 0x2A061) fallen in der
    /// Managerschleife nach Preis und Gehalt aus dem gemeinsamen Strom; danach folgen die Nationalspieler (Datei 0x2A0B5). Vorher
    /// nach der Spielvorbereitung aus <c>FinanceRandom</c>; der Strom zog zwischen Startwerten und Nationalspielern nichts.
    /// </summary>
    [Fact]
    public void GameStart_SponsorOffers_DrawnInManagerLoopFromSharedStream()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Trainer", Head = 0, ClubIndex = 2 });
        OriginalRandomState? after = null, atNationals = null;
        var rating = -1;
        List<(AdSlotKind, int, int, int, long, int)>? expected = null, actual = null;
        NewGame.Create(TestGames.CreateDatabase(), setup, 3, (step, g) =>
        {
            if (step == NewGame.StartStep.Offers)
            {
                Assert.All(g.Clubs[2].Players, p => Assert.True(p.MonthlySalary > 0)); // nach Preis und Gehalt (Datei 0x29EE4)
                var sim = OriginalRandom.FromState(g.OriginalRandom.Capture());
                rating = SponsorRating.Compute(g, g.Managers[0], sim);
                expected = SimulateOffers(sim, rating);
                after = sim.Capture();
            }
            else if (step == NewGame.StartStep.Nationals)
            {
                atNationals = g.OriginalRandom.Capture();
                actual = g.Finances.Ads(g.Managers[0]).Offers.SelectMany(k => k.Value.Values)
                    .Select(o => (o.Kind, o.Sponsor, o.Months, o.Boards, o.MonthlyAmount, o.OptionMonths)).ToList();
                Assert.Equal(rating, g.Finance(g.Managers[0]).SponsorRating);
            }
        });

        Assert.NotEmpty(expected!);
        Assert.Equal(expected, actual);
        Assert.Equal(after, atNationals);
    }

    /// <summary>
    /// Spielstart: Die 90 Börsentage (0x5784A, Datei 0x43AD5–0x43AE0) laufen nach dem ersten Listenwechsel (Datei 0x43A9F) aus dem
    /// gemeinsamen Strom. Vorher beim ersten Zugriff aus <c>FinanceRandom</c>.
    /// </summary>
    [Fact]
    public void GameStart_StockDays_DrawnAfterFirstListingFromSharedStream()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Trainer", Head = 0, ClubIndex = 2 });
        OriginalRandomState? before = null, atRating = null;
        List<(long Base, int Price)>? actual = null;
        NewGame.Create(TestGames.CreateDatabase(), setup, 3, (step, g) =>
        {
            if (step == NewGame.StartStep.Stocks)
                before = g.OriginalRandom.Capture();
            else if (step == NewGame.StartStep.FirstRating)
            {
                atRating = g.OriginalRandom.Capture();
                actual = g.Finances.Stocks.Stocks.Select(k => ((long)k.Base, (int)k.Price)).ToList();
            }
        });
        var sim = OriginalRandom.FromState(before!.Value);
        var expected = StockMarket.Create(sim);

        Assert.Equal(expected.Stocks.Select(k => ((long)k.Base, (int)k.Price)).ToList(), actual);
        Assert.Equal(sim.Capture(), atRating);
        Assert.NotEqual(before, atRating);
    }

    /// <summary>
    /// Talentsuche starten (Datei 0x06FA5 ff.): Dauer random(MinTicks, MaxTicks), Zuschlag bei random(0, 3) = 0 – aus dem
    /// gemeinsamen Strom. Vorher aus <c>FinanceRandom</c>.
    /// </summary>
    [Fact]
    public void TalentSearch_Start_DrawsFromSharedStream()
    {
        var (game, _) = Create(3, null, 2);
        var manager = game.ActiveManager;
        manager.SetMoney(10_000_000);
        var sim = OriginalRandom.FromState(game.OriginalRandom.Capture());
        var ticks = R(sim, TalentScout.MinTicks, TalentScout.MaxTicks);
        if (R(sim, 0, 3) == 0)
            ticks += TalentScout.ExtraTicks;

        Assert.Equal(TalentSearchStart.Started, game.Finances.StartTalentSearch(manager));

        Assert.Equal(ticks, game.Finance(manager).TalentSearch!.TicksLeft);
        Assert.Equal(sim.Capture(), game.OriginalRandom.Capture());
    }

    /// <summary>
    /// Börsentag im Tagesabschluss (0x5784A): Kurse aus dem gemeinsamen Strom – ein Zwilling, dessen Börse mit einer Kopie des
    /// Stroms rechnet, hat dieselben Kurse und denselben Stromzustand. Vorher aus <c>FinanceRandom</c>.
    /// </summary>
    [Fact]
    public void StockDay_DrawsFromSharedStream()
    {
        var (a, _) = Create(3, null, 2);
        var (b, _) = Create(3, null, 2);
        var sim = OriginalRandom.FromState(b.OriginalRandom.Capture());
        b.Finances.Stocks.Advance(sim);

        a.Finances.AdvanceStocks();

        Assert.Equal(b.Finances.Stocks.Stocks.Select(k => k.Price), a.Finances.Stocks.Stocks.Select(k => k.Price));
        Assert.Equal(sim.Capture(), a.OriginalRandom.Capture());
        Assert.NotEqual(b.OriginalRandom.Capture(), a.OriginalRandom.Capture());
    }

    private static readonly string[] RemovedFields = ["_cupRandom", "_financeRandom"];
}
