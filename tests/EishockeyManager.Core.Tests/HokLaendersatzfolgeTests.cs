using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Satzfolge der Länder ohne WM (<c>GameState.NationSlots.cs</c>).</summary>
public sealed class HokLaendersatzfolgeTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Modus „nur Verein“: FILE10 Satz des Landes 06AC = 0x3D, FILE29–FILE31 0x3A, Kosten 026C je Satz in dieser Folge.
    /// Vorher schrieb der Export die Indexfolge (06AC = 0x38, 026C vertauscht, Pool +0x1D der Länderspieler anderer Satz).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE10.HOK")]
    [InlineData("FILE29.HOK")]
    [InlineData("FILE31.HOK")]
    public void Export_KeepsNationSlotOrder(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        Assert.Equal(GameMode.ClubOnly, OriginalImport.Mode(original));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(original.Block("06AC")[0], exported.Block("06AC")[0]);
        Assert.Equal(Convert.ToHexString(original.Block("026C")), Convert.ToHexString(exported.Block("026C")));
        Assert.Equal(Convert.ToHexString(original.Block("far:8253")), Convert.ToHexString(exported.Block("far:8253")));
    }
}
