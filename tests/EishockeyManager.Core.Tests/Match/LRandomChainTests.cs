namespace EishockeyManager.Core.Tests;

/// <summary>
/// gesammelte P3 (lrandom an einer Stelle) und (weitere aufeinanderfolgende
/// lrandom-Züge, <c>docs/archiv/analyse/abgleich-dosbox.md</c> §2.5).
/// </summary>
public class LRandomChainTests
{
    /// <summary>Alle Zustände des Zyklus der lrandom-Folge (15.625; nach zwei Schritten ab 0 liegt der Zustand darin).</summary>
    private static readonly Lazy<int[]> Cycle = new(() =>
    {
        var r = new LRandom();
        r.Next(0, 1);
        r.Next(0, 1);
        var start = r.State;
        var states = new List<int>();
        do
        {
            states.Add(r.State);
            r.Next(0, 1);
        }
        while (r.State != start);
        return [.. states];
    });

    /// <summary>
    /// [ORIGINAL] Datei 0xBFD5: x = (16 · x + 167) mod 4.000.000 läuft nach zwei Schritten auf einem Zyklus von 15.625
    /// Zuständen (16 gerade, modulo 5^6 umkehrbar).
    /// </summary>
    [Fact]
    public void LRandom_LaeuftAufZyklus()
    {
        Assert.Equal(15_625, Cycle.Value.Length);
        var r = new LRandom(Cycle.Value[^1]);
        r.Next(0, 1);
        Assert.Equal(Cycle.Value[0], r.State);
    }

    /// <summary>
    /// Strafminuten aus dem Strom: [ORIGINAL] Datei 0x358B7–0x3592D, drei lrandom-Züge unmittelbar hintereinander
    /// (<see cref="OriginalMatch.PenaltyMinutes"/> über <see cref="OriginalStreamRandom"/>). Über den Zyklus wie im DOSBox-Beleg
    /// `runde-17` (<c>docs/archiv/analyse/abgleich-dosbox.md</c> §2): erster Weg 122 von 1.202 Lagen 5 Minuten, zweiter Weg bei
    /// Einsatz 40 53 von 192 – zusammen 12,55 % statt 1/16.
    /// </summary>
    [Fact]
    public void Strafminuten_FuenfMinutenWieImZyklus()
    {
        int five = 0, total = 0;
        foreach (var start in Cycle.Value)
        {
            var streams = new OriginalRandom();
            streams.LRandom.Restore(start);
            var minutes = OriginalMatch.PenaltyMinutes(40, firstBoxSlotFree: true, streams.AsRandom());
            if (minutes == 0)
                continue;
            total++;
            five += minutes == 5 ? 1 : 0;
        }
        Assert.Equal((122 + 53, 1202 + 192), (five, total));
    }

    private static (int Hit, int Total) CountOverCycle(Func<Func<int, int, int>, bool?> trial)
    {
        int hit = 0, total = 0;
        foreach (var start in Cycle.Value)
        {
            var r = new LRandom(start);
            var result = trial(r.Next);
            if (result is null)
                continue;
            total++;
            hit += result.Value ? 1 : 0;
        }
        return (hit, total);
    }

    /// <summary>
    /// (R812 P3-3), Kette: [ORIGINAL] Datei 0x358B7–0x35A0D: nach der Strafe d3 = lrandom(0, 15), dann ohne Zug dazwischen
    /// der Kettenzug lrandom(0, 3) = 0 und im Aufruf 0x35C8B für den Gegner wieder d1 = lrandom(0, 12), d2 = lrandom(0, 110 − Einsatz).
    /// Über den Zyklus folgt einer Kette bei Einsatz 40 in 41 von 360 Lagen eine Strafe (11,4 % statt 9,0 % unabhängig).
    /// Je Strafe sind das 2,9 statt 2,25 % Kettenstrafen; das Remake zieht wie das Original aus dem Strom.
    /// </summary>
    [Fact]
    public void Chain_PenaltyAfterChainDraw_OverCycle()
    {
        const int effort = 40;
        var (chained, penalties) = CountOverCycle(draw =>
        {
            if (draw(0, 12) != 0 && draw(0, 110 - effort) != 0)
                return null;
            draw(0, 15);
            return draw(0, 3) == 0;
        });
        Assert.Equal(1394, penalties);
        Assert.Equal(360, chained);
        var (second, chains) = CountOverCycle(draw =>
        {
            if (draw(0, 12) != 0 && draw(0, 110 - effort) != 0)
                return null;
            draw(0, 15);
            if (draw(0, 3) != 0)
                return null;
            return draw(0, 12) == 0 || draw(0, 110 - effort) == 0;
        });
        Assert.Equal((41, 360), (second, chains));
    }

    /// <summary>
    /// Chancen: [ORIGINAL] Datei 0xA387–0xA3EC: je Punkt von tH, dann je Punkt von tG lrandom(1, 20) = 1, ohne andere Züge
    /// dazwischen. Über den Zyklus weicht die Wahrscheinlichkeit einer Heim- bzw. Gastchance für tH = tG = 1 … 10 höchstens um
    /// 1,1 % (relativ) von der unabhängigen ab – keine Änderung nötig.
    /// </summary>
    [Fact]
    public void ChanceLoop_CouplingBelowOnePointTwoPercent()
    {
        for (var points = 1; points <= 10; points++)
        {
            var n = points;
            var (home, total) = CountOverCycle(draw =>
            {
                var hit = false;
                for (var i = 0; i < n; i++)
                    hit |= draw(1, 20) == 1;
                return hit;
            });
            var independent = 1 - Math.Pow(19.0 / 20, n);
            var share = (double)home / total;
            Assert.InRange(share / independent, 0.988, 1.012);
        }
    }
}
