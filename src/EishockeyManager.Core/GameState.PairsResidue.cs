namespace EishockeyManager.Core;

/// <summary>
/// Paarungszeile DGROUP 0x5D7B (12 Byte je Liga) nach dem letzten Spieltag und in importierten Ständen.
/// </summary>
/// <remarks>
/// [ORIGINAL] Den Spielplan eines Termins legt 0x4E7C7 in 0x5D7B ab – für die Ligen vor jedem Spieltag (Tagesbeginn 0x36CD3) und
/// beim Aufbau des Hauptmenüs nach dem Tag, für die Gruppen in der Gruppenauslosung 0x30427: je Gruppe und Runde schreibt sie die
/// Plätze der Paarungen in 0x5D7B + 0–3 und überträgt sie in die Paarungen 0xCED8 (Datei 0x3068B–0x30710). Nach dem 44. Spieltag
/// schreibt keine Liga mehr; die Zeile der Bundesliga beginnt dann mit den Paarungen der letzten Runde der zuletzt gelosten Gruppe,
/// der Aufstiegsrunde 2. Liga/Oberliga (FILE22: 1E 0F 19 11, FILE44: 21 11 22 17 = 0xCED8 + 0x48 + 0x24 + 6 · 5).
/// [APPROX] Die Auslosung der WM-Gruppen nach dem 14. April überschreibt die Zeile im Original erneut; das Remake schreibt weiter
/// die der Aufstiegsrunde. Gepatchte Stände tragen in 0x5D7B Werte, die kein Spieltag geschrieben hat (FILE13, FILE16: 00 01 02 …,
/// FILE16A: Zeile der 2. Liga): Der Import hält die Zeile fest, der Export schreibt sie, solange Saison, Tag und Spieltag des
/// Imports gelten.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Paarungszeile 0x5D7B aus dem importierten Stand.</summary>
    private byte[]? _pairsResidue;

    /// <summary>Saison, Tag und gespielte Spieltage, für die <see cref="_pairsResidue"/> gilt.</summary>
    private (int Season, int Day, int Played) _pairsResidueAt;

    /// <summary>Import: Paarungszeile festhalten (nach dem Nachspielen bis zum Tag des Stands).</summary>
    private void KeepPairsResidue(byte[] pairs)
    {
        _pairsResidue = pairs.ToArray();
        _pairsResidueAt = (Season, Seasons.CurrentDay, PlayedMatchDays);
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
        if (_pairsResidue is { } residue && _pairsResidueAt == (Season, Seasons.CurrentDay, PlayedMatchDays))
            residue.AsSpan(0, Math.Min(residue.Length, pairs.Length)).CopyTo(pairs);
    }
}
