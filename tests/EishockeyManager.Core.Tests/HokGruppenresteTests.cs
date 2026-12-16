using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Reste abgeschlossener Gruppen und Play-off-Runden in den Gruppentabellen (<c>GameState.GroupResidue.cs</c>).</summary>
public sealed class HokGruppenresteTests
{
    private const int Seed = 4711;

    private static readonly string[] Blocks = ["CFFC", "CED8", "CDB8", "CD88", "CD58", "CD28", "CCF8", "CCA4", "5CFB"];

    /// <summary>
    /// [ORIGINAL] Nur die Auslosung 0x30427 schreibt eine Gruppe neu; abgeschlossene Gruppen und Runden bleiben stehen. Vorher schrieb
    /// der Export außerhalb der laufenden Wettbewerbe 0 (1494 Abweichungen in CED8, 338 in CDB8, 211 in CD88, 161 in CFFC, 69 in
    /// CCA4 über alle Stände); die Plätze 0x5CFB außerhalb des laufenden Wettbewerbs (FILE37A: Endrunde des Europapokals auf
    /// den WM-Plätzen 0x65 0x5A 0x6B 0x48, Export 0xFF).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE23.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE46.HOK")]
    [InlineData("FILE49A.HOK")]
    [InlineData("FILE76.HOK")]
    [InlineData("FILE19.HOK")]
    [InlineData("FILE37A.HOK")]
    [InlineData("FILE48.HOK")]
    public void Export_KeepsGroupResidue(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        foreach (var block in Blocks)
            Assert.True(original.Block(block).AsSpan().SequenceEqual(exported.Block(block)), $"{file} {block}");
    }

    /// <summary>Der eigene Spielstand (.ems) behält die Reste: Export nach Sichern und Laden gleich.</summary>
    [GameDataFact]
    public void SaveGame_KeepsResidue()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE46.HOK"))), ClubDatabase.Parse(raw), Seed,
            resumeTurn: false);
        var again = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(OriginalExport.Export(game, raw), OriginalExport.Export(again, raw));
    }
}
