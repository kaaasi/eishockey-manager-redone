namespace EishockeyManager.Core;

/// <summary>
/// Züge lrandom(0, 1) einer Reporter-Meldung 0x52520, die der Spielkern schon gezogen hat ([ORIGINAL] Datei 0x52579, 0x5280B und je gesprochener
/// Zeile 0x52430); der Bildschirm zeigt sie nur noch.
/// </summary>
/// <param name="Count">Zahl der Züge.</param>
/// <param name="Mask">Bit i gesetzt: Zug i war 0, der Reporter zwinkert.</param>
public readonly record struct ReporterWinks(int Count, int Mask);
