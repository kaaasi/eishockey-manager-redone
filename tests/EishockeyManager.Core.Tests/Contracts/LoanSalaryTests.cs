using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Gehalt geliehener Spieler (A118) und Forderung aus Stärke und Talent nur noch für
/// Computervereine (A120). [ORIGINAL] Leihe Datei 0x477E7 → 0x42CB1 mit Argument 99: +0x28 = Wert(Gehalt) · random(90, 115) / 100
/// (Datei 0x42F11–0x42F65), gesichert Datei 0x4783A, nach der Kopie des Markt-Platzes (0x47907) zurückgeschrieben (0x47929–0x47933).
/// </summary>
public class LoanSalaryTests
{
    private static (GameState Game, Manager Manager, Club Club, TransferListing Listing) Market(int seed)
    {
        var game = TestGames.Create(seed);
        var manager = game.ActiveManager;
        manager.SetMoney(10_000_000);
        var club = game.Clubs[manager.ClubIndex];
        while (club.Players.Count >= TransferMarket.MaxSquad)
            club.WritablePlayers.RemoveAt(club.Players.Count - 1);
        var listing = game.Transfers.TransferMarket.Listings.First(l => !l.IsFreeAgent && l.Seller is null && l.From != club);
        return (game, manager, club, listing);
    }

    /// <summary>
    /// A118: Der geliehene Spieler bekommt Wert(Gehalt) des neuen Kaderplatzes · random(90, 115) / 100, gezogen nach Belastung und
    /// Tendenz des Platzes. Vorher: <see cref="Contracts.Demand"/> (25 · Stärke + 50 · Talent), der Wurf ging verloren.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(21)]
    public void Loan_SalaryIsValueSalaryTimesRandomFactor(int seed)
    {
        var (game, manager, club, listing) = Market(seed);
        var p = listing.Player;
        var fee = listing.LoanFee * 2;
        // Kein Verkäufer-Manager: Vor dem Platz zieht nur die Annahme (TransferRules.Accepts) aus demselben Strom.
        var twin = OriginalRandom.FromState(game.OriginalRandom.Capture());
        Assert.True(TransferRules.Accepts(TransferRules.Thirds(listing.Price), TransferRules.Thirds(fee), true, twin));
        long thirds = NewSlotSalary(game, p, SquadSlotRules.Roll(twin), club, manager);
        Assert.True(thirds > 0);

        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Bid(game, manager, listing, fee, loan: true, out _));

        Assert.True(p.OnLoan);
        var factor = TransferRules.Random16(twin, Contracts.LoanSalaryMinPercent, Contracts.LoanSalaryMaxPercent);
        Assert.Equal((int)Math.Max(Contracts.MinSalary, thirds * factor / 100 / 3), p.MonthlySalary);
    }

    /// <summary>
    /// [ORIGINAL] 0x42CB1 rechnet das Leihgehalt am neuen Kaderplatz, bevor 0x47907 den Markt-Platz darüber kopiert: Spiele beim Verein (+0x1C) und
    /// Strafen (+0x00/+0x01) des Markt-Platzes gehen nicht ein, die Kopie bringt sie danach zurück.
    /// </summary>
    [Fact]
    public void Loan_SalaryIgnoresMarketSlotCounters()
    {
        int Salary(int games, int penalties2, int penalties5)
        {
            var (game, manager, _, listing) = Market(1);
            listing.Player.With(games: games, penalties2: penalties2, penalties5: penalties5);
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Bid(game, manager, listing, listing.LoanFee * 2, loan: true, out _));
            Assert.Equal((penalties2, penalties5), (listing.Player.Penalties2, listing.Player.Penalties5));
            return listing.Player.MonthlySalary;
        }
        Assert.Equal(Salary(0, 0, 0), Salary(40, 3, 4));
    }

    private static int NewSlotSalary(GameState game, Player p, SlotStart start, Club club, Manager manager) =>
        PlayerValue.Compute(PlayerValue.NewSlotInputs(game, p, start, club, manager.Level), PlayerValueKind.Salary, PlayerValue.NoDraw);

    /// <summary>
    /// A118, Formel einzeln: <see cref="Contracts.LoanSalary"/> zieht genau einen Wurf random(90, 115) wie
    /// <see cref="SquadSlotRules.ConsumeLoanSalary"/> und rechnet in Drittel-DM mit 32-Bit-Abschnitt.
    /// </summary>
    [Fact]
    public void LoanSalary_OneDraw_ThirdsTimesFactor()
    {
        var game = TestGames.Create(5);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var p = club.Players.First(x => x.Role == PlayerRole.Defender);
        var start = new SlotStart(100, 62, 0);
        long thirds = NewSlotSalary(game, p, start, club, manager);
        for (var seed = 1; seed <= 40; seed++)
        {
            var random = OriginalRandom.FromSeed(seed);
            var probe = OriginalRandom.FromSeed(seed);
            var factor = TransferRules.Random16(probe, 90, 115);

            var salary = Contracts.LoanSalary(game, manager, p, start, random);

            Assert.Equal((int)Math.Max(Contracts.MinSalary, thirds * factor / 100 / 3), salary);
            Assert.Equal(probe.Capture(), random.Capture());
        }
    }

    /// <summary>
    /// Der Zug am gemeinsamen Strom bleibt wie bisher (Belastung, Tendenz, ein Wurf Leihgehalt, Zuschussfrage): Zwilling aus
    /// <see cref="SquadSlotRules.Roll"/> und <see cref="SquadSlotRules.ConsumeLoanSalary"/> wie in <c>ComputerClubTransferEffectsTests</c>.
    /// </summary>
    [Fact]
    public void Loan_RandomConsumptionUnchanged()
    {
        var (game, manager, _, listing) = Market(3);
        var plain = OriginalRandom.FromState(game.OriginalRandom.Capture());
        var withSalary = OriginalRandom.FromState(game.OriginalRandom.Capture());
        _ = SquadSlotRules.Roll(plain);
        SquadSlotRules.ConsumeLoanSalary(plain);
        var start = SquadSlotRules.Roll(withSalary);
        _ = Contracts.LoanSalary(game, manager, listing.Player, start, withSalary);
        Assert.Equal(plain.Capture(), withSalary.Capture());
    }

    /// <summary>
    /// A120: Kaderplätze der Manager tragen nach Kauf, Leihe und Talentsuche nie <see cref="Contracts.Demand"/>; nur Computervereine
    /// behalten die Forderung ([APPROX], ohne Gehaltsfeld im Original). Mehrere Leihen über Zufallsfolgen: mindestens eine weicht
    /// von der Forderung ab (vorher alle gleich).
    /// </summary>
    [Fact]
    public void Loan_SalaryNotDemand()
    {
        var differs = 0;
        for (var seed = 1; seed <= 12; seed++)
        {
            var (game, manager, _, listing) = Market(seed);
            var p = listing.Player;
            if (game.Transfers.TransferMarket.Bid(game, manager, listing, listing.LoanFee * 2, loan: true, out _) != TransferResult.Accepted)
                continue;
            if (p.MonthlySalary != Contracts.Demand(p))
                differs++;
        }
        Assert.True(differs > 0);
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiv und aktiv): aktiv leiht der Manager je Saison einen Spieler vom Computermarkt; sein
    /// Gehalt liegt in der Spanne Wert(Gehalt) des neuen Platzes · 90…115 % zum Zeitpunkt der Leihe, der Spielstand bleibt im Rundlauf gleich und alle
    /// Manager behalten denselben Level.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_LoanSalaries(bool active)
    {
        var game = TestGames.Create(21);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var market = game.Transfers.TransferMarket;
        var loans = 0;
        for (var change = 0; change < 4; change++)
        {
            var loanedThisSeason = false;
            var loanedPlayers = new List<Player>();
            for (var day = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; day++)
            {
                Assert.True(day < 1000, "Saisonende nicht erreicht");
                TestSeason.KeepSquad(game, manager);
                manager.SetMoney(Math.Max(manager.Money, 5_000_000));
                if (active && !loanedThisSeason && game.Seasons.Phase == SeasonPhase.Running && club.Players.Count < TransferMarket.MaxSquad
                    && market.Listings.FirstOrDefault(l => !l.IsFreeAgent && l.Seller is null && l.From.Index != manager.ClubIndex) is { } listing)
                {
                    var p = listing.Player;
                    // Tendenz des neuen Platzes liegt zwischen 30 und 68; das Gehalt steigt mit ihr.
                    long least = NewSlotSalary(game, p, new SlotStart(100, 30, 0), club, manager), most = NewSlotSalary(game, p, new SlotStart(100, 68, 0), club, manager);
                    if (market.Bid(game, manager, listing, listing.LoanFee * 2, loan: true, out _) == TransferResult.Accepted)
                    {
                        loans++;
                        loanedThisSeason = true;
                        loanedPlayers.Add(p);
                        Assert.InRange(p.MonthlySalary, (int)Math.Max(Contracts.MinSalary, least * 90 / 100 / 3),
                            (int)Math.Max(Contracts.MinSalary, most * 115 / 100 / 3));
                    }
                }
                game.Continue();
            }
            game.Seasons.StartNextSeason();
            Assert.All(game.Managers, m => Assert.Equal(game.Setup.Level, m.Level));
            // Nach Ablauf der Leihe ist der Spieler nicht mehr im Managerkader, nicht mehr verliehen
            // und trägt kein Leihgehalt mehr.
            foreach (var returned in loanedPlayers)
            {
                Assert.DoesNotContain(returned, club.Players);
                Assert.False(returned.OnLoan);
                Assert.Null(returned.Loan);
            }
            var saved = SaveGame.Save(game);
            var loaded = SaveGame.Load(saved);
            Assert.True(loaded.Success, loaded.Error);
            Assert.Equal(saved, SaveGame.Save(loaded.Game!));
        }
        if (active)
            Assert.True(loans >= 3, $"nur {loans} Leihen");
        else
            Assert.Equal(0, loans);
    }
}
