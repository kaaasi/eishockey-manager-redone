namespace EishockeyManager.Core;

/// <summary>
/// Kaderplatz des zuletzt gewählten Torschützen, DGROUP 0xE2A7 (Torschütze 0x541D9).
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x541D9(Verein, Art, Schalter) sucht den ersten Managersatz m = 0 … 5, dessen Feld 965B + 0x1AF · m + 0x14 gleich dem
/// Verein ist (Datei 0x541E7–0x541FA, 0x54339–0x54342). Hat der Kader dieses Satzes mehr als drei eingesetzte Spieler
/// (0x120:0x66(m, 1), Datei 0x5420E–0x54217), wählt 0x386D1 den Schützen in [0xE2A7] (einziger Schreiber, Datei 0x5422C) und die
/// Vorlage in [0xE2A6]; sonst bleibt [0xE2A7] vom letzten Aufruf stehen. Bei einem Tor zählen danach Kaderplatz [0xE2A7] des
/// Satzes m (+0x22/+0x03 je Wettbewerb DGROUP 0xD0BF) und, nur in Wettbewerb 0, dessen Poolsatz +0x1B (Datei 0x5427E–0x54333).
/// Unbenutzte Managersätze 1–3 tragen Verein 0 (FILE52, <c>OriginalExport.Managers.cs</c>): Tore des Vereinssatzes 0 in einer
/// Managerpaarung zählen also auf dem Platz des zuletzt gewählten Schützen im ersten freien Satz und, da dieser Platz keinen Spieler
/// hat, auf Poolsatz 0 (Verlauf FILE52 Tag 3: EISBÄREN BERLIN gegen ES WEIßWASSER, Satz 1 Platz 18 und 24, Pool 0 +0x1B = 2;
/// <c>SquadModule.CountVacantGoal</c>). [0xE2A7] liegt im initialisierten DGROUP (Datei 0x25077 = 0) und nicht im
/// Spielstand: nach dem Programmstart 0. [APPROX] Das Remake beginnt auch nach dem Laden eines Stands mit 0 (das Original behält
/// den Wert, wenn im selben Programmlauf geladen wird).
/// </remarks>
public sealed class ScorerRegister
{
    /// <summary>DGROUP 0xE2A7: Kaderplatz des zuletzt gewählten Schützen.</summary>
    public int Slot { get; internal set; }

    /// <summary>DGROUP 0xE2A6: Kaderplatz der zuletzt gewählten Vorlage (Datei 0x5423F); nur die Meldung des Reporters liest ihn später noch.</summary>
    public int AssistSlot { get; internal set; }
}

/// <summary>Tor eines Vereins ohne eigenen Managersatz, das 0x541D9 einem freien Managersatz gutschreibt (<see cref="ScorerRegister"/>).</summary>
/// <param name="Record">Managersatz (erster freier Satz 1–3).</param>
/// <param name="Slot">Kaderplatz [0xE2A7] beim Tor.</param>
public readonly record struct VacantGoal(int Record, int Slot);
