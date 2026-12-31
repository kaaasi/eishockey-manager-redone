using System.Globalization;
using System.IO.Compression;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// [REMAKE] Vergleichsschalter „Börsentag je Manager wie im Original“ (<see cref="FinanceModule.StockDayPerManager"/>): Das Original
/// ruft den Börsentag 0x5784A im Tagesabschluss jedes Managers (Datei 0x3ED4A), das Spiel nur in dem des letzten Managers. Mit
/// Schalter folgt die rand-Folge mit zwei Managern dem Mitschnitt über den ersten Tagesabschluss hinaus, ohne Schalter bleibt das
/// Spiel unverändert.
/// </summary>
public sealed class BoersentagJeManagerTests
{
    /// <summary><c>time(0)</c> von 09/10/1993 08:00:12 (Startuhr 08:00:10 + 2 s, analyse/dosbox-verlauf.md), auf 16 Bit.</summary>
    internal const int Seed = 0x6C4C;

    private static GameState TwoManagers()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 7 });
        return NewGame.Create(TestGames.CreateDatabase(), setup, 3);
    }

    /// <summary>Würfe random(0, 400) der ersten Aktie (Datei 0x579B2) in einem Tageswechsel.</summary>
    private static int StockDays(GameState game)
    {
        using var log = Draws.Record();
        game.AdvanceFinanceTo(game.Finances.FinanceDay + 1);
        return log.Entries.Count(e => e is { Source: DrawSource.Rand, Low: 0, High: 400 });
    }

    /// <summary>
    /// Bedingter Bereich ohne Schalter (<c>StockDayScope?</c> = null) lässt einen äußeren Bereich an; <c>default</c> würde ihn beim
    /// Verlassen ausschalten.
    /// </summary>
    [Fact]
    public void BedingterBereichOhneSchalter_LaesstAeusserenBereichAn()
    {
        using (FinanceModule.StockDayPerManager())
        {
            using (FinanceModule.StockDayScope? inner = null)
                Assert.True(FinanceModule.IsStockDayPerManager);
            Assert.True(FinanceModule.IsStockDayPerManager);

            default(FinanceModule.StockDayScope).Dispose();
            Assert.False(FinanceModule.IsStockDayPerManager);
        }
        Assert.False(FinanceModule.IsStockDayPerManager);
    }

    [Fact]
    public void ZweiManager_MitSchalter_BoersentagJeTagesabschluss()
    {
        var withSwitch = TwoManagers();
        int perManager;
        using (FinanceModule.StockDayPerManager())
        {
            Assert.True(FinanceModule.IsStockDayPerManager);
            perManager = StockDays(withSwitch);
        }
        Assert.False(FinanceModule.IsStockDayPerManager);
        var perDay = StockDays(TwoManagers());

        Assert.True(perDay > 0, "kein Börsentag im Tageswechsel");
        Assert.Equal(2 * perDay, perManager);
    }

    [Fact]
    public void OhneSchalter_SpielUnveraendert()
    {
        var a = TwoManagers();
        var b = TwoManagers();
        using (FinanceModule.StockDayPerManager())
        {
        }
        StockDays(a);
        StockDays(b);

        Assert.Equal(SaveGame.Save(a), SaveGame.Save(b));
    }

    [Fact]
    public void EinManager_SchalterOhneWirkung()
    {
        var a = TestGames.Create();
        var b = TestGames.Create();
        using (FinanceModule.StockDayPerManager())
            StockDays(a);
        StockDays(b);

        Assert.Equal(SaveGame.Save(a), SaveGame.Save(b));
    }

    /// <summary>
    /// [ORIGINAL] FILE84 Tag 2 (TAG01, 10.09.1994 → 13.09.1994, zwei Manager): Mitschnitt
    /// <c>verlauf/file84/mitschnitt/tag02/zuege-original.tsv.gz</c>. Ohne Schalter weicht die rand-Folge an Zug 2.460 ab (Original
    /// random(0, 400) an 0x579B2 im Tagesabschluss von Manager 0, Remake die Werbebewertung random(32, 32)); mit Schalter sind alle
    /// rand-Züge (Ergebnisse, Grenzen ohne Reihenfolge) und alle lrandom-Züge gleich – auch die Gebote im Takt 0x059B8 (Satznummer
    /// und Pooleintrag nach der Nummer des Markt-Platzes, <see cref="UnsolicitedOfferRules.Bidder"/>; vorher Abweichung an Zug 2.951).
    /// </summary>
    [GameDataFact]
    public void File84Tag2_MitSchalter_RandFolgeUeberDenErstenTagesabschluss()
    {
        var original = OriginalDraws("verlauf/file84/mitschnitt/tag02/zuege-original.tsv.gz");

        Assert.Equal(2459, FirstDeviation(original, RemakeDay(stockDayPerManager: false), DrawSource.Rand));
        var remake = RemakeDay(stockDayPerManager: true);
        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.LRandom));
    }

    private static List<(DrawSource Source, int Low, int High, int Value)> RemakeDay(bool stockDayPerManager)
    {
        using FinanceModule.StockDayScope? stockDay = stockDayPerManager ? FinanceModule.StockDayPerManager() : null;
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG01.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            Seed, originalValue: true);
        Assert.Equal(2, game.Managers.Count);
        Assert.Equal(new OriginalRandomState(0xB7F391E9, 3_204_375), game.OriginalRandom.Capture());
        var date = game.DateText;
        using var log = Draws.Record();
        for (var steps = 0; game.DateText == date; steps++)
        {
            Assert.True(steps < 4, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            game.Continue();
        }
        return log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
    }

    /// <summary>Index des ersten Zugs des Stroms mit anderem Ergebnis oder anderen Grenzen (ohne Reihenfolge), −1 ohne.</summary>
    internal static int FirstDeviation(
        List<(DrawSource Source, int Low, int High, int Value)> original,
        List<(DrawSource Source, int Low, int High, int Value)> remake,
        DrawSource source)
    {
        var o = original.Where(d => d.Source == source).ToList();
        var r = remake.Where(d => d.Source == source).ToList();
        for (var i = 0; i < Math.Min(o.Count, r.Count); i++)
        {
            if (o[i].Value != r[i].Value
                || Math.Min(o[i].Low, o[i].High) != Math.Min(r[i].Low, r[i].High)
                || Math.Max(o[i].Low, o[i].High) != Math.Max(r[i].Low, r[i].High))
                return i;
        }
        return o.Count == r.Count ? -1 : Math.Min(o.Count, r.Count);
    }

    internal static List<(DrawSource Source, int Low, int High, int Value)> OriginalDraws(string file, int first = 0)
    {
        var path = Path.Combine(Path.GetDirectoryName(OriginalImportTests.OriginalSave("FILE84.HOK"))!, file);
        using var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress));
        var draws = new List<(DrawSource, int, int, int)>();
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#'))
                continue;
            var f = line.Split('\t');
            if (int.Parse(f[0], CultureInfo.InvariantCulture) < first)
                continue;
            var source = f[1] == "lrandom" ? DrawSource.LRandom : DrawSource.Rand;
            draws.Add((source, int.Parse(f[2], CultureInfo.InvariantCulture), int.Parse(f[3], CultureInfo.InvariantCulture),
                int.Parse(f[4], CultureInfo.InvariantCulture)));
        }
        return draws;
    }
}
