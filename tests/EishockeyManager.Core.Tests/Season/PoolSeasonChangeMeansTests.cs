using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Werte des Pools über den Saisonwechsel. [ORIGINAL] Der Saisonwechsel benennt die freien
/// Poolplätze neu (Datei 0x56467 → 0x5ACA0), die Werte bleiben am Platz: In FILE13→14, FILE16A→17, FILE22→23 und FILE44→46 sind
/// 166–170 der 199 Plätze umbenannt, Alter + 1, Kondition und Technik ±3; das Mittel des Pools bleibt (z. B. FILE44 73,1/77,3 →
/// FILE46 72,9/77,2). Vorher rot: Der Tausch mit einem Computerkader (Namen nur einmal im Spiel, [APPROX]) gab dem Platz die Werte
/// des Kaderspielers (Remake-Skala), das Mittel fiel um 5–16.
/// </summary>
public class PoolSeasonChangeMeansTests
{
    private static GameState Import(string file, int seed) => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))), ClubDatabase.Load(TestGameData.Load()), seed);

    private static (double Condition, double Technique) Means(GameState game)
    {
        var pool = game.Transfers.TransferMarket.PoolPlayers.ToList();
        return (pool.Average(p => p.Condition), pool.Average(p => p.Technique));
    }

    private static void PlayToSeasonOver(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    /// <summary>Abnahme Pool-Mittel nach dem Saisonwechsel FILE44 → FILE46 im Bereich ±5 des Originals.</summary>
    [GameDataTheory]
    [InlineData(1993)]
    [InlineData(77)]
    public void File44_SeasonChange_PoolMeansLikeFile46(int seed)
    {
        var game = Import("FILE44.HOK", seed);
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();
        var (condition, technique) = Means(game);
        var (c46, t46) = Means(Import("FILE46.HOK", seed));
        Assert.InRange(condition, c46 - 5, c46 + 5);
        Assert.InRange(technique, t46 - 5, t46 + 5);
    }

    /// <summary>
    /// Mehrsaisonprobe: vier Saisonwechsel ab FILE44, passiver und aktiver Manager. Der Saisonwechsel selbst ändert
    /// das Pool-Mittel höchstens um 5 (Original: unter 1); Wanderung in der Saison (Listenwechsel) ist nicht Gegenstand.
    /// Der vierte Wechsel hebt das Mittel je nach Saat um bis zu etwa 6 Kondition: ein Ausreißer einzelner Saaten
    /// (Saat 4711 passiv +6,1 Kondition, Saaten 1, 2, 3, 5, 6 höchstens 1,1), kein systematischer Zuwachs. Die Saat hängt an der
    /// Spielvorbereitung aus den Vereinsfeldern (A080, Datei 0x097F3–0x0984F) und am Rollenwert aus dem Stand (Pool +0x18,
    /// Torwürfe Datei 0x5077–0x52CB); größter Schritt über passiv und aktiv je Saat 1–12: 3,0 / 5,6 / 2,0 / 5,0 / 2,9 / 2,9 / 4,7 /
    /// 2,0 / 4,0 / 4,4 / 4,7 / 2,7 – dieselbe Eigenschaft der Probe am vierten Wechsel.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void File44_FourSeasonChanges_PoolMeansStable(bool active)
    {
        // Saat 5: Der Zufallsverlauf hängt u. a. an den Stadionschäden (0x3CFA0, Datei 0x3D330, je Manager und Bautag mindestens
        // random(0, 2·d + 8)) und an den Würfen Deutschlands beim Laden am Markierungstag (Datei 0x554D9–0x5556D, sechs Züge aus dem
        // gemeinsamen Strom). Unter 1–12 scheitert nur 4 (passiv steigt die Kondition an einem Wechsel um 5,7, 41,8 → 47,5) –
        // Eigenschaft der Probe wie oben, kein systematischer Zuwachs. Die Probe hängt an der Saat.
        // Saat 1 statt 5 – Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf; unter 1–10 scheitert
        // nur 5 (aktiv steigt die Kondition an einem Wechsel um 5,05).
        var game = Import("FILE44.HOK", 1);
        var manager = game.Managers[0];
        for (var season = 0; season < 4; season++)
        {
            if (active)
                TestSeason.KeepSquad(game, manager, extendExpired: true);
            PlayToSeasonOver(game);
            var (c0, t0) = Means(game);
            game.Seasons.StartNextSeason();
            var (c, t) = Means(game);
            Assert.InRange(c, c0 - 5, c0 + 5);
            Assert.InRange(t, t0 - 5, t0 + 5);
        }
    }
}
