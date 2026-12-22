using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

public class DeadlineRegressionTests
{
    [Fact]
    public void R208_AnswerChecksDeadlineAtPausedUnprocessedDay()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", ClubIndex = 17 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        LifecycleRegressionTests.FinishSeason(game);
        var request = game.Finances.RequestLoan(0, 1, 10_000)!;
        game.Seasons.StartNextSeason();
        while (game.Day < 3)
            game.Seasons.Continue();
        Assert.True(request.IsQuestion);
        var requestAtThree = game.Finances.RequestLoan(0, 1, 11_000)!;
        while (game.Day < 10)
            game.Seasons.Continue();
        // Tag 10 ist noch nicht gespielt: sein Tagesabschluss liegt wie im Original vor dem Menü (Datei 0x5522B).
        // Die Frage von Tag 3 ist exakt sieben Tage alt und mit dem Tagesabschluss von Tag 10 schon verfallen; die Antwort prüft die
        // Frist trotzdem selbst (vorher: Frage noch offen, Tagesabschluss erst nach dem Menü).
        Assert.Equal(10, game.Day);
        Assert.Equal(10, game.FinanceDay);
        Assert.False(requestAtThree.IsQuestion);
        var money = game.Managers.Select(m => m.Money).ToArray();
        Assert.False(game.Finances.Answer(game.Managers[1], requestAtThree, true));
        Assert.Equal(money, game.Managers.Select(m => m.Money));
    }

    [Fact]
    public void R208_RequestOnDay231ExpiresInNextSeasonAndCannotBeAnswered()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", ClubIndex = 17 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        LifecycleRegressionTests.FinishSeason(game);
        Assert.Equal(231, game.Day);
        var request = game.Finances.RequestLoan(0, 1, 10_000)!;

        game.Seasons.StartNextSeason();
        Assert.True(request.IsQuestion); // Ein Tag alt, noch nicht pauschal löschen.
        for (var guard = 0; game.Day < 28; guard++)
        {
            Assert.True(guard < 100);
            game.Seasons.Continue();
        }
        Assert.False(request.IsQuestion);
        var money = game.Managers.Select(m => m.Money).ToArray();
        Assert.False(game.Finances.Answer(game.Managers[1], request, true));
        Assert.Equal(money, game.Managers.Select(m => m.Money));
    }
}
