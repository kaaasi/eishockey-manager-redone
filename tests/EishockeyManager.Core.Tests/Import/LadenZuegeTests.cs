using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Import;

/// <summary>
/// Züge der Hauptschleife nach dem Laden eines HOK: Das Original tritt nach dem Lader in die Tagesfunktion 0x54C9F ein und läuft
/// für den gesicherten Tag ab dem Manager am Zug erneut durch Wurf des Listenwechsels (Datei 0x54E71, <c>random(0, M + 2)</c>) und
/// Menüaufbau (Datei 0x44E3F, <c>random(85, 115)</c> → DGROUP 0xE1A4), sofern das Ereignisbyte des Tages nicht 0 oder 0xFF ist.
/// </summary>
public sealed class LadenZuegeTests
{
    /// <summary><c>time(0)</c> von 09/10/1993 08:00:12 (Startuhr 08:00:10 + 2 s, analyse/dosbox-verlauf.md), auf 16 Bit.</summary>
    private const int Seed = 0x6C4C;

    private static OriginalSaveGame Read(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);

    /// <summary>
    /// [ORIGINAL] Gemessen im Hauptmenü nach dem Laden (Referenz-Repo <c>original/spielstaende/verlauf/file52/original-zustand/
    /// zustand.txt</c>, Punkt „geladen“, Tage 01–08): rand DGROUP 0x5984 = 0xB7F391E9 (Startwert + 5 Züge), lrandom 0xE017 =
    /// 3.204.375. Ausgangsstände FILE52 (Tag 01) und TAG01–TAG07 (Tage 02–08), je ein Manager: 3 Züge des Startpfads, 1 Wurf
    /// 0x54E71, 1 Faktor 0x44E3F.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE52.HOK")]
    [InlineData("verlauf/file52/TAG01.HOK")]
    [InlineData("verlauf/file52/TAG02.HOK")]
    [InlineData("verlauf/file52/TAG03.HOK")]
    [InlineData("verlauf/file52/TAG04.HOK")]
    [InlineData("verlauf/file52/TAG05.HOK")]
    [InlineData("verlauf/file52/TAG06.HOK")]
    [InlineData("verlauf/file52/TAG07.HOK")]
    public void Import_ZustandImHauptmenueWieImOriginal(string file)
    {
        var game = Import(Read(file));
        Assert.Equal(0xB7F391E9u, game.OriginalRandom.Rand.State);
        Assert.Equal(3_204_375, game.OriginalRandom.LRandom.State);
    }

    /// <summary>
    /// [ORIGINAL] Die Managerschleife Datei 0x54E3F beginnt nach dem Laden beim gesicherten Manager am Zug (Datei 0x54E45), nicht
    /// bei Manager 0: FILE85 (zwei Manager, Manager 1 am Zug, Ligaspieltag) zieht vor dem Menü genau einen Wurf 0x54E71 und den
    /// Faktor 0x44E3F; der Wurf für Manager 0 fiel schon vor dem Sichern.
    /// </summary>
    [GameDataFact]
    public void Import_MehrereManager_ZiehtNurFuerDenManagerAmZug()
    {
        var save = Read("FILE85.HOK");
        Assert.Equal(2, save.Block("0386")[0]);
        Assert.Equal(1, save.Block("A70E")[0]);
        var game = Import(save);
        Assert.Equal(1, game.CurrentManager);
        Assert.True(game.IsListChangeDay(game.CurrentDay));
        Assert.Equal(RandAfter(3 + 2), game.OriginalRandom.Rand.State);
    }

    /// <summary>
    /// [ORIGINAL] Am Markierungstag (Ereignisbyte 0xFF, A706) führt Datei 0x54D5F–0x54D65 am Wurf 0x54E71 und am Menü 0x54EB2
    /// vorbei zum Tageswechsel (GameState.LoadQuirk.cs); der Import zieht dort keinen Wurf des Listenwechsels.
    /// </summary>
    [GameDataFact]
    public void Import_Markierungstag_OhneWurfDesListenwechsels()
    {
        var save = Read("A706.HOK");
        Assert.Equal(1, OriginalImport.MarkerDayLoadOffset(save));
        var game = Import(save);
        Assert.False(game.IsListChangeDay(game.CurrentDay));
        Assert.Equal(new OriginalRandomState(0x1AD75E94, 3_204_375), game.OriginalRandom.Capture());
    }

    private static uint RandAfter(int draws)
    {
        var rand = new BorlandRandom();
        rand.Seed(Seed);
        for (var i = 0; i < draws; i++)
            rand.Rand();
        return rand.State;
    }
}
