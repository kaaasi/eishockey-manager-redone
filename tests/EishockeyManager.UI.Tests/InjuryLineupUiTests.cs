using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// [ORIGINAL] Verletzt sich ein Spieler eines Managers bei Live-Anzeige, meldet es der Reporter, und die Aufstellung öffnet sich von selbst
/// (Datei 0x5411E–0x54192 → 0x5434C, Modus 1); danach rechnet die Minute mit ihr weiter.
/// </summary>
public sealed class InjuryLineupUiTests
{
    /// <summary>Zwei Manager, bis zu einem Live-Ligaspieltag, dessen erste Paarung genau einen Managerverein hat, Minute 1 gerechnet.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live) StartDay(int speed)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var club in new[] { 2, 5 })
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", Head = 0, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        game.Options.MatchSpeed = speed;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var guard = 0; guard < 20000; guard++)
        {
            if (d.Host.Current is MainMenuScreen)
                d.NextDay();
            else if (d.Host.Current is LiveMatchScreen { Session.Day: { } day } live
                     && day.Matches[0] is { Row: not null } first && first.HomeTeam!.Managed != first.AwayTeam!.Managed)
            {
                while (day.Minute < 1)
                    d.Frame();
                return (d, live);
            }
            else if (d.Host.Current is LiveMatchScreen)
                d.Press(Key.Escape);
            else
                d.Frame();
        }
        throw new InvalidOperationException("kein passender Live-Ligaspieltag");
    }

    private static LiveTeam Managed(LiveMatch match) => match.HomeTeam!.Managed ? match.HomeTeam : match.AwayTeam!;

    /// <summary>Stellt nur den rand-Strom: Die nächste Minute beginnt mit einer Verletzung in der ersten Paarung.</summary>
    private static void ForceInjury(LiveMatchScreen live, GameState game, bool goalie)
    {
        var team = Managed(live.Session.Day!.Matches[0]);
        var limit = 20 * Math.Clamp(60 - team.ManagerValue, 0, 40) + 200 * team.PenaltyPlayers!.Difficulty + 200;
        for (var seed = 0; seed < 2_000_000; seed++)
        {
            var random = OriginalRandom.FromSeed(seed);
            var state = random.Capture();
            if (OriginalMatch.Rnd(random, 0, limit) != 0 || OriginalMinutes.PenalizedPlayer(team, random) is not { } player || player.Goalie != goalie)
                continue;
            game.OriginalRandom.Restore(state with { LRandom = game.OriginalRandom.LRandom.State });
            return;
        }
        throw new InvalidOperationException("Kein Zufallszustand mit Verletzung gefunden.");
    }

    private static LineupScreen RunToLineup(ScreenDriver d, LiveMatchScreen live)
    {
        for (var i = 0; !live.Session.Run.Intervening; i++)
        {
            Assert.True(i < 5000, "Die Aufstellung öffnet sich nicht.");
            d.Frame();
        }
        return Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host));
    }

    /// <summary>
    /// Zwei Verletzungen in einem Spiel im Schnelldurchlauf (Geschwindigkeit 70: [ORIGINAL] Datei 0x5416D fragt sie nicht ab): Die
    /// Aufstellung öffnet sich jedes Mal. Ohne Änderung verlassen, ist der Spielstand am Ende des Tags bytegleich mit dem Zwilling, dessen
    /// Minuten ohne Halt laufen; kein Hänger.
    /// </summary>
    [GameDataFact]
    public void Verletzung_OeffnetAufstellung_OhneAenderungGleichesErgebnis()
    {
        var (d, live) = StartDay(LiveClock.FastSpeed);
        var (twin, twinLive) = StartDay(LiveClock.FastSpeed);
        var forced = 0;
        while (live.Session.Day is { Running: true } day && day.Minute < 60)
        {
            if (forced == 0 && Managed(day.Matches[0]).DefenseLine == 0 || forced == 1 && day.Minute == 45)
            {
                ForceInjury(live, d.Host.View.Game, goalie: forced == 0);
                ForceInjury(twinLive, twin.Host.View.Game, goalie: forced == 0);
                forced++;
            }
            Assert.True(twinLive.Session.Step());
            var minute = day.Minute;
            for (var guard = 0; live.Session.Day is { } running && running.Minute == minute || live.Session.Run.Injury is not null; guard++)
            {
                Assert.True(guard < 5000, "Hänger");
                if (live.Session.Run.Intervening)
                {
                    Assert.True(Assert.IsType<LineupScreen>(LiveIntervention.Current(d.Host)).InMatch);
                    d.RightClick(5, 5);
                    Assert.Same(live, d.Host.Current);
                }
                else
                    d.Frame();
            }
        }
        Assert.Equal(2, forced);
        Assert.True(live.InjuryLineups >= 2);
        Assert.Equal(live.InjuryLineups, live.Interventions);
        foreach (var driver in new[] { d, twin })
            for (var guard = 0; driver.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 5000, "Hänger");
                driver.Press(Key.Enter);
            }
        Assert.Equal(SaveGame.Save(twin.Host.View.Game), SaveGame.Save(d.Host.View.Game));
    }

    /// <summary>
    /// Mit Meldungen (Geschwindigkeit 60): erst „Verletzt:“ im Reporterkasten, dann die Aufstellung; die Meldung kommt nicht doppelt. Der
    /// Platz des verletzten Torhüters ist leer ([ORIGINAL] Datei 0x403FA–0x4041F), der Ersatz spielt noch in derselben Minute.
    /// </summary>
    [GameDataFact]
    public void Torhueter_MeldungDannAufstellung_ErsatzSpieltWeiter()
    {
        var (d, live) = StartDay(speed: 60);
        var day = live.Session.Day!;
        for (var guard = 0; Managed(day.Matches[0]).DefenseLine != 0 || live.ReporterState.Busy; guard++)
        {
            Assert.True(guard < 50000);
            d.Frame();
        }
        ForceInjury(live, d.Host.View.Game, goalie: true);
        var screen = RunToLineup(d, live);
        var injury = live.Session.Run.Injury!;
        var minute = day.Minute;
        Assert.Equal(PlayerRole.Goalkeeper, injury.Player.Role);
        Assert.Equal((minute, injury.Match.Home.Index, ReporterEvent.Injury), live.MessagesShown[^1]);
        Assert.Equal(injury.Club.Index, d.Host.View.Game.ActiveManager.ClubIndex);

        var club = injury.Club;
        Assert.Null(screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        d.Click(LineupScreen.GoalieBox.X + 5, LineupScreen.GoalieBox.Y + 5);
        Assert.Equal(Lineup.GoalkeeperLine, screen.SelectedLine);
        var row = TeamUi.Rows(club).ToList().FindIndex(p => p.Role == PlayerRole.Goalkeeper && p.Available && club.IsDressed(p));
        var substitute = TeamUi.Rows(club)[row];
        d.Click(60, Enumerable.Range(0, 240).First(y => LineupScreen.RowAt(y) == row) + 3);
        Assert.Empty(screen.MessageLines);
        Assert.Same(substitute, club.Lineup.Goalkeeper);
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.True(injury.Team.Squad!.Players.Single(p => p.Player == substitute) is { Dressed: true, Position: 1 });
        Assert.Equal(minute, day.Minute);

        for (var guard = 0; day.Minute < minute + 2; guard++)
        {
            Assert.True(guard < 50000, "Hänger");
            if (live.Session.Run.Intervening)
                d.RightClick(5, 5);
            else
                d.Frame();
        }
        Assert.Single(live.MessagesShown, m => m.Minute == minute && m.Event == ReporterEvent.Injury);
        Assert.Equal(1, live.InjuryLineups);
    }

    /// <summary>
    /// Meldungen in einer unterbrochenen Minute lassen den gemeinsamen lrandom-Strom stehen; am Minutenende sind dieselben Züge gefallen
    /// wie ohne Unterbrechung.
    /// </summary>
    [Fact]
    public void Zwinkern_InUnterbrochenerMinute_ZiehtErstDanach()
    {
        var options = new GameOptions { MatchSpeed = 50 };
        var (shared, plain) = (new LRandom(4711), new LRandom(4711));
        var interrupted = new LiveReporter(options, shared);
        interrupted.DetachWink();
        interrupted.DetachWink();
        var frames = interrupted.Message("VEREIN", ReporterEvent.Injury, "SPIELER", null, null).Count();
        Assert.Equal(4711, shared.State);
        interrupted.AttachWink();
        Assert.Equal(new LiveReporter(options, plain).Message("VEREIN", ReporterEvent.Injury, "SPIELER", null, null).Count(), frames);
        Assert.NotEqual(4711, plain.State);
        Assert.Equal(plain.State, shared.State);
        interrupted.AttachWink();
        Assert.Equal(plain.State, shared.State);
    }
}
