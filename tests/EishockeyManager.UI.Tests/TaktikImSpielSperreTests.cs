using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Taktik während des Spiels: „automatisch aufstellen“ ist nicht anklickbar (em.exe Datei 0x486F1, Suche ab Feld 1 beim Aufruf 0x54385),
/// die übrigen Felder schon.
/// </summary>
public class TaktikImSpielSperreTests
{
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AutomatischAufstellen_ImSpielOhneWirkung(bool auto)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Options.MatchSpeed = 0;
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        d.Frames(300);
        club.SetAutoLineupEnabled(auto);
        var side = Assert.Single(live.Session.Shown).HomeTeam!.Managed ? 0 : 1;
        d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        var tactics = Assert.IsType<TacticsScreen>(LiveIntervention.Current(d.Host));

        var arrows = TacticsScreen.GoalieArrows;
        foreach (var y in new[] { arrows.Bottom - 2, arrows.Y + 2 })
        {
            var before = d.Surface.Pixels.ToArray();
            d.Click(arrows.X + 4, y);
            Assert.False(tactics.IsRolling);
            Assert.Equal(auto, club.AutoLineupEnabled);
            Assert.Equal(before, d.Surface.Pixels);
        }

        var mode = club.Tactics.EffortMode;
        d.Click(TacticsScreen.EffortArrows.X + 4, TacticsScreen.EffortArrows.Bottom - 2);
        d.Settle();
        Assert.NotEqual(mode, club.Tactics.EffortMode);
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(auto, club.AutoLineupEnabled);
    }
}
