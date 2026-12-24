using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.National;

/// <summary>
/// „Spieler in WM-Kader“ gegen die Poolsätze der Originalstände (Referenz-Repo <c>original/spielstaende/</c>): Liste (Datei
/// 0x3C5C9–0x3C81B), „auto“ (Datei 0x3CA06, 0x3CC01) und Klick (Datei 0x3C928–0x3C9C0). Die Erwartung kommt aus den Bytes des
/// Stands, nicht aus dem Import.
/// </summary>
public sealed class WmKandidatenlisteTests
{
    /// <summary>Letzter Poolplatz der Liste und von „auto“ (Datei 0x3C5C9 <c>cmp …,0xB3</c>, 0x3CCDB <c>cmp …,0xB4</c>).</summary>
    private const int LastSlot = 0xB3;

    private static OriginalSaveGame Read(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(TransferOriginalTests.OriginalSave(file)));

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), seed: 1, resumeTurn: false);

    /// <summary>Alle vom Original geschriebenen Stände, gleiche Dateien einmal (ohne Exporte des Remakes und den beschädigten KAPUTT).</summary>
    private static List<string> OriginalSaves()
    {
        var root = Path.GetDirectoryName(TransferOriginalTests.OriginalSave("FILE01.HOK"))!;
        return Directory.EnumerateFiles(root, "*.HOK", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Where(f => !f.Contains("remake-") && !f.StartsWith("EXPORT", StringComparison.Ordinal) && f != "KAPUTT.HOK")
            .Order(StringComparer.Ordinal)
            .DistinctBy(f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(root, f)))))
            .ToList();
    }

    private static byte[] Entry(OriginalSaveGame save, int index) =>
        save.Block("far:8253").AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength).ToArray();

    private static Dictionary<Player, int> PoolIndex(GameState game) =>
        game.Transfers.TransferMarket.Pool.ToDictionary(s => s.Player, s => s.Index, ReferenceEqualityComparer.Instance as IEqualityComparer<Player>);

    /// <summary>Kader nach „auto“: je Art 3/10/16-mal der Beste der Plätze 1 … 0xB3 mit striktem Vergleich, ohne Pool +0x13 ≠ 0.</summary>
    private static List<(int Pool, int Condition, int Technique, int Form)> AutoSquad(OriginalSaveGame save)
    {
        var taken = new HashSet<int>();
        var squad = new List<(int, int, int, int)>();
        int[] count = [3, 10, 16]; // DGROUP 0x4EDE
        for (var role = 0; role < count.Length; role++)
            for (var n = 0; n < count[role]; n++)
            {
                var (best, sum) = (0, 0);
                for (var i = 1; i <= LastSlot; i++)
                {
                    var e = Entry(save, i);
                    var value = e[0x15] + e[0x16] + e[0x17];
                    if (e[0x13] == 0 && (e[0x18] == 0 ? 0 : e[0x18] < 50 ? 1 : 2) == role && !taken.Contains(i) && value > sum)
                        (best, sum) = (i, value);
                }
                taken.Add(best);
                var b = Entry(save, best);
                squad.Add((best, b[0x15], b[0x16], b[0x17]));
            }
        return squad;
    }

    /// <summary>
    /// [ORIGINAL] Liste und „auto“ an allen Originalständen: Poolplätze 1 … 0xB3 in Folge mit Ausländerkennung (+0x13), Kondition,
    /// Technik, Form (+0x15–0x17) und Länderspielen (+0x19); „auto“ ergibt dieselben Plätze in derselben Folge.
    /// </summary>
    [GameDataFact]
    public void ListeUndAuto_AnAllenOriginalstaenden_WieDiePoolsaetze()
    {
        var files = OriginalSaves();
        Assert.True(files.Count >= 114, $"nur {files.Count} Stände");
        var wrong = new List<string>();
        foreach (var file in files)
        {
            var save = Read(file);
            var game = Import(save);
            var index = PoolIndex(game);
            var expected = Enumerable.Range(1, LastSlot).Select(i => (Pool: i, E: Entry(save, i)))
                .Select(x => (x.Pool, x.E[0x13] != 0, (int)x.E[0x15], (int)x.E[0x16], (int)x.E[0x17], (int)x.E[0x19])).ToList();
            var list = game.National.NationalSquadList().Select(c =>
            {
                var (condition, technique, form) = NationalModule.NationalListValues(c.Player);
                return (index.GetValueOrDefault(c.Player), c.Player.IsForeigner, condition, technique, form, c.Player.Caps);
            }).ToList();
            if (!expected.SequenceEqual(list))
                wrong.Add($"{file}: Liste, zuerst {expected.Zip(list).FirstOrDefault(x => x.First != x.Second)} ({expected.Count}/{list.Count} Zeilen)");

            if (game.National.NationalCoach is null)
                game.National.AppointNationalCoach(game.Managers[0]);
            game.National.AutoNominate();
            var squad = game.National.NationalCoach!.Squad
                .Select(m => (index.GetValueOrDefault(m.Source), m.Player.Condition, m.Player.Technique, m.Player.Form)).ToList();
            if (!AutoSquad(save).SequenceEqual(squad))
                wrong.Add($"{file}: auto");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} Abweichungen an {files.Count} Ständen:\n" + string.Join("\n", wrong));
    }

    /// <summary>
    /// [ORIGINAL] TAG07: FÜRBACHER (Poolplatz 4, +0x13 = 1) steht in der Liste, der Klick nimmt ihn nicht auf und „auto“ übergeht ihn
    /// (Bilder <c>wmkader_vorher</c>, <c>wmkader_auto</c>). PURVES (Poolplatz 110) ist in der Datenbank Ausländer, im Stand nicht: Er
    /// lässt sich aufnehmen.
    /// </summary>
    [GameDataFact]
    public void Klick_AuslaenderNachPoolsatz_NichtNachDatenbankname()
    {
        var game = Import(Read("verlauf/file80-weltkugel/TAG07.HOK"));
        var coach = game.National.NationalCoach!;
        var slots = game.Transfers.TransferMarket.Pool.ToDictionary(s => s.Index, s => s.Player);
        Assert.Equal("FÜRBACHER", slots[4].Name);
        Assert.Contains(game.National.NationalSquadList(), c => c.Player == slots[4]);
        Assert.DoesNotContain(game.National.NationalCandidates(), c => c.Player == slots[4]);
        Assert.Equal(NominationResult.Foreigner, game.National.ToggleNomination(slots[4]));
        Assert.Empty(coach.Squad);

        Assert.Equal("PURVES", slots[110].Name);
        Assert.Equal(NominationResult.Added, game.National.ToggleNomination(slots[110]));
    }

    /// <summary>[ORIGINAL] Nationalspieler der Poolplätze 0xB4 … 199 stehen auch im Managerkader nicht zur Wahl.</summary>
    [GameDataTheory]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE77.HOK")]
    public void Auto_OhnePoolplaetzeAb180(string file)
    {
        var game = Import(Read(file));
        if (game.National.NationalCoach is null)
            game.National.AppointNationalCoach(game.Managers[0]);
        var index = PoolIndex(game);
        // Voraussetzung: Ein Managerkader hat einen solchen Spieler, der kein Ausländer ist.
        Assert.Contains(game.Managers.SelectMany(m => game.Clubs[m.ClubIndex].Players),
            p => index.TryGetValue(p, out var i) && i > LastSlot && !p.IsForeigner);
        game.National.AutoNominate();
        Assert.DoesNotContain(game.National.NationalCoach!.Squad, m => index.TryGetValue(m.Source, out var i) && i > LastSlot);
        Assert.DoesNotContain(game.National.NationalSquadList(), c => index.TryGetValue(c.Player, out var i) && i > LastSlot);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x8676–0x8737: Ein WM-Termin zählt Pool +0x19 aller 29 Spieler des WM-Kaders um eins hoch (TAG07 → AUTO08), nicht
    /// nur der aufgestellten. Vorher: Import 0, Export unverändert.
    /// </summary>
    [GameDataFact]
    public void Laenderspiele_WmTermin_WieAuto08()
    {
        var before = Read("verlauf/file80-weltkugel/TAG07.HOK");
        var session = new GameSession(Import(before));
        session.Do(g => g.National.AutoNominate());
        session.Continue();
        var after = Read("verlauf/file80-weltkugel/zweite-saison/auto/AUTO08.HOK");
        var export = OriginalSaveGame.Read(OriginalExport.Export(session.Game, OriginalExportTests.RawDatabase()));
        Assert.Equal(29, Enumerable.Range(1, 199).Count(i => Entry(after, i)[0x19] == Entry(before, i)[0x19] + 1));
        Assert.Equal(Enumerable.Range(1, 199).Select(i => (i, Entry(after, i)[0x19])),
            Enumerable.Range(1, 199).Select(i => (i, Entry(export, i)[0x19])));
        Assert.All(session.Game.National.NationalCoach!.Squad, m => Assert.Equal(m.Source.Caps, m.Player.Caps));
    }

    private static HashSet<string> DatabaseForeigners() =>
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()).Clubs.SelectMany(c => c.Players).Where(p => p.IsForeigner).Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// [ORIGINAL] Spielstart 0x5AF50: Ausländer sind nur Spieler vom Datenbankplatz des Managervereins; freie Plätze stehen auf 0, auch
    /// mit dem Namen eines Ausländers (FILE01).
    /// </summary>
    [GameDataFact]
    public void Spielstart_AuslaenderNurImManagerkader()
    {
        var names = DatabaseForeigners();
        var save = Read("FILE01.HOK");
        Assert.All(Enumerable.Range(1, 199).Select(i => Entry(save, i)).Where(e => e[0x1A] >= 4), e => Assert.Equal(0, e[0x13]));
        Assert.Contains(Enumerable.Range(1, 199).Select(i => Entry(save, i)), e => e[0x1A] < 4 && e[0x13] != 0);

        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5);
        var pool = game.Transfers.TransferMarket.Pool;
        Assert.Contains(pool, s => s.Owner != PoolOwner.Taken && names.Contains(s.Player.Name)); // sonst prüft die Probe nichts
        Assert.DoesNotContain(pool, s => s.Owner != PoolOwner.Taken && s.Player.IsForeigner);
        Assert.Contains(pool, s => s.Owner == PoolOwner.Taken && s.Player.IsForeigner);
    }

    /// <summary>
    /// [ORIGINAL] Spielstart 0x5AF50: Ein gezogener Name auf einem leeren Kaderplatz (Datei 0x5B1AB) bringt das Ausländer-Byte nicht mit,
    /// auch nicht im Managerkader. Am ersten Saisonwechsel danach bekommen die freien Plätze das Byte ihres Namens (Datei 0x5AED6).
    /// </summary>
    [GameDataFact]
    public void Spielstart_GezogeneNamenOhneKennung_ErsterSaisonwechselMitKennung()
    {
        var names = DatabaseForeigners();
        var database = ClubDatabase.Load(TestGameData.Load());
        GameState Start(int seed)
        {
            var setup = new GameSetup();
            Assert.True(setup.ToggleClubCompetitions()); // Modus „nur Weltkugel“
            setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
            return NewGame.Create(database, setup, seed);
        }

        var drawn = 0;
        for (var seed = 1; seed <= 30; seed++)
        {
            var game = Start(seed);
            var club = game.Clubs[game.Managers[0].ClubIndex];
            var own = database[ClubIdentity.Of(database, club)].Players.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var p in club.Players.Where(p => names.Contains(p.Name)))
            {
                Assert.Equal(own.Contains(p.Name), p.IsForeigner);
                drawn += own.Contains(p.Name) ? 0 : 1;
            }
        }
        Assert.True(drawn > 0, "kein gezogener Ausländername im Managerkader");

        var next = Start(1);
        for (var step = 0; next.Seasons.Phase != SeasonPhase.SeasonOver; step++)
        {
            Assert.True(step < 400, "Saisonende nicht erreicht");
            next.Continue();
        }
        next.Seasons.StartNextSeason();
        var free = next.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).ToList();
        Assert.Contains(free, s => s.Player.IsForeigner);
        Assert.All(free, s => Assert.Equal(names.Contains(s.Player.Name), s.Player.IsForeigner));
    }

    /// <summary>
    /// [ORIGINAL] Saisonwechsel 0x5ACA0: Danach trägt jeder freie Platz das Ausländer-Byte seines Namens (FILE78, TAG07), Managerplätze
    /// behalten ihres. Vier Wechsel im Modus „nur Weltkugel“ und in der Liga, mit Sichern und Laden dazwischen.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE77.HOK")]
    [InlineData("verlauf/file80-weltkugel/TAG06.HOK")]
    public void Saisonwechsel_FreiePlaetzeNachDatenbank(string file)
    {
        var names = DatabaseForeigners();
        var game = Import(Read(file));
        Assert.Contains(game.Transfers.TransferMarket.Pool, s => s.Owner == PoolOwner.Free && names.Contains(s.Player.Name) && !s.Player.IsForeigner);
        for (var change = 0; change < 4; change++)
        {
            var kept = game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Taken).ToDictionary(s => s.Player.Id, s => s.Player.IsForeigner);
            var season = game.Season;
            for (var step = 0; game.Season == season; step++)
            {
                Assert.True(step < 400, "Saisonwechsel nicht erreicht");
                if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                    game.Seasons.StartNextSeason();
                else
                    game.Continue();
            }
            var pool = game.Transfers.TransferMarket.Pool;
            Assert.Contains(pool, s => s.Owner == PoolOwner.Free && s.Player.IsForeigner);
            Assert.All(pool.Where(s => s.Owner == PoolOwner.Free), s => Assert.Equal(names.Contains(s.Player.Name), s.Player.IsForeigner));
            Assert.All(pool.Where(s => s.Owner == PoolOwner.Taken && kept.ContainsKey(s.Player.Id)),
                s => Assert.Equal(kept[s.Player.Id], s.Player.IsForeigner));
            game = SaveGame.Load(SaveGame.Save(game)).Game!;
        }
    }
}
