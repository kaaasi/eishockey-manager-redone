using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Ligapaarungen im Spielablauf rechnen den Managerwert neu. [ORIGINAL] Die Seite 0x4E8A3 ruft in Modus 2 am Ende 0x952C mit Schalter 1 für
/// jeden Manager (Datei 0x4F1C1–0x4F1E9); Erwartungen aus <c>r36_funde_live.py</c>, Abschnitt 1. Vorher blieb der Wert vom Anpfiff stehen.
/// </summary>
public sealed class LeaguePairingsRecountTests
{
    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 20, StartLeague = League.ZweiteLiga });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>Managerwert und Vereinsfelder 0x18–0x1D wie in der Nachbildung, für einen Verein mit und ohne Reihe.</summary>
    [Theory]
    [InlineData(new int[0], 40, new[] { 60, 60, 50, 50, 40, 40 })]
    [InlineData(new[] { 10, 11 }, 40, new[] { 60, 46, 50, 38, 40, 31 })]
    [InlineData(new[] { 2, 3, 10, 11, 12 }, 30, new[] { 46, 40, 41, 33, 31, 26 })]
    [InlineData(new[] { 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 }, 100, new[] { 60, 0, 50, 0, 40, 0 })]
    public void Recount_MatchesOriginal(int[] missing, int value, int[] fields)
    {
        foreach (var withRow in new[] { true, false })
        {
            var game = NewGame(3);
            var squad = OriginalSquads.Create(missing);
            int[]? stored = null;
            var register = new TurnManagerRegister(_ => 7, liveDisplay: true);
            var team = new LiveTeam
            {
                Managed = true, ManagerSlot = 1, InjuryManager = 1, Squad = withRow ? squad : null, PenaltySquad = withRow ? null : squad,
                TurnManager = register,
                StoreTeamValues = (d, a) => stored = [d.Condition, a.Condition, d.Technique, a.Technique, d.Form, a.Form],
            };
            var first = new LiveTeam { Managed = true, ManagerSlot = 0, InjuryManager = 0, Squad = OriginalSquads.Create(), TurnManager = register };
            MatchEngine.OnLeaguePairingsShown(game.Managers, [team, first]);
            Assert.Equal(fields, stored);
            Assert.Equal((value, 40), (game.Managers[1].StoredManagerValue, game.Managers[0].StoredManagerValue));
            Assert.Equal((value, 40), (register.ManagerValue(1), register.ManagerValue(0)));
            Assert.Equal((value, 40), (team.ManagerValue, first.ManagerValue));
            Assert.Equal(value, first.PenaltyManagerValue); // Satz des nächsten Managers (Datei 0x35890)
            Assert.Equal(20, team.PenaltyManagerValue); // ohne nächsten Manager unverändert
            if (!withRow)
                Assert.Equal(fields, new[] { team.Defense.Condition, team.Attack.Condition, team.Defense.Technique, team.Attack.Technique, team.Defense.Form, team.Attack.Form });
        }
    }

    private sealed class Driver(Action<LiveMatchDay> run) : ILiveMatchDriver
    {
        public void Run(LiveMatchDay day) => run(day);
    }

    /// <summary>
    /// Im Ligaspieltag nach jedem Drittel, sofern eine Ligaseite erscheint: nicht bei ausgeschalteten Seiten und nicht mit Dauer-Eisfeld; auch
    /// nach einer mit der Leertaste übersprungenen Minute.
    /// </summary>
    [Theory]
    [InlineData(true, 0, false, true)]
    [InlineData(true, 0, true, true)]
    [InlineData(false, 0, false, false)]
    [InlineData(true, GameOptions.PermanentRinkLiveMode, false, false)]
    public void LeagueDay_RecountsAtPeriodEnd(bool pages, int liveMode, bool skip, bool expected)
    {
        var game = NewGame(5);
        Array.Fill(game.Options.WritableReports, pages);
        game.Options.LiveMode = liveMode;
        var checkedDays = 0;
        using (MatchEngine.UseLiveDriver(new Driver(day =>
        {
            if (checkedDays > 0 || day.Matches[0].Competition != MatchCompetition.League)
                return;
            var teams = day.Matches.SelectMany(m => new[] { m.HomeTeam!, m.AwayTeam! }).Where(t => t.ManagerSlot is not null)
                .OrderBy(t => t.ManagerSlot).ToList();
            Assert.Equal(2, teams.Count);
            while (day.Minute < 19)
                Assert.True(day.Step());
            // Aufbau: Beim zweiten Manager bleiben acht Eingesetzte übrig.
            foreach (var p in teams[1].PenaltyPlayers!.Players.Where(p => p.Dressed && p.Position != 0).Skip(8))
                p.Dressed = false;
            var before = game.Managers[1].StoredManagerValue;
            Assert.NotEqual(100, before);
            Assert.True(skip ? day.Skip() : day.Step());
            Assert.Equal(20, day.Minute);
            var after = expected ? 100 : before;
            Assert.Equal(after, game.Managers[1].StoredManagerValue);
            Assert.Equal(expected, teams[1].ManagerValue == 100);
            Assert.Equal(expected, teams[0].PenaltyManagerValue == 100);
            Assert.Equal(expected, teams[1].TurnManager!.ManagerValue(1) == 100);
            checkedDays++;
        })))
        {
            for (var i = 0; i < 10 && checkedDays == 0; i++)
                game.Continue();
        }
        Assert.Equal(1, checkedDays);
    }
}
