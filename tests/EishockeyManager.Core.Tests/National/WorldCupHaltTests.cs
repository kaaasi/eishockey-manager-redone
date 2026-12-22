using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Ablauf der WM nach der DOSBox-Aufnahme `runde-12`
/// (<c>docs/archiv/analyse/re-runde-13.md</c>, Sitzung 1: A027, A028).
/// </summary>
public class WorldCupHaltTests
{
    /// <summary>
    /// A027: [ORIGINAL] Modus „nur Weltkugel“: Sprung zum ersten WM-Tag, Ernennung, Halt mit leerem Kader, noch kein WM-Spiel
    /// (Datei 0x54D19/0x54D1E; DOSBox FILE11).
    /// </summary>
    [Fact]
    public void A027_WorldOnly_HaltsAtFirstWorldCupDay_WithEmptySquad()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        Assert.Empty(game.Seasons.Continue());
        Assert.Equal(NationalModule.FirstWorldCupDay, game.Seasons.CurrentDay);
        Assert.NotNull(game.National.NationalCoach);
        Assert.Empty(game.National.NationalCoach!.Squad);
        Assert.Empty(game.National.NationalCoach.Lineup().Players);
    }

    /// <summary>
    /// A028: Regressionstest (vorher rot: Halt nur an Spieltagen Deutschlands). [ORIGINAL] Der Bundestrainer ist an jedem
    /// WM-Tag am Zug, auch nach dem Ausscheiden („Spielfrei“, Datei 0x5557F–0x555A3; DOSBox `file19_28`, `file20_02`,
    /// `file20_04`); danach folgt der Saisonwechsel ohne Halt.
    /// </summary>
    [Theory]
    [InlineData(7)]
    [InlineData(11)]
    public void A028_CoachHaltsOnEveryWorldCupDay(int seed)
    {
        var game = GameModeTests.Create(seed, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        var halts = new List<int>();
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 100);
            halts.Add(game.Seasons.CurrentDay);
            game.Seasons.Continue();
        }
        Assert.Equal(SeasonCalendar.DaysOf(DayEvents.WorldCup), halts);
    }
}
