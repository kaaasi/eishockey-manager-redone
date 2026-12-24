using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Nachrichtenspeicher 0xD294 aus dem importierten Stand (<c>GameState.MessageResidue.cs</c>).</summary>
public sealed class HokNachrichtenspeicherTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    private static OriginalSaveGame Export(GameState game) => OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    /// <summary>
    /// [ORIGINAL] Satzfolge und Reste gelöschter Texte bleiben (FILE46: 305 Bytes, FILE20: Verletzungsmeldungen auf Satz 0/1 mit
    /// Resten dahinter); vorher schrieb der Export die offenen Nachrichten ab Satz 0 und dahinter Nullen.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE20.HOK")]
    [InlineData("FILE44B.HOK")]
    [InlineData("FILE46.HOK")]
    public void UnchangedInbox_KeepsStore(string file)
    {
        var original = Read(file);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn: false);
        Assert.Equal(Convert.ToHexString(original.Block("D294")), Convert.ToHexString(Export(game).Block("D294")));
    }

    /// <summary>
    /// Nach einem Spieltag des Remakes (Nachrichten gealtert bzw. neu) gilt der Speicher des Imports nicht mehr: Der erneute Import
    /// des Exports liest die Posteingänge des Remakes.
    /// </summary>
    [GameDataFact]
    public void ChangedInbox_WritesRemakeMessages()
    {
        var database = ClubDatabase.Parse(OriginalExportTests.RawDatabase());
        var game = GameState.ImportOriginal(Read("FILE46.HOK"), database, Seed);
        TestSeason.PlayMatchDay(game);
        var again = GameState.ImportOriginal(Export(game), database, Seed, resumeTurn: false);
        for (var m = 0; m < game.Managers.Count; m++)
            Assert.Equal(game.Finances.Inbox(game.Managers[m]).Where(x => !x.Done).Select(x => string.Join("^", x.Lines)).Order(),
                again.Finances.Inbox(again.Managers[m]).Select(x => string.Join("^", x.Lines)).Order());
    }
}
