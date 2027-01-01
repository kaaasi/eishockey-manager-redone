using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Strafbank der Managervereine nach den Spielen des Tages leeren (<c>MatchEngine.PenaltyBox.cs</c>).</summary>
public sealed class HokStrafbankTagesendeTests
{
    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52 Tag 5 (DEB-Pokal, nach 60 Minuten entschieden): ES WEIßWASSER (Satz 7) endet mit einer Strafe
    /// (0x32/0x33 = 4/9); die Tagesfunktion 0x54C9F zählt danach die Strafbank jedes Managervereins herunter, bis sie leer ist
    /// (Datei 0x550A0–0x550DC), TAG05 hat 5/0. Vorher schrieb das Remake 4/9. Uhr und Startwert wie im Verlauf.
    /// </summary>
    [GameDataFact]
    public void Tag5_EmptiesManagerPenaltyBox()
    {
        var raw = OriginalExportTests.RawDatabase();
        var seed = OriginalClock.Seed(new DateTime(1993, 9, 10, 8, 0, 12));
        var game = GameState.ImportOriginal(Read("verlauf/file52/TAG04.HOK"), ClubDatabase.Parse(raw), seed, originalValue: true);
        game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("far:9657");
        var expected = Read("verlauf/file52/TAG05.HOK").Block("far:9657");
        const int at = 7 * 0x3D;
        Assert.Equal(Convert.ToHexString(expected.AsSpan(at + 0x2C, 8)), Convert.ToHexString(exported.AsSpan(at + 0x2C, 8)));
        Assert.Equal(5, exported[at + 0x32]);
        Assert.Equal(0, exported[at + 0x33]);
    }
}
