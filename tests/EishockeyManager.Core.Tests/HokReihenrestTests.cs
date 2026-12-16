using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Reihenbyte +0x15 der Markt-Plätze und des Nationalkaders (<c>GameState.LineResidue.cs</c>).</summary>
public sealed class HokReihenrestTests
{
    /// <summary>[ORIGINAL] FILE26 Markt-Platz 7 = 0x82, FILE19 Nationalkader Platz 25 = 0x83; vorher schrieb der Export 0.</summary>
    [GameDataTheory]
    [InlineData("FILE26.HOK", 0x19E1, 0x82)]
    [InlineData("FILE19.HOK", 0x23A1, 0x83)]
    public void Export_KeepsLineByte(string file, int at, int expected)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), 4711, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(expected, original.Block("5DC3")[at]);
        Assert.Equal(expected, exported.Block("5DC3")[at]);
    }
}
