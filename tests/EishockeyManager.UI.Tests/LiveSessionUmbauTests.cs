using System.Security.Cryptography;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Live-Spiel über die Session (<c>docs/analyse/p8-muster.md</c>): Eingriffe am Live-Halt laufen als Aktionen in der Transaktion des
/// Tags, die Probe über einen Live-Spieltag mit Eingriff bleibt bei denselben Zügen und demselben Spielstand.
/// </summary>
public sealed class LiveSessionUmbauTests
{
    /// <summary>Abdruck: Spielstandformat (enthält die Zufallsquellen, sonst wäre der Rücksprung der Session nicht bytegleich).</summary>
    private static string Fingerprint(GameState game) =>
        Convert.ToHexString(SHA256.HashData(SaveGame.Save(game)))[..16];

    /// <summary>Spielstart mit Originaldaten, Geschwindigkeit 0, „Tag weiter“ bis zum Live-Bildschirm.</summary>
    private static (ScreenDriver Driver, LiveMatchScreen Live) StartLive()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Host.Game!.Options.MatchSpeed = 0;
        d.NextDay();
        while (d.Host.Current is MatchDayScreen)
            d.Frame();
        return (d, Assert.IsType<LiveMatchScreen>(d.Host.Current));
    }

    /// <summary>
    /// Probe über einen Live-Spieltag mit Eingriff (Einsatz, Angriff, Reihe, Aufstellung über Kopf/Logo mit geleertem Platz, Taktik)
    /// und zwei weiteren Tagen: derselbe Abdruck wie vor der Umstellung auf die Session (Sollwert ermittelt mit dem Stand vor der
    /// Umstellung, Base dieses Umbaus). Ein Umbau ohne Verhaltensänderung lässt ihn stehen.
    /// </summary>
    [GameDataFact]
    public void LiveSpieltagMitEingriff_AbdruckUnveraendert()
    {
        var (d, live) = StartLive();
        var game = d.Host.Game!;
        var day = game.Day;
        var shown = Assert.Single(live.Session.Shown);
        var side = shown.HomeTeam!.Managed ? 0 : 1;
        var team = side == 0 ? shown.HomeTeam! : shown.AwayTeam!;
        var club = side == 0 ? shown.Home : shown.Away;
        var x0 = LiveMatchScreen.BoardX(side);
        for (var i = 0; i < 300; i++)
            d.Frame();
        d.Click(x0 + 39 + 5, 22);
        Assert.Equal(20, team.Effort);
        d.Click(x0 + 39 + 25, 30);
        d.Click(x0 + 8 + 8 + 2, 14 + 7 * 2 + 2);
        Assert.Equal(2, team.AttackLine);

        d.Click(LiveMatchScreen.CrestX(side) + 10, 20);
        var lineup = Assert.IsType<LineupScreen>(d.Host.Current);
        var slot = LineupSlot.Forward(team.AttackLine, 0);
        var r = LineupScreen.SlotButton(slot);
        d.Click(r.X + 2, r.Y + 2);
        for (var i = 0; lineup.MessageLines.Count > 0; i++)
        {
            Assert.True(i < 2000);
            d.Frame();
        }
        d.Click(TeamUi.SwitchButton.X + 2, TeamUi.SwitchButton.Y + 2);
        Assert.IsType<TacticsScreen>(d.Host.Current);
        d.Press(Key.Escape);
        Assert.Same(live, d.Host.Current);
        d.Frame();
        Assert.Equal(1, live.Interventions);
        Assert.Null(club.Lineup[slot]);

        for (var days = 0; days < 3;)
        {
            if (d.Host.Current is MainMenuScreen)
            {
                if (++days == 3)
                    break;
                d.NextDay();
                continue;
            }
            if (d.Host.Current is LiveMatchScreen { WaitingForClick: true })
                d.Click(160, 120);
            else
                d.Press(Key.Enter);
        }
        Assert.True(game.Day > day);
        Assert.Equal(Sollabdruck, Fingerprint(game));
    }

    /// <summary>Sollwert der Probe (Stand vor der Umstellung).</summary>
    private const string Sollabdruck = "79A13EB3A701C775";
}
