using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Rundreise der im Menü des Markierungstags gesicherten Stände (FILE22, FILE44, FILE84A): Tagesindex, Sicherung der Tabellenfelder
/// nach dem letzten Spieltag, Play-off-Spiele aller Runden, Tausch des Endspiels, erreichte Pokalrunde, Schlüssel der Bestenliste und
/// Pool +0x1E der offenen Meldung.
/// </summary>
public sealed class HokMarkierungstagTests
{
    private const int Seed = 4711;

    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>Import ohne Tageswechsel des Ladens und Export (wie die Rundreise).</summary>
    private static (OriginalSaveGame Original, OriginalSaveGame Exported) RoundTrip(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Read(file);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        return (original, OriginalSaveGame.Read(OriginalExport.Export(game, raw)));
    }

    private static string Hex(OriginalSaveGame save, string block, int from, int length) =>
        Convert.ToHexString(save.Block(block).AsSpan(from, length));

    /// <summary>
    /// [ORIGINAL] Zähler 217, Index 216 (Datei 0x553A2 zählt den Index erst nach dem Menü). Vorher schrieb der Export ohne den
    /// Tageswechsel des Ladens Index 217 (= Zähler), der erneute Import sah dann keinen Markierungstag.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE22.HOK")]
    [InlineData("FILE44.HOK")]
    public void MarkerDayMenu_KeepsIndexBehindCounter(string file)
    {
        var (original, exported) = RoundTrip(file);
        Assert.Equal(Hex(original, "03B7", 0, 4), Hex(exported, "03B7", 0, 4));
        Assert.Equal(Hex(original, "A969", 0, 2), Hex(exported, "A969", 0, 2));
        Assert.True(OriginalImport.SavedOnMarkerDay(exported));
    }

    /// <summary>
    /// [ORIGINAL] Nach dem 44. Spieltag hält die Sicherung der Tabellenfelder den Stand nach dem 43. (0x50B45 kehrt ab 0x7A9 = 45
    /// zurück). Vorher schrieb der Export Sicherung = Feld: FILE44 358 Bytes in 36 Sätzen (Punkte, Bilanz, Tore, Gegentore, Siege,
    /// Niederlagen).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE22.HOK")]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE84A.HOK")]
    public void AfterLastMatchDay_TableBackupHoldsStandBeforeIt(string file)
    {
        var (original, exported) = RoundTrip(file);
        var length = 3 * GameState.ClubsPerLeague * OriginalImport.TableRecordLength;
        Assert.Equal(Hex(original, "8257", 3, length), Hex(exported, "8257", 3, length));
    }

    /// <summary>
    /// Remake-Verlauf: FILE16A steht vor dem 44. Spieltag (Sicherung = Feld). Nach dem 44. Spieltag des Remakes trägt die Sicherung
    /// genau die Felder von FILE16A (Punkte +0x02/+0x03, Bilanz +0x0D, Tore +0x18/+0x19, Gegentore +0x1C/+0x1D, Siege +0x28,
    /// Niederlagen +0x2C), das Feld den neuen Stand.
    /// </summary>
    [GameDataFact]
    public void LastMatchDay_InRemake_KeepsBackupOfDayBefore()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = GameState.ImportOriginal(Read("FILE16A.HOK"), ClubDatabase.Parse(raw), Seed);
        var before = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("8257");
        TestSeason.PlayMatchDay(game);
        Assert.Equal(45, OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("07A9")[0]);
        var after = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("8257");
        var changed = 0;
        for (var slot = 0; slot < 3 * GameState.ClubsPerLeague; slot++)
        {
            var at = OriginalImport.TableField(0x825A, slot);
            foreach (var (field, backup, length) in new[] { (0x00, 0x02, 2), (0x04, 0x0D, 8), (0x16, 0x18, 2), (0x1A, 0x1C, 2), (0x26, 0x28, 1), (0x2A, 0x2C, 1) })
            {
                Assert.Equal(Convert.ToHexString(before.AsSpan(at + field, length)), Convert.ToHexString(after.AsSpan(at + backup, length)));
                if (!before.AsSpan(at + field, length).SequenceEqual(after.AsSpan(at + field, length)))
                    changed++;
            }
        }
        Assert.True(changed > 0);
    }

    /// <summary>
    /// [ORIGINAL] Die Play-off-Spiele früherer Runden bleiben in 0xCCB2 an ihren Plätzen (Viertelfinale 0–7, Halbfinale 8–11). Vorher
    /// schrieb der Export nur die laufende Runde (FILE44: 0xCCB2 bis auf das Endspiel 0).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE22.HOK")]
    [InlineData("FILE44.HOK")]
    public void Playoffs_KeepGamesOfEarlierRounds(string file)
    {
        var (original, exported) = RoundTrip(file);
        Assert.Equal(Hex(original, "CCB2", 0, OriginalImport.PlayoffSlotCount * 5), Hex(exported, "CCB2", 0, OriginalImport.PlayoffSlotCount * 5));
    }

    /// <summary>
    /// [ORIGINAL] FILE22: Endspiel 3:0 für den Gast. Am fünften Termin setzt 0x315E9 dessen Siegbyte auf 0x14 und tauscht Paarung,
    /// Spiele und Siege (Datei 0x316A3–0x316C9). Vorher schrieb der Export die Setzfolge (Plätze 07/04, Siege 0/3).
    /// </summary>
    [GameDataFact]
    public void FinalWonByAway_IsSwappedWithMark()
    {
        var (original, exported) = RoundTrip("FILE22.HOK");
        Assert.Equal("0407", Hex(original, "5CFB", 0x4C, 2));
        Assert.Equal(Hex(original, "5CFB", 0x4C, 2), Hex(exported, "5CFB", 0x4C, 2));
        Assert.Equal("1400", Hex(original, "CCA4", 0x0C, 2));
        Assert.Equal(Hex(original, "CCA4", 0x0C, 2), Hex(exported, "CCA4", 0x0C, 2));
    }

    /// <summary>
    /// [ORIGINAL] Erreichte DEB-Pokalrunde +0xE6 (Datei 0x34D8D) bleibt beim Import (FILE44: 3); vorher 1 aus dem Nachspielen.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE43A.HOK")]
    public void DebCupReached_KeepsImportedRound(string file)
    {
        var (original, exported) = RoundTrip(file);
        Assert.Equal(3, original.Block("965B")[0xE6]);
        Assert.Equal(3, exported.Block("965B")[0xE6]);
    }

    /// <summary>
    /// [ORIGINAL] +0xE6 aller Manager bleibt beim Import, unabhängig davon, welche früheren Runden das Nachspielen erreicht (A706:
    /// Manager 1 hat Runde 1, das Nachspielen erreicht je nach Zufall Runde 2; FILE44: Runde 3, das Nachspielen Runde 4).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE84.HOK")]
    [InlineData("FILE84A.HOK")]
    [InlineData("FILE84B.HOK")]
    [InlineData("A706.HOK")]
    [InlineData("A706B.HOK")]
    [InlineData("FILE77.HOK")]
    public void DebCupReached_DoesNotDependOnReplay(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Read(file);
        foreach (var seed in new[] { Seed, 1, 2, 3 })
        {
            var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), seed, resumeTurn: false);
            var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
            for (var m = 0; m < game.Managers.Count; m++)
            {
                var at = m * OriginalSaveGame.ManagerRecordLength + 0xE6;
                Assert.Equal((m, original.Block("965B")[at]), (m, exported.Block("965B")[at]));
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] Runden nach dem Import zählen weiter (0x34B76 schreibt bei jedem Sieg 0x5CF3 + 1, Datei 0x34D8D): Stand mitten in
    /// der laufenden Runde, nach deren Ende ist +0xE6 der importierte Wert + 1, wenn der Verein weiter ist, sonst der importierte.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE36.HOK", 0)]
    [InlineData("A706N.HOK", 0)]
    [InlineData("A706N.HOK", 1)]
    [InlineData("FILE75.HOK", 0)]
    [InlineData("FILE75.HOK", 1)]
    public void DebCupReached_CountsRoundsAfterImport(string file, int m)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Read(file);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var cup = game.Cups.DebCup!;
        var club = game.Managers[m].ClubIndex;
        var round = cup.Rounds.Count;
        var tie = cup.Rounds[^1].Single(t => t.Involves(club));
        Assert.False(tie.IsDecided);
        Assert.True(TestSeason.RunUntil(game, () => cup.Rounds.Count > round || cup.Winner is not null));
        var advanced = tie.Winner == club ? 1 : 0;
        var at = m * OriginalSaveGame.ManagerRecordLength + 0xE6;
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(original.Block("965B")[at] + advanced, exported.Block("965B")[at]);
    }

    /// <summary>[ORIGINAL] Schlüssel der Bestenliste bleibt (FILE84A: 0x8D trotz geänderter Start-Liga); vorher 0xAD aus dem Setup.</summary>
    [GameDataFact]
    public void HighscoreKey_KeepsImportedKey()
    {
        var (original, exported) = RoundTrip("FILE84A.HOK");
        Assert.Equal("8D00", Hex(original, "0256", 0, 2));
        Assert.Equal(Hex(original, "0256", 0, 2), Hex(exported, "0256", 0, 2));
    }

    /// <summary>[ORIGINAL] Pool +0x1E = Nummer + 1 der offenen Meldung zum Spieler (FILE44 Pool 28: 1); vorher 0.</summary>
    [GameDataFact]
    public void OpenMessage_MarksPoolPlayer()
    {
        var (original, exported) = RoundTrip("FILE44.HOK");
        var at = 28 * OriginalSaveGame.PoolRecordLength + 0x1E;
        Assert.Equal(1, original.Block("far:8253")[at]);
        Assert.Equal(1, exported.Block("far:8253")[at]);
    }
}
