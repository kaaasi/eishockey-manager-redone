using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Export eines Remake-Spielstands als Original-Spielstand <c>*.HOK</c>. Gegenstück zum
/// Import (<see cref="OriginalImport"/>) nach der Feldkarte in <c>docs/formate/spielstand-original.md</c> (Abschnitt „Feldkarte
/// Remake-Spielstand ↔ HOK“, Grundregeln 1–6 rückwärts):
/// <list type="number">
/// <item>Vereine: Satzplatz = <see cref="Slots"/> (Ligen in Satzfolge, deutsche Vereine ohne Liga, Länder in WM-Reihenfolge,
///   übrige nach Vereinsindex); alle Vereinsverweise laufen über diese Abbildung.</item>
/// <item>Spieler: Managerkader, Transfermarkt, Nationalkader und Pool einzeln (Kaderplätze 0x5DC3, Pool far:8253); die Kader der
///   Computervereine stehen im Original nicht im Spielstand, nur ihre Teamwerte far:9657 + 0x17 … 0x1D.</item>
/// <item>Geld: DM · 3 = Drittel-DM; Zeit: Zähler 0x3B7 = <see cref="GameState.Counter"/>, Saisonzähler 0x3BD = Saison − 1993.</item>
/// <item>[APPROX] Was die Feldkarte als N/U führt oder an keinem Stand gedeutet ist, schreibt der Export als Vorgabe des
///   Spielstarts (Werte, die an allen Ständen FILE01–FILE49A gleich sind) oder als 0; Einzelheiten je Feld im Code.</item>
/// </list>
/// Der Export verändert den Spielstand nicht (reine Abfrage, keine Zufallszüge aus <see cref="GameState.OriginalRandom"/>).
/// </summary>
public static partial class OriginalExport
{
    /// <summary>Plätze im Vereinsblock far:9657 (150 Sätze zu 0x3D Byte).</summary>
    public const int ClubSlots = ClubDatabase.TotalClubs;

    /// <summary>Ligaplätze (drei Ligen zu zwölf Sätzen) und deutsche Vereine ohne Liga (Sätze 36–47): Vereine mit Kader unter 48.</summary>
    public const int GermanSlots = 48;

    /// <summary>Exportiert ein Spiel als Dateiinhalt eines <c>*.HOK</c>.</summary>
    /// <param name="game">Spielstand (bleibt unverändert).</param>
    /// <param name="clubDatabase">Dateiinhalt der Vereinsdatenbank <c>kb\23</c> (Namen wie im Original, Farben und Logo der
    ///   Vereinssätze); null → Namen aus dem Spielstand, Farbe und Logo 0 <c>[APPROX]</c>.</param>
    /// <remarks>Spielstand-ID, Füllbyte und Startschlüssel folgen aus dem Inhalt (<see cref="OriginalSaveWriter.DeriveFromContent"/>):
    ///   gleicher Spielstand → gleiche Datei, verschiedene Stände → verschiedene IDs.</remarks>
    internal static byte[] Export(GameState game, byte[]? clubDatabase) =>
        Build(game, clubDatabase).ToArray();

    /// <summary>Wie <see cref="Export"/>, aber der Schreiber mit allen Blöcken im Klartext (Tests, Rundreise).</summary>
    internal static OriginalSaveWriter Build(GameState game, byte[]? clubDatabase)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (game.Managers.Count is < 1 or > GameSetup.MaxManagers)
            throw new InvalidOperationException($"Zahl der Manager {game.Managers.Count} lässt sich nicht exportieren.");
        var writer = new OriginalSaveWriter();
        game.WriteOriginal(writer, clubDatabase);
        writer.DeriveFromContent();
        return writer;
    }

    /// <summary>
    /// Vereinsname wie in der Datenbank (Rohbytes, die das Original beim Spielstart in den Vereinssatz kopiert; Umlaute teils als
    /// <c>[ \ ]</c>, teils CP437 wie „KÖLNER EC“ = 0x99): Vereine mit Kader ab 0x04AE + 523 · Index, übrige ab 0x876E + 23 · (Index − 64).
    /// </summary>
    public static byte[] DatabaseClubName(byte[] clubDatabase, int index)
    {
        var at = index < ClubDatabase.ClubsWithSquad
            ? ClubDatabase.SquadOffset + index * ClubDatabase.SquadRecordLength
            : ClubDatabase.EuropeanNamesOffset + (index - ClubDatabase.ClubsWithSquad) * ClubDatabase.NameLength;
        var raw = clubDatabase.AsSpan(at, ClubDatabase.NameLength);
        var end = raw.IndexOf((byte)0);
        var name = new byte[OriginalImport.ClubNameLength];
        raw[..Math.Min(end < 0 ? raw.Length : end, OriginalImport.ClubNameLength - 1)].CopyTo(name);
        return name;
    }

    /// <summary>
    /// Spielernamen der Datenbank (Kader der Vereine 0–63) als Text → Rohbytes ohne Nullbyte. Das Original kopiert sie beim Spielstart
    /// unverändert in den Pool (Ö meist 0x99, aber BRANNSTRÖM mit 0x5C; FILE01). Namen, deren Text mit verschiedenen Bytes vorkommt,
    /// fehlen (dann gilt <see cref="OriginalSaveWriter.Encode"/>).
    /// </summary>
    public static Dictionary<string, byte[]> DatabasePlayerNames(byte[] clubDatabase)
    {
        var names = new Dictionary<string, byte[]>();
        var ambiguous = new HashSet<string>();
        for (var club = 0; club < ClubDatabase.ClubsWithSquad; club++)
            for (var p = 0; p < ClubDatabase.SquadSize; p++)
            {
                var at = ClubDatabase.SquadOffset + club * ClubDatabase.SquadRecordLength + ClubDatabase.NameLength
                         + p * ClubDatabase.PlayerRecordLength;
                var field = clubDatabase.AsSpan(at, ClubDatabase.PlayerNameLength);
                var end = field.IndexOf((byte)0);
                var raw = (end < 0 ? field : field[..end]).ToArray();
                var text = GameText.Decode(raw);
                if (text.Length == 0 || ambiguous.Contains(text))
                    continue;
                if (names.TryGetValue(text, out var known) && !known.AsSpan().SequenceEqual(raw))
                {
                    names.Remove(text);
                    ambiguous.Add(text);
                }
                else
                    names[text] = raw;
            }
        return names;
    }

    /// <summary>
    /// Satzplatz je Vereinsindex (Umkehrung von Regel 1 und 2 des Imports).
    /// <list type="bullet">
    /// <item>0–35: die drei Ligen in Satzfolge (<see cref="LeagueOrder"/>).</item>
    /// <item>[APPROX] 36–47: deutsche Vereine mit Index unter 48 ohne Liga, nach Index (FILE01: Datenbankfolge).</item>
    /// <item>48–51: Leerplätze, 52–63: Länder in der Reihenfolge der WM (<see cref="WorldCup.Order"/>; die Tausche Datei 0x35EDD
    ///   vertauschen die Sätze), 64–149: Europapokal-Gegner nach Index (FILE01: Datenbankfolge).</item>
    /// </list>
    /// </summary>
    /// <param name="before">Satzfolge vor dem Saisonwechsel dieses Rückblicks (<see cref="SeasonModule.OutsidePlaces"/>).</param>
    public static int[] Slots(GameState game, SeasonRecord? before = null)
    {
        var slotOf = Enumerable.Repeat(-1, game.Clubs.Count).ToArray();
        var next = 0;
        void Put(int club)
        {
            if (slotOf[club] < 0)
                slotOf[club] = next++;
        }
        foreach (var league in Enum.GetValues<League>())
        {
            var order = LeagueOrder(game, league);
            if (order.Count != GameState.ClubsPerLeague)
                throw new InvalidOperationException($"{league}: {order.Count} Vereine – das Original führt je Liga genau 12.");
            foreach (var club in order)
                Put(club);
        }
        // [ORIGINAL] Vereine ohne Liga in der Satzfolge des importierten Stands (CupsWorld.cs), dann nach Index.
        foreach (var club in game.National.OutsideSlotOrder(before) ?? [])
            if (club < GermanSlots)
                Put(club);
        foreach (var club in game.Clubs.Where(c => c.Index < GermanSlots && slotOf[c.Index] < 0).Select(c => c.Index))
            Put(club);
        foreach (var club in Enumerable.Range(GermanSlots, NationalTeams.First - GermanSlots))
            Put(club);
        foreach (var club in NationRecords(game))
            Put(club);
        for (var club = 0; club < game.Clubs.Count; club++)
            Put(club);
        if (next != ClubSlots)
            throw new InvalidOperationException($"{next} Vereinssätze statt {ClubSlots}.");
        return slotOf;
    }

    /// <summary>Hat jede Liga die zwölf Vereine des Originals (sonst gibt es keine Satzfolge, <see cref="Slots"/>)?</summary>
    internal static bool HasOriginalLeagues(GameState game) => game.Clubs.Count == ClubSlots
        && Enum.GetValues<League>().All(l => LeagueOrder(game, l).Distinct().Count() == GameState.ClubsPerLeague);

    /// <summary>Verein je Satzplatz (Umkehrung von <see cref="Slots"/>); null ohne die Ligen des Originals.</summary>
    internal static int[]? ClubsBySlot(GameState game, SeasonRecord? before = null)
    {
        if (!HasOriginalLeagues(game))
            return null;
        var clubs = new int[game.Clubs.Count];
        var slotOf = Slots(game, before);
        for (var club = 0; club < slotOf.Length; club++)
            clubs[slotOf[club]] = club;
        return clubs;
    }

    /// <summary>
    /// Länder in der Folge der Vereinssätze 52–63: mit WM deren Ordnung (<see cref="WorldCup.Order"/>), sonst die des importierten
    /// Stands (<see cref="NationalModule.NationSlotOrder"/>), sonst nach Index.
    /// </summary>
    internal static IReadOnlyList<int> NationRecords(GameState game) =>
        game.Cups.WorldCup?.Order is { Count: WorldCup.Teams } order ? order
            : game.National.NationSlotOrder ?? Enumerable.Range(NationalTeams.First, WorldCup.Teams).ToList();

    /// <summary>
    /// Satzfolge einer Liga für den Export. Das Original rechnet den Spielplan aus der festen Tabelle 0x4E7C7 über die Satzfolge
    /// (re-nachtrag.md §4); das Remake bildet ihn je Saison aus <see cref="Schedule.Rounds"/> über die Platznummern 0–11 (nach einem
    /// Import und in neuen Spielen, A113: Satzfolge; ältere Spielstände: Rang des Vereinsindex). Damit Spielplan,
    /// Ergebnisse 0xA0CB und Tabelle im Original zusammen passen, gilt die Folge, deren Plan dem des Remakes gleicht: zuerst <see cref="SeasonModule.LeagueSlots"/>, sonst die Indexfolge.
    /// [APPROX] Passt keine (nur synthetische Spielstände), gilt <see cref="SeasonModule.LeagueSlots"/>.
    /// </summary>
    public static IReadOnlyList<int> LeagueOrder(GameState game, League league)
    {
        var stored = game.Seasons.LeagueSlots(league);
        var plan = game.Cups.Schedules.GetValueOrDefault(league);
        if (plan is null || plan.Count == 0)
            return stored;
        foreach (var candidate in new[] { stored, stored.Order().ToList() })
            if (PlanMatches(candidate, plan))
                return candidate;
        return stored;
    }

    private static bool PlanMatches(IReadOnlyList<int> order, IReadOnlyList<MatchDay> plan)
    {
        if (order.Count != GameState.ClubsPerLeague)
            return false;
        var rounds = Schedule.Rounds(Enumerable.Range(0, GameState.ClubsPerLeague).ToList(), rounds: plan.Count / 11);
        if (rounds.Count != plan.Count)
            return false;
        for (var d = 0; d < plan.Count; d++)
        {
            var expected = rounds[d].Matches.Select(p => (order[p.Home], order[p.Away])).ToList();
            if (!expected.SequenceEqual(plan[d].Matches))
                return false;
        }
        return true;
    }

    internal static void Write16(byte[] block, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(offset), (short)value);

    internal static void Write32(byte[] block, int offset, long value) =>
        BinaryPrimitives.WriteInt32LittleEndian(block.AsSpan(offset), (int)Math.Clamp(value, int.MinValue, int.MaxValue));

    /// <summary>DM → Drittel-DM (Regel 4 rückwärts), auf 32 Bit begrenzt.</summary>
    internal static long Thirds(long marks) => Math.Clamp(marks * 3, int.MinValue, int.MaxValue);

    internal static byte Byte(int value) => (byte)Math.Clamp(value, 0, 255);
}

public sealed partial class GameState
{
    /// <summary>Alle Blöcke eines HOK aus dem Spielstand (siehe <see cref="OriginalExport"/>).</summary>
    internal void WriteOriginal(OriginalSaveWriter w, byte[]? clubDatabase) =>
        Matches.WithTeamValues(() => WriteOriginalBlocks(w, clubDatabase));

    private void WriteOriginalBlocks(OriginalSaveWriter w, byte[]? clubDatabase)
    {
        var database = clubDatabase is null ? null : ClubDatabase.Parse(clubDatabase);
        var slotOf = OriginalExport.Slots(this);
        WriteHeaderAndSetup(w);
        Squads.WriteClubRecords(w, slotOf, database, clubDatabase);
        // [ORIGINAL] Vereinsname im Kopf = 0x13 Byte des Vereinssatzes des Managers samt Rest hinter dem Nullbyte (Datei
        // 0x5B5FF–0x5B632); im Modus „nur Weltkugel“ steht dort schon der Name des Landes über dem Vereinsnamen (Datei 0x5B54F–0x5B584).
        var records = w.Block("far:9657");
        for (var m = 0; m < w.Managers.Count; m++)
            w.Managers[m] = w.Managers[m] with
            {
                ClubBytes = records.AsSpan(slotOf[Managers[m].ClubIndex] * OriginalSaveGame.ClubRecordLength, OriginalSaveWriter.NameLength).ToArray(),
            };
        Cups.WriteLeague(w, slotOf);
        Finances.WriteManagers(w, slotOf);
        Statistics.WriteEternalStatistics(w, slotOf);
        Transfers.WriteSquadsAndPool(w, slotOf, clubDatabase);
        WriteOriginalRest(w, slotOf);
        Cups.WriteGroupResidue(w); // Reste abgeschlossener Gruppen (CompetitionResidue.cs)
        Cups.WriteCupsAndPostseason(w, slotOf);
        National.WriteNational(w, slotOf);
        Finances.WriteMessages(w);
        WriteInterpretedFields(w, slotOf); // (unten)
        Squads.WritePoolResidue(w.Block("far:8253")); // (SquadResidue.cs)
        Squads.WriteSquadResidue(w.Block("5DC3")); // (SquadResidue.cs)
        Squads.WriteAutoLineupResidue(w.Block("0375")); // (SquadResidue.cs)
        Squads.WriteLineResidue(w.Block("5DC3")); // (SquadResidue.cs)
    }

    // ---- Kopf, Setup, Datum, Optionen ------------------------------------------------------------------------------

    private void WriteHeaderAndSetup(OriginalSaveWriter w)
    {
        // Nach dem Laden eines am Markierungstag gesicherten Stands steht das Datum auf dem Finanztag (15. April, GameState.LoadQuirk.cs).
        var dateDay = FinanceTarget(CurrentDay);
        var date = SeasonCalendar.LayoutDate(dateDay);
        var year = SeasonCalendar.Year(dateDay, Season);
        var level = Managers[0].Level;
        w.HeaderYear = year;
        // [ORIGINAL] Option „Scrolling“ DGROUP 0x120 + m, unbenutzte Plätze mit dem Anfangswert 1.
        var scrolling = w.Block("0120");
        scrolling.AsSpan().Fill(1);
        foreach (var m in Managers)
        {
            scrolling[w.Managers.Count] = (byte)(m.Scrolling ? 1 : 0);
            w.Managers.Add(new OriginalSaveManagerHeader((int)Finance(m).CostLeague, National.WorldOnly, m.Name,
                National.WorldOnly && m == Managers[0] ? Clubs[NationalTeams.Germany].Name : Clubs[m.ClubIndex].Name));
        }

        // [ORIGINAL] Regler DGROUP 0x118–0x11B (Level, Dauer, Start-Liga, Start-Stärke), Spielende 0x5A14, 0xED8 = 5 − Level
        // (em.exe Datei 0x2988D). Ein Wert für alle Manager (Schema 42); [APPROX] Level/Stärke von Manager 0.
        var setup = w.Block("0118");
        setup[0] = (byte)level;
        setup[1] = (byte)Setup.Duration;
        setup[2] = (byte)Setup.StartLeague;
        setup[3] = (byte)(Setup.Managers.Count > 0 ? (int)Setup.Managers[0].StartStrength : (int)StartStrength.Mittelfeld);
        w.Block("0ED8")[0] = (byte)(5 - level);
        // [ORIGINAL] Spielende: Dauer 0 → 1994 (FILE09, FILE29), Dauer 3 „∞“ → 22222 (FILE01); [ORIGINAL] 1/2 → 1996/1998 (FILE28: 1996; Datei 0x29876–0x2987F: 0x5A14 := 1994 + 2 · Dauer).
        OriginalExport.Write16(w.Block("5A14"), 0, Setup.Duration switch
        {
            GameDuration.EineSaison => FirstSeason + 1,
            GameDuration.DreiSaisons => FirstSeason + 3,
            GameDuration.FuenfSaisons => FirstSeason + 5,
            _ => 22222,
        });
        // [ORIGINAL] Spielmodus DGROUP 0xD0B9 (1 nur Weltkugel, 2 nur Fahne, 4 beide).
        w.Block("D0B9")[0] = (byte)National.Mode;

        // [ORIGINAL] Datum DGROUP 0x5A20/0x5A1C/0x5A18 (Monat 0-basiert), Tageszähler 0x3B7 und Tagesindex 0xA969 (sonst gleich),
        // Saisonzähler 0x3BD, Saisonjahr 0x3BB (FILE01 1993, FILE14 1994). Nach dem Laden eines im Menü des
        // Markierungstags gesicherten Stands (LoadCounterOffset 1) steht der Zähler einen Tag weiter, der Index bleibt
        // (GameState.LoadQuirk.cs); das Original sichert dann Datum 15.04., Zähler 218, Index 216 – FILE84B (FILE84A geladen, „Neuer“,
        // gesichert; docs/vorlagen/dosbox-aufnahme.md Sitzung 5 A667). Vorher schrieb der Export Index 217 und Datum 14.04.; der
        // Import lehnte das ab. Mit Versatz 2 (Import von FILE84) bleibt der Index ebenso stehen (16.04., 219/216); jedes
        // weitere Laden zählt den Zähler weiter, nicht den Index. Ein im Menü des Markierungstags gesicherter Stand ohne dieses Laden
        // (Remake am 14. April, Import ohne Tageswechsel) trägt ebenso Index 216 (InMarkerDayMenu, GameState.LoadQuirk.cs).
        OriginalExport.Write32(w.Block("5A20"), 0, date.Day);
        OriginalExport.Write32(w.Block("5A1C"), 0, date.Month - 1);
        OriginalExport.Write32(w.Block("5A18"), 0, year);
        OriginalExport.Write32(w.Block("03B7"), 0, Counter(CurrentDay));
        OriginalExport.Write16(w.Block("A969"), 0, DayCounter.Of(CurrentDay) - (LoadCounterOffset > 0 || InMarkerDayMenu ? 1 : 0));
        OriginalExport.Write16(w.Block("03BD"), 0, Season - FirstSeason);
        OriginalExport.Write16(w.Block("03BB"), 0, Season);
        // [ORIGINAL] DGROUP 0xA8A0: Monat des letzten Tageslaufs (FinanceMonthly.cs).
        w.Block("A8A0")[0] = (byte)Finances.DayRunMonth;

        // [ORIGINAL] Optionen DGROUP 0x21D–0x229 (Berichte 0–8, Livemodus 9, Pokalanzeigen 10–12) und Tempo 0x262.
        var switches = w.Block("021D");
        for (var i = 0; i < Options.Reports.Count; i++)
            switches[i] = (byte)(Options.Reports[i] ? 1 : 0);
        switches[9] = (byte)Options.LiveMode;
        switches[10] = (byte)(Options.ShowDebCup ? 1 : 0);
        switches[11] = (byte)(Options.ShowEuropeanCup ? 1 : 0);
        switches[12] = (byte)(Options.ShowWorldCup ? 1 : 0);
        switches[13] = 1; // [APPROX] DGROUP 0x22A: an allen Ständen 1, Bedeutung offen
        OriginalExport.Write16(w.Block("0262"), 0, Options.MatchSpeed);

        // [APPROX] Blöcke ohne Deutung, an allen Ständen FILE01–FILE49A gleich: Vorgabe des Spielstarts.
        w.Block("D0E4").AsSpan().Fill(1);
        new byte[] { 7, 6, 5, 4, 3, 2 }.CopyTo(w.Block("022D"), 0);
        new byte[] { 0xB0, 0xFF, 0xCE, 0xFF, 0x9C, 0xFF, 0xC4, 0xFF, 0x50, 0x00, 0x32, 0x00, 0x46, 0x00, 0x3C, 0x00 }.CopyTo(w.Block("0246"), 0);
        // [ORIGINAL] Highscore-Schlüssel DGROUP 0x256 (Datei 0x28A2C ff.; 0 = keine Bestenliste; Highscore.cs).
        OriginalExport.Write16(w.Block("0256"), 0, ExportHighscoreKey);
        // [ORIGINAL] Konjunkturfaktor DGROUP 0x2C0 (an allen Ständen 110); Preisindex 0x2BC unten (Training).
        OriginalExport.Write32(w.Block("02C0"), 0, 110);
        // [ORIGINAL] DGROUP 0x178 + m: Managerkopf (WriteManagers), unbenutzte Plätze 0xFF (FILE01 06 FF FF FF, FILE09 03 0A FF FF).
        w.Block("0178").AsSpan().Fill(0xFF);

        // [ORIGINAL] Zahl der Manager DGROUP 0x386, Manager am Zug 0xA70E (5 = Bundestrainer). 0xA70D = 0xA70E an allen 72
        // Originalständen (Bericht §3; FILE73–FILE75: zwei Manager, Spieler1 am Zug → 0); vorher
        // Managerzahl − 1.
        w.Block("0386")[0] = (byte)Managers.Count;
        w.Block("A70E")[0] = (byte)(National.IsNationalTurnInExport ? OriginalImport.NationalRecord : CurrentManager);
        w.Block("A70D")[0] = w.Block("A70E")[0];
    }

    // Export der in em.exe gedeuteten Restfelder (Gegenstück ApplyInterpretedFields).

    private void WriteInterpretedFields(OriginalSaveWriter w, int[] slotOf)
    {
        // [ORIGINAL] DGROUP 0xA88D + p: Heimverein der gezeichneten Anzeigereihe (MatchDayTables.cs).
        var rows = w.Block("A88D");
        for (var p = 0; p < rows.Length; p++)
            rows[p] = Cups.ShownRowHome(p) switch
            {
                CompetitionModule.ShownRowNeverSet => 0,
                CompetitionModule.ShownRowEmpty => 0xFF,
                var club => (byte)slotOf[club],
            };
        // [ORIGINAL] DGROUP 0x22C: Sicherung des Schalters „WM-Spiele“ (CupsNational.cs).
        w.Block("021D")[0x22C - 0x21D] = (byte)(National.WorldCupOptionSaved ? 1 : 0);
        // [ORIGINAL] DGROUP 0x38B: Unterlegener des letzten DEB-Pokal-Endspiels (CupsDeb.cs).
        w.Block("038B")[0] = Cups.DebCupRunnerUp == CompetitionModule.NoDebCupFinal ? (byte)0 : (byte)slotOf[Cups.DebCupRunnerUp];
        // [ORIGINAL] DGROUP 0xCAE3 + Zug: gewählter Block des Taktikbildschirms (Squad.Tactics.cs).
        var blocks = w.Block("CAE3");
        for (var turn = 0; turn < blocks.Length; turn++)
            blocks[turn] = (byte)Squads.TacticsBlockOfTurn(turn);
        // [ORIGINAL] Managersatz +0xF0 (DGROUP 0x974B + 0x1AF · m): gespeicherter Managerwert (ManagerResidue.cs).
        for (var m = 0; m < Managers.Count; m++)
            w.Block("965B")[m * OriginalSaveGame.ManagerRecordLength + Manager.StoredManagerValueField] = (byte)Managers[m].StoredManagerValue;
    }

    /// <summary>
    /// Umkehrung des Managerbereich-Imports (<c>ApplyOriginalRest</c>): Börse, Aktienbesitz, Werbung, Trainingsplan, Taktik und
    /// „automatisch aufstellen“, Serien, Rekorde, Kopf-an-Kopf-Liste. Fundstellen wie dort.
    /// </summary>
    private void WriteOriginalRest(OriginalSaveWriter w, int[] slotOf)
    {
        Finances.WriteStocks(w);
        var contractNumber = 1;
        for (var m = 0; m < Managers.Count; m++)
        {
            var manager = Managers[m];
            var f = Finance(manager);
            var holdings = w.Block("D214");
            for (var i = 0; i < f.Holdings.Count; i++)
            {
                OriginalExport.Write32(holdings, 32 * m + 8 * i, f.Holdings[i].PurchaseCostThirds);
                OriginalExport.Write32(holdings, 32 * m + 8 * i + 4, f.Holdings[i].Count);
            }
            FinanceModule.WriteSponsoring(w, m, f.Sponsoring, ref contractNumber);
            var units = w.Block("A8A1");
            for (var day = 0; day < TrainingPlan.Days; day++)
                for (var unit = 0; unit < TrainingPlan.UnitsPerDay; unit++)
                    units[28 * m + day * TrainingPlan.UnitsPerDay + unit] = (byte)manager.Training[day, unit];
            if (m == 0)
                OriginalExport.Write32(w.Block("02BC"), 0, manager.Training.PriceIndex);
            if (!National.WorldOnly)
                SquadModule.WriteTacticValues(w, Clubs[manager.ClubIndex].Tactics, m);
            // [ORIGINAL] 0x375 + 2 · m aktuell, 0x376 + 2 · m gesichert (gleich außerhalb der Spiele des Tages).
            w.Block("0375")[2 * m] = w.Block("0375")[2 * m + 1] = (byte)(manager.AutoLineupEnabled ? 1 : 0); // A936
        }
        // [ORIGINAL] A614: nächste Vertragsnummer der Banden DGROUP 0x17C (Spielstart 1, FILE76 nach zwei Bandenverträgen 3).
        w.Block("017C")[0] = OriginalExport.Byte(contractNumber);
        if (Managers.Count > 0)
            OriginalExport.Write32(w.Block("02BC"), 0, Managers[0].Training.PriceIndex);
        else
            OriginalExport.Write32(w.Block("02BC"), 0, 100);
        National.WriteTeamTables(w, slotOf);
    }
}
