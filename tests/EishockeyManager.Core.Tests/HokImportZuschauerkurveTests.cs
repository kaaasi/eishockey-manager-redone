using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zuschauerverlauf im Managersatz (965B+0xFE, 22 Plätze, DGROUP 0x9759 + n): [ORIGINAL] Der Saisonwechsel 0x55A86–0x55ADB setzt nur
/// den Zähler +0xED zurück; die Werte der Vorsaison bleiben stehen, bis ein neues Heimspiel den Platz überschreibt.
/// </summary>
public sealed class HokImportZuschauerkurveTests
{
    private const int Seed = 4711;

    /// <summary>
    /// FILE46 (zweite Saison vor dem ersten Spieltag, 0 Heimspiele): Verlauf 7, 6, 5, 7, … der Vorsaison. Vorher schrieb der Export
    /// dort 0 (Regel „Zuschauerkurve der Vorsaison“); die laufende Saison zeigt weiter keinen Wert.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE46.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE17.HOK")]
    public void Export_KeepsPreviousSeasonCurve(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var m = 0; m < game.Managers.Count; m++)
        {
            var at = m * OriginalSaveGame.ManagerRecordLength + 0xFE;
            Assert.Equal(original.Block("965B").AsSpan(at, 22).ToArray(), exported.Block("965B").AsSpan(at, 22).ToArray());
            var stats = game.Finance(game.Managers[m]).HomeStatistics;
            Assert.Equal(stats.Games, stats.Curve.Count);
        }
    }

    /// <summary>Saisonwechsel behält die Plätze; das nächste Heimspiel überschreibt Platz 0, Curve zeigt nur die neue Saison.</summary>
    [Fact]
    public void NewSeason_KeepsSlotsUntilOverwritten()
    {
        var stats = new StadiumStatistics();
        foreach (var spectators in new[] { 7000, 6000, 5000 })
            stats.Add(spectators, 1);
        stats.NewSeason();
        Assert.Empty(stats.Curve);
        Assert.Equal([7, 6, 5], stats.Slots);
        stats.Add(9000, 2);
        Assert.Equal([9], stats.Curve);
        Assert.Equal([9, 6, 5], stats.Slots);
    }
}
