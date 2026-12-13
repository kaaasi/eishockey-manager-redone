using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Generatoren des Originals (<see cref="BorlandRandom"/>, <see cref="LRandom"/>, <see cref="OriginalRandom"/>) gegen die
/// festgehaltene Ausgabe der Nachbildung <c>tools/reverse-engineering/zufall/zufall.py</c> (Klassen <c>BorlandRand</c>,
/// <c>LRandom</c>, <c>after_second_seed</c>), die dort im 8086-Interpreter gegen die Bytes von em.exe geprüft ist. Je Startwert
/// 1.000 Züge: die ersten Werte wörtlich, alle über FNV-1a 64 (Werte als 32 Bit, Little Endian).
/// </summary>
public class OriginalZufallTests
{
    private const int Count = 1000;

    // Grenzen wie im Skript; abwechselnd je Zug.
    private static readonly (int Low, int High)[] RandomBounds =
        [(0, 9), (100, 300), (5, 1), (-28673, 0), (0, 0x8FFF), (-5, 5), (0, 32767), (1, 179)];

    private static readonly (int Low, int High)[] LRandomBounds =
        [(0, 1), (0, 4), (0, 12), (0, 110), (-3, 3), (0, 999), (0, 99999), (1, 600)];

    public static TheoryData<int, int[], uint, ulong> RandCases => new()
    {
        { 0x0000, [0, 346, 130, 10982, 1090, 11656], 0xA2E2ABD8, 0x084A64D9613D083A },
        { 0x6C4C, [32717, 17925, 14456, 7301, 14323, 204], 0x32342EA4, 0x617DAC5B384AB6C5 },
        { 0xFFFF, [19674, 22826, 13739, 4027, 10529, 13036], 0xF26CF3F7, 0xE7C14E4B4365518A },
    };

    public static TheoryData<int, int[], ulong> RandomCases => new()
    {
        { 0x0000, [0, 245, 1, -17691, -27583, 2, 7117, 54], 0xBAE10C10FDD7F41A },
        { 0x6C4C, [7, 136, 2, -21372, -14350, 1, 9135, 131], 0x80D4670DBB851136 },
        { 0xFFFF, [4, 213, 5, -24646, -18144, -4, 25308, 165], 0x6C75AB78965BF9F5 },
    };

    public static TheoryData<int, int, int, uint, int, int[], int, ulong> LoadCases => new()
    {
        { 0x0000, 100, -28542, 0x8082A52F, 3553815, [0, 2, 1, 98, -2, 166, -421, 351], 3905815, 0x32B90A94BCE9378D },
        { 0x6C4C, 255, -14216, 0x38787F0B, 3204375, [1, 0, 3, 73, 1, -497, -13, 364], 1956375, 0x1FD3F5052BE206F0 },
        { 0xFFFF, 277, -14933, 0x35ABC5A2, 1549079, [0, 0, 3, 32, 1, -131, -429, 184], 3661079, 0x9750ADD6B9417286 },
    };

    [Fact]
    public void Anfangswerte_WieImProgrammbild()
    {
        var original = new OriginalRandom();
        Assert.Equal(1u, original.Rand.State);
        Assert.Equal(0, original.LRandom.State);
    }

    [Theory]
    [MemberData(nameof(RandCases))]
    public void Rand_GleichDerNachbildung(int seed, int[] first, uint stateAfter, ulong hash)
    {
        var rand = new BorlandRandom();
        rand.Seed(seed);
        var values = Enumerable.Range(0, Count).Select(_ => rand.Rand()).ToArray();
        Assert.Equal(first, values[..first.Length]);
        Assert.Equal(stateAfter, rand.State);
        Assert.Equal(hash, Fnv(values));
    }

    [Theory]
    [MemberData(nameof(RandomCases))]
    public void Random_GleichDerNachbildung(int seed, int[] first, ulong hash)
    {
        var rand = new BorlandRandom();
        rand.Seed(seed);
        var values = Enumerable.Range(0, Count).Select(i => rand.Next(RandomBounds[i % RandomBounds.Length].Low,
            RandomBounds[i % RandomBounds.Length].High)).ToArray();
        Assert.Equal(first, values[..first.Length]);
        Assert.Equal(hash, Fnv(values));
    }

    /// <summary>
    /// Zustand nach <c>srand</c> Nr. 2 bis zur Hauptschleife (Skript <c>laden --seed</c>): Aufwärmen, Sitzungskennung aus zwei
    /// Zügen <c>random(0, 0x8FFF)</c> (der erste geht verloren), 370 Züge der Länder- und Ligamischung; danach 1.000
    /// lrandom-Züge mit wechselnden Grenzen, auch mit 32-Bit-Überlauf (Spanne ≥ 537).
    /// </summary>
    [Theory]
    [MemberData(nameof(LoadCases))]
    public void Ladepfad_GleichDerNachbildung(int seed, int warmUp, int session, uint randState, int lrandomState,
        int[] first, int lrandomAfter, ulong hash)
    {
        var original = new OriginalRandom();
        original.Rand.Seed(seed);
        Assert.Equal(warmUp, original.WarmUp());
        original.Rand.Next(0, 0x8FFF);
        Assert.Equal(session, original.Rand.Next(0, 0x8FFF) + 1);
        for (var i = 0; i < 370; i++)
            original.LRandom.Next(0, 1);
        Assert.Equal(new OriginalRandomState(randState, lrandomState), original.Capture());

        var values = Enumerable.Range(0, Count).Select(i => original.LRandom.Next(LRandomBounds[i % LRandomBounds.Length].Low,
            LRandomBounds[i % LRandomBounds.Length].High)).ToArray();
        Assert.Equal(first, values[..first.Length]);
        Assert.Equal(lrandomAfter, original.LRandom.State);
        Assert.Equal(hash, Fnv(values));
    }

    /// <summary>
    /// Nachgerechnete Zustände der DOSBox-Probe (analyse/dosbox-verlauf.md): ab Startwert 0x6C4C nach 5 Zügen
    /// 0xB7F391E9, nach 3 Zügen 0x38787F0B; lrandom nach dem Laden 3.204.375.
    /// </summary>
    [Fact]
    public void Rand_BelegteZustaende()
    {
        var rand = new BorlandRandom();
        rand.Seed(0x6C4C);
        for (var i = 0; i < 3; i++)
            rand.Rand();
        Assert.Equal(0x38787F0Bu, rand.State);
        rand.Rand();
        rand.Rand();
        Assert.Equal(0xB7F391E9u, rand.State);
    }

    /// <summary>Die Remake-Schnittstelle lehnt Grenzen außerhalb des 16-Bit-Bereichs ab, statt sie stumm abzuschneiden.</summary>
    [Fact]
    public void Next_GrenzenAusserhalbShort_Werfen()
    {
        var original = new OriginalRandom();
        Assert.Equal(0, original.Next(0, 1)); // random(0, 0): ein Zug
        Assert.InRange(original.Next(0, 32768), 0, 32767); // obere Grenze 32767 noch im Bereich
        Assert.Throws<ArgumentOutOfRangeException>(() => original.Next(0, 32769));
        Assert.Throws<ArgumentOutOfRangeException>(() => original.Next(-32769, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => original.Next(1_000_000));
    }

    [Fact]
    public void Srand_NimmtNurDieUnteren16Bit()
    {
        var rand = new BorlandRandom(0xDEAD_BEEF);
        rand.Seed(0x1234_6C4C);
        Assert.Equal(0x6C4Cu, rand.State);
    }

    [Fact]
    public void LRandom_UeberlaufWieImOriginal()
    {
        Assert.Equal(167, new LRandom().Next(0, 3_999_999));
        Assert.Equal(2, new LRandom(187_490).Next(0, 2));
        // Neuer Zustand 3.000.007; 3.000.007 · 1.000 läuft über (32 Bit): −1.294.960.296 / 4.000.000 = −323 wie im Original.
        var r = new LRandom(187_490);
        Assert.Equal(-323, r.Next(0, 999));
        Assert.Equal(3_000_007, r.State);
    }

    // ---------- Zugprotokoll ----------

    [Fact]
    public void Protokoll_VerbrauchtKeineZuege()
    {
        var plain = new OriginalRandom();
        var logged = new OriginalRandom();
        plain.Rand.Seed(0x6C4C);
        logged.Rand.Seed(0x6C4C);
        var a = Play(plain);
        int[] b;
        using (var log = Draws.Record())
        {
            using (Draws.Scope("Probe"))
                b = Play(logged);
            Assert.Equal(a.Length, log.Entries.Count);
        }
        Assert.Equal(a, b);
        Assert.Equal(plain.Capture(), logged.Capture());
    }

    [Fact]
    public void Protokoll_NenntStromGrenzenWertUndBereich()
    {
        var original = new OriginalRandom();
        original.Rand.Seed(0);
        using var log = Draws.Record();
        int first, second, third, raw;
        using (Draws.Scope("Spieltag"))
        {
            first = original.Rand.Next(0, 0x8FFF);
            using (Draws.Scope("Strafe"))
                second = original.LRandom.Next(0, 12);
            third = original.Rand.Next(5, 1);
        }
        raw = original.Rand.Rand();
        Assert.Equal(
            [
                new DrawRecord(DrawSource.Rand, 0, -28673, first, "Spieltag"),
                new DrawRecord(DrawSource.LRandom, 0, 12, second, "Spieltag/Strafe"),
                new DrawRecord(DrawSource.Rand, 5, 1, third, "Spieltag"),
                new DrawRecord(DrawSource.Rand, 0, 0x7FFF, raw, ""),
            ],
            log.Entries);
    }

    [Fact]
    public void Protokoll_AufwaermenAlsBereich()
    {
        var original = new OriginalRandom();
        original.Rand.Seed(0x6C4C);
        using var log = Draws.Record();
        var count = original.WarmUp();
        Assert.Equal(255, count);
        Assert.Equal(1, log.Count(DrawSource.Rand));
        Assert.Equal(count, log.Count(DrawSource.LRandom));
        Assert.All(log.Entries, e => Assert.Equal("Aufwärmen", e.Scope));
        Assert.Equal(new DrawRecord(DrawSource.Rand, 100, 300, 255, "Aufwärmen"), log.Entries[0]);
    }

    [Fact]
    public void Protokoll_NurWaehrendDerAufzeichnung()
    {
        var rand = new BorlandRandom();
        using (Draws.Scope("ohne Aufzeichnung"))
            rand.Rand();
        var log = Draws.Record();
        rand.Rand();
        log.Dispose();
        rand.Rand();
        Assert.Single(log.Entries);
        Assert.Equal("", log.Entries[0].Scope);
    }

    [Fact]
    public void Protokoll_VerschachtelteAufzeichnungGiltInnen()
    {
        var rand = new BorlandRandom();
        using var outer = Draws.Record();
        rand.Rand();
        using (var inner = Draws.Record())
        {
            rand.Rand();
            rand.Rand();
            Assert.Equal(2, inner.Entries.Count);
        }
        rand.Rand();
        Assert.Equal(2, outer.Entries.Count);
    }

    // ---------- Spielstand ----------

    [Fact]
    public void Spielstand_SichertBeideStroeme()
    {
        var game = TestGames.Create();
        game.OriginalRandom.Rand.Seed(0x6C4C);
        game.OriginalRandom.WarmUp();
        game.OriginalRandom.Rand.Rand();
        var before = game.OriginalRandom.Capture();

        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(before, loaded.OriginalRandom.Capture());
        Assert.Equal(game.OriginalRandom.Rand.Next(0, 99), loaded.OriginalRandom.Rand.Next(0, 99));
        Assert.Equal(game.OriginalRandom.LRandom.Next(0, 99), loaded.OriginalRandom.LRandom.Next(0, 99));
    }

    [Fact]
    public void Abbild_EnthaeltDieOriginalStroeme()
    {
        var game = TestGames.Create();
        game.OriginalRandom.Rand.Seed(7);
        var snapshot = game.CaptureRng();
        Assert.Equal(snapshot, game.CaptureRng());
        var expected = game.OriginalRandom.Rand.Next(0, 1000);
        game.OriginalRandom.LRandom.Next(0, 4);
        Assert.NotEqual(snapshot, game.CaptureRng());
        game.RestoreRng(snapshot);
        Assert.Equal(snapshot, game.CaptureRng());
        Assert.Equal(expected, game.OriginalRandom.Rand.Next(0, 1000));
    }

    private static int[] Play(OriginalRandom original) =>
    [
        original.Rand.Next(0, 9),
        original.LRandom.Next(0, 4),
        original.Rand.Rand(),
        original.LRandom.Next(0, 110),
        original.LRandom.Next(-3, 3),
    ];

    private static ulong Fnv(IEnumerable<int> values)
    {
        var hash = 0xCBF29CE484222325UL;
        foreach (var value in values)
        {
            foreach (var b in BitConverter.GetBytes(value))
            {
                hash ^= b;
                hash = unchecked(hash * 0x100000001B3UL);
            }
        }
        return hash;
    }
}
