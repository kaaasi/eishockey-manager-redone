namespace EishockeyManager.Core.Tests;

/// <summary>
/// Automatische Tabelle nach dem Ligaspieltag (<see cref="MatchDayTables"/>, <see cref="LeagueTablesStep"/>). Belege: em.exe
/// Datei 0x37841–0x378A4, DOSBox-Bilder <c>file85_skript_et_*</c> (<c>docs/analyse/dosbox-belege-1194-1195.md</c>).
/// </summary>
public class TabelleNachSpieltagTests
{
    private static GameState NewTestGame()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        return NewGame.Create(TestGames.CreateDatabase(), setup, 3);
    }

    /// <summary>Schritte des „Tag weiter“, der den nächsten Ligaspieltag spielt (Abbruchzähler).</summary>
    private static List<SeasonStep> ContinueThroughMatchDay(GameState game)
    {
        var played = game.Cups.PlayedMatchDays;
        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Cups.PlayedMatchDays == played; guard++)
        {
            Assert.True(guard < 100, "kein Ligaspieltag");
            steps.AddRange(game.Continue());
        }
        return steps;
    }

    /// <summary>[ORIGINAL] Ligen 0 → 2, nur gespielte, nur mit Schalter DGROUP 0x21F + 3 · Liga (Datei 0x3785C–0x3787B).</summary>
    [Fact]
    public void After_PlayedLeaguesWithSwitch_InLeagueOrder()
    {
        var options = new GameOptions();
        Assert.Empty(MatchDayTables.After(options, [League.Bundesliga, League.ZweiteLiga, League.Oberliga]));

        options.ToggleReport(ReportKind.Table, League.Oberliga);
        options.ToggleReport(ReportKind.Table, League.Bundesliga);
        options.ToggleReport(ReportKind.Results, League.ZweiteLiga); // anderer Schalter: keine Tabelle
        Assert.Equal([League.Bundesliga, League.Oberliga],
            MatchDayTables.After(options, [League.Oberliga, League.ZweiteLiga, League.Bundesliga, League.Oberliga]));
        Assert.Equal([League.Oberliga], MatchDayTables.After(options, [League.Oberliga, League.ZweiteLiga]));
    }

    /// <summary>
    /// Regressionstest: Schalter „Tabelle“ war ohne Wirkung. Jetzt folgt dem Ligaspieltag ein <see cref="LeagueTablesStep"/>
    /// mit allen Ligen in der Folge 1. Liga → 2. Liga → Oberliga und der Zahl der gespielten Spieltage – auch für Ligen ohne
    /// Manager (Oberliga-Tabelle im DOSBox-Lauf ohne Manager in der Oberliga).
    /// </summary>
    [Fact]
    public void LeagueDay_WithTableSwitch_AddsTablesStepAfterMatches()
    {
        var game = NewTestGame();
        foreach (var league in Enum.GetValues<League>())
            game.Options.ToggleReport(ReportKind.Table, league);

        var steps = ContinueThroughMatchDay(game);

        var tables = Assert.Single(steps.OfType<LeagueTablesStep>());
        Assert.Equal([League.Bundesliga, League.ZweiteLiga, League.Oberliga], tables.Leagues);
        Assert.Equal(1, tables.MatchDay);
        Assert.Equal(game.Cups.PlayedMatchDays, tables.MatchDay);
        var matches = steps.FindIndex(s => s is MatchesStep { Competition: Competition.League });
        Assert.Equal(matches + 1, steps.IndexOf(tables));

        var second = Assert.Single(ContinueThroughMatchDay(game).OfType<LeagueTablesStep>());
        Assert.Equal(2, second.MatchDay);
    }

    /// <summary>Schalter nur für die 2. Liga: nur ihre Tabelle (DOSBox-Lauf <c>spieltag-tabelle-2liga</c>); ohne Schalter kein Schritt.</summary>
    [Fact]
    public void LeagueDay_SwitchPerLeague()
    {
        var game = NewTestGame();
        Assert.Empty(ContinueThroughMatchDay(game).OfType<LeagueTablesStep>());

        game.Options.ToggleReport(ReportKind.Table, League.ZweiteLiga);
        var tables = Assert.Single(ContinueThroughMatchDay(game).OfType<LeagueTablesStep>());
        Assert.Equal([League.ZweiteLiga], tables.Leagues);
    }

    /// <summary>Der Schritt liest nur: gleicher Zustand und gleiche Ergebnisse mit und ohne Schalter.</summary>
    [Fact]
    public void TableSwitch_DoesNotChangeState()
    {
        var plain = NewTestGame();
        var tables = NewTestGame();
        foreach (var league in Enum.GetValues<League>())
            tables.Options.ToggleReport(ReportKind.Table, league);
        for (var i = 0; i < 3; i++)
        {
            ContinueThroughMatchDay(plain);
            ContinueThroughMatchDay(tables);
        }
        Assert.Equal(plain.Cups.Results, tables.Cups.Results);
        Assert.Equal(plain.Day, tables.Day);
    }
    /// <summary>
    /// Pokal-, Europapokal- und Play-off-Tage: [ORIGINAL] Datei 0x37841–0x378A6 zeigt die Tabellen nur, wenn der Spieltag als
    /// Wettbewerb 0 (Liga, <c>[bp+8]</c>) läuft; derselbe Zweig zählt den Ligaspieltag weiter (<c>inc 0x7A9[Liga]</c>, Datei 0x37897).
    /// Pokal- und Play-off-Aufrufe (<c>[bp+8]</c> ≠ 0, Datei 0x378A8) zeigen keine Tabelle. Über eine ganze Saison folgt also genau
    /// jedem Ligaspieltag ein Tabellenschritt – auch an Tagen, an denen zugleich ein anderer Wettbewerb spielt – und keinem anderen.
    /// </summary>
    [Fact]
    public void Season_TablesOnlyAfterLeagueMatchDays()
    {
        var game = NewTestGame();
        foreach (var league in Enum.GetValues<League>())
            game.Options.ToggleReport(ReportKind.Table, league);

        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Seasons.Phase is not (SeasonPhase.SeasonOver or SeasonPhase.GameOver); guard++)
        {
            Assert.True(guard < 1000, "Saisonende nicht erreicht");
            steps.AddRange(game.Continue());
        }

        var leagueDays = steps.OfType<MatchesStep>().Count(s => s.Competition == Competition.League);
        Assert.True(leagueDays > 0);
        Assert.True(steps.OfType<MatchesStep>().Any(s => s.Competition != Competition.League), "kein anderer Wettbewerb gespielt");
        Assert.Equal(leagueDays, steps.OfType<LeagueTablesStep>().Count());
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i] is LeagueTablesStep)
                Assert.True(i > 0 && steps[i - 1] is MatchesStep { Competition: Competition.League }, $"Tabelle nach {steps[Math.Max(i - 1, 0)]}");
        }
    }
}
