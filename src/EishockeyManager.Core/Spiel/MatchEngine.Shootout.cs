using System.Runtime.CompilerServices;

namespace EishockeyManager.Core;

/// <summary>
/// Ein Schuss des Penaltyschießens mit Anzeige (A101, T7): Seite des Schützen (0 Heim, 1 Gast), Treffer und – mit Darstellung
/// ≠ 0 – die Szene der Torszene 0x53C57 (sonst null). <paramref name="Assist"/>: Vorlage aus 0x541D9 (nur Vereine mit Manager).
/// <paramref name="Shooter"/>: Schütze in der Meldung des Reporters (nur Vereine mit Manager); <paramref name="Winks"/>: ihre Züge,
/// null ohne Meldung.
/// </summary>
public readonly record struct ShootoutShot(int Side, bool Goal, GoalSceneChoice? Scene, Player? Assist = null, Player? Shooter = null,
    ReporterWinks? Winks = null);

/// <summary>
/// Penaltyschießen nach der Verlängerung. Fundstellen:
/// <c>docs/spielberechnung.md</c> §19.
/// </summary>
public static partial class OriginalMinutes
{
    /// <summary>
    /// Penaltyschießen. [ORIGINAL] 0x3901B (Stub 0xF0:0x9D, gerufen aus 0x32AA3 für K.-o.-Spiele, die nach der Verlängerung
    /// noch unentschieden sind – Heimbyte − 30 = Gastbyte):
    /// <list type="number">
    /// <item>Datei 0x39021–0x3902F: random(0, 1) immer zuerst – die Seite des ersten Schützen (0 Heim, 1 Gast; Datei 0x390A4–0x390A7
    ///   hält ihn als Rundenanfang fest).</item>
    /// <item>Ist keiner der beiden Vereine zum Zusehen markiert (Vereinsfeld 0x34 Bit 7, Datei 0x390CB/0x390FA), Treffer je
    ///   Seite random(2, 5), Heim zuerst, wiederholt bis ungleich (0x39105–0x39179).</item>
    /// <item>A101: Sonst Schuss für Schuss ab 0 : 0 (Datei 0x39280–0x3929A): Treffer bei random(0, 10) &gt; 6 (Datei
    ///   0x39429–0x39443, 0x39475), Seite wechselt nach jedem Schuss (0x394EA), eine Runde ist fertig, wenn wieder der erste
    ///   Schütze dran ist (0x394EE–0x394F6). Nach fünf Runden geht es weiter, solange es gleich steht oder die Runde nicht fertig
    ///   ist (Datei 0x39507–0x39547) – das Schießen endet nie vorzeitig.</item>
    /// <item>Datei 0x39770–0x397B3: Die Treffer kommen auf den Spielstand (Heim + Marke 30 bleibt, also Endstand
    ///   Gleichstand + Penaltytore).</item>
    /// </list>
    /// Im Zweig mit Bit 7 je Schuss die Torszene 0x130:0x7F (Datei 0x394C5; Szenenwahl und Schüsse siehe
    /// <see cref="Shootout(RandomSource, bool, MatchReport, GameOptions)"/>). [APPROX] Das Remake führt die Penaltytore getrennt
    /// (<see cref="MatchReport.ShootoutGoals"/>), der Spielstand bleibt der Gleichstand.
    /// </summary>
    /// <param name="watched">Heim- oder Gastverein zum Zusehen markiert (<see cref="Club.WatchedLive"/>).</param>
    internal static (int Home, int Away) Shootout(RandomSource random, bool watched = false) => Shootout(random, watched, null, null);

    /// <summary>
    /// Penaltyschießen wie <see cref="Shootout(RandomSource, bool)"/>; im Zweig mit Anzeige die Schüsse an <paramref name="report"/>
    /// (<see cref="ShootoutShots"/>). A472/T7 (<c>docs/analyse/torszene-dauer.md</c> §6):
    /// [ORIGINAL] Je Schuss ruft 0x3901B die Torszene 0x53C57 mit Art = Treffer, Penalty-Kennzeichen 1 und Minute 0x78
    /// (Datei 0x39479–0x394C5). Mit Darstellung <c>[0x226]</c> ≠ 0 läuft sie auf dem eigenen Eis des Penaltyschießens
    /// (Datei 0x3937F–0x393D8: <c>0x5A55</c> = 1) und spielt die Szene; deren Wahl 0x575C3 zieht wie im Spiel aus dem
    /// Spielzufall (<see cref="GoalSceneSelection.Choose"/> mit Penalty, also nach den beiden ersten Zügen
    /// random(2, Penalty)).
    /// [ORIGINAL] Danach wählt 0x541D9(Verein, Art, 1) bei jedem Schuss eines Vereins mit Manager Schütze und Vorlage
    /// (<see cref="ScoringPlayers"/>, Datei 0x5406C–0x54083). Mit Schalter 1 zählt bei einem Treffer nur die Vorlage (Spielerfeld 0x1F,
    /// Datei 0x54248–0x5427A), das Tor nicht (Datei 0x542AC–0x542B5). Die Reihenliste 0x233 ist mit Darstellung ≠ 0 leer (Datei
    /// 0x392A7–0x392D8, der Neuaufbau 0x5353C entfällt), dann kommt jeder Eingesetzte in Frage; mit Darstellung 0 füllt 0x5353C sie
    /// (Datei 0x3941A).
    /// [ORIGINAL] Mit Darstellung 0 und Geschwindigkeit unter 70 meldet danach der Reporter 0x52520 den Schuss (Ereignis 5/6, Datei 0x54101–0x54118)
    /// und zieht dabei aus lrandom (<see cref="ReportShot"/>); mit Darstellung ≠ 0 ist DGROUP 0x5A56 = 0 (Datei 0x39384), er schweigt.
    /// </summary>
    internal static (int Home, int Away) Shootout(RandomSource random, bool watched, MatchReport? report, GameOptions? options,
        LiveTeam? homeTeam = null, LiveTeam? awayTeam = null)
    {
        var first = OriginalMatch.Rnd(random, 0, 1);
        int home, away;
        if (watched)
        {
            var shots = new List<ShootoutShot>();
            var result = ShotByShot(random, first, shots, options is { LiveMode: not 0 },
                reported: options is { LiveMode: 0, MatchSpeed: < LiveClock.FastSpeed }, homeTeam, awayTeam);
            if (report is not null)
                Shots.AddOrUpdate(report, shots);
            return result;
        }
        do
        {
            home = OriginalMatch.Rnd(random, 2, 5);
            away = OriginalMatch.Rnd(random, 2, 5);
        }
        while (home == away);
        return (home, away);
    }

    /// <summary>Schussfolge des Zweigs mit Anzeige (A101, siehe <see cref="Shootout"/>).</summary>
    private static (int Home, int Away) ShotByShot(RandomSource random, int first, List<ShootoutShot> shots, bool scenes,
        bool reported, LiveTeam? homeTeam, LiveTeam? awayTeam)
    {
        var goals = new int[2];
        var side = first;
        var rounds = 0;
        do
        {
            var goal = OriginalMatch.Rnd(random, 0, 10) > 6;
            if (goal)
                goals[side]++;
            // [ORIGINAL] Datei 0x394C5: Torszene je Schuss; Szenenwahl nur mit Darstellung ≠ 0 (Datei 0x53DD2–0x53DE3).
            var scene = scenes
                ? GoalSceneSelection.Choose(goal, penalty: true, side, sixSkaters: false, GoalSceneSelection.OriginalCounts, random)
                : (GoalSceneChoice?)null;
            var team = side == 0 ? homeTeam : awayTeam;
            var players = team is { Managed: true } ? ScoringPlayers(team, goal, random, listed: !scenes) : null;
            var (shooter, winks) = reported ? ReportShot(team, players?.Scorer, random) : (null, null);
            shots.Add(new ShootoutShot(side, goal, scene, goal ? players?.Assist?.Player : null, shooter, winks));
            side ^= 1;
            if (side == first)
                rounds++;
        }
        while (rounds < ShootoutRounds || goals[0] == goals[1] || side != first);
        return (goals[0], goals[1]);
    }

    /// <summary>
    /// Meldung des Reporters zu einem Schuss: Schütze und Züge. [ORIGINAL] Je Meldung zieht 0x52520 lrandom(0, 1) für „Penalty:“, den
    /// gesprochenen Vereinsnamen und „TOR!“ bzw. „Vergeben“ (Datei 0x525CD, 0x52764, 0x5280B), dazu einmal für den gesprochenen Schützen (Datei
    /// 0x52AF1). Einen Schützen nennt er nur bei der Mannschaft eines Managers: Sonst liefert 0x541D9 Kaderplatz 0 des Pools ohne Namen (Datei
    /// 0x540E7). Mit höchstens drei Eingesetzten ist es der zuletzt gewählte Kaderplatz [0xE2A7]; ohne einen einzigen (Datei 0x53D85) und
    /// auf einem leeren Kaderplatz (0xFF, Datei 0x540F7) entfällt die Meldung. Nachbildung <c>r36_funde_live.py</c>, Abschnitt 2: 4 bzw. 3
    /// Züge je Schuss, ab Geschwindigkeit 70 keiner.
    /// </summary>
    private static (Player? Shooter, ReporterWinks? Winks) ReportShot(LiveTeam? team, LivePlayer? scorer, RandomSource random)
    {
        if (NobodyDressed(team))
            return (null, null);
        if (scorer is null && team is { Managed: true, PenaltyPlayers: { } squad })
        {
            scorer = squad.Players.ElementAtOrDefault(team.Scorers?.Slot ?? 0);
            if (scorer is null)
                return (null, null);
        }
        var count = scorer is null ? 3 : 4;
        var mask = 0;
        for (var i = 0; i < count; i++)
            if (OriginalMatch.LRnd(random, 0, 1) == 0)
                mask |= 1 << i;
        return (scorer?.Player, new ReporterWinks(count, mask));
    }

    private static readonly ConditionalWeakTable<MatchReport, List<ShootoutShot>> Shots = new();

    /// <summary>Schüsse des Penaltyschießens mit Anzeige in ihrer Reihenfolge; leer ohne Anzeigezweig (Darstellungszustand).</summary>
    public static IReadOnlyList<ShootoutShot> ShootoutShots(MatchReport report) =>
        Shots.TryGetValue(report, out var shots) ? shots : [];

    /// <summary>[ORIGINAL] Mindestens fünf Runden (Datei 0x39507: <c>cmp byte [bp-0x6],0x5</c>).</summary>
    public const int ShootoutRounds = 5;
}
