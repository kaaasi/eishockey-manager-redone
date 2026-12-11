namespace EishockeyManager.Core;

/// <summary>Strom eines protokollierten Zugs.</summary>
public enum DrawSource
{
    /// <summary><c>rand()</c> bzw. <c>random(lo, hi)</c> (DGROUP 0x5984).</summary>
    Rand,

    /// <summary><c>lrandom(lo, hi)</c> (DGROUP 0xE017).</summary>
    LRandom,
}

/// <summary>
/// Ein Zug im Protokoll: Strom, Grenzen wie übergeben (bei <c>random</c> schon auf 16 Bit gekürzt, vor dem Vertauschen),
/// Ergebnis und Bereichspfad (<see cref="Draws.Scope"/>, Namen mit „/“ verbunden, leer außerhalb jedes Bereichs).
/// </summary>
public readonly record struct DrawRecord(DrawSource Source, int Low, int High, int Value, string Scope);

/// <summary>
/// Zugprotokoll für Tests und Fehlersuche. Es zeichnet nur auf, solange ein <see cref="DrawLog"/> aus <see cref="Record"/>
/// offen ist, und verbraucht nie einen Zug: Aufzeichnen und Bereiche ändern weder Zustand noch Folge der Generatoren.
/// Gilt für den laufenden Ablauf (<see cref="AsyncLocal{T}"/>), parallel laufende Tests sehen sich nicht.
/// </summary>
public static class Draws
{
    private static readonly AsyncLocal<DrawLog?> Active = new();

    /// <summary>Beginnt eine Aufzeichnung; sie endet mit <see cref="DrawLog.Dispose"/>. Verschachtelt: die innere gilt.</summary>
    public static DrawLog Record()
    {
        var log = new DrawLog(Active.Value);
        Active.Value = log;
        return log;
    }

    /// <summary>
    /// Benennt die Züge bis zum Ende des Bereichs (<c>using var _ = Draws.Scope("Spieltag");</c>). Ohne offene Aufzeichnung
    /// ohne Wirkung.
    /// </summary>
    public static DrawScope Scope(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var log = Active.Value;
        log?.Enter(name);
        return new DrawScope(log);
    }

    internal static void Note(DrawSource source, int low, int high, int value) =>
        Active.Value?.Add(source, low, high, value);

    internal static void End(DrawLog log)
    {
        if (ReferenceEquals(Active.Value, log))
            Active.Value = log.Outer;
    }
}

/// <summary>Offene Aufzeichnung des Zugprotokolls (<see cref="Draws.Record"/>).</summary>
public sealed class DrawLog : IDisposable
{
    private readonly List<DrawRecord> _entries = [];
    private readonly List<string> _scopes = [];
    private string _path = "";

    internal DrawLog(DrawLog? outer) => Outer = outer;

    internal DrawLog? Outer { get; }

    /// <summary>Alle Züge seit Beginn der Aufzeichnung in Reihenfolge.</summary>
    public IReadOnlyList<DrawRecord> Entries => _entries;

    /// <summary>Anzahl der Züge je Strom.</summary>
    public int Count(DrawSource source) => _entries.Count(e => e.Source == source);

    internal void Add(DrawSource source, int low, int high, int value) => _entries.Add(new(source, low, high, value, _path));

    internal void Enter(string name)
    {
        _scopes.Add(name);
        _path = string.Join('/', _scopes);
    }

    internal void Leave()
    {
        if (_scopes.Count == 0)
            return;
        _scopes.RemoveAt(_scopes.Count - 1);
        _path = string.Join('/', _scopes);
    }

    /// <summary>Beendet die Aufzeichnung; die Einträge bleiben lesbar.</summary>
    public void Dispose() => Draws.End(this);
}

/// <summary>Bereich des Zugprotokolls (<see cref="Draws.Scope"/>); Ende mit <see cref="Dispose"/>.</summary>
public readonly struct DrawScope : IDisposable
{
    private readonly DrawLog? _log;

    internal DrawScope(DrawLog? log) => _log = log;

    public void Dispose() => _log?.Leave();
}
