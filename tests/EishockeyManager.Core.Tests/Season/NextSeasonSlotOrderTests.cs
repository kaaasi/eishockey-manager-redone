using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// S-K6-Rest (docs/archiv/analyse/re-runde-13.md): Die Satzfolge der nächsten Saison
/// entsteht am 29. April vor dem Fenster „Saisonende“ (em.exe Datei 0x5644E vor 0x5645D) und wird gespeichert (Schema 38);
/// die Fair-Play-Prämie wertet die Liga der nächsten Saison in dieser Folge (Datei 0x2A1E0 über DGROUP 0x9746, Datei 0x56409).
/// </summary>
public class NextSeasonSlotOrderTests
{
    private static GameState Create(int seed, params int[] clubs)
    {
        var setup = new GameSetup { Duration = GameDuration.Unbegrenzt, EuropeAndWorldCup = true };
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i], StartLeague = (League)(clubs[0] / 12) }); // U15-a (L13)
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void Hold(GameState game)
    {
        foreach (var m in game.Managers)
        {
            m.SetMoney(10_000_000);
            TestSeason.KeepSquad(game, m);
        }
    }

    /// <summary>Bis zum 14. April (Auf- und Abstieg stehen fest, <see cref="SeasonModule.CurrentRecord"/> gesetzt).</summary>
    private static void PlayToClubSeasonEnd(GameState game, bool active = false)
    {
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 5000, "Ende der Vereinssaison nicht erreicht");
            Hold(game);
            if (active && !game.RegularSeasonOver)
                TestSeason.PlayMatchDay(game);
            else
                game.Continue();
        }
        Assert.Equal(SeasonPhase.ClubSeasonOver, game.Seasons.Phase);
    }

    /// <summary>Vom 14. bis zum 29. April (Saisonende, Prämien).</summary>
    private static void PlayToSeasonEnd(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            Hold(game);
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    private static int[] NextMembers(GameState game, League league) =>
        game.Clubs.Where(c => c.Index < NewGame.SelectableClubs && game.Seasons.CurrentRecord!.NextLeague(c.Index, c.League) == league)
            .Select(c => c.Index).Order().ToArray();

    private static ManagerSeasonResult Result(GameState game, int manager) =>
        game.Seasons.History[^1].Managers.Single(r => r.Manager == manager);

    [Theory]
    [InlineData(false)] // passiver Manager (Continue)
    [InlineData(true)]  // aktiver Manager (Spieltag für Spieltag)
    public void MultiSeason_NextSlotsFormedOn29April_StartNextSeasonAdoptsThemUnchanged(bool active)
    {
        // Roter Test für den alten Stand: Die Folge entstand erst in StartNextSeason, am 29. April gab es keine.
        // Mehrsaisonprobe (AGENTS.md §5): 4 Saisonwechsel.
        var game = Create(seed: 21, 5, 30);
        for (var season = 0; season < 4; season++)
        {
            PlayToClubSeasonEnd(game, active);
            foreach (var league in Enum.GetValues<League>())
                Assert.Empty(game.Seasons.NextLeagueSlots(league)); // vor dem 29. April keine Folge der nächsten Saison
            PlayToSeasonEnd(game);
            var next = Enum.GetValues<League>().ToDictionary(l => l, l => game.Seasons.NextLeagueSlots(l).ToArray());
            foreach (var league in Enum.GetValues<League>())
            {
                Assert.Equal(GameState.ClubsPerLeague, next[league].Length);
                Assert.Equal(NextMembers(game, league), next[league].Order());
            }
            // Zufall zwischen 29. April und Saisonstart; ohne Übernahme der Folge würde sie neu gemischt (anderer Seed).
            game.OriginalRandom.Next(30_000);
            var random = game.OriginalRandom.Capture();
            game.Seasons.StartNextSeason();
            foreach (var league in Enum.GetValues<League>())
            {
                Assert.Equal(next[league], game.Seasons.LeagueSlots(league));
                Assert.Empty(game.Seasons.NextLeagueSlots(league));
            }
            Assert.NotEqual(random, game.OriginalRandom.Capture()); // Spielpläne ziehen weiter Zufall, die Mischung nicht (siehe unten)
        }
    }

    /// <summary>
    /// Die Bildung am 29. April zieht ihre Tausche aus lrandom: genau 3 · 55 · 2 Würfe lrandom(b, b + 11), rand bleibt.
    /// [ORIGINAL] Datei 0x36013/0x3602E (lrandom 0xBFD5): zwei Würfe je Tausch, 55 Tausche je Liga (Datei 0x35FD2), aufgerufen am
    /// 29. April bei Datei 0x5644E. Rückschaltprobe: Würfe aus rand (vorher) + dieser Test → rot.
    /// </summary>
    [Fact]
    public void Preparing_NextSlots_DrawsTheSwapsFromLRandom()
    {
        var game = Create(seed: 9, 5);
        PlayToSeasonEnd(game);
        var before = game.OriginalRandom.Capture();
        var prepare = typeof(SeasonModule).GetMethod("PrepareNextLeagueSlots",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var record = game.Seasons.History[^1];
        prepare.Invoke(game.Seasons, [record]);
        var expected = new LRandom(before.LRandom);
        for (var league = 0; league < 3; league++)
            for (var n = 0; n < 2 * SeasonModule.LeagueSlotSwaps; n++)
                expected.Next(league * GameState.ClubsPerLeague, league * GameState.ClubsPerLeague + GameState.ClubsPerLeague - 1);
        Assert.Equal(before with { LRandom = expected.State }, game.OriginalRandom.Capture());
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(GameState.ClubsPerLeague, game.Seasons.NextLeagueSlots(league).Count);
    }

    /// <summary>
    /// Hauptrunde mit Siegen von <paramref name="club"/>, Aufstiegsrunde Bundesliga/2. Liga mit ihm vorn, bis 14. April
    /// (Aufbau wie SaisonwechselAustauschStandTests). Nur Testaufbau.
    /// </summary>
    private static void PlayToClubSeasonEndPromoting(GameState game, int club)
    {
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 2000, "Ende der Vereinssaison nicht erreicht");
            Hold(game);
            if (game.RegularSeasonOver)
                game.Continue();
            else
                TestSeason.PlayMatchDay(game);
            for (var i = 0; i < game.Cups.Results.Count; i++)
                if (game.Cups.Results[i] is var r && r.Involves(club))
                    game.Cups.WritableResults[i] = r.Home == club ? r with { HomeGoals = 9, AwayGoals = 0 } : r with { HomeGoals = 0, AwayGoals = 9 };
            foreach (var group in game.Seasons.RelegationGroups.Where(g => g.Upper == League.Bundesliga))
                for (var i = 0; i < group.Results.Count; i++)
                    if (group.Results[i] is var r && r.Involves(club))
                        group.WritableResults[i] = r.Home == club ? r with { HomeGoals = 9, AwayGoals = 0 } : r with { HomeGoals = 0, AwayGoals = 9 };
        }
        Assert.Equal(SeasonPhase.ClubSeasonOver, game.Seasons.Phase);
    }

    [Theory]
    [InlineData(true)]  // Bundesliga hat einen Verein mit weniger Minuten → keine Prämie (alter Stand: Prämie)
    [InlineData(false)] // alte 2. Liga hat einen Verein mit weniger Minuten → Prämie (alter Stand: keine)
    public void FairPlay_Promoted_ComparedWithNewLeague_NotOldLeague(bool betterInBundesliga)
    {
        const int club = 12, manager = 0;
        var game = Create(seed: 4, club);
        PlayToClubSeasonEndPromoting(game, club);
        var record = game.Seasons.CurrentRecord!;
        Assert.Equal(League.Bundesliga, record.NextLeague(club, League.ZweiteLiga)); // Vorbedingung Testaufbau
        foreach (var c in game.Clubs)
            c.SetLeaguePenaltyMinutes(50);
        game.Clubs[club].SetLeaguePenaltyMinutes(20);
        var other = betterInBundesliga
            ? game.LeagueClubs(League.Bundesliga).First(c => record.NextLeague(c.Index, c.League) == League.Bundesliga)
            : game.LeagueClubs(League.ZweiteLiga).First(c => c.Index != club && record.NextLeague(c.Index, c.League) == League.ZweiteLiga);
        other.SetLeaguePenaltyMinutes(10);

        PlayToSeasonEnd(game);

        Assert.Equal(betterInBundesliga ? other.Index : club, game.Seasons.FairPlayPremiumWinner(record, club));
        Assert.Equal(!betterInBundesliga, Result(game, manager).Events.Contains(SeasonEvent.FairPlay));
        Assert.Contains(SeasonEvent.Promotion, Result(game, manager).Events);
    }

    /// <summary>Bis 14. April; der Verein gewinnt jedes zweite Spiel (Mittelfeld: weder Aufstiegsrunde noch Austausch). Nur Testaufbau.</summary>
    private static void PlayToClubSeasonEndMidTable(GameState game, int club)
    {
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 2000, "Ende der Vereinssaison nicht erreicht");
            Hold(game);
            if (game.RegularSeasonOver)
                game.Continue();
            else
                TestSeason.PlayMatchDay(game);
            var n = 0;
            for (var i = 0; i < game.Cups.Results.Count; i++)
                if (game.Cups.Results[i] is var r && r.Involves(club))
                    game.Cups.WritableResults[i] = (r.Home == club) == (n++ % 2 == 0)
                        ? r with { HomeGoals = 5, AwayGoals = 0 }
                        : r with { HomeGoals = 0, AwayGoals = 5 };
        }
        Assert.Equal(SeasonPhase.ClubSeasonOver, game.Seasons.Phase);
    }

    [Fact]
    public void FairPlay_OberligaManagerWithZeroMinutes_WinsOnlyIfSlotBeforeBothNewcomers()
    {
        // Nachrücker aus den ligalosen Vereinen haben immer 0 Minuten (re-runde-13.md, S-K6-c). Alter Stand: Der einzige
        // Verein mit 0 Minuten der alten Oberliga bekam die Prämie immer.
        var outcomes = new HashSet<bool>();
        for (var seed = 1; seed < 40 && outcomes.Count < 2; seed++)
        {
            var game = Create(seed, 26);
            PlayToClubSeasonEndMidTable(game, 26);
            var record = game.Seasons.CurrentRecord!;
            // Nur ein Verein, der regulär in der Oberliga bleibt (nicht als Letzter gehalten, SeasonFlow.Oberliga.cs).
            if (record.NextLeague(26, League.Oberliga) != League.Oberliga || record.PromotedInto[League.Oberliga].Contains(26))
                continue;
            foreach (var c in game.Clubs)
                c.SetLeaguePenaltyMinutes(c.League is null ? 0 : 30); // ligalose Vereine spielen keine Liga
            game.Clubs[26].SetLeaguePenaltyMinutes(0);
            Assert.All(record.PromotedInto[League.Oberliga], c => Assert.Equal(0, game.Clubs[c].LeaguePenaltyMinutes));

            PlayToSeasonEnd(game);

            var slots = game.Seasons.NextLeagueSlots(League.Oberliga).ToList();
            var first = slots.IndexOf(26) < record.PromotedInto[League.Oberliga].Min(slots.IndexOf);
            Assert.Equal(first, Result(game, 0).Events.Contains(SeasonEvent.FairPlay));
            outcomes.Add(first);
        }
        Assert.Equal(2, outcomes.Count); // beide Fälle kamen vor
    }

    [Fact]
    public void SaveAndLoad_InSeasonOver_KeepsNextSlots_ByteIdentical_SameSeasonAfterwards()
    {
        var game = Create(seed: 5, 5);
        PlayToSeasonEnd(game);
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes);
        Assert.True(loaded.Success, loaded.Error);
        var copy = loaded.Game!;
        Assert.Equal(bytes, SaveGame.Save(copy));
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(game.Seasons.NextLeagueSlots(league), copy.Seasons.NextLeagueSlots(league));
        game.Seasons.StartNextSeason();
        copy.Seasons.StartNextSeason();
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(game.Seasons.LeagueSlots(league), copy.Seasons.LeagueSlots(league));
    }

    [Fact]
    public void NextLeagueSlots_AndFairPlayWinner_AreReadOnly()
    {
        var game = Create(seed: 3, 5);
        PlayToSeasonEnd(game);
        var before = SaveGame.Save(game);
        _ = game.Seasons.NextLeagueSlots(League.Oberliga);
        _ = game.Seasons.FairPlayPremiumWinner(game.Seasons.CurrentRecord!, 5);
        Assert.Equal(before, SaveGame.Save(game));
    }
}
