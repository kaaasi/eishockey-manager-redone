using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// HOK-Export eines im Menü des Markierungstags gesicherten Stands (FILE44, FILE84A: Zähler
/// 217, Tagesindex 216) nach dem Import. Probe:
/// Import → Export → Import scheiterte vorher mit „Tagesindex 217 (DGROUP 0xA969) vor Zähler 218 außerhalb des 13. April“.
/// </summary>
public sealed class HokRundreiseMarkierungstagTests(ITestOutputHelper output)
{
    private const int Seed = 1993;

    private static OriginalSaveGame Save(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);

    private static OriginalSaveGame Export(GameState game) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    /// <summary>
    /// [ORIGINAL] Regressionstest (vorher rot: Datum 14.04., Zähler 218, Index 217): Nach dem Laden eines Stands vom Markierungstag
    /// sichert das Original Datum 15.04.1994, Zähler 218 und Index 216 – FILE84B ist FILE84A, im Original geladen, um „Neuer“ ergänzt
    /// und gesichert (<c>docs/vorlagen/dosbox-aufnahme.md</c>, Sitzung 5 A667; README des Referenz-Repos). Der Export schreibt
    /// Datum, Saisonjahr, Zähler und Index byte-gleich wie FILE84B.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE84A.HOK")]
    public void Export_AfterMarkerDayLoad_WritesDateCounterIndexLikeFile84B(string file)
    {
        var exported = Export(Import(Save(file)));
        var reference = Save("FILE84B.HOK");
        Assert.True(exported.ChecksumsValid);
        foreach (var block in new[] { "5A20", "5A1C", "5A18", "03B7", "A969", "03BD", "03BB", "A8A0" })
            Assert.True(reference.Block(block).AsSpan().SequenceEqual(exported.Block(block)),
                $"{file}: Block {block} Export {Convert.ToHexString(exported.Block(block))}, FILE84B {Convert.ToHexString(reference.Block(block))}");
        Assert.Equal(reference.HeaderYear, exported.HeaderYear);
        Assert.False(OriginalImport.SavedOnMarkerDay(exported));
    }

    /// <summary>
    /// Abnahme: Import → Export → Import gelingt für FILE18 und FILE92 (Stände ohne Markierungstag); Datum, Zählerstand und
    /// Konto bleiben, und ab dem zweiten Import ist die Rundreise bis auf den Etat, den jedes Laden im Modus „nur Weltkugel“ dem
    /// Nationalkonto gutschreibt (Datei 0x43B09 → 0x554A6), ein Fixpunkt (Export und Spielstand des Remakes byte-gleich). Der
    /// erste Import gleicht dem zweiten nicht byte-weise: Der Import holt bekannte Felder nicht zurück (Feldkarte,
    /// OriginalExportRoundTripTests.KnownLoss). FILE44/FILE84A: <see cref="Reimport_AfterMarkerDayLoad_CountsOnEachLoad_LikeFile84B"/>.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE18.HOK")]
    [InlineData("FILE92.HOK")]
    public void Reimport_KeepsDateAndMoney_SecondRoundTripIsFixpoint(string file)
    {
        var first = Import(Save(file));
        var exported = Export(first);
        Assert.True(exported.ChecksumsValid);
        var again = Import(exported);
        output.WriteLine($"{file}: {first.DateText} → {again.DateText}");
        Assert.Equal(first.DateText, again.DateText);
        Assert.Equal(first.Counter(first.CurrentDay), again.Counter(again.CurrentDay));
        Assert.Equal(first.FinanceDay, again.FinanceDay);
        Assert.Equal(first.Managers.Select(m => (m.Name, m.ClubIndex, m.Money)), again.Managers.Select(m => (m.Name, m.ClubIndex, m.Money)));

        var second = Export(again);
        var third = Import(second);
        Assert.True(third.WorldOnly);
        Assert.Equal(again.NationalAccount + NationalCoach.FirstBudget, third.NationalAccount);
        // Etat des dritten Ladens zurücknehmen; der Übertrag des Imports ist danach das Konto des zweiten.
        third.NationalAccount = again.NationalAccount;
        third.NationalBookings.Clear();
        third.NationalBookings.AddRange(again.NationalBookings);
        var thirdExport = Export(third);
        foreach (var (block, _, data) in second.Blocks)
            Assert.True(data.AsSpan().SequenceEqual(thirdExport.Block(block.Name)), $"{file}: Block {block.Name} nach dem dritten Import anders");
        Assert.Equal(SaveGame.Save(again), SaveGame.Save(third));
    }

    /// <summary>
    /// Abnahme: Import → Export → Import gelingt für FILE44 und FILE84A (vorher rot:
    /// „Tagesindex 217 … vor Zähler 218“). Wie im Original zählt jedes Laden eines solchen Stands einen Tag weiter: Der Re-Import
    /// des Exports (15.04., 218/216 wie FILE84B) steht wie der Import von FILE84B auf „Montag, 16. April“ (Zähler 219, Versatz 2),
    /// der nächste auf „Dienstag, 17. April“ (Versatz 3, [APPROX] ohne Originalstand); Tag des Remakes und Kader bleiben.
    /// Ein Fixpunkt besteht hier wie im Original nicht.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE84A.HOK")]
    public void Reimport_AfterMarkerDayLoad_CountsOnEachLoad_LikeFile84B(string file)
    {
        var first = Import(Save(file));
        var exported = Export(first);
        Assert.True(exported.ChecksumsValid);
        var again = Import(exported);
        var file84B = Import(Save("FILE84B.HOK"));
        output.WriteLine($"{file}: {first.DateText} → {again.DateText} → FILE84B {file84B.DateText}");
        Assert.Equal((216, 2, 219, 218), (again.CurrentDay, again.LoadCounterOffset, again.Counter(again.CurrentDay), again.FinanceDay));
        Assert.Equal(file84B.DateText, again.DateText);
        Assert.Equal("Montag, 16. April  1994", again.DateText);
        Assert.Equal(first.Managers.Select(m => (m.Name, m.ClubIndex)), again.Managers.Select(m => (m.Name, m.ClubIndex)));

        var second = Export(again);
        Assert.Equal(219, BitConverter.ToInt32(second.Block("03B7")));
        Assert.Equal(216, BitConverter.ToInt16(second.Block("A969")));
        var third = Import(second);
        Assert.Equal((216, 3, 220, 219), (third.CurrentDay, third.LoadCounterOffset, third.Counter(third.CurrentDay), third.FinanceDay));
        Assert.Equal("Dienstag, 17. April  1994", third.DateText);
    }

    /// <summary>
    /// [ORIGINAL] Regressionstest (vorher rot: Versatz 0, Tag 217, „Sonntag, 15. April“): FILE84 und
    /// FILE84B sind nach dem Laden eines Markierungstag-Stands gesichert (Datum 15.04.1994, Zähler 218, Tagesindex 216 = Zähler − 2).
    /// Index 216 trägt weiter die Markierung 255, das Original zählt beim Laden erneut weiter (Datei 0x54D41 → 0x55073 → 0x55204,
    /// GameState.LoadQuirk.cs): Zähler 219, „Montag, 16. April“; der Tag des Remakes bleibt der Index 216, Versatz 2.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE84.HOK")]
    [InlineData("FILE84B.HOK")]
    public void Import_SavedAfterMarkerDayLoad_CountsOnceMore_SixteenthOfApril(string file)
    {
        var save = Save(file);
        Assert.Equal(218, BitConverter.ToInt32(save.Block("03B7")));
        Assert.Equal(216, BitConverter.ToInt16(save.Block("A969")));
        var game = Import(save);
        Assert.Equal(2, game.LoadCounterOffset);
        Assert.Equal(216, game.CurrentDay);
        Assert.Equal(218, game.FinanceDay);
        Assert.Equal(219, game.Counter(game.CurrentDay));
        Assert.Equal("Montag, 16. April  1994", game.DateText);
    }

    /// <summary>
    /// [ORIGINAL] Beleg <c>original/spielstaende/bilder/file85_02.png</c>: FILE84 geladen und bis zum Saisonwechsel gespielt →
    /// „Saisonende“ am „Montag, 1. Mai 1994“ (vorher rot: Finanztag 231, 29. April). FILE44 (Versatz 1) bleibt beim 30. April
    /// (<c>file46_2</c>). Geprüft wird die ganze Datumszeile (vorher rot: „Dienstag, 1. Mai 1994“) des Fensters
    /// (<c>game.DateText</c>); der Wochentag kommt aus dem Zähler 233 des Saisonendes (Datei 0x26F55), wie <c>export44_2</c> und
    /// <c>export84_2</c> (Pflichtprobe EXPORT44/EXPORT84, Referenz-Repo).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK", 1, "Montag, 30. April  1994")]
    [InlineData("FILE84.HOK", 2, "Montag, 1. Mai  1994")]
    [InlineData("EXPORT44.HOK", 2, "Montag, 1. Mai  1994")]
    [InlineData("EXPORT84.HOK", 2, "Montag, 1. Mai  1994")]
    public void SeasonEnd_AfterImport_File84FirstOfMay_File44ThirtiethOfApril(string file, int offset, string dateText)
    {
        var game = Import(Save(file));
        Assert.Equal(offset, game.LoadCounterOffset);
        PlayToSeasonEnd(game);
        Assert.Equal(SeasonCalendar.SeasonEnd + offset, game.FinanceDay);
        output.WriteLine($"{file}: {game.DateText}");
        Assert.Equal(dateText, game.DateText);
    }

    /// <summary>
    /// [ORIGINAL] Regressionstest (vorher rot: Teamwertsumme 232, Grundeinnahme 9.666 DM): Nach dem
    /// zweiten Tageswechsel des Ladens stellt das Original je Manager neu auf (0x426BC, nur mit „automatisch aufstellen“) und schreibt
    /// die Vereinsfelder 0x18–0x1B aus der Aufstellung (0x952C(m, 0), Datei 0x552E3–0x55329). FILE84A (gepatcht <c>tausch=2:3</c>)
    /// trägt auf Satz 3 noch die Felder des getauschten Vereins (31 33 4F 35); FILE84B (FILE84A im Original geladen und gesichert)
    /// hat dort die Werte von KÖLNER EC (3B 33 42 33, Summe 227). Daran hängt die Grundeinnahme des April-Abschlusses (0x3E657).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE84A.HOK")]
    [InlineData("EXPORT84.HOK")]
    [InlineData("FILE84.HOK")]
    [InlineData("FILE84B.HOK")]
    public void Import_MarkerDayLoad_RewritesLineupTeamValues_BaseIncomeLikeFile84B(string file)
    {
        var game = Import(Save(file));
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        output.WriteLine($"{file}: {club.Name} Teamwertsumme {FinanceRules.TeamValueSum(game, club)}, Grundeinnahme {game.MonthlyBaseIncome(manager)}");
        Assert.Equal(227, FinanceRules.TeamValueSum(game, club));
        Assert.Equal(9_458, game.MonthlyBaseIncome(manager));
    }

    /// <summary>
    /// [ORIGINAL] Pflichtprobe EXPORT84 (<c>export84_2</c>: Saisonende „−1.554.918 DM“, 12. Platz, keine Prämie; vorher rot:
    /// −1.554.709): Konto am Saisonende wie nach dem Laden von FILE84 (<c>file85_02</c>). Mit Beträgen in Drittel-DM genau
    /// (in ganzen DM lag das Remake 1 DM daneben: −1.554.917).
    /// </summary>
    [GameDataTheory]
    [InlineData("EXPORT84.HOK")]
    [InlineData("FILE84.HOK")]
    public void SeasonEnd_AfterImport_Export84_MoneyLikeFile84(string file)
    {
        var game = Import(Save(file));
        PlayToSeasonEnd(game);
        var result = game.History[^1].Managers[0];
        output.WriteLine($"{file}: {game.Managers[0].Money - result.Premium} DM, Platz {result.Rank}");
        Assert.Equal((12, 0L), (result.Rank, result.Premium));
        Assert.Equal(-1_554_918, game.Managers[0].Money - result.Premium);
    }

    /// <summary>
    /// Das Laden rechnet genau einen Tagesabschluss – den des neuen Zählers (Datei 0x55204, 0x3ED01). Die
    /// Abschlüsse bis zum gesicherten Zähler stecken im HOK (FILE84: 218 = 15. April). Probe am Zinskonto (DGROUP 0x2A0, Drittel): nach
    /// dem Import genau ein Tageszins mehr als im HOK. Vorher unentdeckt: ohne den Sprung des Finanztags ohne Abschluss
    /// (<c>GameState.ReopenMarkerDayAfterLoad</c>) liefen beim Laden von FILE84 zwei Abschlüsse (15. und 16. April). FILE44 und
    /// EXPORT44 tragen keinen Zins (Konto im Plus, kein Bankgeschäft) und taugen nicht als Probe.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE84.HOK")]
    [InlineData("EXPORT84.HOK")]
    public void Import_MarkerDayLoad_RunsExactlyOneDayClose(string file)
    {
        var save = Save(file);
        var game = Import(save);
        Assert.Equal(4, SeasonCalendar.LayoutDate(game.FinanceDay).Month);
        var days = 30 + 1; // [ORIGINAL] Tageszins durch Monatslänge + 1 (FinanceMonthly.AccrueDailyInterest), April
        var changed = false;
        for (var i = 0; i < game.Managers.Count; i++)
        {
            var manager = game.Managers[i];
            var finance = game.Finance(manager);
            var receivables = game.ManagerLoans.Where(l => l.Lender == i).Sum(l => l.Amount) * 2 / 100;
            var debts = game.ManagerLoans.Where(l => l.Borrower == i).Sum(l => l.Amount) * 25 / 1000;
            var bank = finance.Bank.Savings * 1 / 100 - finance.Bank.Credit * 4 / 100;
            var overdraft = manager.Money < 0 ? manager.Money / 10 : 0;
            var oneDay = (receivables - debts) * FinanceRules.ThirdsPerMark / days + (bank + overdraft) * FinanceRules.ThirdsPerMark / days;
            var saved = BitConverter.ToInt32(save.Block("02A0"), 4 * i);
            output.WriteLine($"{file} Manager {i}: HOK {saved}, Import {finance.InterestAccrualThirds}, ein Tag {oneDay}");
            Assert.Equal(saved + oneDay, finance.InterestAccrualThirds);
            changed |= oneDay != 0;
        }
        Assert.True(changed, $"{file}: kein Zins – Probe ohne Aussage");
    }

    private static void PlayToSeasonEnd(GameState game)
    {
        for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 500, "Saisonende nicht erreicht");
            if (game.NationalTurn && game.NationalCoach!.Squad.Count == 0)
                game.AutoNominate();
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
    }

    /// <summary>
    /// Mehrsaisonprobe: Versatz 2 von FILE84 übersteht Speichern und Laden des Remakes und endet beim Saisonwechsel
    /// (Datei 0x26F55); danach vier Saisonwechsel ohne Versatz, passiv und aktiv (je Saison ein Stadionauftrag).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void File84_Offset2_SurvivesSave_EndsAtSeasonChange_FourSeasons(bool active)
    {
        var imported = Import(Save("FILE84.HOK"));
        var game = SaveGame.Load(SaveGame.Save(imported)).Game!;
        Assert.Equal(2, game.LoadCounterOffset);
        Assert.Equal(imported.DateText, game.DateText);
        Assert.Equal(imported.FinanceDay, game.FinanceDay);

        var me = game.Managers[0];
        for (var season = 0; season < 4; season++)
        {
            if (active)
            {
                me.Money = Math.Max(me.Money, 100_000_000);
                var level = game.Finance(me).Stadium.Level(StadiumFeature.Gastronomie);
                if (game.QuoteConstruction(me, StadiumProject.Feature, StadiumFeature.Gastronomie, level + 1) is { } quote)
                    Assert.True(game.AnswerConstruction(me, quote with { Weeks = 30 }, accept: true));
            }
            TestSeason.PlayRegularSeason(game);
            for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                if (game.NationalTurn && game.NationalCoach!.Squad.Count == 0)
                    game.AutoNominate();
                game.Continue();
            }
            Assert.Equal(SeasonCalendar.SeasonEnd + (season == 0 ? 2 : 0), game.FinanceDay);
            game.StartNextSeason();
            Assert.Equal(0, game.LoadCounterOffset);
        }
        Assert.Equal(1997, game.Season);
    }
}
