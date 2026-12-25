using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// S-K6: Satzfolge je Liga wie die Ligamischung em.exe
/// Datei 0x35EDD – beim Spielstart (0x43A17) und im Saisonwechsel (0x5644E) 55 Tausche je Liga; die Fair-Play-Folge bei
/// Gleichstand (0x2A1E0, A194) geht danach (docs/archiv/analyse/re-runde-12.md, „S-K6“).
/// </summary>
public class SaisonwechselSatzfolgeTests
{
    private static GameState Create(int seed, params int[] clubs)
    {
        var setup = new GameSetup { Duration = GameDuration.Unbegrenzt, EuropeAndWorldCup = true };
        for (var i = 0; i < clubs.Length; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i] });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static int[] Members(GameState game, League league) =>
        game.LeagueClubs(league).Select(c => c.Index).Order().ToArray();

    /// <summary>Bis zum Bildschirm „Saisonende“ (29. April); Konto hoch, Kader gehalten (kein Abbruch durch Geld).</summary>
    private static void PlayToSeasonEnd(GameState game, bool active)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            foreach (var m in game.Managers)
            {
                m.SetMoney(10_000_000);
                TestSeason.KeepSquad(game, m);
            }
            if (active && game.Seasons.Phase == SeasonPhase.Running && !game.RegularSeasonOver)
                TestSeason.PlayMatchDay(game);
            else
                game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    [Fact]
    public void NewGame_EachLeagueSlotsArePermutationOfMembers_NotIndexOrder()
    {
        var game = Create(seed: 3, 5);
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(Members(game, league), game.Seasons.LeagueSlots(league).Order());
        // 55 Tausche: dass alle drei Ligen in Indexfolge bleiben, ist praktisch ausgeschlossen.
        Assert.Contains(Enum.GetValues<League>(), l => !game.Seasons.LeagueSlots(l).SequenceEqual(Members(game, l)));
    }

    [Fact]
    public void Mixing_IsDeterministic_AndDoesNotAdvanceGameRandom()
    {
        var a = Create(seed: 11, 5);
        var b = Create(seed: 11, 5);
        Assert.Equal(a.Seasons.LeagueSlots(League.Oberliga), b.Seasons.LeagueSlots(League.Oberliga));
        Assert.Equal(a.OriginalRandom.Capture(), b.OriginalRandom.Capture());
        // Andere Seeds mischen anders (nicht nur nach den Einstellungen).
        var c = Create(seed: 12, 5);
        Assert.Contains(Enum.GetValues<League>(), l => !a.Seasons.LeagueSlots(l).SequenceEqual(c.Seasons.LeagueSlots(l)));
    }

    [Fact]
    public void FairPlayTie_AtTop_WinnerIsEarlierSlot_NotSmallerIndex()
    {
        // Roter Test für den alten Stand: FairPlayTable sortierte nach Vereinsindex.
        var game = Create(seed: 3, 5);
        var slots = game.Seasons.LeagueSlots(League.Bundesliga);
        foreach (var club in game.LeagueClubs(League.Bundesliga))
            club.SetLeaguePenaltyMinutes(200);
        // Zwei Vereine gleichauf vorn: der mit dem größeren Index steht in der Satzfolge vorn.
        var (first, second) = Enumerable.Range(0, slots.Count).SelectMany(i => Enumerable.Range(i + 1, slots.Count - i - 1), (i, j) => (slots[i], slots[j]))
            .First(p => p.Item1 > p.Item2);
        game.Clubs[first].SetLeaguePenaltyMinutes(50);
        game.Clubs[second].SetLeaguePenaltyMinutes(50);

        Assert.Equal(first, game.Statistics.FairPlayTable(League.Bundesliga)[0].Club.Index);
    }

    [Theory]
    [InlineData(false)] // passiver Manager (Continue)
    [InlineData(true)]  // aktiver Manager (Spieltag für Spieltag)
    public void MultiSeason_SlotsRemixedEachSeasonChange_MembersFollowPromotion(bool active)
    {
        // Mehrsaisonprobe (AGENTS.md §5): 4 Saisonwechsel.
        // Auf- und Abstieg ändern die Folge in jeder Liga ohnehin. Ohne Mischung behalten die Vereine, die in
        // ihrer Liga bleiben, ihre Satzplätze (der Neue übernimmt den Platz seines Partners, 0x36169) und damit ihre
        // Reihenfolge untereinander; erst die 55 Tausche (0x35FD2) ändern sie. Gezählt wird daher nur diese Reihenfolge.
        var game = Create(seed: 21, 5, 30);
        var remixed = 0;
        for (var season = 0; season < 4; season++)
        {
            PlayToSeasonEnd(game, active);
            var before = Enum.GetValues<League>().ToDictionary(l => l, l => game.Seasons.LeagueSlots(l).ToArray());
            // Saisonende-Fenster ist offen: Die laufende Folge bleibt bis StartNextSeason; die der nächsten Saison ist am 29. April
            // schon gebildet (S-K6-a; NextSeasonSlotOrderTests).
            Assert.Equal(before[League.Bundesliga], game.Seasons.LeagueSlots(League.Bundesliga));
            game.Seasons.StartNextSeason();
            foreach (var league in Enum.GetValues<League>())
            {
                var slots = game.Seasons.LeagueSlots(league);
                Assert.Equal(GameState.ClubsPerLeague, slots.Count);
                Assert.Equal(Members(game, league), slots.Order());
                var stayed = before[league].Intersect(slots).ToHashSet();
                Assert.True(stayed.Count >= 2, $"{league}: zu wenige Vereine geblieben");
                if (!slots.Where(stayed.Contains).SequenceEqual(before[league].Where(stayed.Contains)))
                    remixed++;
            }
        }
        Assert.True(remixed >= 10, $"Reihenfolge der gebliebenen Vereine nur {remixed}-mal von 12 neu gemischt");
    }

    [Fact]
    public void SaveAndLoad_KeepsSlots_ByteIdentical()
    {
        var game = Create(seed: 5, 5);
        TestSeason.PlayMatchDay(game);
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes);
        Assert.True(loaded.Success, loaded.Error);
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(game.Seasons.LeagueSlots(league), loaded.Game!.Seasons.LeagueSlots(league));
        Assert.Equal(bytes, SaveGame.Save(loaded.Game!));
    }

    [Fact]
    public void UnusualLeagueSize_AtSeasonChange_SlotsFallBackToIndexOrder()
    {
        // Bei ungewöhnlicher Ligagröße (synthetisch) gilt die Indexfolge, nicht die veraltete Folge der
        // abgelaufenen Saison.
        var game = Create(seed: 3, 5);
        PlayToSeasonEnd(game, active: false);
        var record = game.Seasons.CurrentRecord!;
        var moved = game.LeagueClubs(League.Oberliga).Select(c => c.Index)
            .First(c => c < NewGame.SelectableClubs && record.NextLeague(c, League.Oberliga) == League.Oberliga);
        game.Clubs[moved].SetLeague(League.ZweiteLiga); // 2. Liga 13, Oberliga 11 Vereine
        game.Seasons.StartNextSeason();
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(Members(game, league), game.Seasons.LeagueSlots(league));
    }

    [Fact]
    public void FairPlayTable_IsReadOnly()
    {
        var game = Create(seed: 3, 5);
        TestSeason.PlayMatchDay(game);
        var before = SaveGame.Save(game);
        _ = game.Statistics.FairPlayTable(League.ZweiteLiga);
        _ = game.Seasons.LeagueSlots(League.Oberliga);
        Assert.Equal(before, SaveGame.Save(game));
    }
}
