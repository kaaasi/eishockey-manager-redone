namespace EishockeyManager.Core;

/// <summary>Spielstand – Zugriff auf die Spielstand-Optionen.</summary>
public sealed partial class GameState
{
    /// <summary>Spielstand-Optionen (Optionsbildschirm 0x2CD1C), gespeichert mit der Spielvorbereitung.</summary>
    public GameOptions Options => Setup.Options;
}

public sealed partial class Manager
{
    /// <summary>
    /// Option „Scrolling“ (Optionsbildschirm Index 14): Werte in Taktik und Bandenwerbung rollen; aus stehen sie sofort da.
    /// [ORIGINAL] DGROUP 0x120 + Manager, Anfangswert 1 (Datei 0x16EF0). Leser sind nur der Optionsbildschirm (0x2D014, 0x2D42C), die
    /// Bandenwerbung (0x2AA0F, 0x2AE6F) und die Taktik (0x48C30); die Regler der Spielvorbereitung rollen immer (0x2894A).
    /// </summary>
    public bool Scrolling { get; private set; } = true;

    /// <summary>[ORIGINAL] Klick auf Index 14: <c>xor 1</c> beim Manager am Zug (Datei 0x2D3D0).</summary>
    internal void ToggleScrolling() => Scrolling = !Scrolling;

    internal void SetScrolling(bool value) => Scrolling = value;
}
