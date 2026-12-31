using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Tore des Vereinssatzes 0 auf dem ersten freien Managersatz (<c>MatchEngine.Statistics.cs</c>).</summary>
public sealed class HokFreieSaetzeTests
{
    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52 Tag 3 (EISBÄREN BERLIN auf Vereinssatz 0 gegen ES WEIßWASSER): 0x541D9 schreibt die zwei Tore der
    /// Eisbären dem freien Satz 1 gut (Feld 965B + 0x14 = 0), auf Platz [0xE2A7] des zuletzt gewählten Weißwasser-Schützen – Platz 18
    /// und 24 je +0x03/+0x22 = 1 – und Poolsatz 0 +0x1B 0 → 2. Vorher blieben Satz 1 und Pool 0 auf dem Stand von TAG02. Uhr und
    /// Startwert wie im Verlauf (09/10/1993 08:00:10, srand + 2 s).
    /// </summary>
    [GameDataFact]
    public void Tag3_CountsGoalsOfRecordZeroOnVacantRecord()
    {
        var raw = OriginalExportTests.RawDatabase();
        var seed = OriginalClock.Seed(new DateTime(1993, 9, 10, 8, 0, 12));
        var game = GameState.ImportOriginal(Read("verlauf/file52/TAG02.HOK"), ClubDatabase.Parse(raw), seed, originalValue: true);
        game.Continue();
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var tag03 = Read("verlauf/file52/TAG03.HOK");
        Assert.Equal(2, tag03.Block("far:8253")[0x1B]);
        Assert.Equal(tag03.Block("far:8253")[0x1B], exported.Block("far:8253")[0x1B]);
        Assert.Equal(Convert.ToHexString(tag03.Block("5DC3").AsSpan(0x618, 0x618)),
            Convert.ToHexString(exported.Block("5DC3").AsSpan(0x618, 0x618)));
    }

    /// <summary>
    /// [ORIGINAL] Nur in der Managerpaarung: Für einen Verein ohne Manager läuft 0x541D9 nur über die Szene 0x53C57 (Datei
    /// 0xAB47–0xAB90, Paarung in der Liste 0xA762); der Direktaufruf Datei 0xAA01 verlangt Vereinsfeld 0x16 ≠ 0 des Schützen
    /// (0xA9D6–0xA9F5). Verlauf FILE52 Tag 2 (TAG01 → TAG02): der Verein auf Vereinssatz 0 trifft, spielt aber nicht gegen einen
    /// Managerverein – Satz 1 und Poolsatz 0 +0x1B bleiben wie in TAG01. Uhr und Startwert wie im Verlauf.
    /// </summary>
    [GameDataFact]
    public void Tag2_GoalsOutsideManagerMatch_LeaveVacantRecordUntouched()
    {
        var raw = OriginalExportTests.RawDatabase();
        var tag01 = Read("verlauf/file52/TAG01.HOK");
        var tag02 = Read("verlauf/file52/TAG02.HOK");
        var seed = OriginalClock.Seed(new DateTime(1993, 9, 10, 8, 0, 12));
        var game = GameState.ImportOriginal(tag01, ClubDatabase.Parse(raw), seed, originalValue: true);
        var slotOf = OriginalExport.Slots(game);
        var zero = game.Clubs.Single(c => slotOf[c.Index] == 0);
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var known = game.Cups.Results.Count;
        game.Continue();
        var today = game.Cups.Results.Skip(known).Where(r => r.Involves(zero.Index)).ToList();

        // Machbarkeit: Der Tag prüft nur etwas, wenn der Verein auf Satz 0 trifft, ohne einen Managerverein als Gegner, und das
        // Original Satz 1 und Pool 0 an diesem Tag nicht ändert.
        var match = Assert.Single(today);
        Assert.True(match.For(zero.Index).For > 0, $"{zero.Name} ohne Tor an Tag 2 – der Stand prüft die Einschränkung nicht");
        Assert.False(managed.Contains(match.Home) || managed.Contains(match.Away), "Satz 0 spielt gegen einen Managerverein");
        Assert.Equal(Convert.ToHexString(tag01.Block("5DC3").AsSpan(0x618, 0x618)),
            Convert.ToHexString(tag02.Block("5DC3").AsSpan(0x618, 0x618)));
        Assert.Equal(tag01.Block("far:8253")[0x1B], tag02.Block("far:8253")[0x1B]);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(tag02.Block("far:8253")[0x1B], exported.Block("far:8253")[0x1B]);
        Assert.Equal(Convert.ToHexString(tag02.Block("5DC3").AsSpan(0x618, 0x618)),
            Convert.ToHexString(exported.Block("5DC3").AsSpan(0x618, 0x618)));
    }

    /// <summary>[ORIGINAL] Nur der Verein auf Vereinssatz 0 und nur ohne eigenen Manager; mit vier Managern ist kein Satz frei.</summary>
    [GameDataFact]
    public void VacantRecord_OnlyRecordZeroWithoutManager()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = GameState.ImportOriginal(Read("verlauf/file52/TAG02.HOK"), ClubDatabase.Parse(raw), 4711, originalValue: true);
        var slotOf = OriginalExport.Slots(game);
        var zero = game.Clubs.Single(c => slotOf[c.Index] == 0);
        var other = game.Clubs.First(c => slotOf[c.Index] == 1);
        Assert.Equal(1, game.Matches.VacantScorerRecord(zero));
        Assert.Null(game.Matches.VacantScorerRecord(other));
        Assert.Null(game.Matches.VacantScorerRecord(game.Clubs[game.Managers[0].ClubIndex]));
    }
}
