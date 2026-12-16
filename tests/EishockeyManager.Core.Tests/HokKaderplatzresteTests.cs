using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Reste im Kaderplatz: Art der letzten Verletzung +0x17 nach der Heilung (<c>Player.InjuryKind</c>), Verein eines erloschenen
/// Angebots +0x16 (<c>Player.OfferResidue.cs</c>).
/// </summary>
public sealed class HokKaderplatzresteTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Die Heilung 0x7C12 löscht Bit 0x02 und +0x0D, nicht +0x17: FILE23 Satz 0 Platz 17 Art 1 (Kahnbeinbruch) ohne
    /// Verletzung, FILE37A Platz 6 Art 0x12, FILE46 sieben geheilte Plätze. Vorher schrieb der Export dort 0.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE23.HOK", 17, 0x01)]
    [InlineData("FILE37A.HOK", 6, 0x12)]
    [InlineData("FILE46.HOK", 9, 0x11)]
    public void Export_KeepsKindAfterHealing(string file, int place, int kind)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var slot = OriginalImport.SquadSlot(original, 0, place);
        Assert.Equal(0, slot[0x09] & 0x02);
        Assert.Equal(kind, slot[0x17]);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(kind, OriginalImport.SquadSlot(exported, 0, place)[0x17]);
    }

    /// <summary>
    /// [ORIGINAL] Verfall, Anklicken und Saisonende löschen nur Bit 0x40, nicht +0x16: FILE44A Satz 0 Platz 10 0x1E, FILE46 0x14
    /// ohne Angebot. Vorher schrieb der Export dort 0.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE44A.HOK", 10, 0x1E)]
    [InlineData("FILE46.HOK", 10, 0x14)]
    public void Export_KeepsOfferClubAfterExpiry(string file, int place, int club)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var slot = OriginalImport.SquadSlot(original, 0, place);
        Assert.Equal(0, slot[0x09] & 0x40);
        Assert.Equal(club, slot[0x16]);
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed, resumeTurn: false);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(club, OriginalImport.SquadSlot(exported, 0, place)[0x16]);
    }

    /// <summary>Das Löschen des Angebots lässt den Verein stehen.</summary>
    [Fact]
    public void ClearingOffer_KeepsResidue()
    {
        var club = new Club { Index = 30, Name = "BIETER", Strength = 50 };
        var player = new Player { Name = "X", Role = PlayerRole.Forward, UnsolicitedOffer = club };
        player.UnsolicitedOffer = null;
        Assert.Same(club, player.OfferClubResidue);
    }
}
