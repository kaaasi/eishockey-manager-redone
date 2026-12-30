namespace EishockeyManager.Core;

/// <summary>
/// Was die Live-Anzeige in einer Minute tut (Teil A2): Augenzwinkern des Reporters und Pause.
/// </summary>
/// <param name="Wink">Zwinkern 0x130:0x39 vor der Pause.</param>
/// <param name="PauseUnits">Argument n der Pause <c>50h:19Eh</c> (0 = keine Pause).</param>
/// <param name="Ticks">BIOS-Ticks (18,2 Hz) der Pause: n / 3 – das Modell der Bilder je Minute (keine Wanduhr).</param>
public readonly record struct LiveMinute(bool Wink, int PauseUnits, int Ticks);
