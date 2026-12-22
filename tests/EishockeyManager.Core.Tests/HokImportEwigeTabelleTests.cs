using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Ewige Tabelle und Ewige Bilanz nach dem HOK-Import (Statistiken → Früher): Punkte DGROUP 0x82A3 + 0x50 · Satz, Titel
/// 0x8257 + 0x50 · Satz + k, Bilanz im Managersatz +0x13B (em.exe Datei 0x2E356).
/// </summary>
public sealed class HokImportEwigeTabelleTests
{
    private const int Seed = 4711;

    private static GameState Import(string file) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);

    /// <summary>
    /// [ORIGINAL] FILE85 (vor dem 1. Spieltag der zweiten Saison): Das Original zeigt ESV KAUFBEUREN mit 100 Punkten, Meister und
    /// DEB-Pokal vorn, dann ES WEIßWASSER (Satz 8) vor KREFELDER EV (Satz 3), beide 52 – die Tauschsortierung Datei 0x2E36B ist bei
    /// Gleichstand nicht stabil. Das Remake zeigte überall 0 Punkte.
    /// </summary>
    [GameDataFact]
    public void File85_EternalTable_FromTableRecords()
    {
        var game = Import("FILE85.HOK");
        var table = game.Statistics.EternalTable;
        Assert.Equal(42, table.Count);
        string Row(int i) => $"{game.Clubs[table[i].Club].Name} {table[i].Points} {table[i].Championships}/{table[i].CupWins}/{table[i].EuropeanCupWins}";
        Assert.Equal("ESV KAUFBEUREN 100 1/1/0", Row(0));
        Assert.Equal("ES WEIßWASSER 52 0/0/0", Row(1));
        Assert.Equal("KREFELDER EV 52 0/0/0", Row(2));
        Assert.Equal("EC HEDOS MÜNCHEN 51 0/0/0", Row(3));
        Assert.Equal(0, table[^1].Points);
    }

    /// <summary>
    /// [ORIGINAL] FILE85, Manager 1 (NeuerSpieler, ES WEIßWASSER): Bilanz 74:14 Punkte, 229:103 Tore, 35 Siege, 5 Niederlagen,
    /// 4 Unentschieden (Original `pixel_frueher`); Heim 41:3, 124:37, 20/1/1. Das Remake zeigte 0.
    /// </summary>
    [GameDataFact]
    public void File85_ManagerBalance_FromManagerRecord()
    {
        var game = Import("FILE85.HOK");
        var (home, away) = game.Statistics.ManagerBalance(1);
        var total = home.Plus(away);
        Assert.Equal((74, 14, 229, 103, 35, 5, 4),
            (total.PointsPlus, total.PointsMinus, total.GoalsFor, total.GoalsAgainst, total.Wins, total.Losses, total.Draws));
        Assert.Equal((41, 3, 124, 37, 20, 1, 1),
            (home.PointsPlus, home.PointsMinus, home.GoalsFor, home.GoalsAgainst, home.Wins, home.Losses, home.Draws));
    }

    /// <summary>
    /// Rundreise: Export schreibt Ewige Punkte, Titel und Bilanz zurück, der erneute Import liefert dieselbe Tabelle; die Bytes der
    /// Felder gleichen dem Original.
    /// </summary>
    [GameDataFact]
    public void File85_Export_WritesEternalFieldsBack()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var slot = 0; slot < OriginalImport.EternalSlots; slot++)
        {
            var points = OriginalImport.TableField(OriginalImport.EternalPointsField, slot);
            Assert.Equal(original.Block("8257").AsSpan(points, 4).ToArray(), exported.Block("8257").AsSpan(points, 4).ToArray());
            var titles = OriginalImport.TableField(OriginalImport.EternalTitlesField, slot);
            Assert.Equal(original.Block("8257").AsSpan(titles, 3).ToArray(), exported.Block("8257").AsSpan(titles, 3).ToArray());
        }
        for (var m = 0; m < 2; m++)
        {
            var at = m * OriginalSaveGame.ManagerRecordLength + OriginalImport.ManagerBalanceOffset;
            Assert.Equal(original.Block("965B").AsSpan(at, 0x20).ToArray(), exported.Block("965B").AsSpan(at, 0x20).ToArray());
        }
    }

    /// <summary>
    /// [ORIGINAL] FILE85: Saisonverlauf 965B+0x18 (Datei 0x55AE1–0x55DBD). Manager 1: 0x0D 0x01 0x1E 0x00 = „1993 1. Platz der
    /// Zweite Liga“, DEB-Pokal nicht im Wettbewerb, Europacup nicht im Wettbewerb (Original `pixel_verein`); Manager 0: 0x0C 0x00
    /// 0x03 0x00 = 12. Platz der Bundesliga, DEB-Pokal Runde 3. Das Remake zeigte „Im ersten Jahr gibt's hier noch keine
    /// Einträge…“. Der Export schreibt die Bytes zurück.
    /// </summary>
    [GameDataFact]
    public void File85_ManagerHistory_FromManagerRecord()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var h = Assert.Single(game.Statistics.ManagerHistory(1));
        Assert.Equal((1993, League.ZweiteLiga, 1, LeagueOutcome.Rank, CupOutcome.NotParticipating, CupOutcome.NotParticipating),
            (h.Season, h.League, h.Rank, h.LeagueOutcome, h.Deb, h.Europe));
        var first = Assert.Single(game.Statistics.ManagerHistory(0));
        Assert.Equal((League.Bundesliga, 12, CupOutcome.Eliminated, 2), (first.League, first.Rank, first.Deb, first.DebRound));

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var m = 0; m < 2; m++)
        {
            var at = m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset;
            Assert.Equal(original.Block("965B").AsSpan(at, 4).ToArray(), exported.Block("965B").AsSpan(at, 4).ToArray());
        }
    }

    /// <summary>
    /// [ORIGINAL] FILE85: WM-Platzfolgen DGROUP 0x828B + 0x50 · Satz der Länder (Datei 0x3B22F). Eine WM: RUSSLAND 8 P., SCHWEDEN 7,
    /// KANADA 6, DEUTSCHLAND 5, FINNLAND 4, SCHWEIZ 3, TSCHECHEI 2, NORWEGEN 1 (Original `pixel_wm_statistik`); das Remake zeigte
    /// überall 0 P. Der Export schreibt die Folge zurück.
    /// </summary>
    [GameDataFact]
    public void File85_WorldCupRankings_FromNationRecords()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var ranking = Assert.Single(game.National.WorldCupRankings);
        Assert.Equal(["RUSSLAND", "SCHWEDEN", "KANADA", "DEUTSCHLAND", "FINNLAND", "SCHWEIZ", "TSCHECHEI", "NORWEGEN"],
            ranking.Take(8).Select(c => game.Clubs[c].Name));
        Assert.Equal(8, game.National.WorldCupPoints(ranking[0]));

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var slot = NationalTeams.First; slot < NationalTeams.First + WorldCup.Teams; slot++)
        {
            var at = OriginalImport.TableField(OriginalImport.WorldCupPlacesField, slot);
            Assert.Equal(original.Block("8257").AsSpan(at, NationalModule.MaxWorldCupRankings).ToArray(),
                exported.Block("8257").AsSpan(at, NationalModule.MaxWorldCupRankings).ToArray());
        }
    }
}
