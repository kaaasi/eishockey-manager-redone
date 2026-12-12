namespace EishockeyManager.Core;

/// <summary>
/// Zustand aller Zufallsquellen eines Spielstands. Die verzögert erzeugte Quelle der Computerkader ist <c>null</c>, solange
/// sie noch nicht erzeugt wurde – sie wird dann beim ersten Zugriff wie bisher aus dem Saison-Seed gebildet.
/// <paramref name="Original"/> ist der Zustand der beiden Original-Ströme (<see cref="GameState.OriginalRandom"/>), aus denen auch
/// <see cref="GameState.Random"/> zieht.
/// </summary>
public sealed record RngSnapshot(RngState? ComputerSquads, OriginalRandomState Original);

/// <summary>Spielstand: Sichern und Wiederherstellen der Zufallsquellen.</summary>
public sealed partial class GameState
{
    /// <summary>
    /// [ORIGINAL] Die beiden Zufallsströme des Originals (<c>rand</c>/<c>random</c> und <c>lrandom</c>), im Spielstand gesichert.
    /// Ein neuer Spielstand beginnt mit den Anfangswerten des Programmbilds (rand 1, lrandom 0).
    /// </summary>
    public OriginalRandom OriginalRandom { get; init; } = new();

    /// <summary>
    /// Ergebnis des Startpfads (<see cref="OriginalRandom.StartProgram"/>), nur während <see cref="InitializeManagerSystems"/> beim
    /// Spielstart und Import gesetzt (kein Spielzustand, nicht im Spielstand): die Länderreihenfolge der ersten WM
    /// (<see cref="InitializeCompetitions"/>).
    /// </summary>
    [ThreadStatic]
    internal static OriginalStartMix? s_startMix;

    /// <summary>Kopie des Zustands von <see cref="ComputerSquadRandom"/> und <see cref="OriginalRandom"/>. Erzeugt keine noch nicht erzeugte Quelle (zustandsrein).</summary>
    public RngSnapshot CaptureRng() =>
        new(_contractRandom?.Capture(), OriginalRandom.Capture());

    /// <summary>
    /// Setzt alle Zufallsquellen auf den gesicherten Zustand. <see cref="OriginalRandom"/> wird an Ort und Stelle
    /// zurückgesetzt (gleiche Instanz); eine im Abbild fehlende Quelle gilt danach wieder als „noch nicht erzeugt“.
    /// </summary>
    public void RestoreRng(RngSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _contractRandom = snapshot.ComputerSquads is { } contract ? GameRandom.FromState(contract) : null;
        OriginalRandom.Restore(snapshot.Original);
    }
}
