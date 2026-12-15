using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Gesicherte umgerechnete Minuten-Vorgabe DGROUP 0xCC73 (<c>Squad.Tactics.QuotaSaved.cs</c>).</summary>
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
    /// [ORIGINAL] FILE05 → FILE06 (Aufstellung im Taktikbildschirm geändert, Bildschirm verlassen): 0xCC73 Satz 0 von 0 auf
    /// 02 03 03 00 02 03 03 00 – Umrechnung der Minuten 0 (Datei 0x48EEA–0x4901D). Vom Stand FILE05 aus schreibt das Verlassen im
    /// Remake dasselbe; ohne Verlassen bleibt 0.
    /// </summary>
    [GameDataFact]
    public void LeavingTactics_SavesQuota_LikeFile06()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = GameState.ImportOriginal(Load("FILE05.HOK"), database, Seed, resumeTurn: false);
        Assert.All(OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("CC73"), b => Assert.Equal(0, b));
        game.OnTacticsLeft(game.Clubs[game.Managers[0].ClubIndex]);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(Load("FILE06.HOK").Block("CC73")), Convert.ToHexString(exported.Block("CC73")));
    }
}
