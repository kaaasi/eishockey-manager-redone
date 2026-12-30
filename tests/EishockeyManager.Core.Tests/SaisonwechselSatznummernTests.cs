using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Reste im Export, die der Saisonwechsel stehen lässt (<c>GameState.SlotNumbers.cs</c>, <c>CompetitionResidue.cs</c>).</summary>
public sealed class SaisonwechselSatznummernTests
{
    private static GameState AtSeasonEnd(int seed)
    {
        var game = TestGames.Create(seed);
        PlayToSeasonEnd(game);
        return game;
    }

    private static void PlayToSeasonEnd(GameState game)
    {
        for (var steps = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 400, "Saisonende nicht erreicht");
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    /// <summary>
    /// [ORIGINAL] 0xA88D und Kaderplatz +0x16 behalten am Saisonwechsel die Satznummer (0x36169 schreibt sie nicht um; Verlauf
    /// <c>file80-weltkugel</c> TAG06 → TAG07: 0x36, FILE84 → TAG01: 0x12). Vorher stand der neue Satz desselben Vereins im Export.
    /// </summary>
    [Fact]
    public void SeasonChange_KeepsSlotNumbers()
    {
        var game = AtSeasonEnd(3);
        var player = game.Clubs[game.Managers[0].ClubIndex].Players[0];
        player.SetUnsolicitedOffer(null);
        var before = OriginalExport.Slots(game);
        var moved = 0;
        var rows = game.LeagueClubs(League.Bundesliga).Take(4).Select(c => c.Index).ToArray();
        for (var row = 0; row < rows.Length; row++)
            game.Cups.SetShownRowHome(row, rows[row]);
        var nation = NationalTeams.Germany;
        player.SetOfferClubResidue(game.Clubs[rows[0]]);
        var nationSlot = before[nation];

        game.Seasons.StartNextSeason();

        var after = OriginalExport.Slots(game);
        for (var row = 0; row < rows.Length; row++)
        {
            Assert.Equal(before[rows[row]], after[game.Cups.ShownRowHome(row)]);
            moved += game.Cups.ShownRowHome(row) != rows[row] ? 1 : 0;
        }
        Assert.True(moved > 0, "kein Satz getauscht");
        Assert.Equal(before[rows[0]], after[player.OfferClubResidue!.Index]);
        Assert.InRange(nationSlot, 52, 63);
    }

    /// <summary>Ein Land auf der Anzeigereihe: Die Ländersätze tauschen erst mit dem Beginn der neuen WM, die Nummer bleibt trotzdem.</summary>
    [Fact]
    public void SeasonChange_KeepsSlotNumberOfNation()
    {
        var moved = 0;
        for (var seed = 1; seed <= 3; seed++)
        {
            var game = AtSeasonEnd(seed);
            var before = OriginalExport.Slots(game);
            game.Cups.SetShownRowHome(0, NationalTeams.Germany);
            game.Seasons.StartNextSeason();
            Assert.Equal(before[NationalTeams.Germany], OriginalExport.Slots(game)[game.Cups.ShownRowHome(0)]);
            moved += game.Cups.ShownRowHome(0) != NationalTeams.Germany ? 1 : 0;
        }
        Assert.True(moved > 0, "Deutschland hat den Satz nie getauscht");
    }

    /// <summary>
    /// [ORIGINAL] Ein Absteiger aus der Oberliga behält in seinem Tabellensatz die Sicherungen der letzten Saison, die laufenden Felder sind
    /// leer (FILE84 → TAG01, Sätze 39 und 41). Vorher stand dort 0. Der Spielstand trägt den Rest.
    /// </summary>
    [Fact]
    public void RelegatedClub_KeepsTableBackup()
    {
        var game = AtSeasonEnd(3);
        var record = game.Seasons.CurrentRecord!;
        var leaving = game.Clubs.Where(c => c.League == League.Oberliga && record.NextLeague(c.Index, c.League) is null).ToList();
        Assert.NotEmpty(leaving);
        var before = Records(game, leaving);

        game.Seasons.StartNextSeason();

        int[] backup = [0x02, 0x03, 0x18, 0x19, 0x1C, 0x1D, 0x28, 0x2C];
        foreach (var state in new[] { game, SaveGame.Load(SaveGame.Save(game)).Game! })
        {
            var after = Records(state, leaving);
            for (var i = 0; i < leaving.Count; i++)
            {
                Assert.NotEqual(0, after[i][0x18]);
                Assert.Equal(backup.Select(f => before[i][f]), backup.Select(f => after[i][f]));
                Assert.All(new[] { 0x00, 0x01, 0x16, 0x17, 0x1A, 0x1B, 0x1E, 0x1F, 0x26, 0x27, 0x2A, 0x2B }, f => Assert.Equal(0, after[i][f]));
            }
        }
    }

    private static List<byte[]> Records(GameState game, List<Club> clubs)
    {
        var table = OriginalExport.Build(game, null).Block("8257");
        var slotOf = OriginalExport.Slots(game);
        return clubs.Select(c => table.AsSpan(OriginalImport.TableField(0x825A, slotOf[c.Index]), 0x30).ToArray()).ToList();
    }

    /// <summary>
    /// Mehrsaisonprobe: Vier Saisonwechsel mit importiertem Stand, passiv und mit täglicher Kaderpflege; der Export bleibt möglich und die
    /// Satznummern der Reste liegen im Vereinsblock.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_ExportStaysValid(bool active)
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(raw), 4711);
        for (var change = 0; change < 4; change++)
        {
            while (active && game.Seasons.Phase == SeasonPhase.Running && !game.RegularSeasonOver)
            {
                foreach (var manager in game.Managers)
                    TestSeason.KeepSquad(game, manager, extendExpired: true);
                TestSeason.PlayMatchDay(game);
            }
            PlayToSeasonEnd(game);
            game.Seasons.StartNextSeason();
            var exported = OriginalExport.Export(game, raw);
            var again = GameState.ImportOriginal(OriginalSaveGame.Read(exported), ClubDatabase.Parse(raw), 4711);
            Assert.Equal(game.Season, again.Season);
            Assert.Equal(exported, OriginalExport.Export(SaveGame.Load(SaveGame.Save(game)).Game!, raw));
        }
    }
}
