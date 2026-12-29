using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Gegenproben zur die bei den Mutationen M6–M8 grün blieben.
/// </summary>
public class NationalMutationProbeTests
{
    /// <summary>
    /// M6: Der Kaderplatz des Satzes 5 trägt die Form des Pools (Pool +0x17, A066/0x42EFF), nicht die des Vereinsplatzes; ohne
    /// Poolform bleibt die Platzform. Mutation <c>slot.Form = Form</c> in <c>CupsNational.Slot.cs</c> muss rot werden.
    /// </summary>
    [Fact]
    public void CopyForNationalSlot_TakesPoolForm_ElseSlotForm()
    {
        var game = TestGames.Create(5);
        var player = game.Clubs.First(c => c.Players.Count > 0).Players[0];
        player.SetForm(61);
        player.SetPoolForm(47);
        var withPool = player.CopyForNationalSlot();
        Assert.Equal(47, withPool.Form);
        Assert.Null(withPool.PoolForm);

        player.SetPoolForm(null);
        Assert.Equal(61, player.CopyForNationalSlot().Form);
    }

    /// <summary>
    /// M7: Die Abrechnung des WM-Spiels begrenzt die Belastung aller Plätze des Satzes 5 auf 50 … 150 (Datei 0x549A2), und zwar vor den
    /// Minuten (0x544C0 läuft vor 0x37A62). Mutation: <c>ClampStrain</c> in <c>CountAtKickOff</c> entfernt → rot.
    /// </summary>
    [Fact]
    public void WorldCupKickOff_ClampsStrainOfAllSquadSlots()
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        Assert.True(coach.Squad.Count >= 2);
        coach.Squad[0].Player.SetStrain(400);
        coach.Squad[1].Player.SetStrain(3);

        MatchEngine.BeginMatch(game, game.Clubs[coach.Nation], game.Clubs[NationalTeams.First], MatchCompetition.WorldCup, false, game.OriginalRandom);

        Assert.Equal(150, coach.Squad[0].Player.Strain);
        Assert.Equal(50, coach.Squad[1].Player.Strain);
    }

    /// <summary>
    /// M8: Der Import übernimmt die Zähler der Über-/Unterzahl des Satzes 5 (965B + 5 · 0x1AF + 0x177, sechs Wörter): FILE19
    /// `1,0,0,1,3,5`, FILE20 `1,0,0,90,3,5` (Beleg). Mutation: Import der Zähler verworfen → rot.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE19.HOK", new[] { 1, 0, 0, 1, 3, 5 })]
    [InlineData("FILE20.HOK", new[] { 1, 0, 0, 90, 3, 5 })]
    public void Import_NationalCoachPowerPlayCounts_FromRecordFive(string file, int[] expected)
    {
        var game = GameState.ImportOriginal(
            Formats.OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            Formats.ClubDatabase.Load(TestGameData.Load()), 1993);

        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(expected, game.National.NationalCoach!.PowerPlayCounts);
    }
}
