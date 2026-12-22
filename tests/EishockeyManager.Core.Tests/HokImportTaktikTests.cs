using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Anzeige unter „AUTOM.“ der Vereine nach dem HOK-Import. [ORIGINAL] Der Taktikbildschirm holt beim Öffnen den Grundwert
/// der Automatik aus dem Vereinssatz zurück (+0x26 := +0x2D, Datei 0x48003) und sichert ihn beim Verlassen (+0x2D := +0x26,
/// Datei 0x48650); die Zuschläge stehen in +0x27–0x2B, der Angriff in +0x35–0x3A (Spielvorbereitung 0x8365).
/// </summary>
public sealed class HokImportTaktikTests
{
    private const int Seed = 4711;

    private static (OriginalSaveGame Save, GameState Game) Import(string file)
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        return (save, GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed));
    }

    private static int[] Shown(Tactics t, bool attack) =>
        [.. Enumerable.Range(0, Tactics.Situations).Select(i => attack ? t.ShownAttack(0, (ScoreSituation)i) : t.ShownEffort(0, (ScoreSituation)i))];

    /// <summary>
    /// FILE85 (Taktik, Bild <c>pixel_taktik</c>): ES WEISSWASSER (Manager 1, „AUTOM.“) zeigt 40/20/20/15/20/0 und 0/4/5/6/7/4, KÖLNER
    /// EC (Manager 0, „AUTOM.“) 40/20/20/15/20/0 und 0/5/6/4/4/0 – die Werte der Vereinssätze 8 und 20. Vorher zeigte das Remake
    /// die Zeile seines Nachspielens (0, wenn die Automatik dort nicht geschrieben hatte).
    /// </summary>
    [GameDataFact]
    public void File85_AutoLineOfManagerClubs_FromClubRecord()
    {
        var (_, game) = Import("FILE85.HOK");
        var weisswasser = game.Clubs[game.Managers[1].ClubIndex];
        Assert.Equal(TacticMode.Auto, weisswasser.Tactics.EffortMode);
        Assert.Equal([40, 20, 20, 15, 20, 0], Shown(weisswasser.Tactics, attack: false));
        Assert.Equal([0, 4, 5, 6, 7, 4], Shown(weisswasser.Tactics, attack: true));
        var koeln = game.Clubs[game.Managers[0].ClubIndex];
        Assert.Equal([40, 20, 20, 15, 20, 0], Shown(koeln.Tactics, attack: false));
        Assert.Equal([0, 5, 6, 4, 4, 0], Shown(koeln.Tactics, attack: true));
    }

    /// <summary>
    /// Jeder Vereinssatz mit Kader (ohne Nationalteams, ohne den Satz des Landes im Modus „nur Weltkugel“): Anzeige „AUTOM.“ =
    /// +0x2D, +0x27–0x2B und +0x35–0x3A; der Export schreibt dieselben Bytes zurück.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(Saves))]
    public void AllClubs_AutoLine_ImportedAndExported(string file)
    {
        var (save, game) = Import(file);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var records = save.Block("far:9657");
        var checkedClubs = 0;
        foreach (var club in game.Clubs.Where(c => !TransferMarket.IsNationalTeam(c)))
        {
            if (game.National.WorldOnly && club.Index == game.Managers[0].ClubIndex)
                continue;
            var slot = Enumerable.Range(0, OriginalExport.ClubSlots).FirstOrDefault(s => OriginalImport.ClubName(records, s) == club.Name, -1);
            if (slot < 0)
                continue;
            var r = records.AsSpan(slot * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength);
            int[] effort = [r[0x2D], r[0x27], r[0x28], r[0x29], r[0x2A], r[0x2B]];
            if (club.Tactics.EffortMode == TacticMode.Auto)
                Assert.Equal(effort, Shown(club.Tactics, attack: false));
            if (club.Tactics.AttackMode == TacticMode.Auto)
                Assert.Equal(r.Slice(0x35, 6).ToArray().Select(b => (int)b), Shown(club.Tactics, attack: true));
            // Satz des Vereins im Export (die Satzfolge außerhalb der Ligen führt das Remake nicht, OriginalExportRoundTripTests).
            var exportedSlot = Enumerable.Range(0, OriginalExport.ClubSlots)
                .First(s => OriginalImport.ClubName(exported.Block("far:9657"), s) == club.Name);
            var e = exported.Block("far:9657").AsSpan(exportedSlot * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength);
            Assert.Equal(r.Slice(0x27, 5).ToArray(), e.Slice(0x27, 5).ToArray());
            Assert.Equal(r[0x2D], e[0x2D]);
            Assert.Equal(r.Slice(0x35, 6).ToArray(), e.Slice(0x35, 6).ToArray());
            checkedClubs++;
        }
        Assert.True(checkedClubs >= 36, $"{file}: nur {checkedClubs} Vereine geprüft");
    }

    public static TheoryData<string> Saves() => OriginalExportRoundTripTests.Saves();
}
