using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur hok-rundreise (Runde 29, #1128): HOK-Export eines im Menü des Markierungstags gesicherten Stands (FILE44, FILE84A: Zähler
/// 217, Tagesindex 216) nach dem Import. Probe aus #1125 (Review <c>docs/reviews/2026-12-01-abschluss-laden-speichern.md</c> P2-1):
/// Import → Export → Import scheiterte mit „Tagesindex 217 (DGROUP 0xA969) vor Zähler 218 außerhalb des 13. April“.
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
    /// Abnahme #1128: Import → Export → Import gelingt für FILE44, FILE84A, FILE18 und FILE92 (vorher rot für FILE44/FILE84A);
    /// Datum, Zählerstand und Konto bleiben, und ab dem zweiten Import ist die Rundreise ein Fixpunkt (Export und Spielstand des
    /// Remakes byte-gleich). Der erste Import gleicht dem zweiten nicht byte-weise: Der Import holt bekannte Felder nicht zurück
    /// (Feldkarte, OriginalExportRoundTripTests.KnownLoss), und der Export vom Markierungstag lädt ohne Ladeversatz (Tag 217 statt
    /// Tag 216 mit Versatz 1; zum Original siehe PR der Spur, Restlücke).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE84A.HOK")]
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
        var thirdExport = Export(third);
        foreach (var (block, _, data) in second.Blocks)
            Assert.True(data.AsSpan().SequenceEqual(thirdExport.Block(block.Name)), $"{file}: Block {block.Name} nach dem dritten Import anders");
        Assert.Equal(SaveGame.Save(again), SaveGame.Save(third));
    }
}
