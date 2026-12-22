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
        Assert.True(game.IsListChangeDay(game.Seasons.CurrentDay));
        Assert.Equal(RandAfter(3 + 2), game.OriginalRandom.Rand.State);
    }

    /// <summary>
    /// [ORIGINAL] Am Markierungstag (Ereignisbyte 0xFF, A706) führt Datei 0x54D5F–0x54D65 am Wurf 0x54E71 und am Menü 0x54EB2
    /// vorbei zum Tageswechsel (GameState.LoadQuirk.cs); der Import zieht dort keinen Wurf des Listenwechsels. Danach ruft Datei
    /// 0x55350 für den gesicherten Manager am Zug (Datei 0x55332–0x5533E) das Hauptmenü 0x44E22(0xFF) (Stub 0x110:0x66 wie Datei
    /// 0x54EB2), dessen Funktionsanfang ohne Bedingung den Faktor <c>random(85, 115)</c> zieht (Datei 0x44E3F → DGROUP 0xE1A4).
    /// </summary>
    [GameDataFact]
    public void Import_Markierungstag_OhneWurfDesListenwechsels()
    {
        var save = Read("A706.HOK");
        Assert.Equal(1, OriginalImport.MarkerDayLoadOffset(save));
        var game = Import(save);
        Assert.False(game.IsListChangeDay(game.Seasons.CurrentDay));
        // Sollwert aus dem Remake (Tageswechsel des Markierungstags mit Werbebewertung und Börsentag in der Zugfolge des
        // Mitschnitts FILE52), danach genau ein Zug für den Faktor des Menüs.
        var expected = new BorlandRandom(0x1A043692);
        expected.Rand();
        Assert.Equal(new OriginalRandomState(expected.State, 3_204_375), game.OriginalRandom.Capture());
        Assert.InRange(game.Transfers.ContractTurnFactor, 85, 115);
    }

    /// <summary>
    /// [ORIGINAL] An einem reinen Europapokaltag (Ereignisbyte 0x20) mit Spiel eines Managervereins liefert die Gegnersuche 0x44A48
    /// im Zweig Datei 0x44CE2–0x44D6A den Halt (Schleife Datei 0x54DBC–0x54E37 → <c>[bp−0x1A]</c>); Datei 0x54E96 baut danach das
    /// Menü 0x44E22 trotz e &amp; 7 = 0 auf und zieht den Faktor 0x44E3F. Nach dem Laden also 3 Züge des Startpfads, Wurf 0x54E71
    /// und Faktor.
    /// </summary>
    [GameDataFact]
    public void Import_EuropapokaltagMitManagerspiel_ZiehtFaktor()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var setup = new GameSetup();
        setup.AddManager(new ManagerSetup { Name = "Joerg", Head = 6, ClubIndex = 2 });
        var game = NewGame.Create(database, setup, 7);
        for (var steps = 0; ; steps++)
        {
            Assert.True(steps < 200, "kein Europapokaltag mit Spiel des Managervereins erreicht");
            if (SeasonCalendar.Events(game.Seasons.CurrentDay) == DayEvents.EuropeanCup && game.Seasons.ManagerPlaysOn(game.Seasons.CurrentDay))
                break;
            game.Seasons.Continue();
        }

        var save = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var loaded = GameState.ImportOriginal(save, database, Seed);
        Assert.True(loaded.IsListChangeDay(loaded.Seasons.CurrentDay));
        Assert.Equal(RandAfter(3 + 2), loaded.OriginalRandom.Rand.State);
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
