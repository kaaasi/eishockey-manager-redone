using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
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
    private void WriteClubRecords(OriginalSaveWriter w, int[] slotOf, ClubDatabase? database, byte[]? raw)
    {
        var records = w.Block("far:9657");
        var managerClubs = Managers.Select(m => m.ClubIndex).ToHashSet();
        var managerOf = Managers.Select((m, i) => (m.ClubIndex, i)).GroupBy(x => x.ClubIndex).ToDictionary(g => g.Key, g => g.First().i);
        var nation = National.NationalCoach?.Nation ?? NationalTeams.Germany;
        foreach (var club in Clubs)
        {
            var at = slotOf[club.Index] * OriginalSaveGame.ClubRecordLength;
            var r = records.AsSpan(at, OriginalSaveGame.ClubRecordLength);
            // nach einem Platztausch (neuer Manager) trägt der Satz die Kennung des eingetauschten Vereins.
            var identity = database is null ? club.Index : ClubIdentity.Of(database, club);
            var worldName = National.WorldOnly && club.Index == Managers[0].ClubIndex;
            var name = worldName ? Clubs[nation].Name : club.Name;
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
                : National.NationalCoach is { } coach && coach.Nation == club.Index ? 6 : 0);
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
            WriteCoachNationRatings(r, club);
            if (!(National.WorldOnly && club.Index == Managers[0].ClubIndex))
            {
                var tactics = MatchEngine.FieldTactics(this, club); // Länder: Satz des Landes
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
                WriteNationRecordResidue(r, club); // Satz mit dem Namen des Landes (NationalTeamResidue.cs)
            // [ORIGINAL] Energie der Reihen 0x1E–0x25 (Squad.Strength.cs).
            for (var i = 0; i < Club.LineEnergyFields; i++)
                r[0x1E + i] = (byte)club.StoredLineEnergy(i);
            if (database is not null && identity < database.Clubs.Count)
            {
                var db = database[identity];
                if (identity < ClubDatabase.ClubsWithSquad && db.LogoNumber >= 0)
                    r[0x34] = (byte)(db.LogoNumber | (managerClubs.Contains(club.Index) || (National.WorldOnly && club.Index == nation) ? 0x80 : 0));
                r[0x3B] = (byte)db.ColorCode;
                r[0x3C] = (byte)(db.ColorCode >> 8);
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] Land des Bundestrainers: 0x18–0x1B aus seiner Aufstellung (0x952C mit Manager 5, UpdateNationalTeamValues), über die
    /// Werte des Vereinssatzes geschrieben.
    /// </summary>
    private void WriteCoachNationRatings(Span<byte> r, Club club)
    {
        if (National.NationalCoach?.Nation == club.Index && National._germanyRatings is { } ratings)
            (r[0x18], r[0x1A], r[0x19], r[0x1B]) = (OriginalExport.Byte(ratings.ConditionDefense),
                OriginalExport.Byte(ratings.TechniqueDefense), OriginalExport.Byte(ratings.ConditionAttack),
                OriginalExport.Byte(ratings.TechniqueAttack));
    }

    /// <summary>
    /// Liga: Ergebnisse 0xA0CB, nächster Spieltag 0x7A9–0x7AB (und Kopfbyte 0x0F), Platzliste 0x5CCB, Paarungen des Spieltags 0x5D7B,
    /// Tabellensätze 0x825A + 0x50 · Satz (Punkte, Bilanz, Tore, Gegentore, Spiele, Siege, Niederlagen je Heim/Auswärts mit Sicherung,
    /// Tabellenfeld 0x8288, Platzfelder 0x828B, Strafminuten 0x82A1; reverse-engineering.md „Ligatabelle“).
    /// </summary>
    private void WriteLeague(OriginalSaveWriter w, int[] slotOf)
    {
        var results = w.Block("A0CB");
        var next = w.Block("07A9");
        var table = w.Block("8257");
        var order = w.Block("5CCB");
        var pairs = w.Block("5D7B");
        var balances = new Dictionary<int, string>();
        var backupBalances = new Dictionary<int, string>();
        foreach (var league in Enum.GetValues<League>())
        {
            var plan = Cups.Schedules.GetValueOrDefault(league) ?? [];
            var played = Math.Min(Cups.PlayedMatchDays, plan.Count);
            // [ORIGINAL] Ergebnis von Paarung k am Spieltag d: 0xA0CB + 0x210 · Liga + 12 · (d − 1) + 2 · k (Heimtore, Gasttore).
            for (var d = 1; d <= played; d++)
            {
                var matches = plan[d - 1].Matches;
                for (var k = 0; k < matches.Count; k++)
                {
                    var (home, away) = matches[k];
                    var r = Cups.Results.FirstOrDefault(x => x.League == league && x.MatchDay == d && x.Home == home && x.Away == away);
                    if (r is null)
                        continue; // Spieltag nicht eingetragen (FILE16A): 0:0 wie im Original
                    var at = OriginalImport.ResultsPerLeague * (int)league + 12 * (d - 1) + 2 * k;
                    results[at] = OriginalExport.Byte(r.HomeGoals);
                    results[at + 1] = OriginalExport.Byte(r.AwayGoals);
                }
            }
            next[(int)league] = (byte)(played + 1);
            // [ORIGINAL] Paarungen des laufenden Spieltags DGROUP 0x5D7B + 12 · Liga (Satzplätze; Spielplan 0x4E7C7, Datei 0x36CD3).
            // [APPROX] Nach dem letzten Spieltag bleibt der letzte stehen.
            if (plan.Count > 0)
            {
                var day = plan[Math.Min(played, plan.Count - 1)].Matches;
                for (var k = 0; k < Math.Min(day.Count, 6); k++)
                {
                    pairs[12 * (int)league + 2 * k] = (byte)slotOf[day[k].Home];
                    pairs[12 * (int)league + 2 * k + 1] = (byte)slotOf[day[k].Away];
                }
            }

            // [ORIGINAL] Tabelle: Platzliste 0x5CCB + 12 · Liga = Satzplätze in Tabellenfolge (Sortierung 0x50D6D).
            var total = LeagueTable.Compute(this, league, TableView.Gesamt, played);
            var homeRows = LeagueTable.Compute(this, league, TableView.Heim, played).ToDictionary(r => r.Club.Index);
            var awayRows = LeagueTable.Compute(this, league, TableView.Auswaerts, played).ToDictionary(r => r.Club.Index);
            // [ORIGINAL] Sicherung der Felder (0x4F325, Modus 1 von 0x50B45): Tagesbeginn 0x36CD3 und Hauptmenü 0x44EFD sichern
            // aktuell → Sicherung, das Spielende 0x385C7 (Modus 0) stellt aus der Sicherung her und trägt den Spieltag ein. Ab DGROUP
            // 0x7A9 = 45 kehrt 0x50B45 sofort zurück (Datei 0x50B4D–0x50B71): Nach dem letzten Spieltag hält die Sicherung den Stand
            // davor (FILE22, FILE44, FILE77, FILE84A: alle 36 Ligasätze, Punkte, Bilanz, Tore, Gegentore, Siege, Niederlagen).
            // Nach einem hinzugekommenen Manager hält sie den aktuellen Stand (MatchDayTables.cs).
            var backupPlayed = played == plan.Count && played > 0 && !(Cups.TableBackupCurrent && league != League.Oberliga)
                ? played - 1 : played;
            var backupTotal = backupPlayed == played ? total
                : LeagueTable.Compute(this, league, TableView.Gesamt, backupPlayed);
            var backupHome = backupPlayed == played ? homeRows
                : LeagueTable.Compute(this, league, TableView.Heim, backupPlayed).ToDictionary(r => r.Club.Index);
            var backupAway = backupPlayed == played ? awayRows
                : LeagueTable.Compute(this, league, TableView.Auswaerts, backupPlayed).ToDictionary(r => r.Club.Index);
            foreach (var row in backupTotal)
                backupBalances[row.Club.Index] = row.Balance;
            for (var i = 0; i < Math.Min(total.Count, ClubsPerLeague); i++)
                order[ClubsPerLeague * (int)league + i] = (byte)slotOf[total[i].Club.Index];
            foreach (var row in total)
            {
                balances[row.Club.Index] = row.Balance;
                var h = homeRows[row.Club.Index];
                var a = awayRows[row.Club.Index];
                var at = OriginalImport.TableField(0x825A, slotOf[row.Club.Index]);
                for (var copy = 0; copy < 2; copy++)
                {
                    // Feld und Sicherung (siehe oben).
                    if (copy == 1)
                        (h, a) = (backupHome[row.Club.Index], backupAway[row.Club.Index]);
                    table[at + 0x00 + 2 * copy] = OriginalExport.Byte(h.PointsPlus);
                    table[at + 0x01 + 2 * copy] = OriginalExport.Byte(a.PointsPlus);
                    table[at + 0x16 + 2 * copy] = OriginalExport.Byte(h.GoalsFor);
                    table[at + 0x17 + 2 * copy] = OriginalExport.Byte(a.GoalsFor);
                    table[at + 0x1A + 2 * copy] = OriginalExport.Byte(h.GoalsAgainst);
                    table[at + 0x1B + 2 * copy] = OriginalExport.Byte(a.GoalsAgainst);
                }
                // [ORIGINAL] Siege +0x26/+0x27, Niederlagen +0x2A/+0x2B; die Sicherung +0x28/+0x2C führt an allen Ständen nur das
                // Heimfeld (+0x29/+0x2D = 0, FILE05, FILE41).
                table[at + 0x28] = OriginalExport.Byte(h.Wins);
                table[at + 0x2C] = OriginalExport.Byte(h.Losses);
                (h, a) = (homeRows[row.Club.Index], awayRows[row.Club.Index]);
                table[at + 0x26] = OriginalExport.Byte(h.Wins);
                table[at + 0x27] = OriginalExport.Byte(a.Wins);
                table[at + 0x2A] = OriginalExport.Byte(h.Losses);
                table[at + 0x2B] = OriginalExport.Byte(a.Losses);
                table[at + 0x1E] = OriginalExport.Byte(h.Games);
                table[at + 0x1F] = OriginalExport.Byte(a.Games);
            }
        }
        w.HeaderMatchDay = next[0];
        var bundesliga = Cups.Schedules.GetValueOrDefault(League.Bundesliga) ?? [];
        WritePairsAfterLeague(pairs, slotOf, bundesliga.Count > 0 && Cups.PlayedMatchDays >= bundesliga.Count); // (CompetitionResidue.cs)

        WriteTableResidue(table, slotOf); // Sätze der Vereine ohne Liga (CompetitionResidue.cs)
        // Bilanz (8 Zeichen, '-' = noch kein Spiel, FILE01) aller Sätze 0–63, Tabellenfeld, Platzfelder, Strafminuten.
        foreach (var club in Clubs.Where(c => slotOf[c.Index] < OriginalImport.TeamSlots))
        {
            var slot = slotOf[club.Index];
            var at = OriginalImport.TableField(0x825A, slot);
            var balance = balances.GetValueOrDefault(club.Index, "");
            var text = balance.PadLeft(LeagueTable.BalanceLength, '-');
            var raw = GameText.Encode(text);
            // [ORIGINAL] Länder: Bilanz der letzten WM-Gruppe (FILE20, FILE48: „nNnSN“) aus dem Rest des Satzes (CompetitionResidue.cs),
            // die der laufenden WM aus WorldCup.ExportTables unten.
            if (balances.ContainsKey(club.Index) || !TransferMarket.IsNationalTeam(club) || !_tableResidue.ContainsKey(club.Index))
                raw.AsSpan(0, LeagueTable.BalanceLength).CopyTo(table.AsSpan(at + 0x04));
            // [ORIGINAL] Sicherung der Bilanz: im ersten Jahr nur bei Ligavereinen, nach dem ersten Saisonwechsel in allen 64 Sätzen
            // (FILE01 gegen FILE44B).
            if (club.League is not null || Season > FirstSeason)
            {
                var backup = backupBalances.TryGetValue(club.Index, out var b) ? GameText.Encode(b.PadLeft(LeagueTable.BalanceLength, '-')) : raw;
                backup.AsSpan(0, LeagueTable.BalanceLength).CopyTo(table.AsSpan(at + 0x0D));
            }
            table[OriginalImport.TableField(0x8288, slot)] = OriginalExport.Byte(club.StoredTableRank);
            for (var i = 0; i < FinanceModule.RankSlotCount; i++)
            {
                var b = OriginalImport.TableField(0x828B, slot) + i / 2;
                var v = club.StoredRankSlot(i) & 0x0F;
                table[b] = (byte)(i % 2 == 0 ? (table[b] & 0xF0) | v : (table[b] & 0x0F) | (v << 4));
            }
            OriginalExport.Write16(table, OriginalImport.TableField(0x82A1, slot), club.LeaguePenaltyMinutes);
        }
        Cups.WorldCup?.ExportTables(table, slotOf, Clubs); // Länder: WM-Gruppen (OriginalExport.Cups.cs)
    }

    /// <summary>
    /// Sätze 0–63 im Block 0xAB7B: Serien +0xA00 + 21 · Satz, Rekorde +0x1194 + 0x10 · Satz + 2 · Art mit Gegner +0xF94 + 8 · Satz + Art,
    /// Kopf-an-Kopf +0x280 · m + 10 · Satz (Managerplätze 0–3), Rekordserien der Manager +0xF40 + 21 · m.
    /// [APPROX] Der übrige Block (Ewige Tabelle?) bleibt 0.
    /// </summary>
    private void WriteTeamTables(OriginalSaveWriter w, int[] slotOf)
    {
        var block = w.Block("AB7B");
        // [APPROX] Gegner eines Rekords ohne Wert: an jedem Stand ein fester Satz (FILE01: 4, FILE09: 2), vermutlich der Satz des
        // Vereins mit Datenbankindex 0 beim Spielstart; nach einem Import die Bytes des Stands (OriginalImport.Records.cs).
        if (_recordOpponentFill is { } fill)
            fill.CopyTo(block, OriginalImport.RecordOpponentOffset);
        else
            block.AsSpan(OriginalImport.RecordOpponentOffset, 8 * OriginalImport.TeamSlots).Fill((byte)slotOf[0]);
        foreach (var club in Clubs.Where(c => c.Index < OriginalImport.TeamSlots && slotOf[c.Index] < OriginalImport.TeamSlots))
        {
            var slot = slotOf[club.Index];
            for (var k = 0; k < Series.Count; k++)
                block[OriginalImport.SeriesOffset + Series.Count * slot + k] = OriginalExport.Byte(club.SeriesCurrent[k]);
            for (var kind = 0; kind < TeamRecords.Kinds; kind++)
            {
                var i = TeamRecords.Index(club.Index, (TeamRecordKind)kind);
                var word = National._teamRecords[i];
                if (word == 0)
                    continue;
                OriginalExport.Write16(block, OriginalImport.RecordOffset + 0x10 * slot + 2 * kind, word);
                var opponent = National._teamRecordOpponents[i];
                block[OriginalImport.RecordOpponentOffset + 8 * slot + kind] =
                    (byte)(opponent >= 0 && opponent < slotOf.Length ? slotOf[opponent] : 0);
            }
            for (var m = 0; m < OriginalImport.HeadToHeadManagers; m++)
                for (var n = 0; n < NationalModule.HeadToHeadLength; n++)
                    block[OriginalImport.HeadToHeadOffset + 0x280 * m + NationalModule.HeadToHeadLength * slot + n] =
                        (byte)National._headToHead[(m * TeamRecords.Teams + club.Index) * NationalModule.HeadToHeadLength + n];
        }
        for (var m = 0; m < Math.Min(Managers.Count, OriginalImport.HeadToHeadManagers); m++)
            for (var k = 0; k < Series.Count; k++)
                block[OriginalImport.ManagerSeriesOffset + Series.Count * m + k] = OriginalExport.Byte(Managers[m].SeriesRecords[k]);
    }
}

public sealed partial class Tactics
{
    /// <summary>Anzeige unter „AUTOM.“ (Grundwert und fünf Zuschläge) für den Export (Gegenstück zu <c>ImportAutoLine</c>); 0 ohne Anzeige.</summary>
    internal int ExportAutoEffort(int situation) => _shownAutoEffort?[situation] ?? 0;

    /// <summary>Wie <see cref="ExportAutoEffort"/> für den Angriff.</summary>
    internal int ExportAutoAttack(int situation) => _shownAutoAttack?[situation] ?? 0;
}
