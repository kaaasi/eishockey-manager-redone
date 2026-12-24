using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Nationalkader (Kaderplätze Satz 5), Bundestrainer (Satz 5 +0x14 Land, +0xEB Manager), Nationalteam 0x6AC, Taktik des Satzes 5,
    /// Freundschaftsspiele 0xD0C1 ff., „automatisch aufstellen“ 0x37F/0x380. Umkehrung von <c>ApplyNationalSquad</c>.
    /// [APPROX] Nominierte ohne Poolplatz (Spieler der Computervereine) führt das Original nicht einzeln; sie entfallen.
    /// </summary>
    private void WriteNational(OriginalSaveWriter w, int[] slotOf)
    {
        var nation = National.NationalCoach?.Nation ?? NationalTeams.Germany;
        w.Block("06AC")[0] = (byte)slotOf[nation];
        // [ORIGINAL] DGROUP 0x26C: Kosten eines Auswärtsspiels je Nationalteam in Satzfolge 52–63 (Drittel-DM; FILE01).
        foreach (var team in Enumerable.Range(NationalTeams.First, WorldCup.Teams))
            OriginalExport.Write32(w.Block("026C"), 4 * (slotOf[team] - NationalTeams.First),
                OriginalExport.Thirds(NationalCoach.FriendlyCost(team, home: false)));
        var rec = w.Block("965B");
        var national = OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength;
        var tactics = National.NationalCoach?.Tactics ?? National._vacantNationalTactics;
        if (tactics is not null)
            WriteTacticValues(w, tactics, OriginalImport.NationalRecord);
        w.Block("0375")[2 * OriginalImport.NationalRecord + 1] = (byte)(National._nationalAutoLineupSaved ? 1 : 0);
        w.Block("0375")[2 * OriginalImport.NationalRecord] = 1; // [APPROX] ohne Bundestrainer 1 (FILE01)
        // [ORIGINAL] Freundschaftsspiele früherer Ämter bleiben stehen (NationalTeamResidue.cs); das laufende Amt überschreibt sie.
        for (var i = 0; i < NationalCoach.MaxFriendlies; i++)
            if (FriendlyResidue(i) is { } old)
                WriteFriendly(w, slotOf, i, old);
        // [ORIGINAL] Satz 5 +0x177: Über-/Unterzahl-Zähler, auch ohne Amt (CupsNational.ManagerRecord.cs).
        for (var kind = 0; kind < PowerPlay.Count; kind++)
            OriginalExport.Write16(rec, national + 0x177 + 2 * kind, National.NationalPowerPlayCounts[kind]);
        if (National.NationalCoach is not { } coach)
            return;
        rec[national + 0x14] = (byte)slotOf[coach.Nation];
        // [ORIGINAL] Satz 5 +0x00: Name des Bundestrainers (FILE11, FILE18–FILE21, FILE47–FILE49A).
        if (coach.Manager < Managers.Count)
            OriginalSaveWriter.Name(Managers[coach.Manager].Name).CopyTo(rec, national);
        rec[national + 0xEB] = (byte)coach.Manager;
        w.Block("0375")[2 * OriginalImport.NationalRecord] = (byte)(coach.AutoLineupEnabled ? 1 : 0);

        var friendlies = coach.Friendlies.Take(NationalCoach.MaxFriendlies).ToList();
        w.Block("D0C1")[0] = (byte)friendlies.Count;
        for (var i = 0; i < friendlies.Count && i < 8; i++)
            WriteFriendly(w, slotOf, i, friendlies[i]);

        var indexOf = PoolIndices();
        var squad = w.Block("5DC3");
        var pool = w.Block("far:8253");
        var k = 0;
        foreach (var (player, club) in coach.Squad)
        {
            if (k >= NationalCoach.MaxSquad || !indexOf.TryGetValue(player, out var index))
                continue;
            var s = squad.AsSpan(OriginalImport.NationalRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength, OriginalSaveGame.SquadSlotLength);
            // [ORIGINAL] Satz 5 ist ein eigener Kaderplatz mit Zählern, Vertrag und Werten wie bei den Vereinen (A412, ApplySlot).
            WriteSlot(s, player, index, slotOf, club: null);
            // [ORIGINAL] +0x0C = 0x80 + Satz des Vereins (FILE18: 0x81–0xA1).
            s[0x0C] = (byte)(0x80 | (slotOf[club] & 0x7F));
            s[0x0F] = (byte)index;
            s[0x10] = OriginalExport.Byte(player.Condition);
            s[0x11] = OriginalExport.Byte(player.Technique);
            s[0x12] = OriginalExport.Byte(player.Form);
            s[0x13] = OriginalExport.Byte(player.Strain);
            s[0x0A] = (byte)(coach.IsDressed(player) || coach.Formation.Contains(player) ? 1 : 0);
            if (coach.Formation.FindSlot(player) is { } place)
                s[0x15] = (byte)((place.Role == PlayerRole.Goalkeeper ? 1 : place.Block + 1) | (place.Role == PlayerRole.Forward ? 0x80 : 0));
            // [APPROX] Pool +0x1D eines Nominierten zeigt das Land (FILE18).
            pool[index * OriginalSaveGame.PoolRecordLength + 0x1D] = (byte)slotOf[coach.Nation];
            // [ORIGINAL] Pool +0x1B zählt jedes Tor mit Torindex DGROUP 0xD0BF = 0 (Datei 0x542C1–0x542F0), auch die WM-Tore, die am
            // Satz 5 in +0x03 stehen (A628). Ein Feldspieler eines Managerkaders trägt dort also Ligatore + WM-Tore (FILE54 Pool 25
            // R.FISCHER: Vereinsplatz 0, Satz 5 Platz 7 = 2, Pool 2); die Ligatore schreibt WriteManagerPoolStatistics.
            if (player.Role != PlayerRole.Goalkeeper && Managers.Any(m => m.ClubIndex == club))
                pool[index * OriginalSaveGame.PoolRecordLength + 0x1B] =
                    OriginalExport.Byte(pool[index * OriginalSaveGame.PoolRecordLength + 0x1B] + s[0x03]);
            k++;
        }
    }

    /// <summary>
    /// Nachrichten 0xD294 + 0x71 · k (24 Sätze): +0 Bits 0–2 Manager, Bit 3 ohne Spieler, oberes Halbbyte Restlaufzeit; +1 Schlüssel
    /// (Tag + 1, höchstens 255); +2 Poolspieler; ab +3 Text, Datum und Zeilen durch „^“ getrennt. Umkehrung von <c>ApplyMessages</c>.
    /// [APPROX] Erledigte Nachrichten und Kreditwünsche führt das Original anders (Feldkarte U); der Export schreibt nur offene.
    /// </summary>
    /// <summary>[ORIGINAL] Freundschaftsspiel auf Platz <paramref name="i"/>: Heim 0xD0DB, Gast 0xD0D3, Heimtore 0xD0CB, Gasttore 0xD0C3.</summary>
    private static void WriteFriendly(OriginalSaveWriter w, int[] slotOf, int i, FriendlyMatch match)
    {
        w.Block("D0DB")[i] = (byte)slotOf[match.Home];
        w.Block("D0D3")[i] = (byte)slotOf[match.Away];
        w.Block("D0CB")[i] = OriginalExport.Byte(match.HomeGoals);
        w.Block("D0C3")[i] = OriginalExport.Byte(match.AwayGoals);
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

    /// <summary>
    /// Zug des Bundestrainers (DGROUP 0xA70E = 5). [ORIGINAL] Modus „nur Weltkugel“: nach dem Sprung zum ersten WM-Tag führt nur noch der
    /// Zug „Manager 5“ (Tagesende 0x555A3, A70E = 5 an allen Ständen des Modus: FILE11, FILE18–FILE21, FILE47–FILE49A); im Remake
    /// Manager 0 mit dem Menü des Bundestrainers (NationalCoachMenu).
    /// </summary>
    private bool IsNationalTurnInExport => National._nationalTurn || (National.WorldOnly && National.NationalCoach is not null);

    /// <summary>WM-Platzfolgen der Länder (Gegenstück zu <see cref="ApplyWorldCupRankings"/>), über die Platzfelder des Satzes geschrieben.</summary>
    private void WriteWorldCupRankings(byte[] table, int[] slotOf)
    {
        foreach (var nation in Enumerable.Range(NationalTeams.First, WorldCup.Teams).Where(c => c < slotOf.Length && slotOf[c] < OriginalImport.TeamSlots))
        {
            // [ORIGINAL] Das Feld der Ewigen Punkte trägt in den Sätzen der Länder deren Platz in der Folge der Datenbank: der
            // Lader 0x2EF1B schreibt für die zwölf Sätze ab DGROUP 0x6AD (Datei 0x2F127–0x2F140) Satz − 0x6AD, bevor die Sätze der
            // Länder ihre Folge wechseln; das Feld wandert mit dem Satz und bleibt danach stehen (FILE01 SCHWEIZ 6, FILE52 TSCHECHIEN
            // 11, FILE77 SCHWEDEN 1; der Saisonwechsel 0x5667A addiert nur auf die Ligasätze). Der Import braucht es nicht.
            OriginalExport.Write32(table, OriginalImport.TableField(OriginalImport.EternalPointsField, slotOf[nation]),
                nation - NationalTeams.First);
            var at = OriginalImport.TableField(OriginalImport.WorldCupPlacesField, slotOf[nation]);
            for (var k = 0; k < NationalModule.MaxWorldCupRankings; k++)
            {
                var place = k < National._worldCupRankings.Count ? National.WorldCupPlace(k, nation) : 0;
                table[at + k] = k >= National._worldCupRankings.Count ? (byte)0
                    : place is >= 1 and <= 8 ? (byte)place : OriginalImport.WorldCupUnplaced;
            }
        }
    }
}
