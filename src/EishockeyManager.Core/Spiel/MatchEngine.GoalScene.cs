namespace EishockeyManager.Core;

public sealed partial class LiveScoreboardRow
{
    private readonly List<ScoreboardScene> scenes = [];
    private readonly List<ScoreboardPenaltyReason> reasons = [];

    /// <summary>Gewählte Torszenen (Teil A4).</summary>
    public IReadOnlyList<ScoreboardScene> Scenes => scenes;

    /// <summary>Gezogene Strafgründe (Teil A4).</summary>
    public IReadOnlyList<ScoreboardPenaltyReason> PenaltyReasons => reasons;

    internal void AddScene(ScoreboardScene scene) => scenes.Add(scene);

    internal void AddPenaltyReason(ScoreboardPenaltyReason reason) => reasons.Add(reason);
}

public static partial class OriginalMinutes
{
    /// <summary>
    /// [ORIGINAL] Aufruf der Torszene 0x53C57 aus dem Abschluss 0xA484 (Datei 0xAB90) für eine Paarung mit Anzeigereihe, nach
    /// jedem Abschluss mit Art = Tor (1) bzw. vergeben (0), vor dem Torschützen 0x541D9; nicht nach dem Abbruch in der
    /// Verlängerung (0xA642–0xA650). A1: Drittelzähler (<see cref="LiveScoreboardRow.Chances"/>); A4: Szenenwahl bei
    /// Darstellung ≠ 0 (<see cref="GoalSceneSelection.Choose"/>).
    /// [ORIGINAL] Mit Live-Anzeige endet die Torszene nach dem Zählen, wenn der Verein des Abschlusses einen Manager und keinen einzigen
    /// Eingesetzten in der Aufstellung hat (<see cref="NobodyDressed"/>): keine Szenenwahl, kein Schütze, keine Meldung
    /// (Nachbildung <c>r36_funde_live.py</c>, Abschnitt 4).
    /// </summary>
    internal static void GoalScene(int minute, int side, bool goal, LiveTeam shooter, RandomSource random)
    {
        if (Display is not { Row: { } row } display)
            return;
        var silent = display.Running && NobodyDressed(shooter);
        row.AddChance(minute, side, goal, silent);
        if (silent || display.Options is not { LiveMode: not 0 })
            return;
        var six = shooter.Box.Skaters + shooter.Box.Count == 6; // [ORIGINAL] Datei 0x56B4D–0x56BA8: ohne Torhüter
        var choice = GoalSceneSelection.Choose(goal, penalty: false, side, six, GoalSceneSelection.OriginalCounts, random);
        row.AddScene(new ScoreboardScene(minute, side, goal, choice));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x53D21–0x53D89: Hat der Verein einen Managersatz und zählt 0x120:0x66(m, 1) keinen Eingesetzten der Aufstellung? Nur mit
    /// Live-Anzeige gefragt (DGROUP 0x5A56, Datei 0x53C95).
    /// </summary>
    private static bool NobodyDressed(LiveTeam? shooter) =>
        shooter is { Managed: true, PenaltyPlayers: { } squad } && LineupPlayers(squad) == 0;

    /// <summary>Schütze und Vorlage der eben gerechneten Chance an der Anzeigereihe (A456, <see cref="LiveScoreboardRow.NameLastChance"/>).</summary>
    internal static void NameChance(int side, Player shooter, Player assist)
    {
        if (Display is { Row: { } row })
            row.NameLastChance(side, shooter, assist);
    }

    /// <summary>
    /// Namen einer Chance oder eines Tores mit ein bis drei Eingesetzten. [ORIGINAL] 0x541D9 wählt dann niemanden (Datei 0x54217), liefert aber den
    /// Managersatz: Die Szene nennt die zuletzt gewählten Kaderplätze [0xE2A7] und [0xE2A6], auch eines anderen Vereins, im Kader dieses Vereins (Datei
    /// 0x54085–0x540E5). Auf einem leeren Platz des Schützen schweigt der Reporter (0xFF, Datei 0x540F7), ein leerer Platz der Vorlage nimmt nur deren
    /// Zeile (Datei 0x52A12). Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 3.
    /// </summary>
    private static void NameLastScorers(int side, LiveTeam shooter)
    {
        if (Display is not { Row: { } row } display || shooter is not { PenaltyPlayers: { } squad, Scorers: { } last }
            || display.Running && NobodyDressed(shooter))
            return;
        if (squad.Players.ElementAtOrDefault(last.Slot) is { } scorer)
            row.NameLastChance(side, scorer.Player, squad.Players.ElementAtOrDefault(last.AssistSlot)?.Player);
        else
            row.SilenceLastChance(side);
    }

    /// <summary>
    /// Tormeldung nach einem Tor einer Paarung ohne Reihe (A832; Ziel <see cref="MatchEngine.NoticeTarget"/>).
    /// [ORIGINAL] Datei 0xABF8–0xAC10: Spielstand aus dem Ergebnisbyte vor dem Tor, die Seite des Schützen + 1, das Heimbyte
    /// ohne die Marke 30 (<c>sub 0x1E</c> solange &gt; 0x1D); der Bericht des Remakes zählt das Tor schon und führt keine
    /// Marke, das ist derselbe Stand. Nicht nach dem Abbruch in der Verlängerung (0xA642–0xA650 kehrt vorher zurück).
    /// </summary>
    internal static void GoalNotice(int minute, int homeGoals, int awayGoals)
    {
        if (Display is not { Notice: { } target })
            return;
        target.Board.AddNotice(new GoalNotice(minute, target.HomeClub, target.AwayClub, homeGoals, awayGoals));
    }

    /// <summary>
    /// Dauer-Eisfeld (A472; <c>docs/analyse/torszene-dauer.md</c> §2, §5). [ORIGINAL] Mit Darstellung 2
    /// ersetzt der Spieltagsablauf 0x36B5D den Live-Bildschirm durch das Eisfeld: ist <c>DGROUP 0x5A56</c> (Live-Anzeige, von der
    /// Abrechnung 0x544C0 gesetzt) ≠ 0 und <c>[0x226]</c> = 2, setzt er vor dem ersten Drittel <c>0x5A56</c> = 0 und
    /// <c>0x5A55</c> = 1 (Datei 0x3710B–0x37171) und in der Verlängerung ebenso (Datei 0x37220–0x37233). Was im Spielkern an
    /// 0x5A56 hängt, läuft dann wie ohne Live-Anzeige: kein Strafgrund des Reporters (0x52520 kehrt bei Datei 0x5252A zurück,
    /// <see cref="PenaltyReason"/>) und der Merker „Manager am Zug“ bei einer Verletzung (Datei 0x5419A,
    /// <see cref="TurnManagerRegister.LiveDisplay"/>). Die Szenenwahl läuft weiter (Modus <c>2 · [0x5A55]</c>, Datei 0x53F75).
    /// [APPROX] Den Rückfall bei zu wenig Speicher (Abspieler Modus 1 gibt 0 zurück, Datei 0x37150–0x37171) kennt das Remake
    /// nicht; Darstellung 2 baut immer auf. [REMAKE] Ebenso prüft der Spielkern nicht, ob die Szenen-Dateien (<c>tore\</c>)
    /// vorhanden sind: ohne sie zeigt die UI den Live-Bildschirm, der Kern läuft trotzdem wie mit Dauer-Eisfeld (mit vollständigen Originaldaten nicht erreichbar).
    /// </summary>
    public static bool PermanentRink(GameOptions? options) => options?.LiveMode == GameOptions.PermanentRinkLiveMode;

    /// <summary>
    /// Strafgrund des Reporters nach einer Strafe mit Spieler (Datei 0x35C1C–0x35C73 → 0x52520): Managerpaarung, Live-Anzeige
    /// am Spieltag, Geschwindigkeit unter 70; 2 Minuten ziehen random(0, 12). Mit Dauer-Eisfeld kein Zug
    /// (<see cref="PermanentRink"/>).
    /// </summary>
    internal static void PenaltyReason(LiveTeam club, LiveTeam opponent, int side, int minute, int minutes, RandomSource random)
    {
        if (Display is not { DayActive: true, Options: { } options } display || (!club.Managed && !opponent.Managed)
            || LiveClock.IsFast(options) || PermanentRink(options))
            return;
        var reason = GoalSceneSelection.PenaltyReason(minutes, random);
        display.Row?.AddPenaltyReason(new ScoreboardPenaltyReason(minute, side, reason));
    }
}
