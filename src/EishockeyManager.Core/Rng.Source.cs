namespace EishockeyManager.Core;

/// <summary>
/// Zugstelle der Spielregeln: <c>random(lo, hi)</c> (rand-Strom) und <c>lrandom(lo, hi)</c> des Originals. Im Spiel ist es immer
/// <see cref="OriginalRandom"/> (<see cref="GameState.OriginalRandom"/>, bzw. eigene Ströme für Würfe ohne Gegenstück im
/// Original); Tests leiten davon ab, um Züge vorzugeben. <see cref="Next(int, int)"/> hat wie die Aufrufer eine ausschließliche
/// obere Grenze: <c>Next(lo, hi)</c> ist <c>random(lo, hi − 1)</c>.
/// </summary>
public abstract class RandomSource
{
    /// <summary><c>random(min, max − 1)</c>.</summary>
    public abstract int Next(int minValue, int maxValue);

    /// <summary><c>random(0, max − 1)</c>.</summary>
    public virtual int Next(int maxValue) => Next(0, maxValue);

    /// <summary><c>rand()</c> (0 … 32.767).</summary>
    public virtual int Next() => Next(0, 32_768);

    /// <summary><c>lrandom(min, max)</c>, beide Grenzen einschließlich; ohne eigenen lrandom-Strom wie <c>random(min, max)</c>.</summary>
    public virtual int LNext(int min, int max) => Next(min, max + 1);
}
