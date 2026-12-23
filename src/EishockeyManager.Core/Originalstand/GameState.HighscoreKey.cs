namespace EishockeyManager.Core;

/// <summary>Schlüssel der Bestenliste (DGROUP 0x256) aus dem importierten Stand.</summary>
/// <remarks>
/// [ORIGINAL] Die Spielvorbereitung setzt den Schlüssel einmal (Datei 0x28A2C ff.); danach liest ihn nur die Bestenliste, keine
/// Stelle rechnet ihn neu. Ändert sich eine seiner Eingaben später (FILE84A: FILE44 mit getauschtem Managerverein, Start-Liga 0x11A
/// geändert, Schlüssel 0x8D wie FILE44 statt 0xAD), bleibt der gesicherte Wert. Der Import hält ihn fest, der Export schreibt ihn
/// zurück; ein Spielstand des Remakes ohne Import rechnet ihn aus dem Setup (<see cref="HighscoreRules.Key"/>).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Schlüssel aus dem importierten Stand (null ohne Import).</summary>
    private int? _importedHighscoreKey;

    /// <summary>Import: Schlüssel DGROUP 0x256 festhalten.</summary>
    private void KeepHighscoreKey(int key) => _importedHighscoreKey = key;

    /// <summary>Export: gesicherter Schlüssel, ohne Import der aus dem Setup.</summary>
    private int ExportHighscoreKey => _importedHighscoreKey ?? HighscoreRules.Key(Setup) ?? 0;
}
