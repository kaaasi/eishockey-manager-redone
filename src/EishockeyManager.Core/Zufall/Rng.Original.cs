namespace EishockeyManager.Core;

/// <summary>
/// [ORIGINAL] <c>rand()</c>/<c>srand()</c> der Borland-C-Bibliothek in em.exe (Datei 0x24DF/0x24CE, Zustand DGROUP 0x5984,
/// Langwort) und die Hilfsfunktion des Spiels <c>random(lo, hi)</c> (Datei 0xC037), die als einzige <c>rand()</c> ruft
/// (analyse/zufall-zugkarte.md „Generatoren“, im 8086-Interpreter gegen die Bytes von em.exe geprüft).
/// </summary>
public sealed class BorlandRandom
{
    /// <summary>[ORIGINAL] Multiplikator der linearen Kongruenz (Datei 0x24DF).</summary>
    public const uint Multiplier = 0x015A_4E35;

    /// <summary>[ORIGINAL] Anfangswert im Programmbild: DGROUP 0x5984 = 1.</summary>
    public BorlandRandom() => State = 1;

    /// <summary>Neuer Generator mit gegebenem Zustand (Spielstand, Tests).</summary>
    public BorlandRandom(uint state) => State = state;

    /// <summary>Zustand DGROUP 0x5984 (32 Bit).</summary>
    public uint State { get; private set; }

    /// <summary>[ORIGINAL] <c>srand(s)</c> (Datei 0x24CE): Zustand = s, nur die unteren 16 Bit, oberes Wort 0.</summary>
    internal void Seed(int seed) => State = (ushort)seed;

    /// <summary>Setzt den Zustand (Spielstand, Abbild); zieht nicht.</summary>
    internal void Restore(uint state) => State = state;

    /// <summary>[ORIGINAL] <c>rand()</c>: Zustand = Zustand · 0x015A4E35 + 1 (mod 2³²), Ergebnis Bits 16–30 (0 … 32.767).</summary>
    internal int Rand()
    {
        var value = Step();
        Draws.Note(DrawSource.Rand, 0, 0x7FFF, value);
        return value;
    }

    /// <summary>
    /// [ORIGINAL] <c>random(lo, hi)</c> (Datei 0xC037), beide Grenzen einschließlich. Die Grenzen sind <c>int</c> (16 Bit,
    /// vorzeichenbehaftet): größere Werte laufen wie im Original über (0x8FFF ist −28.673). Bei <c>hi &lt; lo</c> werden sie
    /// vertauscht; Ergebnis <c>rand() % (hi − lo + 1) + lo</c> mit 16-Bit-<c>idiv</c> (Rest mit dem Vorzeichen von
    /// <c>rand()</c>, also ≥ 0; Divisor als Betrag).
    /// </summary>
    internal int Next(int low, int high)
    {
        var lo = (short)low;
        var hi = (short)high;
        if (hi < lo)
            (lo, hi) = (hi, lo);
        var raw = Step();
        var span = Math.Abs((int)(short)(hi + 1 - lo));
        var value = (int)(short)(raw % span + lo);
        Draws.Note(DrawSource.Rand, (short)low, (short)high, value);
        return value;
    }

    private int Step()
    {
        State = unchecked(State * Multiplier + 1);
        return (int)((State >> 16) & 0x7FFF);
    }
}

/// <summary>
/// [ORIGINAL] <c>lrandom(lo, hi)</c> des Spiels (Datei 0xBFD5, <c>0x99F:0x7E5</c>) mit eigenem Langwort-Zustand DGROUP 0xE017
/// (Anfangswert 0, nur diese Funktion schreibt ihn; analyse/zufall-zugkarte.md „Generatoren“). Schritt x = (16 · x + 0xA7) mod
/// 4.000.000; Ergebnis (x · (hi − lo + 1)) / 4.000.000 + lo. Das Produkt ist wie im Original 32 Bit vorzeichenbehaftet (LXMUL
/// 0x21CA, LDIV 0x227C, LMOD 0x228B): ab einer Spanne von 537 kann es überlaufen und das Ergebnis unter <c>lo</c> fallen.
/// </summary>
public sealed class LRandom
{
    /// <summary>[ORIGINAL] Modul 0x3D0900 = 4.000.000 (Datei 0xBFD8/0xBFDB).</summary>
    public const int Modulus = 4_000_000;

    /// <summary>[ORIGINAL] Anfangswert im Programmbild: DGROUP 0xE017 = 0.</summary>
    public LRandom() : this(0)
    {
    }

    /// <summary>Neuer Generator mit gegebenem Zustand (Spielstand, Tests).</summary>
    public LRandom(int state) => State = state;

    /// <summary>Zustand DGROUP 0xE017 (Langwort).</summary>
    public int State { get; private set; }

    /// <summary>Setzt den Zustand (Spielstand, Abbild); zieht nicht.</summary>
    internal void Restore(int state) => State = state;

    /// <summary>[ORIGINAL] Ein Zug, <paramref name="min"/> … <paramref name="max"/> (Langwörter) einschließlich.</summary>
    public int Next(int min, int max)
    {
        // Datei 0xBFE0–0xBFFF: (x << 4) + 0xA7, Rest der vorzeichenbehafteten Division (LMOD).
        State = unchecked((State << 4) + 0xA7) % Modulus;
        // Datei 0xC002–0xC036: LXMUL liefert die unteren 32 Bit, LDIV teilt vorzeichenbehaftet (Rundung gegen null).
        var value = unchecked(unchecked(State * (max - min + 1)) / Modulus + min);
        Draws.Note(DrawSource.LRandom, min, max, value);
        return value;
    }
}

/// <summary>Gesicherter Zustand beider Original-Ströme (für Abbilder ohne Zufallsverbrauch).</summary>
public readonly record struct OriginalRandomState(uint Rand, int LRandom);

/// <summary>
/// [ORIGINAL] Die beiden programmweiten Zufallsströme des Originals: <c>rand</c>/<c>random</c> (DGROUP 0x5984) und
/// <c>lrandom</c> (DGROUP 0xE017). Weitere Quellen hat em.exe nicht (analyse/zufall-zugkarte.md „N6-Quellen“). Der Spielstand des
/// Originals sichert keinen der beiden (formate/spielstand-original.md „Zufallszustand“); das Remake sichert beide.
/// </summary>
public sealed partial class OriginalRandom : RandomSource
{
    /// <summary>[ORIGINAL] Grenzen der Aufwärmzahl in 0x25AF9.</summary>
    public const int WarmUpMin = 100, WarmUpMax = 300;

    /// <summary>Strom von <c>rand</c>/<c>random(lo, hi)</c>.</summary>
    public BorlandRandom Rand { get; private init; } = new();

    /// <summary>Strom von <c>lrandom(lo, hi)</c>.</summary>
    public LRandom LRandom { get; private init; } = new();

    /// <summary>
    /// [ORIGINAL] Aufwärmen 0x25AF9: k = <c>random(100, 300)</c>, dann k verworfene Züge <c>lrandom(0, 1)</c> – die einzige
    /// Kopplung der beiden Ströme (Aufrufer: Startfunktion 0x439FA nach <c>srand</c> Nr. 2, Minutenschleife 0x37A92).
    /// Liefert k.
    /// </summary>
    internal int WarmUp()
    {
        using var scope = Draws.Scope("Aufwärmen");
        var count = Rand.Next(WarmUpMin, WarmUpMax);
        for (var i = 0; i < count; i++)
            LRandom.Next(0, 1);
        return count;
    }

    /// <summary>
    /// Neue, unabhängige Ströme im Zustand <paramref name="rand"/> (rand, DGROUP 0x5984) und <paramref name="lrandom"/>
    /// (DGROUP 0xE017) – für Tests, Nachrechnen einer Zugfolge und Quellen ohne Gegenstück im Original.
    /// </summary>
    public static OriginalRandom FromState(uint rand, int lrandom = 0)
    {
        var source = new OriginalRandom();
        source.Restore(new OriginalRandomState(rand, lrandom));
        return source;
    }

    /// <summary>
    /// Neue, unabhängige Ströme aus einer Saat (Tests, eigene Quellen ohne Gegenstück im Original). Beide Zustände werden aus
    /// <paramref name="seed"/> gestreut (SplitMix64), damit benachbarte Saaten nicht fast gleiche erste Züge liefern und auch der
    /// lrandom-Strom je Saat verschieden beginnt.
    /// </summary>
    public static OriginalRandom FromSeed(int seed)
    {
        var x = unchecked((ulong)(uint)seed + 0x9E37_79B9_7F4A_7C15UL);
        x = unchecked((x ^ (x >> 30)) * 0xBF58_476D_1CE4_E5B9UL);
        x = unchecked((x ^ (x >> 27)) * 0x94D0_49BB_1331_11EBUL);
        x ^= x >> 31;
        return FromState((uint)x, (int)((x >> 32) % LRandom.Modulus));
    }

    /// <summary>Neue, unabhängige Ströme im gesicherten Zustand <paramref name="state"/>.</summary>
    public static OriginalRandom FromState(OriginalRandomState state) => FromState(state.Rand, state.LRandom);

    /// <summary>[ORIGINAL] <c>rand()</c> (0 … 32.767) aus dem rand-Strom.</summary>
    internal override int Next() => Rand.Rand();

    /// <summary>
    /// <c>random(min, max − 1)</c> aus dem rand-Strom (<see cref="BorlandRandom.Next"/>). Ein leerer Bereich (<c>max ≤ min</c>)
    /// zieht wie <c>random(min, min)</c> einen Zug und liefert <c>min</c>.
    /// </summary>
    internal override int Next(int minValue, int maxValue)
    {
        // [ORIGINAL] random(lo, hi) rechnet mit 16-Bit-Argumenten; Grenzen außerhalb von short würde BorlandRandom.Next stumm abschneiden.
        // Aufrufer des Remakes bleiben im short-Bereich, sonst ziehen sie eine andere Zahl als das Original.
        if (minValue < short.MinValue || maxValue - 1 > short.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(maxValue), $"Grenzen {minValue} … {maxValue - 1} liegen außerhalb des 16-Bit-Bereichs von random(lo, hi).");
        return Rand.Next(minValue, Math.Max(minValue, maxValue - 1));
    }

    /// <summary><c>lrandom(min, max)</c> aus dem lrandom-Strom (<see cref="LRandom"/>).</summary>
    internal override int LNext(int min, int max) => LRandom.Next(min, max);

    /// <summary>Kopie des Zustands beider Ströme (zieht nicht).</summary>
    public OriginalRandomState Capture() => new(Rand.State, LRandom.State);

    /// <summary>Setzt beide Ströme auf den gesicherten Zustand.</summary>
    internal void Restore(OriginalRandomState state)
    {
        Rand.Restore(state.Rand);
        LRandom.Restore(state.LRandom);
    }
}

/// <summary>
/// Zustand aller Zufallsquellen eines Spielstands. Die verzögert erzeugte Quelle der Computerkader ist <c>null</c>, solange
/// sie noch nicht erzeugt wurde – sie wird dann beim ersten Zugriff wie bisher aus dem Saison-Seed gebildet.
/// <paramref name="Original"/> ist der Zustand der beiden Original-Ströme (<see cref="GameState.OriginalRandom"/>).
/// </summary>
public sealed record RngSnapshot(OriginalRandomState? ComputerSquads, OriginalRandomState Original);

/// <summary>Spielstand: Sichern und Wiederherstellen der Zufallsquellen.</summary>
public sealed partial class GameState
{
    /// <summary>
    /// [ORIGINAL] Die beiden Zufallsströme des Originals (<c>rand</c>/<c>random</c> und <c>lrandom</c>), im Spielstand gesichert.
    /// Ein neuer Spielstand beginnt mit den Anfangswerten des Programmbilds (rand 1, lrandom 0).
    /// </summary>
    internal OriginalRandom OriginalRandom { get; init; } = new();

    /// <summary>
    /// Ergebnis des Startpfads (<see cref="OriginalRandom.StartProgram"/>), nur während <see cref="InitializeManagerSystems"/> beim
    /// Spielstart und Import gesetzt (kein Spielzustand, nicht im Spielstand): die Länderreihenfolge der ersten WM
    /// (<see cref="CompetitionModule.InitializeCompetitions"/>).
    /// </summary>
    [ThreadStatic]
    internal static OriginalStartMix? s_startMix;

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
