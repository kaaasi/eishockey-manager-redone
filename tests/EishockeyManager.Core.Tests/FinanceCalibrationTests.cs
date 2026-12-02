using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

public class FinanceCalibrationTests(ITestOutputHelper output)
{
    [GameDataFact]
    public void OriginalPremiumAmounts_MatchExecutableInstructions()
    {
        var executable = File.ReadAllBytes(Path.Combine(TestGameData.Load().RootDirectory, "em.exe"));
        // Unabhängige Bytes der Konto-Buchungen, nicht aus der Portierungsformel erzeugt.
        Assert.Equal(new byte[] { 0x81, 0x87, 0xea, 0x97, 0x60, 0xe3, 0x83, 0x97, 0xec, 0x97, 0x16 },
            executable[0x55cfc..0x55d07]);
        Assert.Equal(new byte[] { 0x81, 0x87, 0xea, 0x97, 0xa0, 0xbb, 0x83, 0x97, 0xec, 0x97, 0x0d },
            executable[0x2711e..0x27129]);
        Assert.Equal(new byte[] { 0x81, 0x87, 0xea, 0x97, 0xe0, 0x93, 0x83, 0x97, 0xec, 0x97, 0x04 },
            executable[0x271bf..0x271ca]);
        Assert.Equal(0x16e360L / 3, GameState.CupWinnerPremium);
        Assert.Equal(0xdbba0L / 3, GameState.PromotionPremium(League.Oberliga));
        Assert.Equal(0x493e0L / 3, GameState.SinglePremium);
        // Spur statistiken (#135): Torhüter (0x271A9), Topscorer (0x271EF) und Fair-Play (0x2723C) buchen je 0x493E0 Drittel.
        foreach (var at in new[] { 0x271a9, 0x271ef, 0x2723c })
            Assert.Equal(new byte[] { 0x81, 0x87, 0x89, 0xe2, 0xe0, 0x93 }, executable[at..(at + 6)]);
    }

    [Theory]
    // Unabhängige Nachprüfung (Runde 5): keine Tabellen- und keine Meisterprämie (em.exe 0x55CD3 = DEB-Pokalsieger,
    // 0x2723C = Fair-Play-Wertung; Karriere-Video „1. Platz der Zweite Liga, Prämien: keine“).
    [InlineData(League.Bundesliga, 1, false, false, 0)]
    [InlineData(League.Bundesliga, 3, false, true, 0)]
    [InlineData(League.Oberliga, 1, false, false, 0)]
    [InlineData(League.Oberliga, 1, true, false, 300000)]
    [InlineData(League.Oberliga, 2, false, false, 0)]
    [InlineData(League.Oberliga, 2, true, false, 300000)]
    [InlineData(League.ZweiteLiga, 2, true, false, 500000)]
    public void Premium_DependsOnTitlesAndPromotion_NotEstimatedTableAwards(
        League league, int rank, bool promoted, bool champion, long expected)
    {
        var setup = new GameSetup();
        var index = (int)league * 12;
        setup.Managers.Add(new ManagerSetup { Name = "Prämie", ClubIndex = index, StartLeague = NewGame.DatabaseLeague(index) ?? League.Oberliga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        for (var guard = 0; game.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 1000);
            game.Continue();
        }
        var record = game.CurrentRecord!;
        // Kontrollierte sportliche Ergebnisse, anschließend echter Saisonabschluss über Continue().
        var table = record.FinalTables[league].Where(c => c != index).ToList();
        table.Insert(rank - 1, index);
        ((Dictionary<League, IReadOnlyList<int>>)record.FinalTables)[league] = table;
        record.Titles.Clear();
        if (champion) record.Titles[Title.GermanChampion] = index;
        foreach (var list in record.PromotedInto.Values) list.Clear();
        if (promoted) record.PromotedInto[(League)((int)league - 1)].Add(index);
        while (game.Phase == SeasonPhase.ClubSeasonOver) game.Continue();
        // Das DEB-Pokalfinale liegt nach dem Ligaende und setzt seinen Titel erst in der Schleife oben. Seit der
        // Spielberechnung des Originals (Runde 7, R7-02) gewinnt der Oberligaverein 24 mit diesem Seed den Pokal; dessen
        // Prämie (eigener Test) wird hier ausdrücklich herausgerechnet, geprüft bleibt Tabelle/Titel/Aufstieg.
        var cup = record.Titles.GetValueOrDefault(Title.CupWinner, -1) == index ? GameState.CupWinnerPremium : 0;
        // Spur statistiken (#135): Einzelprämien (bester Torhüter, Topscorer, Fair-Play der eigenen Liga) hängen an den
        // Ranglisten des 29. April, nicht an Tabelle oder Titel; sie werden wie der Pokal herausgerechnet (eigene Tests in
        // StatistikenPraemienTests).
        cup += GameState.SinglePremium * record.Managers.Single().Events.Count(e =>
            e is SeasonEvent.BestGoalie or SeasonEvent.TopScorer or SeasonEvent.FairPlay);
        Assert.Equal(expected, record.Managers.Single().Premium - cup);
        Assert.Equal(expected, game.Finance(game.ActiveManager).Book.Current(FinanceCategory.Praemien) - cup);
    }

    private static int HomeGames(GameState game, int club) =>
        game.Results.Count(r => r.Home == club)
        + game.PlayoffResults.Count(r => r.Home == club)
        + game.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club))
        + game.CupMatches.Count(r => r.Home == club);

    /// <summary>
    /// Mehrsaisonprobe (Spur finanzen-2): vier Saisonwechsel, passiv und aktiv, Oberliga und Bundesliga, drei Seeds,
    /// mit Originaldaten. Sollspanne je Kategorie und daraus der Kontokorridor, siehe <see cref="AssertEnvelope"/>.
    /// </summary>
    [GameDataTheory]
    [InlineData(League.Oberliga, false)]
    [InlineData(League.Oberliga, true)]
    [InlineData(League.Bundesliga, false)]
    [InlineData(League.Bundesliga, true)]
    public void FourSeasonChanges_AccountAndLedgerStayWithinOriginalEnvelope(League league, bool active) =>
        AssertEnvelope(() => ClubDatabase.Load(TestGameData.Load()), league, active);

    /// <summary>Dieselbe Probe mit der synthetischen Datenbank, damit auch die CI den Kontokorridor prüft (#76).</summary>
    [Theory]
    [InlineData(League.Oberliga, false)]
    [InlineData(League.Oberliga, true)]
    [InlineData(League.Bundesliga, false)]
    [InlineData(League.Bundesliga, true)]
    public void FourSeasonChanges_Synthetic_AccountAndLedgerStayWithinOriginalEnvelope(League league, bool active) =>
        AssertEnvelope(TestGames.CreateDatabase, league, active);

    /// <summary>Teamwert-Höchstwert: Kondition und Technik je Abwehr und Sturm sind Spielerwerte 0–99 (0x3E657).</summary>
    private const int MaxTeamValueSum = 4 * Player.MaxValue;

    /// <summary>
    /// Grundausgaben in Drittel-DM, unabhängig von der Produktionsformel aus den Konstanten in em.exe 0x3E811 notiert:
    /// 130.000 − 10.000 · (5 − Level) − 20 · T[Liga] (T = 2400/1800/990) + 175.000 · (100 − 25) / 100 · (2 − Liga)
    /// − 60.000 in der 2. Liga (Preisindex DGROUP 0x2BC = 100).
    /// </summary>
    private static long ExpectedBaseExpenseThirds(int level, League league)
    {
        var tier = (int)league;
        long[] t = [2400, 1800, 990];
        return 130_000 - 10_000L * (5 - level) - 20 * t[tier] + 175_000L * 75 / 100 * (2 - tier) - (tier == 1 ? 60_000 : 0);
    }

    /// <summary>Stadionunterhalt in Drittel-DM (0x3E811): Σ Stufe · U + 15 · Sitzplätze + 12 · Stehplätze.</summary>
    private static long ExpectedUpkeepThirds(Stadium stadium)
    {
        long[] u = [24_000, 7_500, 33_000, 3_000, 4_800, 9_000, 15_000, 15_000, 7_500];
        return Enumerable.Range(0, Stadium.FeatureCount).Sum(i => stadium.Level((StadiumFeature)i) * u[i])
               + 15L * stadium.Seats + 12L * stadium.Standing;
    }

    /// <summary>
    /// Alle möglichen Saisonprämien als Summe der Einzelbeträge aus em.exe (Hauptrunden-Erster 100.000, Aufstieg
    /// 300.000/500.000, Meister 500.000, zwei weitere Titel je 100.000; Bytes in
    /// <see cref="OriginalPremiumAmounts_MatchExecutableInstructions"/>).
    /// </summary>
    private static readonly HashSet<long> PossiblePremiums = BuildPossiblePremiums();

    private static HashSet<long> BuildPossiblePremiums()
    {
        long[] parts = [100_000, 500_000, 100_000, 100_000];
        var sums = new HashSet<long>();
        foreach (var promotion in new long[] { 0, 300_000, 500_000 })
            for (var mask = 0; mask < 1 << parts.Length; mask++)
                sums.Add(promotion + Enumerable.Range(0, parts.Length).Where(i => (mask & 1 << i) != 0).Sum(i => parts[i]));
        return sums;
    }

    /// <summary>
    /// Integration Runde 11 (Entscheidung Nutzer 02.11.2026, C): Spielregel, getrennt von der Kontoprobe. Ein rein passiver
    /// Bundesliga-Manager (25 Spieler nach A170, kader-transfer Teil 1; keine Verlängerung, keine Werbung, kein Nachkauf) verliert
    /// Spieler an jedem Saisonende, wird nicht mehr spielfähig und zahlt Strafen („Weniger als neun Spieler“).
    /// </summary>
    /// <remarks>
    /// #678 (Tagestakt 0x07169 im Hauptweg): Saat 3 → 5. #688 (Sommerpause wie im Original, Nutzer 09.11.2026): Die Sommerpause bucht
    /// vier weitere Monatsabschlüsse ohne Spiele (Ende Mai bis August; R688S-01: kein April-Abschluss). #688 (R688S-03): Die
    /// Remake-Regel „Entlassung nach acht Wochen unter −1,5 Mio. DM“ ist entfernt – em.exe kennt keine Entlassung wegen Schulden
    /// (<c>SeasonDismissal.cs</c>). Vorher scheiterte der Manager bei allen Saaten in Saison 2 an dieser Regel; jetzt spielt er vier
    /// Saisons mit tiefen Schulden, steigt am 29. April zwangsweise ab (Konto &lt; −666.667 DM, Datei 0x55F22) und wird nie entlassen;
    /// die Strafen „Weniger als neun Spieler“ (0x5447D) bleiben die einzige Buchung ihrer Kategorie.
    /// </remarks>
    [Theory]
    [InlineData(5)]
    [InlineData(41)]
    public void PassiveBundesligaManager_WithoutCare_NotDismissed_ForcedRelegation(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Ganz passiv", ClubIndex = 4 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        var manager = game.ActiveManager;
        for (var year = 0; year < 4; year++)
        {
            for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                game.Continue();
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
            Assert.False(manager.Dismissed, $"Saison {year + 1}: entlassen");
            game.StartNextSeason();
        }
        Assert.Equal(4, game.History.Count);
        Assert.True(manager.Money < -1_500_000, $"Probe ohne tiefe Schulden: {manager.Money} DM");
        Assert.Contains(game.History, r => r.Managers.Any(m => m.Manager == 0 && m.Events.Contains(SeasonEvent.ForcedRelegation)));
        var penalties = game.Finance(manager).Book.PreviousTotal == 0 ? 0 : game.Finance(manager).Book.Current(FinanceCategory.Strafen);
        Assert.Equal(0, penalties % GameState.ShortHandedPenalty);
    }

    /// <summary>
    /// Sollspanne aus den Formeln des Originals statt technischer Alarmgrenzen, je Saison:
    /// <list type="bullet">
    /// <item>Eintritt je Heimspiel zwischen 50 Zuschauern (Untergrenze der Zuschauerformel, 0x3F7A4) und der Kapazität.</item>
    /// <item>Sponsoren höchstens sieben Monatsabschlüsse (1. Oktober bis 1. April) zu je 5 · Spieler · 396 / 3
    ///   (Grundeinnahmen mit höchstmöglichen Teamwerten) plus der größten beobachteten Summe laufender Werbeverträge.
    ///   Passiv: keine Verträge, und mit Kader mindestens 5 · Spieler · 4 / 3 je Monat.</item>
    /// <item>Prämien = eine Summe der Einzelprämien aus em.exe.</item>
    /// <item>Passiv: Unterhalt und Gehälter genau sieben Monatsabschlüsse (Konstanten aus em.exe bzw. Vertragsgehälter),
    ///   alle übrigen Kategorien 0. Damit liegt der Saisonsaldo in einem geschlossenen Korridor.</item>
    /// <item>Aktiv: alle übrigen Kategorien höchstens 0, also Saisonsaldo höchstens Eintritt + Sponsoren + Prämien (Obergrenzen).</item>
    /// <item>Konto = Startkonto + Summe des Finanzbuchs nach jedem Schritt; keine Entlassung, jede Saison endet regulär (#352).
    ///   #688 (R688S-03): Eine Entlassung wegen Schulden gibt es nicht mehr (im Original nicht vorhanden); der passive
    ///   Bundesliga-Manager ohne Werbung läuft mit Schulden vier Saisons durch (Zwangsabstieg am 29. April wie im Original,
    ///   Konto gesetzt bleibt auf die Oberliga-Regel beschränkt).</item>
    /// </list>
    /// Gegenprobe (#76): hundertfache Grundeinnahmen in <c>MonthlyFinances</c> verletzen die Sponsoren-Obergrenze.
    /// </summary>
    private void AssertEnvelope(Func<ClubDatabase> database, League league, bool active)
    {
        const int MonthEnds = 7;
        FinanceCategory[] bounded =
        [
            FinanceCategory.Eintritt, FinanceCategory.Sponsoren, FinanceCategory.Praemien,
            FinanceCategory.Unterhalt, FinanceCategory.Gehaelter,
        ];
        foreach (var seed in new[] { 3, 17, 41 })
        {
            var setup = new GameSetup();
            setup.Managers.Add(new ManagerSetup { Name = "Finanzprobe", ClubIndex = league == League.Oberliga ? 24 : 4, StartLeague = league == League.Oberliga ? League.Oberliga : League.Bundesliga });
            var game = NewGame.Create(database(), setup, seed);
            var manager = game.ActiveManager;
            Assert.Equal(FinanceRules.StartMoney(manager.Level), manager.Money);
            long cumulative = 0, previousCumulative = 0;
            var summerBook = new long[FinanceBook.CategoryCount];
            long summerTotal = 0;
            // Spur transfer-vertraege-komplett: Ablöse für Spieler, die am Saisonende gehen (0x27DF3), steht im Buch der neuen Saison.
            long compensation = 0;
            long lowest = long.MaxValue, highest = long.MinValue;
            // Teil 5 (transfer-vertraege-komplett): Zinsen für ein negatives Konto am Ende der Vorsaison stehen im Buch der neuen
            // Saison, auch wenn die Ablöse beim Saisonwechsel das Konto wieder ins Plus bringt (Seed 17, Saison 4).
            long previousSeasonEnd = manager.Money;
            // #351 (Leitstelle): Der Zinslauf des letzten Monats der Vorsaison wird erst am Monatsletzten gebucht, also im Buch
            // der neuen Saison (0x3F02C). Deshalb zählen die Tagesstände der letzten 31 Tage der Vorsaison mit (vorher nur der
            // Endstand; Seed 3, Originaldaten, Bundesliga passiv: im April negativ, am Saisonende positiv).
            var recentBalances = new Queue<long>();
            long neutral = 0; // Spur saisonwechsel, Teil 1: Konto gesetzt statt gebucht (siehe unten)
            for (var year = 0; year < 4; year++)
            {
                var club = game.Clubs[manager.ClubIndex];
                var roster = club.Players.Count;
                var moneyAtStart = manager.Money;
                var stadium = game.Finance(manager).Stadium;
                var costLeague = game.Finance(manager).CostLeague;
                // Spur tagesabschluss Teil 2 (R26-E1 = B, R15-E2 = C): Die Stadionschäden 0x3CFA0 (Datei 0x3D330) senken Stufen und
                // Plätze im Lauf der Saison, also auch den Unterhalt. Die Spanne des Unterhalts folgt dem kleinsten und größten
                // Stadion nach jedem Schritt (ohne Schaden und Ausbau wie bisher genau der Unterhalt des Startstadions).
                long upkeepMin = ExpectedUpkeepThirds(stadium), upkeepMax = upkeepMin;
                long FixedPerMonth(long upkeep) => FinanceRules.ToMarks(ExpectedBaseExpenseThirds(manager.Level, costLeague))
                                                   + FinanceRules.ToMarks(upkeep);
                var wagesPerMonth = club.Players.Sum(p => (long)p.MonthlySalary);
                long minTickets = 0, maxTickets = 0;
                var settledHomeGames = 0;
                var maxRoster = roster;
                var minRoster = roster;
                long maxContracts = game.Ads(manager).MonthlyIncome;
                var keptSet = false;
                var shortHandedSeen = false;
                var seasonLowest = Math.Min(Math.Min(manager.Money, previousSeasonEnd), recentBalances.DefaultIfEmpty(0).Min());
                for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
                {
                    Assert.True(guard < 1000, "Saisonende nicht erreicht");
                    if (active)
                    {
                        if (manager.Money > 800000 && game.Finance(manager).Stadium.Level(StadiumFeature.Gastronomie) == 0)
                            game.StartConstruction(manager, StadiumProject.Feature, StadiumFeature.Gastronomie, 1);
                        foreach (var player in club.Players.Where(p => p.ContractYears == 1))
                            Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, player, 4,
                                Contracts.Demand(player), false, demandFilled: true));
                        club.Lineup.AutoFill(club.Players);
                        foreach (var kind in Enum.GetValues<AdSlotKind>())
                        {
                            var ads = game.Ads(manager);
                            var slot = new AdSlot(kind, kind == AdSlotKind.Bande ? ads.FreeBoards().FirstOrDefault(-1) : 0);
                            if (slot.Index < 0 || ads.ContractAt(slot) is not null) continue;
                            var offer = ads.Offers[kind].Values.OrderByDescending(o => o.MonthlyAmount).FirstOrDefault();
                            if (offer is not null) game.AcceptOffer(manager, slot, offer.Sponsor);
                        }
                    }
                    // Spur saison-geld Teil 2 (F06/A888, R15-E2 = C): Monatseinnahme je Vertrag, bei Banden Betrag · Felder ([ORIGINAL] 0x3E657).
                    maxContracts = Math.Max(maxContracts, game.Ads(manager).MonthlyIncome);
                    maxRoster = Math.Max(maxRoster, club.Players.Count);
                    var price = stadium.TicketPrice;
                    var capacity = stadium.Capacity;
                    game.Continue();
                    upkeepMin = Math.Min(upkeepMin, ExpectedUpkeepThirds(stadium));
                    upkeepMax = Math.Max(upkeepMax, ExpectedUpkeepThirds(stadium));
                    shortHandedSeen |= game.IsShortHanded(club);
                    maxRoster = Math.Max(maxRoster, club.Players.Count);
                    minRoster = Math.Min(minRoster, club.Players.Count);
                    var book = game.Finance(manager).Book;
                    // Spur saisonwechsel, Teil 1 (S-K1, Datei 0x562D8): Bleibt der Verein als Letzter oder Vorletzter in der Oberliga,
                    // setzt em.exe das Konto am 29. April auf 400.000 DM, ohne Buchung; danach kommen nur noch die Prämien. Die
                    // neutrale Differenz zählt getrennt vom Finanzbuch (passive Oberligaprobe: Verein 24 endet unten).
                    if (game.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver && game.History.Count > year
                        && GameState.KeptInOberliga(game.History[^1], manager.ClubIndex) && !keptSet)
                    {
                        Assert.Equal(GameState.OberligaKeptMoney + book.Current(FinanceCategory.Praemien), manager.Money);
                        neutral += manager.Money - (FinanceRules.StartMoney(manager.Level) + cumulative + neutral + book.CurrentTotal);
                        keptSet = true;
                    }
                    Assert.Equal(FinanceRules.StartMoney(manager.Level) + cumulative + neutral + book.CurrentTotal, manager.Money);
                    var homeGames = HomeGames(game, manager.ClubIndex);
                    minTickets += (homeGames - settledHomeGames) * 50L * price;
                    maxTickets += (homeGames - settledHomeGames) * (long)capacity * price;
                    settledHomeGames = homeGames;
                    lowest = Math.Min(lowest, manager.Money);
                    seasonLowest = Math.Min(seasonLowest, manager.Money);
                    recentBalances.Enqueue(manager.Money);
                    if (recentBalances.Count > 31)
                        recentBalances.Dequeue();
                    highest = Math.Max(highest, manager.Money);
                }
                // #352 (R9S-04, Spur geld Teil 7): kein Ausweg bei Entlassung – jede Saison muss regulär enden. Integration Runde 11
                // (Entscheidung Nutzer 02.11.2026, C): Seit A170 (kader-transfer Teil 1, 25 Spieler in der Bundesliga) ginge ein rein
                // passiver Manager ohne Verlängerungen in Saison 3–4 an „Weniger als neun Spieler“ unter; deshalb hält die Probe den
                // passiven Kader spielfähig (unten, nach dem Saisonwechsel). #688 (R688S-03): Die frühere Ausnahme „Entlassung nach der
                // Schuldenregel“ (Seeds der passiven Bundesliga, Review #468 WS-02, D4 = A) entfällt mit der Regel – em.exe kennt keine
                // Entlassung wegen Schulden; der passive Bundesliga-Manager läuft jetzt mit Schulden durch und steigt am 29. April
                // zwangsweise ab (Zwangsabstieg, Kostenstufe und Kader der Folgesaison ändern sich, die Spannen folgen ihnen je Saison).
                Assert.True(game.Phase == SeasonPhase.SeasonOver,
                    $"Saison {year + 1}: {game.Phase}, entlassen={manager.Dismissed}, Strafen={game.Finance(manager).Book.Current(FinanceCategory.Strafen)}, Kader={club.Players.Count}");
                previousSeasonEnd = manager.Money;
                var finance = game.Finance(manager).Book;
                output.WriteLine($"seed={seed}; club={club.Name}; start={league}; active={active}; year={year + 1}; league={club.League}; roster={roster}; begin={moneyAtStart}; end={manager.Money}; homeGames={settledHomeGames}; "
                    + string.Join("; ", Enum.GetValues<FinanceCategory>().Select(c => $"{c}={finance.Current(c)}")));

                // #688 (Sommerpause wie im Original, Nutzer 09.11.2026): Das Buch der Saison beginnt mit den Buchungen der Sommerpause
                // (vier Monatsabschlüsse Ende Mai bis August, Zinsen, Werbung; Datei 0x564D2–0x56593; R688S-01: kein April-Abschluss)
                // und der Ablöse; die Spannen unten gelten für die sieben Monatsabschlüsse der Spielzeit (30. September bis 31. März),
                // also ohne diesen Anfangsstand (geprüft nach StartNextSeason).
                long InSeason(FinanceCategory category) => finance.Current(category) - summerBook[(int)category];
                // Sollspanne je Kategorie aus den Originalformeln:
                var tickets = InSeason(FinanceCategory.Eintritt);
                Assert.InRange(tickets, minTickets, maxTickets);
                var maxSponsors = MonthEnds * (FinanceRules.ToMarks(5L * maxRoster * MaxTeamValueSum) + maxContracts);
                var sponsors = InSeason(FinanceCategory.Sponsoren);
                Assert.True(sponsors <= maxSponsors, $"Sponsoren {sponsors} über der Obergrenze {maxSponsors} (Saison {year + 1})");
                var premiums = InSeason(FinanceCategory.Praemien);
                Assert.Contains(premiums, PossiblePremiums);

                var total = finance.CurrentTotal - summerTotal;
                if (!active)
                {
                    Assert.Equal(0, maxContracts);
                    var minSponsors = MonthEnds * FinanceRules.ToMarks(5L * minRoster * 4);
                    Assert.True(sponsors >= minSponsors, $"Sponsoren {sponsors} unter {minSponsors}");
                    Assert.InRange(InSeason(FinanceCategory.Unterhalt), -MonthEnds * FixedPerMonth(upkeepMax), -MonthEnds * FixedPerMonth(upkeepMin));
                    Assert.Equal(-MonthEnds * wagesPerMonth, InSeason(FinanceCategory.Gehaelter));
                    // Spur heimspiel-statistik (#136): Mit gehaltenem Kader rutscht der passive Oberligist ab Saison 3 ins Minus;
                    // dann fallen Überziehungszinsen an (0x3ED4F: 10 % des negativen Kontos je Monat, höchstens zwölf Monate).
                    var interest = InSeason(FinanceCategory.Zinsen);
                    Assert.InRange(interest, seasonLowest < 0 ? 12 * (seasonLowest / 10 - 1) : 0, 0);
                    foreach (var category in Enum.GetValues<FinanceCategory>().Except(bounded).Except([FinanceCategory.Zinsen]))
                        Assert.True(InSeason(category) == 0,
                            $"{category} = {InSeason(category)} beim passiven Manager");
                    // Kontokorridor der Saison aus den Spannen oben.
                    Assert.InRange(total - interest, minTickets + minSponsors - MonthEnds * (FixedPerMonth(upkeepMax) + wagesPerMonth),
                        maxTickets + maxSponsors + PossiblePremiums.Max() - MonthEnds * (FixedPerMonth(upkeepMin) + wagesPerMonth));
                }
                else
                {
                    Assert.True(InSeason(FinanceCategory.Unterhalt) <= -MonthEnds * FixedPerMonth(upkeepMin), "Unterhalt nach Ausbau nicht kleiner");
                    foreach (var category in Enum.GetValues<FinanceCategory>().Except([FinanceCategory.Eintritt, FinanceCategory.Sponsoren, FinanceCategory.Praemien]))
                        Assert.True(InSeason(category) - 0 <= 0,
                            $"{category} = {InSeason(category)} beim aktiven Manager");
                    Assert.True(total <= maxTickets + maxSponsors + premiums, $"Saisonsaldo {total} über dem Korridor");
                }

                cumulative += finance.CurrentTotal;
                // Spur heimspiel-statistik (#136): Der passive Manager verlängert die angebotenen Verträge erst nach dem
                // letzten Monatsabschluss (Gehälter der Saison bleiben fest), sonst ist sein Kader ab Saison 3 leer und
                // „Weniger als neun Spieler“ (200.000 DM je Spiel) führt zur Entlassung.
                if (!active)
                    TestSeason.KeepSquad(game, manager);
                var upkeepBeforeSummer = ExpectedUpkeepThirds(stadium);
                // A1050 (Runde 29, R29-E4 = B, R15-E2 = C): Sportinvalide (+0x0D = 0xFF) verlassen am Saisonende den Kader (em.exe
                // 0x26F20, Datei 0x27722–0x2792C); vorher blieben sie für immer. Rückschaltprobe: src/ von 1cba2f7 + dieser Test → grün,
                // neuer Code ohne diese Zeile → rot (Kader 24 statt 25–27).
                var invalids = club.Players.Count(p => p.InjuredGames == PlayerInjuries.Permanent);
                game.StartNextSeason();
                var summerWages = FinanceRules.MonthlyWages(game, club); // Kader der Sommerpause, vor dem Auffüllen unten
                // Integration Runde 11 (Entscheidung Nutzer, C): Kader des passiven Managers zu Saisonbeginn spielfähig halten
                // (vertragslose Spieler zum Preis 0, keine Buchung; der Kauf würfelt den Sponsorzuschuss aus der Hauptquelle, KT-02,
                // das Angebot wird verworfen); Gehälter der neuen Saison werden erst danach
                // gemessen.
                if (!active)
                    TestSquadKeeper.KeepPlayable(game, manager);
                Assert.Equal(1994 + year, game.Season);
                compensation = finance.Current(FinanceCategory.Transfers);
                Assert.True(compensation >= 0);
                Assert.Equal(cumulative - previousCumulative, finance.PreviousTotal);
                previousCumulative = cumulative;
                // #688: Sommerpause wie im Original (Datei 0x564D2–0x56593): vier Monatsabschlüsse (Ende Mai bis August; R688S-01: der
                // 30. April hat im Original keinen Tagesabschluss, Datei 0x26F55 setzt den Zähler auf 233, die Schleife beginnt mit 234 =
                // 1. Mai) mit Gehältern, Unterhalt und Grundeinnahmen; keine Spiele, keine Prämien, kein Eintritt.
                summerBook = [.. Enum.GetValues<FinanceCategory>().Select(c => finance.Current(c))];
                summerTotal = finance.CurrentTotal;
                Assert.Equal(-4 * summerWages, finance.Current(FinanceCategory.Gehaelter));
                long SummerFixed(long upkeep) => FinanceRules.ToMarks(ExpectedBaseExpenseThirds(manager.Level, game.Finance(manager).CostLeague))
                                                 + FinanceRules.ToMarks(upkeep);
                if (active)
                    Assert.True(finance.Current(FinanceCategory.Unterhalt) < 0, "Unterhalt der Sommerpause"); // Ausbau kann im Sommer fertig werden
                else // Stadionschäden der Sommerpause (Datei 0x564F5–0x5650D → 0x3D316 → 0x3CFA0): zwischen Stand vor und nach ihr
                    Assert.InRange(finance.Current(FinanceCategory.Unterhalt), -4 * SummerFixed(upkeepBeforeSummer),
                        -4 * SummerFixed(ExpectedUpkeepThirds(stadium)));
                Assert.Equal(0, finance.Current(FinanceCategory.Eintritt));
                Assert.Equal(0, finance.Current(FinanceCategory.Praemien));
                // Spur kader (#698): ab 1995 bis zu zwei Junioren je Saisonende (0x26F20).
                if (active) Assert.InRange(club.Players.Count, roster - invalids, roster + SeasonEndYouth.MaxCount);
            }
            output.WriteLine($"seed={seed}; start={league}; active={active}; lowest={lowest}; highest={highest}; end={manager.Money}");
            Assert.False(manager.Dismissed, "Manager entlassen");
            // KT-01 (Review #463, Entscheidung Nutzer C): passive Bundesliga ausgenommen (25 Spieler, kein Werbevertrag: Konto
            // zeitweise tief im Minus); sonst bleibt das Konto über −1,5 Mio. DM (Plausibilitätsgrenze der Probe, keine Spielregel mehr).
            // Runde 20 (#872, R15-E2 = C): passive Oberliga −2 Mio. DM. Mit den Reihen aus dem Vorspiel sinkt Saat 41 (ESC WOLFSBURG,
            // ohne Verlängerung und Werbung) in Saison 4 auf −1.639.310 DM (alter Code −200.808; Saaten 3 und 17 −167.063 bzw.
            // +61.731): weniger Eintritt in den Saisons 3–4 und Zinsen; kein Fehler der Buchung, nur ein anderer Spielverlauf.
            if (active)
                Assert.True(lowest > -1_500_000, $"Konto unter −1,5 Mio. DM: {lowest}");
            else if (league != League.Bundesliga)
                Assert.True(lowest > -2_000_000, $"Konto unter −2 Mio. DM: {lowest}");
            Assert.True(lowest >= -FinanceRules.BalanceLimit, $"Konto unter der Grenze des Originals: {lowest}");
        }
        // WS-02 / #688 (R688S-03): Die Mehrsaisonprobe ist für alle Seeds und alle vier Fälle über vier Saisons erbracht.
    }
}
