using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Aufdecken der DEB-Pokal-Auslosung „live“ (A271, A274) aus dem gemeinsamen rand-Strom.
/// [ORIGINAL] Je Platz random(0, n − 1), bis ein noch verdeckter Platz kommt (erste Runde Datei 0x3452C–0x345A3, weitere Runden
/// 0x34A20–0x34A9C); das Endspiel (weniger als vier Plätze) gilt ohne Frage als „live“ (Datei 0x33BC3 → 0x33E54), ohne
/// Anzeigeschalter DEB-Pokal (DGROUP 0x227 = 0) wird nicht aufgedeckt (Datei 0x33BAB–0x33BBA). Vorher rot: die Reihenfolge kam
/// im Bildschirm aus <c>new System.Random(seed)</c>, das Endspiel zog nicht.
/// </summary>
public class DebCupAufdeckenTests
{
    /// <summary>Zug für Zug wie das Original: random(0, n − 1) bis ein verdeckter Platz kommt, jeder Platz genau einmal.</summary>
    [Theory]
    [InlineData(32, 1u)]
    [InlineData(16, 77u)]
    [InlineData(2, 12345u)]
    public void RevealOrder_ZiehtBisVerdeckterPlatz(int count, uint state)
    {
        var random = OriginalRandom.FromState(state);
        var reference = new BorlandRandom(state);
        var expected = new List<int>();
        var draws = 0;
        while (expected.Count < count)
        {
            var slot = reference.Next(0, count - 1);
            draws++;
            if (!expected.Contains(slot))
                expected.Add(slot);
        }

        using var log = Draws.Record();
        var order = DebCup.RevealOrder(random, count);

        Assert.Equal(expected, order);
        Assert.Equal(Enumerable.Range(0, count), order.Order());
        Assert.Equal(draws, log.Count(DrawSource.Rand));
        Assert.All(log.Entries, e => Assert.Equal((DrawSource.Rand, 0, count - 1), (e.Source, e.Low, e.High)));
        Assert.Equal(reference.State, random.Rand.State);
    }

    /// <summary>„Aber klar“ ist ein Ereignis des Spielkerns: es zieht aus <see cref="GameState.OriginalRandom"/>.</summary>
    [Fact]
    public void OnDebCupDrawLive_ZiehtAusDemGemeinsamenStrom()
    {
        var game = TestGames.Create();
        var copy = OriginalRandom.FromState(game.OriginalRandom.Capture());

        var order = game.Cups.OnDebCupDrawLive(DebCup.Teams);

        Assert.Equal(DebCup.RevealOrder(copy, DebCup.Teams), order);
        Assert.Equal(copy.Capture(), game.OriginalRandom.Capture());
    }

    /// <summary>Endspiel: die Auslosung zieht die Aufdeckreihenfolge der zwei Plätze sofort (ohne Frage), nur mit Anzeige.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Endspiel_DecktOhneFrageAuf_NurMitAnzeige(bool shown)
    {
        var game = TestGames.Create();
        game.Options.ShowDebCup = shown;
        CupDrawStep? final = null;
        var draws = new List<CupDrawStep>();
        for (var i = 0; i < 2000 && final is null && game.Seasons.Phase == SeasonPhase.Running; i++)
        {
            var steps = game.Seasons.Continue();
            draws.AddRange(steps.OfType<CupDrawStep>());
            final = draws.FirstOrDefault(s => s.Competition == Competition.DebCup && s.Round == DebCup.RoundCount - 1);
        }

        Assert.NotNull(final);
        Assert.Equal(2, final!.Slots.Count);
        if (shown)
            Assert.Equal([0, 1], final.Reveal!.Order());
        else
            Assert.Null(final.Reveal);
        Assert.All(draws.Where(s => s != final), s => Assert.Null(s.Reveal)); // ab vier Plätzen entscheidet die Frage
    }
}
