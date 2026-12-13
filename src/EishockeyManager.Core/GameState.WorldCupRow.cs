namespace EishockeyManager.Core;

/// <summary>Zeile 3 der Tagesergebnisse DGROUP 0x5C4B (= 0x5CAB): Tore der WM-Endrunde und des letzten Freundschaftsspiels.</summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Das Freundschaftsspiel 0x30365 setzt Platz 0/1 auf 0, spielt (0x36B5D) und lässt das Ergebnis dort stehen
///   (Datei 0x30377–0x303CB; FILE19: Deutschland – Schweden 2:1).</item>
/// <item>[ORIGINAL] 0x30427 leert die Zeile (Datei 0x3043E–0x30456): Anmeldung der WM 0x30E7B(0) und des Europapokals 0x3139F(0)
///   zum Saisonbeginn, Beginn der Play-offs 0x31934(0) (Datei 0x31A03). Jeder Gruppentermin der WM leert die Plätze 0–11
///   (Datei 0x30F32, 0x309AD/0x309BA), der fünfte die ganze Zeile (Datei 0x30FD4).</item>
/// <item>[ORIGINAL] Die K.-o.-Termine der WM lassen ihre Ergebnisse stehen (<see cref="WorldCup.ExportOriginal"/>).</item>
/// </list>
/// Hier steht das Freundschaftsspiel, solange es niemand überschrieben hat.
/// </remarks>
public sealed partial class GameState
{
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
