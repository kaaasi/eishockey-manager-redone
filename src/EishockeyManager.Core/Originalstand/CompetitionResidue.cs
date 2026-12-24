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
public sealed partial class GameState
{
    /// <summary>Bytes der Gruppentabellen (Blockliste in OriginalImport.Cups.cs) aus dem importierten Stand; null ohne Import.</summary>
    private byte[][]? _groupResidue;

    /// <summary>Export: Reste in die Blöcke schreiben, bevor die laufenden Wettbewerbe sie überschreiben.</summary>
    private void WriteGroupResidue(OriginalSaveWriter w)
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
    internal void KeepUnplayedDraw(Action<OriginalSaveWriter, int[]> export)
    {
        if (_groupResidue is null)
            return;
        var w = new OriginalSaveWriter();
        for (var i = 0; i < GroupResidueBlocks.Length; i++)
            _groupResidue[i].CopyTo(w.Block(GroupResidueBlocks[i]), 0);
        export(w, OriginalExport.Slots(this));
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
        var from = Cups.DebCup is null ? 0 : 0x20;
        residue.AsSpan(from).CopyTo(w.Block("5CFB").AsSpan(from));
    }

    // Tabellensätze (DGROUP 0x825A + 0x50 · Satz) der Vereine ohne Liga und der Länder: Reste früherer Saisons bzw. Wettbewerbe.
    // [ORIGINAL] Die Spieltage schreiben Punkte, Tore, Spiele, Siege und Niederlagen nur in die Sätze der Ligavereine; ein Verein, der
    // die Ligen verlässt, behält die Werte seiner letzten Saison (FILE17 Satz 36, FILE44B Satz 38/39: Punkte und Tore der Vorsaison).
    // Die Länder tragen dort im Modus „nur Weltkugel“ ihre WM-Gruppentabellen samt Bilanz der Gruppe (FILE20, FILE48). Der Import hält die Sätze dieser Vereine
    // fest (je Verein), der Export schreibt sie unter die Felder, die er selbst führt (Bilanz außer bei den Ländern, Tabellenfeld,
    // Platzfelder, Strafminuten). [APPROX] Steigt ein Verein im Remake aus den Ligen ab, steht dort der Rest des importierten Stands (bzw. 0), nicht
    // die Werte seiner letzten Saison. Die laufende WM-Gruppe schreibt WorldCup.ExportTables darüber.

    /// <summary>Tabellensatz je Verein ohne Liga (Satz 36–63) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, byte[]> _tableResidue = [];

    /// <summary>Import: Tabellensätze der Vereine ohne Liga festhalten (<paramref name="clubOf"/> je Satz).</summary>
    private void KeepTableResidue(OriginalSaveGame save, int[] clubOf)
    {
        _tableResidue.Clear();
        var table = save.Block("8257");
        for (var slot = 3 * ClubsPerLeague; slot < OriginalImport.TeamSlots; slot++)
        {
            // Der Block endet 3 Byte vor dem Ende des letzten Satzes (Block 0x8257, Sätze ab 0x825A).
            var at = OriginalImport.TableField(0x825A, slot);
            _tableResidue[clubOf[slot]] = table.AsSpan(at, Math.Min(OriginalImport.TableRecordLength, table.Length - at)).ToArray();
        }
    }

    /// <summary>Export: Reste in die Sätze der Vereine ohne Liga schreiben (vor Bilanz und Tabellenfeld).</summary>
    private void WriteTableResidue(byte[] table, int[] slotOf)
    {
        foreach (var (club, record) in _tableResidue)
            if (club < Clubs.Count && Clubs[club].League is null && slotOf[club] < OriginalImport.TeamSlots)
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
    private void KeepPairsResidue(byte[] pairs)
    {
        _pairsResidue = pairs.ToArray();
        _pairsResidueAt = (Season, CurrentDay, Cups.PlayedMatchDays);
    }

    /// <summary>
    /// Export nach den Paarungen der Ligen: nach dem letzten Spieltag die letzte Runde der Aufstiegsrunde 2. Liga/Oberliga in
    /// 0x5D7B + 0–3, im Stand des Imports dessen Zeile.
    /// </summary>
    private void WritePairsAfterLeague(byte[] pairs, int[] slotOf, bool leagueOver)
    {
        if (leagueOver && Seasons.RelegationGroups.Count > 1 && Seasons.RelegationGroups[1].Rounds is { Count: > 0 } rounds)
        {
            var last = rounds[^1].Matches;
            for (var p = 0; p < Math.Min(last.Count, 2); p++)
            {
                pairs[2 * p] = (byte)slotOf[last[p].Home];
                pairs[2 * p + 1] = (byte)slotOf[last[p].Away];
            }
        }
        if (_pairsResidue is { } residue && _pairsResidueAt == (Season, CurrentDay, Cups.PlayedMatchDays))
            residue.AsSpan(0, Math.Min(residue.Length, pairs.Length)).CopyTo(pairs);
    }

    // Zeile 3 der Tagesergebnisse DGROUP 0x5C4B (= 0x5CAB): Tore der WM-Endrunde und des letzten Freundschaftsspiels.
    // [ORIGINAL] Das Freundschaftsspiel 0x30365 setzt Platz 0/1 auf 0, spielt (0x36B5D) und lässt das Ergebnis dort stehen
    //   (Datei 0x30377–0x303CB; FILE19: Deutschland – Schweden 2:1).
    // [ORIGINAL] 0x30427 leert die Zeile (Datei 0x3043E–0x30456): Anmeldung der WM 0x30E7B(0) und des Europapokals 0x3139F(0)
    //   zum Saisonbeginn, Beginn der Play-offs 0x31934(0) (Datei 0x31A03). Jeder Gruppentermin der WM leert die Plätze 0–11
    //   (Datei 0x30F32, 0x309AD/0x309BA), der fünfte die ganze Zeile (Datei 0x30FD4).
    // [ORIGINAL] Die K.-o.-Termine der WM lassen ihre Ergebnisse stehen (WorldCup.ExportOriginal).
    // Hier steht das Freundschaftsspiel, solange es niemand überschrieben hat.

    private FriendlyMatch? _friendlyRow;

    /// <summary>Letztes Freundschaftsspiel, dessen Tore noch auf Platz 0/1 der Zeile stehen (null = überschrieben oder geleert).</summary>
    internal FriendlyMatch? FriendlyRow
    {
        get => _friendlyRow;
        set => _friendlyRow = value;
    }

    /// <summary>[ORIGINAL] 0x30427 bzw. ein WM-Termin überschreibt Platz 0/1 (siehe Klasse).</summary>
    internal void ClearFriendlyRow() => _friendlyRow = null;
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
