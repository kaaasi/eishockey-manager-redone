using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Reste der Angebotstabelle DGROUP 0xC313 auf Plätzen ohne Angebot (<c>Sponsoring.OfferResidue.cs</c>).</summary>
public sealed class HokAngebotsresteTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export auf Plätzen ohne Angebot nur das Logo +7: TAG02 Eis Partner 1 (01 0C 00 01 42 00 eines
    /// verschwundenen Angebots), TAG07 Fernsehen 0–2 (Betrag 0, Bytes von Tag 2) und FILE09/FILE29 Fernsehen 5–9 (Angebote ohne Sender).
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file52/TAG02.HOK")]
    [InlineData("verlauf/file52/TAG07.HOK")]
    [InlineData("FILE09.HOK")]
    [InlineData("FILE29.HOK")]
    public void Export_KeepsOfferTable(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        Assert.Equal(Convert.ToHexString(original.Block("C313")), Convert.ToHexString(OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("C313")));
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(Convert.ToHexString(original.Block("C313")), Convert.ToHexString(OriginalSaveGame.Read(OriginalExport.Export(loaded, raw)).Block("C313")));
    }

    /// <summary>
    /// [ORIGINAL] Annahme leert nur den Betrag (Datei 0x2BCC4): nach dem Annehmen stehen Banden, Laufzeit, Option, Logo und Bewertung
    /// des Angebots weiter auf dem Platz. Vorher schrieb der Export dort nur das Logo.
    /// </summary>
    [GameDataFact]
    public void AcceptedOffer_LeavesBytesWithoutAmount()
    {
        var raw = OriginalExportTests.RawDatabase();
        var game = OriginalExportTests.NewGameForExport(ClubDatabase.Parse(raw));
        var manager = game.Managers[0];
        var sponsoring = game.Finance(manager).Sponsoring;
        var (partner, offer) = sponsoring.Offers[AdSlotKind.Trikot].First();
        Assert.NotNull(game.Finances.AcceptOffer(manager, new AdSlot(AdSlotKind.Trikot, 0), partner));
        Assert.Null(sponsoring.OfferFrom(AdSlotKind.Trikot, partner));
        var offers = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("C313");
        var at = 0x64 * 1 + 10 * partner;
        Assert.Equal(new byte[] { 0, 0, 0, 0, (byte)offer.Boards, (byte)offer.Months, (byte)offer.OptionMonths, (byte)partner,
            (byte)offer.Rating, 0 }, offers[at..(at + 10)]);
    }
}
