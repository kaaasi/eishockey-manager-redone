namespace EishockeyManager.Core;

/// <summary>
/// Wer eine Paarung mit Anzeigereihe Minute für Minute treibt (Live-Bildschirm). <see cref="Run"/>
/// bekommt den vorbereiteten Minutenschritt (<see cref="LiveMatchDay"/> mit genau einer Paarung) und darf nur
/// <see cref="LiveMatchDay.Step"/> und die Befehle aus <see cref="MatchIntervention"/> aufrufen; den Abschluss
/// (<see cref="LiveMatchDay.Finish"/>, restliche Minuten) macht der Spielkern nach der Rückkehr.
/// </summary>
internal interface ILiveMatchDriver
{
    void Run(LiveMatchDay day);

    /// <summary>
    /// Hält der Spielkern auch an diesem Termin ohne Paarung mit Anzeigereihe (für Seiten nach dem Drittel)? Mit Reihe hält er immer.
    /// </summary>
    bool StopsWithoutRow(LiveMatchDay day) => false;
}

/// <summary>
/// Anschluss des Minutenschritts an den Spieltagsablauf (B2; <c>docs/archiv/analyse/re-livespiel.md</c> §15).
/// <list type="bullet">
/// <item>Ist ein <see cref="ILiveMatchDriver"/> eingesetzt (<see cref="UseLiveDriver"/>, je Thread), läuft jede Paarung mit
///   Anzeigereihe (Managerpaarung, <see cref="LiveScoreboard"/>) in <see cref="PlayWithEvents"/> über
///   <see cref="LiveMatchDay"/> mit derselben Vorgabe und demselben Zufall; der Treiber rechnet die Minuten auf Befehl.
///   Paarungen ohne Reihe, Spielwertungen und der schnelle Weg laufen wie bisher.</item>
/// <item>[ORIGINAL] Ligaspieltag: <see cref="PlayMatchDay"/> rechnet je Minute alle Paarungen des
///   Spieltags (0x37A62); der Treiber bekommt den ganzen Spieltag, alle Managerpaarungen laufen gleichzeitig. Ohne Eingriff ist
///   das Ergebnis über den Live-Bildschirm dasselbe wie ohne Anzeige.</item>
/// <item>[ORIGINAL] Pokal-, Play-off-, Aufstiegsrunden-, Europapokal- und WM-Termine:
///   <see cref="PlayDate"/> rechnet je Minute alle Paarungen des Termins mit Minutenweg (Pokalzeilen Datei 0x380D0–0x3853E, je
///   Zeile in Paarungsreihenfolge); mehrere Managerpaarungen eines Termins laufen gleichzeitig.</item>
/// <item>Zeit vergeht weiter nur über <see cref="GameState.Continue"/>: Der Treiber wird innerhalb dieses Aufrufs gerufen.</item>
/// </list>
/// </summary>
public static partial class MatchEngine
{
    [ThreadStatic]
    private static ILiveMatchDriver? liveDriver;

    /// <summary>Eingesetzter Treiber des laufenden Threads oder null.</summary>
    internal static ILiveMatchDriver? LiveDriver => liveDriver;

    /// <summary>Setzt den Treiber für den laufenden Thread, bis das Ergebnis freigegeben wird (der vorige gilt wieder).</summary>
    internal static IDisposable UseLiveDriver(ILiveMatchDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        var previous = liveDriver;
        liveDriver = driver;
        return new Restore(() => liveDriver = previous);
    }

    /// <summary>
    /// Anschluss am Anfang von <see cref="PlayWithEvents"/>: mit Treiber die Paarung über den Minutenschritt spielen, wenn sie
    /// eine Anzeigereihe bekommt; sonst null (dann rechnet <see cref="PlayWithEvents"/> wie bisher).
    /// </summary>
    private static MatchReport? PlayWithDriver(GameState game, Club home, Club away, MatchCompetition competition, bool knockOut,
        RandomSource random)
    {
        if (liveDriver is not { } driver || (!home.WatchedLive && !away.WatchedLive))
            return null;
        var day = LiveMatchDay.Begin(game, [new LiveFixture(home, away, competition, knockOut, random)]);
        var match = day.Matches[0];
        if (match.Stepped && match.Row is not null)
        {
            // Der Treiber darf den Spieltag nicht abschließen; Abschluss hier wie PlayWithEvents (EndMatch).
            var previous = liveDriver;
            liveDriver = null; // keine verschachtelten Treiberaufrufe (Aufstellung im Spiel rechnet keine Spiele)
            try
            {
                driver.Run(day);
            }
            finally
            {
                liveDriver = previous;
            }
        }
        return day.Finish()[0];
    }

    /// <summary>
    /// Ein Spieltag mit Minutenweg über alle Paarungen eines Termins (S01;
    /// <c>docs/analyse/live-spieltag.md</c>): [ORIGINAL] 0x36B5D bereitet alle Paarungen vor und ruft die Minutenschleife 0x37A62
    /// je Drittel für alle Paarungen zugleich – Minute für Minute jede Paarung in der Reihenfolge der Vorgabe, alle aus dem
    /// gemeinsamen Zufall (Liga Datei 0x37DB7–0x380CD: Ligen 0 → 2, je Liga die Paarungen des Spieltags). Mit eingesetztem Treiber
    /// und mindestens einer Paarung mit Reihe (oder <see cref="ILiveMatchDriver.StopsWithoutRow"/>) bekommt der Treiber den ganzen Termin (<see cref="ILiveMatchDriver.Run"/> einmal);
    /// ohne Eingriff ist das Ergebnis dasselbe wie ohne Treiber. Liefert die Berichte in der Reihenfolge der Vorgabe.
    /// </summary>
    internal static IReadOnlyList<MatchReport> PlayMatchDay(GameState game, IReadOnlyList<LiveFixture> fixtures)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(fixtures);
        game.BeginMatchDayFields(PreparedPlayerEnergy); // [ORIGINAL] Beginn von 0x36B5D (GameState.MatchDayFields.cs)
        var day = LiveMatchDay.Begin(game, fixtures);
        RunDriver(day);
        return day.Finish();
    }

    /// <summary>Übergibt den Termin dem eingesetzten Treiber, wenn eine Paarung eine Reihe hat oder er auch sonst hält.</summary>
    private static void RunDriver(LiveMatchDay day)
    {
        if (liveDriver is not { } driver || !(day.Matches.Any(m => m.Stepped && m.Row is not null) || driver.StopsWithoutRow(day)))
            return;
        liveDriver = null; // keine verschachtelten Treiberaufrufe
        try
        {
            driver.Run(day);
        }
        finally
        {
            liveDriver = driver;
        }
    }

    /// <summary>
    /// Ein Pokal-, Play-off-, Aufstiegsrunden-, Europapokal- oder WM-Termin. [ORIGINAL] Mit Minutenweg rechnet 0x37A62 je Minute alle Paarungen der Pokalzeile in
    /// Paarungsreihenfolge (Datei 0x380D0–0x3853E, ab 0xCFF8[Zeile] bis 0xFF) aus dem gemeinsamen Zufall: diese Paarungen laufen
    /// über <see cref="PlayMatchDay"/> (ein Treiberaufruf je Termin). Paarungen des schnellen Wegs (<see cref="FastCupPath"/>) und
    /// Spielwertungen rechnet <see cref="PlayWithEvents"/> einzeln, jede sofort mit Meldung an <paramref name="played"/> – die
    /// Zusatzwürfe des schnellen Wegs zählen die schon gerechneten Paarungen des Termins (<see cref="DebCupExtraRoll"/>,
    /// <see cref="FirstPlayoffPairingOfDate"/>, 0x376E1/0x32AA3 nach jeder Paarung).
    /// [APPROX] Das Original entscheidet den Weg je Tag (Merker 0x36FEA: Managerverein spielt → alle Paarungen Minute für Minute,
    /// Einstellung <see cref="GameOptions.ManagerDayMinuteLoop"/>); das Remake je Paarung. An einem Termin mit
    /// beiden Wegen rechnet die Minutenschleife zuerst (danach zählen ihre Paarungen für den schnellen Weg als gerechnet, wie die
    /// Markierung 0x37211 nach Minute 60), dann die Paarungen des schnellen Wegs in ihrer Reihenfolge. Termine mit Paarungen
    /// zweier Wettbewerbe (Maske 0xC: Play-off und Aufstiegsrunde) stehen gemeinsam in der Vorgabe (<see cref="Playoffs.PlayDate"/>).
    /// <paramref name="played"/> bekommt Index (Vorgabe) und Bericht jeder Paarung, sobald sie gerechnet ist; das Ergebnis hält die
    /// Berichte in der Reihenfolge der Vorgabe.
    /// </summary>
    internal static IReadOnlyList<MatchReport> PlayDate(GameState game, IReadOnlyList<LiveFixture> fixtures,
        Action<int, MatchReport>? played = null)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(fixtures);
        // [ORIGINAL] Ein Termin ohne Paarung (DEB-Pokal: alle Duelle der Runde schon entschieden) läuft nicht durch 0x36B5D:
        // Verlauf FILE52 Tag 7 (Pokaltermin nach dem Ligaspiel, nur die Auslosung 0x3489D aus 0x34F62) – Energie der Reihen
        // (Vereinsfelder 0x1E–0x25) und Anzeigereihe 0xA88D bleiben auf dem Stand des Ligaspiels.
        if (fixtures.Count == 0)
            return [];
        game.BeginMatchDayFields(PreparedPlayerEnergy); // [ORIGINAL] Beginn von 0x36B5D (GameState.MatchDayFields.cs)
        var reports = new MatchReport[fixtures.Count];
        var loop = new List<int>();
        var single = new List<int>();
        for (var i = 0; i < fixtures.Count; i++)
        {
            var f = fixtures[i];
            (RunsInMinuteLoop(game, f.Home, f.Away, f.Competition, f.KnockOut) ? loop : single).Add(i);
        }
        if (loop.Count > 0)
        {
            var loopReports = PlayMatchDay(game, [.. loop.Select(i => fixtures[i])]);
            for (var k = 0; k < loop.Count; k++)
            {
                reports[loop[k]] = loopReports[k];
                played?.Invoke(loop[k], loopReports[k]);
            }
        }
        foreach (var i in single)
        {
            var f = fixtures[i];
            reports[i] = PlayWithEvents(game, f.Home, f.Away, f.Competition, f.KnockOut, f.Random);
            played?.Invoke(i, reports[i]);
        }
        // [ORIGINAL] Auch der schnelle Weg endet in 0x37A62 (Datei 0x377C2–0x377E1, Ende 0x64 → nur der Schluss ab 0x3860D mit Minute 60),
        // also mit den Seiten der Minute 60. Erreichbar ist das nur in der WM-Endrunde ohne eigenes Spiel (LivePages.After).
        if (liveDriver is not null && loop.Count == 0)
            RunDriver(LiveMatchDay.Finished(game, fixtures, reports));
        return reports;
    }

    /// <summary>Läuft die Paarung eines Termins (<see cref="PlayDate"/>) durch die Minutenschleife, also weder Spielwertung noch schneller Weg?</summary>
    private static bool RunsInMinuteLoop(GameState game, Club home, Club away, MatchCompetition competition, bool knockOut) =>
        !home.ForfeitsMatch && !away.ForfeitsMatch && !FastCupPath(game, home, away, competition, knockOut);

    /// <summary>
    /// Bekommt die Paarung am laufenden Tag eine Reihe der Live-Anzeige? [ORIGINAL] Die Reihe hängt 0x544C0 an, wenn ein Verein zum Zusehen
    /// markiert ist (Datei 0x54BF7–0x54C23); eine Spielwertung kehrt vorher zurück (<see cref="BeginMatch"/>). Verändert nichts.
    /// </summary>
    public static bool GetsDisplayRow(GameState game, Club home, Club away, MatchCompetition competition, bool knockOut) =>
        (WatchedLive(game, home) || WatchedLive(game, away)) && RunsInMinuteLoop(game, home, away, competition, knockOut);

    private sealed class Restore(Action action) : IDisposable
    {
        private Action? action = action;

        public void Dispose()
        {
            action?.Invoke();
            action = null;
        }
    }
}

public sealed partial class MatchModule
{
    // Statisch je Thread, kein Instanzfeld: Instanzfelder gehören zum Spielstand (SaveGame.Fields, Schema-Abdruck).
    [ThreadStatic]
    internal static List<SeasonStep>? runningSteps;

    /// <summary>
    /// Schritte, die der auf diesem Thread laufende <see cref="GameState.Continue"/>-Aufruf bisher gesammelt hat;
    /// außerhalb des Aufrufs leer. Hält der Spielkern an einer Managerpaarung (<see cref="ILiveMatchDriver.Run"/>, auf
    /// demselben Thread), zeigt die Oberfläche diese Schritte vor dem Live-Bildschirm – in derselben Reihenfolge wie ohne
    /// Live-Spiel (z. B. das Banner „Play-Off / Aufstiegsrunden“ vor dem ersten Play-off-Spiel). Kein Spielzustand.
    /// </summary>
    public static IReadOnlyList<SeasonStep> StepsSoFar => runningSteps ?? [];
}
