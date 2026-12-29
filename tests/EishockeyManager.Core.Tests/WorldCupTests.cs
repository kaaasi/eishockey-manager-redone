using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Weltmeisterschaft über <see cref="ISeasonCompetition"/>.
/// Früherer Fehler: Mit „Europapokal + WM an“ gab es keine WM – zwischen 14. und 28. April fand kein Spiel
/// statt, am Saisonende stand beim Weltmeister „Wer weiß...“.
/// </summary>
public class WorldCupTests
{
    private static GameState Create(int seed, bool world = true, params int[] clubs)
    {
        var setup = new GameSetup { EuropeAndWorldCup = world };
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = club });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static List<SeasonStep> PlayToSeasonEnd(GameState game)
    {
        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 2000, "Saisonende nicht erreicht");
            foreach (var manager in game.Managers)
                manager.SetMoney(Math.Max(manager.Money, 10_000_000));
            steps.AddRange(game.Continue());
        }
        return steps;
    }

    /// <summary>Regressionstest (vor dem Fix rot): WM-Spiele zwischen Vereinssaison und Saisonende, Weltmeister im Rückblick.</summary>
    [Fact]
    public void Season_WithWorldCupEnabled_PlaysWorldCupAfterClubSeason_AndCrownsChampion()
    {
        var game = Create(5, true, 2);
        var steps = PlayToSeasonEnd(game);
        var wmDays = SeasonCalendar.DaysOf(DayEvents.WorldCup);
        var played = steps.OfType<MatchesStep>().Where(s => s.Competition == Competition.WorldCup).Select(s => s.Day).ToList();
        Assert.Equal(wmDays, played);
        Assert.True(game.Seasons.History[^1].Titles.TryGetValue(Title.WorldChampion, out var champion), "Kein Weltmeister am Saisonende");
        Assert.InRange(champion, NationalTeams.First, NationalTeams.Last);
    }

    /// <summary>[ORIGINAL] Spielwerte aus em.exe, Abgleich mit „Stärken Länderteams – Gesamt“ (Video 13:18): Kondition, Technik.</summary>
    [Theory]
    [InlineData(52, 99, 104)] // Russland (Anzeige auf 99 begrenzt)
    [InlineData(53, 91, 99)]  // Schweden
    [InlineData(54, 98, 93)]  // Kanada
    [InlineData(56, 88, 91)]  // Deutschland
    [InlineData(63, 96, 96)]  // Tschechei
    [InlineData(61, 72, 79)]  // Frankreich
    public void NationalTeamRatings_MatchVideo(int club, int condition, int technique)
    {
        var (c, t) = NationalTeamRatings.Average(club);
        Assert.Equal(condition, (int)c);
        Assert.Equal(technique, (int)t);
    }

    [Fact]
    public void FullTournament_GroupsQuarterFinalsPlacements_AsInOriginal()
    {
        for (var seed = 1; seed <= 4; seed++)
        {
            var game = Create(seed, true, 30);
            var steps = PlayToSeasonEnd(game);
            var wm = game.Cups.WorldCup!;
            var days = SeasonCalendar.DaysOf(DayEvents.WorldCup);

            Assert.Equal(Enumerable.Range(52, 12), wm.Groups.SelectMany(g => g.Teams).Order());
            foreach (var group in wm.Groups)
            {
                Assert.Equal(15, group.Results.Count); // jeder gegen jeden
                Assert.Equal(15, group.Results.Select(r => (Math.Min(r.Home, r.Away), Math.Max(r.Home, r.Away))).Distinct().Count());
                Assert.All(group.Results, r => Assert.Contains(r.Day, days.Take(5)));
            }

            var a = wm.Groups[0].Table(game.Clubs).Select(r => r.Club.Index).ToList();
            var b = wm.Groups[1].Table(game.Clubs).Select(r => r.Club.Index).ToList();
            var qf = wm.Knockout[0];
            Assert.Equal([(a[0], b[3]), (a[1], b[2]), (a[2], b[1]), (a[3], b[0])], qf.Select(m => (m.Home, m.Away)));
            Assert.All(qf, m => Assert.Equal(days[5], m.Day));

            var second = wm.Knockout[1];
            Assert.Equal([(qf[0].Winner, qf[1].Winner), (qf[2].Winner, qf[3].Winner), (qf[0].Loser, qf[1].Loser), (qf[2].Loser, qf[3].Loser)],
                second.Select(m => (m.Home, m.Away)));
            var third = wm.Knockout[2];
            Assert.Equal([(second[0].Winner, second[1].Winner), (second[0].Loser, second[1].Loser),
                (second[2].Winner, second[3].Winner), (second[2].Loser, second[3].Loser)], third.Select(m => (m.Home, m.Away)));
            Assert.All(third, m => Assert.Equal(days[7], m.Day));

            Assert.Equal(third[0].Winner, wm.Winner);
            Assert.Equal(12, wm.Ranking.Distinct().Count());
            Assert.Equal([third[0].Winner, third[0].Loser, third[1].Winner, third[1].Loser, third[2].Winner, third[2].Loser, third[3].Winner, third[3].Loser],
                wm.Ranking.Take(8));
            Assert.Equal([wm.Winner!.Value], steps.OfType<TrophyStep>().Where(t => t.Title == Title.WorldChampion).Select(t => t.Club));
            Assert.Equal(wm.Winner, game.Seasons.History[^1].Titles[Title.WorldChampion]);
        }
    }

    /// <summary>Kein Manager spielt die WM: „und tschüß…“ hält nach dem 14. April erst am Saisonende.</summary>
    [Fact]
    public void Continue_AfterClubSeason_RunsThroughWorldCupToSeasonEnd()
    {
        // Die Probe hängt an der Saat (Saat 6), nicht an einer einzelnen Regel: Der Manager wird bei dieser Saat Bundestrainer
        // und spielt die WM, der Zug des Bundestrainers hält dann vor dem Saisonende (PassNationalTurn; Phase bleibt
        // ClubSeasonOver). Die Saat hängt am Spielplan über die Satzfolge (A113, Datei 0x4E7C7), an den 5-Minuten-Strafen nach
        // dem lrandom-Zyklus (Datei 0xBFD5), an der Spielvorbereitung aus den Vereinsfeldern des Managervereins (A080, Datei
        // 0x097F3–0x0984F; anderer Einsatz der Automatik) und an A838 (Play-off-Zusatzwurf, Startreihe).
        // Saat 1 statt 6 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 6 wird der Manager Bundestrainer und spielt die WM (Phase bleibt ClubSeasonOver), 1 erfüllt die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 3 statt 1 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 1 und 2 wird der Manager Bundestrainer
        // und spielt die WM. Unter 1–6 erfüllen 3, 5, 6 die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 6 statt 3 – Verletzungswurf in Schritt (c) der WM-Schleife und Zusatzwurf der ersten WM-Paarung je K.-o.-Termin,
        // anderer Verlauf; bei 3 wird der Manager Bundestrainer. Unter 1–6 erfüllt nur 6 die Vorbedingung.
        // Saat 3 statt 6 – neuer Markt-Platz nach Spielerart (Datei 0x42D55–0x42E22), anderer Verlauf ab dem ersten Listenwechsel; bei 6
        // wird der Manager Bundestrainer. Unter 1–8 erfüllen 3 und 8 die Vorbedingung.
        var game = Create(3, true, 30);
        while (game.Seasons.Phase == SeasonPhase.Running)
            game.Continue();
        Assert.True(game.National.NationalCoach is null, "Vorbedingung verletzt: Manager ist Bundestrainer – andere Saat wählen");
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.CurrentDay);
        var steps = game.Continue();
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        Assert.Equal(8, steps.OfType<MatchesStep>().Count(s => s.Competition == Competition.WorldCup && !s.ManagerInvolved));
        Assert.Single(steps.OfType<SeasonEndStep>());
    }

    [Fact]
    public void WorldCupOff_NoGamesNoTitle()
    {
        var game = Create(4, false, 2);
        Assert.Null(game.Cups.WorldCup);
        PlayToSeasonEnd(game);
        Assert.False(game.Seasons.History[^1].Titles.ContainsKey(Title.WorldChampion));
    }

    [Fact]
    public void LeagueResults_DoNotDependOnWorldCup()
    {
        // Pokalspiele eines Managervereins koppeln Liga und Pokal über den Kader (Verletzungen
        // 0x38B8F, Tore als Gewicht des Schützen 0x386D1) – wie im Original. Die eigene Zufallsquelle wird deshalb bis zum
        // ersten Pokalspiel des Managervereins geprüft; bis dahin müssen Pokalspiele ohne Manager stattgefunden haben.
        const int club = 2;
        var with = Create(6, true, club);
        var without = Create(6, false, club);
        var compared = 0;
        while (!with.RegularSeasonOver)
        {
            TestSeason.PlayMatchDay(with);
            TestSeason.PlayMatchDay(without);
            if (with.Cups.CupMatches.Any(m => m.Involves(club)) || without.Cups.CupMatches.Any(m => m.Involves(club)))
                break;
            Assert.Equal(without.Cups.Results, with.Cups.Results);
            compared = with.Cups.Results.Count;
        }
        Assert.True(compared > 0);
        Assert.NotEmpty(with.Cups.CupMatches);
    }

    /// <summary>
    /// Mehrsaisonprobe: fünf Saisons = vier Saisonwechsel, passiver und aktiver Manager im Hot-Seat.
    /// Je Saison: WM vollständig über <see cref="GameState.Continue"/>, neuer Wettbewerb nach dem Saisonwechsel,
    /// Weltmeister im Rückblick, kein Geld durch WM-Spiele (Nationalteams haben keinen Manager), Eintritt des
    /// passiven Managers weiter exakt aus Liga- und Pokal-Heimspielen.
    /// </summary>
    [Fact]
    public void MultiSeasonProbe_FourSeasonChanges_PassiveAndActiveManager()
    {
        // Die Probe hängt an der Saat (Saat 10): Liga- und Pokaltermine laufen verschränkt (0x37A62) mit Stadionschäden je
        // Manager (0x3CFA0, Datei 0x3D330); die Probe setzt gleichbleibende Plätze voraus (Testaufbau 9 Sitz-, 0 Stehplätze).
        // Bei Saat 9 sperrt ein Stadionschaden die Sitzplätze (Sperre mindestens 100, Datei 0x3D083), die Kapazität am
        // Saisonende ist 0 bei 1872 gebuchtem Eintritt; Saat 10 läuft ohne Sperre.
        // Saat 2 statt 10 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 10 und 1 sperrt ein Stadionschaden die
        // Sitzplätze. Unter 1–4 erfüllen 2, 3, 4 die Vorbedingung.
        // Saat 3 statt 2 – Wanderung der Länder in der Satzfolge (MatchEngine.DriftOrder), anderer WM-Verlauf; bei 2 sperrt ein
        // Stadionschaden die Sitzplätze.
        // Saat 4 statt 3 – Verletzungswurf in Schritt (c) der WM-Schleife und Zusatzwurf der ersten WM-Paarung je K.-o.-Termin,
        // anderer Verlauf; bei 3 sperrt ein Stadionschaden in Saison 4 die Sitzplätze, bei 1 in Saison 3. Unter 1, 4, 5, 6
        // erfüllen 4, 5, 6 die Vorbedingung.
        // Saat 6 statt 4 – Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); bei 4, 5 und 11 sperrt ein
        // Stadionschaden die Sitzplätze, die übrigen unter 1–12 erfüllen die Vorbedingung.
        var game = Create(6, true, 33, 4);
        var passive = game.Managers[0];
        var active = game.Managers[1];
        foreach (var manager in game.Managers)
        {
            var stadium = game.Finance(manager).Stadium;
            stadium.Seats = 9;
            stadium.Standing = 0;
        }
        for (var season = 0; season < 5; season++)
        {
            var step = 0;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 2000);
                // Machbarkeit (keine Prüfung des Ablaufs): Der Eintritt unten setzt gleichbleibende Plätze voraus; sperrt ein
                // Stadionschaden Plätze, prüft diese Saat nichts – andere Saat wählen.
                var places = game.Finance(passive).Stadium;
                Assert.True((places.Seats, places.Standing) == (9, 0),
                    $"Vorbedingung verletzt: Stadionschaden in Saison {season + 1} (Sitz {places.Seats}, Steh {places.Standing})");
                foreach (var manager in game.Managers)
                    manager.SetMoney(Math.Max(manager.Money, 10_000_000));
                game.Finance(active).Stadium.TicketPrice = 5 + step++ % 7;
                // beide Manager halten den Kader, sonst „Weniger als neun Spieler“ ohne Eintritt
                foreach (var manager in game.Managers)
                    TestSquadKeeper.KeepPlayable(game, manager);
                if (game.Seasons.Phase == SeasonPhase.ClubSeasonOver) // WM: kein Manager-Geld durch Eintritt
                {
                    var before = game.Managers.Select(m => game.Finance(m).Book.Current(FinanceCategory.Eintritt)).ToList();
                    game.Continue();
                    Assert.Equal(before, game.Managers.Select(m => game.Finance(m).Book.Current(FinanceCategory.Eintritt)));
                }
                else
                    game.Continue();
            }
            var wm = game.Cups.WorldCup!;
            Assert.Equal(30 + 12, wm.Matches.Count());
            Assert.Equal(wm.Winner, game.Seasons.History[^1].Titles[Title.WorldChampion]);

            var club = passive.ClubIndex;
            var homeGames = game.Cups.Results.Count(r => r.Home == club) + game.Seasons.PlayoffResults.Count(r => r.Home == club)
                + game.Seasons.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club)) + game.Cups.CupMatches.Count(m => m.Home == club);
            var stadium = game.Finance(passive).Stadium;
            Assert.Equal((long)homeGames * stadium.Capacity * stadium.TicketPrice, game.Finance(passive).Book.Current(FinanceCategory.Eintritt));

            if (season < 4)
            {
                game.Seasons.StartNextSeason();
                Assert.Empty(game.Cups.WorldCup!.Matches);
                Assert.Null(game.Cups.WorldCup.Winner);
                Assert.Empty(game.Cups.WorldCup.Knockout);
            }
        }
        Assert.Equal(5, game.Seasons.History.Count);
        Assert.All(game.Seasons.History, r => Assert.True(r.Titles.ContainsKey(Title.WorldChampion)));
    }
}
