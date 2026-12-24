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
        if (National.WorldOnly)
        {
            National.ReappointNationalCoachAfterLoad(); // Datei 0x54D19 → 0x553FF, ohne Etat (CupsNational.cs)
            if (National.NationalCoach is not null)
                using (Draws.Scope(DrawScopes.MainMenu))
                    DrawContractTurnFactor();
            return;
        }
        if (National.InWorldCupLoop(day) || !IsListChangeDay(day))
            return;
        DropAutoLineupResidue(); // Datei 0x54D84–0x54D9E: 0x375 := 0x376 (ManagerResidue.cs)
        using (Draws.Scope(DrawScopes.ListChange))
            Transfers.TransferMarket.ListChangeTurn(this);
        var events = (byte)SeasonCalendar.Events(day);
        var halt = events switch
        {
            (byte)DayEvents.DebCup or (byte)DayEvents.Playoffs => true,
            (byte)DayEvents.EuropeanCup => Seasons.ActiveManagers.Any(m => Seasons.MatchOn(day, m.ClubIndex) is not null),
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

        var game = new GameState
        {
            Setup = setup,
            Clubs = clubs,
            Managers = managers,
            OriginalRandom = original,
        };

        game.ApplySchedules(clubOf);
        game.Season = OriginalImport.Season(save);
        SquadSetup.Initialize(game, seed, forImport: true);
        game.Squads.AssignStartPlayerIds();
        s_startMix = startMix;
        try
        {
            game.InitializeManagerSystems();
        }
        finally
        {
            s_startMix = null;
        }
        game.Seasons.InitializeLeagueSlots(clubOf.Take(4 * ClubsPerLeague).ToList());
        game.BeginFirstTurn();
        // Der Aufbau ist ein Hilfsmittel des Imports und zieht im Original nicht (Lader 0x5C3E3): Ströme wie nach dem Startpfad.
        original.Restore(loaded);
        return game;
    }

    /// <summary>
    /// Spielplan: feste Tabelle 0x4E7C7, Buchstabe = Platz in der Satzfolge der Liga (re-nachtrag.md §4). <see cref="Schedule.Rounds"/>
    /// ordnet nach Vereinsindex; über die Platznummern 0–11 gerechnet und auf die Vereine der Satzfolge abgebildet ergibt sich
    /// genau der Plan des Originals.
    /// </summary>
    private void ApplySchedules(int[] clubOf)
    {
        foreach (var league in Enum.GetValues<League>())
        {
            var slots = Enumerable.Range((int)league * ClubsPerLeague, ClubsPerLeague).Select(s => clubOf[s]).ToArray();
            Cups.Schedules[league] = Schedule.Rounds(Enumerable.Range(0, ClubsPerLeague).ToList(), rounds: 4)
                .Select(d => new MatchDay(d.Number, d.Matches.Select(p => (slots[p.Home], slots[p.Away])).ToList()))
                .ToList();
        }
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
        if (target > 0 && National.SkipToWorldCup() && CurrentDay > target)
            throw new InvalidDataException($"„Nur Weltkugel“ vor der WM (Tag {target}) wird nicht unterstützt.");
        while (CurrentDay < target)
        {
            var played = Cups.PlayedMatchDays;
            Seasons.ProcessDay(CurrentDay, steps);
            if (Cups.PlayedMatchDays != played)
                SubstituteLeagueResults(save, Cups.PlayedMatchDays);
            if (Seasons.Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
                throw new InvalidDataException($"Saison endet beim Nachspielen vor Tag {target}.");
            CurrentDay++;
        }

        foreach (var league in Enum.GetValues<League>())
            if (Cups.Schedules[league].Count > 0 && OriginalImport.NextMatchDay(save, league) - 1 != Math.Min(Cups.PlayedMatchDays, Cups.Schedules[league].Count)
                && !National.WorldOnly && !RegularSeasonOver)
                throw new InvalidDataException(
                    $"Spieltag {OriginalImport.NextMatchDay(save, league)} (DGROUP 0x7A9) passt nicht zu Tag {target} ({Cups.PlayedMatchDays} gespielt).");
        Seasons.OpenDay(CurrentDay); // Tageswechsel zum gesicherten Tag, vor dem Überschreiben mit den Werten des HOK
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
            Cups.Results.RemoveAll(r => r.MatchDay == matchDay);
            return;
        }
        foreach (var (league, days) in Cups.Schedules)
        {
            if (matchDay > days.Count)
                continue;
            var matches = days[matchDay - 1].Matches;
            for (var k = 0; k < matches.Count; k++)
            {
                var (home, away) = matches[k];
                var index = Cups.Results.FindIndex(r => r.League == league && r.MatchDay == matchDay && r.Home == home && r.Away == away);
                if (index < 0)
                    throw new InvalidOperationException($"Ergebnis {league} Spieltag {matchDay} Paarung {k} fehlt.");
                var (hg, ag) = OriginalImport.LeagueResult(save, league, matchDay, k);
                Cups.Results[index] = Cups.Results[index] with { HomeGoals = hg, AwayGoals = ag };
            }
        }
    }

    // ---- (3) Belegte Felder übernehmen -------------------------------------------------------------------------

    /// <param name="asLoaded">Wirkung des Ladens auf den Manager am Zug mit im Zug umgeschalteter Automatik (Neuaufstellung, Teamwerte)
    /// nachbilden; false liefert den gesicherten Stand.</param>
    private void ApplyOriginal(OriginalSaveGame save, int[] clubOf, ClubDatabase database, bool asLoaded)
    {
        National.KeepForeignNames(database); // Ausländer am nächsten Saisonwechsel (CupsNational.GameState.cs)
        ApplyTeamValues(save, clubOf);
        National.KeepNationSlotOrder(save, clubOf); // Satzfolge der Länder ohne WM (CupsWorld.cs)
        KeepTableResidue(save, clubOf); // Tabellensätze der Vereine ohne Liga (CompetitionResidue.cs)
        KeepHighscoreKey(BinaryPrimitives.ReadUInt16LittleEndian(save.Block("0256"))); // Schlüssel der Bestenliste (ManagerResidue.cs)
        KeepPairsResidue(save.Block("5D7B")); // Paarungszeile (CompetitionResidue.cs)
        KeepAutoLineupResidue(save.Block("0375")); // „automatisch aufstellen“ umgeschaltet (ManagerResidue.cs)
        KeepNationRecordResidue(save, clubOf); // Felder vom letzten Länderspiel (NationalTeamResidue.cs)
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
        Matches.ApplyNationFields(save, clubOf); // (MatchEngine.National.Record.cs)
        ApplyMessages(save, pool); // (OriginalImport.Messages.cs)
        KeepMessageResidue(save.Block("D294")); // Nachrichtenspeicher (GameState.MessageResidue.cs)
        ApplyCups(save, clubOf); // (OriginalImport.Cups.cs)
        Cups.KeepDebCupRoundAtImport(); // Runde des Nachspielens zu 965B+0xE6 (CupsDeb.cs)
        KeepGroupResidue(save); // (CompetitionResidue.cs)
        ApplyPostseason(save, clubOf); // (OriginalImport.Playoffs.cs)
        ApplyStartPlaces(save, clubOf); // (OriginalImport.Playoffs.cs)
        ApplyTitleHolders(save, clubOf); // (OriginalImport.Cups.cs)
        ApplyInterpretedFields(save, clubOf); // (OriginalImport.ManagerAreas.cs)
        KeepPoolResidue(save.Block("far:8253")); // (SquadResidue.cs)
        KeepSquadResidue(save.Block("5DC3")); // (SquadResidue.cs)
        KeepLineResidue(save.Block("5DC3")); // Reihenbyte der Sätze 4 und 5 (SquadResidue.cs)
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
            // [ORIGINAL] Energie der Reihen 0x1E–0x25 (am Vereinsplatz, Squad.Strength.cs).
            for (var i = 0; i < Club.LineEnergyFields; i++)
                club.SetStoredLineEnergy(i, r[0x1E + i]);
            if (National.WorldOnly && Seasons.IsClubManaged(club.Index))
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
            // Nachspielen ab (FILE03/FILE16A/FILE44/FILE53). Länder: ApplyNationFields.
            if (!TransferMarket.IsNationalTeam(club))
            {
                club.Tactics.ImportMatchFields(r); // (OriginalImport.National.cs)
            }
        }
    }
}
