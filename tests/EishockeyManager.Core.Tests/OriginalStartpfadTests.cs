using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Uhr und Startpfad des Originals (<see cref="OriginalClock"/>, <see cref="OriginalRandom.StartProgram"/>) gegen die festgehaltene
/// Ausgabe der Nachbildung <c>tools/reverse-engineering/zufall/zufall.py</c> (<c>Clock.time</c>, <c>after_second_seed</c>; dort im
/// 8086-Interpreter gegen die Bytes von em.exe geprüft). Je Uhrzeit danach 1.000 Züge je Strom mit wechselnden Grenzen: die ersten
/// Werte wörtlich, alle über FNV-1a 64 (wie <see cref="OriginalZufallTests"/>).
/// </summary>
public class OriginalStartpfadTests
{
    private const int Count = 1000;

    private static readonly (int Low, int High)[] RandomBounds =
        [(0, 9), (100, 300), (5, 1), (-28673, 0), (0, 0x8FFF), (-5, 5), (0, 32767), (1, 179)];

    private static readonly (int Low, int High)[] LRandomBounds =
        [(0, 1), (0, 4), (0, 12), (0, 110), (-3, 3), (0, 999), (0, 99999), (1, 600)];

    /// <summary>DOS-Uhr → <c>time(0)</c>; Sommerzeit der Bibliothek (US-Regel): Beginn 3. April 1994 02:00, Ende 31. Oktober 1993 02:00.</summary>
    public static TheoryData<string, uint> ClockCases => new()
    {
        { "1993-09-10T08:00:00", 747_662_400 },
        { "1994-04-03T02:30:15", 765_354_615 },
        { "1993-10-31T01:59:59", 752_047_199 },
        { "1993-10-31T02:00:00", 752_050_800 },
        { "2026-12-11T17:45:13", 1_797_029_113 },
        { "1993-01-01T00:00:00", 725_864_400 },
    };

    /// <summary>Drei Uhrzeiten: Aufwärmzahl, Sitzungskennung, Zustände nach dem Startpfad, danach 1.000 Züge je Strom.</summary>
    public static TheoryData<string, int, int, uint, int, int[], ulong, int[], ulong> StartCases => new()
    {
        {
            "1993-09-10T08:00:00", 119, -13366, 0x3BCA046F, 203_543,
            [8, 213, 5, -14201, -16144, -5], 0xBED225C79DB72E52, [1, 0, 5, 3, 0, -158], 0x0ECFD7ADF21B11D8
        },
        {
            "1994-04-03T02:30:15", 270, -28543, 0x708389BA, 2_949_655,
            [4, 169, 5, -14267, -26310, 5], 0x98EB50CD14D0C48E, [1, 3, 5, 36, -2, 461], 0xCD2709672ECDCDAC
        },
        {
            "2026-12-11T17:45:13", 249, -21521, 0x1BEF6154, 762_903,
            [2, 124, 4, -17543, -4656, -3], 0x8903FB8308A89A6B, [0, 4, 2, 64, -1, -272], 0xA136DF13A16C24CB
        },
    };

    [Theory]
    [MemberData(nameof(ClockCases))]
    public void Uhr_GleichDerNachbildung(string local, uint time)
    {
        Assert.Equal(time, OriginalClock.Time(DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [MemberData(nameof(StartCases))]
    public void Startpfad_GleichDerNachbildung(string local, int warmUp, int session, uint randState, int lrandomState,
        int[] firstRandom, ulong randomHash, int[] firstLRandom, ulong lrandomHash)
    {
        var original = new OriginalRandom();
        var mix = original.StartProgram(OriginalClock.Seed(DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(warmUp, mix.WarmUp);
        Assert.Equal(session, mix.SessionId);
        Assert.Equal(new OriginalRandomState(randState, lrandomState), original.Capture());

        var random = Enumerable.Range(0, Count)
            .Select(i => original.Rand.Next(RandomBounds[i % RandomBounds.Length].Low, RandomBounds[i % RandomBounds.Length].High))
            .ToArray();
        var lrandom = Enumerable.Range(0, Count)
            .Select(i => original.LRandom.Next(LRandomBounds[i % LRandomBounds.Length].Low, LRandomBounds[i % LRandomBounds.Length].High))
            .ToArray();
        Assert.Equal(firstRandom, random[..firstRandom.Length]);
        Assert.Equal(randomHash, Fnv(random));
        Assert.Equal(firstLRandom, lrandom[..firstLRandom.Length]);
        Assert.Equal(lrandomHash, Fnv(lrandom));
    }

    [Fact]
    public void Startpfad_SetztBeideStroemeNeu()
    {
        var a = new OriginalRandom();
        a.Rand.Seed(0x1234);
        a.LRandom.Next(0, 99);
        var b = new OriginalRandom();
        a.StartProgram(0x6C40);
        b.StartProgram(0x6C40);
        Assert.Equal(b.Capture(), a.Capture());
    }

    [Fact]
    public void Startpfad_NurUntere16BitWirken()
    {
        Assert.Equal(NewGame.StartOrder(0x6C40), NewGame.StartOrder(0x2C8F_6C40));
        Assert.Equal(new OriginalRandom().StartProgram(0x6C40), new OriginalRandom().StartProgram(0x2C8F_6C40), new MixComparer());
    }

    [Fact]
    public void Startpfad_Protokoll()
    {
        var original = new OriginalRandom();
        using var log = Draws.Record();
        var mix = original.StartProgram(0x6C40);
        Assert.Equal(1 + 2, log.Count(DrawSource.Rand));
        Assert.Equal(mix.WarmUp + OriginalRandom.MixDraws, log.Count(DrawSource.LRandom));
        Assert.Equal(new DrawRecord(DrawSource.Rand, 100, 300, mix.WarmUp, "Programmstart/Aufwärmen"), log.Entries[0]);
        var shuffle = log.Entries.Where(e => e.Scope == "Programmstart/Ligamischung").ToList();
        Assert.Equal(OriginalRandom.MixDraws, shuffle.Count);
        Assert.All(shuffle.Take(40), e => Assert.Equal((52, 63), (e.Low, e.High)));
        Assert.All(shuffle.Skip(40).Select((e, i) => (e, b: i / 110 * 12)), x => Assert.Equal((x.b, x.b + 11), (x.e.Low, x.e.High)));
        Assert.Equal(mix.CountryDraws, shuffle.Take(40).Select(e => e.Value - 52));
        var session = log.Entries.Where(e => e.Scope == "Programmstart/Sitzungskennung").ToList();
        Assert.Equal(2, session.Count);
        Assert.All(session, e => Assert.Equal((DrawSource.Rand, 0, -28673), (e.Source, e.Low, e.High)));
        Assert.Equal(mix.SessionId, session[1].Value + 1);
    }

    [Theory]
    [InlineData(0x6C40)]
    [InlineData(0x0000)]
    [InlineData(0xFFFF)]
    public void Ligamischung_TauschtNurInnerhalbDerLigen(int seed)
    {
        var places = NewGame.StartOrder(seed);
        for (var league = 0; league < 3; league++)
            Assert.Equal(Enumerable.Range(12 * league, 12), places.Skip(12 * league).Take(12).Order());
        Assert.Equal(Enumerable.Range(36, 12), places.Skip(36));
        Assert.NotEqual(Enumerable.Range(0, 36), places.Take(36));
    }

    [Fact]
    public void NeuesSpiel_WmUndLigenAusDemStartpfad()
    {
        const int seed = 747_662_400; // 1993-09-10 08:00:00
        var game = TestGames.Create(seed);
        var mix = new OriginalRandom().StartProgram(seed);
        var order = Enumerable.Range(NationalTeams.First, WorldCup.Teams).ToList();
        WorldCup.Mix(order, mix.CountryDraws);
        Assert.NotNull(game.Cups.WorldCup);
        Assert.Equal(order, game.Cups.WorldCup.Order);
        Assert.Equal(mix.Places, NewGame.StartOrder(seed));
        Assert.Null(GameState.s_startMix);
    }

    /// <summary>
    /// [ORIGINAL] Nach dem Laden eines HOK stehen beide Ströme wie im Original nach dem Startpfad (Lader 0x5C3E3 zieht nicht);
    /// das Nachspielen des Imports verbraucht nichts davon. Ab Startwert 0x6C4C: rand 0x38787F0B, lrandom 3.204.375
    /// (analyse/dosbox-verlauf.md). A706 ist am Markierungstag gesichert (Versatz 1): der zweite Tageswechsel nach dem Laden
    /// (Datei 0x54D41, <c>ReopenMarkerDayAfterLoad</c>) gehört zur Hauptschleife und zieht danach aus rand; lrandom bleibt.
    /// </summary>
    [GameDataFact]
    public void Import_ZustandWieNachDemLaden()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("A706.HOK")));
        Assert.Equal(1, OriginalImport.MarkerDayLoadOffset(save));
        var game = GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 0x6C4C);
        Assert.Equal(3_204_375, game.OriginalRandom.LRandom.State);
        Assert.NotEqual(0x38787F0Bu, game.OriginalRandom.Rand.State);
        // Sollwert aus dem Remake (Tageswechsel des Markierungstags mit Werbebewertung und Börsentag in der Zugfolge des
        // Mitschnitts FILE52, danach Faktor des Menüs Datei 0x55350 → 0x44E3F).
        var expected = new BorlandRandom(0x1A043692);
        expected.Rand();
        Assert.Equal(new OriginalRandomState(expected.State, 3_204_375), game.OriginalRandom.Capture());
        Assert.Null(GameState.s_startMix);
    }

    [Fact]
    public void Mischung_FesteZuegePruefenAnzahlUndGrenzen()
    {
        var order = Enumerable.Range(0, WorldCup.Teams).ToList();
        Assert.Throws<ArgumentException>(() => WorldCup.Mix(order, [3, 11]));
        Assert.Throws<ArgumentOutOfRangeException>(() => WorldCup.Mix(order, [12, .. Enumerable.Repeat(0, 39)]));
    }

    private sealed class MixComparer : IEqualityComparer<OriginalStartMix>
    {
        public bool Equals(OriginalStartMix? x, OriginalStartMix? y) =>
            x is not null && y is not null && x.WarmUp == y.WarmUp && x.SessionId == y.SessionId &&
            x.CountryDraws.SequenceEqual(y.CountryDraws) && x.Places.SequenceEqual(y.Places);

        public int GetHashCode(OriginalStartMix obj) => obj.WarmUp;
    }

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
