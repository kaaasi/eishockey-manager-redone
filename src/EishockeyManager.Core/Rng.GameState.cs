namespace EishockeyManager.Core;

/// <summary>
/// Zustand aller Zufallsquellen eines Spielstands. Die verzögert erzeugte Quelle der Computerkader ist <c>null</c>, solange
/// sie noch nicht erzeugt wurde – sie wird dann beim ersten Zugriff wie bisher aus dem Saison-Seed gebildet.
/// <paramref name="Original"/> ist der Zustand der beiden Original-Ströme (<see cref="GameState.OriginalRandom"/>).
/// </summary>
public sealed record RngSnapshot(RngState Random, RngState? ComputerSquads, OriginalRandomState Original);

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

    /// <summary>Kopie des Zustands von <see cref="Random"/>, <see cref="ComputerSquadRandom"/> und <see cref="OriginalRandom"/>. Erzeugt keine noch nicht erzeugte Quelle (zustandsrein).</summary>
    public RngSnapshot CaptureRng() =>
        new(Random.Capture(), _contractRandom?.Capture(), OriginalRandom.Capture());

    /// <summary>
    /// Setzt alle Zufallsquellen auf den gesicherten Zustand. <see cref="Random"/> wird an Ort und Stelle
    /// zurückgesetzt (gleiche Instanz); eine im Abbild fehlende Quelle gilt danach wieder als „noch nicht erzeugt“.
    /// </summary>
    public void RestoreRng(RngSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Random.Restore(snapshot.Random);
        _contractRandom = snapshot.ComputerSquads is { } contract ? GameRandom.FromState(contract) : null;
        OriginalRandom.Restore(snapshot.Original);
    }

    /// <summary>
    /// Zufall der Spielrechnung (<c>MatchEngine*</c>, Live-Spiel): steht <paramref name="random"/> für den gemeinsamen Strom
    /// <see cref="Random"/>, ziehen die Spiele aus den Original-Strömen (<see cref="OriginalRandom"/>, rand für
    /// <c>random(lo, hi)</c>, lrandom über <see cref="OriginalMatch.LRnd"/>); ein eigener Generator (Tests, Szenarien) bleibt.
    /// </summary>
    internal Random MatchRandom(Random random) => ReferenceEquals(random, Random) ? OriginalRandom.AsRandom() : random;
}
