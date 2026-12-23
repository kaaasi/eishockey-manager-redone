using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Gesicherte umgerechnete Minuten-Vorgabe DGROUP 0xCC73 (<c>Squad.Tactics.MatchCarryOver.cs</c>).</summary>
public sealed class HokMinutenvorgabeTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Load(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export 0: FILE06 Satz 0 02 03 03 00 02 03 03 00 (ohne Minuten), FILE33 02 03 03 00 02 03 02 01
    /// (Minuten 2 1 3 1 / 1 4 2 2), FILE18 Satz 5 (Bundestrainer).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE06.HOK")]
    [InlineData("FILE18.HOK")]
    [InlineData("FILE33.HOK")]
    public void Export_KeepsSavedQuota(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Load(file);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(original.Block("CC73")), Convert.ToHexString(exported.Block("CC73")));
        Assert.Contains(original.Block("CC73"), b => b != 0);
    }

    /// <summary>
    /// [ORIGINAL] FILE33: Minuten 2 1 3 1 / 1 4 2 2, 0xCC73 Satz 0 02 03 03 00 02 03 02 01 – die Umrechnung beim Verlassen des
    /// Bildschirms (Datei 0x48EEA–0x4901D). Vom Stand FILE05 aus (Feld 0, Minuten 0) schreibt das Remake nach dem Setzen derselben
    /// Minuten dasselbe; ohne Änderung bleibt 0.
    /// </summary>
    [GameDataFact]
    public void ChangingMinutes_SavesQuota_LikeFile33()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = GameState.ImportOriginal(Load("FILE05.HOK"), database, Seed, resumeTurn: false);
        Assert.All(OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("CC73"), b => Assert.Equal(0, b));
        var tactics = game.Clubs[game.Managers[0].ClubIndex].Tactics;
        int[] minutes = [2, 1, 3, 1, 1, 4, 2, 2];
        for (var i = 0; i < minutes.Length; i++)
            tactics.SetMinutes(i % 4, i >= 4, minutes[i]);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal("0203030002030201", Convert.ToHexString(exported.Block("CC73").AsSpan(0, 8)));
    }
}
