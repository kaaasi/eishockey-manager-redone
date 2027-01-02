using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// „Automatisch aufstellen“ über den Spieltag: Während der Spiele ist die Einstellung aus (em.exe Datei 0x54FCE–0x54FE8), der gesicherte Wert geht
/// durch Eingriffe, Speichern, Laden und Rücksprung nicht verloren und gilt danach wieder (0x54D8C–0x54D9A).
/// </summary>
public class AutomatikSpieltagTests
{
    private static readonly int[] ClubIndices = [2, 14];

    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        foreach (var index in ClubIndices)
            setup.Managers.Add(new ManagerSetup { Name = $"M{index}", Head = 0, ClubIndex = index });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static (LiveRun Run, LiveMatch Match) StartUntilHalt(GameSession session)
    {
        for (var turns = 0; turns < 80; turns++)
        {
            if (!session.Game.IsLastTurnOfDay)
            {
                session.Continue();
                continue;
            }
            var run = session.StartLive();
            if (run.Day is { } day)
                return (run, day.Matches.First(m => m.Row is not null && (m.HomeTeam?.Managed == true || m.AwayTeam?.Managed == true)));
        }
        throw new InvalidOperationException("Kein Live-Halt.");
    }

    /// <summary>Eingriff des Managers im Spiel: einen Platz leeren, einen Aufgestellten herausnehmen.</summary>
    private static void Intervene(GameSession session, LiveRun run, LiveMatch match, Club club)
    {
        run.BeginIntervention(match.TeamOf(club.Index)!, club);
        session.Actions.Squads.ClearLineupSlotInMatch(LineupSlot.Forward(2, 0), LineupGrid.Build(club.Lineup));
        session.Actions.Squads.ClickPlayerInMatch(club.Lineup[LineupSlot.Defender(2, 0)]!, null, false, LineupGrid.Build(club.Lineup));
        run.EndIntervention();
        Assert.Null(club.Lineup[LineupSlot.Forward(2, 0)]);
        Assert.Null(club.Lineup[LineupSlot.Defender(2, 0)]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Eingriff_SichernLadenUndAbbruch_EinstellungBleibt(bool auto)
    {
        var session = new GameSession(NewGame(4));
        foreach (var index in ClubIndices)
            session.Game.Clubs[index].SetAutoLineupEnabled(auto);
        var (run, match) = StartUntilHalt(session);
        var club = match.HomeTeam!.Managed ? match.Home : match.Away;
        Assert.True(run.Step());
        Intervene(session, run, match, club);
        AssertSetting(session.Game, auto);

        // Stand mitten im Spieltag: Die gesicherte Einstellung steht darin, nach dem Laden stellt das Menü mit ihr neu auf.
        var loaded = SaveGame.Load(SaveGame.Save(session.Game));
        Assert.True(loaded.Success, loaded.Error);
        AssertSetting(loaded.Game!, auto);
        var manager = loaded.Game!.Managers.Single(m => m.ClubIndex == club.Index);
        loaded.Game.OnMainMenu(manager, isReturn: false);
        Assert.Equal(auto, loaded.Game.Clubs[club.Index].Lineup[LineupSlot.Forward(2, 0)] is not null);

        run.Abort();
        Assert.Equal(1, session.Rollbacks);
        AssertSetting(session.Game, auto);
        Assert.NotNull(session.Game.Clubs[club.Index].Lineup[LineupSlot.Forward(2, 0)]);
    }

    /// <summary>Nach dem Spieltag gilt die Einstellung wieder: neu aufgestellt mit ihr, sonst bleibt der Eingriff stehen.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NachDemSpieltag_GiltSieWieder(bool auto)
    {
        var session = new GameSession(NewGame(4));
        foreach (var index in ClubIndices)
            session.Game.Clubs[index].SetAutoLineupEnabled(auto);
        var (run, match) = StartUntilHalt(session);
        var club = match.HomeTeam!.Managed ? match.Home : match.Away;
        Intervene(session, run, match, club);
        while (!run.Completed)
        {
            while (run.Step())
            {
            }
            run.Release();
        }
        Assert.False(run.Aborted);
        AssertSetting(session.Game, auto);
        // Die geleerten Zellen stehen nach dem Tageslauf am Ende ihrer Hälfte (Datei 0x40478–0x404D7).
        Assert.Equal(auto, club.Lineup[LineupSlot.Forward(2, 2)] is not null);
        Assert.Equal(auto, club.Lineup[LineupSlot.Defender(2, 1)] is not null);
    }

    /// <summary>Vier Saisonwechsel, passiver und aktiver Manager: Ein Eingriff je Spiel ändert die Einstellung nie, in beiden Stellungen.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void VierSaisonwechsel_EingriffeLassenDieEinstellung(bool active, bool auto)
    {
        var game = TestGames.Create(6); // die Zahl der Spiele hängt an der Saat; unter 3–8 reicht sie bei 5, 6 und 7 in allen drei Fällen
        var manager = game.Managers[0];
        game.Clubs[manager.ClubIndex].SetAutoLineupEnabled(auto);
        var interventions = 0;
        using var driver = MatchEngine.UseLiveDriver(new InterveningDriver(day =>
        {
            foreach (var match in day.Matches.Where(m => m.HomeTeam?.Managed == true || m.AwayTeam?.Managed == true))
            {
                var club = match.HomeTeam?.Managed == true ? match.Home : match.Away;
                if (club.Index != manager.ClubIndex || club.Lineup.Players.FirstOrDefault(p => p.Available) is not { } player)
                    continue;
                int? line = null;
                club.ClickPlayerInMatch(player, ref line, right: false);
                club.ClickPlayerInMatch(player, ref line, right: false);
                interventions++;
                Assert.Equal(auto, manager.AutoLineupEnabled);
            }
        }));
        RngTwinProbeTests.Run(game, active, g => Assert.Equal((auto, auto), (manager.AutoLineupEnabled, g.Clubs[manager.ClubIndex].AutoLineupEnabled)));
        Assert.True(interventions > 100, $"nur {interventions} Eingriffe");
    }

    private sealed class InterveningDriver(Action<LiveMatchDay> intervene) : ILiveMatchDriver
    {
        public void Run(LiveMatchDay day)
        {
            day.Step();
            intervene(day);
            while (day.Step())
            {
            }
        }
    }

    private static void AssertSetting(GameState game, bool auto) =>
        Assert.All(ClubIndices, i => Assert.Equal((auto, auto), (game.Clubs[i].AutoLineupEnabled, game.Managers.Single(m => m.ClubIndex == i).AutoLineupEnabled)));
}
