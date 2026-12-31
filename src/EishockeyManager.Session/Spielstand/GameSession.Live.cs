namespace EishockeyManager.Core;

public sealed partial class GameSession
{
    /// <summary>
    /// „Tag weiter“ mit Live-Anzeige: <see cref="ContinueLive"/> läuft auf einem eigenen Thread (<see cref="LiveRun"/>) und hält an
    /// jeder Managerpaarung mit Anzeigereihe an, sonst nur nach <paramref name="stopsAt"/>; der Aufrufer treibt die Minuten. Kehrt zurück, sobald der Spielkern zum ersten Mal
    /// anhält oder fertig ist. <paramref name="onHalt"/> läuft auf dem Thread des Spielkerns an jedem Halt, bevor der Aufrufer
    /// weitermacht (Buchführung der Anzeige).
    /// </summary>
    /// <param name="stopsAt">Hält der Tag auch an diesem Termin ohne Anzeigereihe (für Seiten nach dem Drittel)?</param>
    public LiveRun StartLive(Action<LiveMatchDay>? onHalt = null, Func<LiveMatchDay, bool>? stopsAt = null)
    {
        EnsureDayAccepted();
        var run = new LiveRun(this, onHalt, stopsAt);
        CurrentLive = run;
        run.Start();
        return run;
    }

    /// <summary>
    /// Der zuletzt gestartete Live-Tag (<see cref="StartLive"/>) oder null. Wartet er an einem Halt (<see cref="LiveRun.Completed"/>
    /// = false), läuft seine Transaktion; eine Ausnahme der Oberfläche in dieser Zeit bricht ihn über <see cref="LiveRun.Abort"/> ab.
    /// </summary>
    public LiveRun? CurrentLive { get; private set; }
}

/// <summary>
/// [REMAKE] Laufender Tageswechsel mit Live-Anzeige als Transaktion der <see cref="GameSession"/> (<c>docs/analyse/p8-session.md</c> F5 A):
/// <see cref="GameState.Continue"/> läuft über <see cref="GameSession.ContinueLive"/> (Rückfallpunkt vor dem Tag) auf einem eigenen
/// Thread mit diesem Objekt als <see cref="ILiveMatchDriver"/>. Kommt eine Managerpaarung mit Anzeigereihe, hält der Spielkern an
/// und übergibt den Minutenschritt (<see cref="Day"/>); der Aufrufer rechnet jede Minute mit <see cref="Step"/>/<see cref="Skip"/>
/// und gibt mit <see cref="Release"/> zurück, bis der Tag fertig ist (<see cref="Steps"/>).
/// <para>
/// Es rechnet immer nur ein Thread: der Aufrufer wartet, während der Spielkern rechnet, und umgekehrt. Eingriffe während eines Halts
/// (<see cref="BeginIntervention"/>, <see cref="EndIntervention"/>) und andere Aktionen der Session gehören zur Transaktion des Tages.
/// Mit <see cref="Step"/>(haltAtInjuries) hält der Spielkern auch innerhalb einer Minute, wenn sich ein Managerspieler bei
/// Live-Anzeige verletzt (<see cref="Injury"/>); <see cref="Resume"/> rechnet die Minute weiter.
/// <see cref="Abort"/> bricht den Tag ab; die Session springt dann auf den Stand vor dem Tag zurück, ebenso bei einer Ausnahme im
/// Spielkern (die <see cref="Step"/>, <see cref="Skip"/> bzw. <see cref="Release"/> weiterwerfen).
/// </para>
/// </summary>
public sealed class LiveRun : ILiveMatchDriver
{
    private enum Command { None, Step, Skip, Resume, Release, Abort }

    private readonly SemaphoreSlim _toWorker = new(0, 1);
    private readonly SemaphoreSlim _toUi = new(0, 1);
    private readonly GameSession _session;
    private readonly Action<LiveMatchDay>? _onHalt;
    private readonly Func<LiveMatchDay, bool>? _stopsAt;
    private Command _command;
    private bool _stepResult;
    private bool _haltAtInjuries;
    private Exception? _error;
    private (LiveTeam Team, Club Club, int Manager)? _intervention;

    internal LiveRun(GameSession session, Action<LiveMatchDay>? onHalt, Func<LiveMatchDay, bool>? stopsAt)
    {
        _session = session;
        _onHalt = onHalt;
        _stopsAt = stopsAt;
    }

    /// <summary>Die Session, deren Transaktion dieser Tag ist.</summary>
    internal GameSession Session => _session;

    /// <summary>Wartender Minutenschritt (Ligaspieltag: alle Paarungen; Pokaltermin: eine Managerpaarung) oder null.</summary>
    public LiveMatchDay? Day { get; private set; }

    /// <summary>Ergebnis von <see cref="GameState.Continue"/>, sobald der Tag fertig ist (nach Abbruch oder Fehler leer); sonst null.</summary>
    public IReadOnlyList<SeasonStep>? Steps { get; private set; }

    /// <summary>
    /// Schritte von <see cref="GameState.Continue"/> vor dem wartenden Halt (<see cref="MatchModule.StepsSoFar"/>, Kopie beim Halt);
    /// ohne Halt leer.
    /// </summary>
    public IReadOnlyList<SeasonStep> StepsBeforeDay { get; private set; } = [];

    /// <summary>Ist der Tag fertig (auch nach Abbruch oder Fehler)?</summary>
    public bool Completed => Steps is not null;

    /// <summary>Wurde der Tag abgebrochen (<see cref="Abort"/>) und der Stand von vorher wiederhergestellt?</summary>
    public bool Aborted { get; private set; }

    /// <summary>Läuft ein Eingriff (<see cref="BeginIntervention"/> ohne <see cref="EndIntervention"/>)?</summary>
    public bool Intervening => _intervention is not null;

    /// <summary>Mannschaft und Verein des laufenden Eingriffs, sonst null (<see cref="MatchActions.LeaveScreen"/>).</summary>
    public (LiveTeam Team, Club Club)? Intervention => _intervention is { } open ? (open.Team, open.Club) : null;

    /// <summary>
    /// Verletzung, an der die laufende Minute hält (<see cref="Step"/> mit haltAtInjuries), sonst null. [ORIGINAL] Datei 0x5416D–0x54192:
    /// An dieser Stelle öffnet sich die Aufstellung (<see cref="BeginIntervention"/>, <see cref="EndIntervention"/>); danach geht die
    /// Minute mit <see cref="Resume"/> weiter.
    /// </summary>
    public LiveInjury? Injury { get; private set; }

    internal void Start()
    {
        var thread = new Thread(Work) { IsBackground = true, Name = "Tag weiter (Live)" };
        thread.Start();
        WaitForWorker();
    }

    /// <summary>
    /// Rechnet die nächste Minute (<see cref="LiveMatchDay.Step"/>) im Spielkern; false, wenn das Spiel aus ist. Mit
    /// <paramref name="haltAtInjuries"/> kehrt der Aufruf auch mitten in der Minute zurück, dann ist <see cref="Injury"/> gesetzt.
    /// </summary>
    public bool Step(bool haltAtInjuries = false)
    {
        EnsureNoInjury();
        _haltAtInjuries = haltAtInjuries;
        return Send(Command.Step);
    }

    /// <summary>
    /// Rechnet die an <see cref="Injury"/> unterbrochene Minute weiter bis zur nächsten Verletzung (nur mit
    /// <paramref name="haltAtInjuries"/>) oder bis zu ihrem Ende; Ergebnis wie <see cref="Step"/>, nach einem Abbruch false.
    /// </summary>
    public bool Resume(bool haltAtInjuries = false)
    {
        if (Day is null)
            return false;
        if (Injury is null)
            throw new InvalidOperationException("Keine unterbrochene Minute.");
        if (_intervention is not null)
            throw new InvalidOperationException("Es läuft noch ein Eingriff.");
        _haltAtInjuries = haltAtInjuries;
        return Send(Command.Resume);
    }

    private void EnsureNoInjury()
    {
        if (Injury is not null)
            throw new InvalidOperationException("Die laufende Minute ist an einer Verletzung unterbrochen.");
    }

    /// <summary>Lässt die nächste Minute ohne Rechnung vergehen (<see cref="LiveMatchDay.Skip"/>); false, wenn das Spiel aus ist.</summary>
    public bool Skip()
    {
        EnsureNoInjury();
        return Send(Command.Skip);
    }

    /// <summary>
    /// Gibt die Paarung an den Spielkern zurück (Abschluss, restliche Minuten) und wartet auf den nächsten Halt. Eine an
    /// <see cref="Injury"/> unterbrochene Minute rechnet er vorher ohne weiteren Halt zu Ende.
    /// </summary>
    public void Release()
    {
        if (Injury is not null)
            Resume();
        Send(Command.Release);
    }

    /// <summary>
    /// Bricht den Tag an einem Halt ab: Der Spielkern wirft <see cref="OperationCanceledException"/>, die Session springt auf den Stand
    /// vor dem Tag zurück (<see cref="GameSession.Game"/> ist danach ein neues Objekt). Ohne Halt ohne Wirkung.
    /// </summary>
    public void Abort()
    {
        if (Day is null)
            return;
        _intervention = null;
        Send(Command.Abort);
    }

    private bool Send(Command command)
    {
        if (Day is null)
            return false;
        _command = command;
        _toWorker.Release();
        WaitForWorker();
        return _stepResult;
    }

    /// <summary>
    /// Eingriff über Kopf oder Logo einer Reihe während eines Halts. [ORIGINAL] Datei 0x5434C: DGROUP 0xA70E = Manager des
    /// angeklickten Vereins (alter Wert gesichert), dann Aufstellung bzw. Taktik mit Kennwert „im Spiel“ (0x48E28); im Remake setzt
    /// das <see cref="GameState.CurrentManager"/>. Das Land des Bundestrainers (Vereinsfeld 0x16 = 6, Datei 0x38E5F–0x38EC8,
    /// 0x38FC0–0x38FED) öffnet mit Manager 5 Aufstellung bzw. Taktik des Nationalteams (A455); aktiver Manager ist im Remake der
    /// Manager, der Bundestrainer ist. Liefert, ob ein Eingriff begonnen hat (null: kein Manager führt den Verein), und ob er das
    /// Nationalteam betrifft.
    /// </summary>
    public bool? BeginIntervention(LiveTeam team, Club club)
    {
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(club);
        if (Day is null)
            throw new InvalidOperationException("Eingriffe nur an einem Halt des Live-Tags.");
        if (_intervention is not null)
            throw new InvalidOperationException("Es läuft schon ein Eingriff.");
        return _session.Do<bool?>(game =>
        {
            if (game.National.NationalCoach is { } coach && coach.Nation == club.Index && coach.Manager < game.Managers.Count)
            {
                _intervention = (team, club, game.CurrentManager);
                game.CurrentManager = coach.Manager;
                return true;
            }
            var managers = game.Managers.ToList();
            var manager = managers.FindIndex(m => game.Seasons.ActiveManagers.Contains(m) && m.ClubIndex == club.Index);
            if (manager < 0)
                return null;
            _intervention = (team, club, game.CurrentManager);
            game.CurrentManager = manager;
            return false;
        });
    }

    /// <summary>
    /// Ende des Eingriffs. [ORIGINAL] Datei 0x5438D–0x54419 nach Aufstellung/Taktik: Feldspieler des Managervereins neu zählen
    /// (0x38A36), Live-Bildschirm neu aufbauen 0x5353C(Pokal, 1), DGROUP 0xA70E zurück. Die Aufstellung übernimmt
    /// <see cref="MatchIntervention.TakeOverLineup"/> in den Spielkader (das
    /// Original schreibt dieselben Kaderplätze). Liefert false, wenn kein Eingriff lief.
    /// </summary>
    public bool EndIntervention()
    {
        if (_intervention is not { } open)
            return false;
        _intervention = null;
        _session.Do(game =>
        {
            MatchIntervention.TakeOverLineup(game, open.Team, open.Club);
            game.CurrentManager = open.Manager;
        });
        return true;
    }

    bool ILiveMatchDriver.StopsWithoutRow(LiveMatchDay day) => _stopsAt?.Invoke(day) == true;

    void ILiveMatchDriver.Run(LiveMatchDay day)
    {
        StepsBeforeDay = [.. MatchModule.StepsSoFar]; // Thread des Spielkerns
        Day = day;
        _onHalt?.Invoke(day);
        _toUi.Release();
        while (true)
        {
            _toWorker.Wait();
            switch (_command)
            {
                case Command.Release:
                    Day = null;
                    return; // der Spielkern rechnet weiter; der nächste Halt oder das Ende gibt _toUi frei
                case Command.Abort:
                    Day = null;
                    throw new OperationCanceledException("Tag weiter (Live) abgebrochen.");
                default:
                    _stepResult = _command == Command.Skip ? day.Skip() : day.Step(HaltAtInjury);
                    _toUi.Release();
                    break;
            }
        }
    }

    /// <summary>Halt mitten in der Minute (Thread des Spielkerns): wartet auf <see cref="Resume"/> oder <see cref="Abort"/>.</summary>
    private void HaltAtInjury(LiveInjury injury)
    {
        if (!_haltAtInjuries)
            return;
        Injury = injury;
        _stepResult = true;
        _toUi.Release();
        _toWorker.Wait();
        Injury = null;
        if (_command == Command.Abort)
            throw new OperationCanceledException("Tag weiter (Live) abgebrochen.");
    }

    private void Work()
    {
        try
        {
            Steps = _session.ContinueLive(this);
        }
        catch (OperationCanceledException) when (_command == Command.Abort)
        {
            Aborted = true;
            Steps = [];
        }
        catch (Exception e)
        {
            _error = e;
            Steps = [];
        }
        finally
        {
            Day = null;
            _toUi.Release();
        }
    }

    private void WaitForWorker()
    {
        _toUi.Wait();
        if (_error is { } e)
        {
            _error = null;
            throw new InvalidOperationException("Fehler im Spieltag (Live).", e);
        }
    }
}
