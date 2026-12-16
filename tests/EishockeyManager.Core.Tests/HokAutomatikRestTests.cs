using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>„Automatisch aufstellen“ im gesicherten Zug umgeschaltet (<c>GameState.AutoLineupResidue.cs</c>).</summary>
public sealed class HokAutomatikRestTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    private static byte[] Export0375(GameState game) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase())).Block("0375");

    private static GameState Import(string file, bool resumeTurn) =>
        GameState.ImportOriginal(Read(file), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn);

    /// <summary>[ORIGINAL] Stand ohne Laden: 0x375/0x376 wie gesichert (FILE24: Satz 0 = 0/1, FILE47: Satz 5 = 0/1); vorher 1/1.</summary>
    [GameDataTheory]
    [InlineData("FILE06.HOK")]
    [InlineData("FILE24.HOK")]
    [InlineData("FILE47.HOK")]
    public void SavedTurn_KeepsCurrentSetting(string file) =>
        Assert.Equal(Convert.ToHexString(Read(file).Block("0375")), Convert.ToHexString(Export0375(Import(file, resumeTurn: false))));

    /// <summary>
    /// [ORIGINAL] Laden am Ereignistag holt 0x375 := 0x376 zurück (Datei 0x54D84–0x54D9E; FILE24 → FILE25 „beim erneuten Laden
    /// wieder eingesetzt“): danach 1/1. Ebenso nach dem Tageswechsel des Remakes.
    /// </summary>
    [GameDataFact]
    public void LoadOnEventDay_DropsToggle()
    {
        Assert.Equal("0101", Convert.ToHexString(Export0375(Import("FILE24.HOK", resumeTurn: true)).AsSpan(0, 2)));
        var game = Import("FILE24.HOK", resumeTurn: false);
        TestSeason.PlayMatchDay(game);
        Assert.Equal("0101", Convert.ToHexString(Export0375(game).AsSpan(0, 2)));
    }
}
