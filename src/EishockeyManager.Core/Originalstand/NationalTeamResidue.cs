using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Felder vom letzten Spiel im Vereinssatz des Managervereins im Modus „nur Weltkugel“ (far:9657 + 0x3D · Satz, +0x26–0x33 und +0x35–0x3A).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Spielvorbereitung 0x8365 schreibt vor jedem Spiel die Zeile der Automatik (+0x26–0x2B, Grundwert +0x2D, Angriff
/// +0x35–0x3A), das Spielende Modus, Reihen und Feldspieler (+0x2C–0x33) – auch in den Sätzen der Länder (WM, Freundschaftsspiele;
/// FILE14 Sätze 52–63: 3C/28 … , +0x32 = 5), im Modus „nur Weltkugel“ auch in den Satz des Managervereins, der dort den Namen
/// des Landes trägt (FILE11, FILE18–FILE21: +0x32 = 5). Für die Länder führt das Remake die Felder (<see cref="NationalModule.NationFieldTactics"/>);
/// den Satz des Managervereins hält der Import fest, der Export schreibt ihn zurück. [APPROX] Remake-eigene Stände schreiben dort 0.
/// </remarks>
public sealed partial class NationalModule
{
    /// <summary>Bytes +0x26–0x3A des Satzes je Verein aus dem importierten Stand (+0x34 Logo schreibt der Export selbst).</summary>
    private readonly Dictionary<int, byte[]> _nationRecordResidue = [];

    /// <summary>Erstes Feld des Rests im Vereinssatz.</summary>
    private const int NationResidueFrom = 0x26;

    /// <summary>Länge des Rests (+0x26–0x3A).</summary>
    private const int NationResidueLength = 0x3B - NationResidueFrom;

    /// <summary>Import: Felder vom letzten Spiel im Satz des Managervereins (Modus „nur Weltkugel“).</summary>
    internal void KeepNationRecordResidue(OriginalSaveGame save, int[] clubOf)
    {
        _nationRecordResidue.Clear();
        var records = save.Block("far:9657");
        for (var slot = 0; slot < clubOf.Length && slot < OriginalImport.TeamSlots; slot++)
            if (WorldOnly && _game.Managers.Count > 0 && clubOf[slot] == _game.Managers[0].ClubIndex)
                _nationRecordResidue[clubOf[slot]] =
                    records.AsSpan(slot * OriginalSaveGame.ClubRecordLength + NationResidueFrom, NationResidueLength).ToArray();
    }

    /// <summary>Export: Rest in den Satz des Managervereins schreiben, außer +0x34 (Logo).</summary>
    internal void WriteNationRecordResidue(Span<byte> record, Club club)
    {
        if (!_nationRecordResidue.TryGetValue(club.Index, out var residue))
            return;
        for (var i = 0; i < NationResidueLength; i++)
            if (NationResidueFrom + i != 0x34)
                record[NationResidueFrom + i] = residue[i];
    }

    // Freundschaftsspiele früherer Ämter in den Feldern DGROUP 0xD0DB/0xD0D3/0xD0CB/0xD0C3 (je 8 Byte).
    // [ORIGINAL] Die Anmeldung der WM 0x30E7B(0) setzt nur die Zahl DGROUP 0xD0C1 auf 0 (Datei 0x30EBE); Heim, Gast und Tore je Spiel
    // (geschrieben Datei 0x3C248–0x3C288) löscht niemand. Nach dem Saisonwechsel stehen die Spiele des letzten Amts darum weiter im
    // Spielstand, bis ein neues Spiel den Platz überschreibt (FILE21: Platz 0 Deutschland – Schweden 2:1 aus FILE19, Zahl 0). Das
    // Remake beginnt jedes Amt mit einer leeren Liste (NationalCoach.Friendlies); hier stehen nur die Reste je Platz.

    private readonly FriendlyMatch?[] _friendlyResidue = new FriendlyMatch?[NationalCoach.MaxFriendlies];

    /// <summary>Freundschaftsspiel auf Platz <paramref name="index"/> der Felder ohne laufendes Amt (null = Platz nie belegt).</summary>
    internal FriendlyMatch? FriendlyResidue(int index) => _friendlyResidue[index];

    internal void SetFriendlyResidue(int index, FriendlyMatch? match) => _friendlyResidue[index] = match;

    /// <summary>[ORIGINAL] Amtsende: die Spiele des Bundestrainers bleiben auf ihren Plätzen stehen (siehe Klasse).</summary>
    internal void KeepFriendlyResidue(NationalCoach coach)
    {
        for (var i = 0; i < coach.Friendlies.Count && i < _friendlyResidue.Length; i++)
            _friendlyResidue[i] = coach.Friendlies[i];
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

    /// <summary>[ORIGINAL] 0x30427 bzw. ein WM-Termin überschreibt Platz 0/1 (siehe oben).</summary>
    internal void ClearFriendlyRow() => _friendlyRow = null;

    // Gegner der Vereinsrekorde ohne Wert (AB7B +0xF94, OriginalImport.Records.cs) am Saisonwechsel: [ORIGINAL] eine Satznummer, die der
    // Satztausch 0x36169 wie jeden Vereinsindex mitführt (über 0x36146). Beleg FILE84 → TAG01 (Verlauf Tag 1): alle Füllbytes 4 stehen
    // danach auf 3, dem neuen Satz desselben Vereins.

    /// <summary>Verein je Satznummer vor dem Saisonwechsel; null ohne Import (dann gibt es keine Füllbytes).</summary>
    internal int[]? RecordFillClubs()
    {
        if (_recordOpponentFill is null)
            return null;
        var clubs = new int[_game.Clubs.Count];
        var slotOf = OriginalExport.Slots(_game);
        for (var club = 0; club < slotOf.Length; club++)
            clubs[slotOf[club]] = club;
        return clubs;
    }

    /// <summary>
    /// Füllbytes der Rekordgegner auf die Sätze der neuen Saison umschreiben: Der Satztausch 0x36169 führt die Zeile des Vereins und
    /// darin jede Satznummer mit (TAG06 → TAG07: Zeile 53 mit Füllwert 4 steht danach auf Zeile 55 mit 7).
    /// </summary>
    internal void MoveRecordFill(int[]? clubsBefore)
    {
        if (_recordOpponentFill is not { } fill || clubsBefore is null)
            return;
        var slotOf = OriginalExport.Slots(_game);
        var before = fill.ToArray();
        for (var i = 0; i < before.Length; i++)
        {
            var (row, kind) = (i / TeamRecords.Kinds, i % TeamRecords.Kinds);
            var target = slotOf[clubsBefore[row]] * TeamRecords.Kinds + kind;
            if (target < fill.Length)
                fill[target] = before[i] < clubsBefore.Length ? (byte)slotOf[clubsBefore[before[i]]] : before[i];
        }
    }
}
