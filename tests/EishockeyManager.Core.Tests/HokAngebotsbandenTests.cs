using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Bandenwurf der Werbeangebote in Feld +4 bei jeder Art (<c>FinanceSponsors.cs</c>, Datei 0x3FD07–0x3FD37).</summary>
public sealed class HokAngebotsbandenTests
{
    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52 Tag 7 (Monatsmitte, neue Angebote): Angebot 10 (Art 1) und 40 (Art 4) tragen in +4 den Bandenwurf 2.
    /// Vorher schrieb das Remake bei allen Arten außer der Bande 1. Uhr und Startwert wie im Verlauf.
    /// </summary>
    [GameDataFact]
    public void Tag7_KeepsBoardsDrawOfEveryKind()
    {
        var raw = OriginalExportTests.RawDatabase();
        var seed = OriginalClock.Seed(new DateTime(1993, 9, 10, 8, 0, 12));
        var game = GameState.ImportOriginal(Read("verlauf/file52/TAG06.HOK"), ClubDatabase.Parse(raw), seed, originalValue: true);
        game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("C313");
        var expected = Read("verlauf/file52/TAG07.HOK").Block("C313");
        Assert.Equal(2, expected[10 * 10 + 4]);
        Assert.Equal(2, expected[40 * 10 + 4]);
        Assert.Equal(Convert.ToHexString(expected[..500]), Convert.ToHexString(exported[..500]));
    }
}
