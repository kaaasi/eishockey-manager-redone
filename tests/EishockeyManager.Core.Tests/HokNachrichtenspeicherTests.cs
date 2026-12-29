using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Nachrichtenspeicher 0xD294 aus dem importierten Stand (<c>MessageResidue.cs</c>).</summary>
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

    private static GameState EmptyStore()
    {
        var game = GameState.ImportOriginal(Read("FILE05.HOK"), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn: false);
        Assert.Equal(0, game.Finances.MessagesStored);
        return game;
    }

    /// <summary>Erster Satz des Exports: frei (+0 bis +2 = 0), Text der gelöschten Meldung hinter dem Datum.</summary>
    private static void AssertDeletedText(GameState game, params string[] lines)
    {
        Assert.Equal(0, game.Finances.MessagesStored);
        var record = Export(game).Block("D294").AsSpan(0, OriginalImport.MessageRecordLength);
        Assert.Equal([0, 0, 0], record[..3].ToArray());
        Assert.Equal(lines, OriginalImport.MessageLines(record).Skip(1));
    }

    /// <summary>
    /// [ORIGINAL] Eine sofort gezeigte Meldung des Saisonendes belegt den ersten freien Satz (Datei 0x2790B), der Aufrufer löscht ihn gleich
    /// danach (Datei 0x2791D): Der Text bleibt im freien Satz stehen.
    /// </summary>
    [GameDataFact]
    public void ShownAtSeasonEnd_LeavesTextInFreeSlot()
    {
        var game = EmptyStore();
        game.Finances.ShowAtSeasonEnd(game.Managers[0], "TESTMANN beendet", "seine Laufbahn.");
        AssertDeletedText(game, "TESTMANN beendet", "seine Laufbahn.");
    }

    /// <summary>
    /// [ORIGINAL] Eine neue Meldung steht sofort in ihrem Satz (0x4B2F6); wird sie vor jeder anderen Änderung gelöscht (0x4B270), bleibt ihr
    /// Text stehen.
    /// </summary>
    [GameDataFact]
    public void DeletedBeforeNextChange_LeavesTextInFreeSlot()
    {
        var game = EmptyStore();
        var player = game.Clubs[game.Managers[0].ClubIndex].Players[0];
        Assert.NotNull(game.Finances.NotifyAbout(game.Managers[0], player, "TESTMANN bietet Ihnen an,", "zu verlängern."));
        game.Finances.RemoveMessagesOf(player);
        AssertDeletedText(game, "TESTMANN bietet Ihnen an,", "zu verlängern.");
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
