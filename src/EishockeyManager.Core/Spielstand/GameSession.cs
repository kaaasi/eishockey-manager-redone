namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Session über dem laufenden Spielstand: Tageswechsel und Aktionen der Oberfläche laufen über sie und werden nur bei Erfolg
/// übernommen (alles oder nichts). Das Original kennt keine Session; es rechnet direkt im Speicher und hat keinen Rückweg.
/// <para>
/// Rückfallpunkt per Spielstandformat (<c>docs/analyse/p8-session.md</c> F1 B): Vor <see cref="Continue"/>, <see cref="ContinueLive"/>
/// und jeder Aktion (<see cref="Do"/>) sichert die Session den Stand mit <see cref="SaveGame.Save(GameState)"/> in den Speicher und
/// arbeitet dann auf dem <b>Original</b>. Im Erfolgsfall bleibt das Objekt dasselbe – gehaltene Verweise der Oberfläche
/// (<c>Club</c>, <c>Player</c>, Trainingsplan), die Nebenkanäle je <see cref="GameState"/> (<c>ConditionalWeakTable</c>) und der
/// Live-Treiber gelten weiter. Nur bei einer Ausnahme oder einem Abbruch (Ausnahme aus Aktion oder Live-Treiber, auch
/// <see cref="OperationCanceledException"/>) lädt sie den Rückfallpunkt (<see cref="SaveGame.Load(byte[])"/>), ersetzt
/// <see cref="Game"/> durch das geladene Objekt und wirft die Ausnahme weiter. Danach ist <see cref="Game"/> ein neues Objekt mit
/// dem Stand von vorher (<see cref="Version"/> steigt); die Nebenkanäle sind leer wie nach dem Laden eines Spielstands.
/// </para>
/// <para>
/// Der Rückfallpunkt liest nur: Züge, Abdrücke und Bildschirme sind dieselben wie beim direkten Aufruf. Aktionen innerhalb einer
/// laufenden Aktion (auch von einem anderen Thread, während der Tageswechsel an einem Live-Halt wartet) bekommen keinen eigenen
/// Rückfallpunkt; sie gehören zur Transaktion der äußeren Aktion (F5 A: Live-Eingriffe gehören zum Tageswechsel).
/// </para>
/// </summary>
public sealed partial class GameSession
{
    private GameState _game;
    private int _depth;
    private bool _ended;

    /// <summary>Session über einem neuen, geladenen oder importierten Spielstand.</summary>
    public GameSession(GameState game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    /// <summary>Der laufende Spielstand. Wirft nach <see cref="End"/>.</summary>
    public GameState Game => _ended ? throw new InvalidOperationException("Das Spiel ist beendet.") : _game;

    /// <summary>
    /// Zählt jeden Wechsel des Objekts <see cref="Game"/> (Ersetzen, Rücksprung). Bildschirme, die Verweise in den Spielstand
    /// halten, erkennen daran, dass sie neu auflösen müssen.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Anzahl der Ersetzungen (<see cref="Replace"/>: neues Spiel, Laden, Import) seit Beginn der Session.</summary>
    public int Replacements { get; private set; }

    /// <summary>Anzahl der erfolgreich abgeschlossenen äußeren Transaktionen (Tageswechsel und Aktionen mit eigenem Rückfallpunkt).</summary>
    public int Commits { get; private set; }

    /// <summary>Anzahl der Rücksprünge seit Beginn der Session.</summary>
    public int Rollbacks { get; private set; }

    /// <summary>Ausnahme, die den letzten Rücksprung ausgelöst hat; <c>null</c> ohne Rücksprung.</summary>
    public Exception? LastRollbackCause { get; private set; }

    /// <summary>Läuft gerade eine Aktion oder ein Tageswechsel der Session?</summary>
    public bool InTransaction => Volatile.Read(ref _depth) > 0;

    /// <summary>Ist das Spiel beendet (<see cref="End"/>)?</summary>
    public bool Ended => _ended;

    /// <summary>„Tag weiter“ ohne Live-Anzeige: <see cref="GameState.Continue"/> mit Rückfallpunkt.</summary>
    public IReadOnlyList<SeasonStep> Continue()
    {
        EnsureDayAccepted();
        return Do(static game => game.Continue());
    }

    /// <summary>
    /// „Tag weiter“ mit Live-Treiber (<see cref="MatchEngine.UseLiveDriver"/>) auf dem aufrufenden Thread, mit Rückfallpunkt. Wirft
    /// der Treiber (Abbruch mitten im Tageswechsel), springt die Session auf den Stand vor dem Tageswechsel zurück.
    /// </summary>
    internal IReadOnlyList<SeasonStep> ContinueLive(ILiveMatchDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        EnsureDayAccepted();
        return Do(game =>
        {
            using (MatchEngine.UseLiveDriver(driver))
                return game.Continue();
        });
    }

    /// <summary>
    /// Ereignis „Hauptmenü wird aufgebaut“ für den Manager am Zug (<see cref="GameState.OnMainMenu"/>). Das Original führt es beim
    /// Aufbau des Menüs aus, nicht auf eine Eingabe; es ist deshalb keine Aktion und hat keinen Rückfallpunkt.
    /// </summary>
    public bool OnMainMenu(bool isReturn) => Game.OnMainMenu(Game.ActiveManager, isReturn);

    /// <summary>Aktion auf dem Spielstand mit Rückfallpunkt (alles oder nichts).</summary>
    internal void Do(Action<GameState> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Do(game =>
        {
            action(game);
            return true;
        });
    }

    /// <summary>Aktion auf dem Spielstand mit Rückfallpunkt (alles oder nichts); liefert das Ergebnis der Aktion.</summary>
    internal T Do<T>(Func<GameState, T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var game = Game;
        if (Interlocked.Increment(ref _depth) > 1)
        {
            // Aktion innerhalb der laufenden Transaktion: deren Rückfallpunkt gilt.
            try
            {
                return action(game);
            }
            finally
            {
                Interlocked.Decrement(ref _depth);
            }
        }

        try
        {
            byte[] rollbackPoint = TakeRollbackPoint(game);
            T result;
            try
            {
                result = action(game);
            }
            catch (Exception cause)
            {
                Restore(rollbackPoint, cause);
                throw;
            }
            Commits++;
            return result;
        }
        finally
        {
            Interlocked.Decrement(ref _depth);
        }
    }

    /// <summary>
    /// Ersetzt den Spielstand (neues Spiel, Laden, Import). Nicht während einer Aktion; danach gilt <see cref="Version"/> + 1.
    /// </summary>
    public void Replace(GameState game)
    {
        ArgumentNullException.ThrowIfNull(game);
        EnsureIdle();
        _game = game;
        _ended = false;
        Version++;
        Replacements++;
    }

    /// <summary>Spielende: danach wirft <see cref="Game"/>, bis ein neuer Stand eingesetzt wird (<see cref="Replace"/>).</summary>
    public void End()
    {
        EnsureIdle();
        _ended = true;
        Version++;
    }

    private void EnsureIdle()
    {
        if (InTransaction)
            throw new InvalidOperationException("Der Spielstand kann während einer Aktion nicht ersetzt werden.");
    }

    private static byte[] TakeRollbackPoint(GameState game) => SaveGame.Save(game);

    private void Restore(byte[] rollbackPoint, Exception cause)
    {
        var result = SaveGame.Load(rollbackPoint);
        if (result.Game is not { } restored)
            throw new InvalidOperationException("Der Rückfallpunkt ließ sich nicht laden: " + result.Error, cause);
        _game = restored;
        Version++;
        Rollbacks++;
        LastRollbackCause = cause;
    }

    /// <summary>
    /// Ereignis „Klick auf ‚Tag weiter‘ im Hauptmenü“: Prüft wie das Original vor dem Verlassen des Menüs, ob der Tag beginnen darf
    /// (<see cref="NationalModule.WorldCupSquadTooSmall"/>). Ändert nichts am Spielstand und zieht keinen Zufall; die Oberfläche zeigt bei
    /// einer Abweisung die Kurzmeldung. <see cref="Continue"/>, <see cref="ContinueLive"/> und <see cref="StartLive"/> beginnen einen
    /// abgewiesenen Tag nicht.
    /// </summary>
    public DayRequest RequestDay() => Game.National.WorldCupSquadTooSmall ? DayRequest.WorldCupSquadTooSmall : DayRequest.Accepted;

    private void EnsureDayAccepted()
    {
        if (RequestDay() is not DayRequest.Accepted and var request)
            throw new InvalidOperationException($"„Tag weiter“ abgewiesen ({request}).");
    }
}

/// <summary>Antwort der Session auf „Tag weiter“ (<see cref="GameSession.RequestDay"/>).</summary>
public enum DayRequest
{
    /// <summary>Der Tag bzw. die Abgabe an den nächsten Manager darf beginnen.</summary>
    Accepted,

    /// <summary>Abgewiesen: Der Bundestrainer hat weniger als <see cref="NationalCoach.MinSquad"/> Spieler im WM-Kader.</summary>
    WorldCupSquadTooSmall,
}
