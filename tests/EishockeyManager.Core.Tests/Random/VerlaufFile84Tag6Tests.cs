using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Pokaltermin im Verlauf FILE84 Tag 6 (22.09. → 24.09.1994, DEB-Pokal mit zwei Managervereinen) gegen den Mitschnitt des Originals
/// (Referenz-Repo <c>original/spielstaende/verlauf/file84/mitschnitt/tag06/zuege-original.tsv.gz</c>).
/// </summary>
public sealed class VerlaufFile84Tag6Tests
{
    /// <summary>
    /// [ORIGINAL] Datei 0x36FEA–0x37028: Spielt ein Managerverein, laufen alle 16 Paarungen Minute für Minute; das Remake tut das mit der
    /// Einstellung „Ganzer Tag“ (<see cref="GameOptions.ManagerDayMinuteLoop"/>, Vorgabe aus: Abweichung an lrandom-Zug 198). Mit ihr sind
    /// alle 1.775 rand- und 25.781 lrandom-Züge gleich, ebenso Spielerpool, Kaderplätze, Nachrichten und DEB-Pokal nach dem Tag. Vorher
    /// Abweichung an lrandom-Zug 1.787 (Minute 5: ein Feldspieler gegen fünf, <see cref="OriginalMatch.LineValues"/>).
    /// </summary>
    [GameDataFact]
    public void Tag6_GanzerTag_ZuegeUndFelderWieImOriginal()
    {
        var original = BoersentagJeManagerTests.OriginalDraws("verlauf/file84/mitschnitt/tag06/zuege-original.tsv.gz");

        var (_, perPairing) = PlayDay(managerDay: false);
        Assert.Equal(197, BoersentagJeManagerTests.FirstDeviation(original, perPairing, DrawSource.LRandom));

        var (game, remake) = PlayDay(managerDay: true);
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.LRandom));
        Assert.Equal(new OriginalRandomState(0x614EBFD8, 2_191_127), game.OriginalRandom.Capture());

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var expected = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG06.HOK")));
        foreach (var block in new[] { "far:8253", "5DC3", "D014", "D075" })
            Assert.Equal(Convert.ToHexString(expected.Block(block)), Convert.ToHexString(exported.Block(block)));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x0989D–0x098AD: Sturm in Überzahl Technik + (Technik &gt;&gt; (3 − Überzahl)); ab vier Feldspielern Überzahl ist die
    /// Schiebezahl −1 bzw. −2, <c>sar ax,cl</c> nimmt davon 5 Bit (31, 30) und liefert 0: kein Zuschlag. Vorher verdoppelte das Remake.
    /// </summary>
    [Theory]
    [InlineData(1, 40 + 10)]
    [InlineData(2, 40 + 20)]
    [InlineData(3, 40 + 40)]
    [InlineData(4, 40)]
    [InlineData(5, 40)]
    public void Sturm_Ueberzahl_ZuschlagDerTechnik(int advantage, int technique)
    {
        var team = new PartValues(50, 36, 50); // Reihe 0: + 4
        var values = OriginalMatch.LineValues(team, 0, attack: true, advantage, 0, 0, inMatch: false);
        Assert.Equal(technique, values.Technique);
    }

    private static (GameState Game, List<(DrawSource Source, int Low, int High, int Value)> Draws) PlayDay(bool managerDay)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG05.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            BoersentagJeManagerTests.Seed, originalValue: true);
        game.Options.ManagerDayMinuteLoop = managerDay;
        var date = game.DateText;
        using var log = Draws.Record();
        for (var steps = 0; game.DateText == date; steps++)
        {
            Assert.True(steps < 4, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            game.Continue();
        }
        return (game, log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList());
    }
}
