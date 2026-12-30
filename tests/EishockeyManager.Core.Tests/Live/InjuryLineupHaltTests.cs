using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Verletzung eines Managerspielers im live gezeigten Spiel: Das Original öffnet mitten in der Minute die Aufstellung (Datei
/// 0x5416D–0x54192 → 0x5434C, Modus 1) und rechnet danach mit ihr weiter. Im Spielkern hält die Minute dort an
/// (<see cref="LiveRun.Injury"/>, <see cref="LiveRun.Resume"/>).
/// </summary>
public sealed class InjuryLineupHaltTests
{
    private static readonly int[] ManagedClubs = [2, 5, 14];

    private static GameState NewGame(int seed, int managers = 3)
    {
        var setup = new GameSetup();
        foreach (var club in ManagedClubs.Take(managers))
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", Head = 0, ClubIndex = club });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>
    /// „Tag weiter“ bis zu einem Ligaspieltag, dessen erste Paarung genau einen Managerverein hat: Dort ist die Verletzungsprüfung der
    /// erste Zug der Minute, <see cref="ForceInjury"/> kann sie also herstellen.
    /// </summary>
    private static LiveRun StartDay(GameSession session) => StartDay(session, first => first.Row is not null);

    private static LiveRun StartDay(GameSession session, Func<LiveMatch, bool> suitable)
    {
        for (var day = 0; day < 60; day++)
        {
            var run = session.StartLive();
            while (!run.Completed)
            {
                var first = run.Day!.Matches[0];
                if (first.HomeTeam is not null && first.HomeTeam.Managed != first.AwayTeam!.Managed && run.Day.LiveDisplay && suitable(first))
                {
                    Assert.True(run.Step()); // Minute 1 zieht vorher das Aufwärmen
                    return run;
                }
                run.Release();
            }
        }
        throw new InvalidOperationException("Kein passender Spieltag in 60 Tagen.");
    }

    private static LiveTeam Managed(LiveMatch match) => match.HomeTeam!.Managed ? match.HomeTeam : match.AwayTeam!;

    /// <summary>
    /// Stellt den Zufall so, dass die nächste Minute mit der Verletzung eines Spielers der ersten Paarung beginnt: sucht einen Zustand,
    /// mit dem der Wurf 0 ergibt und die Spielerwahl einen Torhüter bzw. Feldspieler trifft.
    /// </summary>
    private static void ForceInjury(GameState game, LiveRun run, bool goalie) => ForceInjury(game, Managed(run.Day!.Matches[0]), goalie);

    private static void ForceInjury(GameState game, LiveTeam team, bool goalie)
    {
        var limit = 20 * Math.Clamp(60 - team.ManagerValue, 0, 40) + 200 * team.PenaltyPlayers!.Difficulty + 200;
        for (var seed = 0; seed < 2_000_000; seed++)
        {
            var random = OriginalRandom.FromSeed(seed);
            var state = random.Capture();
            if (OriginalMatch.Rnd(random, 0, limit) != 0 || OriginalMinutes.PenalizedPlayer(team, random) is not { } player || player.Goalie != goalie)
                continue;
            game.OriginalRandom.Restore(state);
            return;
        }
        throw new InvalidOperationException("Kein Zufallszustand mit Verletzung gefunden.");
    }

    /// <summary>
    /// Zwei Verletzungen in einem Spiel, zuerst der Torhüter: Wird die Aufstellung jedes Mal ohne Änderung verlassen, sind Spielstand und
    /// Zufallsströme bytegleich wie ohne Halt, auch nach drei weiteren Tagen. Der Manager am Zug steht danach wieder wie vorher.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(9)]
    public void OhneAenderungVerlassen_GleichWieOhneHalt(int seed)
    {
        var session = new GameSession(NewGame(seed));
        var twin = new GameSession(NewGame(seed));
        var run = StartDay(session);
        var twinRun = StartDay(twin);
        var injured = new List<Player>();
        var goalieForced = false;
        for (var minute = 2; minute <= 60; minute++)
        {
            // Der Torhüter steht in Reihe 1 (+0x15 = 1), die Spielerwahl trifft ihn nur mit der ersten Abwehrreihe auf dem Eis.
            var goalie = !goalieForced && Managed(run.Day!.Matches[0]).DefenseLine == 0;
            if (goalie || minute == 50)
            {
                ForceInjury(session.Game, run, goalie);
                ForceInjury(twin.Game, twinRun, goalie);
                goalieForced = true;
            }
            var more = run.Step(haltAtInjuries: true);
            while (run.Injury is { } injury)
            {
                injured.Add(injury.Player);
                var manager = session.Game.CurrentManager;
                Assert.False(run.BeginIntervention(injury.Team, injury.Club));
                Assert.Equal(injury.Club.Index, session.Game.ActiveManager.ClubIndex);
                Assert.True(run.EndIntervention());
                Assert.Equal(manager, session.Game.CurrentManager);
                more = run.Resume(haltAtInjuries: true);
            }
            Assert.Equal(twinRun.Step(), more);
            Assert.Null(twinRun.Injury);
            Assert.Equal(twin.Game.OriginalRandom.Capture(), session.Game.OriginalRandom.Capture());
        }
        Assert.True(injured.Count >= 2);
        Assert.Contains(injured, p => p.Role == PlayerRole.Goalkeeper);
        Finish(run);
        Finish(twinRun);
        Assert.Equal(SaveGame.Save(twin.Game), SaveGame.Save(session.Game));
        for (var day = 0; day < 3; day++)
        {
            Finish(session.StartLive());
            Finish(twin.StartLive());
        }
        Assert.Equal(SaveGame.Save(twin.Game), SaveGame.Save(session.Game));
    }

    private static void Finish(LiveRun run)
    {
        while (!run.Completed)
            run.Release();
        Assert.False(run.Aborted);
    }

    /// <summary>
    /// Der Platz des Verletzten ist in der Aufstellung frei (Datei 0x403FA–0x4041F überspringt Status 2). Ein Ersatz steht noch in
    /// derselben Minute auf dem Eis: Die Neuzählung (Datei 0x543D8) ergibt wieder die volle Zahl bzw. den Ersatztorhüter. Der Verletzte
    /// verliert „eingesetzt“ und behält seine alte Reihe +0x15.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ersatz_SpieltNochInDerselbenMinute(bool goalie)
    {
        var session = new GameSession(NewGame(1));
        var run = StartDay(session);
        while (Managed(run.Day!.Matches[0]) is not { Box.Skaters: 5, DefenseLine: 0 })
            Assert.True(run.Step());
        ForceInjury(session.Game, run, goalie);
        Assert.True(run.Step(haltAtInjuries: true));
        var minute = run.Day!.Minute;
        var (match, team, club, injured) = Assert.IsType<LiveInjury>(run.Injury);
        Assert.Equal(goalie, injured.Role == PlayerRole.Goalkeeper);
        Assert.Contains(match.Report.Events, e => e.Kind == MatchEventKind.Injury && e.Player == injured && e.Minute == minute);
        var slot = club.Lineup.FindSlot(injured)!.Value;
        var position = club.Lineup.PositionOf(injured);
        Assert.Null(new LineupGrid().PlayerAt(club.Lineup, slot));

        Assert.False(run.BeginIntervention(team, club));
        var bench = club.Players.First(p => p.Role == injured.Role && p.Available && club.IsDressed(p) && !club.Lineup.Contains(p));
        int? line = Lineup.LineOf(slot);
        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(bench, ref line, right: false, LineupGrid.Build(club.Lineup)));
        Assert.Same(bench, club.Lineup[slot]);
        Assert.False(club.Lineup.Contains(injured) || club.IsDressed(injured));
        Assert.Equal(position, club.SlotLine(injured));
        Assert.True(run.EndIntervention());

        Assert.Equal(5, team.Box.Skaters);
        var live = team.Squad!.Players.Single(p => p.Player == bench);
        Assert.True(live.Dressed);
        Assert.Equal(position, live.Position);
        Assert.False(team.Squad.Players.Single(p => p.Player == injured).Dressed);
        Assert.True(run.Resume(haltAtInjuries: true));
        Assert.Equal(minute, run.Day.Minute);
        Finish(run);
        Assert.True(injured.InjuredGames > 0);
        Assert.False(club.IsDressed(injured));
    }

    /// <summary>
    /// Abbruch an der unterbrochenen Minute, auch bei offener Aufstellung: Die Session springt bytegleich auf den Stand vor dem Tag zurück,
    /// der nächste Tag läuft normal.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Abbruch_InDerUnterbrochenenMinute_SpringtZurueck(bool open)
    {
        var session = new GameSession(NewGame(1));
        var twin = new GameSession(NewGame(1));
        var run = StartDay(session);
        StartDay(twin).Abort();
        ForceInjury(session.Game, run, goalie: false);
        Assert.True(run.Step(haltAtInjuries: true));
        var injury = run.Injury!;
        if (open)
            Assert.False(run.BeginIntervention(injury.Team, injury.Club));

        run.Abort();

        Assert.True(run.Completed && run.Aborted);
        Assert.Null(run.Injury);
        Assert.False(run.Intervening || session.InTransaction);
        Assert.False(run.Resume());
        Assert.Equal(SaveGame.Save(twin.Game), SaveGame.Save(session.Game));
        Finish(session.StartLive());
    }

    /// <summary>
    /// Eine unterbrochene Minute geht nur mit <see cref="LiveRun.Resume"/> weiter, und nicht bei offener Aufstellung;
    /// <see cref="LiveRun.Release"/> rechnet sie ohne weiteren Halt zu Ende.
    /// </summary>
    [Fact]
    public void UnterbrocheneMinute_NurFortsetzenOderZurueckgeben()
    {
        var session = new GameSession(NewGame(1));
        var run = StartDay(session);
        Assert.Throws<InvalidOperationException>(() => run.Resume());
        ForceInjury(session.Game, run, goalie: false);
        Assert.True(run.Step(haltAtInjuries: true));
        var injury = run.Injury!;
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.Throws<InvalidOperationException>(() => run.Skip());
        Assert.False(run.BeginIntervention(injury.Team, injury.Club));
        Assert.Throws<InvalidOperationException>(() => run.Resume());
        Assert.True(run.EndIntervention());
        var day = run.Day;
        run.Release(); // ein Aufruf genügt: Rest der Minute und Rückgabe an den Spielkern
        Assert.Null(run.Injury);
        Assert.NotSame(day, run.Day);
        Finish(run);
    }

    /// <summary>
    /// Managerverein ohne eigene Reihe, während eine andere Paarung live läuft: Der Ersatz gilt noch in derselben Minute. Strafen,
    /// Verletzungen und Torschützen wählen ihn ([ORIGINAL] 0x378C5 und 0x386D1 lesen dieselben Kaderplätze), sein Spiel zählt sofort und
    /// nur einmal (Datei 0x415B7–0x41622). Die Vereinsfelder 0x18–0x1D und das leere Tor folgen der Aufstellung (0x952C, Datei 0x4151A).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OhneReihe_ErsatzGiltSofort(bool goalie)
    {
        var session = new GameSession(WithoutRows());
        var run = StartDay(session, first => first.Row is null);
        ForceInjury(session.Game, run, goalie);
        Assert.True(run.Step(haltAtInjuries: true));
        var (_, team, club, injured) = Assert.IsType<LiveInjury>(run.Injury);
        Assert.Null(team.Squad);
        var slot = club.Lineup.FindSlot(injured)!.Value;
        var position = club.Lineup.PositionOf(injured);
        var bench = club.Players.First(p => p.Role == injured.Role && p.Available && club.IsDressed(p) && !club.Lineup.Contains(p));
        var games = bench.Games;

        Assert.False(run.BeginIntervention(team, club));
        int? line = Lineup.LineOf(slot);
        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(bench, ref line, right: false, LineupGrid.Build(club.Lineup)));
        Assert.Equal(games + 1, bench.Games);
        Assert.True(run.EndIntervention());

        var live = team.PenaltyPlayers!.Players.Single(p => p.Player == bench);
        Assert.True(live.Dressed);
        Assert.Equal(position, live.Position);
        Assert.False(team.PenaltyPlayers.Players.Single(p => p.Player == injured).Dressed);
        Assert.True(run.Resume(haltAtInjuries: false));
        Assert.False(team.OpenNet);
        var (defense, attack, _) = MatchEngine.ManagedTeamValues(team.PenaltyPlayers);
        Assert.Equal((defense, attack), (team.Defense, team.Attack));
        Assert.Equal((defense, attack), MatchEngine.ClubFieldValues(club));
        Finish(run);
        Assert.Equal(games + 1, bench.Games);
    }

    /// <summary>
    /// [ORIGINAL] Ohne Ersatz für den Torhüter ist das Tor des Vereins ohne Reihe ab dem Verlassen der Aufstellung offen: 0x952C setzt
    /// DGROUP 0xDE16 = 0 (Nachbildung <c>r35_verletzung.py</c>, Abschnitt 4). Dasselbe rechnet der Spielkern ohne Halt.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OhneReihe_TorhueterOhneErsatz_TorOffen(bool halt)
    {
        var session = new GameSession(WithoutRows());
        var run = StartDay(session, first => first.Row is null);
        var team = Managed(run.Day!.Matches[0]);
        var before = team.Defense;
        Assert.False(team.OpenNet);
        ForceInjury(session.Game, run, goalie: true);
        Assert.True(run.Step(haltAtInjuries: halt));
        if (halt)
        {
            var injury = Assert.IsType<LiveInjury>(run.Injury);
            Assert.False(run.BeginIntervention(injury.Team, injury.Club));
            Assert.True(run.EndIntervention());
            Assert.True(run.Resume());
        }
        Assert.True(team.OpenNet);
        Assert.True(team.Defense.Condition < before.Condition);
        Finish(run);
    }

    private static GameState WithoutRows()
    {
        var game = NewGame(1);
        foreach (var club in ManagedClubs.Skip(1))
            game.Clubs[club].SetWatchMode(0);
        return game;
    }

    /// <summary>
    /// Bundestrainer in der WM, Torhüter bzw. Feldspieler verletzt: Der Ersatz kommt auf den Platz des Verletzten und spielt noch in
    /// derselben Minute, auch ohne Reihe (Land nicht zum Zusehen markiert, eine andere Paarung läuft live).
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void Bundestrainer_ErsatzGiltSofort(bool goalie, bool row)
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        coach.SetAutoLineup(false);
        // Das Land in der ersten Paarung (dort beginnt die Minute mit der Verletzungsprüfung), dahinter eine live gezeigte.
        var others = Enumerable.Range(NationalTeams.First, 12).Where(n => n != coach.Nation).Take(3).ToList();
        game.Clubs[coach.Nation].SetWatchMode(row ? GameState.WatchLive : GameState.WatchOff);
        game.Clubs[others[1]].SetWatchMode(GameState.WatchLive);
        LiveFixture Fixture(int home, int away) => new(game.National.RatedNation(home), game.National.RatedNation(away),
            MatchCompetition.WorldCup, KnockOut: false, game.OriginalRandom);
        var day = LiveMatchDay.Begin(game, [Fixture(coach.Nation, others[0]), Fixture(others[1], others[2])]);
        Assert.True(day.LiveDisplay);
        var match = day.Matches[0];
        Assert.Equal(row, match.Row is not null);
        Assert.True(day.Step());
        while (match.HomeTeam!.DefenseLine != 0)
            Assert.True(day.Step());

        ForceInjury(game, match.HomeTeam, goalie);
        Player? bench = null;
        var slot = default(LineupSlot);
        Assert.True(day.Step(injury =>
        {
            Assert.Null(bench);
            var (_, team, nationClub, injured) = injury;
            Assert.Equal(goalie, injured.Role == PlayerRole.Goalkeeper);
            slot = coach.Formation.FindSlot(injured)!.Value;
            Assert.False(coach.IsDressed(injured));
            var dressed = coach.DressedCount;
            Assert.Equal(NationalCoach.MaxDressed - 1, dressed);
            bench = coach.Rows.First(p => p.Role == injured.Role && coach.IsDressed(p) && !coach.Formation.Contains(p));
            int? line = Lineup.LineOf(slot);
            Assert.Equal(LineupResult.Assigned, coach.ClickPlayerInMatch(bench, ref line, right: false, nationClub));
            Assert.Equal(dressed, coach.DressedCount);
            MatchEngine.ApplyNationalLineup(team, coach);
        }));
        Assert.Same(Assert.IsType<Player>(bench), coach.Formation[slot]);
        var live = match.HomeTeam.PenaltyPlayers!.Players.Single(p => p.Player == bench);
        Assert.True(live is { Dressed: true, Played: true });
        Assert.Equal(LiveSquad.PositionOf(slot), live.Position);
        Assert.False(match.HomeTeam.OpenNet);
    }

    /// <summary>
    /// [ORIGINAL] „Eingesetzt: n“ zählt +0x0A (Datei 0x4BE99), das die Verletzung löscht (Datei 0x5C50): in der Aufstellung nach der Verletzung
    /// einer weniger, und der Verletzte hat keine Nummer mehr. Sein Platz bleibt leer, bis der Ersatz darauf steht.
    /// </summary>
    [Fact]
    public void Eingesetzt_OhneDenVerletzten()
    {
        var session = new GameSession(NewGame(1));
        var run = StartDay(session);
        var before = Managed(run.Day!.Matches[0]);
        ForceInjury(session.Game, run, goalie: false);
        var counts = session.Game.Managers.Select(m => session.Game.Clubs[m.ClubIndex]).ToDictionary(c => c, c => c.DressedCount);
        Assert.True(run.Step(haltAtInjuries: true));
        var (_, team, club, injured) = Assert.IsType<LiveInjury>(run.Injury);
        Assert.Same(before, team);
        Assert.True(club.Lineup.Contains(injured));
        Assert.False(club.IsDressed(injured));
        Assert.Equal(counts[club] - 1, club.DressedCount);
        Finish(run);
    }

    /// <summary>
    /// [ORIGINAL] Die Verletzung im Spiel löscht +0x0A auch ohne Ersatz und ohne Halt (Datei 0x5C50), +0x15 bleibt: Nach der Heilung ist der Spieler
    /// des Bundestrainers nicht wieder eingesetzt, sein Platz ist noch seiner.
    /// </summary>
    [Fact]
    public void Bundestrainer_NachDerHeilungNichtEingesetzt()
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        coach.SetAutoLineup(false);
        game.Clubs[coach.Nation].SetWatchMode(GameState.WatchLive);
        var other = Enumerable.Range(NationalTeams.First, 12).First(n => n != coach.Nation);
        var day = LiveMatchDay.Begin(game, [new LiveFixture(game.National.RatedNation(coach.Nation), game.National.RatedNation(other),
            MatchCompetition.WorldCup, KnockOut: false, game.OriginalRandom)]);
        Assert.True(day.Step());
        ForceInjury(game, day.Matches[0].HomeTeam!, goalie: false);
        Assert.True(day.Step());
        var injured = day.Matches[0].Report.Events.Last(e => e.Kind == MatchEventKind.Injury).Player!;
        var slot = Assert.IsType<LineupSlot>(coach.Formation.FindSlot(injured));
        Assert.Equal(NationalCoach.MaxDressed - 1, coach.DressedCount);

        injured.SetInjuredGames(1);
        Assert.True(PlayerInjuries.Heal(injured));
        Assert.False(coach.IsDressed(injured));
        Assert.Equal(NationalCoach.MaxDressed - 1, coach.DressedCount);
        Assert.Same(injured, coach.Formation[slot]);
    }

    /// <summary>
    /// [ORIGINAL] Ohne Live-Anzeige bleibt es bei der Aufstellung (Datei 0x5416D–0x54172 → 0x54197): Mit Dauer-Eisfeld (DGROUP 0x5A56 = 0)
    /// hält die Minute nicht.
    /// </summary>
    [Fact]
    public void OhneLiveAnzeige_KeinHalt()
    {
        var session = new GameSession(NewGame(1));
        session.Game.Options.LiveMode = GameOptions.PermanentRinkLiveMode;
        var run = StartDay(session);
        ForceInjury(session.Game, run, goalie: false);
        Assert.True(run.Step(haltAtInjuries: true));
        Assert.Null(run.Injury);
        Assert.Contains(run.Day!.Matches[0].Report.Events, e => e.Kind == MatchEventKind.Injury && e.Minute == run.Day.Minute);
        Finish(run);
    }

    /// <summary>
    /// Vier Saisonwechsel mit Live-Tagen: Der passive Manager verlässt jede Aufstellung ohne Änderung (bytegleich mit dem Zwilling ohne
    /// Halt), der aktive ersetzt jeden Verletzten von der Bank. Mit <paramref name="rowless"/> spielen zwei weitere Manager ohne eigene Reihe. Kein Hänger; Verletzte stehen nach dem Tag nicht in der Aufstellung.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void VierSaisonwechsel_MitHalten(bool active, bool rowless)
    {
        GameSession Start() => new(NewGame(3, managers: rowless ? 3 : 1));
        void Prepare(GameState game)
        {
            InjuryLineupHaltTests.Prepare(game);
            foreach (var manager in game.Managers.Skip(1))
            {
                game.Clubs[manager.ClubIndex].SetWatchMode(GameState.WatchOff);
                manager.SetMoney(Math.Max(manager.Money, 1_000_000)); // im Amt halten
            }
        }
        var session = Start();
        var twin = active ? null : Start();
        var (injuries, replaced, withoutRow) = (0, 0, 0);
        for (var season = 0; season < 4; season++)
        {
            for (var guard = 0; session.Game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saison endet nicht");
                Prepare(session.Game);
                var run = session.StartLive();
                while (!run.Completed)
                {
                    var more = true;
                    while (more)
                    {
                        more = run.Step(haltAtInjuries: true);
                        while (run.Injury is { } injury)
                        {
                            injuries++;
                            withoutRow += injury.Match.Row is null ? 1 : 0;
                            if (run.BeginIntervention(injury.Team, injury.Club) == false && active && Replace(injury))
                                replaced++;
                            run.EndIntervention();
                            more = run.Resume(haltAtInjuries: true);
                        }
                    }
                    run.Release();
                }
                Assert.All(session.Game.Managers, m => Assert.DoesNotContain(session.Game.Clubs[m.ClubIndex].Lineup.Players, p => p.InjuredGames > 0));
                if (twin is null)
                    continue;
                Prepare(twin.Game);
                Finish(twin.StartLive());
            }
            if (twin is not null)
                Assert.Equal(SaveGame.Save(twin.Game), SaveGame.Save(session.Game));
            session.Do(game => game.Seasons.StartNextSeason());
            twin?.Do(game => game.Seasons.StartNextSeason());
        }
        Assert.True(injuries > 4, $"{injuries} Verletzungen");
        Assert.Equal(active, replaced > 0);
        Assert.Equal(rowless, withoutRow > 0);
    }

    private static void Prepare(GameState game)
    {
        SquadKeeper.KeepSquads(game, extendExpired: true);
        if (game.National.WorldCupSquadTooSmall)
            game.National.AutoNominate(); // Bundestrainer mit weniger als 10 Spielern: „Tag weiter“ ist sonst abgewiesen
    }

    private static bool Replace(LiveInjury injury)
    {
        var club = injury.Club;
        if (club.Lineup.FindSlot(injury.Player) is not { } slot
            || club.Players.FirstOrDefault(p => p.Role == injury.Player.Role && p.Available && club.IsDressed(p) && !club.Lineup.Contains(p)) is not { } bench)
            return false;
        int? line = Lineup.LineOf(slot);
        return club.ClickPlayerInMatch(bench, ref line, right: false, LineupGrid.Build(club.Lineup)) == LineupResult.Assigned;
    }
}
