using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>Vorjahressieger des DEB-Pokals beim Spielstart. [ORIGINAL] FILE01/FILE05: DGROUP 0x387 = EV LANDSHUT.</summary>
    public const string InitialDebCupWinnerName = "EV LANDSHUT";

    internal int InitialDebCupWinner => Clubs.FirstOrDefault(c => c.Name == InitialDebCupWinnerName)?.Index ?? 0;

    /// <summary>DEB-Pokalrunde des Vereins (1-basiert, Runde der letzten Paarung; 1 ohne Pokal) für Managersatz +0xE6 [APPROX].</summary>
    internal int DebCupRoundOf(int club)
    {
        if (Cups.DebCup is not { } cup)
            return 1;
        for (var r = cup.Rounds.Count - 1; r >= 0; r--)
            if (cup.Rounds[r].Any(t => t.Involves(club)))
                return r + 1;
        return 1;
    }

    /// <summary>
    /// Titelträger 0x387 (DEB-Pokal), 0xD0E6 (Meister), 0x388 (Europapokal): nach dem Endspiel der Sieger, vorher der Vorjahressieger
    /// (<see cref="PreviousTitleHolder"/>); Pokale, Europapokal, WM, Play-offs und Aufstiegsrunden.
    /// </summary>
    private void WriteCupsAndPostseason(OriginalSaveWriter w, int[] slotOf)
    {
        int Holder(Title title, int initial) => PreviousTitleHolder(title, initial);
        w.Block("0387")[0] = (byte)slotOf[Cups.DebCup?.Winner ?? Holder(Title.CupWinner, InitialDebCupWinner)];
        w.Block("D0E6")[0] = (byte)slotOf[Seasons.Playoffs?.Champion ?? Holder(Title.GermanChampion, EuropeanCup.InitialChampion)];
        w.Block("0388")[0] = (byte)slotOf[Cups.EuropeanCup?.Winner ?? Holder(Title.EuropeanCupWinner, EuropeanCup.InitialWinner)];
        // [ORIGINAL] DGROUP 0xCFF8 (4 Byte): +2 Anfang der laufenden Play-off-Runde, sonst 0xFF (FILE01: 00 00 FF 00; Datei 0x298B7 setzt DGROUP 0xCFFA beim Spielstart auf 0xFF, 0x31965/0x31C7A setzen bzw. erhöhen es in den Play-offs).
        w.Block("CFF8")[2] = 0xFF;
        // [ORIGINAL] Unbelegte K.-o.-Plätze der WM/Endrunde 0x5D5B ff. stehen auf 0xFF (FILE01).
        w.Block("5CFB").AsSpan(0x60, 32).Fill(0xFF);
        WriteCupSlotResidue(w); // Plätze früherer Runden (CompetitionResidue.cs)
        // [APPROX] Europapokal: Füllpaar je Termin (Sätze 61/63) und Platzliste 4/5 hinter den vier Teilnehmern (FILE01–FILE41).
        for (var g = 0; g < 2; g++)
            for (var d = 0; d < 6; d++)
            {
                w.Block("CED8")[0x90 + 0x24 * g + 6 * d + 4] = 61;
                w.Block("CED8")[0x90 + 0x24 * g + 6 * d + 5] = 63;
            }
        // [ORIGINAL] Runde je Wettbewerb DGROUP 0x5CF3: Die Auslosung 0x341AB setzt die Runde des Wettbewerbs auf 1 (Datei 0x346B3),
        // in allen Spielmodi beim Spielstart und im Saisonwechsel – auch ohne Pokalspiele im Remake (Modus „nur Weltkugel“: DEB-Pokal
        // 1, FILE11, FILE93; Europapokal an allen Ständen 1, FILE10/FILE29 „nur Fahne“). Die Rundenzahl des DEB-Pokals schreibt
        // DebCup.ExportOriginal. 0x5CF5 = 3 setzt nur der Beginn der Play-offs 0x31934(0) (Datei 0x3196A) und löscht niemand: ab den
        // ersten Play-offs 3 (FILE22, FILE44 nach der Hauptrunde, FILE14/FILE17 Folgesaison), ohne Vereinssaison 0 (FILE93).
        // 0x5CF6 = 3 setzt jede Gruppenauslosung 0x30427 (Datei 0x3042E), also schon beim Spielstart.
        w.Block("5CF3")[0] = 1;
        w.Block("5CF3")[1] = 1;
        w.Block("5CF3")[2] = (byte)(!National.WorldOnly && (Season > FirstSeason || Seasons.Playoffs is not null) ? 3 : 0);
        w.Block("5CF3")[3] = 3;
        foreach (var at in new[] { 24, 30 })
        {
            w.Block("CD88")[at + 4] = 4;
            w.Block("CD88")[at + 5] = 5;
        }
        // [ORIGINAL] DGROUP 0x7AD: Kopie der DEB-Pokalrunde, die nur 0x3489D schreibt (Datei 0x348E2); der Saisonwechsel setzt sie auf
        // 0 (FILE14, FILE21, FILE93), der Spielstart auf 1. Ohne DEB-Pokal im Remake (Modus „nur Weltkugel“) bleibt es dabei; sonst
        // DebCup.ExportOriginal.
        w.Block("07A9")[4] = (byte)(Season > FirstSeason ? 0 : 1);
        Cups.DebCup?.ExportOriginal(w, slotOf, this);
        Cups.EuropeanCup?.ExportOriginal(w, slotOf, Clubs);
        Cups.WorldCup?.ExportOriginal(w, slotOf, Clubs);
        if (FriendlyRow is { } friendly) // DGROUP 0x5CAB/0x5CAC (CompetitionResidue.cs)
        {
            w.Block("5C4B")[0x60] = (byte)friendly.HomeGoals;
            w.Block("5C4B")[0x61] = (byte)friendly.AwayGoals;
        }
        if (!National.WorldOnly && Seasons.Playoffs is { } playoffs)
            playoffs.ExportOriginal(w, slotOf);
        for (var g = 0; g < Math.Min(Seasons.RelegationGroups.Count, 2); g++)
            Seasons.RelegationGroups[g].ExportOriginal(w, slotOf, g, Clubs);
        // [ORIGINAL] Deutsche Europapokal-Teilnehmer DGROUP 0xA776 (Liste, Rest 0) und 0xA763 (Liste, Rest 0x80; FILE01).
        var entrants = Cups.EuropeanCup?.GermanEntrants is { Count: > 0 } e ? e : OriginalExportEntrants();
        var a776 = w.Block("A776");
        var a763 = w.Block("A763");
        a763.AsSpan().Fill(0x80);
        for (var i = 0; i < entrants.Count && i < a776.Length; i++)
            a776[i] = a763[i] = (byte)slotOf[entrants[i]];
    }

    private IReadOnlyList<int> OriginalExportEntrants() => EuropeanCup.Entrants(this).Where(c => c < EuropeanCup.FirstOpponent).ToList();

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

    private void WriteMessages(OriginalSaveWriter w)
    {
        var block = w.Block("D294");
        var pool = w.Block("far:8253");
        if (UnchangedMessageResidue() is { } residue) // Speicher des Imports (GameState.MessageResidue.cs)
        {
            residue.AsSpan(0, Math.Min(residue.Length, block.Length)).CopyTo(block);
            for (var slot = 0; slot < FinanceModule.MessageCapacity; slot++)
            {
                var r = block.AsSpan(slot * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
                if (r[0] != 0 && (r[0] & 8) == 0 && r[2] < pool.Length / OriginalSaveGame.PoolRecordLength)
                    pool[OriginalSaveGame.PoolRecordLength * r[2] + 0x1E] = (byte)(slot + 1);
            }
            return;
        }
        var indexOf = PoolIndices();
        if (WriteMessageSlots(block, pool, indexOf)) // Sätze des Imports weiterführen (GameState.MessageResidue.cs)
            return;
        var k = 0;
        for (var m = 0; m < Managers.Count; m++)
            foreach (var message in Finance(Managers[m]).Inbox)
            {
                if (k >= FinanceModule.MessageCapacity || message.Done)
                    continue;
                var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
                var withPlayer = message.Player is { } p && indexOf.ContainsKey(p);
                r[0] = (byte)(m | (withPlayer ? 0 : 8) | (Math.Clamp(message.DaysLeft, 1, 15) << 4));
                r[1] = OriginalExport.Byte(message.Day + 1);
                r[2] = (byte)(withPlayer ? indexOf[message.Player!] : 0);
                // [ORIGINAL] Pool +0x1E = Nummer + 1 des Satzes, der den Spieler nennt (0x4B2F6 setzt, 0x4B270 löscht; FILE44 Pool 28).
                if (withPlayer)
                    pool[OriginalSaveGame.PoolRecordLength * indexOf[message.Player!] + 0x1E] = (byte)(k + 1);
                WriteMessageText(r, message);
                k++;
            }
    }
}

public sealed partial class DebCup
{
    /// <summary>
    /// Laufende Runde (Umkehrung von <c>ImportOriginal</c>): Runde 0x5CF3, Plätze 0x5CFB (Platz 2k/2k + 1, nach ungerader Spielzahl
    /// getauscht; dahinter 0xFF), Spielzähler 0xD074, Tore 0xD014 + 32 · Spiel (Heimbyte + 30 je Marke, 100 = nicht ausgetragen), Siege
    /// 0xD075 + Platz. Nach dem Endspiel: Zähler 2, Siege 0, Plätze wie vor dem dritten Termin.
    /// [APPROX] Eine fertige Runde vor der nächsten Auslosung steht wie nach dem Endspiel (Zähler 2, Siege 0).
    /// </summary>
    internal void ExportOriginal(OriginalSaveWriter w, int[] slotOf, GameState game)
    {
        var slots = w.Block("5CFB");
        for (var i = 0; i < 32; i++)
            slots[i] = OriginalImport.CupSlotEnd;
        if (_rounds.Count == 0)
            return;
        var round = _rounds.Count;
        w.Block("5CF3")[0] = (byte)round;
        // [ORIGINAL] DGROUP 0x7AD: Kopie der Runde 0x5CF3, geschrieben nur vom Rundenwechsel 0x3489D (Datei 0x348E2), den 0x34B76 erst
        // nach dem dritten Termin einer Runde ruft (Datei 0x34F64). Die erste Runde einer neuen Saison lost der Saisonwechsel aus
        // (0x56609, ohne 0x3489D) und setzt 0x7AD auf 0; bis zur Auslosung der zweiten Runde bleibt sie 0, auch nach den Terminen der
        // ersten (Verlauf FILE84 TAG05, 22.09.1994: 0 nach dem ersten Termin; TAG04: 0).
        w.Block("07A9")[4] = (byte)(game.Season > GameState.FirstSeason && round <= 1 ? 0 : round);
        var ties = _rounds[^1];
        var played = ties.Count == 0 ? 0 : ties.Max(t => t.Games.Count);
        // [ORIGINAL] Sind nach dem zweiten Termin alle Paarungen entschieden (jede 2:0), bleiben Spielzähler 2 und Siege bis zum
        // dritten Termin stehen; der Termin 0x34B76 setzt DGROUP 0xD0E4 = 0 (Merker [bp-0xC] ohne offene Paarung, Datei 0x34F73),
        // der dritte Termin rechnet dann kein Spiel (Datei 0x34BBD–0x34BCD) und lost aus. TAG06 (Verlauf FILE52): Zähler 2, Siege 2
        // an jedem Siegerplatz, 0xD0E4 = 0; FILE25 (eine Paarung 1:1): 0xD0E4 = 1.
        var decidedEarly = round < RoundCount && played is > 0 and < DatesPerRound && ties.All(t => t.IsDecided);
        var finished = !decidedEarly && ties.All(t => t.IsDecided);
        var counter = finished ? 2 : played;
        if (decidedEarly)
            w.Block("D0E4")[0] = 0;
        var swapped = !finished && counter % 2 == 1;
        WriteSlotResidue(slots, slotOf, 2 * ties.Count + 1); // [ORIGINAL] Reste hinter dem Endbyte (CompetitionResidue.cs)
        w.Block("D074")[0] = (byte)counter;
        var goals = w.Block("D014");
        var wins = w.Block("D075");
        for (var k = 0; k < ties.Count && 2 * k + 1 < 32; k++)
        {
            var tie = ties[k];
            var (first, second) = swapped ? (2 * k + 1, 2 * k) : (2 * k, 2 * k + 1);
            slots[first] = (byte)slotOf[tie.First];
            slots[second] = (byte)slotOf[tie.Second];
            if (!finished)
            {
                wins[first] = (byte)tie.Wins(tie.First);
                wins[second] = (byte)tie.Wins(tie.Second);
            }
            for (var g = 0; g < DatesPerRound; g++)
            {
                if (g >= tie.Games.Count)
                {
                    if (tie.IsDecided)
                        goals[32 * g + first] = goals[32 * g + second] = OriginalImport.CupNotPlayed;
                    continue;
                }
                var match = tie.Games[g];
                var marks = tie.MarksOf(g);
                var firstHome = match.Home == tie.First;
                var fg = firstHome ? match.HomeGoals : match.AwayGoals;
                var sg = firstHome ? match.AwayGoals : match.HomeGoals;
                goals[32 * g + first] = OriginalExport.Byte(fg + (firstHome ? 30 * marks : 0));
                goals[32 * g + second] = OriginalExport.Byte(sg + (firstHome ? 0 : 30 * marks));
            }
        }
    }
}

public sealed partial class EuropeanCup
{
    /// <summary>
    /// Gruppen (Wettbewerb 2: Teilnehmer 0xD004, Paarungen/Tore 0xCED8/0xCDB8 + 0x90), Endrunde (Wettbewerb 3, + 0xD8), Termine 0x7AF.
    /// [APPROX] Drittes Paar je Termin (Füllpaar) 0.
    /// </summary>
    internal void ExportOriginal(OriginalSaveWriter w, int[] slotOf, IReadOnlyList<Club> clubs)
    {
        var teams = w.Block("CFFC");
        for (var i = 0; i < _draw.Count && i < 8; i++)
            teams[8 + i] = w.Block("5CFB")[0x20 + i] = (byte)slotOf[_draw[i]]; // [ORIGINAL] Auslosung auch in 0x5D1B (FILE01)
        var dates = 0;
        for (var g = 0; g < _groups.Count && g < 2; g++)
        {
            dates = Math.Max(dates, _groups[g].Results.Count / 2);
            OriginalExportGroup.Write(w, slotOf, clubs, 2, g, _groups[g], 2);
        }
        if (FinalRound is { } final)
        {
            for (var i = 0; i < final.Teams.Count && i < 4; i++)
                teams[16 + i] = (byte)slotOf[final.Teams[i]];
            OriginalExportGroup.Write(w, slotOf, clubs, 3, 0, final, 2);
            dates = GroupDates + final.Results.Count / 2;
        }
        w.Block("07A9")[6] = (byte)dates;
    }
}

public sealed partial class WorldCup
{
    /// <summary>
    /// Tabellensätze der Länder (DGROUP 0x825A + 0x50 · Satz): Punkte, Bilanz, Tore, Gegentore, Spiele, Siege und Niederlagen der WM-Gruppe,
    /// je Heim (gerades Byte) und Auswärts. [ORIGINAL] 0x50283 mit Code 8 trägt jedes Gruppenspiel ein; die K.-o.-Spiele (Code 10)
    /// ändern den Satz nicht (TAG04 → TAG06 gleich). Die Sicherungen (+0x02, +0x0D, +0x18 …) bleiben. Beleg TAG00–TAG08, AUTO08.
    /// </summary>
    internal void ExportTables(byte[] table, int[] slotOf, IReadOnlyList<Club> clubs)
    {
        foreach (var group in _groups)
            foreach (var row in group.Table(clubs))
            {
                var club = row.Club.Index;
                var at = OriginalImport.TableField(0x825A, slotOf[club]);
                Formats.GameText.Encode(row.Balance.PadLeft(LeagueTable.BalanceLength, '-')).AsSpan(0, LeagueTable.BalanceLength)
                    .CopyTo(table.AsSpan(at + 0x04));
                foreach (var side in new[] { 0, 1 })
                {
                    var games = group.Results.Where(m => (side == 0 ? m.Home : m.Away) == club)
                        .Select(m => (Own: side == 0 ? m.HomeGoals : m.AwayGoals, Other: side == 0 ? m.AwayGoals : m.HomeGoals)).ToList();
                    var (wins, losses) = (games.Count(m => m.Own > m.Other), games.Count(m => m.Own < m.Other));
                    table[at + 0x00 + side] = OriginalExport.Byte(games.Count + wins - losses);
                    table[at + 0x16 + side] = OriginalExport.Byte(games.Sum(m => CupGroup.TableGoals(m.Own)));
                    table[at + 0x1A + side] = OriginalExport.Byte(games.Sum(m => CupGroup.TableGoals(m.Other)));
                    table[at + 0x1E + side] = OriginalExport.Byte(games.Count);
                    table[at + 0x26 + side] = OriginalExport.Byte(wins);
                    table[at + 0x2A + side] = OriginalExport.Byte(losses);
                }
            }
    }

    /// <summary>
    /// Gruppen (Wettbewerb 0, Gruppe g = Sätze 52 + 6g, also <see cref="Order"/>), Paarungen/Tore 0xCED8/0xCDB8 + 0x24 · g, Termine
    /// 0x7AE, K.-o.-Plätze 0x5D5B (24 wie <c>_slots</c>), Tore der K.-o.-Spiele in Zeile 3 von 0x5C4B.
    /// </summary>
    internal void ExportOriginal(OriginalSaveWriter w, int[] slotOf, IReadOnlyList<Club> clubs)
    {
        var dates = 0;
        for (var g = 0; g < _groups.Count && g < 2; g++)
        {
            dates = Math.Max(dates, _groups[g].Results.Count / 3);
            OriginalExportGroup.Write(w, slotOf, clubs, 0, g, _groups[g], 3);
        }
        dates += _knockout.Count;
        w.Block("07A9")[5] = (byte)dates;
        // [ORIGINAL] DGROUP 0xCFFB: Anfang der laufenden K.-o.-Runde in 0x5D5B. Die Anmeldung von WM und Europapokal setzt es auf 0
        // (Datei 0x30EC8, 0x313D8), jede K.-o.-Runde der WM vor dem Endspiel (0x7AE = 5, 6) zählt es um 8 weiter (Datei 0x311C5);
        // FILE20 nach dem Halbfinale: 0x10.
        w.Block("CFF8")[3] = (byte)(8 * Math.Clamp(dates - GroupDates, 0, 2));
        if (_groups.Count == 0)
            return;
        var slots = w.Block("5CFB");
        // [ORIGINAL] Jeder Gruppentermin legt dort seine sechs Paarungen ab, Gruppe 1 vor Gruppe 2 (TAG00–TAG03, AUTO08, FILE48). Nach dem
        // letzten überschreiben die acht Plätze des Viertelfinales und ein Endbyte den Anfang (TAG04: … FF 3C 3D 3F).
        if (dates is > 0 and <= GroupDates && _knockout.Count == 0)
        {
            for (var g = 0; g < 2; g++)
                for (var k = 0; k < GroupSize / 2; k++)
                {
                    var (home, away) = _groups[g].Pairings(dates - 1)[k];
                    slots[0x60 + GroupSize * g + 2 * k] = (byte)slotOf[home];
                    slots[0x60 + GroupSize * g + 2 * k + 1] = (byte)slotOf[away];
                }
            if (dates == GroupDates)
                slots[0x68] = OriginalImport.CupSlotEnd;
        }
        // [ORIGINAL] Vor dem ersten K.-o.-Termin stehen dort Reste früherer Runden (Endrunde des Europapokals, Vorjahres-WM;
        // CompetitionResidue.cs); ab dann schreibt die WM die Plätze und leert die des nächsten Termins (Datei 0x3119B).
        for (var i = 0; i < _slots.Length; i++)
            if (_slots[i] is { } c)
                slots[0x60 + i] = (byte)slotOf[c];
            else if (_knockout.Count > 0)
                slots[0x60 + i] = OriginalImport.CupSlotEnd;
        // [ORIGINAL] Tore der K.-o.-Termine in Zeile 3 (DGROUP 0x5CAB + 8 · Termin + 2 · Spiel): 0x30E7B trägt sie ein, tauscht bei
        // Gastsieg Tore und Plätze (Sieger vorn, Datei 0x310A6–0x310FA) und schiebt die Marken (+30) ins Torbyte des Siegers
        // (Datei 0x31100–0x31137); vor dem Endspiel leert es die Plätze des nächsten Termins (Datei 0x3119B). FILE20 nach dem
        // Halbfinale: 5:3 4:3 5:2 8:1 | 37:4 66:5 4:0 5:4.
        var row = w.Block("5C4B");
        for (var stage = 0; stage < _knockout.Count; stage++)
            for (var k = 0; k < _knockout[stage].Count && k < 4; k++)
            {
                var m = _knockout[stage][k];
                var (winner, loser) = m.Winner == m.Home ? (m.HomeGoals, m.AwayGoals) : (m.AwayGoals, m.HomeGoals);
                row[0x60 + 8 * stage + 2 * k] = (byte)(winner + 30 * MarksOf(stage, k));
                row[0x60 + 8 * stage + 2 * k + 1] = (byte)loser;
            }
    }
}

public sealed partial class Playoffs
{
    /// <summary>
    /// Play-offs (Umkehrung von <c>ImportOriginal</c>): Plätze 0x5D3B (Viertelfinale 0–7, Halbfinale 8–11, Endspiel 12–13, Verlierer 23),
    /// Runde 0x7B0, Spiel der Runde 0xCCA3, Anfang der Runde 0xCFFA, Spiele 0xCCB2 + 14 · Spiel + Platz (100 = nicht ausgetragen),
    /// Siege 0xCCA4 + Platz. In der laufenden Runde nach ungerader Spielzahl getauscht (0x31505).
    /// [ORIGINAL] Marken (+30, <see cref="PlayoffSeries.Marks"/>) im Torbyte des Gastes, im fünften Spiel ohne Seriensieg des Gastes
    /// beim Heimverein (0x31701–0x31734 schiebt sie mit dem Tausch 0x316C9, den das fünfte Spiel nur bei Siegbyte 0x14 macht).
    /// </summary>
    internal void ExportOriginal(OriginalSaveWriter w, int[] slotOf)
    {
        if (_rounds.Count == 0)
            return;
        var slots = w.Block("5CFB");
        var goals = w.Block("CCB2");
        var wins = w.Block("CCA4");
        int[][] pairSlots = [[0, 2, 4, 6], [8, 10], [12]];
        var round = _rounds.Count - 1;
        var current = _rounds[round];
        var game = current.Max(s => s.Games.Count);
        var roundOpen = current.Any(s => !s.IsDecided);
        if (!roundOpen)
            game = DatesPerRound;
        for (var r = 0; r <= round; r++)
        {
            var open = r == round && roundOpen;
            for (var i = 0; i < _rounds[r].Count && i < pairSlots[r].Length; i++)
            {
                var p = pairSlots[r][i];
                var s = _rounds[r][i];
                // [ORIGINAL] Am fünften Termin (DGROUP 0xCCA3 = 4) setzt 0x315E9 bei mehr als zwei Siegen des Gastes dessen Siegbyte auf
                // 0x14 und tauscht die Paarung samt Spielen und Siegen (Datei 0x316A3–0x316C9 → 0x31505) – auch bei vorher entschiedener
                // Serie (FILE22: Endspiel 3:0 für den Gast, Siege danach 0x14/0). Der Import liest den Tausch nur im Endspiel.
                var awayWinsFinal = !open && r == round && r == pairSlots.Length - 1 && s.Wins(s.AwayClub) >= PlayoffSeries.WinsNeeded;
                var swapped = open ? game % 2 == 1 : awayWinsFinal;
                var (a, b) = swapped ? (p + 1, p) : (p, p + 1);
                slots[0x40 + a] = (byte)slotOf[s.HomeClub];
                slots[0x40 + b] = (byte)slotOf[s.AwayClub];
                if (r == round)
                {
                    wins[a] = (byte)s.Wins(s.HomeClub);
                    wins[b] = awayWinsFinal ? OriginalImport.PlayoffAwayWinsMark : (byte)s.Wins(s.AwayClub);
                }
                for (var g = 0; g < DatesPerRound; g++)
                {
                    if (g >= s.Games.Count)
                    {
                        if (s.IsDecided || !open)
                            goals[OriginalImport.PlayoffSlotCount * g + a] = goals[OriginalImport.PlayoffSlotCount * g + b] = OriginalImport.CupNotPlayed;
                        continue;
                    }
                    var m = s.Games[g];
                    var homeFirst = m.Home == s.HomeClub;
                    // [ORIGINAL] Im Original steht der Penaltytreffer im Ergebnis (kein Gleichstand, Import: „Gleichstand zählt für den
                    // Gast“ nur zur Sicherheit). [ORIGINAL] Ein Gleichstand mit Sieg des Gastes bleibt stehen (A706, FILE77: Halbfinale
                    // Spiel 4 4:4, Platz 8 gewinnt als Gast, 0x3166E). [APPROX] Gewinnt der Heimverein ein Remake-Spiel mit Gleichstand
                    // im Penaltyschießen, bekommt er den Treffer dazu, sonst läse der Import den Gast als Sieger.
                    var (hg, ag) = (m.HomeGoals, m.AwayGoals);
                    if (hg == ag && m.PenaltyWinner == m.Home)
                        hg++;
                    var (fg, sg) = homeFirst ? (hg, ag) : (ag, hg);
                    var marks = 30 * s.MarksOf(g);
                    // Gast trägt die Marken nach dem Tausch; das fünfte Spiel tauscht nur, wenn der Gast damit die Serie gewinnt.
                    var onAway = g < DatesPerRound - 1 || s.Wins(m.Away) >= PlayoffSeries.WinsNeeded;
                    var onFirst = (onAway ? m.Away : m.Home) == s.HomeClub;
                    goals[OriginalImport.PlayoffSlotCount * g + a] = OriginalExport.Byte(fg + (onFirst ? marks : 0));
                    goals[OriginalImport.PlayoffSlotCount * g + b] = OriginalExport.Byte(sg + (onFirst ? 0 : marks));
                }
            }
        }
        w.Block("07A9")[7] = (byte)round;
        w.Block("CCA3")[0] = (byte)game;
        w.Block("CFF8")[2] = (byte)new[] { 0, 8, 12 }[round];
    }
}

public sealed partial class RelegationGroup
{
    /// <summary>Aufstiegsrunde <paramref name="group"/> als Wettbewerb 1 der Gruppentabellen (Teilnehmer 0xCFFC + 4 · Gruppe).</summary>
    internal void ExportOriginal(OriginalSaveWriter w, int[] slotOf, int group, IReadOnlyList<Club> clubs)
    {
        var teams = w.Block("CFFC");
        for (var i = 0; i < Clubs.Count && i < 4; i++)
            teams[4 * group + i] = (byte)slotOf[Clubs[i]];
        var pairs = w.Block("CED8");
        var goals = w.Block("CDB8");
        for (var d = 0; d < Rounds.Count && d < 6; d++)
        {
            var at = 0x48 + 0x24 * group + 6 * d;
            var matches = Rounds[d].Matches;
            for (var p = 0; p < matches.Count && p < 2; p++)
            {
                pairs[at + 2 * p] = (byte)slotOf[matches[p].Home];
                pairs[at + 2 * p + 1] = (byte)slotOf[matches[p].Away];
                // [ORIGINAL] Tore nicht ausgetragener Termine 0 (Auslosung Datei 0x30786), kein Rest (CompetitionResidue.cs).
                var res = Results.FirstOrDefault(r => r.MatchDay == d + 1 && r.Home == matches[p].Home && r.Away == matches[p].Away);
                goals[at + 2 * p] = res is null ? (byte)0 : OriginalExport.Byte(res.HomeGoals);
                goals[at + 2 * p + 1] = res is null ? (byte)0 : OriginalExport.Byte(res.AwayGoals);
            }
        }
        OriginalExportGroup.WriteTable(w, slotOf, 1, group, Clubs, Table(clubs));
    }
}

/// <summary>Gruppentabellen des Originals (Wettbewerb 0 WM, 1 Aufstiegsrunden, 2 Europapokal, 3 Endrunde).</summary>
internal static class OriginalExportGroup
{
    /// <summary>Paarungen und Tore je Termin (0xCED8/0xCDB8 + 0x48 · Wettbewerb + 0x24 · Gruppe + 6 · Termin) und Tabelle.</summary>
    public static void Write(OriginalSaveWriter w, int[] slotOf, IReadOnlyList<Club> clubs, int competition, int group, CupGroup cup, int pairsPerDate)
    {
        var pairs = w.Block("CED8");
        var goals = w.Block("CDB8");
        for (var d = 0; d < cup.RoundCount && d < 6; d++)
        {
            var at = 0x48 * competition + 0x24 * group + 6 * d;
            var plan = cup.Pairings(d);
            for (var p = 0; p < plan.Count && p < pairsPerDate; p++)
            {
                pairs[at + 2 * p] = (byte)slotOf[plan[p].Home];
                pairs[at + 2 * p + 1] = (byte)slotOf[plan[p].Away];
                var index = d * plan.Count + p;
                // [ORIGINAL] Die Auslosung 0x30427 setzt die Tore aller Termine auf 0 (Datei 0x30786); unter einer laufenden Gruppe
                // steht also kein Rest (CompetitionResidue.cs).
                goals[at + 2 * p] = index < cup.Results.Count ? OriginalExport.Byte(cup.Results[index].HomeGoals) : (byte)0;
                goals[at + 2 * p + 1] = index < cup.Results.Count ? OriginalExport.Byte(cup.Results[index].AwayGoals) : (byte)0;
            }
        }
        WriteTable(w, slotOf, competition, group, cup.Teams, cup.Table(clubs));
    }

    /// <summary>
    /// Platzliste 0xCD88 (Index des Teilnehmers je Platz), Punkte 0xCD58, Tore 0xCD28, Gegentore 0xCCF8 je + 12 · Wettbewerb + 6 · Gruppe.
    /// [APPROX] Punkte und Tore je Teilnehmerindex (die Summe prüft der Import; Zuordnung je Platz oder je Teilnehmer nicht belegt).
    /// </summary>
    public static void WriteTable(OriginalSaveWriter w, int[] slotOf, int competition, int group, IReadOnlyList<int> teams, IReadOnlyList<TableRow> table)
    {
        var at = 12 * competition + 6 * group;
        for (var place = 0; place < table.Count && place < 6; place++)
        {
            var row = table[place];
            var index = teams.ToList().IndexOf(row.Club.Index);
            w.Block("CD88")[at + place] = (byte)Math.Max(index, 0);
            if (index < 0)
                continue;
            w.Block("CD58")[at + index] = OriginalExport.Byte(row.PointsPlus);
            w.Block("CD28")[at + index] = OriginalExport.Byte(row.GoalsFor);
            w.Block("CCF8")[at + index] = OriginalExport.Byte(row.GoalsAgainst);
        }
    }
}
