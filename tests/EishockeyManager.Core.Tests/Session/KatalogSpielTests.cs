using static EishockeyManager.Core.Tests.Session.KatalogProbe;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>
/// Aktionskatalog <see cref="MatchActions"/>: am Live-Halt gehört jede Aktion zur Transaktion des Tags und wirkt wie der direkte Aufruf des
/// Spielkerns; ein Abbruch verwirft sie mit dem Tag.
/// </summary>
public sealed class KatalogSpielTests
{
    private sealed record Halt(GameSession Session, LiveRun Run, LiveTeam Team, LiveClock Clock, byte[] Before);

    /// <summary>„Tag weiter“ bis zum ersten Halt an einer Managerpaarung (Abbruch nach 40 Tagen), zehn Minuten gespielt.</summary>
    private static Halt StartDay()
    {
        var session = new GameSession(Game());
        for (var day = 0; day < 40; day++)
        {
            var before = SaveGame.Save(session.Game);
            var run = session.StartLive();
            if (run.Day is not { } live)
                continue;
            for (var minute = 0; minute < 10; minute++)
                Assert.True(run.Step());
            var team = live.Matches.SelectMany(m => new[] { m.HomeTeam, m.AwayTeam }).First(t => t is { Managed: true })!;
            session.Game.Options.MatchSpeed = 30;
            session.Game.Options.LiveMode = 1;
            var clock = LiveClock.ForGame(session.Game);
            clock.BeginMatchDay();
            return new Halt(session, run, team, clock, before);
        }
        throw new InvalidOperationException("Kein Live-Halt in 40 Tagen.");
    }

    private static object Values(Halt h) => (h.Session.Game.Options.MatchSpeed, h.Session.Game.Options.LiveMode, h.Clock.Lamp, h.Clock.SavedSpeed,
        h.Clock.SavedLiveMode, h.Team.Effort, h.Team.AttackLevel, h.Team.DefenseLine, h.Team.AttackLine);

    private static byte[] PlayOn(Halt h)
    {
        while (!h.Run.Completed)
        {
            while (h.Run.Step())
            {
            }
            h.Run.Release();
        }
        return SaveGame.Save(h.Session.Game);
    }

    /// <summary>
    /// <paramref name="prepare"/> gilt für beide Läufe; danach gleiche Werte, gleiches Ergebnis und gleicher Stand am Tagesende, eine
    /// Transaktion für den ganzen Tag. Im dritten Lauf verwirft der Abbruch die Aktion.
    /// </summary>
    private static void SameAtHalt(Func<Halt, object?> kernel, Func<MatchActions, Halt, object?> action, Action<Halt>? prepare = null)
    {
        var direct = StartDay();
        prepare?.Invoke(direct);
        var untouched = Values(direct);
        var expected = kernel(direct);
        Assert.NotEqual(untouched, Values(direct));

        var halt = StartDay();
        prepare?.Invoke(halt);
        var commits = halt.Session.Commits;
        Assert.Equal(expected, action(halt.Session.Actions.Matches, halt));
        Assert.True(halt.Session.InTransaction);
        Assert.Equal(commits, halt.Session.Commits);
        Assert.Equal(Values(direct), Values(halt));
        Assert.Equal(PlayOn(direct), PlayOn(halt));
        Assert.Equal((commits + 1, 0), (halt.Session.Commits, halt.Session.Rollbacks));

        var aborted = StartDay();
        prepare?.Invoke(aborted);
        action(aborted.Session.Actions.Matches, aborted);
        aborted.Run.Abort();
        Assert.Equal(1, aborted.Session.Rollbacks);
        Assert.Equal(aborted.Before, SaveGame.Save(aborted.Session.Game));
    }

    private static void LampOn(Halt h) => h.Clock.ToggleLamp();

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.EndMatchDay))]
    public void EndMatchDay() => SameAtHalt(h => { h.Clock.EndMatchDay(); return null; }, (matches, h) => { matches.EndMatchDay(h.Clock); return null; }, LampOn);

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.BeforeOptions))]
    public void BeforeOptions() => SameAtHalt(h => { h.Clock.BeforeOptions(); return null; },
        (matches, h) => { matches.BeforeOptions(h.Clock); return null; }, LampOn);

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.AfterOptions))]
    public void AfterOptions() => SameAtHalt(h => { h.Clock.AfterOptions(); return null; },
        (matches, h) => { matches.AfterOptions(h.Clock); return null; }, LampOn);

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.ToggleLamp))]
    public void ToggleLamp() => SameAtHalt(h => { h.Clock.ToggleLamp(); return null; }, (matches, h) => { matches.ToggleLamp(h.Clock); return null; });

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.SetEffort))]
    public void SetEffort() => SameAtHalt(h => MatchIntervention.SetEffort(h.Team, 97), (matches, h) => matches.SetEffort(h.Team, 97));

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.SetAttack))]
    public void SetAttack() => SameAtHalt(h => MatchIntervention.SetAttack(h.Team, 6), (matches, h) => matches.SetAttack(h.Team, 6),
        h => h.Team.AttackLevel = 1);

    [Fact, CatalogAction(typeof(MatchActions), nameof(MatchActions.SetLine))]
    public void SetLine() => SameAtHalt(h => MatchIntervention.SetLine(h.Team, 1, 2), (matches, h) => matches.SetLine(h.Team, 1, 2),
        h => h.Team.AttackLine = 0);

    private static Club ClubOf(Halt h) => h.Run.Day!.Matches
        .SelectMany(m => new[] { (Team: m.HomeTeam, Club: m.Home), (Team: m.AwayTeam, Club: m.Away) }).Single(x => ReferenceEquals(x.Team, h.Team)).Club;

    /// <summary>
    /// Taktik: Der Einsatz des laufenden Spiels ändert sich. Aufstellung: Ohne Torhüter stellt die Neuzählung die Abwehrreihe 1 aufs Eis.
    /// </summary>
    [Theory, CatalogAction(typeof(MatchActions), nameof(MatchActions.LeaveScreen))]
    [InlineData(InterventionMode.Tactics)]
    [InlineData(InterventionMode.Lineup)]
    public void LeaveScreen(InterventionMode screen) => SameAtHalt(h =>
        {
            if (screen == InterventionMode.Tactics)
                MatchIntervention.OnTacticsLeft(h.Team, h.Team.Squad!.Tactics!);
            else
            {
                LiveLineup.Apply(h.Team, ClubOf(h));
                MatchEngine.OnLineupLeftInMatch(h.Team);
            }
            return h.Run.EndIntervention();
        }, (matches, h) =>
        {
            matches.LeaveScreen(h.Team, ClubOf(h), screen);
            return h.Run.EndIntervention();
        }, h =>
        {
            var club = ClubOf(h);
            Assert.False(h.Run.BeginIntervention(h.Team, club));
            h.Team.Effort = 3;
            club.ClearLineupSlotInMatch(LineupSlot.Goalkeeper);
            h.Team.DefenseLine = 1;
        });
}
