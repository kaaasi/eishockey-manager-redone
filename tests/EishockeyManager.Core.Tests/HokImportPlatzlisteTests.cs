using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Tabellenfolge bei Gleichstand nach dem HOK-Import vor dem ersten Spieltag: Platzliste DGROUP 0x5CCB (Tauschsortierung
/// 0x50B45 mit der Liste des Vortags als Ausgangsreihenfolge).
/// </summary>
public sealed class HokImportPlatzlisteTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] FILE85 (vor dem 1. Spieltag der zweiten Saison): Das Original zeigt die 1. Liga mit KREFELDER EV vorn
    /// (Platzliste 0x5CCB: KREFELDER EV, EC HEDOS MÜNCHEN, ESV KAUFBEUREN, …), das Remake zeigte EISBÄREN BERLIN vorn
    /// (Vereinsindex). Ebenso Oberliga (SC MEMMINGEN, EC KASSEL, TSV ERDING, …).
    /// </summary>
    [GameDataFact]
    public void File85_TableBeforeFirstMatchDay_FollowsPlaceList()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK")));
        var game = GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);
        var records = save.Block("far:9657");
        var places = save.Block("5CCB");
        foreach (var league in new[] { League.Bundesliga, League.ZweiteLiga, League.Oberliga })
        {
            var expected = Enumerable.Range(0, GameState.ClubsPerLeague)
                .Select(i => OriginalImport.ClubName(records, places[(int)league * GameState.ClubsPerLeague + i])).ToList();
            var table = LeagueTable.Compute(game, league, TableView.Gesamt, 0).Select(r => r.Club.Name).ToList();
            Assert.Equal(expected, table);
        }
        Assert.Equal("KREFELDER EV", LeagueTable.Compute(game, League.Bundesliga, TableView.Gesamt, 0)[0].Club.Name);
    }
}
