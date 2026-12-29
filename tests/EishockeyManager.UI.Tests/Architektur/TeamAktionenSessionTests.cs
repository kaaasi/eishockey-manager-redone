using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Team;
using static EishockeyManager.UI.Tests.Architektur.TeamManagerSessionProbe;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Taktik, Aufstellung und Verträge: jede Änderung am Spielstand aus der Eingabe ist genau eine Aktion der Session (Zähler
/// <see cref="GameSession.Commits"/>), mit Wirkung auf den Spielstand (ohne Originaldaten).
/// </summary>
public sealed class TeamAktionenSessionTests
{
    /// <summary>Taktik: der Knopf „AUTOM.“/„MANUELL“ (Torwartpfeile) schaltet „automatisch aufstellen“ als eine Aktion.</summary>
    [Fact]
    public void Taktik_AutomatikUmschalterUeberSession()
    {
        var (host, back) = Host();
        host.Show(new TacticsScreen(host, back));

        // Der obere und der untere Pfeil setzen je einen der zwei Werte (kein Umlauf); einer davon ändert den Stand.
        OneAction(host, Click(TacticsScreen.GoalieArrows.X + 1, TacticsScreen.GoalieArrows.Y + 1), changes: false);
        Settle(host);
        var up = OwnClub(host).AutoLineupEnabled;
        OneAction(host, Click(TacticsScreen.GoalieArrows.X + 1, TacticsScreen.GoalieArrows.Bottom - 2), changes: false);

        Assert.NotEqual(up, OwnClub(host).AutoLineupEnabled);
    }

    private static (ScreenHost Host, LineupScreen Screen) Lineup(bool auto)
    {
        var (host, back) = Host();
        var club = OwnClub(host);
        club.SetAutoLineupEnabled(false);
        club.ApplyAutoLineup();
        club.SetAutoLineupEnabled(auto);
        var screen = new LineupScreen(host, back);
        host.Show(screen);
        return (host, screen);
    }

    private static (LineupSlot Slot, Player Player) Placed(ScreenHost host)
    {
        var club = OwnClub(host);
        var slot = LineupSlot.All.First(s => !s.IsSixthSkater && club.Lineup[s] is not null);
        return (slot, club.Lineup[slot]!);
    }

    /// <summary>Aufstellung: Reihe wählen ist keine Aktion, der Klick auf einen Spieler der Liste eine.</summary>
    [Fact]
    public void Aufstellung_SpielerklickUeberSession()
    {
        var (host, _) = Lineup(auto: false);
        var club = OwnClub(host);
        club.ClearLineup();
        var rows = TeamUi.Rows(club);
        var row = rows.ToList().FindIndex(p => p.Role == PlayerRole.Forward && p.InjuredGames == 0 && p.SuspendedGames == 0);
        Assert.True(row >= 0);
        var player = rows[row];

        NoAction(host, Click(LineupScreen.BlockBox(0).X + 2, LineupScreen.BlockBox(0).Y + 2)); // Reihe 1 wählen
        OneAction(host, Click(50, LineupScreen.FirstRowY + row * LineupScreen.RowPitch + 2));

        var lineup = OwnClub(host).Lineup;
        Assert.Contains(LineupSlot.All, s => lineup[s]?.Id == player.Id);
    }

    /// <summary>Aufstellung: Klick auf einen belegten Platz leert ihn als eine Aktion.</summary>
    [Fact]
    public void Aufstellung_PlatzLoeschenUeberSession()
    {
        var (host, _) = Lineup(auto: false);
        var (slot, _) = Placed(host);

        OneAction(host, Click(LineupScreen.SlotButton(slot)));

        Assert.Null(OwnClub(host).Lineup[slot]);
    }

    /// <summary>
    /// Aufstellung: Klick auf den Platz eines Verletzten schaltet „automatisch aufstellen“ ab (eine Aktion) und lässt den Platz
    /// belegt (Kurzmeldung „Spieler ist“ / „noch gesperrt !“).
    /// </summary>
    [Fact]
    public void Aufstellung_AutomatikAusUeberSession()
    {
        var (host, screen) = Lineup(auto: true);
        var (slot, player) = Placed(host);
        player.SetSuspendedGames(2);

        OneAction(host, Click(LineupScreen.SlotButton(slot)));

        Assert.False(OwnClub(host).AutoLineupEnabled);
        Assert.Same(player, OwnClub(host).Lineup[slot]);
        Assert.True(screen.MessageIsShort);
    }

    private static int RowOf(ScreenHost host, Player p) => TeamUi.Rows(OwnClub(host)).ToList().IndexOf(p);

    private static InputState ContractRow(int row) => Click(50, ContractsScreen.FirstRowY + row * ContractsScreen.RowPitch + 2);

    /// <summary>Verträge: Öffnen der Verhandlung ist keine Aktion, „Mach' ich!“ eine (neuer Vertrag oder Sperre).</summary>
    [Fact]
    public void Vertraege_VerhandelnUeberSession()
    {
        var (host, back) = Host();
        var screen = new ContractsScreen(host, back);
        host.Show(screen);
        var player = OwnClub(host).Players.First(p => !p.OnLoan && p.Notice is not ContractNotice.Retiring);

        NoAction(host, ContractRow(RowOf(host, player)));
        Assert.Same(player, screen.Negotiating);
        // Laufzeit 3 Jahre, Gehalt hoch: Zusage (neuer Vertrag) oder Absage (Sperre) – beides ändert den Spielstand.
        var dialog = screen.Dialog!;
        NoAction(host, Click(dialog.YearsField));
        NoAction(host, new InputState { Text = "3", Keys = { Key.Enter } });
        NoAction(host, Click(dialog.SalaryField));
        NoAction(host, new InputState { Text = "999999", Keys = { Key.Enter } });
        OneAction(host, Press(Key.Enter));

        Assert.Null(screen.Dialog);
    }

    /// <summary>
    /// Verhandlungen am Saisonende über zwei Manager: Wechsel zum Manager der ersten Verhandlung (aus der Fabrik), „Mach' ich!“,
    /// Wechsel zum zweiten Manager und „Abbruch“ – je eine Aktion.
    /// </summary>
    [Fact]
    public void Vertraege_SaisonendeUeberSession()
    {
        var (host, back) = Host();
        var game = host.View.Game;
        var players = game.Managers
            .Select(m => game.Clubs[m.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan))
            .ToList();
        foreach (var p in players)
            p.With(contractYears: 0, notice: ContractNotice.Offered, noticeYears: 1); // Vertrag am Saisonende ausgelaufen
        Assert.All(game.Managers, m => Assert.Single(game.Transfers.PendingRenewals(m)));
        game.Seasons.SwitchToRenewalManager(1);

        var commits = host.Session!.Commits;
        var screen = Assert.IsType<ContractsScreen>(ContractsScreen.ForSeasonEnd(host, () => back));
        Assert.Equal(commits + 1, host.Session.Commits); // Wechsel zu Manager A
        Assert.Same(host.View.Game.Managers[0], host.View.Game.ActiveManager);
        host.Show(screen);
        var first = screen.Negotiating!;
        Assert.Contains(first, game.Clubs[game.Managers[0].ClubIndex].Players);

        OneAction(host, Press(Key.Enter)); // „Mach' ich!“
        Assert.False(TransferModule.IsRenewalPending(first));

        // Meldungen schließen, bis die Verhandlung des zweiten Managers offen ist (Wechsel = eine Aktion).
        for (var guard = 0; screen.Dialog is null && guard < 10; guard++)
            host.Update(Click(160, 120));
        Assert.Equal(commits + 3, host.Session.Commits);
        Assert.Same(host.View.Game.Managers[1], host.View.Game.ActiveManager);
        var second = screen.Negotiating!;
        Assert.Same(players[1], second);

        OneAction(host, Press(Key.Escape)); // „Abbruch“: der Spieler geht
        Assert.DoesNotContain(second, game.Clubs[game.Managers[1].ClubIndex].Players);
    }
}
