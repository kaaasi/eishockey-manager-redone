using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Züge des Penaltyschießens mit Darstellung 0. [ORIGINAL] 0x3901B ruft je Schuss die Torszene 0x53C57; unter Geschwindigkeit 70 meldet der Reporter
/// 0x52520 den Schuss und zieht je Zeile lrandom(0, 1). Schüsse und Endstände beider Ströme aus <c>r36_funde_live.py</c>, Abschnitt 2 (Bytes von
/// em.exe mit beiden Generatoren, rand = 12345, lrandom = 67890). Vorher blieb lrandom stehen.
/// </summary>
public sealed class ShootoutReporterDrawsTests
{
    private const uint Rand = 12345;
    private const int LRandom = 67890;

    private static (IReadOnlyList<ShootoutShot> Shots, (int, int) Goals, OriginalRandom Random) Play(int speed, int dressed = 22, bool managed = true, int liveMode = 0)
    {
        var random = OriginalRandom.FromState(Rand, LRandom);
        var report = new MatchReport();
        var home = managed
            ? new LiveTeam { Managed = true, Squad = OriginalSquads.Create(OriginalSquads.From(dressed)), Scorers = new ScorerRegister() }
            : new LiveTeam();
        var goals = OriginalMinutes.Shootout(random, watched: true, report, new GameOptions { LiveMode = liveMode, MatchSpeed = speed }, home, new LiveTeam());
        return (OriginalMinutes.ShootoutShots(report), goals, random);
    }

    /// <summary>Stand, beide Ströme und Züge je Schuss: 4 bei der Mannschaft des Managers, sonst 3, ab Geschwindigkeit 70 keiner.</summary>
    [Theory]
    [InlineData(0, 22, true, 3, 2, 2597361514u, 397335, 4, 3)]
    [InlineData(60, 22, true, 3, 2, 2597361514u, 397335, 4, 3)]
    [InlineData(70, 22, true, 3, 2, 2597361514u, 67890, 0, 0)]
    [InlineData(80, 22, true, 3, 2, 2597361514u, 67890, 0, 0)]
    [InlineData(30, 3, true, 3, 0, 1712098252u, 397335, 4, 3)]
    [InlineData(30, 0, true, 3, 0, 1712098252u, 1430295, 0, 3)]
    [InlineData(30, 22, false, 3, 0, 1712098252u, 3767575, 3, 3)]
    public void Draws_MatchOriginal(int speed, int dressed, bool managed, int homeGoals, int awayGoals, uint rand, int lrandom, int homeDraws, int awayDraws)
    {
        var (shots, goals, random) = Play(speed, dressed, managed);
        Assert.Equal((homeGoals, awayGoals), goals);
        Assert.Equal((rand, lrandom), (random.Rand.State, random.LRandom.State));
        Assert.All(shots, s => Assert.Equal(s.Side == 0 ? homeDraws : awayDraws, s.Winks?.Count ?? 0));
    }

    /// <summary>Schussfolge und Schützen der Nachbildung; mit höchstens drei Eingesetzten der zuletzt gewählte Kaderplatz (hier 0).</summary>
    [Fact]
    public void Shots_NameShooterOfManagedClub()
    {
        var (shots, _, _) = Play(0);
        Assert.Equal([(1, false), (0, true), (1, true), (0, true), (1, false), (0, false), (1, false), (0, true), (1, true), (0, false)],
            shots.Select(s => (s.Side, s.Goal)));
        Assert.Equal("SPIELER11", shots[1].Shooter?.Name);
        Assert.All(shots, s => Assert.Equal(s.Side == 0, s.Shooter is not null));
        Assert.All(Play(30, dressed: 3).Shots.Where(s => s.Side == 0), s => Assert.Equal("SPIELER0", s.Shooter?.Name));
    }

    /// <summary>[ORIGINAL] Mit Torszenen (Darstellung 1, 2) ist DGROUP 0x5A56 = 0 (Datei 0x39384): Der Reporter schweigt.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WithScenes_ReporterIsSilent(int liveMode)
    {
        var (shots, _, random) = Play(0, liveMode: liveMode);
        Assert.Equal(LRandom, random.LRandom.State);
        Assert.All(shots, s => Assert.Null(s.Winks));
    }
}
