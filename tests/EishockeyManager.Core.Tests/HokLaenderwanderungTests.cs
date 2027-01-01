using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Wanderung 0x9D1B über die Ländersätze 52–63 in Satzfolge (<c>MatchEngine.DriftOrder</c>).</summary>
public sealed class HokLaenderwanderungTests
{
    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52 (Modus „nur Verein“, Länder in der gemischten Folge des Spielstarts): Die Würfe random(45, 55) der
    /// Wanderung für +0x1C/+0x1D/+0x1E gehen an die Sätze 52–63 in Satzfolge. Vorher zog das Remake die Länder nach Index und schrieb
    /// die Werte damit vertauscht (Tag 1 und 3: 11 von 12 Sätzen falsch). Uhr und Startwert wie im Verlauf.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE52.HOK", "verlauf/file52/TAG01.HOK")]
    [InlineData("verlauf/file52/TAG02.HOK", "verlauf/file52/TAG03.HOK")]
    public void Drift_FollowsNationRecords(string from, string to)
    {
        var raw = OriginalExportTests.RawDatabase();
        var seed = OriginalClock.Seed(new DateTime(1993, 9, 10, 8, 0, 12));
        var game = GameState.ImportOriginal(Read(from), ClubDatabase.Parse(raw), seed, originalValue: true);
        game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var expected = Read(to).Block("far:9657");
        var actual = exported.Block("far:9657");
        for (var record = NationalTeams.First; record <= NationalTeams.Last; record++)
        {
            var at = record * 0x3D + 0x1C;
            Assert.True(expected.AsSpan(at, 3).SequenceEqual(actual.AsSpan(at, 3)),
                $"Satz {record}: {Convert.ToHexString(actual.AsSpan(at, 3))} statt {Convert.ToHexString(expected.AsSpan(at, 3))}");
        }
    }
}
