using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielkern aus den Original-Strömen: die Spielrechnung (<c>MatchEngine*</c>) zieht <c>random(lo, hi)</c> aus rand und
/// <c>lrandom(lo, hi)</c> aus lrandom (<see cref="GameState.OriginalRandom"/>);
/// Aufwärmen 0x25AF9 vor jedem Drittel (Datei 0x37A8C–0x37A92).
/// </summary>
public class OriginalSpielkernTests
{
    private static List<LiveFixture> FirstLeagueDay(GameState game) =>
        [.. game.Schedules.OrderBy(s => s.Key).SelectMany(s => s.Value[0].Matches.Select(m =>
            new LiveFixture(game.Clubs[m.Home], game.Clubs[m.Away], MatchCompetition.League, false, game.Random)))];

    /// <summary>
    /// Die Spielrechnung zieht aus den Original-Strömen. Die Spielabrechnung 0x544C0 der Managervereine (Zuschauer, Reihen;
    /// <c>MatchGate.cs</c>) zieht über die Übergangsschnittstelle <see cref="GameState.Random"/> ebenfalls aus rand.
    /// </summary>
    [Fact]
    public void Ligaspieltag_ZiehtAusDenOriginalStroemen()
    {
        var game = TestGames.Create(3);
        var original = game.OriginalRandom.Capture();
        using var log = Draws.Record();

        var reports = MatchEngine.PlayMatchDay(game, FirstLeagueDay(game));

        Assert.NotEmpty(reports);
        Assert.NotEqual(original, game.OriginalRandom.Capture());
        // [ORIGINAL] Torchancen 0x9F5C, Abschluss 0xA484 und Strafen 0x35818 ziehen lrandom.
        Assert.Contains(log.Entries, e => e.Source == DrawSource.LRandom && (e.Low, e.High) == (1, 20));
        Assert.Contains(log.Entries, e => e.Source == DrawSource.LRandom && (e.Low, e.High) == (550, 850));
        Assert.Contains(log.Entries, e => e.Source == DrawSource.LRandom && (e.Low, e.High) == (0, 12));
        Assert.DoesNotContain(log.Entries, e => e.Source == DrawSource.Rand && (e.Low, e.High) is (1, 20) or (550, 850));
    }

    [Fact]
    public void Ligaspieltag_AufwaermenEinmalJeDrittelFuerAllePaarungen()
    {
        var game = TestGames.Create(3);
        using var log = Draws.Record();

        MatchEngine.PlayMatchDay(game, FirstLeagueDay(game));

        var loop = log.Entries.Where(e => e.Scope.StartsWith("Minutenschleife", StringComparison.Ordinal)).ToList();
        var warmUps = loop.Where(e => e.Scope == "Minutenschleife/Aufwärmen" && e.Source == DrawSource.Rand).ToList();
        Assert.Equal(3, warmUps.Count);
        Assert.All(warmUps, e => Assert.Equal((100, 300), (e.Low, e.High)));
        // Der erste Zug der Minutenschleife ist das Aufwärmen; danach k verworfene lrandom(0, 1).
        Assert.Equal(warmUps[0], loop[0]);
        Assert.All(loop.Skip(1).Take(warmUps[0].Value), e => Assert.Equal((DrawSource.LRandom, 0, 1), (e.Source, e.Low, e.High)));
        Assert.Equal(warmUps.Sum(w => w.Value),
            log.Entries.Count(e => e.Scope == "Minutenschleife/Aufwärmen" && e.Source == DrawSource.LRandom));
    }

    [Fact]
    public void EigenerGenerator_LaesstOriginalStroemeUnberuehrt()
    {
        var game = TestGames.Create(3);
        var lrandom = game.OriginalRandom.LRandom.State;
        var own = new Random(5);
        var fixtures = FirstLeagueDay(game).Select(f => f with { Random = own }).ToList();

        MatchEngine.PlayMatchDay(game, fixtures);

        // Die Spielabrechnung 0x544C0 (MatchGate.cs) zieht rand über GameState.Random; lrandom zieht nur die Spielrechnung.
        Assert.Equal(lrandom, game.OriginalRandom.LRandom.State);
    }

    [Fact]
    public void Wanderung_ZiehtNurLRandom()
    {
        var game = TestGames.Create(3);
        var before = game.OriginalRandom.Rand.State;
        using var log = Draws.Record();

        MatchEngine.DriftTeamValues(game, TeamValueDrift.Weekly);

        Assert.Equal(before, game.OriginalRandom.Rand.State);
        Assert.NotEmpty(log.Entries);
        Assert.All(log.Entries, e => Assert.Equal(DrawSource.LRandom, e.Source));
    }

    [Fact]
    public void StromAlsRandom_RandomUndLRandomGetrennt()
    {
        var streams = new OriginalRandom();
        var random = streams.AsRandom();
        Assert.Same(random, streams.AsRandom());
        var rand = new BorlandRandom();
        var lrandom = new LRandom();

        Assert.Equal(rand.Next(3, 9), OriginalMatch.Rnd(random, 3, 9));
        Assert.Equal(lrandom.Next(3, 9), OriginalMatch.LRnd(random, 3, 9));
        Assert.Equal(rand.Next(0, 4), random.Next(5));
        Assert.Equal(rand.Next(7, 7), random.Next(7, 7));
        Assert.Equal((rand.State, lrandom.State), (streams.Rand.State, streams.LRandom.State));
    }
}
