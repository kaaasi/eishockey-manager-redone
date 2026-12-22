using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Import eines Original-Spielstands <c>*.HOK</c>. Grundlage ist die Feldkarte
/// in <c>docs/formate/spielstand-original.md</c> (Abschnitt „Feldkarte Remake-Spielstand ↔ HOK“), deren Grundregeln 1–6 hier
/// umgesetzt sind.
/// <para>
/// Ablauf (<see cref="GameState.ImportOriginal"/>): (1) Spielstart wie <see cref="NewGame.Create"/>, aber mit Ligen, Satzfolge,
/// Spielplan und Managervereinen aus dem HOK (kein Platztausch, keine Startmischung); (2) Nachspielen der Zeitleiste bis zum
/// Tag des HOK mit den Ligaergebnissen des Originals (DGROUP 0xA0CB) statt der Spielberechnung; (3) Übernahme der belegten
/// Felder (Kader der Managervereine, Teamwerte, Konto, Stadion, Bank, Optionen …).
/// </para>
/// <para>
/// [APPROX] Was das HOK nicht oder nicht belegt führt (Feldkarte Status N/U) und was der Import noch nicht übernimmt
/// (Übernommen werden Börse, Werbung, Training, Taktik, Serien, Darlehen in <c>OriginalImport.ManagerAreas.cs</c>, <c>.Finance.cs</c>,
/// <c>.Tactics.cs</c> und <c>.Records.cs</c>, Pool und
/// Markt, Nationalkader und Nachrichten in <c>OriginalImport.Market.cs</c>, <c>.National.cs</c>, <c>.Messages.cs</c>,
/// Pokale und WM in <c>OriginalImport.Cups.cs</c>), ergibt sich aus dem Nachspielen: es ist
/// ein gültiger Remake-Zustand am selben Tag, aber nicht der des Originals. Zufall aus neuer Saat (Regel 6).
/// </para>
/// </summary>
public static partial class OriginalImport
{
    /// <summary>Länge des Vereinsnamens im Vereinssatz (far:9657 + 0x00). [ORIGINAL] Beleg FILE05–FILE29.</summary>
    public const int ClubNameLength = 0x16;

    /// <summary>Plätze je Ligaabschnitt im Ergebnisblock 0xA0CB: 44 Spieltage × 6 Paarungen × 2 Tore.</summary>
    public const int ResultsPerLeague = 0x210;

    /// <summary>Liest und importiert eine Datei. Prüfsummenfehler brechen nicht ab (Hinweis wie „Der kleine Mogelguru“:).</summary>
    public static GameState Load(string path, ClubDatabase database, int seed) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(path)), database, seed);

    /// <summary>
    /// Regel 1: Satzplatz 0–149 → Datenbankindex über den Vereinsnamen. Im Modus „nur Weltkugel“ trägt der Satz des
    /// Managervereins den Namen des Landes (FILE11); er bekommt den einzigen Datenbanknamen, der im Satzbestand fehlt.
    /// </summary>
    /// <exception cref="InvalidDataException">Name unbekannt oder mehrdeutig.</exception>
    public static int[] ClubIndices(OriginalSaveGame save, ClubDatabase database)
    {
        var records = save.Block("far:9657");
        var names = Enumerable.Range(0, ClubDatabase.TotalClubs).Select(slot => ClubName(records, slot)).ToArray();
        var byName = database.Clubs.ToDictionary(c => c.Name, c => c.Index);
        var map = new int[names.Length];
        var used = new HashSet<int>();
        var managerSlots = Enumerable.Range(0, save.Block("0386")[0])
            .Select(m => (int)save.Block("965B")[m * OriginalSaveGame.ManagerRecordLength + 0x14]).ToHashSet();
        var open = new List<int>();
        for (var slot = 0; slot < names.Length; slot++)
        {
            if (!byName.TryGetValue(names[slot], out var index))
                throw new InvalidDataException($"Vereinssatz {slot} „{names[slot]}“ ist kein Datenbankverein.");
            if (used.Add(index))
                map[slot] = index;
            else
                open.Add(slot);
        }
        if (open.Count == 0)
            return map;
        // „nur Weltkugel“: genau ein Satz doppelt (der Managerverein heißt wie das Land), genau ein Name fehlt.
        var missing = database.Clubs.Select(c => c.Index).Where(i => !used.Contains(i)).ToList();
        if (open.Count != 1 || missing.Count != 1)
            throw new InvalidDataException($"Vereinssätze nicht eindeutig: {open.Count} doppelt, {missing.Count} fehlend.");
        var duplicate = open[0];
        var twin = Array.IndexOf(names, names[duplicate]);
        var managerSlot = managerSlots.Contains(duplicate) ? duplicate : managerSlots.Contains(twin) ? twin : -1;
        if (managerSlot < 0)
            throw new InvalidDataException($"Doppelter Vereinsname „{names[duplicate]}“ gehört keinem Managerverein.");
        var nationSlot = managerSlot == duplicate ? twin : duplicate;
        map[nationSlot] = byName[names[duplicate]];
        map[managerSlot] = missing[0];
        return map;
    }

    /// <summary>Name eines Vereinssatzes (bis zum ersten Nullbyte).</summary>
    public static string ClubName(ReadOnlySpan<byte> records, int slot)
    {
        var raw = records.Slice(slot * OriginalSaveGame.ClubRecordLength, ClubNameLength);
        var end = raw.IndexOf((byte)0);
        return GameText.Decode(end < 0 ? raw : raw[..end]);
    }

    /// <summary>
    /// Regel 5: Remake-Tag = Tageszähler DGROUP 0x3B7 − 1 (10. September = Zähler 1 = Tag 0). Ein nach dem Laden eines
    /// Markierungstag-Stands gesicherter Stand (<see cref="MarkerDayLoadOffset"/> ≥ 2) steht im Remake am Tag des Index (216), der
    /// Zähler läuft ihm voraus.
    /// </summary>
    public static int Day(OriginalSaveGame save) => Counter(save) - 1 - Math.Max(0, MarkerDayLoadOffset(save) - 1);

    private static int Counter(OriginalSaveGame save) => BinaryPrimitives.ReadInt32LittleEndian(save.Block("03B7"));

    /// <summary>
    /// Im Menü des Markierungstags gesichert (Tagesindex DGROUP 0xA969 = Zähler 0x3B7 − 1, sonst gleich)? [ORIGINAL] Der Tageswechsel
    /// 0x55204 läuft dort vor dem Menü 0x55350, der Index zählt erst danach (Datei 0x553A2); FILE22, FILE44 und FILE84A (14.04.1994; FILE84A = FILE44 gepatcht, Zähler unverändert): 217/216.
    /// Nach dem Laden läuft dieser Tageswechsel erneut (GameState.LoadQuirk.cs). Unterstützt ist der 13. April (Markierung 255 am
    /// Ende der Vereinssaison); einen anderen Stand dieser Art lehnt der Import ab. Stände, die nach dem Laden eines solchen Stands
    /// gesichert sind (FILE84, FILE84B), zählen hier nicht mit (<see cref="MarkerDayLoadOffset"/> ≥ 2).
    /// </summary>
    public static bool SavedOnMarkerDay(OriginalSaveGame save) => MarkerDayLoadOffset(save) == 1;

    /// <summary>
    /// Ladeversatz des Tageszählers nach dem Laden (<c>GameState.LoadCounterOffset</c>): Zähler 0x3B7 − Tagesindex 0xA969, wenn der
    /// Index auf dem Markierungstag 216 (13. April, Markierung 255) steht und der Zähler ihm vorausläuft; sonst 0 (Zähler = Index).
    /// [ORIGINAL] 1: im Menü des Markierungstags gesichert (FILE22, FILE44, FILE84A: 217/216, siehe <see cref="SavedOnMarkerDay"/>).
    /// 2: nach dem Laden eines solchen Stands gesichert (FILE84, FILE84B: 15.04., 218/216) – der Index
    /// bleibt 216 und trägt die Markierung, beim Laden läuft der Tageswechsel 0x55204 also erneut (Datei 0x54D41 → 0x55073): Zähler
    /// 219, Saisonende „Montag, 1. Mai 1994“ (Bild <c>original/spielstaende/bilder/file85_02.png</c>). [APPROX] Ab 3 (Stand nach
    /// zweimaligem Laden, z. B. Export eines importierten FILE84) folgt der Versatz derselben Regel, ohne eigenen Originalstand;
    /// begrenzt auf Zähler &lt; 233 (Saisonende, Datei 0x26F55).
    /// </summary>
    public static int MarkerDayLoadOffset(OriginalSaveGame save)
    {
        var counter = Counter(save);
        var index = BinaryPrimitives.ReadInt16LittleEndian(save.Block("A969"));
        if (index >= counter)
            return 0;
        var offset = counter - index;
        if (index == SeasonCalendar.ClubSeasonEnd + 1 && counter < GameState.SeasonEndCounter)
            return offset;
        if (offset == 1)
            throw new InvalidDataException($"Tagesindex {index} (DGROUP 0xA969) vor Zähler {counter} außerhalb des 13. April.");
        return 0; // wie bisher: Index zwei oder mehr zurück außerhalb des Markierungstags ohne Versatz
    }

    /// <summary>Regel 5: Saison = 1993 + Saisonzähler DGROUP 0x3BD.</summary>
    public static int Season(OriginalSaveGame save) =>
        GameState.FirstSeason + BinaryPrimitives.ReadInt16LittleEndian(save.Block("03BD"));

    /// <summary>
    /// Ligaergebnis aus DGROUP 0xA0CB + 0x210 · Liga + 12 · (Spieltag − 1) + 2 · Paarung: Heimtore, Gasttore. [ORIGINAL]
    /// Ergebnis eintragen Datei 0x50B45 (Paarungen 0x5D7B aus 0x4E7C7); an FILE05 gegen die Tabellensätze 0x825A geprüft
    /// (OriginalImportTests).
    /// </summary>
    public static (int Home, int Away) LeagueResult(OriginalSaveGame save, League league, int matchDay, int pair)
    {
        var block = save.Block("A0CB");
        var offset = ResultsPerLeague * (int)league + 12 * (matchDay - 1) + 2 * pair;
        return (block[offset], block[offset + 1]);
    }

    /// <summary>Nächster Ligaspieltag der Liga (DGROUP 0x7A9 + Liga, 1-basiert).</summary>
    public static int NextMatchDay(OriginalSaveGame save, League league) => save.Block("07A9")[(int)league];

    /// <summary>Spielmodus DGROUP 0xD0B9 (1 nur Weltkugel, 2 nur Fahne, 4 beide).</summary>
    public static GameMode Mode(OriginalSaveGame save) => (GameMode)save.Block("D0B9")[0];
}

public sealed partial class GameState
{
    /// <summary>
    /// Baut aus einem Original-Spielstand einen gültigen Spielstand des Remakes (siehe <see cref="OriginalImport"/>).
    /// </summary>
    /// <param name="seed"><c>time(0)</c> beim Programmstart (<see cref="OriginalClock"/>): Startwert der Original-Ströme wie beim Laden
    /// im Original (<see cref="OriginalRandom.StartProgram"/>) und Saat der Kaderquelle (Regel 6: das HOK führt keinen
    /// Generatorzustand).</param>
    /// <param name="resumeTurn">Wiedereintritt in den Managerzug wie im Original (<see cref="ResumeTurnAfterLoad"/>: Wurf des
    /// Listenwechsels und Faktor der Gehaltsforderung) bzw. Tageswechsel nach dem Laden eines im Menü des Markierungstags gesicherten
    /// Stands (<see cref="ReopenMarkerDayAfterLoad"/>). <c>false</c> liefert den Stand des HOK ohne diese Züge – für Rundreisen
    /// und Feldvergleiche, die den gesicherten Stand selbst prüfen.</param>
    public static GameState ImportOriginal(OriginalSaveGame save, ClubDatabase database, int seed, bool resumeTurn = true)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(database);
        var clubOf = OriginalImport.ClubIndices(save, database);
        var managerCount = save.Block("0386")[0];
        if (managerCount is < 1 or > GameSetup.MaxManagers)
            throw new InvalidDataException($"Zahl der Manager {managerCount} (DGROUP 0x386) ungültig.");

        var game = CreateImported(save, database, clubOf, managerCount, seed);
        var loaded = game.OriginalRandom.Capture();
        game.ReplayTo(save);
        game.ApplyOriginal(save, clubOf, database, resumeTurn);
        // [ORIGINAL] Zustand beider Ströme wie nach dem Laden im Original (Startpfad, Lader zieht nicht); das Nachspielen bis zum
        // Tag des HOK ist ein Hilfsmittel des Imports und verbraucht im Original nichts.
        game.OriginalRandom.Restore(loaded);
        if (OriginalImport.MarkerDayLoadOffset(save) is var saved and > 1)
            game.KeepSavedLoadOffset(saved); // Zähler des HOK (GameState.LoadQuirk.cs)
        if (!resumeTurn)
            return game;
        if (OriginalImport.MarkerDayLoadOffset(save) is var offset and > 0)
        {
            game.ReopenMarkerDayAfterLoad(offset); // wie im Original (Ladeeigenheit, GameState.LoadQuirk.cs)
            game.DropAutoLineupResidue(managersOnly: true);
            // [ORIGINAL] Datei 0x55332–0x55350: Menü 0x44E22(0xFF) für den gesicherten Manager am Zug; sein Funktionsanfang zieht
            // den Faktor (Datei 0x44E3F) ohne Bedingung.
            using (Draws.Scope(DrawScopes.MainMenu))
                game.DrawContractTurnFactor();
        }
        else
            game.ResumeTurnAfterLoad();
        return game;
    }

    /// <summary>
    /// Wiedereintritt in den Managerzug des gesicherten Tags nach dem Laden. [ORIGINAL] Der Lader 0x437D5 ruft die Tagesfunktion
    /// 0x54C9F mit dem Rückgabewert 1 von 0x28165 (Datei 0x43B09); bei Ereignisbyte e ∉ {0, 0xFF} (9 zählt wie 0, Datei
    /// 0x54D41–0x54D65) beginnt die Managerschleife Datei 0x54E3F beim gesicherten Manager am Zug (Datei 0x54E45: DGROUP 0xA70E =
    /// <c>[bp−0x19]</c>, gemerkt bei Datei 0x54CAC) und zieht für ihn wie an jedem Tag mit Ereignis erst den Wurf des Listenwechsels
    /// <c>random(0, M + 2)</c> (Datei 0x54E71, bei 0 Listenwechsel 0x494EF), dann im Menüaufbau 0x44E22 den Faktor der
    /// Gehaltsforderung <c>random(85, 115)</c> (Datei 0x44E3F → DGROUP 0xE1A4). Gemessen an FILE52 und TAG01–TAG07 (ein Manager):
    /// rand im Hauptmenü nach dem Laden = Startwert + 5 Züge (Referenz-Repo <c>original/spielstaende/verlauf/file52/original-zustand/
    /// zustand.txt</c>). Die Würfe der Manager danach folgen beim Weitergeben des Zugs (<see cref="PassTurn"/>).
    /// <para>
    /// Das Menü baut das Original nur bei e &amp; 7 ≠ 0 oder mit Halt <c>[bp−0x1A]</c> auf (Datei 0x54E96–0x54EB2). Den Halt setzt die
    /// Schleife Datei 0x54DBC–0x54E37, die für jedes e ∉ {0, 0xFF} und jeden Manager die Gegnersuche 0x44A48 aufruft (Ausnahmen
    /// nur e = 0x40 bzw. 0x08 mit DGROUP 0xD0E5/0xD0E4 = 0 und 0xCCA3 ≠ 0); der Lauf nach dem Laden geht durch dieselbe Schleife.
    /// [ORIGINAL] An reinen Europapokaltagen (0x20) liefert 0x44A48 im Zweig Datei 0x44CE2–0x44D6A den Halt, wenn ein
    /// Managerverein in den Paarungen steht; der Import zieht dann den Faktor. [APPROX] An Tagen 0x08 und 0x40 gilt der Halt als
    /// bestätigt (Schalter 0xD0E4/0xD0E5 nicht nachgebildet): Der Stand wurde in diesem Menü gesichert. Ohne Wirkung bleiben Neuaufstellung und Teamwerte Datei 0x54D68–0x54DBA (im HOK gesichert) und
    /// die WM-Schleife (kein Tag mit Listenwechsel).
    /// </para>
    /// <para>
    /// [ORIGINAL] Spielmodus „nur Weltkugel“: Datei 0x54CEE springt am Listenwechsel vorbei über 0x54D38 nach 0x553FF; mit dem
    /// Bundestrainer (DGROUP 0x9EDA ≠ 0xFD) überspringt Datei 0x554CF die Würfe Deutschlands 0x554D9–0x5556D, und Schritt (a) der
    /// WM-Schleife ruft das Menü des Bundestrainers (Datei 0x555A3 → 0x44E22) mit dem Faktor 0x44E3F. Gemessen an FILE80, FILE81 und
    /// zwei weitergespielten Ständen (Referenz-Repo <c>original/spielstaende/verlauf/file80-weltkugel/laden/</c>): nach den drei Zügen
    /// des Startpfads genau dieser eine Zug, keine Würfe an 0x554FD–0x55557; rand im Hauptmenü = Startwert + 4 Züge.
    /// </para>
    /// </summary>
    private void ResumeTurnAfterLoad()
    {
        var day = CurrentDay;
        if (WorldOnly)
        {
            ReappointNationalCoachAfterLoad(); // Datei 0x54D19 → 0x553FF, ohne Etat (GameState.WorldCupSquad.cs)
            if (NationalCoach is not null)
                using (Draws.Scope(DrawScopes.MainMenu))
                    DrawContractTurnFactor();
            return;
        }
        if (InWorldCupLoop(day) || !IsListChangeDay(day))
            return;
        DropAutoLineupResidue(); // Datei 0x54D84–0x54D9E: 0x375 := 0x376 (GameState.AutoLineupResidue.cs)
        using (Draws.Scope(DrawScopes.ListChange))
            TransferMarket.ListChangeTurn(this);
        var events = (byte)SeasonCalendar.Events(day);
        var halt = events switch
        {
            (byte)DayEvents.DebCup or (byte)DayEvents.Playoffs => true,
            (byte)DayEvents.EuropeanCup => ActiveManagers.Any(m => MatchOn(day, m.ClubIndex) is not null),
            _ => false,
        };
        if ((events & (byte)DayEvents.League) == 0 && !halt)
            return;
        using (Draws.Scope(DrawScopes.MainMenu))
            DrawContractTurnFactor();
    }

    // ---- (1) Spielstart ----------------------------------------------------------------------------------------

    private static GameState CreateImported(OriginalSaveGame save, ClubDatabase database, int[] clubOf, int managerCount, int seed)
    {
        // [ORIGINAL] Laden im Original: Startpfad bis zur Spielvorbereitung (srand(time(0)) Nr. 2, Aufwärmen, Mischung, Sitzungskennung);
        // der Lader 0x5C3E3 zieht nicht, das HOK sichert keinen Zufallszustand (analyse/zufall-zugkarte.md „Spielstand geladen“).
        // Die Mischung überschreibt der Import mit den Sätzen des HOK.
        var original = new OriginalRandom();
        var startMix = original.StartProgram(seed);
        var loaded = original.Capture();
        var setupBlock = save.Block("0118");
        var mode = OriginalImport.Mode(save);
        var setup = new GameSetup
        {
            // [ORIGINAL] Regler DGROUP 0x118–0x11B (Level, Dauer, Start-Liga, Start-Stärke), Feldkarte „GameSetup“.
            Duration = (GameDuration)Math.Clamp((int)setupBlock[1], 0, 3),
            DebCup = true, // [APPROX] kein Schalter des Originals (Feldkarte N)
            EuropeAndWorldCup = mode is GameMode.WorldOnly or GameMode.Full,
        };
        if (mode == GameMode.WorldOnly)
            setup.ToggleClubCompetitions();
        // Start-Liga DGROUP 0x11A, ein Wert für alle Manager (Schema 42): auch ohne Manager gesetzt.
        setup.StartLeague = (League)Math.Clamp((int)setupBlock[2], 0, 2);
        // [ORIGINAL] Level und Start-Stärke ein Wert für alle (DGROUP 0x118/0x11B A054/A518, Schema 58).
        setup.Level = Math.Clamp((int)setupBlock[0], 0, ManagerSetup.LevelCount - 1);
        setup.StartStrength = (StartStrength)Math.Clamp((int)setupBlock[3], 0, 2);

        var managerRecords = save.Block("965B");
        var managers = new List<Manager>();
        for (var m = 0; m < managerCount; m++)
        {
            var record = managerRecords.AsSpan(m * OriginalSaveGame.ManagerRecordLength, OriginalSaveGame.ManagerRecordLength);
            var name = CName(record[..0x13]);
            var club = clubOf[record[0x14]];
            // [ORIGINAL] Managerkopf DGROUP 0x178 + m (Block 0178, unbenutzte Plätze 0xFF): das Hauptmenü zeigt diesen Kopf (Bilder
            // file01_2, file05_1, file09_2/3, file11_01, file15_1, file27_2, file28_2, file47_1, file49_1 gegen kb\0; EXPORT01 mit
            // 0178 = 0 und +0x13 = 6 zeigt Kopf 0, export01_1). Managersatz +0x13 ist an allen Ständen eine Kopie.
            var heads = save.Block("0178");
            var head = m < heads.Length && heads[m] < ManagerSetup.HeadCount ? heads[m] : 0;
            setup.Managers.Add(new ManagerSetup
            {
                Name = name,
                Head = head,
                ClubIndex = club,
                Level = Math.Clamp((int)setupBlock[0], 0, ManagerSetup.LevelCount - 1),
                StartLeague = (League)Math.Clamp((int)setupBlock[2], 0, 2),
                StartStrength = (StartStrength)Math.Clamp((int)setupBlock[3], 0, 2),
            });
            managers.Add(new Manager
            {
                Name = name, Head = head, ClubIndex = club, Level = setup.Managers[m].Level,
                MoneyThirds = FinanceRules.StartMoneyThirds(setup.Managers[m].Level),
            });
        }
        ApplyOptions(save, setup.Options);

        // Regel 2: Satzplätze 0–11, 12–23, 24–35 sind die drei Ligen; andere Vereine spielen in keiner Liga.
        var leagueOf = new Dictionary<int, League>();
        for (var slot = 0; slot < 3 * ClubsPerLeague; slot++)
            leagueOf[clubOf[slot]] = (League)(slot / ClubsPerLeague);
        var clubs = database.Clubs.Select(c =>
        {
            var club = new Club
            {
                Index = c.Index,
                Name = c.Name,
                // [APPROX] Datenbankstärke kb\23. Nach einem Platztausch beim Spielstart (U15-a) führt das Remake die Stärke des
                // Tauschpartners; das HOK zeigt den Tausch nicht (die Teamwerte bleiben am Satz und werden übernommen).
                Strength = c.Strength,
                LogoGraphic = c.LogoGraphic,
                League = leagueOf.TryGetValue(c.Index, out var league) ? league : null,
            };
            club.Players.AddRange(c.Players.Select(p => new Player { Name = p.Name, Role = p.Role, IsForeigner = p.IsForeigner }));
            return club;
        }).ToList();

        // Spielplan: feste Tabelle 0x4E7C7, Buchstabe = Platz in der Satzfolge der Liga (re-nachtrag.md §4). Schedule.Rounds
        // ordnet nach Vereinsindex; über die Platznummern 0–11 gerechnet und auf die Vereine der Satzfolge abgebildet ergibt sich
        // genau der Plan des Originals.
        var schedules = new Dictionary<League, IReadOnlyList<MatchDay>>();
        foreach (var league in Enum.GetValues<League>())
        {
            var slots = Enumerable.Range((int)league * ClubsPerLeague, ClubsPerLeague).Select(s => clubOf[s]).ToArray();
            schedules[league] = Schedule.Rounds(Enumerable.Range(0, ClubsPerLeague).ToList(), rounds: 4)
                .Select(d => new MatchDay(d.Number, d.Matches.Select(p => (slots[p.Home], slots[p.Away])).ToList()))
                .ToList();
        }

        var game = new GameState
        {
            Setup = setup,
            Clubs = clubs,
            Managers = managers,
            Schedules = schedules,
            OriginalRandom = original,
        };
        game.Season = OriginalImport.Season(save);
        SquadSetup.Initialize(game, seed, forImport: true);
        game.AssignStartPlayerIds();
        s_startMix = startMix;
        try
        {
            game.InitializeManagerSystems();
        }
        finally
        {
            s_startMix = null;
        }
        game.InitializeLeagueSlots(clubOf.Take(4 * ClubsPerLeague).ToList());
        game.BeginFirstTurn();
        // Der Aufbau ist ein Hilfsmittel des Imports und zieht im Original nicht (Lader 0x5C3E3): Ströme wie nach dem Startpfad.
        original.Restore(loaded);
        return game;
    }

    /// <summary>Optionen DGROUP 0x21D–0x229 und 0x262 (Feldkarte „GameOptions“).</summary>
    private static void ApplyOptions(OriginalSaveGame save, GameOptions options)
    {
        var switches = save.Block("021D");
        for (var i = 0; i < options.Reports.Length; i++)
            options.Reports[i] = switches[i] != 0;
        options.LiveMode = Math.Clamp((int)switches[9], 0, GameOptions.LiveModeCount - 1);
        options.ShowDebCup = switches[10] != 0;
        options.ShowEuropeanCup = switches[11] != 0;
        options.ShowWorldCup = switches[12] != 0;
        options.SetMatchSpeed(BinaryPrimitives.ReadInt16LittleEndian(save.Block("0262")));
    }

    // ---- (2) Nachspielen bis zum Tag des HOK -------------------------------------------------------------------

    /// <summary>
    /// Zeitleiste von Tag 0 bis vor den Tag des HOK, dazu dessen Tageswechsel (Zähler 0x3B7 = Tag + 1): Das HOK ist im Hauptmenü
    /// des Tages gesichert, nach dem Tagesabschluss, dem Takt 0x07169 und den Würfen des Listenwechsels, vor den Spielen
    /// (Datei 0x55204–0x552D3 und 0x54E71 liegen vor dem Menü 0x44E22). Ligaspieltage tragen danach die Ergebnisse des Originals, damit Tabelle,
    /// Play-off-Setzliste und Aufstiegsrunden dem HOK folgen. [APPROX] Pokale, Markt, Training und Finanzen laufen nach den
    /// Regeln des Remakes; was belegt ist, überschreibt <see cref="ApplyOriginal"/>.
    /// </summary>
    private void ReplayTo(OriginalSaveGame save)
    {
        var target = OriginalImport.Day(save);
        if (target is < 0 or >= SeasonCalendar.Length)
            throw new InvalidDataException($"Tageszähler {target + 1} (DGROUP 0x3B7) außerhalb der Saison.");
        var steps = new List<SeasonStep>();
        if (target > 0 && SkipToWorldCup() && CurrentDay > target)
            throw new InvalidDataException($"„Nur Weltkugel“ vor der WM (Tag {target}) wird nicht unterstützt.");
        while (CurrentDay < target)
        {
            var played = PlayedMatchDays;
            ProcessDay(CurrentDay, steps);
            if (PlayedMatchDays != played)
                SubstituteLeagueResults(save, PlayedMatchDays);
            if (Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
                throw new InvalidDataException($"Saison endet beim Nachspielen vor Tag {target}.");
            CurrentDay++;
        }

        foreach (var league in Enum.GetValues<League>())
            if (Schedules[league].Count > 0 && OriginalImport.NextMatchDay(save, league) - 1 != Math.Min(PlayedMatchDays, Schedules[league].Count)
                && !WorldOnly && !RegularSeasonOver)
                throw new InvalidDataException(
                    $"Spieltag {OriginalImport.NextMatchDay(save, league)} (DGROUP 0x7A9) passt nicht zu Tag {target} ({PlayedMatchDays} gespielt).");
        OpenDay(CurrentDay); // Tageswechsel zum gesicherten Tag, vor dem Überschreiben mit den Werten des HOK
        StartTurns();
    }

    /// <summary>
    /// Ersetzt die berechneten Ergebnisse eines Ligaspieltags durch die des HOK (Paarung k = Paarung k des Plans). Steht für den
    /// Spieltag in allen drei Ligen nur 0:0, hat das Original ihn nicht eingetragen (Stand mit vorgestelltem Tageszähler, FILE16A:
    /// die Tabellensätze 0x825A zählen dort 2 Spiele bei 43 Spieltagen); dann entfallen seine Ergebnisse, damit die Tabelle
    /// der des Originals gleicht. [APPROX] 18 Spiele 0:0 an einem Spieltag kommen im Spiel nicht vor.
    /// </summary>
    private void SubstituteLeagueResults(OriginalSaveGame save, int matchDay)
    {
        var block = save.Block("A0CB");
        if (Enum.GetValues<League>().All(l => block.AsSpan(OriginalImport.ResultsPerLeague * (int)l + 12 * (matchDay - 1), 12)
                .IndexOfAnyExcept((byte)0) < 0))
        {
            Results.RemoveAll(r => r.MatchDay == matchDay);
            return;
        }
        foreach (var (league, days) in Schedules)
        {
            if (matchDay > days.Count)
                continue;
            var matches = days[matchDay - 1].Matches;
            for (var k = 0; k < matches.Count; k++)
            {
                var (home, away) = matches[k];
                var index = Results.FindIndex(r => r.League == league && r.MatchDay == matchDay && r.Home == home && r.Away == away);
                if (index < 0)
                    throw new InvalidOperationException($"Ergebnis {league} Spieltag {matchDay} Paarung {k} fehlt.");
                var (hg, ag) = OriginalImport.LeagueResult(save, league, matchDay, k);
                Results[index] = Results[index] with { HomeGoals = hg, AwayGoals = ag };
            }
        }
    }

    // ---- (3) Belegte Felder übernehmen -------------------------------------------------------------------------

    /// <param name="asLoaded">Wirkung des Ladens auf den Manager am Zug mit im Zug umgeschalteter Automatik (Neuaufstellung, Teamwerte)
    /// nachbilden; false liefert den gesicherten Stand.</param>
    private void ApplyOriginal(OriginalSaveGame save, int[] clubOf, ClubDatabase database, bool asLoaded)
    {
        KeepForeignNames(database); // Ausländer am nächsten Saisonwechsel (CupsNational.Foreigners.cs)
        ApplyTeamValues(save, clubOf);
        KeepNationSlotOrder(save, clubOf); // Satzfolge der Länder ohne WM (GameState.NationSlots.cs)
        KeepTableResidue(save, clubOf); // Tabellensätze der Vereine ohne Liga (GameState.TableResidue.cs)
        KeepHighscoreKey(BinaryPrimitives.ReadUInt16LittleEndian(save.Block("0256"))); // Schlüssel der Bestenliste (GameState.HighscoreKey.cs)
        KeepPairsResidue(save.Block("5D7B")); // Paarungszeile (GameState.PairsResidue.cs)
        KeepAutoLineupResidue(save.Block("0375")); // „automatisch aufstellen“ umgeschaltet (GameState.AutoLineupResidue.cs)
        KeepNationRecordResidue(save, clubOf); // Felder vom letzten Länderspiel (GameState.NationRecordResidue.cs)
        var records = save.Block("965B");
        var squadPlayers = new Dictionary<int, Player>(); // Poolindex → Spieler eines übernommenen Managerkaders
        for (var m = 0; m < Managers.Count; m++)
        {
            var record = records.AsSpan(m * OriginalSaveGame.ManagerRecordLength, OriginalSaveGame.ManagerRecordLength);
            ApplyManager(save, m, record, clubOf);
            // [ORIGINAL] auch im Modus „nur Weltkugel“ – Satz 0 führt dort seinen Kader mit
            // Gehalt und Preis (FILE20/FILE21 `emtool hok dump`: 25 Plätze, Werte über den Saisonwechsel unverändert).
            ApplySquad(save, Clubs[Managers[m].ClubIndex], m, clubOf, squadPlayers);
        }
        ApplyOriginalRest(save, clubOf); // (OriginalImport.ManagerAreas.cs)
        var pool = ApplyPoolAndMarket(save, clubOf, squadPlayers); // (OriginalImport.Market.cs)
        ApplyNationalSquad(save, clubOf, pool, squadPlayers); // (OriginalImport.National.cs)
        ApplyMessages(save, pool); // (OriginalImport.Messages.cs)
        KeepMessageResidue(save.Block("D294")); // Nachrichtenspeicher (GameState.MessageResidue.cs)
        ApplyCups(save, clubOf); // (OriginalImport.Cups.cs)
        KeepDebCupRoundAtImport(); // Runde des Nachspielens zu 965B+0xE6 (GameState.DebCupReached.cs)
        KeepGroupResidue(save); // (GameState.GroupResidue.cs)
        ApplyPostseason(save, clubOf); // (OriginalImport.Playoffs.cs)
        ApplyStartPlaces(save, clubOf); // (OriginalImport.Places.cs)
        ApplyTitleHolders(save, clubOf); // (OriginalImport.Titles.cs)
        ApplyInterpretedFields(save, clubOf); // (OriginalImport.Fields.cs)
        KeepPoolResidue(save.Block("far:8253")); // (GameState.PoolResidue.cs)
        KeepSquadResidue(save.Block("5DC3")); // (GameState.SquadResidue.cs)
        KeepLineResidue(save.Block("5DC3")); // Reihenbyte der Sätze 4 und 5 (GameState.LineResidue.cs)
        // [ORIGINAL] Manager am Zug DGROUP 0xA70E (0–3; 5 = Bundestrainer). [APPROX] Der Zug des Bundestrainers beginnt im Remake
        // mit dem Tageslauf; der Import setzt dann Manager 0.
        // [ORIGINAL] Ist „automatisch aufstellen“ im gesicherten Zug umgeschaltet (0x375 ≠ 0x376), trägt der Stand die Aufstellung danach
        // (FILE72: Reihentausch von Hand, 0x375 = 0, Teamwerte der neuen Reihen); Neuaufstellung mit 0x376 und Teamwerte 0x952C
        // gehören zum Laden (OriginalImport.Tactics.cs) und entfallen ohne es.
        var current = save.Block("A70E")[0];
        var switched = 2 * current + 1 < save.Block("0375").Length && save.Block("0375")[2 * current] != save.Block("0375")[2 * current + 1];
        if (current < Managers.Count && current != CurrentManager && !Managers[current].Dismissed)
        {
            CurrentManager = current;
            BeginManagerTurn(autoLineup: asLoaded || !switched);
            MarkEarlierManagersReady(current);
        }
        if (asLoaded)
            ApplyLoadLineupValues(save); // (OriginalImport.Tactics.cs)
    }

    /// <summary>
    /// Zugstand eines geladenen Original-Spielstands: Ein Tag beginnt beim ersten aktiven Manager und folgt der Setup-Reihenfolge
    /// (A057), also haben alle aktiven Manager vor dem Manager am Zug (DGROUP 0xA70E) schon abgegeben. [ORIGINAL] FILE85 (Manager 1
    /// am Zug): ein Klick auf das Vereinslogo spielt den Tag, Manager 0 kommt erst am nächsten Tag (docs/analyse/dosbox-pixel.md, „Ablauf“).
    /// </summary>
    private void MarkEarlierManagersReady(int current)
    {
        _readyManagers.Clear();
        for (var i = 0; i < current; i++)
            if (!Managers[i].Dismissed)
                _readyManagers.Add(Managers[i]);
    }

    /// <summary>
    /// Teamwerte far:9657 + 0x17 … 0x1D aller Vereinssätze (Feldkarte „ClubTeamValues“). Kondition und Technik 0x18–0x1B stehen im
    /// Original absolut, das Remake führt die Abweichung vom Datenbankwert (<see cref="MatchEngine.ClubFieldValues"/>): Import
    /// Originalwert − <see cref="MatchEngine.ComputerTeamValue"/> (Gegenstück zum Export). Dazu Einsatz und
    /// Angriff des letzten Spiels (+0x26, +0x2C Bits 4–6) und die Anzeige „AUTOM.“ (+0x2D, +0x27–0x2B, +0x35–0x3A).
    /// </summary>
    private void ApplyTeamValues(OriginalSaveGame save, int[] clubOf)
    {
        var records = save.Block("far:9657");
        for (var slot = 0; slot < clubOf.Length; slot++)
        {
            var r = records.AsSpan(slot * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength);
            var club = Clubs[clubOf[slot]];
            var value = MatchEngine.ComputerTeamValue(club);
            club.TeamValues = new ClubTeamValues(r[0x18] - value, r[0x19] - value, r[0x1A] - value, r[0x1B] - value, r[0x1C], r[0x1D], r[0x17]);
            // [ORIGINAL] Energie der Reihen 0x1E–0x25 (am Vereinsplatz, Club.LineEnergy.cs).
            for (var i = 0; i < Club.LineEnergyFields; i++)
                club.SetStoredLineEnergy(i, r[0x1E + i]);
            if (WorldOnly && IsClubManaged(club.Index))
            {
                // Satz des Managervereins trägt im Modus „nur Weltkugel“ das Land (Regel 1): keine Werte des Nachspielens
                // (sonst hinge der Wert vom Tag des Stands ab: FILE18 leer, FILE48 gezogen). [ORIGINAL] A671:
                // Kondition und Technik 0x18–0x1B aber schon – die Grundeinnahmen des Monatsabschlusses lesen sie ohne Modusprüfung
                // (0x3E657), die Wanderung am 29. April bewegt sie (Datei 0x56448). Beleg FILE92 → FILE93: Satz 28/28/28/28 →
                // 21/21/21/23, Grundeinnahmen 5 · 20 · 86 Drittel je Monat (a671_konto.py); die Datenbankstärke
                // (4 · 82 statt 112) ließe das Konto nach einem Jahr um rund 32.000 DM zu hoch liegen.
                continue;
            }
            // [ORIGINAL] Einsatz 0x26 und Angriff 0x2C Bits 4–6 des letzten Spiels (Tactics.MatchEffort/MatchAttack; Schreiber
            // 0x8365, 0x939A, 0x38D96) stehen im Vereinssatz zwischen den Spielen; ohne sie hinge die nächste Spielvorbereitung vom
            // Nachspielen ab (FILE03/FILE16A/FILE44/FILE53). Die Sätze der Nationalteams führen dort die Anzeige „AUTOM.“ (National.cs).
            if (!TransferMarket.IsNationalTeam(club))
            {
                club.Tactics.RecordMatchFields(r[0x26], (r[0x2C] >> 4) & 7);
                // [ORIGINAL] Anzeige „AUTOM.“: Grundwert +0x2D (der Taktikbildschirm holt ihn beim Öffnen nach +0x26 zurück, Datei
                // 0x48003, und sichert ihn beim Verlassen, Datei 0x48650), Zuschläge +0x27–0x2B, Angriff +0x35–0x3A (0x8365).
                ReadOnlySpan<byte> shownEffort = [r[0x2D], r[0x27], r[0x28], r[0x29], r[0x2A], r[0x2B]];
                club.Tactics.ImportAutoLine(shownEffort, r.Slice(0x35, Tactics.Situations));
                // [ORIGINAL] Reihen auf dem Eis 0x2E/0x30 bleiben zwischen den Spielen stehen (Squad.Tactics.Lines.cs).
                club.Tactics.RecordMatchLines(r[0x2E], r[0x30]);
                // [ORIGINAL] Torhüter draußen 0x2C Bit 3 (Squad.Tactics.GoaliePulled.cs) und die übrigen Felder vom Spielende: Modus
                // 0x2C Bits 0–2, Favorit Bit 7, Minuten 0x2F/0x31, Feldspieler 0x32, Strafbank 0x33 (Squad.Tactics.MatchEnd.cs).
                club.Tactics.RecordGoaliePulled((r[0x2C] & 0x08) != 0);
                club.Tactics.RecordMatchEnd(r[0x2C] & 7, (r[0x2C] & 0x80) != 0, r[0x2F], r[0x31], r[0x32], r[0x33]);
            }
        }
    }

    /// <summary>Konto, Eintritt, Stadion, Bankdarlehen, Liga-Stufe, Werbebewertung, Talentpreis, Zinsdrittel, Jugend (Feldkarte
    /// „Manager, ManagerFinance“, „Stadion …“).</summary>
    private void ApplyManager(OriginalSaveGame save, int m, ReadOnlySpan<byte> record, int[] clubOf)
    {
        var manager = Managers[m];
        manager.MoneyThirds = BinaryPrimitives.ReadInt32LittleEndian(record[0x18F..]); // Drittel-DM wie im Original
        var finance = Finance(manager);
        finance.LastIncomeThirds = BinaryPrimitives.ReadInt32LittleEndian(record[0x197..]); // ManagerFinance.LastIncome.cs
        KeepDebCupReached(m, record[0xE6]); // GameState.DebCupReached.cs
        KeepSeasonEndFlags(m, record[0xF3]); // GameState.SeasonEndFlags.cs
        finance.CostLeague = (League)Math.Clamp((int)record[0xEB], 0, 2);
        var stadium = finance.Stadium;
        stadium.TicketPrice = record[0xE4];
        const int s = 0x116; // Stadion: Stufe/Ziel je Bereich, Wochen, Plätze
        for (var i = 0; i < Stadium.FeatureCount; i++)
            stadium.SetLevel((StadiumFeature)i, record[s + 2 * i]);
        stadium.Seats = BinaryPrimitives.ReadInt16LittleEndian(record[0x133..]); // Stadion +0x1D
        stadium.SeatsTarget = BinaryPrimitives.ReadInt16LittleEndian(record[0x135..]); // +0x1F
        stadium.Standing = BinaryPrimitives.ReadInt16LittleEndian(record[0x137..]); // +0x21
        stadium.StandingTarget = BinaryPrimitives.ReadInt16LittleEndian(record[0x139..]); // +0x23
        // [ORIGINAL] Laufende Ausbauten: Ziel +0x117 + 2 · Bereich (FILE43: Sitzkomfort 0 → 1, FILE44A: Gastronomie 2 → 3),
        // Restwochen +0x128 + Projekt 0–10 (FILE43: 8, FILE44A: 1); Projekt im Bau, wenn das Ziel ≠ 0 ist (Datei 0x3DF1F–0x3DF81).
        for (var p = 0; p < Stadium.ProjectCount; p++)
            stadium.ImportConstruction(p, p < Stadium.FeatureCount ? record[0x117 + 2 * p] : 0, record[0x128 + p]);
        // Bank und Managerdarlehen: ApplyLoans (OriginalImport.Finance.cs).
        finance.SponsorRating = BinaryPrimitives.ReadInt16LittleEndian(record[0x173..]);
        // [ORIGINAL] Zuschauerstatistik (Fortschreibung Datei 0x54664–0x54760, Felder als DGROUP bei Manager 0): Heimspiele
        // 0x9748 (+0xED), Kurve 0x9759 + n (+0xFE, Zuschauer / 1000, 22 Plätze), Summe 0x97DE (+0x183), Rekord 0x97E2 (+0x187) mit
        // Gegner 0x976F (+0x114), Minuskulisse 0x97E6 (+0x18B) mit Gegner 0x9770 (+0x115); Gegner als Satzplatz (Regel 1), beim
        // Spielstart 0 (Satz 0, FILE01) und bleiben über den Saisonwechsel stehen (FILE46) – „noch keiner“ (−1) nur vor dem ersten
        // Heimspiel der ersten Saison.
        var homeGames = Math.Min((int)record[0xED], 22);
        var neverPlayedAtHome = homeGames == 0 && OriginalImport.Season(save) == FirstSeason;
        // [ORIGINAL] Hinter den Heimspielen der Saison stehen die Werte der Vorsaison (0x55A86 setzt nur den Zähler zurück; FILE46:
        // 0 Heimspiele, Verlauf 7, 6, 5, 7, …); übernommen bis zum letzten Wert ≠ 0.
        var curve = new List<int>();
        for (var i = 0; i < 22; i++)
            curve.Add(record[0xFE + i]);
        while (curve.Count > homeGames && curve[^1] == 0)
            curve.RemoveAt(curve.Count - 1);
        int recordOpponent = record[0x114], minimumOpponent = record[0x115];
        finance.HomeStatistics.Import(homeGames, curve,
            BinaryPrimitives.ReadInt32LittleEndian(record[0x183..]), BinaryPrimitives.ReadInt32LittleEndian(record[0x187..]),
            !neverPlayedAtHome && recordOpponent < clubOf.Length ? clubOf[recordOpponent] : -1,
            BinaryPrimitives.ReadInt32LittleEndian(record[0x18B..]),
            !neverPlayedAtHome && minimumOpponent < clubOf.Length ? clubOf[minimumOpponent] : -1);
        finance.TalentPrice = BinaryPrimitives.ReadInt32LittleEndian(save.Block("020D").AsSpan(4 * m)) / 3;
        finance.InterestAccrualThirds = BinaryPrimitives.ReadInt32LittleEndian(save.Block("02A0").AsSpan(4 * m)); // Drittel bleiben

        // Jugend DGROUP 0xA075 + 0x15 · m: Stärke +0..2, Platz +3..5 und Liga +6..8 (0-basiert), Förderung +9 (3 × Drittel-DM).
        var youth = save.Block("A075").AsSpan(0x15 * m, 0x15);
        foreach (var team in finance.Youth)
        {
            var k = (int)team.Kind;
            team.Strength = youth[k];
            team.Rank = youth[3 + k] + 1;
            team.League = youth[6 + k] + 1;
            team.Funding = BinaryPrimitives.ReadInt32LittleEndian(youth[(9 + 4 * k)..]) / 3;
        }
    }

    /// <summary>
    /// Kader eines Managervereins aus den Kaderplätzen 5DC3 (Satz m) und dem Pool far:8253 (Feldkarte „Spieler“). Spieler mit
    /// gleichem Namen und gleicher Rolle behalten ihr Objekt (und ihre ID), damit Verweise des Nachspielens gültig bleiben.
    /// Ein Spieler, den der Manager auf die Transferliste gesetzt hat, steht im Original nicht mehr im Kadersatz,
    /// sondern im Marktsatz 4 (Pool-Besitzer = Manager; Feldbelege L7, FILE40 → FILE41). Seit A380 gilt das auch im Remake
    /// (<see cref="TransferMarket.Offer"/>): Der Spieler wird übernommen, steht aber nicht im Kader, nicht in der Aufstellung und
    /// nicht unter den Eingesetzten (+0x0A = 0, Datei 0x47093); das Angebot legt <c>ApplyPoolAndMarket</c> an (Beispiele
    /// FILE26 HOCK, FILE41 HOHENADL). <paramref name="squadPlayers"/> erhält je Poolindex den Spieler.
    /// </summary>
    private void ApplySquad(OriginalSaveGame save, Club club, int record, int[] clubOf, Dictionary<int, Player> squadPlayers)
    {
        var squad = save.Block("5DC3");
        var pool = save.Block("far:8253");
        var old = club.Players.ToList();
        var players = new List<(Player Player, int Line, bool Forward, bool Dressed)>();
        var lastLines = new Dictionary<Player, int>();
        // [ORIGINAL] N2: Der Satz hat 30 Plätze (0x618 / 0x34). Regulär belegt 0x42CB1 nur 29 (Grenze 0x1D, Suche über
        // +0x0F ≠ 0, Datei 0x42D6E–0x42DA1); das Einsortieren schiebt den letzten aber bis auf Index 29 (A706, Rückkehr von der
        // Liste bei 29 Spielern, A706BN: SOLBACH). Gelesen werden deshalb alle 30, belegt ist ein Platz nur mit Poolindex ≠ 0:
        // FILE77/78 Satz 0 und A706N Satz 1 Platz 29 haben dort einen Rest mit Poolindex 0 – kein Spieler (sonst ein namenloser
        // Torhüter, der am Saisonende verlängert wird).
        var places = Enumerable.Range(0, OriginalSaveGame.SquadSlotsPerManager)
            .Select(i => (Offset: record * 0x618 + i * OriginalSaveGame.SquadSlotLength, Listed: false))
            .Where(o => squad[o.Offset + 0x0F] != 0)
            .Concat(Enumerable.Range(0, OriginalSaveGame.SquadSlotsPerManager)
                .Select(i => (Offset: OriginalImport.MarketRecord * 0x618 + i * OriginalSaveGame.SquadSlotLength, Listed: true))
                .Where(o => squad[o.Offset + 0x0F] != 0 && pool[squad[o.Offset + 0x0F] * OriginalSaveGame.PoolRecordLength + 0x1A] == record));
        foreach (var (offset, listed) in places)
        {
            var slot = squad.AsSpan(offset, OriginalSaveGame.SquadSlotLength);
            if (!slot.ContainsAnyExcept((byte)0))
                continue;
            var entry = pool.AsSpan(slot[0x0F] * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
            var name = CName(entry[..0x12]);
            var role = entry[0x18] == 0 ? PlayerRole.Goalkeeper : entry[0x18] < 50 ? PlayerRole.Defender : PlayerRole.Forward;
            var player = old.FirstOrDefault(p => p.Name == name && p.Role == role);
            if (player is not null)
                old.Remove(player);
            else
            {
                player = new Player { Name = name, Role = role };
                AssignPlayerId(player);
            }
            ApplySlot(player, slot, entry, clubOf, club);
            // Reste +0x16/+0x17 eines Markt-Platzes führt Transfer.MarketResidue.cs, nicht Angebotsverein und Verletzungsart.
            if (listed)
            {
                if (player.InjuredGames == 0)
                    player.InjuryKind = InjuryKinds.Unknown;
                player.OfferClubResidue = player.UnsolicitedOffer;
            }
            player.RoleValue = entry[0x18]; // [ORIGINAL] Pool +0x18 (K11, Player.RoleValue)
            squadPlayers[slot[0x0F]] = player;
            if (listed)
                continue; // A380: nur auf dem Markt-Platz
            players.Add((player, slot[0x15] & 0x0F, (slot[0x15] & 0x80) != 0, slot[0x0A] != 0));
            lastLines[player] = slot[0x15];
        }

        club.ClearLineup();
        foreach (var p in old)
            club.RemovePlayer(p);
        club.Players.Clear();
        club.Players.AddRange(players.Select(p => p.Player));
        club.RenumberPlayers(); // Nr. = Kaderplatz + 1 (Feldkarte „Player.Number“)

        // Aufstellung: Reihe 1–3 (+0x15, Bit 0x80 Sturm), Torhüter mit Reihe 1; Plätze in Kaderfolge.
        var used = new Dictionary<(int Block, PlayerRole Role), int>();
        // [ORIGINAL] +0x15 bestimmt den Platz, nicht die Rolle (Ausweichrollen der Automatik, Datei 0x42838; Lineup.Place): Sturm
        // nach Bit 0x80, sonst Verteidigung – ein Torhüter mit Reihe 1 ohne Bit auf den freien Torhüterplatz
        // (Beleg Rundreise, vier Saisonwechsel passiv: Stürmer M.RAUBAL in der Verteidigung).
        foreach (var (player, line, forward, dressed) in players)
        {
            // [ORIGINAL] Eine Reihe ohne eingesetzt (+0x0A = 0, Handbetrieb nach Verletzung oder Abgang) zählt weder im Spiel
            // (0x120:0x66 Modus 1: +0x0A ≠ 0 und +0x15 ≠ 0) noch für die Teamwerte 0x952C, und die Aufstellung zeigt den Spieler
            // in keiner Reihe (FILE24 STEFAN/CHAIDAROV); FILE38–46 KÖLN: Felder 0x18–0x1D = Werte ohne diese Spieler.
            if (line is < 1 or > 3 || !player.Available || !dressed)
                continue;
            LineupSlot? target = player.Role == PlayerRole.Goalkeeper && !forward && line == 1 && club.Lineup.Goalkeeper is null
                ? LineupSlot.Goalkeeper
                : forward
                    ? NextSlot(line - 1, PlayerRole.Forward, Lineup.ForwardsPerBlock)
                    : NextSlot(line - 1, PlayerRole.Defender, line == 1 ? Lineup.DefendersPerBlock + 1 : Lineup.DefendersPerBlock);
            if (target is { } t)
                club.Lineup.Place(t, player);
        }
        // Eingesetzte genau wie +0x0A – erst die von der Automatik zusätzlich Eingesetzten herausnehmen,
        // sonst ist die Zahl schon voll (22) und der Ersatz des HOK käme nicht hinein. Die Einstellung „automatisch aufstellen“
        // setzt danach ApplyTactics aus 0x375 (OriginalImport.Tactics.cs).
        foreach (var (player, _, _, dressed) in players)
            if (!dressed && club.IsDressed(player) && !club.Lineup.Contains(player))
                club.Undress(player);
        foreach (var (player, _, _, dressed) in players)
            if (dressed && !club.Lineup.Contains(player) && club.DressedCount < Club.MaxDressed)
                club.Dress(player);
        // A939: +0x15 der Plätze ohne Platz in der Aufstellung (Verletzte, nicht Ausgewählte der Neuaufstellung) bleibt erhalten
        // (Player.LastLine, Squad.LastLine.cs); der Export schreibt es zurück (Club.SlotLine).
        foreach (var (player, line) in lastLines)
            player.LastLine = club.Lineup.Contains(player) ? 0 : line;
        return;

        LineupSlot? NextSlot(int block, PlayerRole role, int capacity)
        {
            used.TryGetValue((block, role), out var n);
            if (n >= capacity)
                return null;
            used[(block, role)] = n + 1;
            // [ORIGINAL] (A937): Die Abwehrhälfte hat im Gitter drei Zellen (Datei 0x40478–0x404D7); der dritte Spieler der Reihe 1
            // mit +0x15 = 1 (auch der Feldspieler im Tor, A672) steht auf dem sechsten Feldspielerplatz. [APPROX] In den Reihen 2–3 hat
            // das Remake keinen dritten Abwehrplatz; das Original führt ihn dort unsichtbar in Zelle 5 (nicht beobachtet).
            return role == PlayerRole.Defender
                ? n == Lineup.DefendersPerBlock ? LineupSlot.SixthSkater : LineupSlot.Defender(block, n)
                : LineupSlot.Forward(block, n);
        }
    }

    /// <summary>Werte eines Kaderplatzes (0x34 Byte) und des Pool-Spielers (33 Byte). Geld in Drittel-DM (Regel 4).</summary>
    /// <param name="club">Verein des Kaderplatzes (Leihe: nie der Verleiher) oder null für einen Markt-Platz.</param>
    private void ApplySlot(Player p, ReadOnlySpan<byte> slot, ReadOnlySpan<byte> entry, int[] clubOf, Club? club)
    {
        p.Age = entry[0x14];
        p.Talent = entry[0x12];
        ApplyPoolIdentity(p, entry);
        p.Condition = slot[0x10];
        p.Technique = slot[0x11];
        p.Form = slot[0x12];
        p.PoolForm = entry[0x17] != slot[0x12] ? entry[0x17] : null; // A066: Poolform nach einer Verletzung
        // A714: Poolwerte nach der Drift, wenn sie vom Kaderplatz abweichen.
        p.PoolCondition = entry[0x15] != slot[0x10] ? entry[0x15] : null;
        p.PoolTechnique = entry[0x16] != slot[0x11] ? entry[0x16] : null;
        p.Strain = slot[0x13];
        p.TrendControl = slot[0x14];
        // [ORIGINAL] Kennzeichen „hat gespielt“ +0x1A Bit 7 und Energie +0x1B vom letzten Spiel (Player.MatchEnd.cs); im Marktplatz
        // trägt +0x1A die Sperre, der Export schreibt dort die Sperre darüber.
        p.RecordMatchSlot((slot[0x1A] & 0x80) != 0, slot[0x1B]);
        // [ORIGINAL] Tendenzwert Kaderplatz +0x0E (30 … 68, Start random(35, 65) Datei 0x4907A; Anzeige (Wert − 30) / 13, 0x41AE0 –
        // Player.Slot.cs); die Stufe folgt daraus. [APPROX] 0 (nicht gesetzt) lässt die Stufe des Nachspielens stehen.
        p.TrendScore = slot[0x0E];
        p.PlayedLine = slot[0x02]; // A093: eingespielte Reihe, Stand a093 FILE73/FILE74
        if (p.TrendScore != 0)
            p.Trend = Player.TrendOf(p.TrendScore);
        p.Penalties5 = slot[0x00];
        p.Penalties2 = slot[0x01];
        var goals = slot[0x03] + slot[0x04] + slot[0x05];
        p.Games = slot[0x06] + slot[0x07] + slot[0x08];
        // A135 (Schema 43): Zähler je Wettbewerb – Saisonspiele +0x06/+0x07/+0x08 (Byte), beim Verein
        // +0x1C/+0x1E/+0x20 (Wort); der Übertrag ist der Vereinswert ohne die laufende Saison (Player.Competitions.cs).
        p.CupGames = slot[0x07];
        p.EuropeGames = slot[0x08];
        p.PlayoffGames = club is null ? 0 : slot[0x06] - entry[0x1C]; // Pool +0x1C ohne Play-offs und Aufstiegsrunde (Player.Competitions.cs)
        p.ClubGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1C..]) - slot[0x06];
        p.ClubCupGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1E..]) - slot[0x07];
        p.ClubEuropeGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x20..]) - slot[0x08];
        if (p.Role == PlayerRole.Goalkeeper)
        {
            // [ORIGINAL] A624: Gegentore des Torhüters stehen nur in +0x03. Der einzige zählende Schreiber
            // (Datei 0xA3F7, Torhüter auf dem Eis: Rollenwert 0, +0x0A und +0x15 ≠ 0) zählt nur bei Wettbewerbscode DGROUP 0xD0C2 = 7
            // (Liga) und nur +0x03 hoch (Grenze 0xFF); +0x04/+0x05 und die Vereinswerte +0x22–0x27 schreibt nur der Torschütze
            // (Datei 0x542F4–0x54333, Feldspieler). An allen Ständen FILE01–FILE49A sind sie bei jedem Torhüter 0 – das HOK führt
            // keine Gegentore je Wettbewerb und keinen Vereinswert, der Import verliert nichts. Tore je Wettbewerb und Überträge 0.
            // Beim Anlegen des Platzes kopiert 0x42E9A noch Pool +0x1B (kein zählender Schreiber).
            p.CupGoals = p.EuropeGoals = 0;
            p.ClubGoalsCarry = p.ClubCupGoalsCarry = p.ClubEuropeGoalsCarry = 0;
            p.Goals = 0;
            p.GoalsAgainst = slot[0x03];
            p.GoalieMinutes = BinaryPrimitives.ReadUInt16LittleEndian(entry[0x1F..]);
            p.Assists = 0;
        }
        else
        {
            p.Goals = goals;
            p.CupGoals = slot[0x04];
            p.EuropeGoals = slot[0x05];
            p.ClubGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x22..]) - slot[0x03];
            p.ClubCupGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x24..]) - slot[0x04];
            p.ClubEuropeGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x26..]) - slot[0x05];
            p.Assists = BinaryPrimitives.ReadUInt16LittleEndian(entry[0x1F..]);
        }
        p.InjuredGames = (slot[0x09] & 0x02) != 0 ? slot[0x0D] : 0;
        // [ORIGINAL] Die Heilung 0x7C12 löscht nur Bit 0x02 und +0x0D; die Art +0x17 eines Kaderplatzes bleibt stehen (FILE23,
        // FILE37A–FILE46); 0 ohne Verletzung gilt als unbekannt.
        if (p.InjuredGames > 0)
            p.InjuryKind = slot[0x17];
        else if (club is not null)
            p.InjuryKind = slot[0x17] != 0 ? slot[0x17] : InjuryKinds.Unknown;
        // [ORIGINAL] A625: Das Original führt im Spielstand keine Spielsperre. Bit 0 von Kaderplatz +0x09 setzt nur Datei 0x35C03
        // und löschen Datei 0x35796, 0x55164, 0x551E1 und 0x07C73 – eine Laufzeitmarke, beim Sichern immer 0 (alle 97 Stände des
        // Referenz-Repos; DOSBox FILE85 → F85TAG, alle 54 belegten Plätze 0). Der Import setzt die Sperre deshalb auf 0.
        p.SuspendedGames = 0;
        p.ContractYears = slot[0x0B];
        // [ORIGINAL] Kaderplatz +0x18 (docs/transfer.md): Bit 0x80 „wird sich mit Ablauf des Vertrages zur Ruhe setzen“ (Test bei 0x4A6C7 im Zweig ab 0x4A692),
        // > 99 Angebot des Spielers „von 1 auf n Jahre“ mit n = +0x18 − 100 (0x4A3AF; Saisonende 0x27D05 schreibt 101), sonst
        // Verhandlungssperre in Tagen. Die Meldung dazu steht im Pool +0x1E (offene Meldung), nicht im Vertragsfeld.
        var notice = slot[0x18];
        (p.Notice, p.NoticeYears, p.NegotiationLock) = (notice & 0x80) != 0 ? (ContractNotice.Retiring, 0, 0)
            : notice > 99 ? (ContractNotice.Offered, notice - 100, 0)
            : (ContractNotice.None, 0, (int)notice);
        p.HiddenSkill1 = slot[0x19] & 0x0F;
        p.HiddenSkill2 = slot[0x19] >> 4;
        p.MonthlySalaryThirds = BinaryPrimitives.ReadInt32LittleEndian(slot[0x28..]);
        var price = BinaryPrimitives.ReadUInt32LittleEndian(slot[0x2C..]);
        p.InsuranceLocked = (price & 0x8000_0000) != 0;
        p.PurchasePrice = (price & 0x7FFF_FFFF) / 3;
        p.InsurancePremiumThirds = BinaryPrimitives.ReadInt32LittleEndian(slot[0x30..]);
        p.UnsolicitedOffer = (slot[0x09] & 0x40) != 0 && slot[0x16] < clubOf.Length ? Clubs[clubOf[slot[0x16]]] : null;
        // [ORIGINAL] Verein eines erloschenen Angebots bleibt in +0x16 stehen (Player.OfferResidue.cs); 0 gilt als leer.
        p.OfferClubResidue = p.UnsolicitedOffer
                             ?? (club is not null && slot[0x16] is > 0 and var c && c < clubOf.Length ? Clubs[clubOf[c]] : null);
        // A115: Leihe. [ORIGINAL] Kaderplatz +0x0C = Verein + 0x80 (Datei 0x47920–0x47925 bei der Leihe, 0 sonst;
        // Prüfung „… ist leider von <Verein> nur ausgeliehen“ Datei 0x4A692, docs/transfer.md), Pool +0x1A bleibt beim Verleiher
        // (4 = Markt). FILE44 VALLIERE: +0x0C = 0xB9 (Vereinssatz 57, ein Land), Pool +0x1A = 4; am Saisonende frei ohne Ablöse (FILE46,
        // Pool +0x1A = 6, Datei 0x275FF). Der Verein in +0x0C ist der Vereinssatz des Originals (0–47 Ligavereine, ab 52 Länder;
        // Abbildung clubOf wie bei +0x16).
        // [APPROX] Stammvertrag (Laufzeit, Gehalt, Versicherung) in PlayerLoan unbelegt: Werte des Leih-Kaderplatzes; der
        // Saisonwechsel braucht nur den Verleiher (StartSquadSeason).
        var loanSlot = slot[0x0C] & 0x7F;
        if (club is not null && (slot[0x0C] & 0x80) != 0 && loanSlot < clubOf.Length && Clubs[clubOf[loanSlot]] is { } lender && lender != club)
        {
            p.OnLoan = true;
            p.Loan = new PlayerLoan(lender, p.ContractYears, p.MonthlySalary, p.Insured);
        }
        else
        {
            p.OnLoan = false;
            p.Loan = null;
        }
    }

    /// <summary>
    /// Felder des Poolsatzes, die nur dort stehen. [ORIGINAL] +0x13 Ausländerkennung (<see cref="Player.IsForeigner"/>), +0x19 Länderspiele
    /// (Spalte „Lä-Sp.“ Datei 0x3C7DC, Zuschlag im Spiel Datei 0x9AE5, Zähler Datei 0x872B).
    /// </summary>
    private static void ApplyPoolIdentity(Player p, ReadOnlySpan<byte> entry)
    {
        p.IsForeigner = entry[0x13] != 0;
        p.Caps = entry[0x19];
    }

    private static string CName(ReadOnlySpan<byte> raw)
    {
        var end = raw.IndexOf((byte)0);
        return GameText.Decode(end < 0 ? raw : raw[..end]).TrimEnd();
    }
}
