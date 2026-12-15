using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Gruppentabellen des Originals außerhalb laufender Gruppen: Reste früherer Wettbewerbe (Teilnehmer 0xCFFC, Paarungen 0xCED8,
/// Tore 0xCDB8, Platzliste 0xCD88, Punkte 0xCD58, Tore 0xCD28, Gegentore 0xCCF8, Siege der Play-offs 0xCCA4).
/// </summary>
/// <remarks>
/// [ORIGINAL] Nur die Gruppenauslosung 0x30427 schreibt den Bereich einer Gruppe neu (Teilnehmer, Paarungen aller Termine
/// Datei 0x30710, Tore 0 Datei 0x30786, Tabelle Datei 0x307B7–0x30831); die Spiele schreiben Tore und Tabelle der laufenden Gruppe
/// (0x30852, 0x3183C). Niemand löscht eine abgeschlossene Gruppe: Im Verlauf FILE52 Tag 1–8 schreibt außer Laden und Sichern
/// keiner CDB8, CED8, CD88, CD28, CFFC oder CCA4 (<c>docs/analyse/dosbox-debug.md</c> §4). Der Import hält die Blöcke fest, der
/// Export schreibt sie unter die laufenden Wettbewerbe. [APPROX] Endet ein Wettbewerb im Remake und verschwindet sein Objekt,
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
            _groupResidue[i].CopyTo(w.Block(GroupResidueBlocks[i]), 0);
    }
}
