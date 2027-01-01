using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Gegentore zählen im Wert eines Torhüters nicht mit ([ABWEICHUNG], <see cref="PlayerValueRule"/>): Preis und Gehalt sind an jeder Stelle, die mit
/// <see cref="PlayerValue"/> rechnet, mit 0 und mit 70 Gegentoren gleich. Das Original (Datei 0x49DA9) liest dort +0x03 wie die Tore eines Feldspielers.
/// </summary>
public class TorhueterwertTests
{
    private const int Many = 70;

    private static readonly SlotStart Start = new(100, 49, 0);

    private static (GameState Game, Manager Manager, Club Club, Player Goalie) Squad(int seed = 5)
    {
        var game = TestGames.Create(seed);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        return (game, manager, club, club.Players.First(p => p.Role == PlayerRole.Goalkeeper));
    }

    /// <summary>Wert der Rechnung mit 0 und mit 70 Gegentoren; jeder Zufall beginnt gleich.</summary>
    private static void AssertSame<T>(Player goalie, Func<T> value)
    {
        goalie.With(goalsAgainst: 0);
        var none = value();
        goalie.With(goalsAgainst: Many);
        Assert.Equal(none, value());
    }

    [Fact]
    public void Kader_PreisUndGehalt()
    {
        var (game, manager, club, goalie) = Squad();
        AssertSame(goalie, () => game.Squads.PlayerValueOf(goalie, club, PlayerValueKind.Price, OriginalRandom.FromSeed(1), manager.Level));
        AssertSame(goalie, () => game.Squads.SalaryValueOf(goalie, club, manager.Level));
        AssertSame(goalie, () => Contracts.ValueSalary(game, manager, goalie));
        AssertSame(goalie, () => Contracts.ValuePrice(game, manager, goalie));
        AssertSame(goalie, () => game.Transfers.RenewalSalaryThirds(manager, goalie));
        AssertSame(goalie, () => TransferMarket.Price(goalie));
        AssertSame(goalie, () => game.Squads.ListPrice(goalie)); // Anbieten auf der Transferliste
        var bidder = game.Clubs.First(c => c != club);
        AssertSame(goalie, () => game.Squads.PriceWithOffer(goalie, club, bidder, OriginalRandom.FromSeed(1))); // Gebot eines Computervereins
    }

    /// <summary>Neuer Kaderplatz: Listenwechsel, Kauf vom Computermarkt und von einem Manager, Leihe.</summary>
    [Fact]
    public void NeuerPlatzUndLeihe()
    {
        var (game, manager, club, goalie) = Squad();
        AssertSame(goalie, () => Contracts.LoanSalary(game, manager, goalie, Start, OriginalRandom.FromSeed(4)));
        foreach (var seller in new[] { null, manager })
        {
            var listing = new TransferListing { Player = goalie, From = club, Price = 1000, Seller = seller };
            AssertSame(goalie, () => Contracts.ValueSalary(game, new TransferPurchase(listing, manager, 1000, 1, 0) { NewSlot = Start }));
        }
    }

    /// <summary>
    /// Listenwechsel (Datei 0x494EF): Preis und Gehalt aller neuen Markt-Plätze und der Zufallszustand danach sind gleich, ob die Torhüter des Pools
    /// 0 oder 70 Gegentore tragen.
    /// </summary>
    [Fact]
    public void Markt_Listenwechsel()
    {
        (int Goalies, string Market) Change(int goalsAgainst)
        {
            var game = TestGames.Create(5);
            foreach (var slot in game.Transfers.TransferMarket.Pool.Where(s => s.Player.Role == PlayerRole.Goalkeeper))
                slot.Player.With(goalsAgainst: goalsAgainst);
            for (var i = 0; i < 6; i++)
                game.Transfers.TransferMarket.ChangeList(game, game.OriginalRandom);
            var listings = game.Transfers.TransferMarket.Listings.Where(l => l.FromPool).ToList();
            return (listings.Count(l => l.Player.Role == PlayerRole.Goalkeeper),
                string.Join(";", listings.Select(l => $"{l.Player.Id}:{l.Price}:{l.Player.MonthlySalary}")) + game.OriginalRandom.Capture());
        }

        var none = Change(0);
        Assert.True(none.Goalies > 0, "kein Torhüter auf dem Markt");
        Assert.Equal(none, Change(Many));
    }

    [Fact]
    public void Werbebewertung()
    {
        var (game, manager, club, goalie) = Squad();
        foreach (var p in club.Players.Where(p => p != goalie && p.Role == PlayerRole.Goalkeeper))
            p.With(goalsAgainst: 0);
        AssertSame(goalie, () => SponsorRating.AverageValueScore([game.Squads.PlayerValueOf(goalie, club, PlayerValueKind.Price, OriginalRandom.FromSeed(1), manager.Level)]));
        AssertSame(goalie, () =>
        {
            var random = OriginalRandom.FromSeed(7);
            return (SponsorRating.Compute(game, manager, random), random.Capture());
        });
        AssertSame(goalie, () => HighscoreRules.Inputs(game, 0).Wealth);
    }

    /// <summary>
    /// Vergleich mit dem Original: Mit der Originalformel steigen Preis und Gehalt mit den Gegentoren, auch am neuen Platz. [APPROX] Kauft ein Manager
    /// den Torhüter eines anderen, rechnet der neue Platz mit 0 Gegentoren (<see cref="PlayerValue.NewSlotInputs"/>).
    /// </summary>
    [GameDataFact]
    public void Originalformel_ZaehltGegentore_AusserBeimKaufVomManager()
    {
        var game = Original(true);
        var (buyer, seller) = (game.Managers[0], game.Managers[1]);
        var club = game.Clubs[seller.ClubIndex];
        var goalie = club.Players.First(p => p.Role == PlayerRole.Goalkeeper);
        (int Slot, int Price, int Market, int Manager) Values(int goalsAgainst)
        {
            goalie.With(goalsAgainst: goalsAgainst);
            int Purchase(Manager? from) => Contracts.ValueSalary(game,
                new TransferPurchase(new TransferListing { Player = goalie, From = club, Price = 1000, Seller = from }, buyer, 1000, 1, 0) { NewSlot = Start });
            return (game.Squads.SalaryValueOf(goalie, club, seller.Level),
                game.Squads.PlayerValueOf(goalie, club, PlayerValueKind.Price, OriginalRandom.FromSeed(1), seller.Level), Purchase(null), Purchase(seller));
        }
        var (none, many) = (Values(0), Values(Many));
        Assert.True(many.Slot > none.Slot && many.Price > none.Price && many.Market > none.Market, $"{none} → {many}");
        Assert.Equal(none.Manager, many.Manager);
        Assert.Equal(none.Market, none.Manager);
        AssertSame(goalie, () => Contracts.LoanSalary(game, buyer, goalie, Start, OriginalRandom.FromSeed(4), fromManager: true));
    }

    /// <summary>Die Originalformel gibt es nur über den internen Import: neues Spiel, Import des Spielers und jeder geladene Spielstand zählen nicht mit.</summary>
    [GameDataFact]
    public void Originalformel_ImSpielNichtErreichbar()
    {
        Assert.True(Original(true).ValueRule.CountsGoalsAgainst);
        Assert.False(TestGames.Create(1).ValueRule.CountsGoalsAgainst);
        var import = OriginalImport.TryImport(Bytes(), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 1);
        Assert.False(import.Game!.ValueRule.CountsGoalsAgainst);
        var saved = SaveGame.Save(Original(true));
        var loaded = SaveGame.Load(saved);
        Assert.True(loaded.Success, loaded.Error);
        Assert.False(loaded.Game!.ValueRule.CountsGoalsAgainst);
        Assert.Equal(saved, SaveGame.Save(loaded.Game)); // steht nicht im Spielstand
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiver und aktiver Manager): An jedem Saisonende und nach jedem Wechsel ist der Wert jedes Torhüters der
    /// Managerkader und des Pools der Wert ohne Gegentore, obwohl sie welche tragen; der Spielstand bleibt im Rundlauf gleich.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_WertOhneGegentore(bool active)
    {
        var game = TestGames.Create(4);
        var manager = game.Managers[0];
        var conceded = 0;
        void Check()
        {
            var club = game.Clubs[manager.ClubIndex];
            foreach (var p in club.Players.Concat(game.Transfers.TransferMarket.Pool.Select(s => s.Player)).Where(p => p.Role == PlayerRole.Goalkeeper).Distinct())
                foreach (var kind in new[] { PlayerValueKind.Price, PlayerValueKind.Salary })
                {
                    conceded += p.GoalsAgainst;
                    var without = PlayerValue.Inputs(p, club, null, manager.Level, goalsAgainst: true) with { Goals0 = 0 };
                    Assert.Equal(PlayerValue.Compute(without, kind, PlayerValue.NoDraw), game.Squads.PlayerValueOf(p, club, kind, OriginalRandom.FromSeed(1), manager.Level));
                }
        }
        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                manager.SetMoney(Math.Max(manager.Money, 1_000_000)); // keine Entlassung
                if (active)
                    TestSeason.KeepSquad(game, manager);
                if (game.CurrentDay % 40 == 0)
                    Check();
                game.Continue();
            }
            Check();
            game.Seasons.StartNextSeason();
            Check();
            var saved = SaveGame.Save(game);
            Assert.Equal(saved, SaveGame.Save(SaveGame.Load(saved).Game!));
        }
        Assert.True(conceded > 0, "kein Torhüter mit Gegentoren geprüft");
    }

    private static byte[] Bytes() => File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE94.HOK"));

    private static GameState Original(bool originalValue) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(Bytes()), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 1, originalValue: originalValue);

    /// <summary>Feldspieler unverändert: Die Tore heben Preis und Gehalt wie im Original, die Rechnung liest +0x03.</summary>
    [Fact]
    public void Feldspieler_ToreZaehlenWieImOriginal()
    {
        var (game, manager, club, _) = Squad();
        var forward = club.Players.First(p => p.Role == PlayerRole.Forward);
        int Value(PlayerValueKind kind, int goals)
        {
            forward.With(goals: goals);
            var value = game.Squads.PlayerValueOf(forward, club, kind, OriginalRandom.FromSeed(1), manager.Level);
            Assert.Equal(PlayerValue.Compute(PlayerValue.Inputs(forward, club, null, manager.Level) with { Goals0 = goals }, kind, PlayerValue.NoDraw), value);
            return value;
        }
        Assert.True(Value(PlayerValueKind.Price, Many) > Value(PlayerValueKind.Price, 0));
        Assert.True(Value(PlayerValueKind.Salary, Many) > Value(PlayerValueKind.Salary, 0));
    }
}
