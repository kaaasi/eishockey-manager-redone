using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Live;

/// <summary>Werte einer Mannschaft auf der Anzeigetafel (Vereinsfelder 0x1E–0x33); Felder mit zwei Werten je Mannschaftsteil (Abwehr, Sturm).</summary>
/// <param name="Lines">Reihe auf dem Eis (0x2E, 0x30).</param>
/// <param name="Energies">Energie dieser Reihe (0x1E + 4 · Teil + Reihe).</param>
/// <param name="Skaters">Feldspieler (0x32).</param>
/// <param name="Box">Strafbank, gepackt wie <see cref="PenaltyBox.State"/> (0x33).</param>
/// <param name="Effort">Einsatz (0x26).</param>
/// <param name="Attack">Angriff (0x2C Bits 4–6).</param>
public sealed record LiveBoardTeam((int Defense, int Attack) Lines, (int Defense, int Attack) Energies, int Skaters, int Box, int Effort, int Attack)
{
    internal static LiveBoardTeam Of(LiveTeam team, bool recovered)
    {
        int Energy(int part) => team.LineEnergy(part, team.Line(part)) is var e && recovered ? MatchEngine.RecoveredEnergy(e) : e;
        return new LiveBoardTeam((team.Line(0), team.Line(1)), (Energy(0), Energy(1)), team.Box.Skaters, team.Box.State, team.Effort, team.AttackLevel);
    }

    /// <summary>
    /// Nach einem Gegentor: Eine Strafe ohne Marke endet, der Spieler kommt zurück ([ORIGINAL] Datei 0xA8AC–0xA933 → 0x35691 ohne Zwang, wie
    /// <see cref="PenaltyBox"/>), und zwar vor der Torszene. [APPROX] Bei einem Managerverein zählt das Original die Feldspieler danach neu (0x38A36); hat
    /// die Reihe auf dem Eis Lücken, kann die Zahl bis zum Ende der Minute um eins abweichen.
    /// </summary>
    internal LiveBoardTeam AfterGoalAgainst()
    {
        if ((Box & 0x77) == 0)
            return this;
        if ((Box & 0xF8) == 0)
            return this with { Skaters = Skaters + 1, Box = 0 };
        return (Box & 0xF0) == 0 || (Box & 0x80) != 0 ? this : this with { Skaters = Skaters + 1, Box = Box & 0x0F };
    }
}

/// <summary>
/// Gezeichneter Stand einer Reihe der Anzeigetafel 0x52BD6: eine Kopie, kein Spielzustand. Das Remake rechnet eine Minute ganz und meldet danach, das
/// Original meldet während der Rechnung. Der Bildschirm zeigt deshalb diese Kopie und erneuert sie dort, wo das Original die Tafel zeichnet
/// (<see cref="LiveBoards"/>).
/// </summary>
/// <param name="Home">Heimmannschaft; null bei Spielwertung.</param>
/// <param name="Away">Gastmannschaft; null bei Spielwertung.</param>
/// <param name="Row">Zähler der Reihe (Chancen, Tore, Strafminuten) oder null.</param>
public sealed record LiveBoard(int HomeGoals, int AwayGoals, LiveBoardTeam? Home, LiveBoardTeam? Away, LiveBoardRow? Row)
{
    /// <summary>Stand des Spielkerns; <paramref name="recovered"/>: mit der Energie nach der Drittelpause, die der Kern erst mit der Minute rechnet.</summary>
    public static LiveBoard Of(LiveMatch match, bool recovered = false)
    {
        ArgumentNullException.ThrowIfNull(match);
        LiveBoardTeam? Team(LiveTeam? team) => team is null ? null : LiveBoardTeam.Of(team, recovered);
        LiveBoardRow? counters = null;
        if (match.Row is { } row)
        {
            int Penalties(int side, LiveTeam? team) => row.Finished ? row.PenaltyMinutes(side) : (team?.PenaltyMinutes ?? 0) & 0xFF;
            counters = new LiveBoardRow(
                [.. Enumerable.Range(0, 3).Select(k => (row.Chances(k, 0), row.Chances(k, 1)))],
                [.. Enumerable.Range(0, 3).Select(k => (row.Goals(k, 0), row.Goals(k, 1)))],
                (Penalties(0, match.HomeTeam), Penalties(1, match.AwayTeam)));
        }
        return new LiveBoard(match.Report.HomeGoals, match.Report.AwayGoals, Team(match.HomeTeam), Team(match.AwayTeam), counters);
    }

    /// <summary>
    /// Stand nach einer Chance. [ORIGINAL] Der Abschluss 0xA484 zählt das Tor (Datei 0xAB24, 0xAB43) und beendet eine Strafe, die Torszene 0x53C57 zählt
    /// Chance und Tor des Drittels (Datei 0x53CF6, 0x53D1D), alles vor Szene und Meldung.
    /// </summary>
    public LiveBoard After(ScoreboardChance chance)
    {
        var board = this with { Row = Row?.After(chance) };
        if (!chance.Goal)
            return board;
        return chance.Side == 0
            ? board with { HomeGoals = HomeGoals + 1, Away = Away?.AfterGoalAgainst() }
            : board with { AwayGoals = AwayGoals + 1, Home = Home?.AfterGoalAgainst() };
    }
}

/// <summary>Zähler einer Reihe: Chancen und Tore je Drittel (Heim, Gast), Strafminuten (DGROUP 0xA839 + 14 · Reihe).</summary>
public sealed record LiveBoardRow(IReadOnlyList<(int Home, int Away)> Chances, IReadOnlyList<(int Home, int Away)> Goals, (int Home, int Away) PenaltyMinutes)
{
    internal LiveBoardRow After(ScoreboardChance chance)
    {
        var period = LiveScoreboardRow.PeriodOf(chance.Minute);
        if (period < 0)
            return this;
        IReadOnlyList<(int Home, int Away)> Count(IReadOnlyList<(int Home, int Away)> counters) =>
            [.. counters.Select((c, k) => k != period ? c : chance.Side == 0 ? (c.Home + 1, c.Away) : (c.Home, c.Away + 1))];
        return this with { Chances = Count(Chances), Goals = chance.Goal ? Count(Goals) : Goals };
    }
}

/// <summary>
/// Die Tafeln aller Reihen des Live-Bildschirms (<c>docs/analyse/live-spieltag.md</c> §14, Nachbildung <c>live/tafel.py</c>). [ORIGINAL] 0x52BD6 zeichnet an genau
/// drei Stellen: am Ende der Minute alle Reihen (Datei 0x3854A), nach jeder Chance ihre Reihe (Datei 0x541CB, nach der Meldung) und beim Aufbau 0x5353C alle
/// Reihen (Datei 0x53BC0: Beginn eines Drittels, Optionen, Aufstellung und Taktik, einzelne Torszene). Dazwischen bleibt das Bild stehen, auch nach einem
/// Klick auf Einsatz, Angriff oder eine Reihe (Datei 0x38ECD–0x38FBE schreibt nur die Felder) und während der Meldung einer Strafe (Datei 0x35C73).
/// </summary>
internal sealed class LiveBoards(LiveSession session)
{
    /// <summary>Was auf dem Bildschirm steht.</summary>
    private readonly Dictionary<LiveMatch, LiveBoard> _drawn = [];

    /// <summary>Stand nach der Rechnung, die gerade gemeldet wird.</summary>
    private Dictionary<LiveMatch, LiveBoard> _computed = [];

    /// <summary>Was das Original an dieser Stelle der Minute erst gerechnet hat; null, solange nichts gemeldet wird.</summary>
    private Dictionary<LiveMatch, LiveBoard>? _reached;

    /// <summary>Gezeichnete Tafel einer Reihe.</summary>
    public LiveBoard this[LiveMatch match] => _drawn.TryGetValue(match, out var board) ? board : LiveBoard.Of(match);

    /// <summary>Merkt vor der Rechnung einer Minute (oder ihres Rests nach einer Verletzung) den Stand, von dem die Meldungen ausgehen.</summary>
    /// <param name="minute">Laufende Minute.</param>
    public void BeforeStep(int minute) => _reached = Current(minute);

    /// <summary>Die Rechnung ist fertig oder hält an einer Verletzung: Ab jetzt kommen ihre Meldungen.</summary>
    /// <param name="minute">Laufende Minute.</param>
    public void AfterStep(int minute) => _computed = Current(minute);

    /// <summary>Eine Chance ist gerechnet, Szene und Meldung folgen.</summary>
    public void Chance(LiveMatch match, ScoreboardChance chance)
    {
        if (_reached is { } reached && reached.TryGetValue(match, out var board))
            reached[match] = board.After(chance);
    }

    /// <summary>
    /// Die Chance ist gemeldet: Tafel ihrer Reihe. [ORIGINAL] Ohne eingesetzten Spieler kehrt die Torszene vorher zurück (Datei 0x53D87), dann zeichnet
    /// nur der Abschluss den Stand (Datei 0xABAA). Schweigt nur der Reporter (leerer Platz des Schützen, Datei 0x540F7), folgt die Tafel trotzdem (Datei 0x541CB).
    /// </summary>
    public void DrawAfterChance(LiveMatch match, bool nobodyDressed)
    {
        if (_reached is not { } reached || !reached.TryGetValue(match, out var board))
            return;
        _drawn[match] = nobodyDressed ? this[match] with { HomeGoals = board.HomeGoals, AwayGoals = board.AwayGoals } : board;
    }

    /// <summary>Alle Meldungen der Paarung sind vorbei: Die Rechnung der nächsten beginnt.</summary>
    public void Reported(LiveMatch match)
    {
        if (_reached is { } reached && _computed.TryGetValue(match, out var board))
            reached[match] = board;
    }

    /// <summary>Ende der Minute: alle Reihen mit dem Stand nach ihrer Rechnung. Spätere Klicks zeigt erst die nächste Minute.</summary>
    public void DrawMinuteEnd()
    {
        Draw(_computed);
        _reached = null;
    }

    /// <summary>Aufbau 0x5353C: alle Reihen, mitten in den Meldungen einer Minute nur so weit, wie das Original gerechnet hat.</summary>
    /// <param name="minute">Laufende Minute.</param>
    public void Rebuild(int minute) => Draw(_reached ?? Current(minute));

    /// <summary>
    /// Aufbau nach Aufstellung oder Taktik. [APPROX] Kommt der Klick während der Meldungen einer Minute, fragt das Original die Maus erst vor der nächsten Rechnung
    /// ab. Das Remake öffnet sofort: Die Mannschaft des Eingriffs zeigt danach ihre aktuellen Werte, Tore und Chancen warten weiter auf ihre Meldung.
    /// </summary>
    /// <param name="team">Mannschaft des Eingriffs.</param>
    /// <param name="minute">Laufende Minute.</param>
    /// <param name="atInjury">Hält die Minute an einer Verletzung? Dann ist der Stand des Spielkerns genau der des Originals.</param>
    public void RebuildAfterIntervention(LiveTeam? team, int minute, bool atInjury)
    {
        if (atInjury)
            _reached = null;
        if (_reached is not { } reached || team is null)
        {
            Rebuild(minute);
            return;
        }
        foreach (var match in session.Shown.Where(m => m.HomeTeam == team || m.AwayTeam == team))
        {
            var current = LiveBoardTeam.Of(team, recovered: false);
            foreach (var boards in new[] { reached, _computed, _drawn })
                boards[match] = match.HomeTeam == team ? boards[match] with { Home = current } : boards[match] with { Away = current };
        }
    }

    /// <summary>Endstand, auch wenn die Anzeige abgebrochen wird.</summary>
    public void DrawFinal()
    {
        _reached = null;
        Draw(session.Shown.ToDictionary(m => m, m => LiveBoard.Of(m)));
    }

    private void Draw(Dictionary<LiveMatch, LiveBoard> boards)
    {
        foreach (var (match, board) in boards)
            _drawn[match] = board;
    }

    private Dictionary<LiveMatch, LiveBoard> Current(int minute) => session.Shown.ToDictionary(m => m, m => LiveBoard.Of(m, RecoversLater(m, minute)));

    /// <summary>
    /// Steht die Drittelpause der Paarung im Spielkern noch aus? [ORIGINAL] 0x84D7(1) läuft für alle Vereine am Anfang jedes Drittels, vor dem Aufbau des
    /// Bildschirms (Datei 0x37A86, 0x37B42); der Spielkern rechnet sie mit der ersten Minute, je Paarung unmittelbar vor deren Rechnung.
    /// </summary>
    private bool RecoversLater(LiveMatch match, int minute)
    {
        if (session.Day is not { } day || minute is not (21 or 41 or 61 or 66) || !match.Stepped || !day.Matches.Contains(match))
            return false;
        if (day.Minute < minute)
            return true;
        if (session.Run.Injury is not { } injury || !match.Running)
            return false;
        var order = day.Matches.ToList();
        return order.IndexOf(match) > order.IndexOf(injury.Match);
    }
}
