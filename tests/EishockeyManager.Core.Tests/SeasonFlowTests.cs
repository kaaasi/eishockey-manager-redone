using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

public class SeasonFlowTests
{
    private static GameState Create(int clubIndex = 2, GameDuration duration = GameDuration.Unbegrenzt, int seed = 3, bool debCup = true)
    {
        var setup = new GameSetup { Duration = duration, DebCup = debCup };
        setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = clubIndex, StartLeague = NewGame.DatabaseLeague(clubIndex) ?? League.Oberliga });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>„und tschüß…“ bis zum Saisonende; liefert alle Schritte.</summary>
    private static List<SeasonStep> PlaySeason(GameState game)
    {
        var steps = new List<SeasonStep>();
        var guard = 0;
        while (game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver && guard++ < 500)
            steps.AddRange(game.Seasons.Continue());
        return steps;
    }

    [Fact]
    public void Continue_StopsAtNextOwnMatchDay()
    {
        var game = Create();
        Assert.Equal(0, game.Seasons.CurrentDay);
        Assert.Equal(1, game.Seasons.UpcomingLeagueMatchDay);

        var steps = game.Seasons.Continue();

        Assert.Equal(1, game.PlayedMatchDays);
        Assert.Equal(3, game.Seasons.CurrentDay); // Mittwoch, 13. Sept.
        Assert.Equal(2, game.Seasons.UpcomingLeagueMatchDay);
        Assert.Contains(steps, s => s is MatchesStep { Competition: Competition.League, ManagerInvolved: true });
        Assert.Equal("Mittwoch, 13. Sept.  1993", game.DateText);
    }

    [Fact]
    public void AfterMainRound_ClubOutsidePlayoffsJumpsToSeasonEnd()
    {
        // Verein 15 (2. Liga, Mittelfeld): weder Play-Offs noch Aufstiegsrunde → wie im Video vom 44. Spieltag
        // direkt zum „Samstag, 14. April“ mit „Saisonende“.
        // A066: Saat 1 statt 3 – mit der Poolform (Verletzung senkt die angezeigte Form nicht mehr)
        // wird Verein 17 bei Saat 3 Zweiter (Saaten 1–8: Platz 2–7, Platz 2 nur bei 3 und 7). Die Probe hängt an der Saat.
        var game = Create(clubIndex: 17, seed: 1);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        while (!game.RegularSeasonOver)
            game.Seasons.Continue();
        var tables = game.Seasons.FinalTables();
        var rank = tables[League.ZweiteLiga].ToList().IndexOf(17) + 1;
        Assert.InRange(rank, 3, 10); // bei diesem Startwert nicht in der Aufstiegsrunde

        Assert.Equal(SeasonPhase.ClubSeasonOver, game.Seasons.Phase);
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.Seasons.CurrentDay);
        Assert.Equal("Samstag, 14. April  1994", game.DateText);
        Assert.Null(game.Seasons.UpcomingMatch(17));
        Assert.NotNull(game.Seasons.CurrentRecord);
    }

    [Fact]
    public void Playoffs_ProduceChampionFromTopEight()
    {
        var game = Create();
        var steps = PlaySeason(game);

        Assert.NotNull(game.Seasons.Playoffs);
        var champion = game.Seasons.Playoffs!.Champion;
        Assert.NotNull(champion);
        Assert.Contains(champion!.Value, game.Seasons.Playoffs.Seeds);
        Assert.Equal(champion, game.Seasons.History[^1].Titles[Title.GermanChampion]);
        Assert.Contains(steps, s => s is TrophyStep { Title: Title.GermanChampion });
        Assert.Contains(steps, s => s is BannerStep { Text: "Play-Off / Aufstiegsrunden" });
        Assert.All(game.Seasons.Playoffs.Rounds.SelectMany(r => r), series =>
        {
            Assert.True(series.IsDecided);
            Assert.InRange(series.Games.Count, 3, 5);
        });
        // Alle Play-Off-Spiele liegen auf Play-Off-Terminen
        Assert.All(game.Seasons.PlayoffResults, g => Assert.Contains(g.Day, SeasonCalendar.DaysOf(DayEvents.Playoffs)));
        Assert.Contains(steps, s => s is SeasonEndStep { Day: SeasonCalendar.SeasonEnd });
    }

    [Fact]
    public void RelegationGroups_TopTwoPlayInUpperLeague()
    {
        var game = Create();
        PlaySeason(game);
        var record = game.Seasons.History[^1];

        foreach (var group in game.Seasons.RelegationGroups)
        {
            Assert.True(group.IsFinished);
            Assert.Equal(6, group.Rounds.Count);
            var table = group.Table(game.Clubs);
            Assert.All(table, r => Assert.Equal(6, r.Games));
            var up = group.Qualified(game.Clubs);
            foreach (var club in group.Clubs)
                Assert.Equal(up.Contains(club) ? group.Upper : group.Lower, record.NextLeague(club, game.Clubs[club].League));
            // gleich viele Auf- wie Absteiger
            Assert.Equal(record.PromotedInto[group.Upper].Count, record.RelegatedInto[group.Lower].Count);
        }
    }

    [Fact]
    public void ThreeSeasons_WithPromotionAndRelegation()
    {
        // Saat 1 statt 11 – Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896) und Starttendenz (Datei 0x42E6B) ziehen aus dem gemeinsamen Strom;
        // bei Saat 11 steigt in drei Saisons niemand in die Bundesliga auf (Schlussprobe „Bewegung zwischen allen Ligen“), Saaten 1–5 erfüllen sie.
        var game = Create(clubIndex: 30, duration: GameDuration.DreiSaisons, seed: 1);
        var leaguesOfManager = new List<League?>();

        for (var season = 0; season < 3; season++)
        {
            Assert.Equal(1993 + season, game.Season);
            game.Managers[0].Money = 10_000_000; // Test prüft den Saisonablauf, nicht die Finanzen (keine Entlassung)
            var steps = PlaySeason(game);
            Assert.Equal(44, game.PlayedMatchDays);
            Assert.Single(steps.OfType<SeasonEndStep>());

            var record = game.Seasons.History[^1];
            Assert.Equal(1993 + season, record.Season);
            Assert.Equal(2, record.LeftOberliga.Count);
            Assert.Equal(2, record.PromotedInto[League.Oberliga].Count);
            Assert.Single(record.Managers);

            if (season < 2)
            {
                Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
                game.Seasons.StartNextSeason();
                Assert.Equal(SeasonPhase.Running, game.Seasons.Phase);
                Assert.Equal(0, game.Seasons.CurrentDay);
                Assert.Equal(0, game.PlayedMatchDays);
                Assert.Empty(game.Results);
                foreach (var league in Enum.GetValues<League>())
                {
                    Assert.Equal(GameState.ClubsPerLeague, game.LeagueClubs(league).Count());
                    Assert.Equal(44, game.Schedules[league].Count);
                    Assert.All(game.Schedules[league].SelectMany(d => d.Matches),
                        m => Assert.Equal(league, game.Clubs[m.Home].League));
                }
                // Neue Vereine spielen tatsächlich in ihrer neuen Liga
                foreach (var club in record.PromotedInto[League.Oberliga])
                    Assert.Equal(League.Oberliga, game.Clubs[club].League);
                foreach (var club in record.LeftOberliga.Where(c => !SeasonModule.KeptInOberliga(record, c))) // Managerverein bleibt
                    Assert.Null(game.Clubs[club].League);
            }
            leaguesOfManager.Add(game.Clubs[30].League);
        }

        Assert.Equal(SeasonPhase.GameOver, game.Seasons.Phase);
        Assert.True(game.Seasons.IsGameOver);
        Assert.Equal(3, game.Seasons.History.Count);
        Assert.Throws<InvalidOperationException>(() => game.Seasons.Continue());

        // Über drei Saisons gab es zwischen allen Ligen Bewegung
        Assert.Contains(game.Seasons.History, r => r.PromotedInto[League.Bundesliga].Count > 0);
        Assert.Contains(game.Seasons.History, r => r.PromotedInto[League.ZweiteLiga].Count > 0);
    }

    [Fact]
    public void ManagerInRelegationGroup_StopsOnGroupDates()
    {
        // Stärkster Verein der Oberliga (Index 24) wird mit diesem Startwert Erster → Aufstiegsrunde.
        // Ohne DEB-Pokal: dessen Termine im März/April (Halbfinale, Endspiel) wären sonst weitere Haltepunkte.
        var game = Create(clubIndex: 24, seed: 5, debCup: false);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        while (!game.RegularSeasonOver)
            game.Seasons.Continue();
        var group = game.Seasons.RelegationGroups.Single(g => g.Upper == League.ZweiteLiga);
        Assert.Contains(24, group.Clubs);

        var stops = new List<int>();
        while (game.Seasons.Phase == SeasonPhase.Running)
        {
            stops.Add(game.Seasons.CurrentDay);
            Assert.Equal(Competition.Relegation, game.Seasons.UpcomingMatch(24)!.Value.Competition);
            game.Seasons.Continue();
        }
        var playoffDays = SeasonCalendar.DaysOf(DayEvents.Playoffs);
        Assert.Equal(RelegationGroup.DateIndices.Select(i => playoffDays[i]), stops);
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.Seasons.CurrentDay);
    }

    [Fact]
    public void PremiumForFirstPlaceInOberliga_AsInVideo()
    {
        // Die im Video gezeigten 400.000 DM sind 300.000 DM Aufstieg plus ein 100.000er-Ereignis (Topscorer, bester
        // Torhüter oder Fair-Play, em.exe 0x271A9 ff.); diese Ereignisse fehlen im Remake noch.
        Assert.Equal(300_000, FinanceModule.SeasonPremium(League.Oberliga, 1, [SeasonEvent.Promotion]));
        Assert.Equal(0, FinanceModule.Premium(League.Oberliga, 4));
    }

    /// <summary>
    /// Schulden führen nicht zur Entlassung – em.exe kennt keine (<c>SeasonDismissal.cs</c>); vorher endete das
    /// Spiel nach acht Wochen unter −1,5 Mio. DM. Das Konto bleibt im Minus, die Zeitleiste läuft weiter.
    /// </summary>
    [Fact]
    public void Debts_DoNotDismiss()
    {
        var game = Create();
        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Seasons.CurrentDay < 100 && game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 300);
            game.ActiveManager.Money = -2_000_000;
            steps.AddRange(game.Seasons.Continue());
        }
        Assert.Empty(steps.OfType<DismissalStep>());
        Assert.False(game.Managers[0].Dismissed);
        Assert.False(game.Seasons.IsGameOver);
    }

    [Fact]
    public void Dismissal_OtherManagersContinue()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", ClubIndex = 14, StartLeague = League.ZweiteLiga });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 1);
        // Kein Weg des Spiels setzt das Kennzeichen mehr; ausgeschieden wie aus einem älteren Spielstand.
        game.Managers[0].Dismissed = true;
        game.Seasons.Continue();
        Assert.False(game.Seasons.IsGameOver);
        Assert.Equal(1, game.CurrentManager);
        Assert.Single(game.Seasons.ActiveManagers);
    }
}

