namespace EishockeyManager.Core;

/// <summary>Gespeicherter Managerwert im Managersatz (DGROUP 0x974B + 0x1AF · m, Managersatz +0xF0).</summary>
/// <remarks>
/// [ORIGINAL] Nur 0x952C mit Schalter ≠ 0 schreibt das Byte (Datei 0x09672–0x096E2): 100 bei weniger als neun aufgestellten und
/// eingesetzten Spielern, sonst clamp(d / 5 + 20, 0, 40) (<see cref="MatchEngine.ManagedTeamValues"/>). Schalter 1 haben nur die
/// Aufrufe im Tageslauf nach den Managerzügen (Datei 0x54FBF, Schleife m &lt; [0x386]) und die Ligapaarungen im Spielablauf (Datei
/// 0x4F1D5); alle übrigen Aufrufe (Spielstart 0x2A073, Tag mit Ereignis 0x54DAA, Verlassen der Aufstellung 0x4151A, Laden 0x55317 …)
/// rufen mit 0 und lassen das Byte stehen. Spielstart: 0 (FILE01, FILE02). Werte: FILE03 17, FILE14 100 (zu wenige Spieler),
/// FILE38 13, FILE44 10. Gelesen wird es von den Verletzungen im Spiel 0x38B8F und den Strafen 0x35890; das Remake rechnet den Wert
/// dort aus demselben Stand (<c>MatchEngine.Live.cs</c>), hier steht nur, was der Spielstand trägt.
/// [APPROX] Den Aufruf aus den Ligapaarungen im Spielablauf (Datei 0x4F1C1–0x4F1E4, nach dem Fenster der Seite 7) bildet das
/// Remake nicht nach: ein Bildschirm ändert keinen Spielstand (AGENTS.md §4), und zwischen Tageslauf und Spiel ändert sich die
/// Aufstellung nur durch Verletzungen im Spiel.
/// </remarks>
public sealed partial class Manager
{
    /// <summary>Versatz im Managersatz 965B (DGROUP 0x974B − 0x965B).</summary>
    internal const int StoredManagerValueField = 0xF0;

    private int _storedManagerValue;

    /// <summary>Managerwert, den der letzte Tageslauf nach den Zügen gespeichert hat (0 vor dem ersten).</summary>
    public int StoredManagerValue
    {
        get => _storedManagerValue;
        internal set => _storedManagerValue = value & 0xFF;
    }
}
