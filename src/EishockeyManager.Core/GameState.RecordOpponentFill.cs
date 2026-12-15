namespace EishockeyManager.Core;

/// <summary>
/// Gegner der Vereinsrekorde ohne Wert (DGROUP 0xBB0F + 8 · Satz + Art, Block AB7B +0xF94).
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Spielstart füllt alle Gegner mit einem festen Satz (FILE01: 4, FILE09: 2, FILE10: 1); ein Rekord schreibt seinen
/// Gegner, ein Platz ohne Rekord behält den Füllwert oder den Gegner eines früheren Rekords (FILE14, FILE23). Der Füllwert ist eine
/// Satznummer vom Spielstart; wandert der Verein später in einen anderen Satz, bleibt er stehen (FILE10 im Modus „nur Verein“: 1,
/// der Verein mit Datenbankindex 0 steht in Satz 4). Der Import hält die Bytes fest, der Export schreibt sie unter die Rekorde.
/// [APPROX] Remake-eigene Stände füllen mit dem aktuellen Satz des Vereins 0; ein im Remake gelöschter Rekord hinterlässt keinen
/// Gegner.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Gegnerbytes aller Sätze aus dem importierten Stand (8 · 64); null ohne Import.</summary>
    private byte[]? _recordOpponentFill;
}
