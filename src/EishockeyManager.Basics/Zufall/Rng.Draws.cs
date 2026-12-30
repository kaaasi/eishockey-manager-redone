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

    /// <summary>
    /// Unterbricht die Aufzeichnung bis zum Ende des Bereichs: für Züge aus eigenen Quellen ohne Gegenstück im Original, die das
    /// Zugprotokoll (Abgleich mit dem Mitschnitt des Originals) nicht tragen soll. Zieht nichts.
    /// </summary>
    internal static DrawPause Pause()
    {
        var log = Active.Value;
        Active.Value = null;
        return new DrawPause(log);
    }

    internal static void Resume(DrawLog? log) => Active.Value = log;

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

/// <summary>Unterbrechung der Aufzeichnung (<see cref="Draws.Pause"/>); Ende mit <see cref="Dispose"/>.</summary>
internal readonly struct DrawPause : IDisposable
{
    private readonly DrawLog? _log;

    internal DrawPause(DrawLog? log) => _log = log;

    public void Dispose() => Draws.Resume(_log);
}

/// <summary>Bereich des Zugprotokolls (<see cref="Draws.Scope"/>); Ende mit <see cref="Dispose"/>.</summary>
public readonly struct DrawScope : IDisposable
{
    private readonly DrawLog? _log;

    internal DrawScope(DrawLog? log) => _log = log;

    public void Dispose() => _log?.Leave();
}

/// <summary>
/// Namen der Bereiche des Zugprotokolls an den Schritten der Tagesfunktion 0x54C9F (analyse/zufall-zugkarte.md, „Reihenfolge der
/// Züge eines Tages“) und am Saisonwechsel. Die Nummer im Kommentar ist der Schritt dort.
/// </summary>
public static class DrawScopes
{
    /// <summary>Schritt 2: Neuaufstellung an Tagen mit Ereignis vor den Zügen (Datei 0x54D68–0x54DBA).</summary>
    public const string Lineups = "Neuaufstellung";

    /// <summary>Schritt 3: Wurf und Listenwechsel je Manager vor seinem Menü (Datei 0x54E71).</summary>
    public const string ListChange = "Listenwechsel";

    /// <summary>Schritt 4: Aufbau des Hauptmenüs am Zuganfang (Datei 0x44E3F).</summary>
    public const string MainMenu = "Hauptmenü";

    /// <summary>Schritt 6: Jugend 0x39DEC (Datei 0x5501C).</summary>
    public const string Youth = "Jugend";

    /// <summary>Schritt 7: Spiele des Tages (Datei 0x55039–0x5506D).</summary>
    public const string MatchDay = "Spieltag";

    /// <summary>Schritt 10: Tagesabschluss 0x3ED01 und Werbebewertung 0x3F833 je Manager (Datei 0x5522B, 0x55230).</summary>
    public const string DayClose = "Tagesabschluss";

    /// <summary>Schritt 11: Wanderung 0x9D1B(1) (Datei 0x55292).</summary>
    public const string Drift = "Wanderung";

    /// <summary>Schritt 12: Takt 0x07169 und Stadion 0x3D316 je Manager (Datei 0x552A6, 0x552C3).</summary>
    public const string Tick = "Takt";

    /// <summary>Schritt 15: Saisonwechsel (Datei 0x55752–0x56660).</summary>
    public const string SeasonChange = "Saisonwechsel";

    /// <summary>Unterbereich des Saisonwechsels: Oberliga-Austausch mit dem Zufallsverein <c>random(36, 41)</c> (Datei 0x56137–0x5636D, 0x56275).</summary>
    public const string SeasonChangeExchange = "Oberliga-Austausch";

    /// <summary>Unterbereich des Saisonwechsels: Ländermischung, erster Teil von 0x35EDD (Datei 0x5644E, 0x35EE3–0x35FC9), vor der Ligamischung.</summary>
    public const string CountryMix = "Länder-Mischung";

    /// <summary>Unterbereich des Saisonwechsels: Ligamischung, zweiter Teil von 0x35EDD (Datei 0x36013 ff.), nach der Ländermischung.</summary>
    public const string LeagueMix = "Liga-Mischung";

    /// <summary>Unterbereich des Saisonwechsels: Sommerpause, je Kalendertag Tagesabschluss 0x3ED01 je Manager (Datei 0x564D2–0x56593, Aufruf 0x56512).</summary>
    public const string SummerBreak = "Sommerpause";

    /// <summary>Unterbereich des Saisonwechsels: Auslosung des Europapokals 0x3139F(0) (Datei 0x565FF), nach der Sommerpause.</summary>
    public const string EuropeanCupDraw = "Europapokal";

    /// <summary>Unterbereich des Saisonwechsels: Auslosung des DEB-Pokals 0x341AB(0, 0) (Datei 0x56609), nach dem Europapokal.</summary>
    public const string DebCupDraw = "DEB-Pokal";

    /// <summary>Unterbereich des Saisonwechsels: Bestenliste 0x5D90D(1) und Werbeangebote 0x3FB47 je Manager (Datei 0x56636–0x56661), nach den Pokalen.</summary>
    public const string HighscoreSponsors = "Bestenliste und Werbung";
}

/// <summary>
/// Zugstelle der Spielregeln: <c>random(lo, hi)</c> (rand-Strom) und <c>lrandom(lo, hi)</c> des Originals. Im Spiel ist es immer
/// <see cref="OriginalRandom"/> (<see cref="GameState.OriginalRandom"/>, bzw. eigene Ströme für Würfe ohne Gegenstück im
/// Original); Tests leiten davon ab, um Züge vorzugeben. <see cref="Next(int, int)"/> hat wie die Aufrufer eine ausschließliche
/// obere Grenze: <c>Next(lo, hi)</c> ist <c>random(lo, hi − 1)</c>.
/// </summary>
public abstract class RandomSource
{
    /// <summary><c>random(min, max − 1)</c>.</summary>
    internal abstract int Next(int minValue, int maxValue);

    /// <summary><c>random(0, max − 1)</c>.</summary>
    internal virtual int Next(int maxValue) => Next(0, maxValue);

    /// <summary><c>rand()</c> (0 … 32.767).</summary>
    internal virtual int Next() => Next(0, 32_768);

    /// <summary><c>lrandom(min, max)</c>, beide Grenzen einschließlich; ohne eigenen lrandom-Strom wie <c>random(min, max)</c>.</summary>
    internal virtual int LNext(int min, int max) => Next(min, max + 1);
}
