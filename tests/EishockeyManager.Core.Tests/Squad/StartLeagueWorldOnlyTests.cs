using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielstart aus der DOSBox-Aufnahme <c>runde-13</c>
/// (<c>docs/archiv/analyse/re-runde-14.md</c>): A056 (nur Weltkugel), U15-c (eine Saison, ein Manager) mit dem Europapokal-Filter
/// „Platz 0“ in U15-a.
/// </summary>
public class StartLeagueWorldOnlyTests
{
    private static GameSetup Setup(GameDuration duration, params int?[] clubs)
    {
        var setup = new GameSetup { Duration = duration };
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.AddManager(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = club });
        return setup;
    }

    /// <summary>Stärke der synthetischen Datenbank am Platz <paramref name="index"/> (<see cref="TestGames.CreateDatabase"/>).</summary>
    private static int DatabaseStrength(int index) => 100 - index % 12 * 5;

    /// <summary>A056, Datei 0x28ACF: bei „nur Weltkugel“ wirkt jede Managerzeile wie Zeile 0, sonst die Zeile selbst.</summary>
    [Fact]
    public void WorldOnly_EveryManagerRowMapsToRowZero()
    {
        var setup = new GameSetup();
        Assert.Equal(new[] { 0, 1, 2, 3 }, Enumerable.Range(0, 4).Select(setup.ManagerRowFor));
        Assert.True(setup.ToggleClubCompetitions());
        Assert.Equal(GameMode.WorldOnly, setup.Mode);
        Assert.All(Enumerable.Range(0, 4), row => Assert.Equal(0, setup.ManagerRowFor(row)));
    }

    /// <summary>
    /// U15-c, FILE29: ein Manager, eine Saison → der Managerverein steht auf Platz 0 der Bundesliga oder auf dem Platz des Deutschen
    /// Meisters, mit den Teamwerten dieses Platzes (Datei 0x29CFA–0x29D9C; die Europapokal-Tabelle ist schon ausgelost).
    /// </summary>
    [Theory]
    [InlineData(1, 5)]
    [InlineData(4, 17)]
    [InlineData(9, 40)]
    [InlineData(13, null)]
    public void OneSeason_SingleManager_ClubOnPlaceZeroOrChampionPlace(int seed, int? club)
    {
        var order = NewGame.StartOrder(seed);
        var game = NewGame.Create(TestGames.CreateDatabase(), Setup(GameDuration.EineSaison, club), seed);

        var own = game.Managers[0].ClubIndex;
        var place = game.Seasons.LeagueSlots(League.Bundesliga).ToList().IndexOf(own);
        Assert.Contains(place, new[] { 0, order.ToList().IndexOf(EuropeanCup.InitialChampion) });
        Assert.Equal(League.Bundesliga, game.Clubs[own].League);
        Assert.Equal(DatabaseStrength(order[place]), game.Clubs[own].Strength);
        Assert.All(Enum.GetValues<League>(), l => Assert.Equal(12, game.LeagueClubs(l).Count()));
    }

    /// <summary>Kein Sonderfall bei zwei Managern oder mehr als einer Saison: Platz 0 bleibt beim Verein der Startmischung.</summary>
    [Theory]
    [InlineData(GameDuration.DreiSaisons, 1)]
    [InlineData(GameDuration.EineSaison, 2)]
    public void NoSpecialCase_PlaceZeroUntouched(GameDuration duration, int managers)
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var placeZero = NewGame.StartOrder(seed)[0];
            int?[] clubs = managers == 1 ? [placeZero == 5 ? 6 : 5] : [placeZero == 5 ? 6 : 5, placeZero == 20 ? 21 : 20];
            var game = NewGame.Create(TestGames.CreateDatabase(), Setup(duration, clubs), seed);
            Assert.Equal(placeZero, game.Seasons.LeagueSlots(League.Bundesliga)[0]);
            Assert.Equal(DatabaseStrength(placeZero), game.Clubs[placeZero].Strength);
        }
    }

    /// <summary>
    /// U15-a mit dem Filter aus U15-c: Der Zufallsplatz der Bundesliga ist nie Platz 0 und nie der Platz des Deutschen Meisters
    /// (Verein 2): Die Europapokal-Tabelle DGROUP 0x5CFB ist vor der Managerschleife ausgelost (Datei 0x298B1), Zeile 1 hält den Meister.
    /// </summary>
    [Fact]
    public void StartLeagueDraw_NeverPlaceZero_NeverChampion()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var order = NewGame.StartOrder(seed);
            var own = order[0] == 30 ? 31 : 30; // Oberligist, Start-Liga Bundesliga → immer getauscht
            var game = NewGame.Create(TestGames.CreateDatabase(), Setup(GameDuration.Unbegrenzt, own), seed);
            var slots = game.Seasons.LeagueSlots(League.Bundesliga);
            Assert.NotEqual(own, slots[0]);
            Assert.Equal(order[0], slots[0]);
            Assert.Equal(League.Bundesliga, game.Clubs[EuropeanCup.InitialChampion].League);
        }
    }

    /// <summary>
    /// A180 (FILE29/FILE31): Beim Spielstart stehen eigene Werte und Anzeige „AUTOM.“ des Managervereins auf 0; nach dem ersten
    /// Spieltag zeigt „AUTOM.“ die Zeile der Automatik (60/0/25/20/30/0 bzw. 40/20/20/15/20/0), die eigenen Werte bleiben 0.
    /// Vorher starteten Vereine mit der ausgeglichenen Zeile.
    /// </summary>
    [Fact]
    public void ClubTactics_StartAtZero_AutoLineAfterFirstMatchDay()
    {
        var game = NewGame.Create(TestGames.CreateDatabase(), Setup(GameDuration.Unbegrenzt, 5), 3);
        var tactics = game.Clubs[game.Managers[0].ClubIndex].Tactics;
        var situations = Enum.GetValues<ScoreSituation>();
        Assert.True(tactics.KeepsLastAutoLine);
        Assert.All(Enumerable.Range(0, Tactics.Blocks), b => Assert.All(situations, r =>
        {
            Assert.Equal(0, tactics.Effort(b, r));
            Assert.Equal(0, tactics.Attack(b, r));
            Assert.Equal(0, tactics.ShownEffort(b, r));
            Assert.Equal(0, tactics.ShownAttack(b, r));
        }));

        TestSeason.PlayMatchDay(game);

        var shown = situations.Select(r => tactics.ShownEffort(0, r)).ToArray();
        Assert.True(shown.SequenceEqual([60, 0, 25, 20, 30, 0]) || shown.SequenceEqual([40, 20, 20, 15, 20, 0]), string.Join(" ", shown));
        Assert.All(situations, r => Assert.Equal(0, tactics.Effort(0, r)));
    }
}
