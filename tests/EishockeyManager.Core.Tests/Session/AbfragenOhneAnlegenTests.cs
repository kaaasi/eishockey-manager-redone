using System.Reflection;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Session;

/// <summary>
/// Abfragen legen nichts an (<c>docs/analyse/p8-session.md</c> F4 A, V1–V3): Finanzdaten und Börse entstehen an festen Stellen
/// (Spielstart, neuer Manager, Import, Laden), die nächste Play-off-Runde im Tageswechsel. Die Getter liefern nur und werfen, wenn
/// nichts angelegt ist; <see cref="Playoffs.SeriesOn"/> antwortet ohne anzulegen.
/// </summary>
public sealed class AbfragenOhneAnlegenTests
{
    private static void Win(PlayoffSeries series, int winner)
    {
        for (var g = 0; g < PlayoffSeries.WinsNeeded; g++)
        {
            var (home, away) = series.NextPairing;
            series.Add(new KnockoutMatch(g, home, away, home == winner ? 3 : 1, home == winner ? 1 : 3), marks: 0);
        }
    }

    /// <summary>
    /// V1: Ist das Viertelfinale entschieden, das Halbfinale aber nicht angelegt, nennt <see cref="Playoffs.SeriesOn"/> die Paarung
    /// des Halbfinales (Tabelle DGROUP 0x144), ohne die Runde anzulegen; angelegt wird sie erst im Tageswechsel
    /// (<see cref="Playoffs.PrepareDate"/>) – mit denselben Paarungen.
    /// </summary>
    [Fact]
    public void SeriesOn_LegtKeineRundeAn()
    {
        var playoffs = new Playoffs([10, 11, 12, 13, 14, 15, 16, 17]);
        foreach (var series in playoffs.Rounds[0])
            Win(series, series.HomeClub);
        Assert.Single(playoffs.Rounds);

        var semi = playoffs.SeriesOn(Playoffs.DatesPerRound, 10);
        Assert.NotNull(semi);
        Assert.Equal((10, 12), (semi.HomeClub, semi.AwayClub));
        Assert.Null(playoffs.SeriesOn(2 * Playoffs.DatesPerRound, 10)); // Endspiel: Halbfinale noch offen
        Assert.Single(playoffs.Rounds);

        playoffs.PrepareDate(Playoffs.DatesPerRound);
        Assert.Equal(2, playoffs.Rounds.Count);
        Assert.Equal([(10, 12), (11, 13)], playoffs.Rounds[1].Select(s => (s.HomeClub, s.AwayClub)));
        playoffs.PrepareDate(Playoffs.DatesPerRound); // Termin derselben Runde: nichts Neues
        Assert.Equal(2, playoffs.Rounds.Count);
    }

    /// <summary>V3: <see cref="GameState.Finance"/> liefert nur; fehlen die Finanzdaten, wirft sie, statt anzulegen.</summary>
    [Fact]
    public void Finance_LegtNichtsAn()
    {
        var game = TestGames.Create(3);
        var manager = game.Managers[0];
        var finance = game.Finance(manager);
        Assert.Same(manager.FinanceData, finance);

        manager.SetFinanceData(null);
        Assert.Throws<InvalidOperationException>(() => game.Finance(manager));
        Assert.Null(manager.FinanceData);
    }

    /// <summary>V2: <see cref="FinanceModule.Stocks"/> liefert die angelegte Börse und legt ohne sie nichts an, sondern wirft.</summary>
    [Fact]
    public void Stocks_LegtNichtsAn()
    {
        var game = TestGames.Create(3);
        Assert.True(game.Finances.HasStocks);
        Assert.Same(game.Finances.Stocks, game.Finances.Stocks);

        var stocks = typeof(FinanceModule).GetField("_stocks", BindingFlags.Instance | BindingFlags.NonPublic)!;
        stocks.SetValue(game.Finances, null);
        Assert.Throws<InvalidOperationException>(() => game.Finances.Stocks);
        Assert.False(game.Finances.HasStocks);
    }

    /// <summary>Laden legt die Börse nicht an: Ein Stand ohne Börse gilt als beschädigt, statt erst beim ersten Zugriff zu werfen.</summary>
    [Fact]
    public void Laden_OhneBoerse_Beschaedigt()
    {
        var game = TestGames.Create(3);
        Assert.True(SaveGame.Load(SaveGame.Save(game)).Game!.Finances.HasStocks);

        typeof(FinanceModule).GetField("_stocks", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game.Finances, null);
        var result = SaveGame.Load(SaveGame.Save(game));

        Assert.Null(result.Game);
        Assert.Contains("Börse", result.Error);
    }

    /// <summary>Spielstart, neuer Manager (zufälliger und gewählter Verein), Laden: die Finanzdaten aller Manager sind angelegt.</summary>
    [Fact]
    public void Finanzdaten_AnFestenStellenAngelegt()
    {
        var game = TestGames.Create(5);
        Assert.All(game.Managers, m => Assert.NotNull(m.FinanceData));
        game.Seasons.AddManager(new ManagerSetup { Name = "Zufall", Head = 1 });
        game.Seasons.AddManager(new ManagerSetup { Name = "Gewählt", Head = 2, ClubIndex = 30 });
        Assert.All(game.Managers, m => Assert.NotNull(m.FinanceData));

        // Ein Stand ohne Finanzdaten (vor dem ersten Zugriff gesichert) bekommt sie beim Laden – wie früher beim ersten Zugriff.
        var expected = SaveGame.Save(game);
        var original = game.Managers[1].FinanceData;
        game.Managers[1].SetFinanceData(null);
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        game.Managers[1].SetFinanceData(original);
        Assert.All(loaded.Managers, m => Assert.NotNull(m.FinanceData));
        Assert.Equal(game.Finance(game.Managers[1]).Stadium.Capacity, loaded.Finance(loaded.Managers[1]).Stadium.Capacity);
        Assert.Equal(expected, SaveGame.Save(game));
    }

    /// <summary>
    /// Abfragen der Oberfläche ändern den Spielstand nicht: über eine ganze Saison samt Play-offs ist der Spielstand nach jedem Halt
    /// bytegleich, nachdem Infoleiste (<see cref="SeasonModule.UpcomingMatch"/>), Finanzen und Börse für alle Vereine bzw. Manager
    /// gefragt wurden.
    /// </summary>
    [Fact]
    public void Abfragen_AendernSpielstandNicht()
    {
        var game = TestGames.Create(2);
        var playoffStops = 0;
        for (var i = 0; i < 400 && game.Seasons.Phase == SeasonPhase.Running; i++)
        {
            game.Continue();
            var before = SaveGame.Save(game);
            foreach (var club in game.Clubs)
                _ = game.Seasons.UpcomingMatch(club.Index);
            foreach (var manager in game.Managers)
                _ = game.Finance(manager).Bank;
            _ = game.Finances.Stocks.Stocks.Count;
            Assert.Equal(before, SaveGame.Save(game));
            if (SeasonCalendar.Events(game.CurrentDay).HasFlag(DayEvents.Playoffs))
                playoffStops++;
        }
        Assert.True(playoffStops > 0);
    }
}
