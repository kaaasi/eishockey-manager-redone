namespace EishockeyManager.Core;

public sealed partial class GameSession
{
    /// <summary>Lesesicht auf den laufenden Spielstand (folgt Ersetzen und Rücksprung).</summary>
    public GameView View => new(this, null);

    /// <summary>Aktionen auf den laufenden Spielstand über diese Session.</summary>
    public GameActions Actions => new(this);
}

/// <summary>
/// [REMAKE] Lesesicht der Oberfläche auf den laufenden Spielstand (<c>docs/analyse/p8-session.md</c> F3 B): Zeichnen bekommt nur sie,
/// keine Aktionen. Sie folgt der Session, zeigt also nach einem Ersetzen oder Rücksprung den neuen <see cref="GameState"/>. Lesen
/// bleibt öffentlich (F2 D); dass Zeichnen nichts schreibt, prüft der Architekturtest.
/// </summary>
public readonly struct GameView
{
    private readonly GameSession? _session;
    private readonly GameState? _game;

    internal GameView(GameSession? session, GameState? game)
    {
        _session = session;
        _game = game;
    }

    /// <summary>Gibt es einen laufenden Spielstand (Session mit nicht beendetem Spiel oder fester Stand)?</summary>
    public bool HasGame => _session is { } session ? !session.Ended : _game is not null;

    /// <summary>Der laufende Spielstand; wirft ohne Spiel.</summary>
    public GameState Game => _session?.Game ?? _game ?? throw new InvalidOperationException("Kein Spiel geladen.");

    /// <summary>Der laufende Spielstand oder <c>null</c> ohne Spiel.</summary>
    public GameState? GameOrNull => HasGame ? Game : null;

    /// <summary>Zähler der Session für Wechsel des Objekts <see cref="Game"/> (<see cref="GameSession.Version"/>); ohne Session 0.</summary>
    public int Version => _session?.Version ?? 0;
}

/// <summary>
/// [REMAKE] Aktionen der Oberfläche auf den laufenden Spielstand (<c>docs/analyse/p8-session.md</c> F3 B): <c>Update</c> bekommt sie
/// als Parameter, <c>Draw</c> nicht. Jede Aktion läuft über die Session mit Rückfallpunkt (<see cref="GameSession.Do"/>), ebenso
/// „Tag weiter“ (<see cref="Continue"/>, <see cref="StartLive"/>). Die Aktionen stehen je Modul in einem Katalog
/// (<see cref="Transfers"/> …): eine Methode ist genau eine Aktion.
/// </summary>
public readonly struct GameActions
{
    private readonly GameSession? _session;

    internal GameActions(GameSession? session) => _session = session;

    /// <summary>Die Session; wirft ohne Session.</summary>
    public GameSession Session => _session ?? throw new InvalidOperationException("Kein Spiel geladen.");

    /// <summary>Lesesicht derselben Session.</summary>
    public GameView View => new(_session, null);

    /// <summary>Gibt es einen laufenden Spielstand?</summary>
    public bool HasGame => _session is { Ended: false };

    /// <summary>Aktionen am Transfermarkt.</summary>
    public TransferActions Transfers => new(Session);

    /// <summary>Aktionen an Aufstellung, Taktik, Training und Verträgen.</summary>
    public SquadActions Squads => new(Session);

    /// <summary>Aktionen an Geld, Posteingang, Jugend, Stadion und Werbung.</summary>
    public FinanceActions Finances => new(Session);

    /// <summary>Aktionen am Nationalteam des Bundestrainers.</summary>
    public NationalActions National => new(Session);

    /// <summary>Aktionen an Spieloptionen und Markierung zum Zusehen.</summary>
    public OptionActions Options => new(Session);

    /// <summary>Aktionen an Saisonende, Saisonwechsel und Managern.</summary>
    public SeasonActions Seasons => new(Session);

    /// <summary>Aktionen an den Wettbewerben.</summary>
    public CupActions Cups => new(Session);

    /// <summary>Aktionen am Live-Halt eines Spieltags.</summary>
    public MatchActions Matches => new(Session);

    /// <summary>Aktion mit Rückfallpunkt (<see cref="GameSession.Do(Action{GameState})"/>).</summary>
    internal void Do(Action<GameState> action) => Session.Do(action);

    /// <summary>Aktion mit Rückfallpunkt und Ergebnis (<see cref="GameSession.Do{T}(Func{GameState, T})"/>).</summary>
    internal T Do<T>(Func<GameState, T> action) => Session.Do(action);

    /// <summary>Darf „Tag weiter“ beginnen (<see cref="GameSession.RequestDay"/>)?</summary>
    public DayRequest RequestDay() => Session.RequestDay();

    /// <summary>„Tag weiter“ ohne Live-Anzeige (<see cref="GameSession.Continue"/>).</summary>
    public IReadOnlyList<SeasonStep> Continue() => Session.Continue();

    /// <summary>„Tag weiter“ mit Live-Anzeige (<see cref="GameSession.StartLive"/>).</summary>
    public LiveRun StartLive(Action<LiveMatchDay>? onHalt = null, Func<LiveMatchDay, bool>? stopsAt = null) =>
        Session.StartLive(onHalt, stopsAt);
}
