using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Anschlüsse der Wettbewerbe an den Spielzustand (Verdrahtung).
/// </summary>
public class CompetitionWiringTests
{
    /// <summary>
    /// A009: Das Freundschaftsspiel schreibt die Länderwerte nicht (kein
    /// Aufrufer von 0x952C im Overlay 0xF8; DOSBox FILE18 → FILE19 unverändert). Erst das Verlassen der Aufstellung
    /// (Datei 0x41506) schreibt sie aus der Aufstellung des Bundestrainers (0x952C mit Manager 5).
    /// </summary>
    [Fact]
    public void Friendly_KeepsGermanyRatings_LeavingLineupSetsThem()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        Assert.Equal(NationalTeams.Germany, coach.Nation);
        FillFormation(coach);
        var before = game.National.NationalRatings(NationalTeams.Germany);
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(52, home: true));
        Assert.Equal(before, game.National.NationalRatings(NationalTeams.Germany));

        game.National.OnNationalLineupLeft();
        var (defense, attack, _) = MatchEngine.LineupTeamValues(coach.Formation);
        Assert.NotEqual(before, game.National.NationalRatings(NationalTeams.Germany));
        Assert.Equal((defense.Condition, defense.Technique, attack.Condition, attack.Technique),
            game.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>[ORIGINAL] Das Freundschaftsspiel schreibt die Länderwerte nicht (A009), auch ohne eigene Aufstellung.</summary>
    [Fact]
    public void Friendly_WithoutFormation_KeepsGermanyRatings()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        Assert.Equal(0, game.National.NationalCoach!.Formation.Count);
        var before = game.National.NationalRatings(NationalTeams.Germany);
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(52, home: true));
        Assert.Equal(before, game.National.NationalRatings(NationalTeams.Germany));
    }

    private static void FillFormation(NationalCoach coach)
    {
        var keepers = coach.Rows.Where(p => p.Role == PlayerRole.Goalkeeper && p.Available).ToList();
        var defenders = coach.Rows.Where(p => p.Role == PlayerRole.Defender && p.Available).ToList();
        var forwards = coach.Rows.Where(p => p.Role == PlayerRole.Forward && p.Available).ToList();
        Assert.Equal(LineupResult.Assigned, coach.Assign(LineupSlot.Goalkeeper, keepers[0]));
        for (var b = 0; b < 3; b++)
        {
            for (var i = 0; i < 2 && b * 2 + i < defenders.Count; i++)
                Assert.Equal(LineupResult.Assigned, coach.Assign(LineupSlot.Defender(b, i), defenders[b * 2 + i]));
            for (var i = 0; i < 3 && b * 3 + i < forwards.Count; i++)
                Assert.Equal(LineupResult.Assigned, coach.Assign(LineupSlot.Forward(b, i), forwards[b * 3 + i]));
        }
    }

    /// <summary>
    /// R8W3I-01: [ORIGINAL] 0x37E2D/0x37E62 lädt den Spielstand einmal je Minute in lokale Variablen; 0x80CB
    /// (0x38011) und 0x939A (0x3805A/0x3806E) bekommen den Stand vor den Toren dieser Minute. Gegenbeispiel: 1:2 vor
    /// Minute 59, der Heimverein gleicht in der Minute aus – das Original nimmt den Torhüter trotzdem heraus
    /// (own + 1 == other mit dem alten Stand). Gesucht wird ein Seed mit Ausgleich in der Minute; bei ihm muss der
    /// Heimverein, wenn er die Seite x ist, den Torhüter herausnehmen.
    /// </summary>
    [Fact]
    public void ManagerMatch_ComputerModes_UseScoreBeforeMinute()
    {
        var pulled = 0;
        var equalized = 0;
        for (var seed = 0; seed < 4000 && pulled == 0; seed++)
        {
            var home = new LiveTeam { Defense = new(99, 99, 99), Attack = new(99, 99, 99), Energy = 90, Effort = 60 };
            var away = new LiveTeam { Defense = new(1, 1, 1), Attack = new(1, 1, 1), Energy = 90, Effort = 60 };
            var report = new MatchReport { HomeGoals = 1, AwayGoals = 2 };
            OriginalMinutes.PlayMinute(home, away, new MatchRules(ManagerMatch: true), 59, 60, report, OriginalRandom.FromSeed(seed));
            if (report.HomeGoals != 2 || report.AwayGoals != 2)
                continue;
            equalized++;
            if (home.GoaliePulled)
                pulled++;
        }
        Assert.True(equalized > 0, "kein Ausgleich in Minute 59 gefunden");
        Assert.True(pulled > 0, $"bei {equalized} Ausgleichen nie den Torhüter herausgenommen (Stand nach den Toren gelesen)");
    }

    /// <summary>
    /// R8W3I-02: [ORIGINAL] Nach dem Saisonende schreibt 0x4A9A1 Forderung und Laufzeit in den Kaderplatz, bevor
    /// 0x4A9B3 vergleicht – die Untergrenze „bisheriges Gehalt“ wirkt dann nicht (Vergleich mit sich selbst).
    /// </summary>
    [Fact]
    public void Demand_AfterSeason_HasNoFloor()
    {
        Assert.Equal(14_400, ContractRules.DemandThirds(9_000, 100, 100, 2, true, 27, 20_000));
        Assert.Equal(20_000, ContractRules.DemandThirds(9_000, 100, 100, 2, false, 27, 20_000));
    }

    /// <summary>
    /// R8W3I-02: Nach dem Saisonende gilt die eingegebene Laufzeit als bisherige (0x4A9A1 schreibt +0x0B), eine kürzere
    /// Laufzeit ist also nicht „kürzer“ (0x4AC75); ein Gehalt unter der Forderung lehnt 0x49A3B ohne Zufallszug ab
    /// (gleiche Laufzeit, weniger Gehalt). Vorher: <see cref="NegotiationResult.TooShort"/> bzw. Wurf über Accepts. Die
    /// gefüllte Forderung übernimmt „Mach' ich!“ in Drittel-DM.
    /// </summary>
    [Fact]
    public void Negotiate_AfterSeason_UsesWrittenDemandAndYears()
    {
        var game = TestGames.Create(3);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        LifecycleRegressionTests.FinishSeason(game);
        Assert.True(game.Transfers.AfterSeasonEnd);
        var players = club.Players.Where(p => p.Role == PlayerRole.Forward && Contracts.Availability(game, p) is null).Take(2).ToList();
        Assert.Equal(2, players.Count);

        var p = players[0];
        p.ContractYears = 3;
        var demand = Contracts.DemandAfterYears(game, manager, p, 2);
        Assert.NotNull(demand);
        // Forderung in Drittel-DM (0x4A9A1): das Feld hält sie ungeteilt, „Mach' ich!“ übernimmt sie unverändert.
        var demandThirds = ContractRules.DemandThirds(Contracts.ValueSalary(game, manager, p) * 3, game.Transfers.ContractTurnFactor,
            game.Transfers.ContractSeasonRemaining, 2, true, club.Players[3].Age, p.MonthlySalaryThirds);
        Assert.Equal(demandThirds / 3, demand);
        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, 2, demand!.Value, false, demandFilled: true));
        Assert.Equal(2, p.ContractYears);
        Assert.Equal(demandThirds, p.MonthlySalaryThirds);

        var q = players[1];
        q.ContractYears = 3;
        var demandQ = Contracts.DemandAfterYears(game, manager, q, 2)!.Value;
        var twin = OriginalRandom.FromState(game.OriginalRandom.Capture());
        Assert.Equal(NegotiationResult.NotInterested, Contracts.Negotiate(game, manager, q, 2, demandQ - 1, false, demandFilled: false));
        Assert.Equal(SquadSetup.Between(twin, 10, 18), q.NegotiationLock); // nur der Zug der Sperre (0x4AD3E)
    }

    /// <summary>
    /// R8W3I-12: [ORIGINAL] 0x4A81B–0x4A9A1 rechnet und schreibt Forderung und Laufzeit ohne Levelabfrage; erst
    /// 0x4A9DB (DGROUP 0xED8 = 0, Level 5) entscheidet, ob das Gehaltsfeld gefüllt wird. Nach dem Saisonende gilt also auch
    /// auf Level 5 die eingegebene Laufzeit als bisherige und die Forderung als bisheriges Gehalt. Gegenbeispiel:
    /// 3 Jahre und 2.300 DM, Eingabe 2 Jahre und 23.000 DM – ergab fälschlich „zu kurz“ auf Level 5.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void Negotiate_AfterSeason_WritesBackOnEveryLevel(int level)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = 2, Level = level });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        LifecycleRegressionTests.FinishSeason(game);
        Assert.True(game.Transfers.AfterSeasonEnd);
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && Contracts.Availability(game, x) is null);
        p.ContractYears = 3;
        p.MonthlySalary = 2_300;
        Assert.Equal(level >= 5, Contracts.DemandAfterYears(game, manager, p, 2) is null); // Feld nur bis Level 4 gefüllt
        // Mit dem schnellen Weg der Play-offs ohne Manager und dem anderen Zufallsverlauf liegt die Forderung auf Level 5
        // bei 23.041 DM (Level 3: 19.768 DM); ein Gebot von 23.000 DM fiel an den Zufallszug (0x4A9A1). Angenommen wird ein Gebot
        // von 99.900 DM sicher über ContractRules.Accepts (weit über der Forderung); der Zweig years == current && salary >=
        // currentSalary in Contracts.Decide ist dafür nicht nötig (KT-04: Eine Mutation dieses Zweigs bliebe grün).
        // Ohne Zurückschreiben der Laufzeit lautet das Ergebnis TooShort (PSW-03); geprüft wird also genau das
        // Zurückschreiben.
        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, 2, 99_900, false, demandFilled: false));
        Assert.Equal((2, 99_900), (p.ContractYears, p.MonthlySalary));
    }
}
