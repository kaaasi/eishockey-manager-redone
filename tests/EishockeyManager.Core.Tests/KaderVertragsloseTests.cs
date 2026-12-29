using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// („wie im Original“): Ein Spieler, dessen Vertrag in einem Managerverein
/// endet, kommt nicht auf die Transferliste. [ORIGINAL] Vertragsende ohne Verlängerung („… kehrt Ihnen den Rücken“, Datei
/// 0x27DE3–0x27E9D) gibt nur den Kaderplatz frei (0x108:0x48 = Datei 0x425B6, schreibt Pool +0x1A nicht); der Listenwechsel
/// 0x494EF zieht nur Poolplätze mit Besitzer 6. Beleg FILE44 → FILE46: KJELLBERG (Pool 196) ist in FILE46 weder im Kader noch auf
/// der Liste, Pool +0x1A bleibt 0 (Manager). Vorher rot: Das Remake setzte solche Spieler beim Saisonwechsel zusätzlich auf die
/// freien der zehn Listenplätze (Preis 0, „verpflichtbar“).
/// Der Spieler ist wie im Original ganz verloren – weder im Kader noch
/// vertragslos (vorher rot: <see cref="TransferMarket.FreeAgents"/> enthielt ihn, Computervereine konnten ihn ziehen); sein
/// Poolplatz bleibt vergeben (Pool +0x1A = Manager, FILE46 KJELLBERG Pool 196).
/// </summary>
public class KaderVertragsloseTests
{
    private static GameState Import(string file, int seed) => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))), ClubDatabase.Load(TestGameData.Load()), seed);

    private static void PlayToSeasonOver(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    private static void AssertNoFreeAgentListed(GameState game)
    {
        Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => l.IsFreeAgent);
        var free = game.Transfers.TransferMarket.FreeAgents.ToHashSet();
        Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => free.Contains(l.Player));
    }

    /// <summary>
    /// Regressionstest R204 (synthetisch): Vertragsende im Managerkader → vertragslos, aber weder beim Saisonstart noch über den
    /// Listenwechsel auf der Liste, also für keinen Manager verpflichtbar.
    /// </summary>
    [Fact]
    public void ExpiredContractInManagedClub_NotOnTransferList()
    {
        var game = TestGames.Create();
        LifecycleRegressionTests.FinishSeason(game);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var player = club.Players.First(p => p.Role == PlayerRole.Forward);
        player.SetContractYears(0); // am Saisonende heruntergezählt, Verhandlung steht an
        game.Seasons.StartNextSeason();
        Assert.DoesNotContain(player, club.Players);
        AssertLost(game, player);
        AssertNoFreeAgentListed(game);
        for (var i = 0; i < 50; i++)
        {
            game.Transfers.TransferMarket.ChangeList(game, game.OriginalRandom);
            Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => l.Player == player);
            Assert.All(game.Transfers.TransferMarket.Listings, l => Assert.True(l.FromPool || l.Seller is not null, l.Player.Name));
        }
        // Auch die Kader-KI der Computervereine findet ihn nicht mehr.
        for (var i = 0; i < 4; i++)
        {
            LifecycleRegressionTests.FinishSeason(game);
            game.Seasons.StartNextSeason();
        }
        AssertLost(game, player);
    }

    /// <summary>weder in einem Kader noch vertragslos, im Ruhestand oder sonst im Spiel.</summary>
    private static void AssertLost(GameState game, Player player)
    {
        Assert.DoesNotContain(player, game.Transfers.TransferMarket.FreeAgents);
        Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(player));
        Assert.DoesNotContain(player, game.Transfers.RetiredPlayers);
        Assert.DoesNotContain(player, game.Squads.AllPlayers);
    }

    /// <summary>
    /// Regressionstest R204 am Original-Stand FILE44 (14.04.1994) → FILE46 (10.09.1994): Nach dem Saisonwechsel mit „Abbruch“ in
    /// der Verhandlung (KJELLBERG geht, Bild <c>file46_4</c>) ist die Liste genau die von FILE46 – kein Vertragsloser darauf.
    /// </summary>
    /// <remarks>
    /// Saatunabhängig (beim Nachziehen von <c>main</c>, Nutzer wie N2 in
    /// <c>MainPathDayTests.File44_SeasonChange_KeepsListLikeFile46</c>): Geprüft wird der Saisonwechsel ohne Tag 0.
    /// Tag 0 würfelt den Listenwechsel ([ORIGINAL] Datei 0x54E65); ob der Wurf bei Saat 4711 trifft, hängt am Verbrauch des
    /// Zufallsstroms und ist nicht Teil von R204. „Abbruch“ wie in der Oberfläche über <see cref="TransferModule.CancelRenewal"/>.
    /// </remarks>
    [GameDataFact]
    public void File44_SeasonChange_ListEqualsFile46_WithoutFreeAgents()
    {
        var game = Import("FILE44.HOK", 4711);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeasonWithRenewals();
        foreach (var manager in game.Managers)
            foreach (var p in game.Transfers.PendingRenewals(manager).ToList())
                game.Transfers.CancelRenewal(manager, p);
        Assert.Equal(0, game.CurrentDay);
        var expected = Import("FILE46.HOK", 4711).Transfers.TransferMarket.Listings.Select(l => l.Player.Name).Order().ToList();
        Assert.Equal(expected, game.Transfers.TransferMarket.Listings.Select(l => l.Player.Name).Order());
        Assert.DoesNotContain(club.Players, p => p.Name == "KJELLBERG");
        AssertNoFreeAgentListed(game);
    }

    /// <summary>
    /// Regressionstest am Original-Stand FILE44 → FILE46: KJELLBERG ist nach dem Saisonwechsel ganz verloren (in FILE46
    /// in keinem Kader, nicht vertragslos), sein Poolplatz 196 bleibt vergeben (Pool +0x1A = 0, Manager) mit Alter wie in FILE46
    /// (32 → 33). Vorher rot: KJELLBERG vertragslos, Platz 196 frei und umbenannt.
    /// </summary>
    [GameDataFact]
    public void File44_SeasonChange_Kjellberg_LostLikeFile46()
    {
        var game = Import("FILE44.HOK", 4711);
        var kjellberg = game.Clubs[game.Managers[0].ClubIndex].Players.Single(p => p.Name == "KJELLBERG");
        var slot = game.Transfers.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, kjellberg));
        Assert.Equal(196, slot.Index);
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();
        AssertLost(game, kjellberg);
        var raw46 = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE46.HOK")));
        var entry = OriginalImport.PoolEntry(raw46, 196);
        Assert.Equal(0, entry[0x1A]); // Besitzer: Manager 0
        Assert.Equal(kjellberg.Name, Encoding.Latin1.GetString(entry[..0x12]).TrimEnd('\0'));
        var file46 = Import("FILE46.HOK", 4711);
        Assert.DoesNotContain(file46.Clubs, c => c.Players.Any(p => p.Name == "KJELLBERG"));
        Assert.DoesNotContain(file46.Transfers.TransferMarket.FreeAgents, p => p.Name == "KJELLBERG");
        Assert.Same(kjellberg, slot.Player);
        Assert.Equal(PoolOwner.Taken, slot.Owner);
        Assert.Equal(entry[0x14], slot.Player.Age);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel ab FILE44, passiv („Abbruch“ in jeder Verhandlung, alle Spieler mit
    /// Vertragsende gehen) und aktiv (alle verlängert). An jedem Spieltag und nach jedem Wechsel steht kein Vertragsloser auf der
    /// Liste; jeder Spieler, der den Managerverein bei Vertragsende verlassen hat, ist ganz verloren und taucht in
    /// keinem Kader wieder auf.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void File44_FourSeasonChanges_FreeAgentsNeverListed(bool active)
    {
        var game = Import("FILE44.HOK", 4711);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        var departed = new HashSet<Player>();
        for (var season = 0; season < 4; season++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                    game.National.AutoNominate();
                game.Continue();
                AssertNoFreeAgentListed(game);
            }
            var before = club.Players.Where(p => p.Loan is null).ToList(); // Leihe vom Markt endet frei (A115, VALLIERE)
            game.Seasons.StartNextSeasonWithRenewals();
            foreach (var p in game.Transfers.PendingRenewals(manager))
            {
                if (active)
                {
                    manager.SetMoney(Math.Max(manager.Money, 100_000_000));
                    game.Transfers.NegotiateRenewal(manager, p, 2, Contracts.DemandAfterYears(game, manager, p, 2) ?? 2 * p.MonthlySalary, false,
                        demandFilled: true);
                }
                else
                    game.Transfers.CancelRenewal(manager, p);
            }
            Assert.Empty(game.Transfers.PendingRenewals(manager));
            game.Seasons.ReturnToFirstActiveManager();
            AssertNoFreeAgentListed(game);
            departed.UnionWith(before.Where(p => !club.Players.Contains(p) && !game.Transfers.RetiredPlayers.Contains(p)));
            foreach (var p in departed)
                AssertLost(game, p);
            var all = game.Squads.AllPlayers.ToList();
            Assert.Equal(all.Count, all.Distinct().Count());
        }
        Assert.Equal(1997, game.Season);
        if (!active)
            Assert.NotEmpty(departed);
    }
}
