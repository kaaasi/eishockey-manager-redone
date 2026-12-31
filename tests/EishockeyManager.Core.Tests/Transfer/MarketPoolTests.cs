using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Listenwechsel 0x494EF aus dem
/// Spielerpool von 200 Spielern statt aus den Kadern der Computervereine; Gutschrift bei Markt-Angeboten nach 0x49332
/// (Angebot − Angebot / 7 · Restlaufzeit). Vorher rot: Der Markt zog Spieler aus Computerkadern, ein Kauf leerte deren
/// Kader, und ein angenommenes Gebot schrieb den vollen Betrag gut.
/// </summary>
public class MarketPoolTests
{
    /// <summary>random(a, b) liefert immer a (Next(min, max) = min).</summary>
    private sealed class Lowest : RandomSource
    {
        internal override int Next(int minValue, int maxValue) => minValue;
        internal override int Next(int maxValue) => 0;
        internal override int Next() => 0;
    }

    /// <summary>
    /// Vorher rot: Ein Kauf vom Markt nahm den Spieler aus dem Kader eines Computervereins. [ORIGINAL] Computervereine
    /// haben im Original keine Spieler; der Markt-Spieler ist ein Poolspieler (Besitzer 4 → Manager, 0x479B5).
    /// </summary>
    [Fact]
    public void Buy_FromMarket_LeavesComputerSquadsUnchanged()
    {
        var game = TestGames.Create(5);
        var manager = game.ActiveManager;
        manager.SetMoney(10_000_000);
        var before = game.Clubs.Where(c => c.Index != manager.ClubIndex).ToDictionary(c => c, c => c.Players.ToArray());
        var listing = game.Transfers.TransferMarket.Listings.First(l => l.Seller is null && !l.IsFreeAgent);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, listing.Price * 2, loan: false));
        Assert.Contains(listing.Player, game.Clubs[manager.ClubIndex].Players);
        Assert.All(before, kv => Assert.Equal(kv.Value, kv.Key.Players));
    }

    /// <summary>
    /// Vorher rot: Das Remake schrieb das volle Angebot gut. [ORIGINAL] 0x49332–0x49371: Angebot − Angebot / 7 ·
    /// Restlaufzeit (Drittel-DM), z. B. 300.000 DM bei 2 Jahren → 900.000 − 128.571 · 2 = 642.858 Drittel = 214.286 DM.
    /// </summary>
    [Fact]
    public void Accept_MarketBid_CreditsOfferMinusSeventhPerYear()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var player = club.Players.First(p => p.Role == PlayerRole.Forward);
        player.SetContractYears(2);
        game.Transfers.TransferMarket.Offer(game, manager, player);
        TestSeason.RunUntil(game, () => game.Transfers.TransferMarket.Bids.Count > 0);
        var bid = Assert.Single(game.Transfers.TransferMarket.Bids);
        game.Transfers.TransferMarket.RollBid(game, bid); // A731: Höhe fällt erst beim Anklicken
        var expected = (TransferRules.Thirds(bid.Amount) - TransferRules.Thirds(bid.Amount) / 7 * 2) / 3;
        Assert.Equal(expected, TransferMarket.TransferFee(bid));
        Assert.Equal(214_286, UnsolicitedOfferRules.MarketTransferFeeThirds(900_000, 2) / 3);
        var money = manager.Money;
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Accept(game, bid));
        Assert.Equal(money + expected, manager.Money);
        Assert.Equal(expected, game.Finance(manager).Book.Current(FinanceCategory.Transfers));
    }

    /// <summary>
    /// [ORIGINAL] Pool zu Spielbeginn (0x5AF50, 0x5AAA0, 0x5ACA0): 199 Plätze, Art nach Index, Alter 18–33, Talent 0–9; Namen
    /// 1–178 aus Bundesligavereinen ohne Manager (nach Doppeltreffern 0–35), 179–199 aus Nationalteams; keine Doppelten.
    /// </summary>
    [Fact]
    public void Pool_AtStart_FollowsOriginalLayout()
    {
        var game = TestGames.Create(7);
        var pool = game.Transfers.TransferMarket.Pool;
        // Die synthetische Datenbank hat keine Nationalkader; dann behalten 179–199 ihren Bundesliganamen.
        var nationalSquads = game.Clubs.Skip(NationalTeams.First).Take(12).Any(c => c.Players.Count > 0);
        Assert.Equal(Enumerable.Range(1, 199), pool.Select(s => s.Index));
        Assert.All(pool, s =>
        {
            Assert.Equal(TransferPoolRules.RoleOf(s.Index), s.Player.Role);
            Assert.InRange(s.Player.Age, 18, 33);
            if (s.Owner == PoolOwner.Taken)
            {
                // [ORIGINAL] Die Startkader belegen ihre Plätze (Datei 0x5B0BB–0x5B2BE, FILE01).
                Assert.Contains(s.Player, game.Clubs[game.ActiveManager.ClubIndex].Players);
                Assert.Equal(game.ActiveManager.ClubIndex, s.Club);
                return;
            }
            Assert.InRange(s.Player.Talent, 0, 9);
            Assert.DoesNotContain(s.Player, game.Clubs.SelectMany(c => c.Players));
            if (s.Index < 179)
            {
                Assert.InRange(s.Club, 0, 35);
                Assert.NotEqual(game.ActiveManager.ClubIndex, s.Club);
            }
            else if (nationalSquads)
                Assert.InRange(s.Club, NationalTeams.First, NationalTeams.Last);
        });
        Assert.True(pool.Count(s => s.Index < 179 && s.Club < 12) > 60, "Namen vor allem aus der Bundesliga");
        Assert.Equal(178, pool.Take(178).Select(s => s.Player.Name).Distinct().Count());
        Assert.Equal(21, pool.Skip(178).Select(s => s.Player.Name).Distinct().Count());
        Assert.Equal([20, 76, 83, 4, 7, 9], new[] { (1, 20), (21, 96), (97, 179), (180, 183), (184, 190), (191, 199) }
            .Select(r => pool.Count(s => s.Index >= r.Item1 && s.Index <= r.Item2)));
        Assert.Equal(PlayerRole.Goalkeeper, TransferPoolRules.RoleOf(183));
        Assert.Equal(PlayerRole.Defender, TransferPoolRules.RoleOf(184));
        Assert.Equal(PlayerRole.Forward, TransferPoolRules.RoleOf(191));
        Assert.Empty(game.Squads.ValidatePlayerIdentity());
    }

    /// <summary>
    /// Originaldaten: Pool mit der Originaldatenbank wie in FILE05 (Manager Köln, Verein 2). Im Original stehen freie Plätze
    /// 1–178 auf Vereinen 0–23 ohne den Managerverein, überwiegend 0–11 (0x5AAA0, dann Umverteilung 0x057E3), 179–199 auf
    /// Nationalteams 52–63; jeder Name ist ein Datenbankspieler (bei seinem Verein nur die Nationalspieler und die nicht
    /// umverteilten Plätze). Das Remake hält dieselben Bereiche.
    /// </summary>
    [GameDataFact]
    public void Pool_OriginalDatabase_MatchesFile05Layout()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE05.HOK")));
        var original = save.Block("far:8253");
        var free = Enumerable.Range(1, 199)
            .Select(i => (Index: i, Owner: original[i * OriginalSaveGame.PoolRecordLength + 0x1A],
                Club: original[i * OriginalSaveGame.PoolRecordLength + 0x1D]))
            .Where(e => e.Owner is 4 or 6).ToList();
        Assert.All(free.Where(e => e.Index < 179), e => Assert.InRange(e.Club, 0, 23));
        Assert.All(free.Where(e => e.Index < 179), e => Assert.NotEqual(2, e.Club));
        Assert.All(free.Where(e => e.Index >= 180), e => Assert.InRange(e.Club, NationalTeams.First, NationalTeams.Last));
        var share = free.Count(e => e.Index < 179 && e.Club < 12) / (double)free.Count(e => e.Index < 179);
        Assert.True(share > 0.9, $"FILE05: Anteil 0–11 {share:P0}");

        var database = ClubDatabase.Load(TestGameData.Load());
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
        var game = NewGame.Create(database, setup, 5);
        // [ORIGINAL] Die Managerkader belegen 25 Plätze (Datei 0x5B0BB–0x5B2BE), nur die übrigen
        // bekommen Namen – wie FILE05 (Besitzer 0 auf 2–3, 22–31, 98–110). Vorher benannte das Remake alle 178.
        Assert.Equal(Enumerable.Range(1, 199).Where(i => original[i * OriginalSaveGame.PoolRecordLength + 0x1A] == 0 && i < 111),
            game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Taken).Select(s => s.Index));
        var pool = game.Transfers.TransferMarket.Pool.Where(s => s.Owner != PoolOwner.Taken).ToList();
        Assert.All(pool.Where(s => s.Index < 179), s => Assert.InRange(s.Club, 0, 35));
        Assert.All(pool.Where(s => s.Index < 179), s => Assert.NotEqual(2, s.Club));
        // Spielstart: ab 180 – Platz 179 ist der letzte Ligaplatz
        // und zugleich der erste Platz des Benennens der Nationalspieler (0x5ACA0: 179 … 199). Die Umverteilung des Spielstarts
        // (Datei 0x43A83 → 0x057E3, jetzt aus dem gemeinsamen Strom nach der Wanderung) hängt ihn bei Saat 5 an einen Ligaverein
        // (nachgestellt: vor dem Verteilen Verein 55, danach 12); mit der früheren eigenen Quelle traf Saat 5 das nicht. FILE05
        // oben prüft ebenfalls erst ab 180. Das ist kein Fehler: Die Soll-Rechnung 0x05521 zieht
        // random(1, 0xB3) einschließlich 179 und gibt dem Spieler über 0x059B8 einen Ligaverein (PoolSlotTests).
        Assert.All(pool.Where(s => s.Index >= 180), s => Assert.InRange(s.Club, NationalTeams.First, NationalTeams.Last));
        // [APPROX] Das Remake trifft öfter einen schon vergebenen Namen (dann 0–35).
        var league = pool.Count(s => s.Index < 179);
        Assert.True(pool.Count(s => s.Index < 179 && s.Club < 12) / (double)league > 0.7, "Remake: Anteil 0–11");
        // Die Umverteilung beim Spielstart (0x057E3) hängt die Spieler an Vereine der Managerliga;
        // nur die Nationalspieler und die nicht umverteilten Plätze stehen noch beim Verein ihres Namens (FILE05: 8 von 154).
        Assert.All(pool, s => Assert.Contains(database.Clubs, c => c.Players.Any(d => d.Name == s.Player.Name)));
        Assert.All(pool.Where(s => s.Index >= 180), // ab 180 wie oben (Platz 179 kann umverteilt sein)
            s => Assert.True(database[s.Club].Players.Any(d => d.Name == s.Player.Name), s.Player.Name + "@" + s.Club));
        // Die Datenbankspieler des Pools fehlen den Computerkadern – jeder Name nur einmal.
        var squadNames = game.Clubs.SelectMany(c => c.Players).Select(p => p.Name).ToList();
        Assert.Empty(pool.Select(s => s.Player.Name).Intersect(squadNames));
        Assert.Equal(squadNames.Count, squadNames.Distinct().Count());
        Assert.All(game.Clubs.Where(c => c.League is not null), c => Assert.InRange(c.Players.Count, 18, 25));
        var all = game.Transfers.TransferMarket.Pool;
        Assert.Equal(178, all.Take(178).Select(s => s.Player.Name).Distinct().Count());
        Assert.Equal(21, all.Skip(178).Select(s => s.Player.Name).Distinct().Count());
    }

    /// <summary>
    /// [ORIGINAL] Startliste = Listenwechsel ab leerem Markt: jeder der 10 Würfe trifft mit (10 − n) / 10 einen freien Platz,
    /// im Mittel 6,5 Einträge (Video 6, FILE05 7). Alle aus dem Pool, Besitzer „Markt“, Form 45–55, Stärken 10–99.
    /// </summary>
    [Fact]
    public void StartList_FromPool_AboutSixToSeven()
    {
        var counts = new List<int>();
        for (var seed = 1; seed <= 30; seed++)
        {
            var game = TestGames.Create(seed);
            var market = game.Transfers.TransferMarket;
            counts.Add(market.Listings.Count);
            Assert.All(market.Listings, l =>
            {
                Assert.True(l.FromPool);
                var slot = market.Pool.Single(s => s.Player == l.Player);
                Assert.Equal(PoolOwner.Market, slot.Owner);
                Assert.Same(game.Clubs[slot.Club], l.From);
                Assert.InRange(l.Player.Form, 45, 55);
                Assert.InRange(l.Player.Condition, 10, 99);
                Assert.InRange(l.Player.Technique, 10, 99);
                Assert.Equal(TransferMarket.Price(l.Player), l.Price);
            });
            Assert.Equal(market.Listings.Count, market.Pool.Count(s => s.Owner == PoolOwner.Market));
        }
        Assert.All(counts, c => Assert.InRange(c, 1, TransferPoolRules.MarketSlots));
        Assert.InRange(counts.Average(), 5.5, 7.5);
    }

    /// <summary>
    /// [ORIGINAL] 0x494FE–0x49549: Je Platz k = 0 … 9 wird ein Markt-Platz entfernt, die folgenden rücken auf und k zählt
    /// weiter (jeder zweite bleibt); Plätze eines Managers bleiben. Mit random(a, b) = a: der erste Wurf trifft Platz 0
    /// (räumen, Pool 180 setzen); ein weiterer findet Pool 180 besetzt und bricht nach 1500 Versuchen ab (0x4962A).
    /// </summary>
    [Fact]
    public void ChangeList_PhaseOne_RemovesEveryOtherMarketSlot_KeepsManagerSlots()
    {
        // Die Umverteilung beim Spielstart (0x057E3) verschiebt die erste Liste; Startwert mit
        // freiem Pool 180 suchen (vorher fest 4).
        var game = Enumerable.Range(4, 40).Select(seed => TestGames.Create(seed))
            .First(g => g.Transfers.TransferMarket.Pool[179].Owner == PoolOwner.Free);
        var manager = game.ActiveManager;
        var market = game.Transfers.TransferMarket;
        var own = game.Clubs[manager.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward);
        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, own));
        var before = market.Listings.ToList();

        var model = before.ToList();
        for (var k = 0; k < TransferPoolRules.MarketSlots; k++)
            if (k < model.Count && model[k].Seller is null)
                model.RemoveAt(k);
        var removed = before.Except(model).ToList();
        Assert.NotEmpty(removed);
        Assert.Equal(PoolOwner.Free, market.Pool[179].Owner); // Vorbedingung: Pool 180 frei

        market.ChangeList(game, new Lowest());

        // Phase 2 mit cx = 0: Markt-Platz 0 räumen und Pool 180 (Torhüter) nach Spielerart einsortieren (0x42CB1, Datei
        // 0x42D55–0x42DA1); trifft der nächste Wurf einen anderen Markt-Platz 0, ist Pool 180 besetzt → Abbruch nach 1500 Versuchen,
        // trifft er Pool 180 selbst, kommt dieser neu auf die Liste; ein Managerplatz an Stelle 0 lässt den Wurf ohne Folge.
        var drawn = market.Pool[179].Player;
        var expected = model.Select(l => l.Player).ToList();
        for (var j = 0; j < TransferPoolRules.MarketSlots - model.Count(l => l.Seller is not null); j++)
        {
            if (expected.Count > 0 && expected[0] == own)
                continue;
            if (expected.Count > 0)
                expected.RemoveAt(0);
            if (expected.Contains(drawn))
                break;
            var at = expected.FindIndex(p => p.Role > drawn.Role);
            expected.Insert(at < 0 ? expected.Count : at, drawn);
        }
        var after = market.Listings.ToList();
        Assert.Equal(expected, after.Select(l => l.Player));
        removed = before.Where(l => !expected.Contains(l.Player)).ToList();
        Assert.Equal(expected.Contains(drawn) ? PoolOwner.Market : PoolOwner.Free, market.Pool[179].Owner);
        Assert.Contains(after, l => l.Player == own);
        Assert.All(removed, l => Assert.Equal(PoolOwner.Free, market.Pool.Single(s => s.Player == l.Player).Owner));
    }

    /// <summary>
    /// 0x494EF: Die Suche nach der Liga des Ersatzvereins (Datei 0x49683–0x496B5) benutzt im Original den Schleifenzähler [bp−2] des
    /// Füllens mit; nach einem Poolspieler eines Managervereins der Liga l geht es mit Durchgang l + 1 weiter (Datei 0x49807).
    /// [ABWEICHUNG] Im Spiel bleibt der Zähler erhalten: immer n Durchgänge. Der Ersatzverein wird in beiden Fällen gleich gezogen; bis
    /// zum Ende des Durchgangs <paramref name="round"/>, dessen Poolspieler den Managerverein bekommt, sind alle Züge gleich.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9)]
    public void ChangeList_ManagedPoolClub_KeepsRoundCounter_OriginalOnlyWithSwitch(int round)
    {
        const int seed = 77;
        var probe = TestGames.Create(5);
        var picks = new List<int>();
        using (var log = Draws.Record())
        {
            probe.Transfers.TransferMarket.ChangeList(probe, OriginalRandom.FromSeed(seed));
            Assert.Equal(TransferPoolRules.MarketSlots, Rounds(log));
            // Poolindex je Durchgang: letzter Zug vor der Form random(45, 55).
            var index = 0;
            foreach (var e in log.Entries)
                if ((e.Low, e.High) is (1, 179) or (180, 199))
                    index = e.Value;
                else if ((e.Low, e.High) is (45, 55))
                    picks.Add(index);
        }
        Assert.Single(picks, p => p == picks[round]); // Vorbedingung: im Lauf nur einmal gezogen

        var inGame = Run(original: false, out var league);
        var original = Run(original: true, out _);

        Assert.Equal(TransferPoolRules.MarketSlots, inGame.Count(e => (e.Low, e.High) == (0, 9)));
        Assert.Equal(round + 1 + TransferPoolRules.MarketSlots - (league + 1), original.Count(e => (e.Low, e.High) == (0, 9)));
        var standIn = inGame.FindIndex(e => (e.Low, e.High) == (12 * league, 12 * league + 11));
        Assert.True(standIn >= 0, "kein Ersatzverein gezogen");
        var common = inGame.Zip(original).TakeWhile(e => e.First == e.Second).Count();
        Assert.True(common > standIn, $"Züge nur bis {common} gleich, Ersatzverein an Zug {standIn}");
        if (round == TransferPoolRules.MarketSlots - 1)
            Assert.Equal(inGame.Count, common); // der letzte Durchgang endet, im Original folgen weitere

        List<(int Low, int High, int Value)> Run(bool original, out int clubLeague)
        {
            var game = TestGames.Create(5);
            var managed = game.ActiveManager.ClubIndex;
            clubLeague = (int)game.Clubs[managed].League!.Value;
            Assert.DoesNotContain(game.Transfers.TransferMarket.Pool, s => s.Owner == PoolOwner.Free && s.Club == managed);
            game.Transfers.TransferMarket.Pool[picks[round] - 1].Club = managed;
            using TransferMarket.ListRoundScope? scope = original ? TransferMarket.OriginalListRounds() : null;
            using var draws = Draws.Record();
            game.Transfers.TransferMarket.ChangeList(game, OriginalRandom.FromSeed(seed));
            return draws.Entries.Select(e => (e.Low, e.High, e.Value)).ToList();
        }
    }

    /// <summary>[REMAKE] Der Vergleichsschalter gilt nur in seinem Bereich, auch verschachtelt.</summary>
    [Fact]
    public void OriginalListRounds_NurImBereich()
    {
        Assert.False(TransferMarket.IsOriginalListRounds);
        using (TransferMarket.OriginalListRounds())
        {
            using (TransferMarket.OriginalListRounds())
                Assert.True(TransferMarket.IsOriginalListRounds);
            Assert.True(TransferMarket.IsOriginalListRounds);
        }
        Assert.False(TransferMarket.IsOriginalListRounds);
    }

    /// <summary>
    /// [ORIGINAL] 0x494EF samt 0x425B6, 0x42CB1, 0x4981E, 0x49D36 und random 0xC037 aus den Bytes von em.exe ausgeführt, rand =
    /// 7919 · <paramref name="k"/>: Marktliste (Poolindizes), Durchgänge und rand danach. Die Liga des Ersatzvereins folgt dem
    /// heutigen Vereinssatz (FILE84: Satz 8, FILE85: Satz 8, FILE21: Satz 5, je Bundesliga; FILE78: Satz 18, 2. Liga); das Land des
    /// Bundestrainers (FILE18: Satz 54, FILE54: Satz 53, Modus „nur Weltkugel“) hat Vereinsfeld +0x16 = 6 und zählt wie ein Managerverein
    /// mit Liga 2 (Datei 0x496AF–0x496B5). Mit dem Vergleichsschalter <see cref="TransferMarket.OriginalListRounds"/>.
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file84/TAG04.HOK", 1, new[] { 20, 78, 61, 36, 83, 62, 186, 193, 160 }, 18, 0x43406FF1u)]
    [InlineData("FILE21.HOK", 5, new[] { 65, 55, 43, 46, 174, 179, 140 }, 11, 0x7929741Au)]
    [InlineData("FILE78.HOK", 9, new[] { 73, 70, 85, 69, 63, 134, 193 }, 11, 0xFE17CFB4u)]
    [InlineData("FILE85.HOK", 8, new[] { 14, 17, 69, 35, 34, 60, 132, 192, 130, 146 }, 22, 0x45438AC9u)]
    [InlineData("FILE18.HOK", 1, new[] { 11, 80, 189, 58, 67, 137, 125, 141 }, 14, 0x50E8C62Cu)]
    [InlineData("FILE54.HOK", 1, new[] { 16, 80, 189, 57, 61, 42, 128, 133, 130 }, 18, 0x2BCB66EEu)]
    public void ChangeList_WieEmExe(string file, int k, int[] list, int rounds, uint rand)
    {
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 5, originalValue: true);
        game.OriginalRandom.Restore(new OriginalRandomState((uint)(7919 * k), 1));
        using var log = Draws.Record();
        var market = game.Transfers.TransferMarket;

        using (TransferMarket.OriginalListRounds())
            market.ChangeList(game, game.OriginalRandom);

        Assert.Equal(list, market.Listings.Select(l => market.Pool.ToList().FindIndex(s => s.Player == l.Player) + 1));
        Assert.Equal(rounds, Rounds(log));
        Assert.Equal(rand, game.OriginalRandom.Capture().Rand);
    }

    /// <summary>Durchgänge des Füllens: Züge random(0, 9) (Datei 0x49566–0x4956D).</summary>
    private static int Rounds(DrawLog log) => log.Entries.Count(e => (e.Low, e.High) == (0, 9));

    /// <summary>
    /// [ORIGINAL] 0x4981E: Grundstärken aus Vereinsfeld 0x19 bzw. 0x1B + random(10 · t, 14) − 10, Technik mit random(0, 4) = 0
    /// + random(12, 20), begrenzt auf 10 … 99; t = 1 nur bei Nationalteams. Mit random(a, b) = a: Verein −10 bzw. +2 (Technik
    /// mit Zuschlag 12), Nationalteam ±0.
    /// </summary>
    [Fact]
    public void MarketStrengths_FromClubFields()
    {
        var game = TestGames.Create();
        var club = game.Clubs[5];
        var nation = game.Clubs[NationalTeams.First];
        var p = new Player { Name = "X", Role = PlayerRole.Forward };
        TransferPoolRules.RollMarketStrengths(p, club, new Lowest());
        var values = MatchEngine.TeamValuesOf(club);
        Assert.Equal(Math.Clamp(club.Strength + values.AttackCondition - 10, 10, 99), p.Condition);
        Assert.Equal(Math.Clamp(club.Strength + values.AttackTechnique - 10 + 12, 10, 99), p.Technique);
        TransferPoolRules.RollMarketStrengths(p, nation, new Lowest());
        // A209: Nationalteams aus der Ländertabelle DGROUP 0x4C4E (Sturm), nicht der Datenbankstärke.
        var (_, _, ca, ta) = NationalTeamRatings.Of(nation.Index);
        Assert.Equal(Math.Clamp(ca, 10, 99), p.Condition);
        Assert.Equal(Math.Clamp(ta + 12, 10, 99), p.Technique);
        Assert.Equal(180, TransferPoolRules.DrawIndex(new Lowest())); // random(0, 5) = 0 → random(180, 199)
    }

    /// <summary>
    /// Saisonwechsel des Pools: freie Plätze altern um ein Jahr (0x274A7) und bekommen neue Namen (0x5ACA0); ein gekaufter
    /// Spieler im Managerkader behält seinen Platz. Sichern und Laden bleibt bytegleich, die IDs stimmen.
    /// Saat 8: Die Probe setzt voraus, dass kein freier Platz bei Alter &gt; random(37, 42) neu angelegt wird; mit der
    /// Verlängerung des Originals (erstes Tor entscheidet, Datei 0x383DF) geschieht das bei 6 und 7, nicht bei 8–11.
    /// </summary>
    [Fact]
    public void SeasonChange_AgesAndRenamesFreeSlots_KeepsBoughtPlayer()
    {
        var game = TestGames.Create(8);
        var manager = game.ActiveManager;
        manager.SetMoney(10_000_000);
        var listing = game.Transfers.TransferMarket.Listings.First(l => l.FromPool);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, listing.Price * 2, loan: false));
        var bought = game.Transfers.TransferMarket.Pool.Single(s => s.Player == listing.Player);
        Assert.Equal(PoolOwner.Taken, bought.Owner);
        bought.Player.SetContractYears(3);
        Dictionary<int, int> ages = null!;
        using (SeasonEndArrange.Before(g => ages = g.Transfers.TransferMarket.Pool.ToDictionary(s => s.Index, s => s.Player.Age)))
            LifecycleRegressionTests.FinishSeason(game);

        game.Seasons.StartNextSeason();

        foreach (var slot in game.Transfers.TransferMarket.Pool.Where(s => s != bought))
            Assert.Equal(ages[slot.Index] + 1, slot.Player.Age);
        Assert.Same(listing.Player, bought.Player);
        Assert.Equal(PoolOwner.Taken, bought.Owner);
        Assert.Contains(listing.Player, game.Clubs[manager.ClubIndex].Players);
        Assert.Empty(game.Squads.ValidatePlayerIdentity());
        var saved = SaveGame.Save(game);
        var loaded = SaveGame.Load(saved);
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(saved, SaveGame.Save(loaded.Game!));
        Assert.Equal(game.Transfers.TransferMarket.Pool.Select(s => (s.Index, s.Player.Id, s.Player.Name, s.Club, s.Owner)),
            loaded.Game!.Transfers.TransferMarket.Pool.Select(s => (s.Index, s.Player.Id, s.Player.Name, s.Club, s.Owner)));
    }

    /// <summary>
    /// Poolgröße flexibel: 200 ist das Original; andere Größen teilen im Verhältnis des Originals
    /// auf. Ein Pool mit 400 Plätzen lässt sich bauen, ziehen und sichern.
    /// </summary>
    [Fact]
    public void Layout_IsFlexible_OriginalAnd400()
    {
        var original = TransferPoolLayout.For(200);
        Assert.Same(TransferPoolLayout.Original, original);
        Assert.Equal((179, 180, 199), (original.LeagueLast, original.FirstNational, original.Last));
        Assert.Equal((21, 97), original.LeagueRoleStarts);
        Assert.Equal((179, 184, 191), original.NationalNaming);
        var big = TransferPoolLayout.For(400);
        Assert.Equal(399, big.LeagueLast + big.NationalGoalkeepers + big.NationalDefenders + big.NationalForwards);
        Assert.Equal((40, 152, 167, 8, 14, 18), (big.LeagueGoalkeepers, big.LeagueDefenders, big.LeagueForwards,
            big.NationalGoalkeepers, big.NationalDefenders, big.NationalForwards));

        var game = TestGames.Create(9);
        game.Transfers.TransferMarket.ReservePool(game, big);
        // Der Spielstart setzt die Kader nach ihrem Aufbau ein (TransferMarket.Initialize); hier stehen sie schon.
        game.Transfers.TransferMarket.SeatManagerSquads(game);
        Assert.Equal(399, game.Transfers.TransferMarket.Pool.Count);
        Assert.Equal(big, game.Transfers.TransferMarket.PoolLayout);
        Assert.All(game.Transfers.TransferMarket.Pool, s => Assert.Equal(big.RoleOf(s.Index), s.Player.Role));
        foreach (var slot in game.Transfers.TransferMarket.Pool.Where(s => s.Player.Id == 0))
            Assert.Fail("Poolspieler ohne ID");
        for (var k = 0; k < 20; k++)
            game.Transfers.TransferMarket.ChangeList(game, game.OriginalRandom);
        Assert.Contains(game.Transfers.TransferMarket.Listings, l => game.Transfers.TransferMarket.Pool.Single(s => s.Player == l.Player).Index > 199);
        Assert.Empty(game.Squads.ValidatePlayerIdentity());
        var saved = SaveGame.Save(game);
        var loaded = SaveGame.Load(saved);
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(big, loaded.Game!.Transfers.TransferMarket.PoolLayout);
    }

    /// <summary>
    /// Originaldaten, vier Saisonwechsel: Kein Poolspieler teilt seinen Namen mit einem Spieler in Kader, bei den Vertragslosen
    /// oder im Ruhestand; jeder Spieler hat eine eigene ID.
    /// </summary>
    [GameDataFact]
    public void OriginalDatabase_FourChanges_NamesUniqueAndIdsDistinct()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5);
        var startIds = game.Squads.NextPlayerId;
        // Geprüft werden neu benannte Plätze (0x5ACA0 ohne Tausch: neuer Spieler mit Alter und Rolle des alten, Talent 0,
        // TransferMarket.Rename). Ausgenommen sind Spieler, die beim Tausch aus einem Computerkader kamen – darunter Talente, die
        // PlayerFactory.TalentName mit dem Namen eines vorhandenen Spielers anlegt (bekannte Lücke, nicht Teil dieser Probe).
        // Talent 0 an Plätzen ohne neuen Namen: AbgleichDosbox22cTests.N1_SeasonChange_FreeSlotsWithoutNewName_HaveTalentZero.
        var renamed = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        for (var change = 0; change < 4; change++)
        {
            LifecycleRegressionTests.FinishSeason(game);
            var before = game.Transfers.TransferMarket.Pool.Select(s => s.Player).ToList();
            var previous = game.Transfers.TransferMarket.Pool.ToDictionary(s => s.Index, s => s.Player);
            var outsideBefore = game.Squads.AllPlayers.Except(before).ToHashSet(ReferenceEqualityComparer.Instance);
            game.Seasons.StartNextSeason();
            foreach (var slot in game.Transfers.TransferMarket.Pool)
            {
                var old = previous[slot.Index];
                if (!ReferenceEquals(old, slot.Player) && !outsideBefore.Contains(slot.Player) && !game.Squads.AllPlayers.Contains(old)
                    // 0x5ACA0 setzt das Talent des Platzes auf 0 (Datei 0x5AED6–0x5AEFC).
                    && (old.Age, old.Role) == (slot.Player.Age, slot.Player.Role) && slot.Player.Talent == 0)
                    renamed.Add(slot.Player);
            }
            // Neue Namen (0x5ACA0): Tausch mit Spielern der Computerkader, die Kadergröße bleibt.
            Assert.True(game.Transfers.TransferMarket.Pool.Count(s => !before.Contains(s.Player)) > 100, "kaum neue Namen");
            // Gleiche Namen gibt es nur durch Talente des Remakes (PlayerFactory.TalentName übernimmt bei einteiligen Namen den
            // Namen eines vorhandenen Spielers – unverändert, nicht Teil dieser Spur); verglichen werden deshalb die Spieler vom
            // Spielstart (Datenbank und Pool).
            var outside = game.Clubs.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents).Concat(game.Transfers.RetiredPlayers)
                .Where(p => p.Id < startIds).Select(p => p.Name).ToHashSet();
            Assert.DoesNotContain(game.Transfers.TransferMarket.PoolPlayers, p => p.Id < startIds && outside.Contains(p.Name));
            // Auch Poolspieler mit neuer ID prüfen (umbenannte Plätze). Ohne Tausch Pool ↔ Computerkader
            // wären es über 100 Treffer je Saison. Statt einer Schwelle (gemessen 0 / 0 / 1 / 3 bzw. 0 / 4 / 1 / 3, je nach
            // Zufallsverlauf) bleiben die aus Computerkadern getauschten Spieler außen vor; ein neu benannter Platz trifft nie.
            // Den Namen eines Spielers im Ruhestand darf das Original wieder ziehen: Es kennt nur die Namen im Pool (Datei 0x5AE90).
            // Kader und Vertragslose dagegen ohne Ausnahme, auch Talente des Remakes: SettleNames benennt jeden anderen Träger um.
            var poolPlayers = game.Transfers.TransferMarket.PoolPlayers.ToHashSet(ReferenceEqualityComparer.Instance);
            var active = game.Clubs.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents)
                .Where(p => !poolPlayers.Contains(p)).Select(p => p.Name).ToHashSet();
            var newNames = game.Transfers.TransferMarket.Pool.Where(s => s.Player.Name != previous[s.Index].Name).Select(s => s.Player.Name).ToList();
            Assert.True(newNames.Count > 100, "kaum neue Namen");
            var renamedClashes = newNames.Where(active.Contains).ToList();
            Assert.True(renamedClashes.Count == 0,
                $"Saison {change + 1}: neu benannte Poolspieler mit dem Namen eines Kaderspielers: {string.Join(", ", renamedClashes)}");
            Assert.True(game.Transfers.TransferMarket.Pool.Count == game.Transfers.TransferMarket.Pool.Select(s => s.Player.Name).Distinct().Count(),
                string.Join("; ", game.Transfers.TransferMarket.Pool.GroupBy(s => s.Player.Name).Where(g => g.Count() > 1).Select(g => string.Join(",", g.Select(s => $"{s.Index}:{s.Owner}:{s.Club}:{g.Key}")))));
            var ids = game.Squads.AllPlayers.Select(p => p.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.Empty(game.Squads.ValidatePlayerIdentity());
        }
    }

    /// <summary>
    /// Mehrsaisonprobe (Kader, Geld; 4 Saisonwechsel): passiv bleibt der Markt reiner Pool, aktiv kauft der Manager je Saison
    /// einen Poolspieler und nimmt Gebote an (Gutschrift nach 0x49332). Pool immer 199 Plätze, Markt höchstens 10 Plätze plus
    /// gehaltene, Computerkader nie durch Käufe verkleinert, Identitäten gültig, Sichern/Laden bytegleich.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_PoolMarket(bool active)
    {
        var game = TestGames.Create(13);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var market = game.Transfers.TransferMarket;
        var startSquad = club.Players.ToHashSet();
        int bought = 0, sold = 0;
        for (var change = 0; change < 4; change++)
        {
            var boughtThisSeason = false;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                TestSeason.KeepSquad(game, manager);
                if (manager.Money < 2_000_000)
                    manager.SetMoney(2_000_000);
                Assert.Equal(199, market.Pool.Count);
                Assert.True(market.Listings.Count(l => l.FromPool) <= TransferPoolRules.MarketSlots);
                Assert.All(market.Listings.Where(l => l.FromPool),
                    l => Assert.DoesNotContain(l.Player, game.Clubs.SelectMany(c => c.Players)));
                if (active && game.Seasons.Phase == SeasonPhase.Running)
                {
                    foreach (var bid in market.Bids.Where(b => b.Listing.Seller == manager).ToList())
                    {
                        var before = manager.MoneyThirds;
                        market.RollBid(game, bid); // A731: Höhe fällt erst beim Anklicken
                        var fee = TransferMarket.TransferFeeThirds(bid);
                        if (market.Accept(game, bid) == TransferResult.Accepted)
                        {
                            Assert.Equal(before + fee, manager.MoneyThirds);
                            sold++;
                        }
                    }
                    if (market.Listings.All(l => l.Seller != manager)
                        && club.Players.Where(p => !p.OnLoan && TransferMarket.CanLeave(club, p)).MinBy(p => p.Strength) is { } offer)
                        market.Offer(game, manager, offer);
                    if (!boughtThisSeason && club.Players.Count < TransferMarket.MaxSquad
                        && market.Listings.FirstOrDefault(l => l.FromPool) is { } listing)
                    {
                        var squads = game.Clubs.Where(c => c != club).Sum(c => c.Players.Count);
                        Assert.Equal(TransferResult.Accepted, market.Buy(game, manager, listing, listing.Price * 135 / 100, false));
                        Assert.Equal(squads, game.Clubs.Where(c => c != club).Sum(c => c.Players.Count));
                        bought++;
                        boughtThisSeason = true;
                    }
                }
                game.Continue();
            }
            game.Seasons.StartNextSeason();
            Assert.Empty(game.Squads.ValidatePlayerIdentity());
            // ein vergebener Platz gehört einem Spieler im Managerkader oder einem nach Vertragsende ganz
            // verlorenen Spieler (Pool +0x1A bleibt Manager, FILE46 KJELLBERG).
            Assert.All(market.Pool.Where(s => s.Owner == PoolOwner.Taken),
                s => Assert.True(club.Players.Contains(s.Player) || !game.Squads.AllPlayers.Contains(s.Player), s.Player.Name));
            var saved = SaveGame.Save(game);
            var loaded = SaveGame.Load(saved);
            Assert.True(loaded.Success, loaded.Error);
            Assert.Equal(saved, SaveGame.Save(loaded.Game!));
        }
        if (active)
        {
            Assert.True(bought >= 4, "kein Kauf je Saison");
            Assert.True(sold > 0, "kein Verkauf");
        }
        else
        {
            Assert.Equal(0, bought + sold);
            // Vergeben sind beim passiven Manager genau die Spieler im Kader – Startkader und
            // Junioren vom Saisonende (0x06D7F aus 0x26F20). [ORIGINAL] auch der Startkader steht im
            // Pool (Datei 0x5B0BB–0x5B2BE); vorher nur die Junioren.
            Assert.Equal(club.Players.ToHashSet(),
                market.Pool.Where(s => s.Owner == PoolOwner.Taken && club.Players.Contains(s.Player)).Select(s => s.Player).ToHashSet());
        }
    }
}
