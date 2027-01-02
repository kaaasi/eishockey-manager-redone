using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielmodus der Spielvorbereitung (DGROUP 0xD0B9) und der Modus „nur Weltkugel“.
/// Befund vorher: Das Remake deutete den linken Knopf als „DEB-Pokal an/aus“; ohne Fahne lief die Liga weiter,
/// einen Bundestrainer gab es nur über einen Testaufruf.
/// </summary>
public class GameModeTests
{
    internal static GameState Create(int seed, bool flag, bool globe, params int[] clubs)
    {
        var setup = new GameSetup();
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = club, StartLeague = NewGame.DatabaseLeague(club) ?? League.Oberliga });
        if (setup.ClubCompetitions != flag)
            Assert.True(setup.ToggleClubCompetitions());
        if (setup.EuropeAndWorldCup != globe)
            Assert.True(setup.ToggleEuropeAndWorldCup());
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>
    /// Fingerabdruck einer Partie über mehrere Saisons: Titel, Kontostände, Zustand der Zufallsquellen.
    /// Dient als Referenzwert für den Modus 4.
    /// </summary>
    internal static string Fingerprint(GameState game, int seasons, Action<GameState>? eachDay = null)
    {
        var parts = new List<string>();
        for (var s = 0; s < seasons; s++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                eachDay?.Invoke(game);
                game.Continue();
            }
            var record = game.Seasons.History[^1];
            parts.Add(string.Join(",", record.Titles.OrderBy(t => t.Key).Select(t => $"{t.Key}={t.Value}")));
            parts.Add(string.Join(",", game.Managers.Select(m => m.Money)));
            if (game.Seasons.Phase == SeasonPhase.GameOver)
                break;
            game.Seasons.StartNextSeason();
        }
        parts.Add($"R{game.OriginalRandom.Next()}"); // CupRandom entfällt
        return string.Join("|", parts);
    }

    // ---- (1) Spielmodus aus der Spielvorbereitung ------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Datei 0x29838 ff.: Bits der Knöpfe (Bit 0 Fahne, Bit 1 Weltkugel) → DGROUP 0xD0B9:
    /// 1 → 2, 3 → 4, 2 → 1; 0 → 0 (ohne Modus nimmt „Los jetzt!“ keinen Klick an, Datei 0x295DF).
    /// </summary>
    [Theory]
    [InlineData(true, true, 3, GameMode.Full)]
    [InlineData(true, false, 1, GameMode.ClubOnly)]
    [InlineData(false, true, 2, GameMode.WorldOnly)]
    public void Mode_FromButtons_LikeOriginal(bool flag, bool globe, int bits, GameMode mode)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        if (!flag) Assert.True(setup.ToggleClubCompetitions());
        if (!globe) Assert.True(setup.ToggleEuropeAndWorldCup());
        Assert.Equal(bits, setup.ModeBits);
        Assert.Equal(mode, setup.Mode);
        Assert.Equal((byte)(bits switch { 1 => 2, 2 => 1, _ => 4 }), (byte)setup.Mode!.Value);
        Assert.True(setup.CanStart);
    }

    [Fact]
    public void Mode_Defaults_BothButtons_Mode4()
    {
        var setup = new GameSetup();
        Assert.Equal(3, setup.ModeBits); // [ORIGINAL] Datei 0x28191: Vorgabe 3
        Assert.Equal(GameMode.Full, setup.Mode);
    }

    [Fact]
    public void Mode_NoButton_CannotStart()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        setup.ToggleClubCompetitions();
        setup.ToggleEuropeAndWorldCup();
        Assert.Equal(0, setup.ModeBits);
        Assert.Null(setup.Mode);
        Assert.False(setup.CanStart);
    }

    /// <summary>[ORIGINAL] Datei 0x28717 ff.: Die Fahne lässt sich nur mit höchstens einem Manager umschalten.</summary>
    [Fact]
    public void Flag_LockedWithSeveralManagers()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1 });
        Assert.False(setup.ToggleClubCompetitions());
        Assert.True(setup.ClubCompetitions);
        Assert.True(setup.ToggleEuropeAndWorldCup());
        Assert.False(setup.EuropeAndWorldCup);
    }

    /// <summary>[ORIGINAL] Der Europapokal gehört zur Vereinssaison (Fahne), nur die WM hängt an der Weltkugel.</summary>
    [Theory]
    [InlineData(true, true, true, true, true)]
    [InlineData(true, false, true, true, false)]
    [InlineData(false, true, false, false, true)]
    public void Competitions_FollowMode(bool flag, bool globe, bool deb, bool europe, bool world)
    {
        var game = Create(3, flag, globe, 2);
        Assert.Equal(deb, game.Cups.DebCup is not null);
        Assert.Equal(europe, game.Cups.EuropeanCup is not null);
        Assert.Equal(world, game.Cups.WorldCup is not null);
    }

    // ---- (2) Modus „nur Weltkugel“: Saison über Continue() ohne Liga und Vereinsbuchungen ------------------

    /// <summary>
    /// Regressionstest (vor dem Fix rot): [ORIGINAL] Datei 0x54CEE ff. – im Modus 1 springt der Tageszähler ohne
    /// Tagesverarbeitung bis zum ersten Termin mit Ereignis 0x10 (WM), Manager 0 wird Bundestrainer
    /// (DGROUP 0xD0BA, Etat 0x554A6). Keine Liga, keine Buchungen des Vereins; die WM läuft vollständig.
    /// </summary>
    [Fact]
    public void WorldOnly_SeasonRunsThroughWorldCup_WithoutLeagueOrClubBookings()
    {
        var game = Create(7, false, true, 2);
        var manager = game.Managers[0];
        var money = manager.Money;
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(0, game.CurrentDay);

        // Erstes „und tschüß“: Sprung zum ersten WM-Termin, Ernennung, Halt vor dem ersten Spiel.
        var first = game.Continue();
        var firstWorldCupDay = SeasonCalendar.DaysOf(DayEvents.WorldCup)[0];
        Assert.Equal(firstWorldCupDay, game.CurrentDay);
        Assert.DoesNotContain(first, s => s is MatchesStep);
        var coach = Assert.IsType<NationalCoach>(game.National.NationalCoach);
        Assert.Equal(0, coach.Manager);
        Assert.Equal(NationalTeams.Germany, coach.Nation);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        Assert.Empty(game.Cups.WorldCup!.Matches);

        // Kader wählen und die WM durchspielen: Halt an jedem Spieltag Deutschlands.
        game.National.AutoNominate();
        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 50, "Saisonende nicht erreicht");
            steps.AddRange(game.Continue());
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        var wmDays = steps.OfType<MatchesStep>().Where(s => s.Competition == Competition.WorldCup).Select(s => s.Day).ToList();
        Assert.Equal(SeasonCalendar.DaysOf(DayEvents.WorldCup), wmDays);
        Assert.True(steps.OfType<MatchesStep>().Where(s => s.Competition == Competition.WorldCup)
            .Take(WorldCup.GroupDates).All(s => s.ManagerInvolved), "Deutschland spielt in jeder Gruppenrunde");
        Assert.DoesNotContain(steps, s => s is MatchesStep { Competition: not Competition.WorldCup });
        Assert.Equal(12, game.Cups.WorldCup.Ranking.Count);

        // Keine Liga, keine Vereinsbuchungen, kein Ligarückblick.
        Assert.Equal(0, game.Cups.PlayedMatchDays);
        Assert.Empty(game.Cups.Results);
        Assert.Equal(money, manager.Money);
        Assert.Equal(0, game.Finance(manager).Book.CurrentTotal);
        var record = game.Seasons.History[^1];
        Assert.Empty(record.Managers);
        // A163: Der Oberliga-Austausch läuft auch im Modus 1 (Datei 0x56238), sonst kein Auf- und Abstieg.
        Assert.Equal(2, record.LeftOberliga.Count);
        Assert.Empty(record.PromotedInto[League.Bundesliga]);
        Assert.Empty(record.PromotedInto[League.ZweiteLiga]);
        Assert.True(record.Titles.ContainsKey(Title.WorldChampion));
        Assert.False(record.Titles.ContainsKey(Title.GermanChampion));
    }

    /// <summary>
    /// Mehrsaisonprobe Modus 1, 4 Saisonwechsel, passiver und aktiver Bundestrainer: Ernennung in jeder Saison,
    /// Nationalkonto = Summe seiner Buchungen, Vereinskonto nur über das Finanzbuch (Tagesabschluss von Satz 0 wie im Original,
    /// <see cref="ClubAccountProbe"/>), Etat aus dem WM-Platz der Vorsaison.
    /// </summary>
    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 7)]
    [InlineData(true, 19)]
    public void WorldOnly_MultiSeason_AppointedEachSeason_NationalAccountIsSumOfBookings(bool active, int seed)
    {
        var game = Create(seed, false, true, 5);
        var account = new ClubAccountProbe(game, game.Managers[0]);
        var expectedBudget = NationalCoach.FirstBudget;
        for (var change = 0; change <= 4; change++)
        {
            Assert.Null(game.National.NationalCoach);
            game.Continue();
            Assert.NotNull(game.National.NationalCoach);
            Assert.Equal(change + 1, game.National.NationalBookings.Count(b => b.Kind == NationalBookingKind.Budget));
            Assert.Equal(expectedBudget, game.National.NationalBookings.Last(b => b.Kind == NationalBookingKind.Budget).Amount);
            if (active)
            {
                game.National.AutoNominate();
                for (var opponent = NationalTeams.First; opponent <= NationalTeams.Last; opponent++)
                    if (opponent != NationalTeams.Germany)
                        game.National.PlayFriendly(opponent, home: opponent % 2 == 0);
                Assert.NotEmpty(game.National.NationalCoach!.Friendlies);
            }
            while (game.Seasons.Phase == SeasonPhase.Running)
                game.Continue();
            Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Sum(b => b.Amount));
            account.SeasonEnd();
            Assert.Equal(0, game.Cups.PlayedMatchDays);
            expectedBudget = NationalCoach.BudgetFor(game.Cups.WorldCup!.Ranking.ToList().IndexOf(NationalTeams.Germany) + 1);
            if (change < 4)
            {
                game.Seasons.StartNextSeason();
                account.SeasonStart();
            }
        }
        Assert.Equal(5, game.Seasons.History.Count);
        if (active)
            Assert.Contains(game.National.NationalBookings, b => b.Kind == NationalBookingKind.Friendly);
        else
            Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Where(b => b.Kind == NationalBookingKind.Budget).Sum(b => b.Amount));
    }

    // ---- (3) Referenzwerte im Modus 4 unverändert ----------------------------------------------------------

    /// <summary>
    /// Interner Abdruck des Spielverlaufs im Modus 4 (kein Originalsollwert): Titel, Kontostände und Zufallszustand je Saison über vier
    /// Saisonwechsel, passiver Manager 0 (Verein 2) und Manager 1 (Verein 30, nimmt Vertragsangebote an). Er ändert sich mit jeder
    /// Regel, die Spielrechnung, Geld oder Zufallsverbrauch berührt; ein neuer Wert braucht eine Begründung im PR.
    /// Manager 0 bleibt mit <see cref="TestSquadKeeper.KeepPlayable"/> und mindestens 1 Mio. DM im Amt und spielfähig, sonst prüft
    /// die Probe Strafen statt Geld und Spielverlauf.
    /// </summary>
    [Fact]
    public void Mode4_ReferenceValues_Unchanged()
    {
        var game = Create(11, true, true, 2, 30);
        var print = Fingerprint(game, 5, g =>
        {
            TestSquadKeeper.KeepPlayable(g, g.Managers[0]); // siehe Kommentar oben
            // Sommerpause wie im Original: Mit den Monatsabschlüssen der Sommerpause rutscht der passive
            // Manager 0 (Bundesliga, ohne Werbung) sonst tief ins Minus (sonst Entlassung in Saison 2); die Probe hält sein Konto
            // bei mindestens 1 Mio. DM (ohne Buchung), der Abdruck enthält es weiter.
            g.Managers[0].SetMoney(Math.Max(g.Managers[0].Money, 1_000_000));
            ActiveSecondManager(g);
            // Vorbedingung der Probe ausdrücklich: Manager 0 bleibt im Amt und spielfähig (sonst taugt sie nicht als Geldprobe).
            Assert.False(g.Managers[0].Dismissed, $"Manager 0 entlassen ({g.Season}, Tag {g.CurrentDay})");
            Assert.False(g.Finances.IsShortHanded(g.Clubs[g.Managers[0].ClubIndex]), $"Manager 0 nicht spielfähig ({g.Season}, Tag {g.CurrentDay})");
        });
        Assert.Equal(Mode4Reference, print);
    }

    // Hängt unter anderem an der Zugfolge des Saisonwechsels (0x26F20 je Manager, neue Namen 0x5ACA0, Umverteilung 0x07C7E nach den
    // Auslosungen, Datei 0x5645D–0x56661), an den Vereinssätzen der Auslosung (Datei 0x343C9) und der Poolverteilung (0x07EF1) und am neuen
    // Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22), an Schütze und Vorlage je Penaltyschuss eines Managervereins
    // (0x541D9, Datei 0x5406C–0x54083), an der Werbebewertung des Spielstarts (Datei 0x54CC2), am gesperrten Meisterplatz (Datei 0x29CCC), an
    // der WM-Schleife ohne Züge der Vereinsmanager (Datei 0x55731 → 0x55570), an der Verhandlung mit leeren Feldern (0x4A1DB) und an der
    // Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8) samt den Vereinsfeldern 0x18–0x1D, die das Verlassen
    // der Aufstellung neu schreibt (Datei 0x4151A), am Bieter beim unaufgeforderten Angebot (Datei 0x07A81) und an der Neuzählung in 0x952C (Datei 0x9567): Nach einem Spiel mit
    // herausgenommenem Torhüter beginnt ein Managerverein nicht mehr mit Abwehrreihe 3.
    // Dazu: Play-offs und Aufstiegsrunden in einer Minutenschleife (Datei 0x31A3C) ohne Züge bei der Auslosung der Aufstiegsrunden
    // (0x30427), Torhüterwert ohne Gegentore ([ABWEICHUNG], PlayerValueRule), Ernennung und
    // Würfe Deutschlands nach den Menüs des 13. April (Datei 0x553A2). Alle Paarungen eines Termins mit Managerverein oder Bundestrainer Minute für
    // Minute (Datei 0x36FEA–0x37028), beide Europapokalgruppen in einer Schleife (Datei 0x31404–0x314B1).
    internal const string Mode4Reference =
        "WorldChampion=57,CupWinner=0,GermanChampion=0,EuropeanCupWinner=2|1000000,400000|WorldChampion=52,CupWinner=0,GermanChampion=0,EuropeanCupWinner=0|2497360,400000|WorldChampion=55,CupWinner=16,GermanChampion=0,EuropeanCupWinner=0|1672802,400000|WorldChampion=54,CupWinner=12,GermanChampion=12,EuropeanCupWinner=0|1926834,500000|WorldChampion=54,CupWinner=12,GermanChampion=14,EuropeanCupWinner=12|2623277,500000|R8330";

    /// <summary>Aktiver Manager (wie in den Mehrsaisonproben der): verlängert jeden angebotenen Vertrag.</summary>
    internal static void ActiveSecondManager(GameState game)
    {
        var club = game.Clubs[game.Managers[1].ClubIndex];
        foreach (var p in club.Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1))
            Contracts.Negotiate(game, game.Managers[1], p, 0, 0, false, demandFilled: false);
    }
}

/// <summary> ↔ speichern: Spielmodus und Nationalbuch im Spielstand (Schema 3).</summary>
public class GameModeSaveGameTests
{
    [Fact]
    public void WorldOnly_RoundTrip_KeepsModeCoachAndBookings()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Continue();
        game.National.AutoNominate();
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(52, home: true));
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes).Game!;
        Assert.Equal(GameMode.WorldOnly, loaded.National.Mode);
        Assert.Equal(game.National.NationalBookings, loaded.National.NationalBookings);
        Assert.Equal(game.National.NationalAccount, loaded.National.NationalBookings.Sum(b => b.Amount));
        Assert.Equal(bytes, SaveGame.Save(loaded));
    }
}
