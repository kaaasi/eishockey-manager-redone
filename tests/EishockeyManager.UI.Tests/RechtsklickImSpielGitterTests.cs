using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// A678: Anzeige im Live-Gitter. [ORIGINAL] Der Aufstellweg 0x41273 legt einen
/// Verteidiger, den die rechte Taste in die Torhüterreihe stellt, in die Torzelle <c>[bp−0x2A]</c> des Gitters (Bild
/// <c>file90_3</c>: „TW 4“, MAYR „IM TEAM“). Die Zelle ist damit belegt (ein Torhüter danach links → „Kein / Platz mehr !“), bis der
/// nächste Aufbau (Datei 0x40478) ihn nach +0x15 = 1 in die Abwehrhälfte der Reihe 1 ordnet (Bild <c>file90_4</c>).
/// </summary>
public sealed class RechtsklickImSpielGitterTests
{
    /// <summary>Statusspalte: außerhalb der Namensspalte (Datei 0x4084E: dort öffnet die rechte Taste die Spielerdaten).</summary>
    private const int StatusX = 200;

    private static (ScreenDriver Driver, Club Club, LineupScreen Screen) OpenInMatch(bool lineOneGap)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var club = TeamUi.OwnClub(d.Host.View);
        club.SetAutoLineupEnabled(false);
        club.ClearLineupSlot(LineupSlot.Goalkeeper);
        if (lineOneGap)
            club.ClearLineupSlot(LineupSlot.Defender(0, 1));
        // [ORIGINAL] Datei 0x41287: im Spiel lassen sich nur vorher Eingesetzte aufstellen; Verteidiger und Torhüter der Proben einsetzen.
        foreach (var reserve in club.Players.Where(p => club.IsDressed(p) && !club.Lineup.Contains(p)).ToList())
            club.Undress(reserve);
        club.Dress(Free(club, PlayerRole.Defender));
        club.Dress(Free(club, PlayerRole.Goalkeeper));
        d.Host.Show(new LineupScreen(d.Host, new MainMenuScreen(d.Host)) { InMatch = true });
        d.Frame();
        var screen = Assert.IsType<LineupScreen>(d.Host.Current);
        return (d, club, screen);
    }

    private static Player Free(Club club, PlayerRole role) =>
        club.Players.First(p => p.Role == role && p.Available && !club.Lineup.Contains(p));

    private static int RowY(Club club, Player player)
    {
        var row = TeamUi.Rows(club).ToList().IndexOf(player);
        Assert.True(row >= 0);
        return LineupScreen.FirstRowY + LineupScreen.RowPitch * row + 2;
    }

    private static void SelectGoalieLine(ScreenDriver d) =>
        d.Click(LineupScreen.GoalieBox.X + 4, LineupScreen.GoalieBox.Y + 4);

    private static void ClickCell(ScreenDriver d, LineupSlot slot, bool sixthOpen = false)
    {
        var r = LineupScreen.SlotButton(slot, sixthOpen);
        d.Click(r.X + r.W / 2, r.Y + r.H / 2);
    }

    /// <summary>
    /// Bild <c>file90_3</c>: Reihe 1 voll, Tor leer – MAYR per Rechtsklick „TW 4“. Das Remake führt ihn auf dem sechsten Platz
    /// (+0x15 = 1), das Gitter zeigt ihn in der Torzelle; der sechste Platz bleibt unsichtbar.
    /// </summary>
    [GameDataFact]
    public void Verteidiger_ReiheEinsVoll_TorzelleZeigtIhn()
    {
        var (d, club, screen) = OpenInMatch(lineOneGap: false);
        var defender = Free(club, PlayerRole.Defender);
        SelectGoalieLine(d);

        d.RightClick(StatusX, RowY(club, defender));

        Assert.Same(defender, club.Lineup.SixthSkater);
        Assert.Same(defender, screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        Assert.Null(screen.Grid.PlayerAt(club.Lineup, LineupSlot.SixthSkater));
        Assert.False(screen.Grid.SixthOpen);
        Assert.Empty(screen.MessageLines);
    }

    /// <summary>Reihe 1 mit Lücke: der Verteidiger steht im Remake auf dem Abwehrplatz, das Gitter zeigt ihn nur in der Torzelle.</summary>
    [GameDataFact]
    public void Verteidiger_ReiheEinsMitLuecke_AbwehrzelleLeer()
    {
        var (d, club, screen) = OpenInMatch(lineOneGap: true);
        var defender = Free(club, PlayerRole.Defender);
        SelectGoalieLine(d);

        d.RightClick(StatusX, RowY(club, defender));

        Assert.Same(defender, club.Lineup[LineupSlot.Defender(0, 1)]);
        Assert.Same(defender, screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        Assert.Null(screen.Grid.PlayerAt(club.Lineup, LineupSlot.Defender(0, 1)));
    }

    /// <summary>Die Torzelle ist belegt: ein Torhüter links in die Torhüterreihe → „Kein / Platz mehr !“.</summary>
    [GameDataFact]
    public void Torzelle_Belegt_TorhueterKeinPlatz()
    {
        var (d, club, screen) = OpenInMatch(lineOneGap: false);
        var defender = Free(club, PlayerRole.Defender);
        SelectGoalieLine(d);
        d.RightClick(StatusX, RowY(club, defender));
        var goalie = Free(club, PlayerRole.Goalkeeper);

        d.Click(StatusX, RowY(club, goalie));

        Assert.Equal(["Kein", "Platz mehr !"], screen.MessageLines);
        Assert.Null(club.Lineup.Goalkeeper);
        Assert.Same(defender, screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
    }

    /// <summary>Klick auf die Torzelle leert sie: der Verteidiger ist nicht mehr aufgestellt, bleibt eingesetzt (Datei 0x40CFD).</summary>
    [GameDataFact]
    public void Torzelle_Leeren_NimmtIhnHeraus()
    {
        var (d, club, screen) = OpenInMatch(lineOneGap: false);
        var defender = Free(club, PlayerRole.Defender);
        SelectGoalieLine(d);
        d.RightClick(StatusX, RowY(club, defender));

        ClickCell(d, LineupSlot.Goalkeeper);

        Assert.False(club.Lineup.Contains(defender));
        Assert.True(club.IsDressed(defender));
        Assert.Null(screen.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        var goalie = Free(club, PlayerRole.Goalkeeper);
        d.Click(StatusX, RowY(club, goalie));
        Assert.Same(goalie, club.Lineup.Goalkeeper);
    }

    /// <summary>Bild <c>file90_4</c>: nach dem nächsten Aufbau ist die Torzelle leer, der Verteidiger bleibt aufgestellt (+0x15 = 1).</summary>
    [GameDataFact]
    public void NeuerAufbau_TorzelleLeer()
    {
        var (d, club, _) = OpenInMatch(lineOneGap: false);
        var defender = Free(club, PlayerRole.Defender);
        SelectGoalieLine(d);
        d.RightClick(StatusX, RowY(club, defender));

        d.Host.Show(new LineupScreen(d.Host, new MainMenuScreen(d.Host)) { InMatch = true });
        d.Frame();
        var rebuilt = Assert.IsType<LineupScreen>(d.Host.Current);

        Assert.Null(rebuilt.Grid.PlayerAt(club.Lineup, LineupSlot.Goalkeeper));
        Assert.Equal(1, club.Lineup.PositionOf(defender));
    }
}
