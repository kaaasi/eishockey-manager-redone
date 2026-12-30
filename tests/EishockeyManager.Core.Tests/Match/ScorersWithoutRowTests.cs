using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Schütze und Vorlage eines Managervereins ohne Reihe im Live-Bildschirm. [ORIGINAL] 0xA484 ruft nach einem Tor ohne Reihe direkt
/// 0x541D9(Verein, 1, 0), wenn der Verein des Schützen einen Manager hat (Datei 0xA9D6–0xAA04).
/// </summary>
public class ScorersWithoutRowTests
{
    /// <summary>
    /// Ligaspieltage bei allen drei Stufen des Zusehens (0 aus, 1 nur Tore, 2 live): Die Spieler des Vereins haben zusammen so viele
    /// Tore wie der Verein, und jedes Tor hat eine Vorlage. Vorher blieben beide Zähler bei Stufe 0 und 1 auf 0.
    /// </summary>
    [Theory]
    [InlineData(GameState.WatchOff)]
    [InlineData(GameState.WatchGoals)]
    [InlineData(GameState.WatchLive)]
    public void PlayerGoals_EqualClubGoals_AtEveryWatchLevel(int mode)
    {
        var game = TestGames.Create(5);
        var club = game.ActiveManager.ClubIndex;
        game.Clubs[club].SetWatchMode(mode);
        for (var day = 0; day < 8; day++)
            TestSeason.PlayMatchDay(game);
        var goals = game.Cups.Results.Where(r => r.Home == club || r.Away == club).Sum(r => r.Home == club ? r.HomeGoals : r.AwayGoals);
        var players = game.Clubs[club].Players;
        Assert.True(goals > 8, $"{goals} Tore");
        Assert.Equal(goals, players.Sum(p => p.SeasonGoals(CompetitionSlot.League)));
    }

    private static Player P(PlayerRole role, int number) =>
        new Player { Name = $"P{number}", Role = role }.With(number: number, condition: 60, technique: 50, form: 50, energy: 100);

    /// <summary>Kader: Torhüter, Verteidiger und zwei Stürmer in Reihe 1, zwei Stürmer in Reihe 3, dazu ein eingesetzter Reservist.</summary>
    private static LiveSquad Squad()
    {
        var squad = new LiveSquad();
        (PlayerRole Role, int Position)[] slots = [(PlayerRole.Goalkeeper, 1), (PlayerRole.Defender, 1), (PlayerRole.Forward, 0x81),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x83), (PlayerRole.Forward, 0x83), (PlayerRole.Forward, 0)];
        for (var i = 0; i < slots.Length; i++)
            squad.Players.Add(new LivePlayer { Player = P(slots[i].Role, i), Position = slots[i].Position, Dressed = true, Energy = 90 });
        return squad;
    }

    /// <summary>
    /// [ORIGINAL] 0x386D1 beschränkt die Wahl nur mit Reihe auf die Spieler auf dem Eis (0x52B91, Datei 0x387C2): Ohne Reihe trifft
    /// auch eine Reihe, die nicht spielt, und ein eingesetzter Reservist.
    /// </summary>
    [Fact]
    public void WithoutRow_EveryDressedSkaterCanScore()
    {
        var random = OriginalRandom.FromSeed(4);
        var with = new HashSet<int>();
        var without = new HashSet<int>();
        var listed = new LiveTeam { Managed = true, Squad = Squad() };
        var unlisted = new LiveTeam { Managed = true, PenaltySquad = Squad() };
        for (var i = 0; i < 400; i++)
        {
            with.Add(OriginalMinutes.ScoringPlayers(listed, goal: true, random)!.Value.Scorer.Player.Number);
            without.Add(OriginalMinutes.ScoringPlayers(unlisted, goal: true, random)!.Value.Scorer.Player.Number);
        }
        Assert.Equal([1, 2, 3], with.Order());
        Assert.Equal([1, 2, 3, 4, 5, 6], without.Order());
    }

    /// <summary>
    /// [ORIGINAL] Mit höchstens drei Eingesetzten wählt 0x541D9 niemanden (Datei 0x54217); das Tor zählt auf dem Platz des zuletzt
    /// gewählten Schützen [0xE2A7], ohne Vorlage und ohne Zug.
    /// </summary>
    [Fact]
    public void ThreeDressed_GoalCountsForLastScorerSlot()
    {
        var squad = Squad();
        foreach (var p in squad.Players.Skip(3))
            p.Dressed = false;
        var team = new LiveTeam { Managed = true, PenaltySquad = squad, Scorers = new ScorerRegister { Slot = 5 } };
        var random = OriginalRandom.FromSeed(4);
        var before = random.Capture();
        var result = OriginalMinutes.ScoringPlayers(team, goal: true, random);
        Assert.Equal(5, result!.Value.Scorer.Player.Number);
        Assert.Null(result.Value.Assist);
        Assert.Null(OriginalMinutes.ScoringPlayers(team, goal: false, random));
        Assert.Equal(before, random.Capture());
    }

    /// <summary>
    /// Land des Bundestrainers ohne Live-Verfolgung: Tore und Spiele zählen auf den Kaderplätzen wie mit Reihe (0x541D9 sucht auch
    /// Satz 5, die Abrechnung 0x544C0 zählt die Spiele vor den Minuten).
    /// </summary>
    [Theory]
    [InlineData(GameState.WatchOff)]
    [InlineData(GameState.WatchLive)]
    public void NationalTeamOfCoach_GoalsAndGamesCounted(int watch)
    {
        var game = GameModeTests.Create(8, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        game.Clubs[coach.Nation].SetWatchMode(watch);
        int goals = 0, games = 0;
        var before = (Goals: coach.Squad.Sum(m => m.Player.Goals), Games: coach.Squad.Sum(m => m.Player.EuropeGames));
        for (var i = 0; i < 5; i++)
        {
            var match = MatchEngine.BeginMatch(game, game.National.RatedNation(coach.Nation), game.National.RatedNation(NationalTeams.Last - i),
                MatchCompetition.WorldCup, knockOut: false, game.OriginalRandom);
            Assert.Equal(watch == GameState.WatchLive, match.Row is not null);
            games += match.HomeTeam.PenaltyPlayers!.Players.Count(p => p.Dressed && p.Position != 0);
            MatchEngine.FinishMinuteLoop(match, OriginalMinutes.Play(match.HomeTeam, match.AwayTeam, match.Rules, game.OriginalRandom));
            goals += MatchEngine.EndMatch(match).HomeGoals;
        }
        Assert.True(goals > 0);
        Assert.Equal(goals, coach.Squad.Sum(m => m.Player.Goals) - before.Goals);
        Assert.Equal(games, coach.Squad.Sum(m => m.Player.EuropeGames) - before.Games);
    }
}
