namespace EishockeyManager.Core;

/// <summary>Spielstand: Sichern und Wiederherstellen der Zufallsquellen.</summary>
public sealed partial class GameState
{
    /// <summary>
    /// [ORIGINAL] Die beiden Zufallsströme des Originals (<c>rand</c>/<c>random</c> und <c>lrandom</c>), im Spielstand gesichert.
    /// Ein neuer Spielstand beginnt mit den Anfangswerten des Programmbilds (rand 1, lrandom 0).
    /// </summary>
    internal OriginalRandom OriginalRandom { get; init; } = new();

    /// <summary>Kopie des Zustands von <see cref="TransferModule.ComputerSquadRandom"/> und <see cref="OriginalRandom"/>. Erzeugt keine noch nicht erzeugte Quelle (zustandsrein).</summary>
    public RngSnapshot CaptureRng() =>
        new(Transfers._contractRandom?.Capture(), OriginalRandom.Capture());

    /// <summary>
    /// Setzt alle Zufallsquellen auf den gesicherten Zustand. <see cref="OriginalRandom"/> wird an Ort und Stelle
    /// zurückgesetzt (gleiche Instanz); eine im Abbild fehlende Quelle gilt danach wieder als „noch nicht erzeugt“.
    /// </summary>
    internal void RestoreRng(RngSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Transfers._contractRandom = snapshot.ComputerSquads is { } contract ? OriginalRandom.FromState(contract) : null;
        OriginalRandom.Restore(snapshot.Original);
    }
}
