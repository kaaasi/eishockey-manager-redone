using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Energie der Reihen im Vereinssatz (far:9657 + 0x1E–0x25, <c>Club.LineEnergy.cs</c>): Import, Export und Spielablauf.
/// </summary>
public sealed class HokEnergieTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] FILE03 (nach dem ersten Spieltag mit Managerpaarung): Satz 2 hält die Energie nach dem Spiel 46/48/89/30/69/39/87/0,
    /// die übrigen Sätze 0x1F–0x25 = 90 und 0x1E den dritten Formwurf der Wanderung. Vorher schrieb der Export 0x1E = 50 und
    /// 0x1F–0x25 = 90 für alle Sätze (FILE03 Satz 2: 50/90/90/…; FILE01 vor dem ersten Spieltag 0x1F–0x25 = 90 statt 0).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE01.HOK")]
    [InlineData("FILE03.HOK")]
    [InlineData("FILE41.HOK")]
    [InlineData("FILE05.HOK")]
    public void Export_KeepsLineEnergyOfEveryRecord(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var a = original.Block("far:9657");
        var b = exported.Block("far:9657");
        for (var slot = 0; slot < OriginalExport.ClubSlots; slot++)
        {
            var at = slot * OriginalSaveGame.ClubRecordLength + 0x1E;
            Assert.True(a.AsSpan(at, Club.LineEnergyFields).SequenceEqual(b.AsSpan(at, Club.LineEnergyFields)),
                $"{file} Satz {slot}: Original {Convert.ToHexString(a, at, 8)}, Export {Convert.ToHexString(b, at, 8)}");
        }
    }

    [GameDataFact]
    public void File03_ManagerPairKeepsDrainedEnergy()
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE03.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        Assert.Equal([46, 48, 89, 30, 69, 39, 87, 0], Enumerable.Range(0, Club.LineEnergyFields).Select(club.StoredLineEnergy));
    }

    /// <summary>
    /// [ORIGINAL] Spielstart: 0x1F–0x25 = 0, 0x1E = dritter Formwurf der Wanderung (45–55). Nach einem Spieltag (0x84D7(0) für alle
    /// Plätze, Datei 0x36C4F) stehen Vereine ohne Managerpaarung auf 90 (0x1E höchstens bis zur nächsten Wanderung).
    /// </summary>
    [Fact]
    public void NewGame_ZeroThenPreparedAfterMatchDay()
    {
        var game = TestGames.Create();
        foreach (var club in game.Clubs.Where(c => c.Index < NationalTeams.First))
        {
            Assert.InRange(club.StoredLineEnergy(0), 45, 55);
            for (var i = 1; i < Club.LineEnergyFields; i++)
                Assert.Equal(0, club.StoredLineEnergy(i));
        }
        TestSeason.PlayMatchDay(game);
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        foreach (var club in game.Clubs.Where(c => !managed.Contains(c.Index)))
        {
            Assert.True(club.StoredLineEnergy(0) == MatchEngine.PreparedEnergy || club.StoredLineEnergy(0) is >= 45 and <= 55,
                $"{club.Name}: 0x1E = {club.StoredLineEnergy(0)}");
            for (var i = 1; i < Club.LineEnergyFields; i++)
                Assert.True(club.StoredLineEnergy(i) == MatchEngine.PreparedEnergy || IsManagerOpponent(game, club),
                    $"{club.Name}: 0x{0x1E + i:X2} = {club.StoredLineEnergy(i)}");
        }
    }

    /// <summary>Gegner eines Managervereins am letzten Spieltag (Managerpaarung: Energie nach dem Spiel).</summary>
    private static bool IsManagerOpponent(GameState game, Club club) =>
        Enumerable.Range(0, Club.LineEnergyFields).Any(i => club.StoredLineEnergy(i) is > 0 and < MatchEngine.PreparedEnergy);

    /// <summary>Spielstand des Remakes führt die Energie (Schema 69).</summary>
    [Fact]
    public void SaveGame_KeepsLineEnergy()
    {
        var game = TestGames.Create();
        TestSeason.PlayMatchDay(game);
        game.Clubs[7].SetStoredLineEnergy(3, 17);
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(17, loaded.Clubs[7].StoredLineEnergy(3));
        Assert.Equal(game.Clubs.Select(c => Enumerable.Range(0, Club.LineEnergyFields).Select(c.StoredLineEnergy).ToArray()),
            loaded.Clubs.Select(c => Enumerable.Range(0, Club.LineEnergyFields).Select(c.StoredLineEnergy).ToArray()));
    }
}
