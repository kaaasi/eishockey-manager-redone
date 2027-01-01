using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Felder vom Ende des letzten Spiels im Vereinssatz (0x2C Bits 0–3 und 7, 0x2F, 0x31–0x33) und im Kaderplatz (+0x1A Bit 7, +0x1B):
/// Import und Export eines Stands nach einem Spieltag (Verlauf FILE52) und das Festhalten am Spielende im Remake.
/// </summary>
public sealed class HokSpielendeFelderTests
{
    private const int Seed = 4711;

    private static (OriginalSaveGame Original, GameState Game, OriginalSaveGame Exported) RoundTrip(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, originalValue: true);
        return (original, game, OriginalSaveGame.Read(OriginalExport.Export(game, raw)));
    }

    /// <summary>
    /// TAG03: Satz 6 endete mit vier Feldspielern und belegter Strafbank (0x32/0x33 = 4/2), Satz 7 (Managerverein) mit Modus 2 und
    /// Minuten auf dem Eis; vorher schrieb der Export 0x2C nur mit den Angriffsbits und 0x2F/0x31–0x33 als 0.
    /// </summary>
    [GameDataFact]
    public void Tag03_ClubMatchEndFields_SurviveImportAndExport()
    {
        var (original, game, exported) = RoundTrip("verlauf/file52/TAG03.HOK");
        var a = original.Block("far:9657");
        var b = exported.Block("far:9657");
        var len = OriginalSaveGame.ClubRecordLength;
        Assert.Equal(4, a[6 * len + 0x32]);
        Assert.Equal(2, a[6 * len + 0x33]);
        for (var slot = 0; slot < 3 * GameState.ClubsPerLeague; slot++)
            foreach (var at in new[] { 0x2C, 0x2F, 0x31, 0x32, 0x33 })
                Assert.True(a[slot * len + at] == b[slot * len + at], $"Satz {slot} +0x{at:X2}: {a[slot * len + at]:X2} → {b[slot * len + at]:X2}");
        var club = game.Clubs.First(c => OriginalImport.ClubName(a, 6) == c.Name);
        Assert.Equal(4, club.Tactics.MatchSkaters);
        Assert.Equal(2, club.Tactics.MatchPenaltyBox);
    }

    /// <summary>
    /// TAG03: Energie +0x1B und „hat gespielt“ +0x1A Bit 7 aller Kaderplätze des Managers überstehen die Rundreise; vorher schrieb
    /// der Export fest 0/90.
    /// </summary>
    [GameDataFact]
    public void Tag03_SquadEnergyAndPlayedFlag_SurviveImportAndExport()
    {
        var (original, _, exported) = RoundTrip("verlauf/file52/TAG03.HOK");
        var played = 0;
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var a = OriginalImport.SquadSlot(original, 0, k);
            if (a[0x0F] == 0)
                continue;
            var b = OriginalImport.SquadSlot(exported, 0, k);
            Assert.Equal(a[0x1A], b[0x1A]);
            Assert.Equal(a[0x1B], b[0x1B]);
            played += a[0x1A] >> 7;
        }
        Assert.Equal(16, played); // [ORIGINAL] TAG03: 16 Aufgestellte im Spiel des dritten Tags
    }

    /// <summary>
    /// Nach einem Spieltag des Remakes stehen die Felder vom Spielende: jeder Ligaverein mit 4–6 Feldspielern, der Favorit jeder
    /// Paarung mit Bit 7, die Aufgestellten des Managers mit Energie unter dem Start und „hat gespielt“.
    /// </summary>
    [Fact]
    public void RemakeMatchDay_RecordsMatchEndFields()
    {
        var game = TestGames.Create();
        TestSeason.PlayMatchDay(game);
        foreach (var league in Enum.GetValues<League>())
            foreach (var club in game.LeagueClubs(league))
                Assert.InRange(club.Tactics.MatchSkaters, 3, 6);
        Assert.Contains(game.Clubs, c => c.Tactics.MatchFavorite);
        var manager = game.Clubs[game.Managers[0].ClubIndex];
        var lineup = manager.Players.Where(p => manager.Lineup.FindSlot(p) is not null).ToList();
        Assert.NotEmpty(lineup);
        // Die Neuaufstellung nach dem Spiel (Tageslauf bis zum nächsten Spieltag) darf einzelne Plätze tauschen; gespielt haben so
        // viele wie aufgestellt.
        Assert.Equal(lineup.Count, manager.Players.Count(p => p.PlayedLastMatch));
        Assert.All(manager.Players, p => Assert.InRange(p.MatchEnergy, 1, MatchEngine.EnergyCeiling));
        Assert.Contains(lineup, p => p.MatchEnergy < MatchEngine.PreparedPlayerEnergy(p));
    }
}
