using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Paarungszeile 0x5D7B (<c>GameState.PairsResidue.cs</c>) und Kennzeichen des Saisonendes 965B+0xF3 (<c>GameState.SeasonEndFlags.cs</c>).</summary>
public sealed class HokPaarungszeileTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    private static OriginalSaveGame Export(GameState game) => OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    private static GameState Import(string file, bool resumeTurn = false) =>
        GameState.ImportOriginal(Read(file), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn);

    /// <summary>
    /// [ORIGINAL] Remake-Verlauf ab FILE16A (vor dem 44. Spieltag) bis nach der Auslosung der Aufstiegsrunde: 0x5D7B + 0–3 trägt die
    /// letzte Runde der Gruppe 2. Liga/Oberliga wie 0xCED8 + 0x48 + 0x24 + 6 · 5 (0x30427, Datei 0x3068B–0x30710). Vorher blieb die
    /// Paarung des 44. Spieltags stehen.
    /// </summary>
    [GameDataFact]
    public void AfterLeague_PairsRowStartsWithLastRelegationRound()
    {
        var game = Import("FILE16A.HOK", resumeTurn: true);
        TestSeason.PlayMatchDay(game);
        Assert.True(TestSeason.RunUntil(game, () => game.Seasons.RelegationGroups.Count > 1 && game.Seasons.RelegationGroups[1].Rounds.Count == 6));
        var exported = Export(game);
        Assert.Equal(45, exported.Block("07A9")[0]);
        Assert.Equal(Convert.ToHexString(exported.Block("CED8").AsSpan(0x48 + 0x24 + 6 * 5, 4)), Convert.ToHexString(exported.Block("5D7B").AsSpan(0, 4)));
    }

    /// <summary>[ORIGINAL] Gepatchte Stände: Paarungszeile aus dem Import (FILE13: 00 01 02 …; vorher die Paarungen des 42. Spieltags).</summary>
    [GameDataTheory]
    [InlineData("FILE13.HOK")]
    [InlineData("FILE16A.HOK")]
    public void PatchedSave_KeepsPairsRow(string file)
    {
        var original = Read(file);
        Assert.Equal(Convert.ToHexString(original.Block("5D7B")), Convert.ToHexString(Export(Import(file)).Block("5D7B")));
    }

    /// <summary>
    /// [ORIGINAL] FILE14 (Saisonstart 1994): +0xF3 = 03 aus der letzten Saisonwende; vorher 0. Nach dem ersten Tag der Saison steht es
    /// weiter (das Original setzt es erst am Tag nach dem 14. April zurück, Datei 0x553C8).
    /// </summary>
    [GameDataFact]
    public void SeasonEndFlags_KeptUntilReset()
    {
        var game = Import("FILE14.HOK", resumeTurn: true);
        Assert.Equal(3, Export(game).Block("965B")[0xF3]);
        TestSeason.PlayMatchDay(game);
        Assert.Equal(3, Export(game).Block("965B")[0xF3]);
    }
}
