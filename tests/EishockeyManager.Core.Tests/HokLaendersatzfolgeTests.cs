using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Satzfolge der Länder ohne WM und der Vereine ohne Liga (<c>GameState.NationSlots.cs</c>), Tabellensätze der Vereine ohne Liga
/// (<c>GameState.TableResidue.cs</c>), Gegner der Rekorde ohne Wert (<c>GameState.RecordOpponentFill.cs</c>), Felder vom letzten
/// Spiel in den Sätzen der Länder (<c>GameState.NationRecordResidue.cs</c>).
/// </summary>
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

    /// <summary>
    /// [ORIGINAL] Sätze 36–47 in der Folge des Stands: FILE14 Serien und Rekorde je Satz (vorher zwei Sätze vertauscht), FILE21 Pool
    /// 153 +0x1D Satz 37 (Export vorher 36), FILE44B Tabellensätze 38/39 mit Punkten und Toren der Vorsaison (Export vorher 0),
    /// FILE10 Gegner ohne Rekord Satz 1 (Export vorher 4, Satz des Vereins 0).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE10.HOK")]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE17.HOK")]
    [InlineData("FILE21.HOK")]
    [InlineData("FILE44B.HOK")]
    public void Export_KeepsOutsideSlotsAndTheirRecords(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var slot = 3 * GameState.ClubsPerLeague; slot < OriginalExport.GermanSlots; slot++)
            Assert.Equal(OriginalImport.ClubName(original.Block("far:9657"), slot), OriginalImport.ClubName(exported.Block("far:9657"), slot));
        Assert.Equal(Convert.ToHexString(original.Block("AB7B")), Convert.ToHexString(exported.Block("AB7B")));
        Assert.Equal(Convert.ToHexString(original.Block("far:8253")), Convert.ToHexString(exported.Block("far:8253")));
        var from = OriginalImport.TableField(0x825A, 3 * GameState.ClubsPerLeague);
        var to = OriginalImport.TableField(0x825A, OriginalExport.GermanSlots);
        Assert.Equal(Convert.ToHexString(original.Block("8257").AsSpan(from, to - from)),
            Convert.ToHexString(exported.Block("8257").AsSpan(from, to - from)));
    }

    /// <summary>
    /// [ORIGINAL] Sätze der Länder +0x26–0x3A vom letzten Länderspiel (FILE14 Satz 53: 3C … , +0x32 = 5), im Modus „nur Weltkugel“
    /// auch der Satz des Managervereins (FILE18 Satz 7 +0x32 = 5) und Logo-Bit 0x80 im Satz des Landes des Bundestrainers (0xB2).
    /// Vorher schrieb der Export dort 0 bzw. 0x32.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE18.HOK")]
    [InlineData("FILE20.HOK")]
    [InlineData("FILE48.HOK")]
    public void Export_KeepsNationRecordFields(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        // Tabellensätze der Länder mit WM-Gruppentabelle und Bilanz (FILE20, FILE48: „nNnSN“; Export vorher „-----“).
        var from = OriginalImport.TableField(0x825A, NationalTeams.First);
        Assert.Equal(Convert.ToHexString(original.Block("8257").AsSpan(from)), Convert.ToHexString(exported.Block("8257").AsSpan(from)));
        for (var slot = 0; slot < OriginalImport.TeamSlots; slot++)
        {
            var at = slot * OriginalSaveGame.ClubRecordLength;
            Assert.Equal(Convert.ToHexString(original.Block("far:9657").AsSpan(at + 0x26, 0x15)),
                Convert.ToHexString(exported.Block("far:9657").AsSpan(at + 0x26, 0x15)));
        }
    }
}
