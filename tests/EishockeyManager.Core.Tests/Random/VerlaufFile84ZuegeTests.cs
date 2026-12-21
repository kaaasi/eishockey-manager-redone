using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Verlauf über den Saisonwechsel gegen den Mitschnitt des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>, FILE84 16.04. → 10.09.1994, zwei Manager)
/// mit dem Vergleichsschalter „Börsentag je Manager“ (<see cref="GameState.StockDayPerManager"/>).
/// </summary>
public sealed class VerlaufFile84ZuegeTests
{
    /// <summary>
    /// [ORIGINAL] Laden am Markierungstag: Mit Börsentag je Manager steht rand nach dem Laden auf dem Zustand des Originals vor Nr 750
    /// (0x8B8C5DB3). Danach gleich bis über die WM-Schleife hinaus: Schritt (c) der WM-Schleife liest für den Verletzungswurf
    /// 0x0748C das Ereignisbyte des Tages mit den WM-Spielen (Nr 1262: random(0, 298), ohne +0x32; vorher Abweichung an rand-Zug 293).
    /// Rand-Zug 1.560 (Nr 3128/3129, random(0, 2) an 0x376F7/0x37708 in der WM-Endrunde) ist ein eigener Befund.
    /// </summary>
    [GameDataFact]
    public void Tag1_MitSchalter_RandFolgeBisInDieWmEndrunde()
    {
        var original = BoersentagJeManagerTests.OriginalDraws("verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz", first: 750);
        using var stockDay = GameState.StockDayPerManager();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed);
        Assert.Equal(new OriginalRandomState(0x8B8C5DB3, 3_204_375), game.OriginalRandom.Capture());

        using var log = Draws.Record();
        for (var steps = 0; log.Entries.Count(e => e.Source == DrawSource.Rand) < 1600
                            && game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 40, $"nach {steps} „Tag weiter“ erst {log.Entries.Count} Züge");
            game.Continue();
        }
        var remake = log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();

        var deviation = BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.Rand);
        Assert.True(deviation >= 1559, $"rand weicht an Zug {deviation + 1} ab");
    }
}
