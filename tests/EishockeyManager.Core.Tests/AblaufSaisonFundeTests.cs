using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regeln des Tageslaufs 0x54C9F, des Spielstarts und des Saisonendes 0x26F20, die der Vergleich je Zweig von em.exe ergeben hat
/// (<c>docs/analyse/zweigabdeckung.md</c>; Nachbildung am Original <c>tools/reverse-engineering/abweichungen/r35_ablauf.py</c>).
/// </summary>
public sealed class AblaufSaisonFundeTests
{
    private static void PlayUntil(GameState game, Func<GameState, bool> done, Action<GameState>? before = null)
    {
        for (var guard = 0; !done(game); guard++)
        {
            Assert.True(guard < 3000, "Ziel nicht erreicht");
            Assert.False(game.Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver, "Saison vorher zu Ende");
            before?.Invoke(game);
            game.Continue();
        }
    }

    private static bool SeasonOver(GameState g) => g.Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver;

    // ---------- Europapokal im Modus „nur Fahne“ ----------

    /// <summary>[ORIGINAL] Datei 0x55053–0x5505D: Am Europapokaltag ruft der Tageslauf 0x3139F(1), ohne den Spielmodus zu prüfen.</summary>
    [Fact]
    public void ClubOnly_PlaysEuropeanCup_WithoutWorldCup()
    {
        var game = GameModeTests.Create(5, flag: true, globe: false, EuropeanCup.InitialChampion);
        var cup = Assert.IsType<EuropeanCup>(game.Cups.EuropeanCup);
        Assert.Null(game.Cups.WorldCup);
        Assert.Contains(EuropeanCup.InitialChampion, cup.Draw);
        var stops = 0;
        PlayUntil(game, SeasonOver, g =>
        {
            if (g.Seasons.MatchOn(g.CurrentDay, EuropeanCup.InitialChampion) is { Competition: Competition.EuropeanCup })
                stops++;
        });
        Assert.True(stops >= 6, $"nur {stops} Europapokaltermine des Deutschen Meisters");
        var titles = game.Seasons.History[^1].Titles;
        Assert.True(titles.ContainsKey(Title.EuropeanCupWinner));
        Assert.False(titles.ContainsKey(Title.WorldChampion)); // „Wer weiß...“ (Datei 0x4C994–0x4C9B2)
        game.Seasons.StartNextSeason();
        Assert.Equal(EuropeanCup.Teams, game.Cups.EuropeanCup!.Draw.Count);
    }

    // ---------- Spielstart ----------

    /// <summary>[ORIGINAL] Datei 0x29C3B–0x29CF2: Platz 0 und der Meisterplatz sind gesperrt, der Europapokal ist schon ausgelost (0x298B1).</summary>
    [Fact]
    public void GameStart_ManagerClub_NeverTakesChampionsPlaceOrPlaceZero()
    {
        for (var seed = 1; seed <= 80; seed++)
        {
            var championPlace = Array.IndexOf(NewGame.StartOrder(seed), EuropeanCup.InitialChampion);
            var game = GameModeTests.Create(seed, true, true, 4);
            var place = game.Seasons.LeagueSlots(League.Bundesliga).ToList().IndexOf(4);
            Assert.True(place != championPlace && place != 0, $"Startwert {seed}: Platz {place}, Meisterplatz {championPlace}");
        }
    }

    /// <summary>[ORIGINAL] Datei 0x29D28–0x29D7F: „eine Saison, ein Manager“ landet auf Platz 0 oder auf dem Meisterplatz.</summary>
    [Fact]
    public void GameStart_OneSeason_ManagerClub_OnPlaceZeroOrChampionsPlace()
    {
        var onChampion = 0;
        for (var seed = 1; seed <= 60; seed++)
        {
            var championPlace = Array.IndexOf(NewGame.StartOrder(seed), EuropeanCup.InitialChampion);
            var setup = new GameSetup { Duration = GameDuration.EineSaison };
            setup.Managers.Add(new ManagerSetup { Name = "M", ClubIndex = 4 });
            var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
            var place = game.Seasons.LeagueSlots(League.Bundesliga).ToList().IndexOf(4);
            Assert.True(place == 0 || place == championPlace, $"Startwert {seed}: Platz {place}, Meisterplatz {championPlace}");
            if (place == championPlace && championPlace != 0)
                onChampion++;
        }
        Assert.InRange(onChampion, 15, 45);
    }

    /// <summary>
    /// Bewusst anders als das Original: Der gewählte Verein behält beim Spielstart Titel und Europapokalplatz (Düsseldorfer EG, EV Landshut).
    /// </summary>
    [Fact]
    public void GameStart_ChosenChampion_KeepsTitleAndEuropeanCupPlace()
    {
        for (var seed = 1; seed <= 10; seed++)
        {
            var game = GameModeTests.Create(seed, true, true, EuropeanCup.InitialChampion);
            Assert.Equal([EuropeanCup.InitialChampion], EuropeanCup.Entrants(game));
            Assert.Contains(EuropeanCup.InitialChampion, game.Cups.EuropeanCup!.Draw);
        }
    }

    /// <summary>
    /// [ORIGINAL] 0x057E3 verteilt beim Spielstart nur Plätze ohne Verein; die gibt es nur bei endloser Dauer mit Vereinssaison (Datei
    /// 0x5B362–0x5B37F). Sonst wechseln nur die 5 bis 15 Plätze aus 0x05521 den Verein.
    /// </summary>
    [Theory]
    [InlineData(GameDuration.Unbegrenzt, true, true)]
    [InlineData(GameDuration.EineSaison, true, false)]
    [InlineData(GameDuration.FuenfSaisons, true, false)]
    [InlineData(GameDuration.Unbegrenzt, false, false)]
    public void GameStart_PoolIsDistributed_OnlyWithEndlessClubSeason(GameDuration duration, bool flag, bool distributed)
    {
        var setup = new GameSetup { Duration = duration };
        setup.Managers.Add(new ManagerSetup { Name = "M", ClubIndex = 4 });
        if (!flag)
            Assert.True(setup.ToggleClubCompetitions());
        int[] before = [], after = [];
        NewGame.Create(TestGames.CreateDatabase(), setup, 7, (step, g) =>
        {
            if (step == NewGame.StartStep.Market)
                before = [.. g.Transfers.TransferMarket.Pool.Select(s => s.Club)];
            if (step == NewGame.StartStep.DebCup)
                after = [.. g.Transfers.TransferMarket.Pool.Select(s => s.Club)];
        });
        var moved = before.Zip(after).Count(p => p.First != p.Second);
        if (distributed)
            Assert.True(moved > 60, $"nur {moved} Plätze verteilt");
        else
            Assert.InRange(moved, 1, 15);
    }

    /// <summary>[ORIGINAL] Datei 0x54CC2–0x54CEB: Der Tageslauf eines neuen Spiels bewertet zuerst den Verein des letzten Managers.</summary>
    [Fact]
    public void GameStart_RatesLastManagersClub_BeforeTheFirstTurn()
    {
        uint before = 0, after = 0;
        int ratingBefore = -1, ratingAfter = -1;
        NewGame.Create(TestGames.CreateDatabase(), SetupOf(4, 9), 3, (step, g) =>
        {
            if (step == NewGame.StartStep.FirstRating)
            {
                before = g.OriginalRandom.Rand.State;
                foreach (var m in g.Managers)
                    g.Finance(m).SponsorRating = ratingBefore = -7;
            }
            if (step == NewGame.StartStep.Turn)
            {
                (after, ratingAfter) = (g.OriginalRandom.Rand.State, g.Finance(g.Managers[1]).SponsorRating);
                Assert.Equal(-7, g.Finance(g.Managers[0]).SponsorRating);
            }
        });
        Assert.NotEqual(before, after);
        Assert.NotEqual(ratingBefore, ratingAfter);
    }

    private static GameSetup SetupOf(params int[] clubs)
    {
        var setup = new GameSetup();
        foreach (var club in clubs)
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", ClubIndex = club });
        return setup;
    }

    // ---------- Geld ----------

    /// <summary>[ORIGINAL] Datei 0x55CD3–0x55D02 vor 0x55F17–0x55F34: Die Pokalprämie steht auf dem Konto, bevor die Schulden geprüft werden.</summary>
    [Theory]
    [InlineData(-1_000_000, false)]
    [InlineData(-1_200_000, true)]
    public void CupWinner_GetsPremium_BeforeTheDebtCheck(long money, bool forced)
    {
        const int club = 5;
        var game = SaisonwechselZwangsabstiegTests.Create(seed: 41, clubs: club);
        var record = SaisonwechselZwangsabstiegTests.PlaySeason(game, _ =>
        {
            SetCupWinner(game, club);
            return money;
        }, League.Bundesliga, null, club);
        var result = Assert.Single(record.Managers);
        Assert.Contains(SeasonEvent.CupWinner, result.Events);
        Assert.Equal(forced, result.Events.Contains(SeasonEvent.ForcedRelegation));
        Assert.Equal(money + result.Premium, game.Managers[0].Money); // genau einmal gebucht
        Assert.True(result.Premium >= FinanceModule.CupWinnerPremium);
    }

    private static void SetCupWinner(GameState game, int club) =>
        typeof(DebCup).GetProperty(nameof(DebCup.Winner))!.SetValue(game.Cups.DebCup, club);

    /// <summary>[ORIGINAL] Datei 0x552E3–0x55329: Am Markierungstag stehen die Teamwerte der Managervereine wieder auf ihrer Aufstellung.</summary>
    [Fact]
    public void MarkerDay_RecomputesTeamValuesOfManagerClubs()
    {
        var game = GameModeTests.Create(3, true, false, 8, 14);
        PlayUntil(game, g => g.CurrentDay == SeasonCalendar.ClubSeasonEnd + 1);
        var values = game.Managers.Select(m => game.Clubs[m.ClubIndex].TeamValues).ToList();
        game.UpdateManagerTeamValues();
        Assert.Equal(game.Managers.Select(m => game.Clubs[m.ClubIndex].TeamValues), values);
    }

    // ---------- Saisonende ----------

    /// <summary>[ORIGINAL] Datei 0x27AAD–0x27B41, Fälle wie in der Nachbildung (Liga · 3 + Zeile).</summary>
    [Theory]
    [InlineData("100000000", "1", "000100000")]
    [InlineData("110001000", "01", "111111000")]
    [InlineData("000000111", "0", "111000000")]
    [InlineData("111000000", "", "000000000")]
    public void ReportSwitches_FollowTheManagersLeagues(string before, string leagues, string after)
    {
        var options = new GameOptions();
        for (var i = 0; i < before.Length; i++)
            options.WritableReports[i] = before[i] == '1';
        options.FollowLeagues(leagues.Select(c => (League)(c - '0')));
        Assert.Equal(after, string.Concat(options.Reports.Select(r => r ? '1' : '0')));
    }

    /// <summary>Am Saisonende wandern die Schalter in die Liga des Managervereins der neuen Saison.</summary>
    [Fact]
    public void SeasonEnd_MovesReportSwitches_ToTheNewLeague()
    {
        var game = GameModeTests.Create(4, true, false, 30);
        var other = game.Clubs[30].League == League.Bundesliga ? League.Oberliga : League.Bundesliga;
        game.Options.ToggleReport(ReportKind.Table, other);
        PlayUntil(game, SeasonOver);
        game.Seasons.StartNextSeason();
        var own = game.Clubs[30].League ?? League.Oberliga;
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(league == own, game.Options.ShowsReport(ReportKind.Table, league));
        Assert.Equal(1, game.Options.Reports.Count(r => r));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x26F35–0x26F4C, 0x26FA7: Im Modus „nur Weltkugel“ läuft die Managerschleife nicht, die Zähler je Liga bleiben 0; Datei
    /// 0x27AF2–0x27B07 schaltet deshalb alle Meldungen aus.
    /// </summary>
    [Fact]
    public void WorldOnly_SeasonEnd_TurnsAllReportSwitchesOff()
    {
        var game = GameModeTests.Create(4, flag: false, globe: true, 0);
        foreach (var league in Enum.GetValues<League>())
            if (!game.Options.ShowsReport(ReportKind.Table, league))
                game.Options.ToggleReport(ReportKind.Table, league);
        PlayUntil(game, SeasonOver);
        Assert.DoesNotContain(true, game.Options.Reports);
    }

    /// <summary>[ORIGINAL] Datei 0x5641A–0x56429: Das Spiel endet mit dem Kalenderjahr, auch ohne Rückblicke der früheren Saisons (Import).</summary>
    [Theory]
    [InlineData(GameDuration.DreiSaisons, 2, true)]
    [InlineData(GameDuration.DreiSaisons, 1, false)]
    [InlineData(GameDuration.FuenfSaisons, 4, true)]
    public void GameEnd_FollowsTheCalendarYear(GameDuration duration, int seasonsBefore, bool ends)
    {
        var game = GameModeTests.Create(6, true, false, 8);
        game.Setup.Duration = duration;
        game.Season = GameState.FirstSeason + seasonsBefore;
        Assert.Empty(game.Seasons.History);
        PlayUntil(game, SeasonOver);
        Assert.Equal(ends, game.Seasons.IsGameOver);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x31C8F–0x31CCA: Meister und Siegerfoto erst am fünften Endspieltermin, auch nach einem 3:0; bis dahin steht der
    /// Titelträger der Vorsaison.
    /// </summary>
    [Fact]
    public void Champion_IsCrowned_OnTheLastFinalDate()
    {
        var days = SeasonCalendar.DaysOf(DayEvents.Playoffs);
        var early = 0;
        for (var seed = 1; seed <= 6; seed++)
        {
            var game = GameModeTests.Create(seed, true, false, 30);
            var playoffs = new Playoffs([.. game.Seasons.LeagueSlots(League.Bundesliga).Take(Playoffs.Teams)]);
            for (var date = 0; date < days.Count; date++)
            {
                Assert.Null(playoffs.Champion);
                playoffs.PlayDate(date, days[date], game, game.OriginalRandom);
                if (date < days.Count - 1 && playoffs.Rounds is [_, _, [{ IsDecided: true }]])
                    early++;
            }
            Assert.Equal(playoffs.Rounds[2][0].Winner, Assert.NotNull(playoffs.Champion));

            var steps = new List<TrophyStep>();
            PlayUntil(game, g => g.CurrentDay > days[0] || SeasonOver(g));
            for (var guard = 0; !SeasonOver(game); guard++)
            {
                Assert.True(guard < 1000);
                steps.AddRange(game.Continue().OfType<TrophyStep>().Where(t => t.Title == Title.GermanChampion));
            }
            Assert.All(steps, t => Assert.Equal(days[^1], t.Day));
        }
        Assert.True(early > 0, "kein Endspiel war vor dem fünften Termin entschieden");
    }

    /// <summary>
    /// [ORIGINAL] 0x30852, Datei 0x3094A–0x309A2: Europapokalstufe 2 nach einem Gruppen-, 4 nach einem Endrundenspiel; der Saisonverlauf
    /// speichert 8 + Stufe (Datei 0x55D6D).
    /// </summary>
    [Fact]
    public void EuropeanCupStage_GroupTwo_FinalRoundFour()
    {
        ManagerSeasonHistory Entry(bool final) => new(1993, 2, League.Bundesliga, 1, LeagueOutcome.Rank, CupOutcome.NotParticipating, 0,
            CupOutcome.Eliminated, final);
        Assert.Equal(10, SeasonCodes.Of(Entry(false)).Europe);
        Assert.Equal(12, SeasonCodes.Of(Entry(true)).Europe);

        var game = GameModeTests.Create(5, true, true, EuropeanCup.InitialChampion, 30);
        var days = SeasonCalendar.DaysOf(DayEvents.EuropeanCup);
        Assert.InRange(HighscoreRules.Inputs(game, 0).Cups[1], 7, 255);
        PlayUntil(game, g => g.CurrentDay > days[0]);
        Assert.Equal(2, HighscoreRules.Inputs(game, 0).Cups[1]);
        Assert.InRange(HighscoreRules.Inputs(game, 1).Cups[1], 7, 255);
        PlayUntil(game, g => g.CurrentDay > days[EuropeanCup.GroupDates]);
        Assert.Equal(game.Cups.EuropeanCup!.FinalRound!.Contains(EuropeanCup.InitialChampion) ? 4 : 2, HighscoreRules.Inputs(game, 0).Cups[1]);
    }

    /// <summary>[ORIGINAL] Managersatz +0xE7 (DGROUP 0x9742): Der Export schreibt die Stufe des Europapokals, 30 vor dem ersten Spiel (Datei 0x3428C).</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Export_WritesEuropeanCupStage(bool globe)
    {
        var raw = OriginalExportTests.RawDatabase();
        var setup = SetupOf(EuropeanCup.InitialChampion, 30);
        if (setup.EuropeAndWorldCup != globe)
            Assert.True(setup.ToggleEuropeAndWorldCup());
        var game = NewGame.Create(ClubDatabase.Parse(raw), setup, 5);
        var days = SeasonCalendar.DaysOf(DayEvents.EuropeanCup);
        Assert.Equal((30, 30), Stages());
        PlayUntil(game, g => g.CurrentDay > days[0]);
        Assert.Equal((2, 30), Stages());
        PlayUntil(game, g => g.CurrentDay > days[EuropeanCup.GroupDates]);
        Assert.Equal((game.Cups.EuropeanCup!.FinalRound!.Contains(EuropeanCup.InitialChampion) ? 4 : 2, 30), Stages());

        (int First, int Second) Stages()
        {
            var records = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("965B");
            return (records[0xE7], records[OriginalSaveGame.ManagerRecordLength + 0xE7]);
        }
    }

    /// <summary>[ORIGINAL] Datei 0x34D8D: Der DEB-Pokalsieger steht nach dem Endspiel auf Stufe 6, vom Endspiel bis zur neuen Auslosung.</summary>
    [Fact]
    public void DebCupWinner_StandsOnStageSix()
    {
        for (var seed = 1; seed <= 6; seed++)
        {
            var game = GameModeTests.Create(seed, true, false, 0, 1, 3, 4);
            PlayUntil(game, SeasonOver, g => ManagedSquads.PlayAtTopStrength(g, 0));
            if (game.Managers.FirstOrDefault(m => m.ClubIndex == game.Cups.DebCup!.Winner) is not { } winner)
                continue;
            Assert.Equal(6, winner.DebCupStage);
            Assert.Equal(6, HighscoreRules.Inputs(game, game.Managers.ToList().IndexOf(winner)).Cups[0]);
            return;
        }
        Assert.Fail("Kein Managerverein gewann den Pokal");
    }

    /// <summary>[ORIGINAL] Managersatz +0xF3, Bit 0x20 für den Europapokalsieger (Datei 0x55DAD).</summary>
    [Fact]
    public void SeasonEndFlags_EuropeanCupWinner_SetsBit20()
    {
        var manager = GameModeTests.Create(1, true, false, 8).Managers[0];
        manager.SetSeasonEndFlags(0x40);
        manager.AddSeasonEndFlags([SeasonEvent.EuropeanCupWinner]);
        Assert.Equal(0x60, manager.SeasonEndFlags);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x27443–0x2748A und 0x27677–0x2768E: Symbol 11 bei Laufbahnende oder Sportinvalidität; die Laufzeit zählt erst der Zug
    /// von Manager 0 herunter, deshalb zeigt nur ein späterer Manager das Laufbahnende.
    /// </summary>
    [Fact]
    public void SeasonEndWindow_MarksCareerEnd()
    {
        foreach (var (invalid, expected) in new[] { (false, new[] { false, true }), (true, new[] { true, true }) })
        {
            var game = GameModeTests.Create(3, true, false, 8, 14);
            var done = false;
            var previous = SeasonModule.SeasonEndObserver;
            SeasonModule.SeasonEndObserver = (checkpoint, g) =>
            {
                if (done || checkpoint != SeasonModule.SeasonEndCheckpoint.SinglePremiums)
                    return;
                done = true;
                foreach (var manager in g.Managers)
                {
                    foreach (var p in g.Clubs[manager.ClubIndex].Players)
                        p.With(contractYears: 3, notice: ContractNotice.None, injuredGames: 0);
                    var last = g.Clubs[manager.ClubIndex].Players[0];
                    if (invalid)
                        last.SetInjuredGames(PlayerInjuries.Permanent);
                    else
                        last.With(contractYears: 1, notice: ContractNotice.Retiring);
                }
            };
            try
            {
                PlayUntil(game, SeasonOver);
            }
            finally
            {
                SeasonModule.SeasonEndObserver = previous;
            }
            Assert.True(done);
            Assert.Equal(expected, game.Seasons.History[^1].Managers.Select(r => r.Events.Contains(SeasonEvent.CareerEnded)));
        }
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x56287–0x56339, nur bei doppeltem Platz: Der Aufsteiger des ersten Tauschs steht danach auf dem Platz des
    /// Zwangsabsteigers und geht im zweiten Tausch wieder herunter – beide Pfeile, keine Aufstiegsprämie.
    /// </summary>
    [Fact]
    public void DoublePlace_PromotedAndRelegatedAgain_ShowsBothArrows()
    {
        var game = GameModeTests.Create(4, true, false, 14);
        PlayUntil(game, g => g.Seasons.Phase == SeasonPhase.ClubSeasonOver);
        var record = game.Seasons.CurrentRecord!;
        foreach (var league in Enum.GetValues<League>())
        {
            record.PromotedInto[league].Clear();
            record.RelegatedInto[league].Clear();
        }
        var other = game.LeagueClubs(League.ZweiteLiga).Select(c => c.Index).First(c => c != 14);
        var upper = game.LeagueClubs(League.Bundesliga).Select(c => c.Index).First();
        record.PromotedInto[League.Bundesliga].Add(other);
        record.RelegatedInto[League.ZweiteLiga].Add(upper);
        record.InnerMoves.Clear();
        record.InnerMoves.AddRange([new InnerMove(League.ZweiteLiga, 14, upper), new InnerMove(League.ZweiteLiga, other, 14)]);
        PlayUntil(game, SeasonOver, g => g.Managers[0].SetMoney(1_000_000));
        var result = Assert.Single(game.Seasons.History[^1].Managers);
        Assert.Contains(SeasonEvent.Promotion, result.Events);
        Assert.Contains(SeasonEvent.Relegation, result.Events);
        Assert.Equal(FinanceModule.SinglePremium * result.Events.Count(e => e is SeasonEvent.BestGoalie or SeasonEvent.TopScorer or SeasonEvent.FairPlay),
            result.Premium);
        Assert.Equal(3, game.Managers[0].SeasonEndFlags & 3);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x5D3A3–0x5D3B3 und 0x55AE1–0x55B45: Die Punkteformel teilt durch die Saisons des Spiels (höchstens 50, die letzten);
    /// ein später hinzugekommener Manager hat davor leere Einträge.
    /// </summary>
    [Fact]
    public void Highscore_CountsSeasonsOfTheGame_LastFifty()
    {
        var game = GameModeTests.Create(2, true, false, 8);
        var field = typeof(StatisticsModule).GetField("_managerHistory", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var history = (Dictionary<int, List<ManagerSeasonHistory>>)field.GetValue(game.Statistics)!;
        ManagerSeasonHistory Entry(int season, int rank) => new(season, 8, League.Bundesliga, rank, LeagueOutcome.Rank,
            CupOutcome.NotParticipating, 0, CupOutcome.NotParticipating, false);

        game.Season = GameState.FirstSeason + 3;
        history[0] = [Entry(GameState.FirstSeason + 2, 4)]; // kam in der dritten Saison dazu
        var codes = HighscoreRules.Inputs(game, 0).History;
        Assert.Equal([SeasonCodes.Empty, SeasonCodes.Empty, 4], codes.Select(c => c.League));
        Assert.Equal(0, codes[0].Deb);

        game.Season = GameState.FirstSeason + 53;
        history[0] = [.. Enumerable.Range(0, 53).Select(i => Entry(GameState.FirstSeason + i, i < 3 ? 12 : 1))];
        codes = HighscoreRules.Inputs(game, 0).History;
        Assert.Equal(50, codes.Count);
        Assert.All(codes, c => Assert.Equal(1, c.League));
    }

    /// <summary>
    /// [ORIGINAL] Am Spielende läuft die Bestenliste (Datei 0x5642E), bevor der Saisonzähler DGROUP 0x3BD steigt (Datei 0x56476): Die letzte
    /// Saison steht im Verlauf, zählt in den Punkten aber nicht mit. Nach einem Saisonwechsel zählt die beendete Saison.
    /// </summary>
    [Fact]
    public void Highscore_AtGameEnd_LeavesOutTheLastSeason()
    {
        var game = GameModeTests.Create(6, true, false, 8);
        game.Setup.Duration = GameDuration.DreiSaisons;
        for (var season = 1; season <= 3; season++)
        {
            PlayUntil(game, SeasonOver);
            if (season == 3)
                break;
            game.Seasons.StartNextSeason();
            Assert.Equal(season, HighscoreRules.Inputs(game, 0).History.Count);
        }
        Assert.True(game.Seasons.IsGameOver);
        var history = game.Statistics.ManagerHistory(0);
        Assert.Equal(3, history.Count);
        Assert.Equal(history.Take(2).Select(SeasonCodes.Of), HighscoreRules.Inputs(game, 0).History);
    }

    /// <summary>
    /// Bewusst anders als das Original: Im Modus „nur Weltkugel“ nennt der Verlauf weder Play-offs noch einen Pokal, die nicht gespielt wurden.
    /// </summary>
    [Fact]
    public void WorldOnly_HistoryShowsNoPlayoffsAndNoCup()
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var game = GameModeTests.Create(seed, flag: false, globe: true, 0);
            for (var season = 0; season < 2; season++)
            {
                PlayUntil(game, SeasonOver);
                game.Seasons.StartNextSeason();
            }
            Assert.Equal(2, game.Statistics.ManagerHistory(0).Count);
            Assert.All(game.Statistics.ManagerHistory(0), h =>
                Assert.Equal((LeagueOutcome.Rank, 1, CupOutcome.NotParticipating, CupOutcome.NotParticipating), (h.LeagueOutcome, h.Rank, h.Deb, h.Europe)));
        }
    }

    // ---------- Züge und Meldungen ----------

    /// <summary>
    /// [ORIGINAL] Datei 0x55724–0x55731 → 0x55570: Nach dem ersten WM-Tag kommt nur noch der Bundestrainer an den Zug; der erste (14. April)
    /// gehört noch den Vereinsmanagern (Datei 0x55399) und danach ihm.
    /// </summary>
    [Fact]
    public void WorldCupDays_AfterTheFirst_OnlyTheNationalCoachPlays()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        ManagedSquads.PlayAtTopStrength(game, 1);
        PlayUntil(game, g => g.Seasons.Phase == SeasonPhase.ClubSeasonOver);
        Assert.Null(game.National.NationalCoach); // Ernennung erst nach den Menüs der Vereinsmanager
        var turns = new List<(int Day, bool National)>();
        PlayUntil(game, SeasonOver, g => turns.Add((g.CurrentDay, g.National.NationalTurn)));
        var days = SeasonCalendar.DaysOf(DayEvents.WorldCup);
        Assert.Equal([(days[0], false), (days[0], false), .. days.Select(d => (d, true))], turns);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x54EF7–0x54F94: Die Restlaufzeit zählt an jedem Tag mit Ereignis, auch wenn kein Manager spielt und kein Menü kommt.
    /// </summary>
    [Fact]
    public void MessageLifetime_CountsEveryEventDay()
    {
        var game = GameModeTests.Create(3, true, false, 8);
        var checkedDays = 0;
        while (!game.RegularSeasonOver)
        {
            var from = game.CurrentDay;
            var message = game.Finances.Notify(game.Managers[0], "Probe");
            if (message is not null)
                message.DaysLeft = 100;
            game.Continue();
            if (message is null || game.CurrentDay > SeasonCalendar.ClubSeasonEnd)
                continue;
            var events = Enumerable.Range(from, game.CurrentDay - from).Count(d => SeasonCalendar.Events(d) is not (DayEvents.None or DayEvents.SeasonEnd));
            Assert.Equal(events, 100 - message.DaysLeft);
            if (events > 1)
                checkedDays++;
            game.Finance(game.Managers[0]).WritableInbox.Remove(message);
        }
        Assert.True(checkedDays > 0, "kein Ereignistag ohne Halt");
    }

    /// <summary>[ORIGINAL] Datei 0x3EFED–0x3F00B: Die Meldung zur Verlängerungsoption eines Werbepartners liegt nur einen Tag.</summary>
    [Fact]
    public void RenewalOptionMessage_LastsOneDay()
    {
        var game = GameModeTests.Create(3, true, false, 8);
        var manager = game.Managers[0];
        game.Finances.Ads(manager).WritableContracts.Clear();
        game.Finances.Ads(manager).WritableContracts.Add(new SponsorContract
        {
            Kind = AdSlotKind.Trikot, Sponsor = 1, Boards = [], MonthlyAmountThirds = 300, MonthsLeft = 1, OptionMonths = 6,
        });
        game.Finances.CountDownSponsorContracts(manager);
        var message = Assert.Single(game.Finances.Inbox(manager), m => m.Lines[0].StartsWith("Ein Werbepartner", StringComparison.Ordinal));
        Assert.Equal(1, message.DaysLeft);
        game.Finances.AgeMessagesAfterMenus();
        Assert.DoesNotContain(message, game.Finances.Inbox(manager));
    }

    // ---------- Mehrsaisonprobe ----------

    /// <summary>Fünf Saisonwechsel in allen drei Spielmodi, passiv und mit eingreifendem Manager; danach stimmt der Spielstand Byte für Byte.</summary>
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    public void FiveSeasons_AllModes_PassiveAndActive(bool flag, bool globe, bool active)
    {
        var game = flag ? GameModeTests.Create(11, flag, globe, 2, 15) : GameModeTests.Create(11, flag, globe, 2);
        for (var season = 0; season < 5; season++)
        {
            PlayUntil(game, SeasonOver, g =>
            {
                if (!active || g.Seasons.Phase != SeasonPhase.Running && !g.National.NationalCoachMenu)
                    return;
                if (g.National.NationalCoachMenu)
                {
                    if (g.National.NationalCoach is { Squad.Count: 0 })
                        g.National.AutoNominate();
                    return;
                }
                TestSeason.KeepSquad(g, g.ActiveManager, extendExpired: true);
                g.ActiveManager.SetMoney(Math.Max(g.ActiveManager.Money, 1_000_000));
            });
            var record = game.Seasons.History[^1];
            Assert.Equal(flag, record.Titles.ContainsKey(Title.EuropeanCupWinner));
            Assert.Equal(flag, record.Titles.ContainsKey(Title.GermanChampion));
            Assert.Equal(globe, record.Titles.ContainsKey(Title.WorldChampion));
            game.Seasons.StartNextSeason();
            Assert.All(Enum.GetValues<League>(), l => Assert.Equal(GameState.ClubsPerLeague, game.LeagueClubs(l).Count()));
        }
        Assert.Equal(5, game.Statistics.ManagerHistory(0).Count);
        var bytes = SaveGame.Save(game);
        Assert.Equal(bytes, SaveGame.Save(SaveGame.Load(bytes).Game!));
    }
}
