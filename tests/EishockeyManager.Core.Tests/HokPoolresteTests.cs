using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Bytes der Poolsätze, die das Remake nicht deutet (<c>GameState.PoolResidue.cs</c>): Reste hinter dem Nullbyte des Namens,
/// Ausländerkennung +0x13, Zähler +0x19.
/// </summary>
public sealed class HokPoolresteTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export hinter dem Namen Nullbytes (TAG01 Pool 31: „…\0R586“, Pool 110), +0x13 = 0 (FILE01 Pool
    /// 102 DOROCHIN, 106 CHAIDAROV: 1; FILE14 19 Plätze) und +0x19 = 0 (FILE19 1, FILE20 8 bei den 29 Nominierten).
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file52/TAG01.HOK")]
    [InlineData("FILE01.HOK")]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE20.HOK")]
    public void Export_KeepsPoolResidue(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        AssertResidue(original, OriginalSaveGame.Read(OriginalExport.Export(game, raw)));
        // Die Reste überstehen den Spielstand des Remakes.
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        AssertResidue(original, OriginalSaveGame.Read(OriginalExport.Export(loaded, raw)));
    }

    /// <summary>Probe, dass die Stände die Felder tatsächlich belegen (sonst prüfte der Test nichts).</summary>
    [GameDataFact]
    public void Stands_HaveResidue()
    {
        static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var tag01 = Read("verlauf/file52/TAG01.HOK");
        var name = OriginalImport.PoolEntry(tag01, 31)[..0x12];
        Assert.True(name.IndexOf((byte)0) is var end && end >= 0 && name[(end + 1)..].ContainsAnyExcept((byte)0));
        var file01 = Read("FILE01.HOK");
        Assert.Equal(1, OriginalImport.PoolEntry(file01, 102)[0x13]);
        Assert.Equal(1, OriginalImport.PoolEntry(file01, 106)[0x13]);
        Assert.Equal(0, OriginalImport.PoolEntry(file01, 110)[0x13]);
        var file20 = Read("FILE20.HOK");
        Assert.Equal(29, Enumerable.Range(1, TransferPoolRules.Size - 1).Count(i => OriginalImport.PoolEntry(file20, i)[0x19] != 0));
    }

    /// <summary>Ein Stand des Remakes ohne Import schreibt die Felder wie bisher (0, hinter dem Namen nur die Bytes der Datenbank).</summary>
    [GameDataFact]
    public void RemakeStand_WritesNoResidue()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = OriginalExportTests.NewGameForExport(ClubDatabase.Parse(raw));
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            Assert.Equal(0, OriginalImport.PoolEntry(exported, i)[0x13]);
            Assert.Equal(0, OriginalImport.PoolEntry(exported, i)[0x19]);
        }
    }

    private static void AssertResidue(OriginalSaveGame original, OriginalSaveGame exported)
    {
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            var a = OriginalImport.PoolEntry(original, i);
            var b = OriginalImport.PoolEntry(exported, i);
            Assert.True(a[0x13] == b[0x13], $"Pool {i} +0x13: {a[0x13]} / {b[0x13]}");
            Assert.True(a[0x19] == b[0x19], $"Pool {i} +0x19: {a[0x19]} / {b[0x19]}");
            var end = a[..0x12].IndexOf((byte)0);
            if (end >= 0 && b[..0x12].IndexOf((byte)0) == end)
                Assert.True(a[(end + 1)..0x12].SequenceEqual(b[(end + 1)..0x12]), $"Pool {i}: Rest hinter dem Namen");
        }
    }
}
