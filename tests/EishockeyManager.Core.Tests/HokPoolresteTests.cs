using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Bytes der Pool- und Kaderplätze, die das Remake nicht führt (<c>GameState.PoolResidue.cs</c>, <c>GameState.SquadResidue.cs</c>):
/// Reste hinter dem Nullbyte des Namens, Satz 0, Gegentore der Torhüter im Managerkader, freie Kaderplätze. Dazu Ausländerkennung +0x13
/// und Länderspiele +0x19 aus dem Spieler.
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

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export Satz 0 +0x1B = 0 (TAG03 2, FILE36 3, FILE44A 12: Tore leerer Plätze der Aufstellung),
    /// die Gegentore des Torhüters im Managerkader 0 (FILE39 Pool 3: 99, Kopie der Rangliste) und freie Kaderplätze leer (FILE36
    /// Satz 1 Platz 16, 17, 20: +0x03 und +0x22 = 1; TAG08 Satz 1 Platz 18).
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file52/TAG03.HOK")]
    [InlineData("verlauf/file52/TAG08.HOK")]
    [InlineData("FILE36.HOK")]
    [InlineData("FILE39.HOK")]
    [InlineData("FILE44A.HOK")]
    public void Export_KeepsRecordZeroGoalieAndFreeSlots(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(OriginalImport.PoolEntry(original, 0)), Convert.ToHexString(OriginalImport.PoolEntry(exported, 0)));
        var squad = original.Block("5DC3");
        for (var slot = 0; slot < 4 * 30; slot++)
        {
            var at = slot / 30 * 0x618 + slot % 30 * OriginalSaveGame.SquadSlotLength;
            if (squad[at + 0x0F] == 0)
                Assert.Equal(Convert.ToHexString(squad, at, OriginalSaveGame.SquadSlotLength),
                    Convert.ToHexString(exported.Block("5DC3"), at, OriginalSaveGame.SquadSlotLength));
            else if (OriginalImport.PoolEntry(original, squad[at + 0x0F])[0x18] == 0)
                Assert.Equal(OriginalImport.PoolEntry(original, squad[at + 0x0F])[0x1B], OriginalImport.PoolEntry(exported, squad[at + 0x0F])[0x1B]);
        }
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
        Assert.Equal(2, OriginalImport.PoolEntry(Read("verlauf/file52/TAG03.HOK"), 0)[0x1B]);
        Assert.Equal(99, OriginalImport.PoolEntry(Read("FILE39.HOK"), 3)[0x1B]);
        Assert.Equal(1, Read("FILE36.HOK").Block("5DC3")[0x618 + 16 * OriginalSaveGame.SquadSlotLength + 0x03]);
        var file20 = Read("FILE20.HOK");
        Assert.Equal(29, Enumerable.Range(1, TransferPoolRules.Size - 1).Count(i => OriginalImport.PoolEntry(file20, i)[0x19] != 0));
    }

    /// <summary>
    /// Ein neues Spiel ohne Import schreibt Ausländerkennung und Länderspiele aus dem Spieler. [ORIGINAL] Wie FILE01: Kennung nur bei
    /// Ausländern im Managerkader, Länderspiele überall 0.
    /// </summary>
    [GameDataFact]
    public void RemakeStand_WritesForeignersOfSquad()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = OriginalExportTests.NewGameForExport(ClubDatabase.Parse(raw));
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var foreigners = game.TransferMarket.Pool.Where(s => s.Player.IsForeigner).Select(s => s.Index).ToHashSet();
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            var entry = OriginalImport.PoolEntry(exported, i);
            Assert.Equal(foreigners.Contains(i) ? 1 : 0, entry[0x13]);
            Assert.True(entry[0x13] == 0 || entry[0x1A] < 4, $"Pool {i}: Ausländer außerhalb des Managerkaders");
            Assert.Equal(0, entry[0x19]);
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
