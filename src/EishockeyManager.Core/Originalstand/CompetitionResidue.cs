using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Gruppentabellen des Originals außerhalb laufender Gruppen: Reste früherer Wettbewerbe (Teilnehmer 0xCFFC, Paarungen 0xCED8,
/// Tore 0xCDB8, Platzliste 0xCD88, Punkte 0xCD58, Tore 0xCD28, Gegentore 0xCCF8, Siege der Play-offs 0xCCA4) und Plätze der
/// K.-o.-Wettbewerbe 0x5CFB.
/// </summary>
/// <remarks>
/// [ORIGINAL] Nur die Gruppenauslosung 0x30427 schreibt den Bereich einer Gruppe neu (Teilnehmer, Paarungen aller Termine
/// Datei 0x30710, Tore 0 Datei 0x30786, Tabelle Datei 0x307B7–0x30831); die Spiele schreiben Tore und Tabelle der laufenden Gruppe
/// (0x30852, 0x3183C). Niemand löscht eine abgeschlossene Gruppe: Im Verlauf FILE52 Tag 1–8 schreibt außer Laden und Sichern
/// keiner CDB8, CED8, CD88, CD28, CFFC oder CCA4 (<c>docs/analyse/dosbox-debug.md</c> §4). Der Import hält die Blöcke fest, der
/// Export schreibt sie unter die laufenden Wettbewerbe. Ebenso die Plätze 0x5CFB: Auslosung und Rundenwechsel schreiben nur die
/// Plätze des laufenden Wettbewerbs (Europapokal 0x341AB, Play-offs 0x31934, K.-o.-Runden der WM 0x30E7B), dahinter bleiben Reste
/// (FILE36–FILE43A: Endrunde des Europapokals auf den WM-Plätzen, FILE48 Ländersätze, FILE19). [APPROX] Endet ein Wettbewerb im Remake und verschwindet sein Objekt,
/// steht dort wieder der Rest des importierten Stands, nicht der des Remakes; Remake-eigene Stände haben keine Reste.
/// </remarks>
public sealed partial class CompetitionModule
{
    /// <summary>Bytes der Gruppentabellen (Blockliste in OriginalImport.Cups.cs) aus dem importierten Stand; null ohne Import.</summary>
    private byte[][]? _groupResidue;

    /// <summary>Export: Reste in die Blöcke schreiben, bevor die laufenden Wettbewerbe sie überschreiben.</summary>
    internal void WriteGroupResidue(OriginalSaveWriter w)
    {
        if (_groupResidue is null)
            return;
        for (var i = 0; i < GroupResidueBlocks.Length; i++)
            if (GroupResidueBlocks[i] != "5CFB")
                _groupResidue[i].CopyTo(w.Block(GroupResidueBlocks[i]), 0);
    }

    /// <summary>
    /// Auslosung eines Wettbewerbs, den das Remake in diesem Spielmodus nicht führt: [ORIGINAL] 0x3139F und 0x341AB schreiben Plätze und
    /// Gruppen am Saisonwechsel in jedem Modus neu (TAG06 → TAG07: 5CFB +0x00–0x27, CFFC +0x8, CED8 +0x90). Sie ersetzen die Reste des
    /// importierten Stands; ohne Import gibt es keine.
    /// </summary>
    private void KeepUnplayedDraw(Action<OriginalSaveWriter, int[]> export) => KeepInGroupResidue(export);

    /// <summary>
    /// Saisonwechsel, solange die Sätze der alten Saison gelten: die Aufstiegsrunden in die Reste übernehmen. [ORIGINAL] Der Saisonwechsel
    /// löscht sie nicht und schreibt die Satznummern nicht um (0x36169 fasst 0xCFFC und 0xCED8 nicht an). Einen Zwangsabstieg trägt 0x54C9F
    /// in die Paarungen des ersten Termins ein (0xCED8 + 0x48 + 0x24 · Gruppe + Teilnehmer, Datei 0x5602D–0x560B4), aus denen der
    /// Austausch die Vereine liest (Datei 0x5618D, 0x561F9). Beleg FILE84 → TAG01: 0xCED8 +0x48 0 → 3 und +0x6C 17 → 16.
    /// </summary>
    private void KeepRelegationGroups(SeasonRecord record)
    {
        var groups = _game.Seasons.RelegationGroups.Take(2).ToList();
        if (groups.Count == 0)
            return;
        var forced = record.Managers.Where(m => m.Events.Contains(SeasonEvent.ForcedRelegation)).Select(m => m.Club).ToList();
        KeepInGroupResidue((w, slotOf) =>
        {
            for (var g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                group.ExportOriginal(w, slotOf, g, _game.Clubs);
                var table = group.Table(_game.Clubs).Select(r => r.Club.Index).ToList();
                var places = table.ToArray();
                var count = 0;
                foreach (var club in forced.Where(c => _game.Clubs[c].League == group.Upper))
                    SeasonModule.InsertForcedRelegation(places, count++, club, c => _game.Clubs[c].League == group.Upper);
                for (var p = 0; count > 0 && p < places.Length; p++)
                    w.Block("CED8")[0x48 + 0x24 * g + group.Clubs.ToList().IndexOf(table[p])] = (byte)slotOf[places[p]];
            }
        });
    }

    /// <summary>
    /// Auslosung der Endrunde des Europapokals (Wettbewerb 3) oder der Aufstiegsrunden (1). [ORIGINAL] 0x30427 leert zuerst die Plätze 0x5D5B
    /// (0xFF, Datei 0x3043E). Den Plan einer Vierergruppe bildet es in 0x5D7B + 0–3 und überträgt je Termin sechs Byte in die Paarungen (Datei
    /// 0x306D4–0x30717): Das dritte Paar ist das dritte der Bundesliga-Zeile, die dort noch steht. Die Platzliste beginnt mit 0 … 5 (Datei
    /// 0x30831). Beleg Verlauf FILE94 TAG24, TAG54.
    /// </summary>
    internal void KeepGroupDraw(int competition, int groups)
    {
        if (Schedules.GetValueOrDefault(League.Bundesliga) is not { Count: > 0 } plan)
            return;
        // 0x4E7C7 schreibt die Zeile beim Aufbau des Hauptmenüs (nächster Spieltag) und am Spieltag selbst (Datei 0x36CD3).
        var row = PlayedMatchDays > SeasonModule.MatchDaysAtMenu ? PlayedMatchDays - 1 : PlayedMatchDays;
        var matches = plan[Math.Clamp(row, 0, plan.Count - 1)].Matches;
        KeepInGroupResidue((w, slotOf) =>
        {
            w.Block("5CFB").AsSpan(0x60, 32).Fill(OriginalImport.CupSlotEnd);
            for (var g = 0; g < groups; g++)
            {
                for (var d = 0; d < 6 && matches.Count > 2; d++)
                {
                    var at = 0x48 * competition + 0x24 * g + 6 * d;
                    w.Block("CED8")[at + 4] = (byte)slotOf[matches[2].Home];
                    w.Block("CED8")[at + 5] = (byte)slotOf[matches[2].Away];
                }
                for (var place = 4; place < 6; place++)
                    w.Block("CD88")[12 * competition + 6 * g + place] = (byte)place;
            }
        });
    }

    /// <summary>
    /// Paarungen eines Gruppentermins in den Plätzen 0x5D5B ab <paramref name="at"/>. [ORIGINAL] Europapokal ab 0 (Datei 0x3144F),
    /// Aufstiegsrunden ab dem Anfang der Play-off-Runde DGROUP 0xCFFA = 0, 8, 12 (Datei 0x31A61–0x31AA1); die der früheren Termine
    /// bleiben stehen (Verlauf FILE94 TAG21–TAG26, TAG55–TAG58).
    /// </summary>
    internal void KeepGroupDate(IReadOnlyList<(int Home, int Away)> pairings, int at = 0) => KeepInGroupResidue((w, slotOf) =>
    {
        var slots = w.Block("5CFB").AsSpan(0x60 + at);
        for (var i = 0; i < pairings.Count; i++)
        {
            slots[2 * i] = (byte)slotOf[pairings[i].Home];
            slots[2 * i + 1] = (byte)slotOf[pairings[i].Away];
        }
    });

    private void KeepInGroupResidue(Action<OriginalSaveWriter, int[]> export)
    {
        if (_groupResidue is null)
            return;
        var w = new OriginalSaveWriter();
        for (var i = 0; i < GroupResidueBlocks.Length; i++)
            _groupResidue[i].CopyTo(w.Block(GroupResidueBlocks[i]), 0);
        export(w, OriginalExport.Slots(_game));
        for (var i = 0; i < GroupResidueBlocks.Length; i++)
            w.Block(GroupResidueBlocks[i]).CopyTo(_groupResidue[i], 0);
    }

    /// <summary>
    /// Export: Plätze der K.-o.-Wettbewerbe 0x5CFB (Europapokal +0x20, Play-offs und Aufstiegsrunde +0x40, WM +0x60) aus dem
    /// importierten Stand, vor den laufenden Wettbewerben; die Plätze des DEB-Pokals (+0x00) nur ohne DEB-Pokal im Remake (Modus „nur
    /// Weltkugel“), sonst führt <see cref="CompetitionModule.DebCup"/> sie selbst.
    /// </summary>
    private void WriteCupSlotResidue(OriginalSaveWriter w)
    {
        if (_groupResidue is null)
            return;
        var residue = _groupResidue[Array.IndexOf(GroupResidueBlocks, "5CFB")];
        var from = DebCup is null ? 0 : 0x20;
        residue.AsSpan(from).CopyTo(w.Block("5CFB").AsSpan(from));
    }

    // Tabellensätze (DGROUP 0x825A + 0x50 · Satz) der Vereine ohne Liga und der Länder: Reste früherer Saisons bzw. Wettbewerbe.
    // [ORIGINAL] Die Spieltage schreiben Punkte, Tore, Spiele, Siege und Niederlagen nur in die Sätze der Ligavereine; ein Verein, der
    // die Ligen verlässt, behält die Werte seiner letzten Saison (FILE17 Satz 36, FILE44B Satz 38/39: Punkte und Tore der Vorsaison).
    // Die Länder tragen dort im Modus „nur Weltkugel“ ihre WM-Gruppentabellen samt Bilanz der Gruppe (FILE20, FILE48). Der Import hält die Sätze dieser Vereine
    // fest (je Verein), der Export schreibt sie unter die Felder, die er selbst führt (Bilanz außer bei den Ländern, Tabellenfeld,
    // Platzfelder, Strafminuten). Steigt ein Verein ab, bleiben am Saisonwechsel nur die Sicherungen stehen (KeepRelegatedTables).
    // Die laufende WM-Gruppe schreibt WorldCup.ExportTables darüber.

    /// <summary>Tabellensatz je Verein ohne Liga (Satz 36–63) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, byte[]> _tableResidue = [];

    /// <summary>Import: Tabellensätze der Vereine ohne Liga festhalten (<paramref name="clubOf"/> je Satz).</summary>
    internal void KeepTableResidue(OriginalSaveGame save, int[] clubOf)
    {
        _tableResidue.Clear();
        var table = save.Block("8257");
        for (var slot = 3 * GameState.ClubsPerLeague; slot < OriginalImport.TeamSlots; slot++)
        {
            // Der Block endet 3 Byte vor dem Ende des letzten Satzes (Block 0x8257, Sätze ab 0x825A).
            var at = OriginalImport.TableField(0x825A, slot);
            _tableResidue[clubOf[slot]] = table.AsSpan(at, Math.Min(OriginalImport.TableRecordLength, table.Length - at)).ToArray();
        }
    }

    /// <summary>Saisonwechsel, vor jeder Änderung der Ligen: Aufstiegsrunden und Tabellen der Absteiger in die Reste übernehmen.</summary>
    internal void KeepFinishedSeason(SeasonRecord record)
    {
        KeepRelegationGroups(record);
        KeepRelegatedTables(c => c.Index < NewGame.SelectableClubs && record.NextLeague(c.Index, c.League) is null);
    }

    /// <summary>
    /// Sicherungen eines Tabellensatzes: Punkte +0x02/+0x03, Tore +0x18/+0x19, Gegentore +0x1C/+0x1D, Siege +0x28, Niederlagen +0x2C.
    /// </summary>
    private static readonly int[] TableBackupFields = [0x02, 0x03, 0x18, 0x19, 0x1C, 0x1D, 0x28, 0x2C];

    /// <summary>
    /// Saisonwechsel, solange die Tabelle der alten Saison steht: Tabellensätze der Vereine, die die Ligen verlassen. [ORIGINAL] Der
    /// Saisonwechsel leert in allen Sätzen nur die laufenden Felder; die Sicherungen (0x4F325) schreibt erst wieder ein Spieltag, und nur für
    /// Ligavereine. Beleg FILE84 → TAG01: Sätze 39 und 41, die beiden Absteiger der Oberliga.
    /// </summary>
    private void KeepRelegatedTables(Func<Club, bool> leaves)
    {
        var relegated = _game.Clubs.Where(c => c.League is not null && leaves(c)).ToList();
        if (relegated.Count == 0 || !OriginalExport.HasOriginalLeagues(_game))
            return;
        var w = new OriginalSaveWriter();
        var slotOf = OriginalExport.Slots(_game);
        WriteLeague(w, slotOf);
        var table = w.Block("8257");
        foreach (var club in relegated)
        {
            var record = new byte[OriginalImport.TableRecordLength];
            var at = OriginalImport.TableField(0x825A, slotOf[club.Index]);
            foreach (var field in TableBackupFields)
                record[field] = table[at + field];
            _tableResidue[club.Index] = record;
        }
    }

    /// <summary>Export: Reste in die Sätze der Vereine ohne Liga schreiben (vor Bilanz und Tabellenfeld).</summary>
    private void WriteTableResidue(byte[] table, int[] slotOf)
    {
        foreach (var (club, record) in _tableResidue)
            if (club < _game.Clubs.Count && _game.Clubs[club].League is null && slotOf[club] < OriginalImport.TeamSlots)
            {
                var at = OriginalImport.TableField(0x825A, slotOf[club]);
                record.AsSpan(0, Math.Min(record.Length, table.Length - at)).CopyTo(table.AsSpan(at));
            }
    }

    // Paarungszeile DGROUP 0x5D7B (12 Byte je Liga) nach dem letzten Spieltag und in importierten Ständen.
    // [ORIGINAL] Den Spielplan eines Termins legt 0x4E7C7 in 0x5D7B ab – für die Ligen vor jedem Spieltag (Tagesbeginn 0x36CD3) und
    // beim Aufbau des Hauptmenüs nach dem Tag, für die Gruppen in der Gruppenauslosung 0x30427: je Gruppe und Runde schreibt sie die
    // Plätze der Paarungen in 0x5D7B + 0–3 und überträgt sie in die Paarungen 0xCED8 (Datei 0x3068B–0x30710). Nach dem 44. Spieltag
    // schreibt keine Liga mehr; die Zeile der Bundesliga beginnt dann mit den Paarungen der letzten Runde der zuletzt gelosten Gruppe,
    // der Aufstiegsrunde 2. Liga/Oberliga (FILE22: 1E 0F 19 11, FILE44: 21 11 22 17 = 0xCED8 + 0x48 + 0x24 + 6 · 5).
    // [APPROX] Die Auslosung der WM-Gruppen nach dem 14. April überschreibt die Zeile im Original erneut; das Remake schreibt weiter
    // die der Aufstiegsrunde. Gepatchte Stände tragen in 0x5D7B Werte, die kein Spieltag geschrieben hat (FILE13, FILE16: 00 01 02 …,
    // FILE16A: Zeile der 2. Liga): Der Import hält die Zeile fest, der Export schreibt sie, solange Saison, Tag und Spieltag des
    // Imports gelten.

    /// <summary>Paarungszeile 0x5D7B aus dem importierten Stand.</summary>
    private byte[]? _pairsResidue;

    /// <summary>Saison, Tag und gespielte Spieltage, für die <see cref="_pairsResidue"/> gilt.</summary>
    private (int Season, int Day, int Played) _pairsResidueAt;

    /// <summary>Import: Paarungszeile festhalten (nach dem Nachspielen bis zum Tag des Stands).</summary>
    internal void KeepPairsResidue(byte[] pairs)
    {
        _pairsResidue = pairs.ToArray();
        _pairsResidueAt = (_game.Season, _game.CurrentDay, PlayedMatchDays);
    }

    /// <summary>
    /// Export nach den Paarungen der Ligen: nach dem letzten Spieltag die letzte Runde der Aufstiegsrunde 2. Liga/Oberliga in
    /// 0x5D7B + 0–3, im Stand des Imports dessen Zeile.
    /// </summary>
    private void WritePairsAfterLeague(byte[] pairs, int[] slotOf, bool leagueOver)
    {
        if (leagueOver && _game.Seasons.RelegationGroups.Count > 1 && _game.Seasons.RelegationGroups[1].Rounds is { Count: > 0 } rounds)
        {
            var last = rounds[^1].Matches;
            for (var p = 0; p < Math.Min(last.Count, 2); p++)
            {
                pairs[2 * p] = (byte)slotOf[last[p].Home];
                pairs[2 * p + 1] = (byte)slotOf[last[p].Away];
            }
        }
        if (_pairsResidue is { } residue && _pairsResidueAt == (_game.Season, _game.CurrentDay, PlayedMatchDays))
            residue.AsSpan(0, Math.Min(residue.Length, pairs.Length)).CopyTo(pairs);
    }

    /// <summary>
    /// [ORIGINAL] K.-o.-Plätze der WM bzw. Aufstiegsrunde (5CFB +0x60–0x7F): nach dem Saisonwechsel leer (0xFF; Beleg FILE84 → TAG01, Verlauf
    /// Tag 1), auch im Modus „nur Weltkugel“ (TAG06 → TAG07).
    /// </summary>
    internal void ClearWorldCupSlotResidue()
    {
        if (_groupResidue is not null)
            _groupResidue[Array.IndexOf(GroupResidueBlocks, "5CFB")].AsSpan(0x60, 32).Fill(0xFF);
    }
}

/// <summary>
/// Plätze des DEB-Pokals hinter dem Endbyte 0xFF (DGROUP 0x5CFB + 0 … 31): Reste früherer Runden.
/// </summary>
/// <remarks>
/// [ORIGINAL] Am dritten Termin einer Runde schreibt 0x34B76 den Sieger einer Paarung auf ihren ersten Platz (gewinnt der zweite
/// Verein, kopiert Datei 0x34D25–0x34D30 Platz 2k + 1 nach 2k); 0x3489D rückt danach die Sieger nach vorn (Platz i = Platz 2i für
/// i &lt; n, Datei 0x348F7–0x3491F), setzt Platz n = 0xFF (Datei 0x3493F) und lost nur die Plätze 0 … n − 1 neu aus. Alles hinter
/// Platz n bleibt stehen. Beleg Verlauf FILE52 TAG07 (Runde 2): Platz 16 = 0xFF, 17 … 31 = 04 07 07 1E 20 09 09 0F 0F 02 02 0B 0B 0A
/// 0A (Sieger und zweiter Verein der Paarungen 8 … 15 der ersten Runde, TAG06). Die Reste führt das Remake als Vereinsindex.
/// </remarks>
public sealed partial class DebCup
{
    /// <summary>Kein Rest bekannt (der Export schreibt 0xFF).</summary>
    private const int NoResidue = -2;

    /// <summary>Platz mit Endbyte 0xFF.</summary>
    private const int EndResidue = -1;

    private readonly int[] _slotResidue = Enumerable.Repeat(NoResidue, Teams).ToArray();

    /// <summary>Import: Plätze des Stands (Vereinsindex, 0xFF als Endbyte).</summary>
    internal void KeepSlotResidue(ReadOnlySpan<byte> slots, int[] clubOf)
    {
        for (var i = 0; i < Teams; i++)
            _slotResidue[i] = slots[i] == OriginalImport.CupSlotEnd ? EndResidue : slots[i] < clubOf.Length ? clubOf[slots[i]] : NoResidue;
    }

    /// <summary>[ORIGINAL] Rundenwechsel 0x34B76/0x3489D auf den Plätzen nachbilden (siehe Klasse), vor der neuen Auslosung.</summary>
    private void AdvanceSlotResidue()
    {
        var ties = _rounds[^1];
        for (var k = 0; k < ties.Count && 2 * k + 1 < Teams; k++)
        {
            _slotResidue[2 * k] = ties[k].Winner ?? ties[k].First;
            _slotResidue[2 * k + 1] = ties[k].Second;
        }
        var n = ties.Count;
        for (var i = 0; i < n && i < Teams / 2; i++)
            _slotResidue[i] = _slotResidue[2 * i];
        if (n < Teams)
            _slotResidue[n] = EndResidue;
    }

    /// <summary>Export: Plätze ab <paramref name="from"/> aus den Resten.</summary>
    private void WriteSlotResidue(Span<byte> slots, int[] slotOf, int from)
    {
        for (var i = from; i < Teams; i++)
            slots[i] = _slotResidue[i] switch
            {
                >= 0 and var club when club < slotOf.Length => (byte)slotOf[club],
                _ => OriginalImport.CupSlotEnd,
            };
    }
}
