using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „Automatisch aufstellen“ gilt während der Spiele des Tageslaufs für keinen Manager: Das Original sichert 0x375 + 2 · Manager nach den Zügen in
/// 0x376 + 2 · Manager und setzt es auf 0 (em.exe Datei 0x54FCE–0x54FE8); vor den nächsten Zügen kommt es zurück (0x54D8C–0x54D9A).
/// </summary>
public class AutomatikImSpielTests
{
    private static (ScreenDriver D, LiveMatchScreen Live, Club Club, int Side) RunToLiveMatch(bool auto)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var (name, index) in new[] { ("A", 2), ("B", 5) })
            setup.Managers.Add(new ManagerSetup { Name = name, Head = setup.Managers.Count, ClubIndex = index });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 1993);
        game.Options.MatchSpeed = 0;
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        for (var i = 0; d.Host.Current is not LiveMatchScreen; i++)
        {
            Assert.True(i < 5000, "kein Live-Spiel");
            if (d.Host.Current is MainMenuScreen)
            {
                game.Clubs[game.ActiveManager.ClubIndex].SetAutoLineupEnabled(auto);
                d.NextDay();
            }
            else
                d.Frame();
        }
        d.Frames(300);
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        var match = live.Session.Shown[0];
        var side = match.HomeTeam!.Managed ? 0 : 1;
        return (d, live, side == 0 ? match.Home : match.Away, side);
    }

    private static T Intervene<T>(ScreenDriver d, int side, bool tactics) where T : Screen
    {
        if (tactics)
            d.RightClick(LiveMatchScreen.CrestX(side) + 10, 20);
        else
            d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        return Assert.IsType<T>(LiveIntervention.Current(d.Host));
    }

    private static bool[] ModeText(ScreenDriver d, Screen screen)
    {
        screen.Draw(d.Surface, d.Host.View);
        var r = TacticsScreen.GoalieField;
        return [.. from y in Enumerable.Range(r.Y + 2, r.H - 3) from x in Enumerable.Range(r.X + 1, r.W - 2) select d.Surface.Pixels[y * Surface.Width + x] != 4];
    }

    /// <summary>Taktik des Vereins im Spiel: immer „MANUELL“; die Einstellung selbst bleibt und steht nach dem Spiel wieder da.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Taktik_ImSpiel_ZeigtManuell(bool auto)
    {
        var (d, live, club, side) = RunToLiveMatch(auto);
        var shown = ModeText(d, Intervene<TacticsScreen>(d, side, tactics: true));
        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        Assert.Equal(auto, club.AutoLineupEnabled);

        club.SetAutoLineupEnabled(false);
        Assert.Equal(ModeText(d, new TacticsScreen(d.Host, live)), shown);
        club.SetAutoLineupEnabled(true);
        Assert.NotEqual(ModeText(d, new TacticsScreen(d.Host, live)), shown);
    }

    /// <summary>
    /// Eingriff in die Aufstellung im Spiel (Platz leeren, Spieler anklicken): keine Meldung „Auto-Aufstellung / ist deaktiviert !“ (0x40ACF und
    /// 0x40DD5 lesen 0), die Einstellung bleibt. Nach dem Spieltag gilt sie wieder und stellt neu auf; ohne sie bleibt die Lücke.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Aufstellung_ImSpiel_KeineMeldung_EinstellungBleibt(bool auto)
    {
        var (d, live, club, side) = RunToLiveMatch(auto);
        var screen = Intervene<LineupScreen>(d, side, tactics: false);
        var slot = LineupSlot.Forward(2, 1);
        var taken = club.Lineup[slot]!;
        d.Click(LineupScreen.SlotButton(slot).X + 5, LineupScreen.SlotButton(slot).Y + 5);
        Assert.Null(club.Lineup[slot]);
        Assert.Empty(screen.MessageLines);
        Assert.Equal(auto, club.AutoLineupEnabled);

        // Spieler der Kaderliste: Der Aufgestellte verlässt seinen Platz.
        var row = TeamUi.Rows(club).ToList().FindIndex(p => p != taken && club.Lineup.Players.Contains(p) && p.InjuredGames == 0 && p.SuspendedGames == 0);
        var placed = TeamUi.Rows(club)[row];
        d.Click(60, Enumerable.Range(0, 240).First(y => LineupScreen.RowAt(y) == row) + 3);
        Assert.DoesNotContain(placed, club.Lineup.Players);
        Assert.Empty(screen.MessageLines);
        Assert.Equal(auto, club.AutoLineupEnabled);

        d.RightClick(5, 5);
        Assert.Same(live, d.Host.Current);
        while (d.Host.Current is not MainMenuScreen)
            d.Advance();
        Assert.Equal(auto, club.AutoLineupEnabled);
        Assert.Equal(auto, club.Lineup.Blocks3Full());
    }

    /// <summary>Klick auf einen aufgestellten Gesperrten im Spiel: nur „Spieler ist / noch gesperrt !“ (0x40B37), ohne die Meldung davor.</summary>
    [GameDataFact]
    public void GesperrterImPlatz_NurSeineMeldung()
    {
        var (d, _, club, side) = RunToLiveMatch(auto: true);
        var screen = Intervene<LineupScreen>(d, side, tactics: false);
        var slot = LineupSlot.Defender(1, 0);
        club.Lineup[slot]!.SetSuspendedGames(1);
        d.Click(LineupScreen.SlotButton(slot).X + 5, LineupScreen.SlotButton(slot).Y + 5);
        Assert.Equal(["Spieler ist", "noch gesperrt !"], screen.MessageLines);
        Assert.True(club.AutoLineupEnabled);
        d.Frames(100);
        Assert.Empty(screen.MessageLines);
    }
}

file static class LineupProbe
{
    /// <summary>Reihen 1–3 voll besetzt?</summary>
    public static bool Blocks3Full(this Lineup lineup) => MenuLamps.Complete(lineup);
}
