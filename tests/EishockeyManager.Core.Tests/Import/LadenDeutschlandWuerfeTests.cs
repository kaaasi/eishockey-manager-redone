using System.Globalization;
using System.IO.Compression;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Import;

/// <summary>
/// Würfe der Werte Deutschlands (Datei 0x554FD, 0x5552A, 0x55557) nach dem Laden, gegen die Mitschnitte des Originals im
/// Referenz-Repo (<c>original/spielstaende/verlauf/</c>, DOS-Uhr 09/10/1993 08:00:10).
/// </summary>
public sealed class LadenDeutschlandWuerfeTests
{
    /// <summary><c>time(0)</c> von 09/10/1993 08:00:12 (Startuhr 08:00:10 + 2 s, analyse/dosbox-verlauf.md), auf 16 Bit.</summary>
    private const int Seed = 0x6C4C;

    private static GameState Import(string file) =>
        GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            Seed, originalValue: true);

    private static uint RandAfter(int draws)
    {
        var rand = new BorlandRandom();
        rand.Seed(Seed);
        for (var i = 0; i < draws; i++)
            rand.Rand();
        return rand.State;
    }

    /// <summary>
    /// [ORIGINAL] Modus „nur Weltkugel“ (FILE80, FILE81: 14.04.1994; TAG06: 28.04.1994, TAG07: 14.04.1995): Mitschnitt nach dem
    /// Laden (<c>verlauf/file80-weltkugel/laden/&lt;stand&gt;/zuege-original.tsv</c>) zieht nach dem Startpfad (Titel 0x25B06, zwei
    /// Züge an 0x437D5) nur den Faktor 0x44E3F des Menüs des Bundestrainers, keine Würfe an 0x554FD–0x55557 (Datei 0x554CF mit
    /// Bundestrainer); Zustand im Hauptmenü (<c>zustand.txt</c>) rand 0x1C85A748, lrandom 3.204.375.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE80.HOK")]
    [InlineData("FILE81.HOK")]
    [InlineData("verlauf/file80-weltkugel/TAG06.HOK")]
    [InlineData("verlauf/file80-weltkugel/TAG07.HOK")]
    public void NurWeltkugel_Laden_OhneWuerfeDeutschlands(string file)
    {
        var game = Import(file);

        Assert.True(game.National.WorldOnly);
        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(new OriginalRandomState(0x1C85A748, 3_204_375), game.OriginalRandom.Capture());
        // Startwert + 4 Züge: Startpfad (3) und Faktor; jeder Wurf an 0x554FD–0x55557 verschöbe den Zustand.
        Assert.Equal(0x1C85A748u, RandAfter(4));
    }

    /// <summary>
    /// [ORIGINAL] Laden am Markierungstag, Modus 4, zwei Manager (FILE84: 15.04.1994, Zähler 218, Index 216, Manager 0 am Zug):
    /// Mitschnitt Tag 1 (<c>verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>) nach dem ersten „Tag weiter“ (Abgabe an
    /// Manager 1, Nr 750 Faktor seines Menüs, Datei 0x55350) und dem zweiten: Nr 751–756 die Würfe Deutschlands (Datei
    /// 0x554FD/0x5552A/0x55557, je Abwehr und Sturm), danach die WM-Spiele bis vor den ersten Tagesabschluss (Nr 757–897).
    /// Verglichen ab dem gemessenen Zustand vor Nr 750 (rand 0x8B8C5DB3): Der Ladetag selbst zieht im Remake 21 Züge des
    /// Börsentags weniger (Börsentag je Manager), der Vergleich endet deshalb vor dem ersten Tagesabschluss.
    /// </summary>
    [GameDataFact]
    public void Markierungstag_Laden_WuerfeDeutschlandsVorDenWmSpielen()
    {
        var game = Import("FILE84.HOK");
        Assert.Equal(2, game.Managers.Count);
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.CurrentDay);
        var original = OriginalDraws("verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz", 750, 897);
        Assert.Equal(148, original.Count);

        game.OriginalRandom.Restore(new OriginalRandomState(0x8B8C5DB3, 3_204_375));
        using var log = Draws.Record();
        for (var steps = 0; log.Entries.Count < original.Count; steps++)
        {
            Assert.True(steps < 4, $"nach {steps} „Tag weiter“ erst {log.Entries.Count} Züge");
            game.Continue();
        }

        var remake = log.Entries.Take(original.Count).Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
        Assert.Equal(original, remake);
    }

    /// <summary>Züge Nr <paramref name="first"/>–<paramref name="last"/> eines Mitschnitts: Strom, Grenzen, Ergebnis.</summary>
    private static List<(DrawSource Source, int Low, int High, int Value)> OriginalDraws(string file, int first, int last)
    {
        var path = Path.Combine(Path.GetDirectoryName(OriginalImportTests.OriginalSave("FILE84.HOK"))!, file);
        using var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress));
        var draws = new List<(DrawSource, int, int, int)>();
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#'))
                continue;
            var f = line.Split('\t');
            var nr = int.Parse(f[0], CultureInfo.InvariantCulture);
            if (nr < first || nr > last)
                continue;
            var source = f[1] == "lrandom" ? DrawSource.LRandom : DrawSource.Rand;
            draws.Add((source, int.Parse(f[2], CultureInfo.InvariantCulture), int.Parse(f[3], CultureInfo.InvariantCulture),
                int.Parse(f[4], CultureInfo.InvariantCulture)));
        }
        return draws;
    }
}
