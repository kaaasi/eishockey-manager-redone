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
    private void KeepUnplayedDraw(Action<OriginalSaveWriter, int[]> export)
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
    /// Weltkugel“), sonst führt <see cref="DebCup"/> sie selbst.
    /// </summary>
    private void WriteCupSlotResidue(OriginalSaveWriter w)
    {
        if (_groupResidue is null)
            return;
        var residue = _groupResidue[Array.IndexOf(GroupResidueBlocks, "5CFB")];
        var from = DebCup is null ? 0 : 0x20;
        residue.AsSpan(from).CopyTo(w.Block("5CFB").AsSpan(from));
    }
}
