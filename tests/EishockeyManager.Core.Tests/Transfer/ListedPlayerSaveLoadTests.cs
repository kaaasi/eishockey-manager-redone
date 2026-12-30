using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Speichern mit gelistetem Spieler sowie Saisonzähler und Heilung gelisteter Spieler.
/// </summary>
public class ListedPlayerSaveLoadTests
{
    private static (GameState Game, Manager Manager, Club Club) Create(int seed = 3)
    {
        var game = TestGames.Create(seed);
        var manager = game.ActiveManager;
        return (game, manager, game.Clubs[manager.ClubIndex]);
    }

    private static Player ListableDefender(Club club)
    {
        Assert.True(club.ApplyAutoLineup());
        return club.Players.First(p => p.Role == PlayerRole.Defender && !p.OnLoan && TransferMarket.CanLeave(club, p));
    }

    private static GameState RoundTrip(GameState game)
    {
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        return loaded.Game!;
    }

    /// <summary>Der Spieler auf dem eigenen Markt-Platz (A380) gehört zum Spielstand; Sichern, Laden, Zurückziehen.</summary>
    [Fact]
    public void ListedOwnPlayer_SaveLoad_ListingKept_WithdrawAfterLoad()
    {
        var (game, manager, club) = Create();
        var p = ListableDefender(club);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));

        Assert.Contains(p, game.Squads.AllPlayers);
        Assert.Same(p, game.Squads.FindPlayer(p.Id));
        Assert.Empty(game.Squads.ValidatePlayerIdentity());

        var loaded = RoundTrip(game);
        var loadedClub = loaded.Clubs[club.Index];
        var own = loaded.Transfers.TransferMarket.OwnListingsOutsideSquad(loadedClub).ToList();
        Assert.Equal(game.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Select(l => l.Player.Id), own.Select(l => l.Player.Id));
        var lp = Assert.Single(own).Player;
        Assert.Same(lp, loaded.Squads.FindPlayer(p.Id));
        Assert.DoesNotContain(lp, loadedClub.Players);
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(loaded)); // Rundreise bytegleich

        Assert.Equal(TransferResult.Accepted, loaded.Transfers.TransferMarket.Withdraw(own[0]));
        Assert.Contains(lp, loadedClub.Players);
        Assert.Empty(loaded.Squads.ValidatePlayerIdentity());
        RoundTrip(loaded);
    }

    /// <summary>
    /// Nicht verkaufte Spieler kehren vor dem Löschen der Saisonzähler zurück. [ORIGINAL] Saisonschleife 0x26F20:
    /// Rückkehr Datei 0x27547–0x27665 in der Satzschleife (bis 0x279ED–0x27A09), Löschen der Zähler der Managersätze ab Datei
    /// 0x27A0C – der Rückkehrer steht dann schon im Kader.
    /// </summary>
    [Fact]
    public void ListedOverSeasonEnd_ReturnsWithSeasonCountersReset_ClubGamesKept()
    {
        var (game, manager, club) = Create();
        var p = ListableDefender(club);
        p.SetContractYears(3);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));
        var forward = p;
        var clubGames = 0;
        using (SeasonEndArrange.Before(g =>
               {
                   Assert.Contains(g.Transfers.TransferMarket.OwnListingsOutsideSquad(club), l => l.Player == p);
                   forward = club.Players.First(q => q.Role == PlayerRole.Forward);
                   foreach (var q in new[] { p, forward })
                       q.With(games: 7, cupGames: 2, goals: 3, penalties2: 4, assists: 5);
                   clubGames = p.ClubGames(CompetitionSlot.League);
               }))
            RunToSeasonOver(game);

        game.Seasons.StartNextSeason();

        Assert.Contains(p, club.Players);
        Assert.Equal((0, 0, 0, 0, 0), (forward.Games, forward.CupGames, forward.Goals, forward.Penalties2, forward.Assists));
        Assert.Equal((0, 0, 0, 0, 0), (p.Games, p.CupGames, p.Goals, p.Penalties2, p.Assists));
        Assert.Equal(clubGames, p.ClubGames(CompetitionSlot.League)); // Spiele beim Verein übertragen, nicht gelöscht
    }

    /// <summary>
    /// (Rand): [ORIGINAL] Tageslauf 0x07169 ruft die Heilung 0x7C12 auch für die Markt-Plätze (Satz 4, DGROUP 0x7623 +
    /// i · 0x34) mit Pool +0x1A = Manager (Datei 0x72A0–0x72CB), danach für die Kaderplätze (Datei 0x7B4E).
    /// </summary>
    [Fact]
    public void ListedOwnPlayer_InjuryHealsLikeSquad()
    {
        var (game, manager, club) = Create();
        var p = ListableDefender(club);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));
        p.SetInjuredGames(2);

        // Heiltag nach dem Zähler 0x3B7 = Tag + 1 (DayCounter), also die
        // Tageslauf-Tage 6, 13 … statt 7, 14 …. Früher über den Heilweg GameState.HealInjuries ohne Aufrufer (K4); jetzt der
        // Tageslauf über die Zeitleiste (DailyRunMarket heilt den Markt-Platz des Managers; der Spieler steht außerhalb des Kaders).
        Assert.DoesNotContain(p, club.Players);
        TestSeason.RunThroughDay(game, 6);
        Assert.True(game.Day < 13, $"Tag {game.Day}");
        Assert.Equal(1, p.InjuredGames);
        TestSeason.RunThroughDay(game, 13);
        Assert.Equal(0, p.InjuredGames);
    }

    /// <summary>
    /// Mehrsaisonprobe mit Speichern und Laden: vier Saisonwechsel, passiv und aktiv (je Saison zwei
    /// Spieler auf die Liste, einer davon zurückgezogen); in jeder Saison mitten in der Saison und am Saisonende sichern und laden.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_WithListedPlayers_SaveAndLoadEachSeason(bool active)
    {
        // Saat 6 wie in OwnPlayerListingTests (bei 5 ist der Markt voll, MarketFull). Die Probe hängt an der Saat.
        var (game, manager, club) = Create(6);
        var index = game.Managers.ToList().IndexOf(manager);
        for (var season = 0; season < 4; season++)
        {
            if (active)
            {
                var candidates = club.Players.Where(p => !p.OnLoan && p.Role != PlayerRole.Goalkeeper
                                                         && TransferMarket.CanLeave(club, p)).Take(2).ToArray();
                foreach (var c in candidates)
                    Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, c));
                if (candidates.Length == 2)
                    Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Withdraw(game.Transfers.TransferMarket.ListingOf(candidates[1])!));
            }
            for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
            {
                Assert.True(guard < 2000, "Saisonende nicht erreicht");
                manager.SetMoney(Math.Max(manager.Money, 5_000_000)); // Sommerpause wie im Original: fünf Monatsabschlüsse ohne Spiele je Sommer; die Probe prüft Markt und Speichern, nicht das Konto – Konto halten, sonst Entlassung nach der Schuldenregel.
                game.Continue();
                MessageLog.For(game).Collect(game);
                TestSeason.KeepSquad(game, manager, extendExpired: true);
                if (guard == 30)
                    (game, manager, club) = Reload(game, index);
            }
            (game, manager, club) = Reload(game, index);
            game.Seasons.StartNextSeason();
            Assert.Empty(game.Transfers.TransferMarket.OwnListingsOutsideSquad(club));
            Assert.Empty(game.Squads.ValidatePlayerIdentity());
            Assert.False(manager.Dismissed);
        }
    }

    /// <summary>
    /// Markt-Teil des Tageslaufs 0x07169 für einen Manager ohne Listenwechsel (Datei 0x07169 ruft 0x494EF nicht auf);
    /// Angebote nur auf die Markt-Plätze dieses Managers.
    /// </summary>
    [Fact]
    public void CatchUpManagerDay_NoListChange_BidsOnlyOnOwnListings()
    {
        var (game, manager, club) = Create();
        var p = ListableDefender(club);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));
        var before = game.Transfers.TransferMarket.Listings.Select(l => l.Player.Id).ToList();

        // Gebote verfallen je Aufruf mit 1/4 (Datei 0x07215–0x0726A); ob nach dem
        // 300. Aufruf gerade eines offen ist, hängt von der Zufallsfolge ab, die Tag 0 vor dem ersten Menü verschiebt. Deshalb
        // „mindestens einmal ein Gebot auf p“ und die Verkäuferprüfung nach jedem Aufruf statt nur am Ende.
        var bidSeen = false;
        for (var day = 0; day < 300; day++)
        {
            game.Transfers.TransferMarket.CatchUpManagerDay(game, manager);
            bidSeen |= game.Transfers.TransferMarket.Bids.Any(b => b.Listing.Player == p);
            Assert.All(game.Transfers.TransferMarket.Bids, b => Assert.Same(manager, b.Listing.Seller));
        }

        Assert.Equal(before, game.Transfers.TransferMarket.Listings.Select(l => l.Player.Id));
        Assert.True(bidSeen, "kein Gebot auf den eigenen Markt-Platz");

        // Gegenprobe: die Zeitleiste wechselt die Liste (Listenwechsel je Managerzug, Datei 0x54E65–0x54E7C).
        Assert.True(TestSeason.RunUntil(game, () => !before.SequenceEqual(game.Transfers.TransferMarket.Listings.Select(l => l.Player.Id))));
    }

    private static (GameState, Manager, Club) Reload(GameState game, int managerIndex)
    {
        var club = game.Clubs[game.Managers[managerIndex].ClubIndex];
        var own = game.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Select(l => l.Player.Id).ToList();
        var loaded = RoundTrip(game);
        var manager = loaded.Managers[managerIndex];
        var loadedClub = loaded.Clubs[manager.ClubIndex];
        Assert.Equal(own, loaded.Transfers.TransferMarket.OwnListingsOutsideSquad(loadedClub).Select(l => l.Player.Id));
        Assert.Empty(loaded.Squads.ValidatePlayerIdentity());
        return (loaded, manager, loadedClub);
    }

    private static void RunToSeasonOver(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 2000, "Saisonende nicht erreicht");
            game.Continue();
            MessageLog.For(game).Collect(game);
            TestSeason.KeepSquad(game, game.ActiveManager, extendExpired: true);
        }
    }
}
