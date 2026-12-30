using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>
/// Neue Spieler der freien Poolplätze am Saisonwechsel (em.exe Datei 0x5ACA0), wo das Remake Fehler des Originals behebt: Herkunft der Namen
/// des Managervereins, vergebene Namen und Zähler am Poolplatz.
/// </summary>
public sealed class SaisonwechselNeueSpielerTests
{
    /// <summary>Neues Spiel mit Originaldatenbank: Modus „nur Weltkugel“ oder Vorgabe.</summary>
    private static GameState NewOriginalGame(bool worldOnly, int club, int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = club, StartLeague = NewGame.DatabaseLeague(club) ?? League.Oberliga });
        if (worldOnly)
            Assert.True(setup.ToggleClubCompetitions());
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed);
        Assert.Equal(worldOnly, game.National.WorldOnly);
        return game;
    }

    /// <summary>Bis nach dem nächsten Saisonwechsel; im Modus „nur Weltkugel“ mit automatisch gewähltem Kader.</summary>
    private static void PlaySeason(GameState game, Action? beforeChange = null)
    {
        var season = game.Season;
        for (var steps = 0; game.Season == season; steps++)
        {
            Assert.True(steps < 1000, "Saisonwechsel nicht erreicht");
            foreach (var manager in game.Managers)
                manager.SetMoney(Math.Max(manager.Money, 10_000_000)); // keine Entlassung
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
            {
                beforeChange?.Invoke();
                game.Seasons.StartNextSeason();
            }
            else
            {
                game.Continue();
                if (game.National.NationalCoach is { Squad.Count: 0 })
                    game.National.AutoNominate();
            }
        }
    }

    private static List<(int Index, string Name)> Names(GameState game) =>
        [.. game.Transfers.TransferMarket.Pool.Select(s => (s.Index, s.Player.Name))];

    /// <summary>
    /// [ABWEICHUNG] Im Modus „nur Weltkugel“ kommen die Namen des Managervereins immer aus dem Kader Deutschlands, auch im nie gesicherten
    /// Spiel; im Original erst, nachdem das Sichern „DEUTSCHLAND“ über den Vereinsnamen geschrieben hat (Datei 0x5B54F–0x5B57F). Rot mit
    /// den Namen des Vereinskaders.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void NurWeltkugel_NieGesichert_NamenAusDemKaderDeutschlands(int club, int seed)
    {
        var game = NewOriginalGame(worldOnly: true, club, seed);
        var before = Names(game);
        var names = game.Transfers.TransferMarket.DatabaseNames;
        var league = Enumerable.Range(0, 24).Where(c => c != club).ToHashSet();
        var elsewhere = names.Where(n => league.Contains(n.Club)).Select(n => n.Name).ToHashSet();
        var germany = names.Where(n => n.Club == NationalTeams.Germany && !elsewhere.Contains(n.Name)).Select(n => n.Name).ToHashSet();
        var own = names.Where(n => n.Club == club && !elsewhere.Contains(n.Name)).Select(n => n.Name).ToHashSet();
        Assert.NotEmpty(germany);
        Assert.NotEmpty(own);

        PlaySeason(game);

        var renamed = Names(game).Except(before).Where(s => s.Index < 179).Select(s => s.Name).ToList();
        Assert.Contains(renamed, germany.Contains);
        Assert.DoesNotContain(renamed, own.Contains);
    }

    /// <summary>Sichern und Ausleiten als HOK vor dem Saisonwechsel ändern die neuen Namen und die Zugfolge nicht.</summary>
    [GameDataFact]
    public void NurWeltkugel_SichernAendertDieNamenNicht()
    {
        var never = NewOriginalGame(worldOnly: true, club: 1, seed: 2);
        var saved = NewOriginalGame(worldOnly: true, club: 1, seed: 2);
        saved = SaveGame.Load(SaveGame.Save(saved)).Game!;
        OriginalExport.Export(saved, OriginalExportTests.RawDatabase());

        PlaySeason(never);
        PlaySeason(saved);

        Assert.Equal(Names(never), Names(saved));
        Assert.Equal(never.OriginalRandom.Capture(), saved.OriginalRandom.Capture());
    }

    private static List<string> Duplicates(GameState game) =>
        [.. game.Transfers.TransferMarket.Pool.GroupBy(s => s.Player.Name).Where(g => g.Count() > 1).Select(g => g.Key)];

    /// <summary>Würfe random(0, 15) der Namensuche (Datei 0x5ADDD–0x5AE07), einer je Versuch.</summary>
    private static int NameTries(DrawLog log) =>
        log.Entries.Count(e => e is { Source: DrawSource.Rand, Low: 0, High: 15 } && e.Scope.StartsWith("Saisonwechsel"));

    /// <summary>
    /// [ABWEICHUNG] Vergebene Namen werden nicht noch einmal gezogen, auch nicht der eines freien Platzes mit dem Satz des Managervereins, den
    /// das Original überspringt, aber nicht sperrt (Datei 0x5AD3C–0x5AD6E, 0x5AE90–0x5AEB3): Mit dem Vergleichsschalter stehen im Modus
    /// „nur Weltkugel“ nach fünf Saisonwechseln Namen doppelt im Pool. Die Zahl der Versuche bleibt klein (kein endloses Ziehen).
    /// </summary>
    [GameDataTheory]
    [InlineData(true, 1, 2, false)]
    [InlineData(true, 1, 2, true)]
    [InlineData(true, 0, 1, false)]
    [InlineData(false, 1, 2, false)]
    [InlineData(false, 14, 5, false)]
    public void Mehrsaison_KeinNameDoppeltImPool(bool worldOnly, int club, int seed, bool original)
    {
        using ComparisonScope? scope = original ? TransferMarket.OriginalPoolNames() : null;
        var game = NewOriginalGame(worldOnly, club, seed);
        Assert.Empty(Duplicates(game));
        var duplicates = 0;
        for (var change = 0; change < 5; change++)
        {
            using var log = Draws.Record();
            PlaySeason(game);
            duplicates += Duplicates(game).Count;
            Assert.InRange(NameTries(log), 1, 1000);
        }
        Assert.Equal(original, duplicates > 0);
    }

    /// <summary>
    /// Dieselbe Regel in allen Modi und mit synthetischer Datenbank: Viele freie Plätze tragen den Satz des Managervereins, ihre Namen bleiben
    /// stehen und sind gesperrt.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void FreiePlaetzeDesManagervereins_SperrenIhreNamen(bool worldOnly, bool original)
    {
        using ComparisonScope? scope = original ? TransferMarket.OriginalPoolNames() : null;
        Assert.Equal(original, TransferMarket.IsOriginalPoolNames);
        var game = GameModeTests.Create(11, flag: !worldOnly, globe: true, 5);
        var market = game.Transfers.TransferMarket;
        var kept = market.Pool.Where(s => s.Index is >= 60 and < 179 && s.Owner == PoolOwner.Free).ToList();
        foreach (var slot in kept)
            slot.Club = 5;
        var names = kept.Select(s => s.Player.Name).ToList();
        // Jeder zweite Name der Datenbank steht schon an einem dieser Plätze, die übrigen reichen für alle anderen.
        var database = (List<PoolDatabaseName>)market.DatabaseNames;
        database.Clear();
        database.AddRange(
            from c in Enumerable.Range(0, NationalTeams.Last + 1)
            from k in Enumerable.Range(0, 25)
            let n = c * 25 + k
            select new PoolDatabaseName { Club = c, Slot = k, Name = n % 2 == 0 ? names[n / 2 % names.Count] : $"NAME {n}" });

        market.StartSeason(game);

        Assert.Equal(names, kept.Select(s => s.Player.Name));
        Assert.Equal(original, Duplicates(game).Count > 0);
    }

    /// <summary>
    /// Gibt es keinen freien Namen mehr, zieht der Wechsel nicht (das Original zöge endlos): Der Platz behält seinen Namen, oder heißt wie ein
    /// namenloser Platz, wenn ihn inzwischen ein früherer Platz trägt.
    /// </summary>
    [Fact]
    public void KeinFreierName_ZiehtNichtEndlos()
    {
        var game = GameModeTests.Create(11, flag: true, globe: true, 5);
        var market = game.Transfers.TransferMarket;
        var goalkeepers = market.Pool.Where(s => s.Index < market.PoolLayout.LeagueRoleStarts.Defenders).ToList();
        foreach (var slot in market.Pool)
            slot.Club = slot.Owner == PoolOwner.Free && goalkeepers.Contains(slot) && slot.Club == 5 ? 0 : slot.Club;
        var free = goalkeepers.Where(s => s.Owner == PoolOwner.Free).ToList();
        Assert.True(free.Count > 2);
        var last = free[^1].Player.Name;
        // Alle ziehbaren Torhüternamen sind der Name des letzten freien Torhüterplatzes.
        var database = (List<PoolDatabaseName>)market.DatabaseNames;
        database.RemoveAll(n => n.Slot < 2);
        database.AddRange(Enumerable.Range(0, 24).Select(c => new PoolDatabaseName { Club = c, Slot = 0, Name = last }));
        var names = free.Select(s => s.Player.Name).ToList();

        using var log = Draws.Record();
        market.StartSeason(game);

        Assert.Empty(Duplicates(game));
        Assert.Equal(last, free[0].Player.Name);
        Assert.Equal(names[1..^1], free[1..^1].Select(s => s.Player.Name));
        Assert.StartsWith("POOLSPIELER ", free[^1].Player.Name);
        Assert.InRange(log.Entries.Count, 1, 20_000);
    }

    /// <summary>
    /// [ABWEICHUNG] Bekommt ein Poolplatz am Saisonwechsel einen neuen Spieler, beginnen Länderspiele (alle Modi), WM-Tore und WM-Vorlagen
    /// bei 0; wer bleibt oder aus einem Computerkader zurückkehrt, behält seine eigenen. Im Original bleiben sie am Platz (0x5ACA0 kopiert nur 0x14 Byte, Datei 0x5AED6–0x5AEFC), im Remake
    /// nur mit dem Vergleichsschalter. Fünf Saisonwechsel; vor jedem trägt jeder Poolspieler eigene Zähler.
    /// </summary>
    [GameDataTheory]
    [InlineData(true, 1, 2, false)]
    [InlineData(true, 1, 2, true)]
    [InlineData(false, 1, 2, false)]
    [InlineData(false, 1, 2, true)]
    public void Mehrsaison_NeuerSpieler_BeginntMitNull(bool worldOnly, int club, int seed, bool original)
    {
        using ComparisonScope? scope = original ? TransferMarket.OriginalSlotCounters() : null;
        Assert.Equal(original, TransferMarket.IsOriginalSlotCounters);
        CheckCounters(NewOriginalGame(worldOnly, club, seed), original);
    }

    /// <summary>
    /// Dasselbe mit synthetischer Datenbank, deren Namen auch in Computerkadern stehen (Tausch statt Neuanlage): Der Rückkehrer ist derselbe
    /// Spieler. Er behält seine Länderspiele und übernimmt keine WM-Tore und -Vorlagen des vorigen Platzinhabers.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void Mehrsaison_RueckkehrerAusComputerkadern_BehaltenIhreLaenderspiele(bool worldOnly, bool original)
    {
        using ComparisonScope? scope = original ? TransferMarket.OriginalSlotCounters() : null;
        var game = GameModeTests.Create(11, flag: !worldOnly, globe: true, 5);
        var database = (List<PoolDatabaseName>)game.Transfers.TransferMarket.DatabaseNames;
        foreach (var club in game.Clubs.Where(c => c.Index < 24 && c.Index != 5))
            foreach (var role in Enum.GetValues<PlayerRole>())
                foreach (var (player, k) in club.Players.Where(p => p.Role == role).Select((p, k) => (p, k)).Take(role == PlayerRole.Goalkeeper ? 2 : 10))
                    database.Add(new PoolDatabaseName
                    {
                        Club = club.Index, Name = player.Name,
                        Slot = k + role switch { PlayerRole.Goalkeeper => 0, PlayerRole.Defender => 2, _ => 12 },
                    });
        CheckCounters(game, original);
    }

    private static void CheckCounters(GameState game, bool original)
    {
        var (changed, kept, returned) = (0, 0, 0);
        for (var change = 0; change < 5; change++)
        {
            List<(PoolSlot Slot, Player Player, int Caps, int Counters)> before = [];
            Dictionary<Player, (int Caps, int Counters)> squads = [];
            PlaySeason(game, () =>
            {
                foreach (var slot in game.Transfers.TransferMarket.Pool)
                {
                    var p = slot.Player;
                    p.SetCaps(slot.Index);
                    if (game.National.WorldOnly) // sonst löscht das Saisonende die Zähler
                        _ = p.Role == PlayerRole.Goalkeeper
                            ? p.With(goals: 0, assists: 0, goalsAgainst: slot.Index, goalieMinutes: slot.Index)
                            : p.With(goals: slot.Index, assists: slot.Index, goalsAgainst: 0, goalieMinutes: 0);
                    before.Add((slot, p, p.Caps, game.National.WorldOnly ? Counters(p) : 0));
                }
                // Kaderspieler außerhalb des Pools: eigene Länderspiele, die an keinem Poolplatz vorkommen.
                var inPool = before.Select(b => b.Player).ToHashSet();
                foreach (var p in game.Clubs.SelectMany(c => c.Players).Where(p => !inPool.Contains(p)))
                {
                    p.SetCaps(1000 + squads.Count);
                    squads.Add(p, (p.Caps, game.National.WorldOnly ? Counters(p) : 0));
                }
            });
            foreach (var (slot, player, caps, counters) in before)
            {
                if (ReferenceEquals(slot.Player, player))
                {
                    Assert.Equal((caps, counters), (player.Caps, Counters(player)));
                    kept++;
                }
                else if (squads.TryGetValue(slot.Player, out var own)) // Rückkehrer aus einem Computerkader
                {
                    Assert.Equal(original ? (caps, counters) : own, (slot.Player.Caps, Counters(slot.Player)));
                    returned++;
                }
                else if (slot.Player.Name != player.Name) // gleicher Name: Laufbahnende mit Neuanlage im selben Platz
                {
                    Assert.Equal(original ? (caps, counters) : (0, 0), (slot.Player.Caps, Counters(slot.Player)));
                    changed++;
                }
            }
            // Wer in einen Computerkader geht, nimmt keine WM-Tore mit.
            var pool = game.Transfers.TransferMarket.Pool.Select(s => s.Player).ToHashSet();
            Assert.All(game.Clubs.SelectMany(c => c.Players).Where(p => !pool.Contains(p)), p => Assert.Equal(0, Counters(p)));
        }
        Assert.True(changed > 100 && kept > 100 && returned > 0, $"Testaufbau: {changed} neu, {kept} geblieben, {returned} zurück");
    }

    private static int Counters(Player p) => p.Games + p.Goals + p.Assists + p.GoalsAgainst + p.GoalieMinutes;
}
