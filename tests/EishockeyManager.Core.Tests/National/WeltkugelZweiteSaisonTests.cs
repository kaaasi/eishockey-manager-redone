using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests.National;

/// <summary>
/// Modus „nur Weltkugel“ ab der zweiten Saison gegen den Verlauf des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file80-weltkugel/</c>): Der Saisonwechsel leert den WM-Kader, „Tag weiter“ wird mit weniger als
/// 10 Spielern abgewiesen. Der Etat wird genau einmal je Ernennung gebucht, anders als im Original nicht bei jedem Laden.
/// </summary>
public sealed class WeltkugelZweiteSaisonTests
{
    /// <summary><c>time(0)</c> von 09/10/1993 08:00:12 auf 16 Bit (Startuhr der Verläufe + 2 s).</summary>
    private const int Seed = 0x6C4C;

    private static OriginalSaveGame Read(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(TransferOriginalTests.OriginalSave("verlauf/file80-weltkugel/" + file)));

    private static GameState Import(string file, bool resumeTurn = true) =>
        GameState.ImportOriginal(Read(file), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn);

    /// <summary>Spielt über die Session bis nach dem nächsten Saisonwechsel und dem Sprung zum ersten WM-Tag.</summary>
    private static void PlayToNextWorldCup(GameSession session)
    {
        var season = session.Game.Season;
        for (var guard = 0; session.Game.Season == season; guard++)
        {
            Assert.True(guard < 50, "Saisonwechsel nicht erreicht");
            if (session.Game.Seasons.Phase == SeasonPhase.SeasonOver)
                session.Do(g => g.Seasons.StartNextSeason());
            else
                session.Continue();
        }
        session.Continue(); // Sprung zum ersten WM-Tag, Ernennung (Datei 0x54CEE–0x54D38)
    }

    // ---- (1) Saisonwechsel leert den WM-Kader ------------------------------------------------------------------

    /// <summary>[ORIGINAL] TAG06 (28.04.1994) hat 29 Plätze in Satz 5, TAG07 (14.04.1995) keinen.</summary>
    [GameDataFact]
    public void Saisonwechsel_LeertDenWmKader_WieTag06NachTag07()
    {
        Assert.Empty(Import("TAG07.HOK").National.NationalCoach!.Squad);
        var session = new GameSession(Import("TAG06.HOK"));
        Assert.Equal(29, session.Game.National.NationalCoach!.Squad.Count);

        PlayToNextWorldCup(session);

        Assert.Equal(NationalModule.FirstWorldCupDay, session.Game.Seasons.CurrentDay);
        Assert.Empty(session.Game.National.NationalCoach!.Squad);
        Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());
    }

    // ---- (2) „Tag weiter“ mit weniger als 10 Spielern -----------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] TAG07 laden, „Tag weiter“, sichern ergibt TAG08: Der Tag wird abgewiesen, nur der Etat des Ladens ist gebucht.
    /// Ebenso TAG08 → TAG09 und TAG09 → TAG10. [ABWEICHUNG] Das Remake bucht den Etat beim Laden nicht
    /// (<see cref="NationalModule.ReappointNationalCoachAfterLoad"/>): Das Konto von Satz 5 liegt um genau einen Etat (1.500.000 Drittel-DM)
    /// unter dem Original. Ausgenommen ist nur dieses Feld, alle übrigen sind gleich.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG07.HOK", "TAG08.HOK")]
    [InlineData("TAG08.HOK", "TAG09.HOK")]
    [InlineData("TAG09.HOK", "TAG10.HOK")]
    public void LadenUndAbgewiesenerTag_FeldgleichBisAufDenEtat(string from, string to)
    {
        var session = new GameSession(Import(from));
        var state = session.Game.OriginalRandom.Capture();
        var menu = session.Game;
        menu.OnMainMenu(menu.ActiveManager, isReturn: false);

        Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());
        Assert.Throws<InvalidOperationException>(() => session.Continue());
        Assert.Throws<InvalidOperationException>(() => session.StartLive());

        Assert.Same(menu, session.Game);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(state, session.Game.OriginalRandom.Capture());
        var original = File.ReadAllBytes(TransferOriginalTests.OriginalSave("verlauf/file80-weltkugel/" + to));
        var export = OriginalExport.Export(session.Game, OriginalExportTests.RawDatabase());
        var differences = HokDiff.Compare(original, OriginalSaveGame.Read(original), export, OriginalSaveGame.Read(export));
        var account = Assert.Single(differences, d => d.Block == "965B" && d.Record == OriginalImport.NationalRecord);
        Assert.Equal("Konto (Drittel-DM)", account.Field?.Name);
        Assert.Equal(3 * NationalCoach.FirstBudget, BitConverter.ToInt32(account.A) - BitConverter.ToInt32(account.B));
        Assert.True(differences.Count == 1, string.Join("\n", differences.Take(20)));
    }

    /// <summary>[ORIGINAL] <c>cmp al,0xA</c> (Datei 0x454D6): 9 Spieler werden abgewiesen, 10 nicht; „auto“ füllt 29 Plätze.</summary>
    [GameDataFact]
    public void Abweisung_Grenze10_DanachLaeuftDerTag()
    {
        var session = new GameSession(Import("TAG07.HOK"));
        session.Do(g => g.National.AutoNominate());
        var coach = session.Game.National.NationalCoach!;
        Assert.Equal(29, coach.Squad.Count);
        while (coach.Squad.Count > 9)
            session.Game.National.ToggleNomination(coach.Squad[^1].Player);
        Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());

        session.Game.National.ToggleNomination(session.Game.National.NationalCandidates().First(c => !coach.Contains(c.Player)).Player);
        Assert.Equal(DayRequest.Accepted, session.RequestDay());
        var account = session.Game.National.NationalAccount;
        session.Continue();

        // AUTO08: Index 217 → 219 (Montag, 16.04.1995), Konto unverändert.
        Assert.Equal(NationalModule.FirstWorldCupDay + 2, session.Game.Seasons.CurrentDay);
        Assert.Equal(account, session.Game.National.NationalAccount);
    }

    /// <summary>
    /// [ORIGINAL] „auto“ nach dem Laden von TAG07 (Datei 0x3CC01, Summe Pool +0x15–0x17) ergibt den WM-Kader von AUTO08: dieselben
    /// Poolplätze in derselben Folge mit den Stärken des Pools (Datei 0x42EC3–0x42F06), auch bei Spielern aus dem Kader von Manager 0,
    /// deren Kaderplatz vom Pool abweicht. Ausgenommen PURVES (Poolplatz 110): Der Import hält ihn nach dem Namen der Datenbank für
    /// einen Ausländer, Pool +0x13 ist im Stand 0; das Remake rückt dafür am Ende einen Spieler nach.
    /// </summary>
    [GameDataFact]
    public void Auto_KaderWieImOriginal()
    {
        var session = new GameSession(Import("TAG07.HOK"));
        session.Do(g => g.National.AutoNominate());
        var export = OriginalSaveGame.Read(OriginalExport.Export(session.Game, OriginalExportTests.RawDatabase()));

        const int purves = 110;
        var original = Squad(Read("zweite-saison/auto/AUTO08.HOK"));
        Assert.Contains(original, s => s.Pool == purves);
        var expected = original.Where(s => s.Pool != purves).ToList();
        Assert.Equal(expected, Squad(export).Take(expected.Count));

        static List<(int Pool, int Condition, int Technique)> Squad(OriginalSaveGame save) =>
            Enumerable.Range(0, NationalCoach.MaxSquad).Select(i =>
            {
                var slot = save.Block("5DC3").AsSpan(5 * 0x618 + i * 0x34, 0x34);
                return ((int)slot[0x0F], (int)slot[0x10], (int)slot[0x11]);
            }).ToList();
    }

    // ---- (3) Etat genau einmal je Ernennung ------------------------------------------------------------------------

    private static int Budgets(GameState game) => game.National.NationalBookings.Count(b => b.Kind == NationalBookingKind.Budget);

    /// <summary>Laden eines Remake-Spielstands wie im Dialog „Laden“ (<c>SaveLoadScreen</c>).</summary>
    private static GameState Reload(GameState game)
    {
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        loaded.National.ReappointNationalCoachAfterLoad();
        return loaded;
    }

    private static GameState Reimport(GameState game, Action<OriginalSaveGame>? change = null)
    {
        var save = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        change?.Invoke(save);
        return GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed);
    }

    /// <summary>
    /// [ABWEICHUNG] Der Import übernimmt das Konto von Satz 5 (DGROUP 0xA055), wie es gesichert ist; das Original schreibt bei jedem
    /// Laden 1.500.000 Drittel-DM gut (Datei 0x43B09 → 0x554A6, gemessen für TAG07 und TAG08). Mehrmals exportieren und importieren
    /// ändert das Konto nicht.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG00.HOK", 2_000_000)]
    [InlineData("TAG06.HOK", 5_000_000)]
    [InlineData("TAG07.HOK", 5_900_000)]
    [InlineData("TAG08.HOK", 6_400_000)]
    [InlineData("TAG09.HOK", 6_900_000)]
    public void HokMehrmalsImportieren_KontoUnveraendert(string file, long account)
    {
        var saved = Import(file, resumeTurn: false);
        Assert.Equal(account, saved.National.NationalAccount);

        var game = Import(file);
        for (var load = 0; load < 3; load++)
        {
            Assert.Equal(account, game.National.NationalAccount);
            Assert.Equal(0, Budgets(game));
            Assert.Equal(saved.National.NationalCoach!.Squad.Count, game.National.NationalCoach!.Squad.Count); // der Kader bleibt
            game = Reimport(game);
        }
        Assert.Equal(account, game.National.NationalAccount);
    }

    /// <summary>[ABWEICHUNG] Speichern und Laden eines Remake-Spielstands ändert das Nationalkonto nicht, auch nicht mehrmals.</summary>
    [Fact]
    public void EmsMehrmalsLaden_KontoUnveraendert()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        Assert.Equal(1, Budgets(game)); // die Ernennung selbst bucht
        for (var load = 0; load < 3; load++)
        {
            game = Reload(game);
            Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
            Assert.Equal(1, Budgets(game));
        }
    }

    /// <summary>
    /// Modus 1, gesichert vor dem Sprung zum ersten WM-Tag: Die Ernennung steht im geladenen Stand noch aus und bucht den Etat danach
    /// genau einmal.
    /// </summary>
    [Fact]
    public void Ems_VorDerErnennungGesichert_BuchtDanachEinmal()
    {
        var game = Reload(Reload(GameModeTests.Create(7, false, true, 2)));
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(0, game.National.NationalAccount);

        game.Seasons.Continue();

        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        Assert.Equal(1, Budgets(Reload(game)));
    }

    /// <summary>[ORIGINAL] Nur der Modus 1 läuft beim Laden über die Ernennung (Datei 0x54CEE–0x54CF3): Modus 4 bucht nichts.</summary>
    [GameDataTheory]
    [InlineData("FILE22.HOK")]
    [InlineData("FILE52.HOK")]
    public void Laden_AndereModi_OhneEtat(string file)
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(TransferOriginalTests.OriginalSave(file)));
        var database = ClubDatabase.Parse(OriginalExportTests.RawDatabase());
        var saved = GameState.ImportOriginal(save, database, Seed, resumeTurn: false);
        Assert.False(saved.National.WorldOnly);
        Assert.Equal(saved.National.NationalAccount, GameState.ImportOriginal(save, database, Seed).National.NationalAccount);
    }

    /// <summary>Modus 4 im Menü des Markierungstags (14. April), Manager 1 ist nach dem 13. April zum Bundestrainer ernannt.</summary>
    private static GameState MarkerDayWithCoach()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 8 });
        setup.Managers.Add(new ManagerSetup { Name = "B", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Parse(OriginalExportTests.RawDatabase()), setup, 3);
        ManagedSquads.PlayAtTopStrength(game, 1);
        NationalCoachMode4Tests.PlayToClubSeasonEnd(game);
        Assert.NotNull(game.National.NationalCoach); // Vorbedingung: ein Managerverein unter den ersten fünf
        Assert.Equal(1, Budgets(game));
        return game;
    }

    /// <summary>
    /// Modus 4, Laden am Markierungstag nach der Ernennung: Weder der Remake-Spielstand noch der HOK (Tageswechsel des Ladens,
    /// <see cref="GameState.LoadCounterOffset"/>) buchen den Etat erneut, auch nicht nach dem folgenden „Tag weiter“.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Markierungstag_NachDerErnennungGeladen_KeinZweiterEtat(bool hok)
    {
        var game = MarkerDayWithCoach();
        for (var load = 0; load < 2; load++)
            game = hok ? Reimport(game) : Reload(game);
        Assert.Equal(hok ? 2 : 0, game.LoadCounterOffset);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);

        PlayPastMarkerDay(game);

        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
    }

    /// <summary>
    /// Modus 4, HOK im Menü des Markierungstags: [ORIGINAL] Die Ernennung folgt erst nach dem Menü (Datei 0x55374–0x554CA), der
    /// gesicherte Stand hat noch keinen Bundestrainer (Vereinssatz Deutschlands +0x16) und keinen Etat. Nach dem Laden wird er genau
    /// einmal gebucht, auch wenn der Stand danach noch einmal geladen wird. Der Stand ist aus einem Export hergestellt, weil in den
    /// Originalständen dieses Tags kein Managerverein unter den ersten fünf steht.
    /// </summary>
    [GameDataFact]
    public void Markierungstag_VorDerErnennungGesichert_BuchtDanachEinmal()
    {
        var game = Reimport(MarkerDayWithCoach(), save =>
        {
            save.Block("far:9657")[save.Block("06AC")[0] * OriginalSaveGame.ClubRecordLength + 0x16] = 0;
            save.Block("965B").AsSpan(OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength + 0x18F, 4).Clear();
        });
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(0, game.National.NationalAccount);
        game = Reload(game);

        PlayPastMarkerDay(game);

        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(1, Budgets(game));
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        game = Reload(game);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
    }

    private static void PlayPastMarkerDay(GameState game)
    {
        for (var guard = 0; game.Seasons.CurrentDay <= SeasonCalendar.ClubSeasonEnd + 1; guard++)
        {
            Assert.True(guard < 20, "Markierungstag nicht verlassen");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Seasons.Continue();
        }
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x5541F/0x55457/0x5545F: Die erneute Ernennung sichert den schon eingeschalteten Schalter „WM-Spiele“ (nach
    /// der WM bleibt er an) und markiert Deutschland wieder zum Zusehen.
    /// </summary>
    [Fact]
    public void Laden_ErneuteErnennung_SchalterUndMarkierung()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Options.ShowWorldCup = false;
        game.Seasons.Continue();
        Assert.False(game.WorldCupOptionBackup);
        game.SetWatchMode(game.Clubs[NationalTeams.Germany], evict: false, GameState.WatchOff);

        game.National.ReappointNationalCoachAfterLoad();

        Assert.True(game.WorldCupOptionBackup);
        Assert.True(game.Options.ShowWorldCup);
        Assert.Equal(GameState.WatchLive, game.Clubs[NationalTeams.Germany].WatchMode);
        Assert.Equal(1, Budgets(game)); // [ABWEICHUNG] kein zweiter Etat
    }

    /// <summary>Der Rückfallpunkt der Session lädt einen Spielstand, ist aber kein Laden des Spielers: kein Etat.</summary>
    [Fact]
    public void Ruecksprung_BuchtKeinenEtat()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        var session = new GameSession(game);
        Assert.Throws<InvalidOperationException>(() => session.Do(_ => throw new InvalidOperationException("Abbruch")));
        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(NationalCoach.FirstBudget, session.Game.National.NationalAccount);
    }

    // ---- Mehrsaisonprobe --------------------------------------------------------------------------------------------

    /// <summary>
    /// Vier Saisonwechsel im Modus 1 über die Session: jede Saison beginnt mit leerem Kader und abgewiesenem Tag, nach „auto“ läuft
    /// die WM; je Saison genau ein Etat. <paramref name="reload"/>: dazu je Saison zweimal laden, das bucht nichts.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_MitAuto(bool reload)
    {
        var session = new GameSession(GameModeTests.Create(11, false, true, 2));
        session.Continue();
        for (var change = 0; change <= 4; change++)
        {
            var game = session.Game;
            Assert.Equal(NationalModule.FirstWorldCupDay, game.Seasons.CurrentDay);
            Assert.Empty(game.National.NationalCoach!.Squad);
            var budget = game.National.NationalBudget;
            Assert.Equal(budget, game.National.NationalBookings[^1].Amount);
            if (reload)
            {
                var account = game.National.NationalAccount;
                session.Replace(Reload(Reload(game)));
                Assert.Equal(account, session.Game.National.NationalAccount);
            }
            Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());
            Assert.Throws<InvalidOperationException>(() => session.Continue());

            session.Do(g => g.National.AutoNominate());
            Assert.Equal(change + 1, Budgets(session.Game));
            if (change < 4)
                PlayToNextWorldCup(session);
        }
        Assert.Equal(4, session.Game.Seasons.History.Count);
        Assert.Equal(session.Game.National.NationalAccount, session.Game.National.NationalBookings.Sum(b => b.Amount));
    }
}
