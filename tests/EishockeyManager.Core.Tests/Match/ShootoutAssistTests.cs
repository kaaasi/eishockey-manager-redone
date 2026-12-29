using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Penaltyschießen mit Anzeige und Zählfelder der Freundschaftsspiele. [ORIGINAL] 0x3901B ruft je Schuss die Torszene 0x53C57 und damit
/// 0x541D9(Verein, Art, 1): Schütze und Vorlage werden gewählt, gezählt wird bei einem Treffer nur die Vorlage (Datei 0x54248–0x542B5).
/// </summary>
public class ShootoutAssistTests
{
    /// <summary>Kader: Torhüter und je zwei Feldspieler der Reihen 1 und 3.</summary>
    private static LiveTeam Team()
    {
        var squad = new LiveSquad();
        (PlayerRole Role, int Position)[] slots = [(PlayerRole.Goalkeeper, 1), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81),
            (PlayerRole.Forward, 0x83), (PlayerRole.Forward, 0x83)];
        for (var i = 0; i < slots.Length; i++)
            squad.Players.Add(new LivePlayer
            {
                Player = new Player { Name = $"P{i}", Role = slots[i].Role }.With(number: i, condition: 60, technique: 60, form: 50),
                Position = slots[i].Position, Dressed = true, Energy = 90,
            });
        return new LiveTeam { Managed = true, Squad = squad };
    }

    /// <summary>
    /// Jeder Treffer des Managervereins hat eine Vorlage, jeder Schuss zieht; der Computerverein hat keine. Mit Darstellung 0 baut 0x5353C
    /// die Reihenliste neu auf (nur Spieler auf dem Eis), mit Darstellung 1 ist sie leer (jeder Eingesetzte).
    /// </summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void EveryGoalOfManagedClub_HasAssist(int liveMode, bool otherLines)
    {
        int goals = 0, offIce = 0;
        for (var seed = 1; seed <= 60; seed++)
        {
            var report = new MatchReport();
            var team = Team();
            var random = OriginalRandom.FromSeed(seed);
            var result = OriginalMinutes.Shootout(random, watched: true, report, new GameOptions { LiveMode = liveMode }, team, new LiveTeam());
            var shots = OriginalMinutes.ShootoutShots(report);
            Assert.Equal(result.Home, shots.Count(s => s.Side == 0 && s.Assist is not null));
            Assert.All(shots.Where(s => s.Side == 1 || !s.Goal), s => Assert.Null(s.Assist));
            Assert.All(team.Squad!.Players, p => Assert.Equal(0, p.MatchGoals));
            goals += result.Home;
            offIce += shots.Count(s => s.Assist is { Number: > 2 });
        }
        Assert.True(goals > 50);
        Assert.Equal(otherLines, offIce > 0);
    }

    /// <summary>Im Pokalspiel: Vorlagen der Spieler = Tore im Spiel + Treffer im Penaltyschießen, Tore nur aus dem Spiel.</summary>
    [Fact]
    public void CupShootout_CreditsAssistsNotGoals()
    {
        var found = 0;
        for (var seed = 1; seed <= 200 && found < 5; seed++)
        {
            var game = TestGames.Create(4);
            var club = game.Clubs[game.ActiveManager.ClubIndex];
            var opponent = game.LeagueClubs(club.League!.Value).First(c => c != club);
            var report = MatchEngine.PlayWithEvents(game, club, opponent, MatchCompetition.DebCup, knockOut: true, OriginalRandom.FromSeed(seed));
            if (report.ShootoutGoals is not { } shootout)
                continue;
            found++;
            Assert.Equal(report.HomeGoals, club.Players.Sum(p => p.CupGoals));
            Assert.Equal(report.HomeGoals + shootout.Home, club.Players.Sum(p => p.Assists));
        }
        Assert.Equal(5, found);
    }

    /// <summary>
    /// Dasselbe für das Land des Bundestrainers in der WM-Endrunde: [ORIGINAL] 0x541D9 zählt die Vorlage im Poolfeld +0x1F des Spielers
    /// (Datei 0x54248–0x542B5), kein Tor am Kaderplatz.
    /// </summary>
    [Fact]
    public void WorldCupShootout_OfCoach_CreditsAssistsNotGoals()
    {
        var game = GameModeTests.Create(8, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        int Assists() => coach.Squad.Sum(m => coach.SourceOf(m.Player).Assists);
        int Goals() => coach.Squad.Sum(m => m.Player.SeasonGoals(CompetitionSlot.League));
        int found = 0, extra = 0;
        for (var seed = 1; seed <= 300 && found < 5; seed++)
        {
            foreach (var m in coach.Squad)
                m.Player.SetInjuredGames(0);
            var (assists, goals) = (Assists(), Goals());
            var report = MatchEngine.PlayWithEvents(game, game.National.RatedNation(coach.Nation), game.National.RatedNation(NationalTeams.First),
                MatchCompetition.WorldCup, knockOut: true, OriginalRandom.FromSeed(seed));
            var shootout = report.ShootoutGoals?.Home ?? 0;
            // Ereignisse statt Endstand: Treffen in der Verlängerung beide in einer Minute, gilt im Ergebnis nur das Gasttor.
            var scored = report.Events.Count(e => e is { Kind: MatchEventKind.Goal, Side: 0 });
            Assert.Equal(goals + scored, Goals());
            Assert.Equal(assists + scored + shootout, Assists());
            found += report.ShootoutGoals is null ? 0 : 1;
            extra += shootout;
        }
        Assert.Equal(5, found);
        Assert.True(extra > 0);
    }

    /// <summary>
    /// Freundschaftsspiel des Bundestrainers: [ORIGINAL] Abrechnung mit Wettbewerb 8 (Datei 0x3039C), also Spiele im Europapokal-Feld
    /// (+0x08); die Tore zählen im Feld des letzten Spieltags (DGROUP 0xD0BF, 0x30365 setzt es nicht). FILE80 → FILE81: 16 Spieler +0x08 + 1,
    /// Tore +0x03 (Modus „nur Weltkugel“). Vorher zählten die Spiele in der Liga.
    /// </summary>
    [Fact]
    public void Friendly_GamesInEuropeSlot_GoalsInSlotOfLastMatchDay()
    {
        var game = GameModeTests.Create(8, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        var before = coach.Squad.ToDictionary(m => m.Player, m => (m.Player.Games, m.Player.EuropeGames));
        var goals = coach.Squad.Sum(m => m.Player.SeasonGoals(CompetitionSlot.League));
        var report = MatchEngine.PlayWithEvents(game, game.National.RatedNation(coach.Nation), game.National.RatedNation(NationalTeams.First),
            MatchCompetition.Friendly, knockOut: false, game.OriginalRandom);
        var played = coach.Squad.Where(m => m.Player.Games > before[m.Player].Games).ToList();
        Assert.True(played.Count >= 10);
        Assert.All(played, m => Assert.Equal(before[m.Player].EuropeGames + 1, m.Player.EuropeGames));
        Assert.Equal(goals + report.HomeGoals, coach.Squad.Sum(m => m.Player.SeasonGoals(CompetitionSlot.League)));
    }

    /// <summary>Torindex des Freundschaftsspiels nach dem Kalender: Feld des letzten Spieltags vor dem heutigen Tag.</summary>
    [Fact]
    public void GoalsOfFriendly_FollowLastMatchDay()
    {
        var game = TestGames.Create(4);
        var seen = new HashSet<CompetitionSlot>();
        while (game.CurrentDay < 120 && game.Seasons.Phase == SeasonPhase.Running)
        {
            var last = Enumerable.Range(0, game.CurrentDay).Reverse().Select(SeasonCalendar.Events).FirstOrDefault(e => e != DayEvents.None);
            var expected = last switch
            {
                DayEvents.DebCup => CompetitionSlot.Cup,
                DayEvents.EuropeanCup => CompetitionSlot.Europe,
                _ => CompetitionSlot.League,
            };
            Assert.Equal(expected, MatchEngine.GoalSlotOf(game, MatchCompetition.Friendly));
            seen.Add(expected);
            game.Continue();
        }
        Assert.Contains(CompetitionSlot.League, seen);
        Assert.True(seen.Count >= 2);
    }
}
