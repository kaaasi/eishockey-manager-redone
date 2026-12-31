using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class NationalModule
{
    /// <summary>
    /// Nationalkader des Bundestrainers. [ORIGINAL] Kaderplätze Satz 5 (DGROUP 0x5DC3 + 5 · 0x618) in Platzfolge:
    /// +0x0F Poolindex, +0x10–0x13 Kondition, Technik, Form, Belastung, +0x15 Reihe (Bit 0x80 Sturm), +0x0A eingesetzt; Taktik
    /// DGROUP 0xA6FB/0xA707/0xA701 + 5, 0xCAE9 + 0x30 · 5, 0xCC43 + 8 · 5 (FILE18–FILE20, FILE47–FILE49A).
    /// <list type="bullet">
    /// <item>[ORIGINAL] Bundestrainer im Amt, wenn der Vereinssatz des Landes (DGROUP 0x6AC) +0x16 = 6 ist (Ernennung Datei 0x55494,
    ///   Amtsende 0x55752); Manager in Satz 5 +0xEB (0x554B1), Land in Satz 5 +0x14 (0x55485). DGROUP 0xD0BA + Manager ist nur das
    /// Kennzeichen „Ernennung steht an“ (0x54D19 → 1, nach der Ernennung 0x554BA → 0) und deshalb an allen Ständen 0
    ///   (FILE11/FILE18–21/FILE47–49A: +0x16 = 6, +0xEB = 0; FILE05: 0 / 50).</item>
    /// <item>[ORIGINAL] Freundschaftsspiele: Zahl DGROUP 0xD0C1, je Spiel Heim 0xD0DB, Gast 0xD0D3, Heimtore 0xD0CB, Gasttore 0xD0C3
    ///   (Schreiber 0x3C248–0x3C288 mit dem Ergebnis von 0x30365 = Heimtore &lt;&lt; 8 | Gasttore; FILE19: Deutschland – Schweden 2:1).
    ///   [APPROX] Der Wertebonus des Spiels steht nicht im HOK (0).</item>
    /// <item>[ORIGINAL] Anzeige unter „AUTOM.“ der Nationalteam-Taktik aus dem Vereinssatz des Landes (+0x26–0x2B Einsatz, +0x35–0x3A
    ///   Angriff, Spielvorbereitung 0x8365; FILE19), eigene Werte aus Satz 5 – ohne Bundestrainer in der Taktik des Landes
    ///   (<c>_vacantNationalTactics</c>).</item>
    /// <item>[ORIGINAL] Jeder Platz des Satzes 5 wird ein eigener Kaderplatz (<see cref="NationalSquadMember"/>, A412): Werte,
    ///   Belastung, Zähler und Verletzung aus Satz 5; der Spieler im Verein bzw. Pool behält seine eigenen (Satz 0–4, Pool).</item>
    /// <item>[APPROX] Pool +0x1D eines Nominierten zeigt das Land (FILE18: alle 54); Verein des Mitglieds ist bei Kaderspielern
    ///   eines Managers dessen Verein, sonst der Poolverein.</item>
    /// </list>
    /// </summary>
    internal void ApplyNationalSquad(OriginalSaveGame save, int[] clubOf, Dictionary<int, Player> pool,
        Dictionary<int, Player> squadPlayers)
    {
        // A009 (Schema 41): „automatisch aufstellen“ des Bundestrainers = Satz 5 im Block 0375 (0x375 + 2 · 5 aktuell, 0x380 gesichert).
        // [APPROX] Der Zug gilt als nicht offen (wie nach der Migration 40 → 41): Es zählt der gesicherte Wert 0x380.
        _nationalAutoLineupSaved = save.Block("0375")[2 * OriginalImport.NationalRecord + 1] != 0;
        ApplyNationalCoachOffice(save, clubOf);
        // [ORIGINAL] Über-/Unterzahl-Zähler des Satzes 5 auch ohne Amt (CupsNational.ManagerRecord.cs).
        var record5 = save.Block("965B").AsSpan(OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength + 0x177);
        Span<int> residue = stackalloc int[PowerPlay.Count];
        for (var k = 0; k < residue.Length; k++)
            residue[k] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(record5[(2 * k)..]);
        SetNationalPowerPlayResidue(residue);
        // [ORIGINAL] Plätze der Freundschaftsspiele hinter der Zahl DGROUP 0xD0C1 bzw. ohne Amt: Reste früherer Ämter
        // (NationalTeamResidue.cs). Ein Platz mit Heim, Gast und Toren 0 gilt als nie belegt.
        int count = NationalCoach is null ? 0 : save.Block("D0C1")[0];
        for (var i = 0; i < NationalCoach.MaxFriendlies; i++)
        {
            int home = save.Block("D0DB")[i], away = save.Block("D0D3")[i], homeGoals = save.Block("D0CB")[i], awayGoals = save.Block("D0C3")[i];
            SetFriendlyResidue(i, i < count || (home | away | homeGoals | awayGoals) == 0 || home >= clubOf.Length || away >= clubOf.Length
                ? null
                : new FriendlyMatch(clubOf[home], clubOf[away], homeGoals, awayGoals, 0));
        }
        var nationRecord = save.Block("far:9657").AsSpan(save.Block("06AC")[0] * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength);
        // A494: [ORIGINAL] Kondition und Technik Deutschlands (+0x18 KA, +0x19 KS, +0x1A TA, +0x1B TS) hat 0x952C mit Manager 5 aus der
        // Aufstellung geschrieben; die Spielvorbereitung 0x8365 vergleicht damit (FILE18 → FILE19: 88/83 und 90/87 gegen SCHWEDEN 95/100
        // und 88/98 → Deutschland ungleich und schwächer). Ohne Bundestrainer stehen dort die ausgewürfelten Werte (Datei
        // 0x554D9–0x55533), auch in der Folgesaison (TAG01: 5C 5A 58 56). Die Form 0x1C/0x1D steht im Vereinsplatz (ApplyTeamValues).
        _germanyRatings = (nationRecord[0x18], nationRecord[0x1A], nationRecord[0x19], nationRecord[0x1B]);
        if (NationalCoach is not { } coach)
        {
            _vacantNationalTactics ??= Tactics.National();
            SquadModule.ApplyTacticValues(save, _vacantNationalTactics, OriginalImport.NationalRecord);
            return;
        }
        coach.ClearFriendlies();
        int friendlies = save.Block("D0C1")[0];
        for (var i = 0; i < Math.Min(friendlies, NationalCoach.MaxFriendlies); i++)
        {
            int home = save.Block("D0DB")[i], away = save.Block("D0D3")[i];
            if (home >= clubOf.Length || away >= clubOf.Length)
                throw new InvalidDataException($"Freundschaftsspiel {i + 1} (DGROUP 0xD0DB/0xD0D3) ohne Verein.");
            coach.AddFriendly(new FriendlyMatch(clubOf[home], clubOf[away], save.Block("D0CB")[i], save.Block("D0C3")[i], 0));
        }
        coach.ClearSquad();
        var lines = new List<(Player Player, int Line, bool Forward, bool Dressed)>();
        for (var i = 0; i < NationalCoach.MaxSquad; i++)
        {
            var s = OriginalImport.SquadSlot(save, OriginalImport.NationalRecord, i);
            int index = s[0x0F];
            if (index == 0 || !pool.TryGetValue(index, out var player) || coach.Contains(player))
                continue;
            var e = OriginalImport.PoolEntry(save, index);
            // [ORIGINAL] Satz 5 +0x0C = 0x80 + Satz des Vereins (FILE18: 0x81–0xA1); Pool +0x1D zeigt beim Nominierten das Land.
            var club = (s[0x0C] & 0x80) != 0 && (s[0x0C] & 0x7F) < clubOf.Length ? clubOf[s[0x0C] & 0x7F]
                : _game.Clubs.FirstOrDefault(c => c.Players.Contains(player))?.Index
                  ?? (e[0x1D] < clubOf.Length ? clubOf[e[0x1D]] : coach.Nation);
            var slot = _game.Squads.CreateNationalSlot(player, s, e, clubOf);
            coach.Add(player, club, slot);
            player = slot;
            lines.Add((player, s[0x15] & 0x0F, (s[0x15] & 0x80) != 0, s[0x0A] != 0));
        }

        // A875: [ORIGINAL] +0x15 bestimmt den Platz, nicht die Rolle – wie beim Verein (ApplyLineup, Datei 0x40478):
        // Sturm nach Bit 0x80, sonst Abwehr; ein Torhüter mit Reihe 1 ohne Bit auf den freien Torhüterplatz. Der dritte Spieler der
        // Abwehrhälfte in Reihe 1 steht auf dem sechsten Feldspielerplatz (Export OriginalExport.National.cs: +0x15 = 1 über FindSlot).
        // Vorher nach Player.Role mit zwei Abwehrplätzen: der sechste Feldspieler fiel beim Import heraus (nur eingesetzt), ein
        // Stürmer dort zählte als Stürmer der Reihe 1.
        var used = new Dictionary<(int Block, PlayerRole Role), int>();
        foreach (var (player, line, forward, _) in lines)
        {
            if (line is < 1 or > 3)
                continue;
            if (player.Role == PlayerRole.Goalkeeper && !forward && line == 1 && coach.Formation.Goalkeeper is null)
            {
                coach.PlaceFromSave(LineupSlot.Goalkeeper, player);
                continue;
            }
            var half = (line - 1, forward ? PlayerRole.Forward : PlayerRole.Defender);
            used.TryGetValue(half, out var n);
            LineupSlot? slot = forward
                ? n < Lineup.ForwardsPerBlock ? LineupSlot.Forward(line - 1, n) : null
                : n < Lineup.DefendersPerBlock ? LineupSlot.Defender(line - 1, n)
                : n == Lineup.DefendersPerBlock && line == 1 ? LineupSlot.SixthSkater
                : null; // [APPROX] kein dritter Abwehrplatz in den Reihen 2–3 (wie OriginalImport.ApplyLineup)
            if (slot is { } target && coach.PlaceFromSave(target, player) == LineupResult.Assigned)
                used[half] = n + 1;
        }
        foreach (var (player, line, forward, dressed) in lines)
        {
            if (coach.Formation.Contains(player))
                continue;
            if (dressed)
                coach.Dress(player);
            player.SetLastLine(line | (forward ? 0x80 : 0)); // Verletzter oder nicht Ausgewählter mit alter Reihe, Eingesetzter ohne Zelle
        }
        SquadModule.ApplyTacticValues(save, coach.Tactics, OriginalImport.NationalRecord);
        coach.TakeOverAutoLineup(_nationalAutoLineupSaved); // nach dem Aufstellen: Assign/Dress dürfen den Wert nicht verändern
        // A097: [ORIGINAL] Über-/Unterzahl-Zähler des Satzes 5 (965B + 5 · 0x1AF + 0x177, sechs Wörter wie bei
        // den Vereinsmanagern, OriginalImport.Statistics.cs).
        var coachRecord = save.Block("965B").AsSpan(OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength,
            OriginalSaveGame.ManagerRecordLength);
        for (var k = 0; k < coach.PowerPlayCounts.Length; k++)
            coach.PowerPlayCounts[k] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(coachRecord[(0x177 + 2 * k)..]);
    }

    /// <summary>
    /// Amt des Bundestrainers aus dem HOK (siehe <see cref="ApplyNationalSquad"/>): im Amt → Manager aus Satz 5 +0xEB mit der Taktik des
    /// Landes (wie <see cref="NationalModule.AppointNationalCoach"/>, aber ohne Etatbuchung – das Nationalkonto kommt aus Satz 5 +0x18F); nicht im
    /// Amt → kein Bundestrainer, die Taktik bleibt beim Land.
    /// </summary>
    private void ApplyNationalCoachOffice(OriginalSaveGame save, int[] clubOf)
    {
        var nation = save.Block("06AC")[0];
        var inOffice = save.Block("far:9657")[nation * OriginalSaveGame.ClubRecordLength + 0x16] == 6;
        var coachRecord = save.Block("965B").AsSpan(OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength, OriginalSaveGame.ManagerRecordLength);
        int manager = coachRecord[0xEB];
        if (inOffice && manager < _game.Managers.Count)
        {
            if (NationalCoach is { } current && current.Manager == manager)
                return;
            var coach = new NationalCoach(manager, nation < clubOf.Length ? clubOf[nation] : NationalTeams.Germany);
            NationalCoach = coach;
            HandNationalTacticsToCoach(coach);
            return;
        }
        if (NationalCoach is not null)
        {
            TakeNationalTacticsFromCoach();
            NationalCoach = null;
        }
    }

    /// <summary>
    /// Nach den Menüs des wieder geöffneten Markierungstags: [ORIGINAL] Datei 0x55332–0x553A0 ruft das Menü 0x55350 für jeden Manager
    /// ab dem gesicherten am Zug, danach zählt Datei 0x553A2 den Index weiter und geht über die Ernennung (Datei 0x55374–0x554CA, nur
    /// ohne Bundestrainer) zu den Würfen Deutschlands 0x554D9–0x5556D (ohne Bundestrainer, <see cref="NationalModule.RerollNationalRatings"/>), erst
    /// dann in die WM-Schleife 0x55570 mit deren Spielen. Derselbe Weg wie vor dem Sichern: Das Laden eines Stands vom Markierungstag
    /// würfelt also vor den WM-Spielen des ersten „Tag weiter“ erneut (Mitschnitt FILE84 Tag 1, Referenz-Repo
    /// <c>original/spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>: Nr 750 Faktor des Menüs von Manager 1,
    /// Nr 751–756 an 0x554FD/0x5552A/0x55557, ab Nr 757 die WM-Spiele). Im Remake ist der Tag nach dem Laden
    /// <see cref="SeasonCalendar.ClubSeasonEnd"/> + 1 mit <see cref="GameState.LoadCounterOffset"/> &gt; 0; der Hauptweg ohne Laden ernennt und
    /// würfelt schon an <see cref="SeasonCalendar.ClubSeasonEnd"/> (<c>OnDayManager</c>).
    /// </summary>
    internal void OnReopenedMarkerDayManager(int day)
    {
        if (_game.LoadCounterOffset > 0 && IsWorldCupEntryDay(day))
            OnNationalMarkerDay();
    }

    /// <summary>[ORIGINAL] Konto des Nationalteams: Satz 5 +0x18F (DGROUP 0xA055), Drittel-DM; Buchungsliste beginnt mit dem Stand.</summary>
    internal void ApplyNationalAccount(byte[] records)
    {
        var account = BinaryPrimitives.ReadInt32LittleEndian(records.AsSpan(5 * OriginalSaveGame.ManagerRecordLength + 0x18F)) / 3L;
        NationalBookings.Clear();
        NationalAccount = 0;
        if (account != 0)
            BookNational(NationalBookingKind.Carryover, account);
    }

    /// <summary>[ORIGINAL] DGROUP 0x22C: Sicherung des Schalters „WM-Spiele“ (CupsNational.cs).</summary>
    internal void ApplyWorldCupOptionSaved(OriginalSaveGame save) => _worldCupOptionSaved = save.Block("021D")[0x22C - 0x21D] != 0;

    /// <summary>[ORIGINAL] DGROUP 0x5CAB/0x5CAC vor dem ersten WM-Termin: Tore des letzten Freundschaftsspiels (<see cref="FriendlyRow"/>).</summary>
    internal void ApplyFriendlyRow(OriginalSaveGame save, int[] clubOf)
    {
        var row = save.Block("5C4B");
        var slots = OriginalImport.CupSlots(save, 3);
        FriendlyRow = save.Block("07A9")[5] == 0 && (row[0x60] | row[0x61]) != 0
            ? new FriendlyMatch(slots[0] < clubOf.Length ? clubOf[slots[0]] : 0, slots[1] < clubOf.Length ? clubOf[slots[1]] : 0,
                row[0x60], row[0x61], 0)
            : null;
    }

    /// <summary>
    /// Platzierungen der bisherigen Weltmeisterschaften (WM-Statistik) aus den Ländersätzen 52–63.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Je Land Bytefolge ab DGROUP 0x828B + 0x50 · Satz (Satz +0x34 im Block 0x8257, dieselben Bytes wie die
    ///   Platzfelder der Vereine), Byte k = Platz in WM k, 0 beendet die Folge (Datei 0x3B22F–0x3B245); Plätze 1–8 aus den
    ///   Platzierungsspielen, sonst 11 (Datei 0x311CF–0x31351).</item>
    /// <item>[ORIGINAL] FILE85: eine WM – RUSSLAND 1, SCHWEDEN 2, KANADA 3, DEUTSCHLAND 4, FINNLAND 5, SCHWEIZ 6, TSCHECHEI 7,
    ///   NORWEGEN 8, übrige 11 (Original `pixel_wm_statistik`: 8 P. … 1 P.).</item>
    /// <item>[APPROX] Die Reihenfolge der Länder mit Platz 11 führt das Original nicht; das Remake ordnet sie nach Satzplatz (sie
    ///   zählen nirgends).</item>
    /// </list>
    /// </summary>
    internal void ApplyWorldCupRankings(OriginalSaveGame save, int[] clubOf)
    {
        var table = save.Block("8257");
        var nations = Enumerable.Range(NationalTeams.First, WorldCup.Teams)
            .Where(slot => slot < clubOf.Length && clubOf[slot] < _game.Clubs.Count).ToList();
        if (nations.Count != WorldCup.Teams)
            return;
        byte Place(int slot, int k) => table[OriginalImport.TableField(OriginalImport.WorldCupPlacesField, slot) + k];
        var count = nations.Max(slot => Enumerable.Range(0, NationalModule.MaxWorldCupRankings).TakeWhile(k => Place(slot, k) != 0).Count());
        _worldCupRankings.Clear();
        for (var k = 0; k < count; k++)
            _worldCupRankings.Add([.. nations.OrderBy(slot => Place(slot, k) == 0 ? int.MaxValue : Place(slot, k)).Select(slot => clubOf[slot])]);
    }
}

public sealed partial class Tactics
{
    /// <summary>
    /// Felder vom letzten Spiel aus einem Vereinssatz (<paramref name="r"/>, 0x3D Byte), Vereine und Länder:
    /// <list type="bullet">
    /// <item>[ORIGINAL] Einsatz +0x26, Angriff +0x2C Bits 4–6 (Schreiber 0x8365, 0x939A, 0x38D96).</item>
    /// <item>[ORIGINAL] Anzeige „AUTOM.“: Grundwert +0x2D (der Taktikbildschirm holt ihn beim Öffnen nach +0x26 zurück, Datei
    ///   0x48003, und sichert ihn beim Verlassen, Datei 0x48650), Zuschläge +0x27–0x2B, Angriff +0x35–0x3A (0x8365).</item>
    /// <item>[ORIGINAL] Reihen auf dem Eis +0x2E/+0x30, Torhüter draußen +0x2C Bit 3,
    ///   Modus +0x2C Bits 0–2, Favorit Bit 7, Minuten +0x2F/+0x31, Feldspieler +0x32, Strafbank
    ///   +0x33 (Squad.Tactics.MatchCarryOver.cs).</item>
    /// </list>
    /// </summary>
    internal void ImportMatchFields(ReadOnlySpan<byte> r)
    {
        RecordMatchFields(r[0x26], (r[0x2C] >> 4) & 7);
        ReadOnlySpan<byte> shownEffort = [r[0x2D], r[0x27], r[0x28], r[0x29], r[0x2A], r[0x2B]];
        ImportAutoLine(shownEffort, r.Slice(0x35, Situations));
        RecordMatchLines(r[0x2E], r[0x30]);
        RecordMatchEnd(r[0x2C] & 7, (r[0x2C] & 0x80) != 0, r[0x2F], r[0x31], r[0x32], r[0x33], (r[0x2C] & 0x08) != 0);
    }

    /// <summary>Anzeige unter „AUTOM.“ (Grundwert und fünf Zuschläge) aus einem Original-Spielstand (Vereinssatz des Landes +0x26 bzw. +0x35).</summary>
    internal void ImportAutoLine(ReadOnlySpan<byte> effort, ReadOnlySpan<byte> attack)
    {
        if (_shownAutoEffort is null || _shownAutoAttack is null)
            return;
        for (var i = 0; i < Situations; i++)
        {
            _shownAutoEffort[i] = effort[i];
            _shownAutoAttack[i] = attack[i];
        }
    }
}
