using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Verlauf ab FILE94 (13.09.1993 → 13.09.1994, zwei Manager, Modus 4, 61 Tage) gegen die Stände des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file94-saison/</c>), jeder Tag aus dem Stand des Originals vom Vortag.
/// <c>zustand.txt</c> nennt den Zustand beider Ströme nach dem Tag. Er ist nur gleich, wenn der Tag gleich viele Züge macht.
/// </summary>
public sealed class VerlaufFile94Tests
{
    /// <summary>Blöcke, die nach dem Tag gleich sind (ohne Nachrichtenspeicher D294: Speicherreste hinter dem Text).</summary>
    private static readonly string[] Blocks =
    [
        "965B", "far:9657", "far:8253", "5DC3", "C313", "A0CB", "8257", "D0F4", "01FD", "A891", "A895", "AB7B", "D014", "D075", "D0E4", "038B",
        "5CFB", "5C4B", "5CF3", "CED8", "CDB8", "CD88", "CD58", "CD28", "CCF8", "CCB2", "CCA4", "CCA3", "CFF8", "CFFC", "A88D", "5D7B", "07A9",
    ];

    /// <summary>
    /// [ORIGINAL] Zustand beider Ströme und Blöcke nach dem Tag. Ursachen der früheren Abweichungen: Preis und Gehalt neuer Markt-Plätze
    /// (TAG05, TAG07; <see cref="PlayerValue.NewSlotInputs"/>), Gegentore im Wert des Torhüters (TAG29, TAG39, TAG44, TAG54;
    /// <see cref="OriginalPlayerValueRule"/>), Plätze und Füllpaare der Gruppenwettbewerbe (TAG21, TAG24), Play-offs und Aufstiegsrunden in einer
    /// Minutenschleife (TAG55, TAG57; <see cref="Playoffs.PlayDate"/>), Anzeigereihe des Penaltyschießens (TAG56), Marken und Siege der
    /// Play-offs (TAG57, TAG58), Würfe Deutschlands nach den Menüs des Markierungstags (TAG59; <see cref="NationalModule.OnNationalMarkerDay"/>).
    /// </summary>
    /// <param name="day">Tag des Verlaufs.</param>
    /// <param name="except">Blöcke mit begründetem Rest (Bericht dosbox-verlauf.md).</param>
    [GameDataTheory]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(18, "AB7B")] // 0:0 einer entschiedenen Pokalpaarung
    [InlineData(21)]
    [InlineData(24)]
    [InlineData(26)]
    [InlineData(29)]
    [InlineData(39)]
    [InlineData(44)]
    [InlineData(48, "far:8253", "5DC3")] // Tore der überschriebenen Paarung schreibt der Vergleichsschalter gut, das Original nicht
    [InlineData(54)]
    [InlineData(55)]
    [InlineData(56)]
    [InlineData(57)]
    [InlineData(58)]
    [InlineData(59)]
    [InlineData(60, "965B")] // Gegner der Zuschauerstatistik nach dem Satztausch
    [InlineData(61)]
    public void Tag_ZustandUndFelderWieImOriginal(int day, params string[] except)
    {
        var game = PlayDay(day);

        var state = game.OriginalRandom.Capture();
        Assert.Equal(StateAfter(day), ($"0x{state.Rand:X8}", state.LRandom));
        var exported = Export(game);
        var expected = Read(Save(day));
        foreach (var block in Blocks.Except(except))
            Assert.True(expected.Block(block).AsSpan().SequenceEqual(exported.Block(block)), $"Tag {day}: Block {block} weicht ab");
    }

    /// <summary>
    /// [ORIGINAL] Kaderplatz +0x16 und DGROUP 0x38B behalten am Saisonwechsel die Satznummer, auch wenn der Satz an einen Nachrücker der Oberliga
    /// geht (Satz 41). Vorher zählte der Austausch schon in der Satzfolge vor dem Wechsel, der Export schrieb 39.
    /// </summary>
    [GameDataFact]
    public void Saisonwechsel_BehaeltSatznummern()
    {
        var (before, original, exported) = (Read(Save(59)), Read(Save(60)), Export(PlayDay(60)));
        const int Offer = 0x618 + 0x16;
        Assert.Equal((41, 41, 41), (before.Block("5DC3")[Offer], original.Block("5DC3")[Offer], exported.Block("5DC3")[Offer]));
        Assert.Equal((11, 11, 11), (before.Block("038B")[0], original.Block("038B")[0], exported.Block("038B")[0]));
    }

    /// <summary>
    /// [ORIGINAL] Der Tag mit Markierung 255 hält im Menü, bevor Datei 0x554D9 die Werte Deutschlands würfelt: TAG59 trägt noch die alten. Erst wenn
    /// beide Manager bestätigt haben, folgen die Würfe (Kondition 84–94, Technik 79–89).
    /// </summary>
    [GameDataFact]
    public void Markierungstag_WuerfeDeutschlandsNachDenMenues()
    {
        var ratings = Import(Save(58)).National.NationalRatings(NationalTeams.Germany);
        var game = PlayDay(59);
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.CurrentDay);
        Assert.Equal(ratings, game.National.NationalRatings(NationalTeams.Germany));

        game.Continue(); // Zug an Manager 1
        Assert.Equal(ratings, game.National.NationalRatings(NationalTeams.Germany));
        game.Continue();
        Assert.NotEqual(ratings, game.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager: Play-offs und Aufstiegsrunden enden in jeder Saison vollständig (gemeinsamer Termin,
    /// <see cref="Playoffs.PlayDate"/>), und DGROUP 0x38B behält am Wechsel die Satznummer.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_AufstiegsrundenVollstaendig_SatznummerBleibt(bool active)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 2);
        byte? runnerUp = null;
        var changes = 0;
        RngTwinProbeTests.Run(game, active, beforeChange: g =>
        {
            Assert.NotNull(g.Seasons.Playoffs!.Champion);
            Assert.Equal(2, g.Seasons.RelegationGroups.Count);
            Assert.All(g.Seasons.RelegationGroups, group =>
            {
                Assert.Equal(12, group.Results.Count);
                Assert.Equal(Enumerable.Range(1, 6).SelectMany(r => new[] { r, r }), group.Results.Select(r => r.MatchDay));
            });
            runnerUp = Export(g).Block("038B")[0];
        }, afterStep: g =>
        {
            if (runnerUp is not { } slot || g.Seasons.Phase != SeasonPhase.Running)
                return;
            Assert.Equal(slot, Export(g).Block("038B")[0]);
            runnerUp = null;
            changes++;
        });
        Assert.Equal(4, changes);
    }

    private static string Save(int day) => day == 0 ? "FILE94.HOK" : $"verlauf/file94-saison/TAG{day:D2}.HOK";

    private static OriginalSaveGame Read(string save) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(save)));

    private static OriginalSaveGame Export(GameState game) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    private static GameState Import(string save) => GameState.ImportOriginal(Read(save),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true);

    /// <summary>Zustand nach dem Tag aus <c>zustand.txt</c> (Tag, Datum, geladen rand, lrandom, nach dem Tag rand, lrandom).</summary>
    private static (string Rand, int LRandom) StateAfter(int day)
    {
        var line = File.ReadLines(OriginalImportTests.OriginalSave("verlauf/file94-saison/zustand.txt")).Single(l => l.StartsWith($"{day:D2}\t", StringComparison.Ordinal));
        var fields = line.Split('\t');
        return (fields[^2], int.Parse(fields[^1], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static GameState PlayDay(int day)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using var remnant = FinanceModule.ChampionshipRemnant(1);
        using var pairs = PenaltyBoxRecord.OriginalPairOverwrite();
        using var eternalTable = StatisticsModule.OriginalEternalTable();
        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = Import(Save(day - 1));
        game.Options.ManagerDayMinuteLoop = true;
        var date = game.DateText;
        for (var steps = 0; game.DateText == date || game.Seasons.Phase == SeasonPhase.ClubSeasonOver && day == 60; steps++)
        {
            Assert.True(steps < 40, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            game.Continue();
        }
        if (game.Seasons.Phase == SeasonPhase.SeasonOver)
        {
            game.Seasons.StartNextSeasonWithRenewals();
            game.Seasons.ReturnToFirstActiveManager();
        }
        return game;
    }
}
