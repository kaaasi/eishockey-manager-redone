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
    private static LiveRun StartDay(GameSession session)
    {
        for (var day = 0; day < 60; day++)
        {
            var run = session.StartLive();
            while (!run.Completed)
            {
                var first = run.Day!.Matches[0];
                if (first.Row is not null && first.HomeTeam!.Managed != first.AwayTeam!.Managed && run.Day.LiveDisplay)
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
    private static void ForceInjury(GameState game, LiveRun run, bool goalie)
    {
        var team = Managed(run.Day!.Matches[0]);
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
        run.Release();
        Assert.Null(run.Injury);
        Finish(run);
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
    /// Halt), der aktive ersetzt jeden Verletzten von der Bank. Kein Hänger; Verletzte stehen nach dem Tag nicht in der Aufstellung.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_MitHalten(bool active)
    {
        var session = new GameSession(NewGame(3, managers: 1));
        var twin = active ? null : new GameSession(NewGame(3, managers: 1));
        var (injuries, replaced) = (0, 0);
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
