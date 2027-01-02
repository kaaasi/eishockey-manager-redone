using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Weg eines Termins (<see cref="MatchEngine.PlayDate"/>). [ORIGINAL] 0x36B5D sammelt nach der Vorbereitung aller Paarungen die Merker DGROUP
/// 0xA729 + m (Datei 0x36FEA–0x3700B) und rechnet mit einem davon alle Paarungen Minute für Minute (Datei 0x37028), sonst nach dem Schalter des
/// Wettbewerbs (Datei 0x3702E–0x37085). Nachbildung: <c>tools/reverse-engineering/live/spieltag_gemeinsam.py</c>.
/// </summary>
public sealed class SpieltagGemeinsamTests
{
    private const int FirstManager = 2, SecondManager = 4;

    /// <summary>Zwei Manager in der Bundesliga, alle Anzeigeschalter der Pokale aus.</summary>
    private static GameState Game(int seed = 1)
    {
        var setup = new GameSetup { Duration = GameDuration.Unbegrenzt, EuropeAndWorldCup = true };
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = FirstManager });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = SecondManager });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        game.Options.ShowDebCup = false;
        return game;
    }

    private static (bool[] Fast, List<int> Order) Play(GameState game, MatchCompetition competition, bool knockOut, params (int Home, int Away)[] pairs)
    {
        var random = OriginalRandom.FromSeed(1);
        var order = new List<int>();
        var reports = MatchEngine.PlayDate(game,
            [.. pairs.Select(p => new LiveFixture(game.Clubs[p.Home], game.Clubs[p.Away], competition, knockOut, random))], (i, _) => order.Add(i));
        return ([.. reports.Select(r => r.FastCupPath)], order);
    }

    /// <summary>
    /// Spielt ein Managerverein, rechnen alle Paarungen des Termins Minute für Minute, gemeldet in der Reihenfolge der Vorgabe; ohne ihn nehmen
    /// alle den schnellen Weg. Vorher entschied jede Paarung für sich und die mit Manager kamen zuerst (Folge 1, 0, 2).
    /// </summary>
    [Theory]
    [InlineData(MatchCompetition.DebCup, true)]
    [InlineData(MatchCompetition.EuropeanCup, false)]
    [InlineData(MatchCompetition.Playoff, true)]
    [InlineData(MatchCompetition.Relegation, false)]
    [InlineData(MatchCompetition.WorldCup, false)]
    [InlineData(MatchCompetition.WorldCup, true)]
    public void OneManagerPairing_DecidesForTheWholeDate(MatchCompetition competition, bool knockOut)
    {
        var (fast, order) = Play(Game(), competition, knockOut, (10, 11), (FirstManager, 12), (13, 14));
        Assert.Equal([false, false, false], fast);
        Assert.Equal([0, 1, 2], order);

        (fast, order) = Play(Game(), competition, knockOut, (10, 11), (15, 12), (13, 14));
        Assert.Equal([true, true, true], fast);
        Assert.Equal([0, 1, 2], order);
    }

    /// <summary>
    /// [ORIGINAL] Managerwert 100 (weniger als neun Spieler) kehrt in 0x544C0 vor dem Merker zurück (Datei 0x54589/0x547AA): Ein gewertetes Spiel
    /// allein lässt die übrigen Paarungen auf dem schnellen Weg. Spielt ein zweiter Manager, läuft die Schleife, und die Wertung steht mit im Termin.
    /// </summary>
    [Fact]
    public void Forfeit_SetsNoFlag_ButStaysInTheDate()
    {
        var game = Game();
        game.Clubs[FirstManager].SetForfeitsMatch(true);
        Assert.Equal([true, false, true], Play(game, MatchCompetition.DebCup, true, (10, 11), (FirstManager, 12), (13, 14)).Fast);

        // Manager 0 kehrt zuerst zurück: Manager 1 derselben Paarung setzt seinen Merker nicht mehr.
        Assert.Equal([true, false], Play(game, MatchCompetition.DebCup, true, (10, 11), (SecondManager, FirstManager)).Fast);

        var driver = new Driver();
        bool[] fast;
        using (MatchEngine.UseLiveDriver(driver))
        {
            game.Clubs[SecondManager].SetWatchMode(GameState.WatchLive);
            fast = Play(game, MatchCompetition.DebCup, true, (10, 11), (FirstManager, 12), (SecondManager, 14)).Fast;
        }
        Assert.Equal([false, false, false], fast);
        var day = Assert.Single(driver.Days);
        Assert.Equal(3, day.Matches.Count);
        Assert.Equal((0, 2), (day.Matches[1].Report.HomeGoals, day.Matches[1].Report.AwayGoals));
    }

    /// <summary>Ein entlassener Manager zählt nicht mehr: Sein Verein ist wieder ein Computerverein.</summary>
    [Fact]
    public void DismissedManager_SetsNoFlag()
    {
        var game = Game();
        game.Managers[0].SetDismissed(true);
        Assert.Equal([true, true], Play(game, MatchCompetition.DebCup, true, (FirstManager, 12), (13, 14)).Fast);
    }

    private sealed class Driver : ILiveMatchDriver
    {
        public List<LiveMatchDay> Days { get; } = [];

        public void Run(LiveMatchDay day)
        {
            Days.Add(day);
            while (day.Step())
            {
            }
        }
    }

    /// <summary>
    /// Europapokal: [ORIGINAL] 0x3139F schreibt beide Gruppen hintereinander in die Pokalzeile 3 und ruft 0x36B5D einmal (Datei 0x31404–0x314B1).
    /// Ein Halt mit vier Paarungen, Gruppe 1 vor Gruppe 2, ein Managerverein in einer Gruppe genügt. Vorher je Gruppe ein Termin mit zwei Paarungen.
    /// </summary>
    [Fact]
    public void EuropeanCup_BothGroupsInOneDate()
    {
        var found = 0;
        for (var seed = 0; seed < 6; seed++)
        {
            var game = Game(seed); // Verein 2 ist zu Spielbeginn Deutscher Meister und damit qualifiziert
            var driver = new Driver();
            var cup = game.Cups.EuropeanCup!;
            for (var guard = 0; guard < 400 && cup.Matches.Count() < 8; guard++)
                using (MatchEngine.UseLiveDriver(driver))
                    game.Continue();
            var dates = driver.Days.Where(d => d.Matches[0].Competition == MatchCompetition.EuropeanCup).Take(2).ToList();
            if (dates.Count < 2)
                continue;
            found++;
            for (var round = 0; round < 2; round++)
            {
                Assert.Equal(cup.Groups.SelectMany(g => g.Pairings(round)), dates[round].Matches.Select(m => (m.Home.Index, m.Away.Index)));
                Assert.All(dates[round].Matches, m => Assert.True(m.Stepped));
                Assert.Equal(cup.Groups.SelectMany(g => g.Results.Skip(2 * round).Take(2)).Select(m => (m.HomeGoals, m.AwayGoals)),
                    dates[round].Matches.Select(m => (m.Report.HomeGoals, m.Report.AwayGoals)));
            }
        }
        Assert.True(found > 0, "kein Europapokaltermin mit Managerverein");
    }

    /// <summary>
    /// WM: [ORIGINAL] Die WM-Schleife (Datei 0x55570–0x55740) setzt den Merker des Bundestrainers nicht zurück, erst 0x32AA3 nach Minute 60 eines
    /// K.-o.-Termins (Datei 0x32AB6). Scheidet sein Land in der Gruppe aus, läuft der erste K.-o.-Termin noch Minute für Minute, die beiden übrigen
    /// nehmen den schnellen Weg; spielt es, laufen alle drei Minute für Minute. Ein Freundschaftsspiel vor dem letzten Termin setzt den Merker neu
    /// (0x30365 → 0x544C0).
    /// </summary>
    [Fact]
    public void WorldCupKnockout_FlagOfTheCoachLastsUntilTheFirstDate()
    {
        var (played, eliminated) = (0, 0);
        for (var seed = 0; seed < 60 && (played == 0 || eliminated == 0); seed++)
        {
            var game = GameModeTests.Create(seed, flag: false, globe: true, 5);
            game.Continue(); // Sprung zum ersten WM-Tag, Ernennung
            game.National.AutoNominate();
            var coach = game.National.NationalCoach!;
            game.Options.ShowWorldCup = false;
            var loops = new List<(int Fast, int Loop)>();
            while (game.Cups.WorldCup!.Winner is null)
            {
                if (game.Cups.WorldCup.Knockout.Count == 2)
                    Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(NationalTeams.First + 3, home: true));
                OriginalMinutes.FastCupCalls = OriginalMinutes.MinuteLoopCalls = 0;
                var before = game.Cups.WorldCup.Knockout.Count;
                game.Continue();
                loops.Add((OriginalMinutes.FastCupCalls, OriginalMinutes.MinuteLoopCalls));
                Assert.True(loops.Count <= 8 && game.Cups.WorldCup.Knockout.Count <= before + 1, "ein Halt je WM-Termin erwartet");
            }
            Assert.Equal(Enumerable.Repeat((0, 6), 5), loops.Take(5));
            var inKnockout = game.Cups.WorldCup.Knockout[0].Any(m => m.Home == coach.Nation || m.Away == coach.Nation);
            Assert.Equal(inKnockout ? [(0, 4), (0, 4), (0, 4)] : [(0, 4), (4, 0), (0, 4)], loops.Skip(5));
            if (inKnockout)
                played++;
            else
                eliminated++;
        }
        Assert.True(played > 0 && eliminated > 0, $"gespielt {played}, ausgeschieden {eliminated}");
    }

    /// <summary>
    /// Gezeigt gerechnet (Live-Treiber ohne Eingriff) gleich nicht gezeigt gerechnet: eine Saison mit zwei Managern, Europapokal, Play-offs und
    /// Bundestrainer in der WM, Spielstand samt Zufall nach jedem Schritt bytegleich. Der Treiber bekommt jeden Termin mit allen Paarungen.
    /// </summary>
    [Fact]
    public void WholeSeasonWithCoach_ShownEqualsNotShown()
    {
        GameState New()
        {
            var game = GameModeTests.Create(1, flag: true, globe: true, FirstManager, SecondManager);
            game.National.AppointNationalCoach(game.Managers[0]);
            game.National.AutoNominate();
            return game;
        }
        var (hidden, shown, driver) = (New(), New(), new Driver());
        for (var guard = 0; hidden.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 1000, "Saisonende nicht erreicht");
            hidden.Continue();
            using (MatchEngine.UseLiveDriver(driver))
                shown.Continue();
            Assert.Equal(SaveGame.Save(hidden), SaveGame.Save(shown));
        }
        int[] Sizes(MatchCompetition competition, bool knockOut) => [.. driver.Days
            .Where(d => d.Matches[0].Competition == competition && d.Matches[0].KnockOut == knockOut).Select(d => d.Matches.Count).Distinct()];
        Assert.Equal([18], Sizes(MatchCompetition.League, false));
        Assert.Contains(16, Sizes(MatchCompetition.DebCup, true));
        Assert.Contains(4, Sizes(MatchCompetition.EuropeanCup, false));
        Assert.Contains(8, Sizes(MatchCompetition.Playoff, true)); // vier Serien und beide Aufstiegsgruppen
        Assert.Equal([6], Sizes(MatchCompetition.WorldCup, false));
        Assert.Equal([4], Sizes(MatchCompetition.WorldCup, true));
    }

    /// <summary>Macht aus einem Stand der aktuellen Stufe einen der Stufe 82 mit dem Schalter „Ganzer Tag“ (an oder aus).</summary>
    private static byte[] AsStage82(byte[] save, bool managerDay)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(save)!;
        root["schema"] = 82;
        var options = root["spiel"]!["Setup"]!["Options"]!.AsObject();
        Assert.False(options.ContainsKey("ManagerDayMinuteLoop"));
        options.Add("ManagerDayMinuteLoop", managerDay);
        return SaveText.Sealed(root);
    }

    /// <summary>
    /// Ein Stand der Stufe 82 mitten im Europapokal (Gruppen und Endrunde) bzw. in der WM (Gruppen und Endrunde) lädt mit beiden Werten des
    /// entfallenen Schalters als derselbe Stand und spielt gleich weiter.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stage82_InsideEuropeanAndWorldCup_LoadsAndContinues(bool worldCup)
    {
        var game = worldCup ? GameModeTests.Create(3, flag: false, globe: true, 5) : Game(3);
        if (worldCup)
        {
            game.Continue();
            game.National.AutoNominate();
        }
        int Dates() => worldCup
            ? game.Cups.WorldCup!.Groups[0].Results.Count / 3 + game.Cups.WorldCup.Knockout.Count
            : game.Cups.EuropeanCup!.Groups[0].Results.Count / 2 + (game.Cups.EuropeanCup.FinalRound?.Results.Count ?? 0) / 2;
        var last = worldCup ? 7 : 11;
        var seen = new SortedSet<int>();
        for (var guard = 0; Dates() < last; guard++)
        {
            Assert.True(guard < 400, "Wettbewerb nicht zu Ende");
            game.Continue();
            if (Dates() is var date && date > 0 && date <= last && seen.Add(date))
            {
                var save = SaveGame.Save(game);
                foreach (var managerDay in new[] { false, true })
                {
                    var loaded = SaveGame.Load(AsStage82(save, managerDay));
                    Assert.True(loaded.Success, loaded.Error);
                    Assert.Equal(save, SaveGame.Save(loaded.Game!));
                    var copy = SaveGame.Load(save).Game!;
                    copy.Continue();
                    loaded.Game!.Continue();
                    Assert.Equal(SaveGame.Save(copy), SaveGame.Save(loaded.Game));
                }
            }
        }
        Assert.Contains(seen, d => d < (worldCup ? WorldCup.GroupDates : EuropeanCup.GroupDates));
        Assert.Contains(seen, d => d > (worldCup ? WorldCup.GroupDates : EuropeanCup.GroupDates));
    }
}
