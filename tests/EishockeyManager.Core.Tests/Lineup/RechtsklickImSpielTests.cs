using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A678: Rechtsklick im Spiel ohne Art-Prüfung. [ORIGINAL] Art-Prüfung nur für die linke
/// Taste (Datei 0x40E63–0x40EB9), rechts im Spiel Aufstellweg 0x41273 (Datei 0x40F35–0x40F42) mit Rollengruppe 0x04180 (Datei
/// 0x412A1–0x412C2) und +0x15 nach der Zelle (Datei 0x41569–0x415AB). Beleg <c>tools/reverse-engineering/abgleich/a899_spiel.py</c>
/// (erster Abschnitt). Vorher (rot): alle Fälle mit fremder Art → <see cref="LineupResult.WrongRole"/> („Der darf da nicht rein !“).
/// </summary>
public class RechtsklickImSpielTests
{
    private static int s_nextId = 1_086_500;

    private static Player NewPlayer(PlayerRole role, string name)
    {
        var p = new Player { Name = name, Role = role }.With(condition: 70, technique: 70, form: 50, age: 25, contractYears: 2);
        typeof(Player).GetProperty(nameof(Player.Id))!.SetValue(p, Interlocked.Increment(ref s_nextId));
        return p;
    }

    /// <summary>2 Torhüter, 8 Verteidiger, 12 Stürmer; „A“ stellt drei Blöcke auf, Einstellung aus.</summary>
    private static Club NewClub(bool withGoalie = true)
    {
        var club = new Club { Index = 3, Name = "Test", Strength = 70 };
        for (var i = 0; i < 2; i++) club.WritablePlayers.Add(NewPlayer(PlayerRole.Goalkeeper, $"T{i}"));
        for (var i = 0; i < 8; i++) club.WritablePlayers.Add(NewPlayer(PlayerRole.Defender, $"V{i}"));
        for (var i = 0; i < 12; i++) club.WritablePlayers.Add(NewPlayer(PlayerRole.Forward, $"S{i}"));
        club.RenumberPlayers();
        club.AutoLineup();
        club.SetAutoLineupEnabled(false);
        if (!withGoalie)
            club.ClearLineupSlot(LineupSlot.Goalkeeper);
        return club;
    }

    private static Player Free(Club club, PlayerRole role) =>
        club.Players.First(p => p.Role == role && !club.Lineup.Contains(p));

    /// <summary>
    /// [ORIGINAL] „im Spiel rechts Verteidiger Tor leer: aufgestellt Reihe 4 Zelle 4“, +0x15 = 1 (Datei 0x41581–0x4158A). Reihe 1 hat
    /// zwei Verteidiger, das Remake führt ihn wie das Original nach dem Aufbau (Datei 0x40478) als dritten Abwehrspieler der Reihe 1
    /// (sechster Platz, Feldspieler im Tor A672); eingesetzt.
    /// </summary>
    [Fact]
    public void Verteidiger_InsFreieTor_PlusNull15Gleich1()
    {
        var club = NewClub(withGoalie: false);
        var defender = Free(club, PlayerRole.Defender);
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(defender, ref line, right: true));

        Assert.Equal(1, club.Lineup.PositionOf(defender));
        Assert.Same(defender, club.Lineup.GoalieStandIn);
        Assert.Null(club.Lineup.Goalkeeper);
        Assert.True(club.IsDressed(defender));
    }

    /// <summary>Ist in Reihe 1 ein Abwehrplatz frei, kommt der Verteidiger dorthin (+0x15 = 1, erste freie Zelle der Abwehrhälfte).</summary>
    [Fact]
    public void Verteidiger_InsFreieTor_ReiheEinsMitLuecke_Abwehrplatz()
    {
        var club = NewClub(withGoalie: false);
        club.ClearLineupSlotInMatch(LineupSlot.Defender(0, 1));
        var defender = Free(club, PlayerRole.Defender);
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(defender, ref line, right: true));

        Assert.Same(defender, club.Lineup[LineupSlot.Defender(0, 1)]);
        Assert.Equal(1, club.Lineup.PositionOf(defender));
    }

    /// <summary>[ORIGINAL] „im Spiel rechts Verteidiger Torhüter im Tor: Meldung ‚Kein Platz mehr !‘“.</summary>
    [Fact]
    public void Verteidiger_TorBelegt_KeinPlatz()
    {
        var club = NewClub();
        var defender = Free(club, PlayerRole.Defender);
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.NoRoom, club.ClickPlayerInMatch(defender, ref line, right: true));

        Assert.False(club.Lineup.Contains(defender));
    }

    /// <summary>
    /// Tor leer, der sechste Platz ist schon belegt (erster Verteidiger per Rechtsklick, Reihe 1 voll): ein zweiter
    /// Verteidiger bekommt „Kein / Platz mehr !“ und überschreibt den sechsten Feldspieler nicht ([APPROX] A1038).
    /// </summary>
    [Fact]
    public void Verteidiger_InsTor_SechsterPlatzBelegt_KeinPlatz()
    {
        var club = NewClub(withGoalie: false);
        var first = Free(club, PlayerRole.Defender);
        int? line = Lineup.GoalkeeperLine;
        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(first, ref line, right: true));
        Assert.Same(first, club.Lineup.GoalieStandIn);
        var second = Free(club, PlayerRole.Defender);
        line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.NoRoom, club.ClickPlayerInMatch(second, ref line, right: true));

        Assert.Same(first, club.Lineup.GoalieStandIn);
        Assert.False(club.Lineup.Contains(second));
    }

    /// <summary>
    /// Reihe 1 mit Lücke, der Verteidiger steht per Rechtsklick in der Torzelle des Gitters; ein Linksklick in Reihe 1
    /// öffnet Zelle 5 nicht (Datei 0x413C9–0x414B4: nur bei leerer Torzelle) – „Kein / Platz mehr !“.
    /// </summary>
    [Fact]
    public void Zelle5_TorzelleBelegt_OeffnetNicht()
    {
        var club = NewClub(withGoalie: false);
        club.ClearLineupSlotInMatch(LineupSlot.Defender(0, 1));
        var grid = LineupGrid.Build(club.Lineup);
        var defender = Free(club, PlayerRole.Defender);
        int? line = Lineup.GoalkeeperLine;
        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(defender, ref line, right: true, grid));
        Assert.True(grid.ShowsInGoal(club.Lineup, out _));
        var forward = Free(club, PlayerRole.Forward);
        line = 0;

        Assert.Equal(LineupResult.NoRoom, club.ClickPlayerInMatch(forward, ref line, right: false, grid));

        Assert.Null(club.Lineup.SixthSkater);
        Assert.False(grid.SixthOpen);
    }

    /// <summary>[ORIGINAL] „im Spiel rechts Stürmer Tor leer: nichts (kein Platz, keine Meldung)“ (Datei 0x412B6–0x412C2).</summary>
    [Fact]
    public void Stuermer_InsTor_StillNichts()
    {
        var club = NewClub(withGoalie: false);
        var forward = Free(club, PlayerRole.Forward);
        var before = club.Lineup.Players.ToList();
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.Unchanged, club.ClickPlayerInMatch(forward, ref line, right: true));

        Assert.Equal(before, club.Lineup.Players.ToList());
    }

    /// <summary>Linke Taste unverändert: „Der darf da nicht rein !“ für beide Richtungen (Datei 0x40E63–0x40EB9).</summary>
    [Fact]
    public void LinkeTaste_WeiterArtPruefung()
    {
        var club = NewClub(withGoalie: false);
        int? goal = Lineup.GoalkeeperLine;
        Assert.Equal(LineupResult.WrongRole, club.ClickPlayerInMatch(Free(club, PlayerRole.Defender), ref goal, right: false));
        club.ClearLineupSlotInMatch(LineupSlot.Defender(1, 0));
        int? two = 1;
        Assert.Equal(LineupResult.WrongRole, club.ClickPlayerInMatch(Free(club, PlayerRole.Goalkeeper), ref two, right: false));
    }

    /// <summary>
    /// [ORIGINAL] „Torhüter Reihe 2, Gitter leer: Reihe 1 Zelle 3, +0x15 = 0x02“: der Torhüter steht auf dem freien Abwehrplatz der
    /// Reihe 2 und spielt dort als Feldspieler (Spielrechnung <c>RechtsklickSpielrechnungTests</c> „tw-abwehr-2“).
    /// </summary>
    [Fact]
    public void Torhueter_InAbwehrReiheZwei_PlusNull15Gleich2()
    {
        var club = NewClub();
        club.ClearLineupSlotInMatch(LineupSlot.Defender(1, 0));
        var goalie = Free(club, PlayerRole.Goalkeeper);
        int? line = 1;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(goalie, ref line, right: true));

        Assert.Same(goalie, club.Lineup[LineupSlot.Defender(1, 0)]);
        Assert.Equal(2, club.Lineup.PositionOf(goalie));
        Assert.True(club.IsDressed(goalie));
    }

    /// <summary>[ORIGINAL] „Torhüter Reihe 1, Abwehr voll: Reihe 0 Zelle 0, +0x15 = 0x81“ – andere Hälfte der Reihe.</summary>
    [Fact]
    public void Torhueter_AbwehrVoll_Sturmzelle()
    {
        var club = NewClub();
        club.ClearLineupSlotInMatch(LineupSlot.Forward(0, 0));
        var goalie = Free(club, PlayerRole.Goalkeeper);
        int? line = 0;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(goalie, ref line, right: true));

        Assert.Same(goalie, club.Lineup[LineupSlot.Forward(0, 0)]);
        Assert.Equal(0x81, club.Lineup.PositionOf(goalie));
    }

    /// <summary>
    /// [ORIGINAL] „Torhüter Reihe 1, Reihe voll, Tor leer: Reihe 0 Zelle 5, +0x15 = 0x01“ (Datei 0x413C9–0x414B4 ohne Blick auf die
    /// Art): sechster Platz, in der Spielrechnung Torhüter (+0x15 = 1).
    /// </summary>
    [Fact]
    public void Torhueter_ReiheEinsVoll_TorLeer_SechsterPlatz()
    {
        var club = NewClub(withGoalie: false);
        var grid = LineupGrid.Build(club.Lineup);
        var goalie = Free(club, PlayerRole.Goalkeeper);
        int? line = 0;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(goalie, ref line, right: true, grid));

        Assert.Same(goalie, club.Lineup.SixthSkater);
        Assert.Equal(1, club.Lineup.PositionOf(goalie));
        Assert.True(grid.SixthOpen);
    }

    /// <summary>Reihe ganz voll und Torhüter im Tor: „Kein / Platz mehr !“ (Datei 0x414BC–0x414C6).</summary>
    [Fact]
    public void Torhueter_ReiheVoll_TorBelegt_KeinPlatz()
    {
        var club = NewClub();
        var goalie = Free(club, PlayerRole.Goalkeeper);
        int? line = 0;

        Assert.Equal(LineupResult.NoRoom, club.ClickPlayerInMatch(goalie, ref line, right: true));
    }

    /// <summary>
    /// Nationalteam: dieselbe Aufstellung 0x40364 (Kennwert DGROUP 0x2D6 + 5), also derselbe Weg. Verteidiger ins freie Tor → +0x15 = 1,
    /// Stürmer still nichts.
    /// </summary>
    [Fact]
    public void Nationalteam_GleicherWeg()
    {
        var game = GameModeTests.Create(5, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = Assert.IsType<NationalCoach>(game.National.NationalCoach);
        coach.AutoFormation();
        coach.ClearSlot(LineupSlot.Goalkeeper);
        // [ORIGINAL] Datei 0x41287: im Spiel nur Eingesetzte; wer vom Platz genommen wird, bleibt es.
        Player FromLine3(LineupSlot slot)
        {
            var player = coach.Formation[slot]!;
            coach.ClearSlotInMatch(slot);
            return player;
        }
        var defender = FromLine3(LineupSlot.Defender(2, 0));
        var forward = FromLine3(LineupSlot.Forward(2, 0));
        int? line = NationalCoach.GoalkeeperLine;

        Assert.Equal(LineupResult.Unchanged, coach.ClickPlayerInMatch(forward, ref line, right: true));
        Assert.Equal(LineupResult.Assigned, coach.ClickPlayerInMatch(defender, ref line, right: true));
        Assert.Equal(1, coach.Formation.PositionOf(defender));
        Assert.True(coach.IsDressed(defender));
    }

    /// <summary>
    /// Im laufenden Pokalspiel zählt der per Rechtsklick ins Tor Gestellte sofort ein Pokalspiel und steht in der Spielrechnung auf
    /// +0x15 = 1 (Datei 0x41581, 0x415B7–0x41622; FILE89 → FILE90: MAYR Pokal 0 → 1). Ohne Torhüter auf dem Eis.
    /// </summary>
    [Fact]
    public void ImPokalspiel_ZaehltSofort_UndSpieltMit()
    {
        const int managed = 2;
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M", Head = 0, ClubIndex = managed });
        var game = Core.NewGame.Create(TestGames.CreateDatabase(), setup, 5);
        var club = game.Clubs[managed];
        club.SetAutoLineupEnabled(false);
        club.ClearLineupSlot(LineupSlot.Goalkeeper);
        var defender = club.Players.First(p => p.Available && p.Role == PlayerRole.Defender && !club.Lineup.Contains(p));
        club.Dress(defender); // [ORIGINAL] Datei 0x41287: im Spiel lässt sich nur ein vorher Eingesetzter aufstellen
        Assert.True(club.IsDressed(defender));
        var league = club.League!.Value;
        var (home, away) = game.Cups.Schedules[league][0].Matches.First(m => m.Home == managed || m.Away == managed);
        var day = LiveMatchDay.Begin(game, [new LiveFixture(game.Clubs[home], game.Clubs[away], MatchCompetition.DebCup,
            KnockOut: false, OriginalRandom.FromSeed(7))]);
        for (var i = 0; i < 5; i++)
            day.Step();
        var team = day.MatchOf(managed)!.TeamOf(managed)!;
        var cupBefore = defender.CupGames;
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(defender, ref line, right: true));
        Assert.Equal(cupBefore + 1, defender.CupGames); // sofort nach dem Klick (Datei 0x415B7), nicht erst durch Apply
        LiveLineup.Apply(team, club);

        Assert.Equal(cupBefore + 1, defender.CupGames);
        var live = team.Squad!.Players.Single(p => ReferenceEquals(p.Player, defender));
        Assert.Equal(1, live.Position);
        Assert.True(live.Played);
        day.Finish();
        Assert.Equal(cupBefore + 1, defender.CupGames);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel mit einem Torhüter auf einem Abwehrplatz der Reihe 2 (+0x15 = 2, per
    /// Rechtsklick im Spiel). Passiv bleibt er dort, solange er einsatzfähig und im Kader ist; aktiv wird er je Schritt wieder
    /// hineingestellt. Jede Aufstellung bleibt widerspruchsfrei (kein Spieler doppelt, nur Spieler des Kaders), Sichern und Laden
    /// erhält die Plätze.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mehrsaison_TorhueterAufAbwehrplatz_BleibtWiderspruchsfrei(bool active)
    {
        var game = TestGames.Create(14);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        Assert.True(PlaceGoalieInLineTwo(club), "Torhüter nicht in Reihe 2 zu stellen");
        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                TestSeason.KeepSquad(game, manager, extendExpired: true);
                if (manager.Money < 2_000_000)
                    manager.SetMoney(2_000_000); // keine Entlassung im Testlauf
                if (active)
                    PlaceGoalieInLineTwo(club);
                game.Continue();
                var players = club.Lineup.Players.ToList();
                Assert.Equal(players.Count, players.Distinct().Count());
                Assert.All(players, p => Assert.Contains(p, club.Players));
            }
            var loaded = SaveGame.Load(SaveGame.Save(game)).Game!.Clubs[club.Index];
            Assert.Equal(club.Players.Select(club.Lineup.PositionOf), loaded.Players.Select(loaded.Lineup.PositionOf));
            game.Seasons.StartNextSeason();
        }
    }

    /// <summary>Automatik aus, Abwehrplatz 1 der Reihe 2 leeren, einen freien Torhüter per Rechtsklick im Spiel dorthin.</summary>
    private static bool PlaceGoalieInLineTwo(Club club)
    {
        club.SetAutoLineupEnabled(false);
        if (club.Lineup[LineupSlot.Defender(1, 0)] is { Role: PlayerRole.Goalkeeper })
            return true;
        if (club.Players.FirstOrDefault(p => p.Role == PlayerRole.Goalkeeper && p.Available && !club.Lineup.Contains(p)) is not { } goalie)
            return false;
        club.ClearLineupSlotInMatch(LineupSlot.Defender(1, 0));
        int? line = 1;
        return club.ClickPlayerInMatch(goalie, ref line, right: true) == LineupResult.Assigned
            && club.Lineup.PositionOf(goalie) == 2;
    }
}

/// <summary>
/// A678 mit Originaldaten: DOSBox Nr. 4, FILE89 → FILE90 (KÖLNER EC, Pokalspiel). [ORIGINAL] MAYR (Verteidiger, Platz 4) per
/// Rechtsklick ins Tor („TW 4“, Bild <c>file90_3</c>): Pokal 0 → 1, +0x15 0 → 1, „hat gespielt“ (<c>abgleich/a899_zaehler.py</c>).
/// </summary>
public class RechtsklickImSpielOriginalTests
{
    [GameDataFact]
    public void File89_MayrPerRechtsklickInsTor_PokalspielUndPlatzEins()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE89.HOK")));
        var game = GameState.ImportOriginal(save, ClubDatabase.Load(TestGameData.Load()), 4711);
        var club = game.Clubs.Single(c => c.Name == "KÖLNER EC");
        club.SetAutoLineupEnabled(false);
        var mayr = club.Players.Single(p => p.Name == "MAYR");
        var heiss = club.Players.Single(p => p.Name == "HEISS");
        Assert.Equal(0, club.Lineup.PositionOf(mayr));
        Assert.Equal(0, mayr.CupGames);
        Assert.Null(club.Lineup.Goalkeeper); // FILE89: Reihe 1 ohne Torhüter (Bild file89_3)
        club.Undress(heiss); // vor dem Spiel ausgesetzt (FILE90: HEISS +0x0A 1 → 0)
        var opponent = game.Clubs.First(c => c.Index != club.Index && c.League == club.League);
        var day = LiveMatchDay.Begin(game, [new LiveFixture(club, opponent, MatchCompetition.DebCup, KnockOut: true,
            OriginalRandom.FromSeed(7))]);
        day.Step();
        var team = day.MatchOf(club.Index)!.TeamOf(club.Index)!;
        int? line = Lineup.GoalkeeperLine;

        Assert.Equal(LineupResult.Assigned, club.ClickPlayerInMatch(mayr, ref line, right: true));
        LiveLineup.Apply(team, club);

        Assert.Equal(1, club.Lineup.PositionOf(mayr));
        Assert.Equal(1, mayr.CupGames);
        Assert.True(team.Squad!.Players.Single(p => ReferenceEquals(p.Player, mayr)).Played);
    }
}
