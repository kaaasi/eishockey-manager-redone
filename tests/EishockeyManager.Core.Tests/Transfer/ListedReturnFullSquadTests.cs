using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A706 – ein eigener Spieler kehrt am Saisonwechsel von der Transferliste in einen Kader mit schon 29 Spielern zurück.
/// [ORIGINAL] Rückkehr Datei 0x27547–0x27665 über 0x42CB1 ohne Prüfung des Besitzes (Pool +0x1D = Managerverein, Datei
/// 0x42CF7–0x42D1C): einsortiert nach Spielerart, die folgenden Plätze rücken bis Platz 29 (Index, 30. Platz des Satzes 0x618 /
/// 0x34) nach. DOSBox-Beleg A706B → A706BN: BURKHARD auf Platz 14, SOLBACH auf dem 30. Platz, die Aufstellung zeigt 30 Zeilen.
/// </summary>
public class ListedReturnFullSquadTests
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

    /// <summary>Füllt den Kader mit Stürmern (stehen hinter jedem Verteidiger) bis <paramref name="count"/>.</summary>
    private static void FillSquad(GameState game, Club club, int count)
    {
        var random = OriginalRandom.FromSeed(club.Players.Count);
        for (var i = 0; club.Players.Count < count; i++)
        {
            var p = PlayerFactory.CreateTalent(game, $"FUELLER{i}", PlayerRole.Forward, 50, random);
            PlayerFactory.Join(club, p, contractYears: 3, loan: false);
        }
        club.RenumberPlayers();
    }

    private static void RunToSeasonOver(GameState game, Action<GameState>? arrange = null)
    {
        using var before = arrange is null ? null : SeasonEndArrange.Before(arrange);
        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 2000, "Saisonende nicht erreicht");
            game.Continue();
            MessageLog.For(game).Collect(game);
            TestSeason.KeepSquad(game, game.ActiveManager, extendExpired: true);
        }
    }

    [Fact]
    public void FullSquad_ListedPlayerReturns_SortedIn_LastSlotMovesToPlace30()
    {
        var (game, manager, club) = Create();
        var p = ListableDefender(club);
        p.SetContractYears(3);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));
        Player? last = null;
        var at = -1;
        RunToSeasonOver(game, g =>
        {
            TestSeason.KeepSquad(g, manager, extendExpired: true);
            FillSquad(g, club, TransferMarket.MaxSquad);
            last = club.Players[^1];
            at = club.Players.FindIndex(q => q.Role > p.Role);
        });

        game.Seasons.StartNextSeason();

        Assert.Equal(TransferMarket.MaxSquad + 1, club.Players.Count);
        Assert.Same(p, club.Players[at]);
        Assert.Same(last, club.Players[TransferMarket.MaxSquad]);
        Assert.Equal(2, p.ContractYears);
        Assert.Null(game.Transfers.TransferMarket.ListingOf(p));
        Assert.Equal(Enumerable.Range(1, TransferMarket.MaxSquad + 1), club.Players.Select(q => q.Number));
    }

    /// <summary>
    /// Zweiter Rückkehrer bei schon 30 Plätzen: 0x42CB1 verschiebt nur bis Index 29, der Platz dort wird überschrieben.
    /// </summary>
    [Fact]
    public void SquadOf30_SecondReturner_PushesLastPlayerOut()
    {
        // Saat 4: unter 1–12 verlässt bei 2 und 3 am Saisonwechsel ein weiterer Spieler den Kader (Laufbahnende der Poolschleife, Datei
        // 0x27897), dann steht der Kader bei 29. Die Probe hängt an der Saat.
        var (game, manager, club) = Create(seed: 4);
        var first = ListableDefender(club);
        var second = club.Players.First(q => q != first && q.Role == PlayerRole.Defender && !q.OnLoan
                                             && TransferMarket.CanLeave(club, q));
        first.SetContractYears(3);
        second.SetContractYears(3);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, first));
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, second));
        Player[] lastTwo = [];
        RunToSeasonOver(game, g =>
        {
            TestSeason.KeepSquad(g, manager, extendExpired: true);
            FillSquad(g, club, TransferMarket.MaxSquad);
            lastTwo = club.Players.TakeLast(2).ToArray();
        });

        game.Seasons.StartNextSeason();

        Assert.Equal(TransferMarket.MaxSquad + 1, club.Players.Count);
        Assert.Contains(first, club.Players);
        Assert.Contains(second, club.Players);
        Assert.Same(lastTwo[0], club.Players[^1]);
        Assert.DoesNotContain(lastTwo[1], club.Players);
        Assert.Equal(0, lastTwo[1].ContractYears);
        Assert.DoesNotContain(lastTwo[1], game.Clubs.SelectMany(c => c.Players));
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel, passiv und aktiv. Der aktive Manager stellt vor jedem Saisonende
    /// den Fall A706 her (Spieler auf der Liste, Kader 29); der Rückkehrer kommt zu den übrigen hinzu (bis 30 Plätze), ohne
    /// Doppelte, mit Nummern 1 … n, und der nächste Saisonwechsel läuft durch.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_FullSquadWithListedPlayer(bool active)
    {
        var (game, manager, club) = Create(6);
        var reached30 = false;
        for (var season = 0; season < 4; season++)
        {
            Player? listed = null;
            if (active)
            {
                listed = club.Players.FirstOrDefault(p => !p.OnLoan && p.Role != PlayerRole.Goalkeeper
                                                          && TransferMarket.CanLeave(club, p));
                if (listed is not null)
                {
                    listed.SetContractYears(Math.Max(listed.ContractYears, 2));
                    Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, listed));
                }
            }
            var stillListed = false;
            List<Player> before = [];
            using var arrange = SeasonEndArrange.Before(g =>
            {
                TestSeason.KeepSquad(g, manager, extendExpired: true);
                stillListed = listed is not null && g.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Any(l => l.Player == listed);
                if (stillListed)
                    FillSquad(g, club, TransferMarket.MaxSquad);
                before = club.Players.ToList();
            });
            for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
            {
                Assert.True(guard < 2000, "Saisonende nicht erreicht");
                manager.SetMoney(Math.Max(manager.Money, 5_000_000)); // die Probe prüft den Kader, nicht das Konto
                game.Continue();
                MessageLog.For(game).Collect(game);
                TestSeason.KeepSquad(game, manager, extendExpired: true);
                AssertConsistent(game, club);
            }
            game.Seasons.StartNextSeason();
            AssertConsistent(game, club);
            Assert.Empty(game.Transfers.TransferMarket.OwnListingsOutsideSquad(club));
            if (stillListed)
            {
                // Abgänge am Wechsel (Vertragsende, Ruhestand) laufen wie sonst; der Rückkehrer kommt hinzu, keiner geht verloren.
                Assert.Contains(listed!, club.Players);
                Assert.Equal(before.Count(club.Players.Contains) + 1, club.Players.Count);
                Assert.All(before.Where(p => !club.Players.Contains(p)), p => Assert.Equal(0, p.ContractYears));
                reached30 |= club.Players.Count == TransferMarket.MaxSquad + 1;
            }
            Assert.InRange(club.Players.Count, 1, TransferMarket.MaxSquad + 1);
            Assert.False(manager.Dismissed);
        }
        Assert.Equal(active, reached30);
    }

    private static void AssertConsistent(GameState game, Club club)
    {
        var squads = game.Clubs.SelectMany(c => c.Players).ToArray();
        Assert.Equal(squads.Length, squads.Distinct().Count());
        foreach (var l in game.Transfers.TransferMarket.OwnListingsOutsideSquad(club))
            Assert.DoesNotContain(l.Player, squads);
        Assert.Equal(Enumerable.Range(1, club.Players.Count), club.Players.Select(q => q.Number));
    }

    private static GameState Import(string file) =>
        HokCompare.Import(OriginalImportTests.OriginalSave(file + ".HOK"), ClubDatabase.Load(TestGameData.Load()), 1);

    /// <summary>Managerverein von Satz 1 (Manager 1) in A706*.</summary>
    private static Club Augsburg(GameState game) => game.Clubs[game.Managers[1].ClubIndex];

    /// <summary>
    /// Import liest alle 30 Plätze des Satzes: A706BN hat SOLBACH auf Index 29. A706N hat dort nur einen Rest mit Poolindex 0
    /// (kein Spieler, wie FILE77/78 Satz 0 Platz 29).
    /// </summary>
    [GameDataFact]
    public void Import_A706BN_ReadsThirtiethSlot()
    {
        var club = Augsburg(Import("A706BN"));
        Assert.Equal("AUGSBURGER EV", club.Name);
        Assert.Equal(30, club.Players.Count);
        Assert.Equal("BURKHARD", club.Players[14].Name);
        Assert.Equal("SOLBACH", club.Players[29].Name);
        Assert.Equal(Enumerable.Range(1, 30), club.Players.Select(p => p.Number));

        Assert.Equal(29, Augsburg(Import("A706N")).Players.Count);
    }

    /// <summary>HOK-Rundreise mit 30er-Kader: A706BN → Remake → HOK → Remake behält alle 30 Plätze in derselben Folge.</summary>
    [GameDataFact]
    public void RoundTrip_A706BN_KeepsSquadOf30()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = Import("A706BN");
        var names = Augsburg(game).Players.Select(p => p.Name).ToArray();
        Assert.Equal(30, names.Length);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var squad = exported.Block("5DC3");
        Assert.NotEqual(0, squad[0x618 + 29 * OriginalSaveGame.SquadSlotLength + 0x0F]); // Satz 1, Index 29
        var again = GameState.ImportOriginal(exported, database, 1);

        Assert.Equal(names, Augsburg(again).Players.Select(p => p.Name));
    }

    /// <summary>Saisonwechsel A706B → A706BN im Remake: Kader von Augsburg in derselben Folge wie im Original (30 Plätze).</summary>
    [GameDataFact]
    public void SeasonChange_A706B_MatchesOriginalSquadOrder()
    {
        var game = Import("A706B");
        var target = Import("A706BN");

        Assert.Null(HokCompare.PlayTo(game, target));

        Assert.Equal(Augsburg(target).Players.Select(p => p.Name), Augsburg(game).Players.Select(p => p.Name));
    }
}
