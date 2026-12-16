using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zugfolge an K.-o.-Terminen. Beleg: Mitschnitt FILE52 Tag 5 und 6 im Referenz-Repo
/// (<c>original/spielstaende/verlauf/file52/mitschnitt/tag06/zuege-original.tsv.gz</c>):
/// <list type="bullet">
/// <item>[ORIGINAL] Datei 0x383DF: das erste Tor der Verlängerung entscheidet die Paarung, der Rest der Minute (Strafen 0x35818) und
///   alle weiteren Minuten entfallen (Tag 6: Tor in Minute 61 an Nr 25071–25073, danach nur noch die andere Paarung).</item>
/// <item>[ORIGINAL] Datei 0x385E0: die Statistik der Poolspieler 0x18:0x114F gibt es nur in der Minutenschleife der Ligen (Tag 5
///   und 6: kein Zug an 0x04E6E/0x05112).</item>
/// <item>[ORIGINAL] Datei 0x37F8B: Torhüterminuten des Managervereins (0x874D) nur in der Minutenschleife der Ligen (Tag 5 und 6:
///   Spielerpool 2 +0x1F bleibt 240).</item>
/// </list>
/// </summary>
public class PokalterminZuegeTests
{
    private static LiveTeam Team() => new()
    {
        Defense = new PartValues(60, 60, 60),
        Attack = new PartValues(60, 60, 60),
        ClubForm = 50,
        Effort = 60,
    };

    [Fact]
    public void Verlaengerung_ErstesTorEntscheidet()
    {
        var rules = new MatchRules(KnockOut: true);
        var found = 0;
        // Machbarkeit: die Schleife sucht Saaten mit Verlängerung und Tor; ohne Fund schlägt der Test fehl statt zu hängen.
        for (var seed = 1; seed <= 400 && found < 5; seed++)
        {
            var random = OriginalRandom.FromSeed(seed);
            var report = OriginalMinutes.Play(Team(), Team(), rules, random);
            if (!report.Overtime || !report.DecidedInOvertime)
                continue;
            found++;
            var overtime = report.Events.Where(e => e.Minute > 60).ToList();
            var goals = overtime.Where(e => e.Kind == MatchEventKind.Goal).ToList();
            Assert.NotEmpty(goals);
            var decisive = goals.Min(e => e.Minute);
            // Nach dem Tor kein Ereignis mehr, auch keine Strafe derselben Minute (Strafen folgen den Abschlüssen).
            Assert.DoesNotContain(overtime, e => e.Minute > decisive);
            Assert.DoesNotContain(overtime, e => e.Kind == MatchEventKind.Penalty && e.Minute == decisive);
            Assert.Equal(1, Math.Abs(report.HomeGoals - report.AwayGoals));
            Assert.Null(report.ShootoutGoals);
        }
        Assert.True(found > 0, "Keine Saat mit Verlängerungstor in 1 … 400.");
    }

    [Fact]
    public void Verlaengerung_EntschiedenePaarungZiehtNichtMehr()
    {
        var report = new MatchReport { HomeGoals = 3, AwayGoals = 2, Overtime = true, DecidedInOvertime = true };
        var random = OriginalRandom.FromSeed(7);
        using var log = Draws.Record();
        for (var minute = 62; minute <= 70; minute++)
            OriginalMinutes.PlayMinute(Team(), Team(), new MatchRules(KnockOut: true), minute, minute <= 65 ? 65 : 70, report, random);
        Assert.Empty(log.Entries);
        Assert.Equal((3, 2), (report.HomeGoals, report.AwayGoals));
    }

    [Theory]
    [InlineData(MatchCompetition.DebCup)]
    [InlineData(MatchCompetition.Playoff)]
    [InlineData(MatchCompetition.EuropeanCup)]
    [InlineData(MatchCompetition.Relegation)]
    public void Pokaltermin_PoolspielerOhneStatistik(MatchCompetition competition)
    {
        var game = TestGames.Create();
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var clubs = game.Clubs.Where(c => c.Index < MatchEngine.FirstForeignClub && !managed.Contains(c.Index)
                                          && PlayerStatistics.FreePoolPlayers(game, c).Count > 0).Take(2).ToList();
        Assert.Equal(2, clubs.Count);
        var pool = clubs.SelectMany(c => PlayerStatistics.FreePoolPlayers(game, c)).ToList();
        var before = pool.Select(p => (p.Games, p.Goals, p.Assists)).ToList();
        var report = new MatchReport { HomeGoals = 4, AwayGoals = 3 };

        using (var log = Draws.Record())
        {
            MatchEngine.CreditPlayers(game, clubs[0], clubs[1], competition, report, game.OriginalRandom);
            Assert.Empty(log.Entries);
        }
        Assert.Equal(before, pool.Select(p => (p.Games, p.Goals, p.Assists)).ToList());

        // Gegenprobe Liga: Spiele + 1 und Züge aus dem gemeinsamen Strom.
        using (var log = Draws.Record())
        {
            MatchEngine.CreditPlayers(game, clubs[0], clubs[1], MatchCompetition.League, report, game.OriginalRandom);
            Assert.NotEmpty(log.Entries);
        }
        Assert.All(pool, p => Assert.Equal(before[pool.IndexOf(p)].Games + 1, p.Games));
    }

    [Fact]
    public void Pokaltermin_TorhueterminutenNurInDerLiga()
    {
        var game = TestGames.Create();
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var goalie = club.Lineup.Goalkeeper;
        Assert.NotNull(goalie);
        var opponent = game.Clubs.First(c => c.Index != club.Index && c.Index < MatchEngine.FirstForeignClub);
        var report = new MatchReport { HomeGoals = 2, AwayGoals = 3, Overtime = true, DecidedInOvertime = true };
        var (minutes, against) = (goalie.GoalieMinutes, goalie.GoalsAgainst);

        MatchEngine.CreditPlayers(game, club, opponent, MatchCompetition.DebCup, report, game.OriginalRandom);
        Assert.Equal((minutes, against), (goalie.GoalieMinutes, goalie.GoalsAgainst));

        MatchEngine.CreditPlayers(game, club, opponent, MatchCompetition.League, new MatchReport { HomeGoals = 2, AwayGoals = 3 },
            game.OriginalRandom);
        Assert.Equal((minutes + 60, against + 3), (goalie.GoalieMinutes, goalie.GoalsAgainst));
    }
}
