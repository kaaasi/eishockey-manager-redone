using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Live;

/// <summary>
/// „Tag weiter“ mit Live-Spiel für den Live-Bildschirm: dünne Hülle um den Tag der Session (<see cref="LiveRun"/>,
/// <see cref="GameSession.StartLive"/>). Der Spielkern rechnet <see cref="GameState.Continue"/> auf einem eigenen Thread mit Rückfallpunkt;
/// kommt eine Managerpaarung mit Anzeigereihe, hält er an und übergibt den Minutenschritt (<see cref="Day"/>); der Live-Bildschirm
/// rechnet jede Minute mit <see cref="Step"/> und gibt mit <see cref="Release"/> zurück, dann läuft der Tag weiter bis zur nächsten
/// Managerpaarung oder bis <see cref="GameState.Continue"/> fertig ist (<see cref="Steps"/>). Eingriffe laufen über <see cref="Run"/>.
/// <para>
/// Hier steht nur die Buchführung der Anzeige (Reihen, Tormeldungen ohne Reihe, Live-Tage); Spielzustand ändert sich nur im Tag der
/// Session (AGENTS.md §4) – in den Minuten, die der Bildschirm anstößt.
/// </para>
/// </summary>
public sealed class LiveSession
{
    private readonly GameView _view;
    private LiveRun _run = null!;

    private LiveSession(GameView view) => _view = view;

    /// <summary>Der Tag der Session (Minutenschritt, Eingriffe, Abbruch).</summary>
    public LiveRun Run => _run;

    /// <summary>Wartender Minutenschritt (Ligaspieltag: alle Paarungen; Pokaltermin: eine Managerpaarung) oder null.</summary>
    public LiveMatchDay? Day => _run.Day;

    /// <summary>Ergebnis von <see cref="GameState.Continue"/>, sobald der Aufruf fertig ist; sonst null.</summary>
    public IReadOnlyList<SeasonStep>? Steps => _run.Steps;

    /// <summary>
    /// Paarungen mit Anzeigereihe des laufenden Spieltags in ihrer Reihenfolge (Reihen p = 0 … 3 des Live-Bildschirms), auch die
    /// schon fertigen; beginnt mit jedem neuen Tag oder Wettbewerb neu (wie <see cref="LiveScoreboard"/>).
    /// </summary>
    public IReadOnlyList<LiveMatch> Shown => _shown;

    private readonly List<LiveMatch> _shown = [];
    private (int Day, MatchCompetition Competition)? _shownKey;

    /// <summary>
    /// Tormeldungen der Paarungen ohne Reihe (A832, <see cref="LiveScoreboard.Notices"/>), die seit dem vorigen Halt desselben
    /// Ablaufs gerechnet wurden – auch die der Paarungen, die mit dem wartenden Minutenschritt gerechnet werden (S01); der
    /// Live-Bildschirm zeigt sie in ihrer Minute (<see cref="LiveGoalNotice"/>).
    /// </summary>
    public IReadOnlyList<GoalNotice> PendingNotices =>
        _noticeBoard is { } board && Day is not null ? [.. board.Notices.Skip(_noticesTaken)] : [];

    private LiveScoreboard? _noticeBoard;
    private int _noticesTaken;

    /// <summary>Spieltage (<see cref="GameState.Day"/>) und Wettbewerbe, in denen eine Paarung live lief.</summary>
    public HashSet<(int Day, MatchCompetition Competition)> LiveDays { get; } = [];

    /// <summary>
    /// Schritte von <see cref="GameState.Continue"/> vor dem wartenden Halt (<see cref="MatchModule.StepsSoFar"/>, Kopie beim Halt); ohne Halt leer.
    /// </summary>
    public IReadOnlyList<SeasonStep> StepsBeforeDay => _run.StepsBeforeDay;

    /// <summary>Ist <see cref="GameState.Continue"/> fertig?</summary>
    public bool Completed => _run.Completed;

    /// <summary>
    /// Startet „Tag weiter“ über die Session (<see cref="GameActions.StartLive"/>) und wartet, bis der Spielkern zum ersten Mal
    /// anhält oder fertig ist.
    /// </summary>
    public static LiveSession Start(GameActions actions)
    {
        var live = new LiveSession(actions.View);
        live._run = actions.StartLive(live.OnHalt, day => LivePageScreens.Any(live._view.Game, day));
        return live;
    }

    /// <summary>Rechnet die nächste Minute (<see cref="LiveMatchDay.Step"/>) im Spielkern; false, wenn das Spiel aus ist.</summary>
    /// <param name="haltAtInjuries">Auch mitten in der Minute halten, wenn sich ein Managerspieler verletzt (<see cref="LiveRun.Injury"/>)?</param>
    public bool Step(bool haltAtInjuries = false) => _run.Step(haltAtInjuries);

    /// <summary>Lässt die nächste Minute ohne Rechnung vergehen (<see cref="LiveMatchDay.Skip"/>, Leertaste); false, wenn das Spiel aus ist.</summary>
    public bool Skip() => _run.Skip();

    /// <summary>Gibt die Paarung an den Spielkern zurück (Abschluss, restliche Minuten) und wartet auf den nächsten Halt.</summary>
    public void Release()
    {
        if (Day is null)
            return;
        _noticesTaken = _noticeBoard?.Notices.Count ?? 0;
        _run.Release();
    }

    /// <summary>Buchführung der Anzeige an einem Halt (Thread des Spielkerns, bevor der Bildschirm weitermacht).</summary>
    private void OnHalt(LiveMatchDay day)
    {
        var game = _view.Game;
        var key = (game.Day, day.Matches[0].Competition);
        foreach (var competition in day.Matches.Select(m => m.Competition).Distinct()) // Play-offs und Aufstiegsrunden in einem Termin
            LiveDays.Add((game.Day, competition));
        if (_shownKey != key)
            _shown.Clear();
        _shownKey = key;
        // S01: [ORIGINAL] alle Paarungen mit Reihe des Termins von Minute 1 an (0x544C0 vor den Minuten, Tafel 0x52BD6 je Minute).
        foreach (var match in day.Matches)
        {
            if (match.Row is not null && !_shown.Contains(match))
                _shown.Add(match);
        }
        var board = game.Matches.LiveScoreboard;
        if (!ReferenceEquals(board, _noticeBoard))
            _noticesTaken = 0;
        _noticeBoard = board;
    }
}
