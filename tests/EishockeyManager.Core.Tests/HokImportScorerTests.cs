using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Statistik der Poolangebote nach dem HOK-Import: Die Rangliste liest Pool +0x1B/+0x1C/+0x1F (em.exe Datei 0x25E30 ff.), nicht die
/// Zähler des Marktplatzes (Satz 4), die nach dem Saisonwechsel die Vorsaison tragen.
/// </summary>
public sealed class HokImportScorerTests
{
    /// <summary>
    /// Startwert, bei dem der Wurf des Listenwechsels nach dem Laden (Datei 0x54E65–0x54E7C) nicht trifft: Die Transferliste bleibt die
    /// des Spielstands mit den drei Spielern (unter 1–12 wechselt sie bei 1, 3 und 9).
    /// </summary>
    private const int Seed = 2;

    /// <summary>
    /// [ORIGINAL] FILE85 (vor dem 1. Spieltag): Statistiken → Spieler zeigt im Original eine leere Scorerliste
    /// (<c>pixel_spieler</c>). JOORIS (Pool 176), E.HOLZMANN (137) und A.SCHNEIDER (169) stehen auf dem Markt mit Vorsaisontoren
    /// im Marktplatz (+0x03 = 19, 16, 5), ihr Poolsatz hat 0 Tore, 0 Spiele und 0 Vorlagen. Vorher übernahm der Import die
    /// Marktplatzzähler, das Remake zeigte drei Scorer.
    /// </summary>
    [GameDataFact]
    public void File85_PoolOffers_HaveNoScorerPointsBeforeFirstMatchDay()
    {
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE85.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);
        foreach (var league in new[] { League.Bundesliga, League.ZweiteLiga, League.Oberliga })
            Assert.DoesNotContain(PlayerStatistics.Ranking(game, league, SkaterRanking.Scorer), e => !e.IsGoalie);
        var jooris = Assert.Single(game.Transfers.TransferMarket.Listings, l => l.Player.Name == "JOORIS").Player;
        Assert.Equal((0, 0, 0), (jooris.Goals, jooris.Games, jooris.Assists));
    }
}
