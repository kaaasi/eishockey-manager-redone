using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Zuletzt berechnete Einnahmen 965B+0x197 (<c>FinanceMonthly.cs</c>).</summary>
public sealed class HokEinnahmenTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export 0: FILE36 41600, FILE76 133741 (Grundeinnahmen + Werbung + Zinsertrag), FILE77 Manager 1
    /// 35840.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE36.HOK")]
    [InlineData("FILE76.HOK")]
    [InlineData("FILE77.HOK")]
    public void Export_KeepsLastIncome(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var m = 0; m < 6; m++)
            Assert.Equal(BitConverter.ToInt32(original.Block("965B"), m * OriginalSaveGame.ManagerRecordLength + 0x197),
                BitConverter.ToInt32(exported.Block("965B"), m * OriginalSaveGame.ManagerRecordLength + 0x197));
        Assert.NotEqual(0, BitConverter.ToInt32(original.Block("965B"), 0x197));
    }

    /// <summary>
    /// [ORIGINAL] Verlauf FILE52: TAG06 (27. September) 0, TAG07 (1. Oktober) 40125 – der Tagesabschluss des 30. September schreibt
    /// die Einnahmen des Monats (Datei 0x3F09E). Das Remake vom Stand TAG06 aus ebenso.
    /// </summary>
    [GameDataFact]
    public void MonthEnd_KeepsIncome_LikeTag07()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file52/TAG06.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, originalValue: true);
        var finance = game.Finance(game.Managers[0]);
        Assert.Equal(0, finance.LastIncomeThirds);
        for (var guard = 0; !game.DateText.Contains("Okt."); guard++)
        {
            Assert.True(guard < 20);
            game.Continue();
        }
        Assert.Equal(40125, finance.LastIncomeThirds);
    }

    /// <summary>
    /// [ORIGINAL] Der Monatsabschluss ruft 0x3E657 mit Argument 0 (Datei 0x3F09A): Der Zinsertrag auf das Sparbuch zählt nicht in die
    /// gemerkten Einnahmen (Abfrage Datei 0x3E7CF–0x3E7D3). Vorher standen die Zinsen darin.
    /// </summary>
    [Fact]
    public void MonthEnd_IncomeWithoutInterest()
    {
        var game = TestGames.Create();
        var manager = game.Managers[0];
        var finance = game.Finance(manager);
        finance.Bank.SavingsThirds = 3_000_000;
        Assert.True(game.Finances.MonthlyReceivableInterestThirds(manager) > 0);
        game.Finances.KeepLastIncome(manager);
        Assert.Equal(game.Finances.MonthlyBaseIncomeThirds(manager) + finance.Sponsoring.MonthlyIncomeThirds, finance.LastIncomeThirds);
    }
}
