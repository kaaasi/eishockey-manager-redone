namespace EishockeyManager.Core;

/// <summary>
/// Verletzungen der Managervereine (<c>docs/spielberechnung.md</c> §17).
/// [ORIGINAL] Verletzung eines Kaderplatzes Datei 0x05B1A (Basis 0x238 + 0x199A), Tabellen in DGROUP:
/// Wochen je Art 0x181 (Paare min/max), Häufigkeit 0x1B9, schwere Arten 0x483B.
/// </summary>
public static class PlayerInjuries
{
    /// <summary>[ORIGINAL] Kaderplatz +0x0D = 0xFF: die Verletzung heilt nicht (0x7C12 zählt 0xFF nicht herunter).</summary>
    public const int Permanent = 0xFF;

    /// <summary>[ORIGINAL] DGROUP 0x181: Dauer in Wochen je Art (random(min, max)), 28 Arten (Namen ab DGROUP 0xA00).</summary>
    private static readonly (int Min, int Max)[] Weeks =
    [
        (14, 28), (9, 19), (2, 4), (8, 15), (10, 16), (6, 12), (10, 16), (16, 30), (1, 3), (7, 30), (8, 20), (10, 16),
        (8, 18), (11, 18), (20, 40), (12, 20), (10, 16), (2, 8), (3, 6), (14, 28), (4, 7), (7, 17), (2, 13), (6, 13),
        (7, 20), (6, 12), (4, 8), (2, 9),
    ];

    /// <summary>[ORIGINAL] DGROUP 0x1B9: eine gezogene Art gilt, wenn random(0, 15) ≤ Wert.</summary>
    private static readonly int[] Weight =
        [1, 4, 6, 4, 5, 1, 3, 2, 6, 1, 2, 4, 5, 3, 1, 4, 5, 6, 7, 1, 6, 5, 1, 2, 1, 1, 1, 2];

    /// <summary>[ORIGINAL] DGROUP 0x483B: Arten, die mit kleiner Wahrscheinlichkeit nicht mehr heilen.</summary>
    private static readonly int[] Serious = [0, 1, 4, 7, 9, 10, 11, 14, 19];

    /// <summary>
    /// Verletzt einen Spieler. [ORIGINAL] Datei 0x05B1A(Kaderplatz, Text, Schalter Spiel):
    /// <list type="number">
    /// <item>Form aus dem Pool (Spielerfeld 0x17) &gt; 20 → − random(10, 15).</item>
    /// <item>Art t = random(0, 27 − 6 · Spiel), bis random(0, 15) ≤ Häufigkeit[t].</item>
    /// <item>Dauer = random(min[t], max[t]) Wochen (+0x0D); schwere Art: mit random(0, 2 · (5 − Level) + 10 − min[t] / 4)
    ///   = 0 für immer (0xFF).</item>
    /// <item>Status verletzt (+0x09 | 2), Art (+0x17), nicht eingesetzt (+0x0A = 0).</item>
    /// </list>
    /// [ORIGINAL] Datei 0x05B1A schreibt die Art in den Kaderplatz (+0x17, <see cref="Player.InjuryKind"/>) und die Restdauer in Wochen nach +0x0D (<see cref="Player.InjuredGames"/>,
    /// trotz des Namens Wochen: Heilung je 7. Tag, <see cref="IsHealingDay"/>). Die Form ist die des Pools (+0x17,
    /// <see cref="Player.PoolForm"/>), nicht die des Kaderplatzes (A066, vorher sank die angezeigte Form).
    /// </summary>
    /// <param name="difficulty">„5 − Level“ des Managers (DGROUP 0xED8).</param>
    /// <returns>Gezogene Art 0 … 27.</returns>
    internal static int Inflict(Player player, bool inMatch, int difficulty, RandomSource random)
    {
        var poolForm = player.PoolForm ?? player.Form;
        if (poolForm > 20)
            player.SetPoolForm(poolForm - OriginalMatch.Rnd(random, 10, 15));
        int kind;
        do
            kind = OriginalMatch.Rnd(random, 0, 27 - 6 * (inMatch ? 1 : 0));
        while (OriginalMatch.Rnd(random, 0, 15) > Weight[kind]);
        var (min, max) = Weeks[kind];
        var weeks = OriginalMatch.Rnd(random, min, max);
        if (Serious.Contains(kind) && OriginalMatch.Rnd(random, 0, 2 * difficulty + 10 - min / 4) == 0)
            weeks = Permanent;
        player.SetInjuredGames(weeks);
        player.SetInjuryKind(kind); // [ORIGINAL] Datei 0x05B1A: Art in +0x17
        return kind;
    }

    /// <summary>
    /// Heilung. [ORIGINAL] Datei 0x7C12 aus dem Tageslauf 0x07169 für die Kaderplätze der Manager und ihre Marktplätze:
    /// verletzt (+0x09 &amp; 2), nicht 0xFF und nicht 0 → + 0x0D − 1, wenn (Tageszähler 0x3B7 − [0x6AF]) durch 7 teilbar
    /// ist; danach Status frei, wenn +0x0D = 0. [ORIGINAL] [0x6AF] = 0 (DGROUP-Startwert, kein Schreiber; siehe
    /// <see cref="DayCounter"/>), <paramref name="dayCounter"/> ist also der Zähler 0x3B7 selbst (NT4-01/-03).
    /// [APPROX] Alle Spieler des Spielstands (im Remake verletzen sich nur Spieler der Manager).
    /// </summary>
    public static bool IsHealingDay(int dayCounter) => dayCounter % 7 == 0;

    /// <returns>Ist der Spieler jetzt geheilt?</returns>
    internal static bool Heal(Player player)
    {
        if (player.InjuredGames is not (> 0 and < Permanent))
            return false;
        player.SetInjuredGames(player.InjuredGames - 1);
        return player.InjuredGames == 0;
    }

    /// <summary>
    /// Aufstellung nach Verletzung oder Heilung außerhalb der Spiele. [ORIGINAL] Nach jeder Heilung (0x7C77) sowie täglich
    /// für Verletzte und Gesperrte (0x7621) ruft das Original 0x426BC (Stub 0x14B7:0x4D): ist die Einstellung DGROUP 0x375 +
    /// 2 · Manager gesetzt, stellt es die Kaderplätze des Managers neu auf (+0x0A, +0x15 über 0x42838;
    /// <see cref="Club.ApplyAutoLineup"/>, <see cref="AutoLineupRule"/>). Ohne die Einstellung nimmt das Remake Verletzte
    /// heraus und lässt die Lücke wie das Original ([ORIGINAL] 0x426BC endet sofort, Datei 0x426C4–0x426E4). Eingesetzt (+0x0A) und die
    /// Grenze von 22: <see cref="Club.RefillLineup"/>. Nach einem Spiel: <see cref="AfterMatch"/>.
    /// </summary>
    internal static void RefillLineup(Club club) => club.RefillLineup();

    /// <summary>
    /// Aufstellung eines Managervereins nach seinem Spiel (Taktik-Befund DGROUP 375h, <c>docs/archiv/analyse/re-runde-14.md</c>).
    /// [ORIGINAL] Vor den Spielen des Tages sichert der Tageslauf die Einstellung „automatisch aufstellen“ und schaltet sie
    /// ab (Datei 0x54FCE–0x54FE8: 0x376 + 2 · m := 0x375 + 2 · m, 0x375 + 2 · m := 0, für alle Manager und den Bundestrainer
    /// mit Verein, vor den Spieltagen 0x35EA4/0x35E4C). Die Verletzung im Spiel (Szene 0x53C57, Ereignis 4 → 0x5411E:
    /// 0x05B1A, ohne Live-Anzeige Datei 0x54197–0x5419D) ruft zwar 0x426BC, das wegen 0x375 = 0 nichts tut. Nach den Spielen
    /// holt der Tageslauf die Einstellung zurück und stellt neu auf (Datei 0x54D8C–0x54D9E, 0x552F9–0x5530B: 0x375 := 0x376,
    /// dann 0x426BC) – auch ohne Verletzung. Mit der Einstellung stellt das Remake daher nach jedem Spiel ganz neu auf
    /// (<see cref="Club.ApplyAutoLineup"/>); ohne sie nur nach einer Verletzung wie <see cref="RefillLineup"/>.
    /// [ORIGINAL] Das Remake stellt direkt nach dem Spiel des Vereins statt nach allen Spielen des Tages auf; gleichwertig, weil
    /// ein Verein je Tag nur ein Spiel hat und die Regel <see cref="AutoLineupRule"/> ohne Zufall arbeitet. Das Remake führt
    /// nur das gesicherte Byte 0x376 (<see cref="Manager.AutoLineupEnabled"/>): Im Original wird es nach den Managerzügen aus 0x375 geschrieben (Datei
    /// 0x54FDC) und steht nur während der Spiele anders; dort liest und schreibt das Remake die Einstellung nicht (<see cref="Club.ClickPlayerInMatch"/>). Beim Laden gilt es dagegen (Datei 0x54D84: FILE24 0x375 = 0, 0x376 = 1 → FILE25 an);
    /// der Import liest deshalb 0x376 (<c>OriginalImport.ApplyTactics</c>, HOK 0x00844).
    /// Mit Live-Anzeige ruft das Original statt 0x426BC das Fenster 0x5434C (Datei 0x5416D–0x54192; <see cref="OriginalMinutes.Injuries"/>).
    /// </summary>
    internal static void AfterMatch(Club club, bool injured)
    {
        if (club.AutoLineupEnabled || injured)
            club.RefillLineup();
    }
}

public static partial class OriginalMinutes
{
    /// <summary>[ORIGINAL] 0x38C3F: unter 4 eingesetzten Spielern der Aufstellung (0x120:0x66 Modus 1) keine Verletzung.</summary>
    public const int MinimumLineupForInjuries = 4;

    /// <summary>[ORIGINAL] 0x54215: Torschütze erst ab 4 eingesetzten Spielern der Aufstellung (0x120:0x66 Modus 1 &gt; 3).</summary>
    public const int MinimumLineupForScorers = 4;

    /// <summary>[ORIGINAL] 0x388A1: höchstens 250 Züge in 0x386D1.</summary>
    public const int MaxScorerDraws = 250;

    /// <summary>[ABWEICHUNG] Schutz gegen eine Endlosschleife der Vorlagenwahl (das Original wiederholt ohne Grenze).</summary>
    public const int MaxAssistDraws = 1000;

    /// <summary>Eingesetzte Spieler mit Platz in der Aufstellung (0x120:0x66 Modus 1: +0x0A ≠ 0 und +0x15 ≠ 0).</summary>
    public static int LineupPlayers(LiveSquad squad) => squad.Players.Count(p => p.Dressed && p.Position != 0);

    /// <summary>
    /// Prüft 0x38B8F in dieser Minute die Managersätze? [ORIGINAL] 0x38B8F überspringt jeden Satz mit DGROUP 0xA729 + m = 0 (Datei
    /// 0x38BC3–0x38BCD). Nach Minute 60 eines K.-o.-Termins löscht 0x32AA3 alle sechs Merker (Datei 0x32AB6–0x32AC9) und setzt sie nur
    /// in der Zeile des DEB-Pokals wieder, für Paarungen mit Gleichstand und zum Zusehen markiertem Verein (Datei 0x32BD1–0x32C69). In
    /// der Verlängerung von Play-off und WM-Endrunde (Datei 0x32C7F–0x32DDD) verletzt sich also niemand, und es wird nicht gezogen
    /// (Mitschnitt <c>file80-weltkugel/mitschnitt/tag06</c>, Minuten 61 und 62 des deutschen Spiels).
    /// </summary>
    internal static bool InjuriesPossible(MatchRules rules, int minute) =>
        minute <= 60 || (rules.ManagerMatch && !rules.WorldCup && !rules.Playoff);

    /// <summary>
    /// Verletzungen im Spiel. [ORIGINAL] Datei 0x38B8F, je Minute einer Managerpaarung vor den Torchancen (0x37F06), wenn
    /// einer der beiden Vereine einen Manager hat:
    /// <list type="number">
    /// <item>Feldspieler beider Vereine neu zählen (0x38A36, Datei 0x38BA9–0x38BBA; <see cref="MatchEngine.RecountSkaters"/>,
    ///   nur Managervereine).</item>
    /// <item>Manager m = 0 … Zahl der Manager − 1 (Satz aktiv, DGROUP 0xA729 + m) und der Bundestrainer (5, nur mit Verein
    ///   DGROUP 0x9EDA ≤ 0x3F, Datei 0x38BE3–0x38BF0: im Amt das Land 54, sonst 0xFD), dessen Verein spielt, in dieser
    ///   Reihenfolge (A424, vorher hier als „nie mit dem Nationalteam“ gelesen).</item>
    /// <item>Managerwert des Managers am Zug (DGROUP 0x974B + 0x1AF · [0xA70E]) = 100 oder weniger als 4 eingesetzte Spieler
    ///   der Aufstellung → Ende der Funktion (auch für die übrigen Manager). [ORIGINAL] A071: [0xA70E] ist der Merker des
    ///   Spieltagsablaufs (<see cref="LiveTeam.TurnManager"/>, <see cref="TurnManagerRegister"/>), nicht der jeweilige Manager;
    ///   ohne Merker (Aufbauten ohne <see cref="MatchEngine.BeginMatch"/>) der eigene Wert.</item>
    /// <item>random(0, 20 · clamp(60 − M, 0, 40) + 200 · (5 − Level) + 200) = 0 (M = Managerwert des Managers, Schalter
    ///   DGROUP 0x4E80 [ORIGINAL] immer aus: ohne Schreiber, Startwert 0, Datei 0x16DD0 + 0x4E80; Leser Datei 0x3797F) → Spieler 0x378C5 (<see cref="PenalizedPlayer"/>; keiner → nächster Manager).</item>
    /// <item>Ereignis 4 (0x130:0x7F = 0x53C57 → 0x5411E): Verletzung 0x05B1A mit Schalter Spiel
    ///   (<see cref="PlayerInjuries.Inflict"/>), der Spieler geht vom Eis (+0x0A = 0).</item>
    /// <item>Mit Live-Anzeige (DGROUP 0x5A56 ≠ 0) öffnet das Original die Aufstellung des verletzten Managers (Datei 0x5416D–0x54192 →
    ///   0x5434C, Modus 1) und zählt danach dessen Feldspieler neu (0x38A36, Datei 0x543D8), noch vor den Torchancen 0x9F5C dieser Minute.
    ///   Ohne Live-Anzeige bleibt die Zählung vom Anfang der Minute stehen (Datei 0x54197–0x5419D). Mitschnitt FILE84 TAG02, Startuhr
    ///   16:37:00, Nr 27911–27925: Heim in Unterzahl, Verletzung beim Gast, danach vier gegen vier (Torbudget 3 : 1 nicht geviertelt).
    ///   Der Live-Bildschirm öffnet sie an dieser Stelle über <see cref="LiveDisplay.InjuryHalt"/> (<c>LiveRun.Injury</c>); ohne ihn
    ///   rechnet der Spielkern wie nach dem Verlassen ohne Änderung.</item>
    /// <item>Versicherte Spieler (+0x30/+0x32 ≠ 0, Datei 0x38D46–0x38D4E): sofort die Leistung 0x07089 mit Meldung an den Manager m
    ///   (Datei 0x38D3B–0x38D75; <see cref="LiveTeam.PayInsurance"/>).</item>
    /// </list>
    /// </summary>
    internal static void Injuries(LiveTeam home, LiveTeam away, int minute, MatchReport report, RandomSource random)
    {
        MatchEngine.RecountSkaters(home);
        MatchEngine.RecountSkaters(away);
        var teams = new List<(LiveTeam Team, int Side)>();
        if (home.InjuryManager is not null)
            teams.Add((home, 0));
        if (away.InjuryManager is not null)
            teams.Add((away, 1));
        foreach (var (team, side) in teams.OrderBy(t => t.Team.InjuryManager))
        {
            var squad = team.PenaltyPlayers!; // A840: ohne Reihe der Kader der Strafen (Vereinsfeld 0x16)
            var turn = team.TurnManager;
            var gate = turn is null ? team.ManagerValue : turn.ManagerValue(turn.Manager);
            if (gate == 100 || LineupPlayers(squad) < MinimumLineupForInjuries)
                return;
            var v = Math.Clamp(60 - team.ManagerValue, 0, 40);
            if (OriginalMatch.Rnd(random, 0, 20 * v + 200 * squad.Difficulty + 200) != 0)
                continue;
            var player = PenalizedPlayer(team, random);
            if (player is null)
                continue;
            PlayerInjuries.Inflict(player.Player, inMatch: true, squad.Difficulty, random);
            player.Dressed = false;
            team.DropInjuredFromDressed?.Invoke();
            // [ORIGINAL] Reporter-Meldung (Datei 0x54141–0x5416A) vor der Aufstellung: Das Ereignis steht beim Halt schon im Bericht.
            report.WritableEvents.Add(new MatchEvent(minute, side, MatchEventKind.Injury, Player: player.Player));
            // [ORIGINAL] Mit Live-Anzeige öffnet sich die Aufstellung (Datei 0x5416D–0x54192 → 0x5434C, Modus 1); die Rückkehr zählt die
            // Feldspieler neu (0x38A36, Datei 0x543D8), erst danach zahlt die Versicherung (Datei 0x38D6A). Das Verlassen der Aufstellung
            // schreibt die Vereinsfelder neu (0x952C, Datei 0x4151A), auch ohne Änderung.
            if (turn is { LiveDisplay: true })
            {
                Display?.InjuryHalt?.Invoke(team, player.Player);
                MatchEngine.OnLineupLeftInMatch(team);
            }
            team.PayInsurance?.Invoke(player.Player);
            // A071: [ORIGINAL] ohne Live-Anzeige setzt die Verletzung [0xA70E] = m (Datei 0x54197–0x5419A).
            if (turn is not null && !turn.LiveDisplay)
                turn.Manager = team.InjuryManager!.Value;
        }
    }

    /// <summary>
    /// Torschütze und Vorlage eines Abschlusses einer gemanagten Mannschaft. [ORIGINAL] Datei 0xAB47–0xAB90: in der
    /// Managerpaarung ruft jeder Abschluss (auch ohne Tor; nicht der Abbruch in der Verlängerung 0xA64E) die Szene
    /// 0x14E1:0x7F (0x53C57) mit Art 1 = Tor bzw. 0 = kein Tor; ohne Torszenen (DGROUP 0x226 = 0)
    /// direkt 0x541D9(Verein, Art, 0): Manager des Vereins (erster Satz mit diesem Verein, auch der Bundestrainer
    /// mit dem Nationalteam), mehr als 3 eingesetzte Spieler der Aufstellung → Schütze 0x386D1(m, 0, Art), Vorlage
    /// 0x386D1(m, 1, 1) bis ungleich dem Schützen. Nur bei einem Tor zählen Vorlage (Spielerfeld 0x1F) und Tor (Spielerfeld
    /// 0x1B in Wettbewerb 0, Kaderplatz +0x22/+0x03 je Wettbewerb DGROUP 0xD0BF).
    /// [ORIGINAL] Mit höchstens drei Eingesetzten wählt es niemanden (Datei 0x54217); ein Tor zählt trotzdem, auf dem Kaderplatz des
    /// zuletzt gewählten Schützen [0xE2A7] (<see cref="ScorerRegister"/>) und ohne Vorlage. Bei Live-Anzeige (mit Dauer-Eisfeld ist sie aus) kehrt die
    /// Szene ohne einen einzigen Eingesetzten vorher zurück (Datei 0x53D73–0x53D89).
    /// </summary>
    /// <param name="listed">Steht der Verein in der Reihenliste DGROUP 0x233 (0x52B91, <see cref="ScorerIndex"/>)? Ohne Angabe wie
    /// in den Minuten: mit <see cref="LiveTeam.Squad"/>.</param>
    /// <returns>Schütze und Vorlage oder null (kein Kader, niemand gewählt).</returns>
    internal static (LivePlayer Scorer, LivePlayer? Assist)? ScoringPlayers(LiveTeam team, bool goal, RandomSource random, bool? listed = null)
    {
        if (team.PenaltyPlayers is not { } squad)
            return null;
        var onIce = listed ?? team.Squad is not null;
        var count = LineupPlayers(squad);
        if (count < MinimumLineupForScorers)
        {
            return goal && team.Scorers is { } last && last.Slot < squad.Players.Count && (count > 0 || Display is not { Running: true })
                ? (squad.Players[last.Slot], null)
                : null;
        }
        var scorer = ScorerIndex(team, squad, assist: false, formula: goal, random, onIce);
        int assist;
        var tries = 0;
        do
            assist = ScorerIndex(team, squad, assist: true, formula: true, random, onIce);
        while (assist == scorer && ++tries < MaxAssistDraws);
        if (team.Scorers is { } register)
            (register.Slot, register.AssistSlot) = (scorer, assist); // [ORIGINAL] [0xE2A7], [0xE2A6] (Datei 0x5422C, 0x5423F)
        return (squad.Players[scorer], squad.Players[assist]);
    }

    /// <summary>
    /// Spielerwahl 0x386D1(Manager, Vorlage v, Schalter s). [ORIGINAL] Datei 0x386D1–0x388F5:
    /// <list type="number">
    /// <item>n = belegte Kaderplätze − 1 (0x120:0x66 Modus 0); höchstens 250 Züge Platz random(0, n).</item>
    /// <item>Nur Feldspieler (Rollenwert ≠ 0), eingesetzt (+0x0A); steht der Verein in der Reihenliste (0x52B91, Datei 0x387C2,
    ///   <paramref name="onIce"/>), auch in der Reihe ihres Teils auf dem Eis ((+0x15 &amp; 0x7F) − 1 = Vereinsfeld 0x2E + 2 · Sturm).
    ///   Ohne Reihe kommt jeder Eingesetzte in Frage, auch ein Reservist.</item>
    /// <item>Gewicht w = Technik · 3 / (5 − 3v) + Kondition / 5 + Form / 5 (mit v oder s, sonst random(120, 170))
    ///   + Gruppe (0x238:0, Rollenwert / 25 ≤ 2) · (72 − 17v) + Tore (+0x03) · 46 + 700 im Sturm (+0x15 Bit 7);
    ///   gewählt, wenn random(0, 3000) &lt; w.</item>
    /// <item>Ohne Treffer der erste Feldspieler unter den Plätzen 0 … n − 1 (sonst n).</item>
    /// </list>
    /// [ORIGINAL] Tore (+0x03) = Ligatore der Saison (<see cref="Player.Goals"/> ohne Pokal und Europapokal) samt den Toren dieses
    /// Spiels, wenn es in der Liga zählt; Zähler je Wettbewerb DGROUP 0xD0BF (A135).
    /// </summary>
    internal static int ScorerIndex(LiveTeam team, LiveSquad squad, bool assist, bool formula, RandomSource random, bool onIce = true)
    {
        var n = squad.Players.Count - 1;
        var v = assist ? 1 : 0;
        for (var tries = 0; tries < MaxScorerDraws; tries++)
        {
            var index = OriginalMatch.Rnd(random, 0, n);
            var p = squad.Players[index];
            if (p.Goalie || !p.Dressed || (onIce && p.Line != team.Line(p.Part)))
                continue;
            var player = p.Player;
            var weight = assist || formula
                ? player.Technique * 3 / (5 - 3 * v) + player.Condition / 5 + player.Form / 5
                : OriginalMatch.Rnd(random, 120, 170);
            weight += TrainingRules.Group(player.Role) * (72 - 17 * v);
            // [ORIGINAL] Datei 0x3886C: Kaderplatz +0x03 = Ligatore der Saison (Platz 0x5DC3 + 0x618 · m + 0x34 · i, ohne
            // Versatz des Wettbewerbs); Tore im Spiel wachsen nur im Liga-Zähler mit (Mitschnitt FILE52 Tag 8, Nr 25062: nach
            // einem Pokaltor an Tag 5 kein Treffer bei random(0, 3000) = 1128).
            var leagueGoals = player.Goals - player.CupGoals - player.EuropeGoals
                + (squad.Slot == CompetitionSlot.League ? p.MatchGoals : 0);
            weight += leagueGoals * 46;
            if (p.Part == 1)
                weight += 700;
            if (OriginalMatch.Rnd(random, 0, 3000) < weight)
                return index;
        }
        for (var i = 0; i < n; i++)
            if (!squad.Players[i].Goalie)
                return i;
        return n;
    }
}
