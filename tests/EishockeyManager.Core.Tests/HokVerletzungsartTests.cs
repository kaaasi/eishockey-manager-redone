using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Art der letzten Verletzung im Kaderplatz +0x17 nach der Heilung (<c>Player.InjuryKind</c>).</summary>
public sealed class HokVerletzungsartTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Die Heilung 0x7C12 löscht Bit 0x02 und +0x0D, nicht +0x17: FILE23 Satz 0 Platz 17 Art 1 (Kahnbeinbruch) ohne
    /// Verletzung, FILE37A Platz 6 Art 0x12, FILE46 sieben geheilte Plätze. Vorher schrieb der Export dort 0.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE23.HOK", 17, 0x01)]
    [InlineData("FILE37A.HOK", 6, 0x12)]
    [InlineData("FILE46.HOK", 9, 0x11)]
    public void Export_KeepsKindAfterHealing(string file, int place, int kind)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var slot = OriginalImport.SquadSlot(original, 0, place);
        Assert.Equal(0, slot[0x09] & 0x02);
        Assert.Equal(kind, slot[0x17]);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(kind, OriginalImport.SquadSlot(exported, 0, place)[0x17]);
    }
}
