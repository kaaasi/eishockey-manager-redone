using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests.National;

/// <summary>
/// Modus „nur Weltkugel“ ab der zweiten Saison gegen den Verlauf des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file80-weltkugel/</c>): Der Saisonwechsel leert den WM-Kader, „Tag weiter“ wird mit weniger als
/// 10 Spielern abgewiesen, und jedes Laden bucht den Etat.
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
            if (session.Game.Phase == SeasonPhase.SeasonOver)
                session.Do(g => g.StartNextSeason());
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
        Assert.Empty(Import("TAG07.HOK").NationalCoach!.Squad);
        var session = new GameSession(Import("TAG06.HOK"));
        Assert.Equal(29, session.Game.NationalCoach!.Squad.Count);

        PlayToNextWorldCup(session);

        Assert.Equal(GameState.FirstWorldCupDay, session.Game.CurrentDay);
        Assert.Empty(session.Game.NationalCoach!.Squad);
        Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());
    }

    // ---- (2) „Tag weiter“ mit weniger als 10 Spielern -----------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] TAG07 laden, „Tag weiter“, sichern ergibt TAG08: Der Tag wird abgewiesen, nur der Etat des Ladens ist gebucht.
    /// Ebenso TAG08 → TAG09 und TAG09 → TAG10. Export des Remakes ohne abweichendes Feld.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG07.HOK", "TAG08.HOK")]
    [InlineData("TAG08.HOK", "TAG09.HOK")]
    [InlineData("TAG09.HOK", "TAG10.HOK")]
    public void LadenUndAbgewiesenerTag_FeldgleichZumOriginal(string from, string to)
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
        Assert.True(differences.Count == 0, string.Join("\n", differences.Take(20)));
    }

    /// <summary>[ORIGINAL] <c>cmp al,0xA</c> (Datei 0x454D6): 9 Spieler werden abgewiesen, 10 nicht; „auto“ füllt 29 Plätze.</summary>
    [GameDataFact]
    public void Abweisung_Grenze10_DanachLaeuftDerTag()
    {
        var session = new GameSession(Import("TAG07.HOK"));
        session.Do(g => g.AutoNominate());
        var coach = session.Game.NationalCoach!;
        Assert.Equal(29, coach.Squad.Count);
        while (coach.Squad.Count > 9)
            session.Game.ToggleNomination(coach.Squad[^1].Player);
        Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());

        session.Game.ToggleNomination(session.Game.NationalCandidates().First(c => !coach.Contains(c.Player)).Player);
        Assert.Equal(DayRequest.Accepted, session.RequestDay());
        var account = session.Game.NationalAccount;
        session.Continue();

        // AUTO08: Index 217 → 219 (Montag, 16.04.1995), Konto unverändert.
        Assert.Equal(GameState.FirstWorldCupDay + 2, session.Game.CurrentDay);
        Assert.Equal(account, session.Game.NationalAccount);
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
        session.Do(g => g.AutoNominate());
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

    // ---- (3) Etat beim Laden --------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Konto von Satz 5 (DGROUP 0xA055) nach dem Laden: gesicherter Stand + 1.500.000 Drittel-DM (Datei 0x43B09 →
    /// 0x554A6), gemessen für TAG07 (19.200.000) und TAG08 (20.700.000), sonst aus der Folge der Stände.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG00.HOK", 2_500_000)]
    [InlineData("TAG06.HOK", 5_500_000)]
    [InlineData("TAG07.HOK", 6_400_000)]
    [InlineData("TAG08.HOK", 6_900_000)]
    [InlineData("TAG09.HOK", 7_400_000)]
    public void Laden_BuchtDenEtat(string file, long account)
    {
        var saved = Import(file, resumeTurn: false);
        Assert.Equal(account - NationalCoach.FirstBudget, saved.NationalAccount); // Stand des HOK ohne den Weg des Ladens

        var game = Import(file);
        Assert.Equal(account, game.NationalAccount);
        Assert.Equal(new NationalBooking(game.Season, NationalBookingKind.Budget, NationalCoach.FirstBudget), game.NationalBookings[^1]);
        Assert.Equal(saved.NationalCoach!.Squad.Count, game.NationalCoach!.Squad.Count); // der Kader bleibt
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
        Assert.False(saved.WorldOnly);
        Assert.Equal(saved.NationalAccount, GameState.ImportOriginal(save, database, Seed).NationalAccount);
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
        game.Continue();
        Assert.False(game.WorldCupOptionBackup);
        game.SetWatchMode(game.Clubs[NationalTeams.Germany], evict: false, GameState.WatchOff);

        game.ReappointNationalCoachAfterLoad();

        Assert.True(game.WorldCupOptionBackup);
        Assert.True(game.Options.ShowWorldCup);
        Assert.Equal(GameState.WatchLive, game.Clubs[NationalTeams.Germany].WatchMode);
        Assert.Equal(2, game.NationalBookings.Count(b => b.Kind == NationalBookingKind.Budget));
    }

    /// <summary>Der Rückfallpunkt der Session lädt einen Spielstand, ist aber kein Laden des Spielers: kein Etat.</summary>
    [Fact]
    public void Ruecksprung_BuchtKeinenEtat()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Continue();
        var session = new GameSession(game);
        Assert.Throws<InvalidOperationException>(() => session.Do(_ => throw new InvalidOperationException("Abbruch")));
        Assert.Equal(1, session.Rollbacks);
        Assert.Equal(NationalCoach.FirstBudget, session.Game.NationalAccount);
    }

    // ---- Mehrsaisonprobe --------------------------------------------------------------------------------------------

    /// <summary>
    /// Vier Saisonwechsel im Modus 1 über die Session: jede Saison beginnt mit leerem Kader und abgewiesenem Tag, nach „auto“ läuft
    /// die WM; je Saison genau ein Etat. <paramref name="reload"/>: dazu je Saison einmal laden, das bucht den Etat ein zweites Mal.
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
            Assert.Equal(GameState.FirstWorldCupDay, game.CurrentDay);
            Assert.Empty(game.NationalCoach!.Squad);
            var budget = game.NationalBudget;
            Assert.Equal(budget, game.NationalBookings[^1].Amount);
            if (reload)
            {
                session.Replace(SaveGame.Load(SaveGame.Save(game)).Game!);
                session.Do(g => g.ReappointNationalCoachAfterLoad());
                Assert.Equal([budget, budget], session.Game.NationalBookings.TakeLast(2).Select(b => b.Amount));
            }
            Assert.Equal(DayRequest.WorldCupSquadTooSmall, session.RequestDay());
            Assert.Throws<InvalidOperationException>(() => session.Continue());

            session.Do(g => g.AutoNominate());
            Assert.Equal((reload ? 2 : 1) * (change + 1),
                session.Game.NationalBookings.Count(b => b.Kind == NationalBookingKind.Budget));
            if (change < 4)
                PlayToNextWorldCup(session);
        }
        Assert.Equal(4, session.Game.History.Count);
        Assert.Equal(session.Game.NationalAccount, session.Game.NationalBookings.Sum(b => b.Amount));
    }
}
