using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class SquadModule
{
    internal static void WritePoolEntry(byte[] pool, int index, Player p, byte owner, int clubSlot, Dictionary<string, byte[]> names)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        // [ORIGINAL] Namen aus der Datenbank kopiert das Original roh (Ö meist 0x99, BRANNSTRÖM als 0x5C; FILE01); andere Namen in der
        // Schreibweise der Stände (OriginalSaveWriter.Encode).
        // Das ganze Feld schreiben (Name, Endnull, Rest 0), sonst bleibt ein vorher hier geschriebener Name stehen.
        e[..0x12].Clear();
        if (names.TryGetValue(p.Name, out var raw))
            raw.AsSpan(0, Math.Min(raw.Length, 0x11)).CopyTo(e);
        else
            OriginalSaveWriter.Name(p.Name, 0x12).CopyTo(e);
        e[0x12] = OriginalExport.Byte(p.Talent);
        e[0x13] = (byte)(p.IsForeigner ? 1 : 0);
        e[0x14] = OriginalExport.Byte(p.Age);
        // [ORIGINAL] Pool +0x15/+0x16 = Poolwerte (Drift 0x054D9 auch bei Spielern mit Kaderplatz, A714).
        e[0x15] = OriginalExport.Byte(p.PoolStrengths.Condition);
        e[0x16] = OriginalExport.Byte(p.PoolStrengths.Technique);
        e[0x17] = OriginalExport.Byte(p.PoolForm ?? p.Form); // A066
        e[0x18] = OriginalExport.Byte(p.RoleValue); // [ORIGINAL] Pool +0x18 (K11, Player.RoleValue)
        e[0x19] = OriginalExport.Byte(p.Caps);
        e[0x1A] = owner;
        e[0x1D] = (byte)clubSlot;
        BitConverter.GetBytes((ushort)Math.Clamp(p.Role == PlayerRole.Goalkeeper ? p.GoalieMinutes : p.Assists, 0, ushort.MaxValue))
            .CopyTo(e[0x1F..]);
    }

    /// <summary>
    /// Pool +0x1B Tore bzw. Gegentore und +0x1C Spiele (je ein Byte) eines Poolplatzes ohne Managerkader; Umkehrung von
    /// <c>ApplyPoolStatistics</c>. Die Vorlagen bzw. Minuten (+0x1F) schreibt <see cref="WritePoolEntry"/>.
    /// </summary>
    internal static void WritePoolStatistics(byte[] pool, int index, Player p)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        e[0x1B] = OriginalExport.Byte(p.Role == PlayerRole.Goalkeeper ? p.GoalsAgainst : p.Goals);
        e[0x1C] = OriginalExport.Byte(p.Games);
    }

    /// <summary>
    /// Pool +0x1B Tore und +0x1C Spiele eines Spielers im Managerkader. [ORIGINAL] Die Spielabrechnung 0x544C0 zählt je Spiel der
    /// Liga (Wettbewerb 0) neben dem Kaderplatz +0x06 auch Pool +0x1C hoch (Datei 0x54937–0x54948), ein Tor zählt am Poolsatz +0x1B
    /// (Datei 0x542AC–0x542F0, ebenfalls nur Wettbewerb 0); an allen Ständen FILE01–FILE93 und im Verlauf FILE52 TAG01–08 gleich Kaderplatz +0x06 bzw. +0x03 (Ligatore
    /// der Feldspieler). Beim Torhüter kopiert erst die Rangliste 0x25E30 die Gegentore nach +0x1B (Datei 0x25E6E, gekappt auf 99,
    /// FILE39–FILE43 Pool 3: 99); eine Anzeige, die das Remake nicht nachbildet (AGENTS.md §4). [APPROX] Der Export schreibt den Wert
    /// des importierten Stands (<see cref="KeptPoolByte"/>), ohne Import 0. Spiele in Play-offs und Aufstiegsrunde zählen nur am
    /// Kaderplatz (<see cref="Player.PlayoffGames"/>).
    /// </summary>
    internal void WriteManagerPoolStatistics(byte[] pool, int index, Player p, ReadOnlySpan<byte> slot)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        e[0x1B] = p.Role != PlayerRole.Goalkeeper ? slot[0x03] : KeptPoolByte(index, 0x1B);
        e[0x1C] = OriginalExport.Byte(slot[0x06] - p.PlayoffGames);
    }

    /// <summary>Kaderplatz (0x34 Byte) aus einem Spieler; Umkehrung von <c>ApplySlot</c>.</summary>
    internal void WriteSlot(Span<byte> s, Player p, int poolIndex, int[] slotOf, Club? club)
    {
        s[0x00] = OriginalExport.Byte(p.Penalties5);
        s[0x01] = OriginalExport.Byte(p.Penalties2);
        if (p.Role == PlayerRole.Goalkeeper)
        {
            // [APPROX] Gegentore ohne Wettbewerb: alles in die Liga (+0x03); Vereinswert +0x22 bleibt 0 (FILE05, FILE41).
            s[0x03] = OriginalExport.Byte(p.GoalsAgainst);
        }
        else
        {
            s[0x03] = OriginalExport.Byte(p.Goals - p.CupGoals - p.EuropeGoals);
            s[0x04] = OriginalExport.Byte(p.CupGoals);
            s[0x05] = OriginalExport.Byte(p.EuropeGoals);
            BitConverter.GetBytes((short)(s[0x03] + p.ClubGoalsCarry)).CopyTo(s[0x22..]);
            BitConverter.GetBytes((short)(s[0x04] + p.ClubCupGoalsCarry)).CopyTo(s[0x24..]);
            BitConverter.GetBytes((short)(s[0x05] + p.ClubEuropeGoalsCarry)).CopyTo(s[0x26..]);
        }
        s[0x06] = OriginalExport.Byte(p.Games - p.CupGames - p.EuropeGames);
        s[0x07] = OriginalExport.Byte(p.CupGames);
        s[0x08] = OriginalExport.Byte(p.EuropeGames);
        BitConverter.GetBytes((short)(s[0x06] + p.ClubGamesCarry)).CopyTo(s[0x1C..]);
        BitConverter.GetBytes((short)(s[0x07] + p.ClubCupGamesCarry)).CopyTo(s[0x1E..]);
        BitConverter.GetBytes((short)(s[0x08] + p.ClubEuropeGamesCarry)).CopyTo(s[0x20..]);
        var flags = 0;
        if (p.InjuredGames > 0)
        {
            flags |= 0x02;
            s[0x0D] = OriginalExport.Byte(p.InjuredGames);
        }
        // [ORIGINAL] Art der letzten Verletzung, auch nach der Heilung (0x7C12 lässt +0x17 stehen; Player.InjuryKind).
        if (p.InjuryKind >= 0)
            s[0x17] = OriginalExport.Byte(p.InjuryKind);
        if (p.UnsolicitedOffer is { } offer && club is not null)
        {
            flags |= 0x40;
            s[0x16] = (byte)slotOf[offer.Index];
        }
        else if (club is not null && p.OfferClubResidue is { } former)
            s[0x16] = (byte)slotOf[former.Index]; // [ORIGINAL] Verein eines erloschenen Angebots (SquadResidue.cs)
        s[0x09] = (byte)flags;
        s[0x0B] = OriginalExport.Byte(p.ContractYears);
        if (club is not null && p.OnLoan && p.Loan is { } loan)
            s[0x0C] = (byte)(0x80 | (slotOf[loan.Origin.Index] & 0x7F));
        s[0x0E] = OriginalExport.Byte(p.TrendScore);
        s[0x02] = OriginalExport.Byte(p.PlayedLine); // A093: eingespielte Reihe (Squad.SlotValues.cs)
        s[0x0F] = (byte)poolIndex;
        s[0x10] = OriginalExport.Byte(p.Condition);
        s[0x11] = OriginalExport.Byte(p.Technique);
        s[0x12] = OriginalExport.Byte(p.Form);
        s[0x13] = OriginalExport.Byte(p.Strain);
        s[0x14] = OriginalExport.Byte(p.TrendControl);
        s[0x18] = p.Notice switch
        {
            ContractNotice.Retiring => 0x80,
            ContractNotice.Offered => OriginalExport.Byte(100 + p.NoticeYears),
            _ => OriginalExport.Byte(p.NegotiationLock),
        };
        // [ORIGINAL] +0x1A Bit 7 „hat gespielt“ und +0x1B Energie vom letzten Spiel (Player.Slot.cs). [APPROX] Ohne festgehaltenes
        // Spiel nach dem ersten Tag 90, sonst 0.
        s[0x1A] = (byte)(p.PlayedLastMatch ? 0x80 : 0);
        s[0x1B] = (byte)(p.MatchEnergy ?? (_game.CurrentDay > 0 || _game.Season > GameState.FirstSeason ? 90 : 0));
        s[0x19] = (byte)((p.HiddenSkill1 & 0x0F) | ((p.HiddenSkill2 & 0x0F) << 4));
        BitConverter.GetBytes(p.MonthlySalaryThirds).CopyTo(s[0x28..]);
        var price = (uint)Math.Min(p.PurchasePrice * 3L, 0x7FFF_FFFF) | (p.InsuranceLocked ? 0x8000_0000u : 0);
        BitConverter.GetBytes(price).CopyTo(s[0x2C..]);
        BitConverter.GetBytes(p.InsurancePremiumThirds).CopyTo(s[0x30..]);
    }

    /// <summary>Modi 0xA6FB/0xA707/0xA701 + Satz, Werte 0xCAE9 + 0x30 · Satz, Minuten 0xCC43 + 8 · Satz, Umrechnung 0xCC73 + 8 · Satz (Umkehrung von <c>ApplyTacticValues</c>).</summary>
    internal static void WriteTacticValues(OriginalSaveWriter w, Tactics tactics, int record)
    {
        w.Block("A6FB")[record] = (byte)tactics.EffortMode;
        w.Block("A707")[record] = (byte)tactics.AttackMode;
        w.Block("A701")[record] = (byte)tactics.LineChange;
        var values = w.Block("CAE9");
        for (var b = 0; b < Tactics.Blocks; b++)
            for (var i = 0; i < Tactics.Situations; i++)
            {
                values[0x30 * record + 6 * b + i] = OriginalExport.Byte(tactics.Effort(b, (ScoreSituation)i));
                values[0x30 * record + 0x18 + 6 * b + i] = OriginalExport.Byte(tactics.Attack(b, (ScoreSituation)i));
            }
        var minutes = w.Block("CC43");
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < Lineup.Blocks; line++)
                minutes[8 * record + 4 * part + line] = OriginalExport.Byte(tactics.Minutes(line, part == 1));
        // [ORIGINAL] Umrechnung, die 0x48E62 beim Verlassen des Taktikbildschirms gesichert hat (Squad.Tactics.MatchCarryOver.cs).
        var quota = w.Block("CC73");
        for (var i = 0; i < 2 * Tactics.Blocks; i++)
            quota[8 * record + i] = OriginalExport.Byte(tactics.SavedMinuteQuota(i));
    }

    /// <summary>
    /// Vereinssätze far:9657 + 0x3D · Satz (Feldkarte „Vereine, Teamwerte“).
    /// <list type="bullet">
    /// <item>[ORIGINAL] +0x00 Name (0x16 Byte), +0x17 Tagesform, +0x18–0x1D Teamwerte absolut (Import <c>ApplyTeamValues</c>); im Modus
    ///   „nur Weltkugel“ trägt der Satz des Managervereins den Namen des Landes (FILE11, Datei 0x5B556).</item>
    /// <item>[ORIGINAL] +0x16: Manager + 1 beim Managerverein (FILE01: KÖLNER EC 1, FILE09: 1 und 2), 6 Land mit Bundestrainer im Amt (Datei 0x55494), sonst 0.</item>
    /// <item>[ORIGINAL] +0x2D, +0x27–0x2B und +0x35–0x3A: Anzeige „AUTOM.“ (Spielvorbereitung 0x8365; Taktikbildschirm Datei
    ///   0x48003/0x48650), auch in den Sätzen der Länder (FILE19).</item>
    /// <item>[ORIGINAL] +0x26 Einsatz und +0x2C Bits 4–6 Angriff des letzten Spiels der Vereine mit Kader (<see cref="Tactics.MatchEffort"/>);
    ///   [APPROX] +0x2D = +0x26. +0x2C Bits 0–3 und 7, +0x2F, +0x31–0x33 vom Spielende (<see cref="Tactics.MatchSkaters"/>).</item>
    /// <item>[ORIGINAL] +0x34 Logo (<see cref="DatabaseClub.LogoNumber"/>, beim Managerverein + 0x80; FILE01: KÖLNER EC 0x8C) und
    ///   +0x3B/+0x3C Farbcode (<c>kb\23</c> 0x0000, niederes Byte zuerst), an FILE01–FILE41 gegen die Datenbank geprüft; Name, Logo
    /// und Farbcode aus dem Satz der Kennung (<see cref="ClubIdentity"/>, nach einem Platztausch der eingetauschte Verein).
    ///   [ORIGINAL] +0x1E–0x25 Energie der Reihen (<see cref="Club.StoredLineEnergy"/>; 0x1E zugleich dritter Formwurf der Wanderung).</item>
    /// </list>
    /// </summary>
    internal void WriteClubRecords(OriginalSaveWriter w, int[] slotOf, ClubDatabase? database, byte[]? raw)
    {
        var records = w.Block("far:9657");
        var managerClubs = _game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var managerOf = _game.Managers.Select((m, i) => (m.ClubIndex, i)).GroupBy(x => x.ClubIndex).ToDictionary(g => g.Key, g => g.First().i);
        var nation = _game.National.NationalCoach?.Nation ?? NationalTeams.Germany;
        foreach (var club in _game.Clubs)
        {
            var at = slotOf[club.Index] * OriginalSaveGame.ClubRecordLength;
            var r = records.AsSpan(at, OriginalSaveGame.ClubRecordLength);
            // nach einem Platztausch (neuer Manager) trägt der Satz die Kennung des eingetauschten Vereins.
            var identity = database is null ? club.Index : ClubIdentity.Of(database, club);
            var worldName = _game.National.WorldOnly && club.Index == _game.Managers[0].ClubIndex;
            var name = worldName ? _game.Clubs[nation].Name : club.Name;
            var nameIndex = worldName ? nation : identity;
            var nameBytes = raw is not null && database is not null && nameIndex < database.Clubs.Count && name == database[nameIndex].Name
                ? OriginalExport.DatabaseClubName(raw, nameIndex)
                : OriginalSaveWriter.Name(name, OriginalImport.ClubNameLength);
            if (worldName && raw is not null && database is not null && identity < database.Clubs.Count)
            {
                // [ORIGINAL] Modus „nur Weltkugel“: Der Name des Landes steht mit seinem Nullbyte über dem Namen des Vereins, dahinter
                // bleibt der Rest des Vereinsnamens stehen (FILE92 Satz 33, FILE93 Satz 27: „DEUTSCHLAND\0BERLIN“).
                var own = OriginalExport.DatabaseClubName(raw, identity);
                var length = Array.IndexOf(nameBytes, (byte)0);
                nameBytes.AsSpan(0, (length < 0 ? nameBytes.Length - 1 : length) + 1).CopyTo(own);
                nameBytes = own;
            }
            nameBytes.CopyTo(r);
            r[0x16] = (byte)(managerOf.TryGetValue(club.Index, out var m) ? m + 1
                : _game.National.NationalCoach is { } coach && coach.Nation == club.Index ? 6 : 0);
            // [ORIGINAL] 0x18–0x1B absolut (Lader 0x2EF1B, Wanderung 0x9D1B); das Remake führt die Abweichung vom Datenbankwert, der
            // Export schreibt Datenbankwert + Abweichung wie MatchEngine.ClubFieldValues (Gegenstück).
            if (club.TeamValues is { } v)
            {
                var (defense, attack) = MatchEngine.ClubFieldValues(club);
                r[0x17] = OriginalExport.Byte(v.DayForm);
                r[0x18] = OriginalExport.Byte(defense.Condition);
                r[0x19] = OriginalExport.Byte(attack.Condition);
                r[0x1A] = OriginalExport.Byte(defense.Technique);
                r[0x1B] = OriginalExport.Byte(attack.Technique);
                r[0x1C] = OriginalExport.Byte(v.DefenseForm);
                r[0x1D] = OriginalExport.Byte(v.AttackForm);
            }
            _game.National.WriteCoachNationRatings(r, club);
            if (!(_game.National.WorldOnly && club.Index == _game.Managers[0].ClubIndex))
            {
                var tactics = MatchEngine.FieldTactics(_game, club); // Länder: Satz des Landes
                // [ORIGINAL] Einsatz 0x26 und Angriff 0x2C Bits 4–6 des letzten Spiels (Gegenstück zu ApplyTeamValues); die übrigen
                // Bits von 0x2C (Modus 0–2, Torhüter draußen Bit 3, Favorit Bit 7) vom Ende des letzten Spiels (Squad.Tactics.MatchCarryOver.cs).
                r[0x26] = OriginalExport.Byte(tactics.MatchEffort);
                r[0x2C] = (byte)((tactics.MatchAttack << 4) | tactics.MatchLineMode
                                 | (tactics.GoaliePulledAtEnd ? 0x08 : 0) | (tactics.MatchFavorite ? 0x80 : 0));
                // [ORIGINAL] Anzeige „AUTOM.“ (Gegenstück zu ApplyTeamValues): Grundwert 0x2D, Zuschläge 0x27–0x2B, Angriff 0x35–0x3A
                // (0x8365; 0x26 weicht davon nur beim Gegner einer Managerpaarung ab, 0x939A ändert es je Minute: FILE03 55/40).
                // [REMAKE] Taktiken älterer Spielstände ohne diese Anzeige schreiben 0x26 nach 0x2D und Zuschläge 0.
                if (tactics.KeepsLastAutoLine)
                {
                    r[0x2D] = OriginalExport.Byte(tactics.ExportAutoEffort(0));
                    for (var i = 1; i < Tactics.Situations; i++)
                        r[0x26 + i] = OriginalExport.Byte(tactics.ExportAutoEffort(i));
                    for (var i = 0; i < Tactics.Situations; i++)
                        r[0x35 + i] = OriginalExport.Byte(tactics.ExportAutoAttack(i));
                }
                else
                    r[0x2D] = r[0x26];
                // [ORIGINAL] Reihen auf dem Eis 0x2E/0x30 und ihre Minuten 0x2F/0x31, Feldspieler 0x32 und Strafbank 0x33 vom Ende
                // des letzten Spiels (Squad.Tactics.MatchCarryOver.cs).
                r[0x2E] = (byte)tactics.MatchDefenseLine;
                r[0x2F] = (byte)tactics.MatchLineMinutes(0);
                r[0x30] = (byte)tactics.MatchAttackLine;
                r[0x31] = (byte)tactics.MatchLineMinutes(1);
                r[0x32] = (byte)tactics.MatchSkaters;
                r[0x33] = (byte)tactics.MatchPenaltyBox;
            }
            else
                _game.National.WriteNationRecordResidue(r, club); // Satz mit dem Namen des Landes (NationalTeamResidue.cs)
            // [ORIGINAL] Energie der Reihen 0x1E–0x25 (Squad.Strength.cs).
            for (var i = 0; i < Club.LineEnergyFields; i++)
                r[0x1E + i] = (byte)club.StoredLineEnergy(i);
            if (database is not null && identity < database.Clubs.Count)
            {
                var db = database[identity];
                if (identity < ClubDatabase.ClubsWithSquad && db.LogoNumber >= 0)
                    r[0x34] = (byte)(db.LogoNumber | (managerClubs.Contains(club.Index) || (_game.National.WorldOnly && club.Index == nation) ? 0x80 : 0));
                r[0x3B] = (byte)db.ColorCode;
                r[0x3C] = (byte)(db.ColorCode >> 8);
            }
        }
    }
}
