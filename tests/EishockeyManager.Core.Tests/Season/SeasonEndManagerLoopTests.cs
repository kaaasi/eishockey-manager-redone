using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Managerschleife des Saisonendes (em.exe 0x26F20): Poolschleifen je Manager zwischen den Jugendzügen, neue Namen.</summary>
public sealed class SeasonEndManagerLoopTests
{
    private static GameState TwoManagers(int seed)
    {
        var setup = new GameSetup();
        foreach (var club in new[] { 5, 6 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club, StartLeague = League.Bundesliga });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void PlayToSeasonOver(GameState game, bool active)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            foreach (var m in game.Managers)
            {
                m.SetMoney(Math.Max(m.Money, 5_000_000));
                if (active)
                    TestSeason.KeepSquad(game, m, extendExpired: true);
            }
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    /// <summary>
    /// [ORIGINAL] Altern und Laufzeit − 1 (Datei 0x274A7, 0x27500) laufen nur im Zug von Manager 0, nach dessen Jugend und vor der von
    /// Manager 1: Ein Junior von Manager 0 ist nach dem Wechsel 19–22 mit Laufzeit 1–2, einer von Manager 1 noch 18–21 mit Laufzeit
    /// 2–3. Vorher alterten beide. Mehrsaisonprobe über vier Wechsel, passiv und aktiv.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void YouthOfLaterManagers_IsNeitherAgedNorCountedDown(bool active)
    {
        var joined = new int[2];
        foreach (var seed in Enumerable.Range(1, 6))
        {
            var game = TwoManagers(seed);
            for (var change = 0; change < 4; change++)
            {
                HashSet<Player> before = [];
                using (SeasonEndArrange.Before(g => before = [.. g.Clubs.SelectMany(c => c.Players), .. g.Transfers.TransferMarket.Listings.Select(l => l.Player)]))
                    PlayToSeasonOver(game, active);
                // Vor der ersten Poolschleife steht die Jugend von Manager 0 schon im Kader, die von Manager 1 noch nicht.
                var late = game.Clubs[6].Players.Where(p => !before.Contains(p)).ToList();
                Assert.DoesNotContain(game.Clubs[5].Players, p => !before.Contains(p));
                var count = game.Seasons.History[^1].Managers.ToDictionary(m => m.Manager, m => m.Events.Count(e => e == SeasonEvent.YouthJoined));
                Assert.Equal(count.GetValueOrDefault(1), late.Count);
                Assert.All(late, p =>
                {
                    Assert.InRange(p.Age, PlayerFactory.ScoutedMinAge, PlayerFactory.ScoutedMaxAge);
                    Assert.InRange(p.ContractYears, 2, 3);
                });
                joined[0] += count.GetValueOrDefault(0);
                joined[1] += late.Count;
                var ages = late.Select(p => p.Age).ToArray();
                game.Seasons.StartNextSeason();
                Assert.Equal(ages, late.Select(p => p.Age));
            }
        }
        Assert.All(joined, n => Assert.True(n > 0, "keine Jugend in der Probe"));
    }

    /// <summary>
    /// [ORIGINAL] Die Rückkehr vom Markt legt den Platz mit 0x42CB1 an (Datei 0x2758B): random(80, 120) und vier Züge 0x4907A; die
    /// Kopie des Markt-Platzes (Datei 0x275D2) lässt Belastung und Tendenz des Spielers stehen. Vorher zog das Remake nichts.
    /// </summary>
    [Fact]
    public void ReturnFromMarket_DrawsNewSlot_KeepsValues()
    {
        var game = TwoManagers(3);
        var club = game.Clubs[5];
        var p = club.Players.First(x => x.Role == PlayerRole.Defender && !x.OnLoan && TransferMarket.CanLeave(club, x));
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.Managers[0], p));
        game.Transfers.TransferMarket.Unlist(game.Transfers.TransferMarket.ListingOf(p)!, game);
        var values = (p.Strain, p.TrendScore, p.TrendControl);
        var twin = OriginalRandom.FromState(game.OriginalRandom.Capture());

        club.WritablePlayers.Remove(p);
        game.Transfers.TransferMarket.ReturnListedPlayer(game, club, p);

        SquadSlotRules.Roll(twin);
        Assert.Equal(twin.Capture(), game.OriginalRandom.Capture());
        Assert.Contains(p, club.Players);
        Assert.Equal(values, (p.Strain, p.TrendScore, p.TrendControl));
    }

    /// <summary>
    /// [ABWEICHUNG] Rückkehr vom Markt oder aus der Leihe zu Manager 1: Das Original löscht +0x0C (Leihe) und die Ruhestandsmeldung
    /// +0x18 &amp; 0x80 im Satz von Manager 0 (0xA70E zurückgestellt, Datei 0x27630–0x27665). Im Spiel trifft es den Rückkehrer; die
    /// Spieler von Manager 0 behalten ihre Meldung.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReturnToSecondManager_ClearsNoticeOfReturningPlayer_NotOfFirstManager(bool loan)
    {
        var game = TwoManagers(3);
        var (first, second) = (game.Clubs[5], game.Clubs[6]);
        Player p = null!;
        List<Player> announced = [];
        using (SeasonEndArrange.Before(g =>
        {
            p = second.Players.First(x => x.Role == PlayerRole.Defender && x.Loan is null && TransferMarket.CanLeave(second, x));
            if (loan)
            {
                var agreement = new PlayerLoan(second, 3, p.MonthlySalary, Insured: false);
                second.RemovePlayer(p);
                PlayerFactory.Join(first, p, 3, loan: true, agreement, managerSquad: true);
            }
            else
                Assert.Equal(TransferResult.Accepted, g.Transfers.TransferMarket.Offer(g, g.Managers[1], p));
            announced = first.Players.Where(x => x != p && x.InjuredGames != PlayerInjuries.Permanent && x.Loan is null).ToList();
            foreach (var x in announced.Append(p))
                (x.ContractYears, x.Notice) = (3, ContractNotice.Retiring);
        }))
            PlayToSeasonOver(game, active: true);

        Assert.Contains(p, second.Players);
        Assert.DoesNotContain(p, first.Players);
        Assert.False(p.OnLoan);
        Assert.Equal((2, ContractNotice.None), (p.ContractYears, p.Notice));
        Assert.NotEmpty(announced);
        Assert.All(announced, x => Assert.Equal((2, ContractNotice.Retiring), (x.ContractYears, x.Notice)));
    }

    /// <summary>
    /// [ORIGINAL] Rückkehr in Poolfolge: Die erste Poolschleife (Datei 0x2743B–0x27674) geht die Poolplätze der Reihe nach durch, Leihen
    /// und eigene Spieler vom Markt gemischt. Unter Spielern gleicher Art steht deshalb der kleinere Poolplatz vorn, gleich in welcher
    /// Folge sie abgegeben wurden.
    /// </summary>
    [Fact]
    public void ReturnFromLoanAndMarket_SameRole_InPoolOrder()
    {
        var game = TwoManagers(3);
        var (first, second) = (game.Clubs[5], game.Clubs[6]);
        List<Player> away = [];
        using (SeasonEndArrange.Before(g =>
        {
            away = [.. first.Players.Where(p => p.Role == PlayerRole.Forward && p.Loan is null && p.InjuredGames == 0
                    && g.Transfers.TransferMarket.PoolIndexOf(p) is > 0 and < 1000 && TransferMarket.CanLeave(first, p))
                .OrderByDescending(p => g.Transfers.TransferMarket.PoolIndexOf(p)).Take(3)];
            Assert.Equal(3, away.Count);
            // Der größte Poolplatz als Leihe, die anderen in fallender Folge auf dem Markt: ohne Sortieren kehrten sie umgekehrt zurück.
            var loan = away[0];
            var agreement = new PlayerLoan(first, 3, loan.MonthlySalary, Insured: false);
            first.RemovePlayer(loan);
            PlayerFactory.Join(second, loan, 3, loan: true, agreement, managerSquad: true);
            foreach (var p in away.Skip(1))
                Assert.Equal(TransferResult.Accepted, g.Transfers.TransferMarket.Offer(g, g.Managers[0], p));
            foreach (var p in away)
                (p.Age, p.ContractYears, p.Notice) = (25, 3, ContractNotice.None);
        }))
            PlayToSeasonOver(game, active: true);

        Assert.Equal(Enumerable.Reverse(away).Select(p => p.Name), first.Players.Where(away.Contains).Select(p => p.Name));
    }

    /// <summary>
    /// [ORIGINAL] Platz 179 liegt in beiden Runden von 0x5ACA0: Art 0 geht über 179 … 199, Art 1 über 1 … 179 (DGROUP 0x55F4: Ende 180
    /// ausschließend, Datei 0x5AF25–0x5AF2C). Die zweite Runde überschreibt den Ländernamen, ein freier Platz trägt danach also Name und
    /// Verein der Bundesliga oder 2. Liga (FILE16A → FILE17: DALPIAZ, Verein 52 → STORZ, Verein 2).
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void PoolNames_LastLeagueSlot_NamedFromLeagueClub(int seed)
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M5", ClubIndex = 5, StartLeague = League.Bundesliga });
        var game = NewGame.Create(database, setup, seed);
        PlayToSeasonOver(game, active: true);
        var slot = game.Transfers.TransferMarket.Pool[game.Transfers.TransferMarket.PoolLayout.LeagueLast - 1];
        Assert.Equal((179, PoolOwner.Free), (slot.Index, slot.Owner));
        Assert.NotEqual(5, slot.Club);

        game.Seasons.StartNextSeason();

        Assert.NotInRange(slot.Club, NationalTeams.First, NationalTeams.Last);
        Assert.Contains(slot.Player.Name, database.Clubs.Take(NationalTeams.First).SelectMany(c => c.Players).Select(p => p.Name));
        Assert.Empty(game.Squads.ValidatePlayerIdentity());
    }

    /// <summary>
    /// [REMAKE] Neue Namen im Pool (0x5ACA0) über vier Saisonwechsel: Kein Spieler außerhalb des Pools trägt den Namen eines
    /// Poolspielers oder eines anderen, die Computerkader behalten Größe und Besetzung je Art, jeder Spieler hat seine eigene Kennung.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PoolNames_StayUniqueOutsidePool_OverFourSeasons(bool active)
    {
        var game = TwoManagers(4);
        for (var change = 0; change < 4; change++)
        {
            PlayToSeasonOver(game, active);
            var roles = Roles(game);
            // [APPROX] Talente der Kader-KI können Namen schon vorher doppelt tragen (PlayerFactory.TalentName).
            var doubled = Outside(game).GroupBy(p => p.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).SelectMany(g => g)
                .Concat(Outside(game).Where(p => game.Transfers.TransferMarket.Pool.Any(s => s.Player != p && s.Player.Name == p.Name)))
                .ToHashSet<Player>(ReferenceEqualityComparer.Instance);
            game.Seasons.StartNextSeason();
            Assert.Equal(roles, Roles(game));
            var pool = game.Transfers.TransferMarket.Pool.Select(s => s.Player).ToHashSet<Player>(ReferenceEqualityComparer.Instance);
            var names = pool.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            var outside = Outside(game).Where(p => !doubled.Contains(p)).ToList();
            Assert.All(outside, p => Assert.DoesNotContain(p.Name, names));
            Assert.Equal(outside.Count, outside.Select(p => p.Name).Distinct(StringComparer.Ordinal).Count());
            Assert.Empty(game.Squads.ValidatePlayerIdentity());
        }

        static List<Player> Outside(GameState g) =>
            [.. g.Clubs.SelectMany(c => c.Players).Concat(g.Transfers.TransferMarket.FreeAgents)
                .Where(p => !g.Transfers.TransferMarket.Pool.Any(s => ReferenceEquals(s.Player, p)))];

        static List<(int, PlayerRole, int)> Roles(GameState g) =>
            [.. g.Clubs.Where(c => c.Index is not (5 or 6)).SelectMany(c => c.Players.GroupBy(p => p.Role)
                .OrderBy(r => r.Key).Select(r => (c.Index, r.Key, r.Count())))];
    }
}
