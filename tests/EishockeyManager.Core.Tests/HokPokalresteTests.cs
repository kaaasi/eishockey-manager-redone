using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Plätze des DEB-Pokals hinter dem Endbyte (<c>CompetitionResidue.cs</c>) und die Rundreise des Verlaufs FILE52.</summary>
public sealed class HokPokalresteTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export hinter dem Endbyte 0xFF (TAG07/TAG08 Platz 17–31: 04 07 07 1E 20 09 09 0F 0F 02 02 0B 0B
    /// 0A 0A). Vom Stand TAG06 aus (alle Paarungen der ersten Runde 2:0 entschieden) schreibt das Remake am dritten Termin dieselben
    /// Reste wie das Original in TAG07.
    /// </summary>
    [GameDataFact]
    public void ThirdDate_LeavesSlotResidue_LikeTag07()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var tag07 = Read("verlauf/file52/TAG07.HOK");
        var game = GameState.ImportOriginal(Read("verlauf/file52/TAG06.HOK"), database, Seed, originalValue: true);
        for (var guard = 0; game.Cups.DebCup!.CurrentRound < 1; guard++)
        {
            Assert.True(guard < 10);
            game.Continue();
        }
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(tag07.Block("5CFB")[16..32]), Convert.ToHexString(exported.Block("5CFB")[16..32]));
    }

    /// <summary>
    /// Rundreise des Verlaufs FILE52: Import und Export jedes Stands TAG01–TAG08 sind bytegleich – ohne erlaubte Felder.
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Verlauf_RoundTrip_IsByteIdentical(int day)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave($"verlauf/file52/TAG{day:00}.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var diff = new List<string>();
        foreach (var (block, _, data) in original.Blocks)
        {
            var other = exported.Block(block.Name);
            for (var i = 0; i < data.Length; i++)
                if (data[i] != other[i])
                    diff.Add($"{block.Name}+0x{i:X}: 0x{data[i]:X2}/0x{other[i]:X2}");
        }
        Assert.True(diff.Count == 0, $"TAG{day:00}: {diff.Count} Abweichungen, z. B. {string.Join("; ", diff.Take(12))}");
    }
}
