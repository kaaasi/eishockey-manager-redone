using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Felder, an denen die Originalstände außerhalb von FILE01–FILE49A abwichen: Name im Modus „nur Weltkugel“, Pool +0x1C ohne
/// Aufstiegsrunde, Pool +0x1B mit WM-Toren, Preisrest im Nationalkader, Gleichstand im Play-off, leerer Saisonverlauf und Sicherung der
/// Tabelle nach „Neuer“, Zähler eines nach dem Laden gesicherten Stands.
/// </summary>
public sealed class HokFremdstaendeTests
{
    private const int Seed = 4711;

    private static (OriginalSaveGame Original, OriginalSaveGame Exported, GameState Game) RoundTrip(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        return (original, OriginalSaveGame.Read(OriginalExport.Export(game, raw)), game);
    }

    /// <summary>[ORIGINAL] „DEUTSCHLAND\0BERLIN“: Rest des Vereinsnamens hinter dem Namen des Landes (vorher 0).</summary>
    [GameDataTheory]
    [InlineData("FILE92.HOK", 33)]
    [InlineData("FILE93.HOK", 27)]
    public void WorldOnly_ClubName_KeepsTailOfClubName(string file, int slot)
    {
        var (original, exported, _) = RoundTrip(file);
        var at = slot * OriginalSaveGame.ClubRecordLength;
        var expected = original.Block("far:9657").AsSpan(at, OriginalImport.ClubNameLength).ToArray();
        Assert.Equal("BERLIN"u8.ToArray(), expected[12..18]);
        Assert.Equal(expected, exported.Block("far:9657").AsSpan(at, OriginalImport.ClubNameLength).ToArray());
    }

    /// <summary>[ORIGINAL] Aufstiegsrunde: Kaderplatz +0x06 = 50, Pool +0x1C = 44 (vorher schrieb der Export 50).</summary>
    [GameDataTheory]
    [InlineData("FILE77.HOK")]
    [InlineData("A706.HOK")]
    public void PoolGames_WithoutPromotionRound(string file)
    {
        var (original, exported, _) = RoundTrip(file);
        var pool = original.Block("far:8253");
        var differing = 0;
        for (var m = 0; m < 2; m++)
            for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
            {
                var s = original.Block("5DC3").AsSpan(m * 0x618 + k * OriginalSaveGame.SquadSlotLength, OriginalSaveGame.SquadSlotLength);
                var at = s[0x0F] * OriginalSaveGame.PoolRecordLength + 0x1C;
                if (s[0x15] == 0 && s[0x0A] == 0 && s[0x06] == 0)
                    continue;
                if (s[0x06] != pool[at])
                    differing++;
                Assert.Equal(pool[at], exported.Block("far:8253")[at]);
            }
        Assert.True(differing >= 10, $"nur {differing} Plätze mit Aufstiegsrunde");
    }

    /// <summary>Remake: Spiele in Play-offs und Aufstiegsrunde zählen im Ligafeld, nicht in Pool +0x1C.</summary>
    [Fact]
    public void CountGame_PlayoffAndRelegation_OnlyInSlotGames()
    {
        var p = new Player { Name = "TEST", Role = PlayerRole.Forward };
        p.CountGame(CompetitionSlot.League, MatchCompetition.League);
        p.CountGame(CompetitionSlot.League, MatchCompetition.Relegation);
        p.CountGame(CompetitionSlot.League, MatchCompetition.Playoff);
        p.CountGame(CompetitionSlot.Cup, MatchCompetition.DebCup);
        Assert.Equal(3, p.SeasonGames(CompetitionSlot.League));
        Assert.Equal(2, p.PlayoffGames);
        Assert.Equal(1, p.PoolLeagueGames);
        p.ResetCompetitionCounters();
        Assert.Equal(0, p.PlayoffGames);
    }

    /// <summary>[ORIGINAL] Pool +0x1B = Ligatore + WM-Tore am Satz 5 (FILE54 Pool 25 R.FISCHER: 0 + 2; vorher 0).</summary>
    [GameDataFact]
    public void PoolGoals_IncludeWorldCupGoals()
    {
        var (original, exported, _) = RoundTrip("FILE54.HOK");
        var at = 25 * OriginalSaveGame.PoolRecordLength + 0x1B;
        Assert.Equal(2, original.Block("far:8253")[at]);
        Assert.Equal(2, exported.Block("far:8253")[at]);
    }

    /// <summary>[APPROX] Preisrest des freien Platzes 7 im Nationalkader (0x124F80; vorher 0).</summary>
    [GameDataTheory]
    [InlineData("FILE77.HOK")]
    [InlineData("FILE78.HOK")]
    [InlineData("A706BN.HOK")]
    public void NationalSquad_KeepsPriceResidue(string file)
    {
        var (original, exported, _) = RoundTrip(file);
        var at = OriginalImport.NationalRecord * 0x618 + 7 * OriginalSaveGame.SquadSlotLength + 0x2C;
        Assert.Equal(0x124F80, BitConverter.ToInt32(original.Block("5DC3"), at));
        Assert.Equal(0x124F80, BitConverter.ToInt32(exported.Block("5DC3"), at));
    }

    /// <summary>[ORIGINAL] Halbfinale Spiel 4 4:4, der Gast gewinnt: Gleichstand bleibt (vorher 5:4 für den Platz 8).</summary>
    [GameDataTheory]
    [InlineData("FILE77.HOK")]
    [InlineData("A706B.HOK")]
    public void Playoff_DrawWonByAway_StaysDraw(string file)
    {
        var (original, exported, _) = RoundTrip(file);
        Assert.Equal(0x40, original.Block("CCB2")[0x32]);
        Assert.Equal(0x40, exported.Block("CCB2")[0x32]);
        Assert.Equal(original.Block("CCB2")[0x33], exported.Block("CCB2")[0x33]);
    }

    /// <summary>[ORIGINAL] Hinzugekommener Manager: Ligabyte aller 50 Einträge 0xFF (FILE84B; FILE85 nach einer Saison 49).</summary>
    [GameDataTheory]
    [InlineData("FILE65.HOK", 50)]
    [InlineData("FILE84B.HOK", 50)]
    [InlineData("FILE85.HOK", 49)]
    public void AddedManager_HistoryEmpty(string file, int empty)
    {
        var (original, exported, _) = RoundTrip(file);
        int Count(OriginalSaveGame s) => Enumerable.Range(0, OriginalImport.HistoryEntries)
            .Count(i => s.Block("965B")[OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i] == 0xFF);
        Assert.Equal(empty, Count(original));
        Assert.Equal(empty, Count(exported));
        // Manager 0 (Spielstart): freie Einträge 0.
        var last = OriginalImport.HistoryOffset + 4 * (OriginalImport.HistoryEntries - 1);
        Assert.Equal(0, original.Block("965B")[last]);
        Assert.Equal(0, exported.Block("965B")[last]);
    }

    /// <summary>Remake: „Neuer“ setzt den leeren Verlauf nur für den neuen Manager.</summary>
    [GameDataFact]
    public void AddManager_Remake_WritesHistoryEmpty()
    {
        var raw = OriginalExportTests.RawDatabase();
        var setup = new GameSetup();
        setup.AddManager(new ManagerSetup { Name = "Joerg", Head = 6, ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Parse(raw), setup, Seed);
        TestSeason.PlayMatchDay(game);
        game.Seasons.AddManager(new ManagerSetup { Name = "Neu", Head = 4, ClubIndex = 7 });
        var records = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("965B");
        for (var i = 0; i < OriginalImport.HistoryEntries; i++)
        {
            Assert.Equal(0, records[OriginalImport.HistoryOffset + 4 * i]);
            Assert.Equal(0xFF, records[OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i]);
        }
    }

    /// <summary>
    /// [ORIGINAL] FILE84A → „Neuer“ → FILE84B: Sicherung der Bundesliga und 2. Liga = aktueller Stand, Oberliga unverändert. Das Remake
    /// macht aus FILE84A mit einem hinzugefügten Manager dieselbe Sicherung wie FILE84B.
    /// </summary>
    [GameDataFact]
    public void AddManager_AfterLastMatchDay_BackupIsCurrent()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var file84A = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84A.HOK")));
        var file84B = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84B.HOK")));
        var game = GameState.ImportOriginal(file84A, database, Seed, resumeTurn: false);
        Assert.False(game.Cups.TableBackupCurrent);
        game.Seasons.AddManager(new ManagerSetup { Name = "NeuerSpieler", Head = 3, ClubIndex = game.Clubs.First(c => c.Name == "ES WEIßWASSER").Index });
        Assert.True(game.Cups.TableBackupCurrent);
        var table = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("8257");
        for (var slot = 0; slot < 36; slot++)
            foreach (var field in new[] { 0x02, 0x03, 0x18, 0x19, 0x1C, 0x1D, 0x28, 0x29, 0x2C, 0x2D })
            {
                var at = OriginalImport.TableField(0x825A + field, slot);
                Assert.True(file84B.Block("8257")[at] == table[at], $"Satz {slot} +0x{field:X}");
            }
        Assert.True(GameState.ImportOriginal(file84B, database, Seed, resumeTurn: false).Cups.TableBackupCurrent);
    }

    /// <summary>[ORIGINAL] Nach dem Laden gesichert (FILE84, FILE84B): Zähler 218, Datum 15. (vorher 217 und 14.).</summary>
    [GameDataTheory]
    [InlineData("FILE84.HOK")]
    [InlineData("FILE84B.HOK")]
    public void SavedAfterLoad_KeepsCounterAndDate(string file)
    {
        var (original, exported, game) = RoundTrip(file);
        Assert.Equal(1, game.LoadCounterOffset);
        Assert.Equal(original.Block("03B7"), exported.Block("03B7"));
        Assert.Equal(original.Block("5A20"), exported.Block("5A20"));
        Assert.Equal(original.Block("A969"), exported.Block("A969"));
    }
    /// <summary>
    /// [ORIGINAL] Sätze 36–47 nach dem Saisonwechsel eines importierten Stands: Der Absteiger aus der Oberliga steht auf dem Satz seines
    /// Nachrückers, die übrigen bleiben (Datei 0x36169; A706 → A706N, FILE77 → FILE78). Vorher schrieb der Export nach dem Wechsel die
    /// verbliebenen Vereine in der Folge des Imports und die Absteiger dahinter nach Index. Über vier Saisonwechsel (Mehrsaisonprobe).
    /// </summary>
    [GameDataFact]
    public void OutsideSlots_AfterSeasonChanges_FollowOberligaPairs()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE77.HOK")));
        var game = GameState.ImportOriginal(original, database, Seed);
        var expected = Enumerable.Range(SeasonModule.FirstOutsidePlace, 12)
            .Select(slot => OriginalImport.ClubName(original.Block("far:9657"), slot)).ToArray();
        var start = game.Season;
        for (var guard = 0; game.Season < start + 4 && !game.Seasons.IsGameOver; guard++)
        {
            Assert.True(guard < 4000, "Saisonwechsel bleibt hängen.");
            foreach (var m in game.Managers)
                TestSeason.KeepSquad(game, m, extendExpired: true);
            var season = game.Season;
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                game.Seasons.StartNextSeason();
            else
                game.Seasons.Continue();
            if (game.Season == season)
                continue;
            var record = game.Seasons.History[^1];
            var arriving = record.PromotedInto[League.Oberliga];
            for (var k = 0; k < record.LeftOberliga.Count && k < arriving.Count; k++)
            {
                var at = Array.IndexOf(expected, game.Clubs[arriving[k]].Name);
                if (at >= 0)
                    expected[at] = game.Clubs[record.LeftOberliga[k]].Name;
            }
            var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
            var actual = Enumerable.Range(SeasonModule.FirstOutsidePlace, 12)
                .Select(slot => OriginalImport.ClubName(exported.Block("far:9657"), slot)).ToArray();
            Assert.Equal(expected, actual);
        }
        Assert.Equal(start + 4, game.Season);
    }
}
