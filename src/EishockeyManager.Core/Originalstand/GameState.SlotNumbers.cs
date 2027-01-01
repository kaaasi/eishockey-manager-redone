namespace EishockeyManager.Core;

/// <summary>
/// Satznummern, die der Saisonwechsel des Originals stehen lässt. Das Remake führt Vereine; damit der Export dieselbe Nummer
/// schreibt, zeigt der Verweis danach auf den Verein, der jetzt auf dem alten Satz steht.
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Satztausch 0x36169 (Auf- und Abstieg Datei 0x5636D, Mischung 0x35EDD) schreibt nur den Verein im Pool (+0x1D) und im
/// Managersatz (+0x14), die Titelträger 0x387, 0x388 und 0xD0E6 und die Rekordgegner 0xBB0F um. Stehen bleiben:
/// <list type="bullet">
/// <item>0xA88D, der Heimverein der zuletzt gezeichneten Anzeigereihe (TAG06 → TAG07: 0x36, erst Deutschland, danach Schweden);</item>
/// <item>Kaderplatz +0x16, der Verein des letzten Angebots (FILE84 → TAG01: 18, erst EC HANNOVER, danach ein anderer Verein).</item>
/// <item>0x38B, der Unterlegene des letzten DEB-Pokal-Endspiels (FILE94 TAG59 → TAG60: 11).</item>
/// </list>
/// Sie wirken nicht im Spiel: Der Spieltagsablauf setzt 0xA88D neu, +0x16 liest nur ein offenes Angebot und 0x38B niemand.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Saisonwechsel, vor jeder Änderung: Reste der alten Saison festhalten; liefert die Vereine je Satz für <see cref="MoveSlotNumbers"/>.</summary>
    internal int[]? KeepFinishedSeason(SeasonRecord record)
    {
        Cups.KeepFinishedSeason(record);
        // Die Ligen stehen noch auf der alten Saison, der Oberliga-Austausch steht schon im Rückblick.
        return OriginalExport.ClubsBySlot(this, before: record);
    }

    /// <summary>Nach einer Änderung der Satzfolge: Reste umschreiben (<paramref name="before"/> = <see cref="OriginalExport.ClubsBySlot"/> davor).</summary>
    internal void MoveSlotNumbers(int[]? before)
    {
        if (before is null || OriginalExport.ClubsBySlot(this) is not { } after)
            return;
        National.MoveRecordFill(before);
        var successor = new int[before.Length];
        for (var slot = 0; slot < before.Length; slot++)
            successor[before[slot]] = after[slot];
        Cups.MoveShownRows(successor);
        Cups.MoveDebCupRunnerUp(successor);
        Squads.MoveOfferClubs(successor);
    }
}
