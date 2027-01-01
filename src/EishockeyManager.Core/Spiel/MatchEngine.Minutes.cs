namespace EishockeyManager.Core;

/// <summary>Minutenrechnung des Originals: Abschluss, Strafbank, Strafen, Ablauf je Minute.</summary>
public static partial class OriginalMinutes
{
    /// <summary>[ORIGINAL] Datei 0xA6DA/0xA78F: ab 29 bzw. 59 (mit Penaltymarke +30) Toren zählt kein Treffer mehr.</summary>
    private static bool GoalCap(int score) => score == 29 || score >= 59;

    /// <summary>
    /// Abschluss einer Torchance. [ORIGINAL] Datei 0xA484–0xA839:
    /// <list type="number">
    /// <item>Schwäche w = 1, wenn lrandom(550, 850) größer ist als die Summe der vier Stärken (beide Mannschaften in Modus 0
    ///   und 2, 0x368B1), sonst 0.</item>
    /// <item>Verlängerung (Minute &gt; 60): kein Tor, wenn das Heimergebnis kleiner als 10 ist (die Marke der Spiele in der
    ///   Verlängerung, siehe <c>docs/spielberechnung.md</c> §4).</item>
    /// <item>Heim schießt: lrandom(0, 2w + 4) ≤ 1 → kein Tor. Gast schießt: lrandom(0, 3·WM + 2w + 1) ≤ WM → kein Tor.</item>
    /// <item>d = (Angriff Schütze (Modus 2) − Abwehr Gegner (Modus 0)) / 3. d ≥ 0: Tor, wenn lrandom(0, d/4 + w + 2) ≠ 0.
    ///   d &lt; 0: Tor, wenn lrandom(0, −d/4 + 1) = 0 oder danach lrandom(0, 6 − w) = 0.</item>
    /// <item>Hat der Gegner <see cref="LiveTeam.OpenNet"/>, ist jeder Abschluss ein Tor (auch nach Nein).</item>
    /// </list>
    /// </summary>
    internal static bool Shot(int homeDefensive, int homeOffensive, int awayDefensive, int awayOffensive, bool awayShoots,
        int homeScore, int awayScore, int minute, bool worldCup, bool defenderOpenNet, RandomSource random)
    {
        var wm = worldCup ? 1 : 0;
        var sum = homeDefensive + awayOffensive + awayDefensive + homeOffensive;
        var weak = OriginalMatch.LRnd(random, 550, 850) > sum ? 1 : 0;
        if (minute > 60 && homeScore < 10)
            return false;
        var goal = false;
        if (!awayShoots)
        {
            if (!GoalCap(homeScore) && OriginalMatch.LRnd(random, 0, 2 * weak + 4) > 1)
                goal = Finish((homeOffensive - awayDefensive) / 3, weak, random);
        }
        else if (!GoalCap(awayScore) && OriginalMatch.LRnd(random, 0, 3 * wm + 2 * weak + 1) > wm)
        {
            goal = Finish((awayOffensive - homeDefensive) / 3, weak, random);
        }
        return goal || defenderOpenNet;
    }

    private static bool Finish(int d, int weak, RandomSource random)
    {
        if (d >= 0)
            return OriginalMatch.LRnd(random, 0, (d >> 2) + weak + 2) != 0;
        return OriginalMatch.LRnd(random, 0, -d / 4 + 1) == 0 || OriginalMatch.LRnd(random, 0, 6 - weak) == 0;
    }

    /// <summary>
    /// Strafwurf einer Mannschaft in einer Minute. [ORIGINAL] Datei 0x35818–0x35CBD für Vereine ohne Manager:
    /// <list type="number">
    /// <item>Strafbank herunterzählen (<see cref="PenaltyBox.Tick"/>); sind danach beide Plätze belegt, keine Strafe.</item>
    /// <item>Strafe nach <see cref="OriginalMatch.PenaltyMinutes"/> (5 Minuten nur auf Platz 0), Feldspieler − 1.</item>
    /// <item>Mit 1/4 (lrandom(0, 3) = 0, nur auf Platz 0 und nicht im Folgeaufruf) gleich danach ein Wurf für den Gegner –
    ///   der zählt dessen Strafbank ein zweites Mal herunter (übernommen).</item>
    /// </list>
    /// Managervereine: [ORIGINAL] mit weniger als 8 Eingesetzten der Aufstellung (0x120:0x66 Modus 1) keine Strafe, der Zug findet
    /// trotzdem statt (<see cref="LiveTeam.TooFewForPenalty"/>). Einsatz + Managerwert − 20 (<see cref="LiveTeam.PenaltyManagerValue"/>,
    /// Datei 0x35873–0x358B4); Spieler aus 0x378C5 (<see cref="PenalizedPlayer"/>), Spielstrecke §13.
    /// </summary>
    /// <returns>Minuten der eigenen Strafe (0, 2 oder 5).</returns>
    internal static int Penalty(LiveTeam club, LiveTeam opponent, int side, int minute, bool chained, List<MatchEvent> events, RandomSource random)
    {
        var count = club.Box.Tick();
        if (count >= 2)
            return 0;
        var effort = club.Managed ? club.Effort + club.PenaltyManagerValue - 20 : club.Effort;
        var minutes = OriginalMatch.PenaltyMinutes(effort, count == 0, random);
        if (minutes == 0 || club.TooFewForPenalty)
            return 0;
        // A071: [ORIGINAL] Datei 0x35ABC–0x35AC6: [0xA70E] = Vereinsfeld 0x16 des bestraften Vereins (− 1 bei einem Manager).
        if (club.TurnManager is { } turn)
            turn.Manager = club.ManagerSlot ?? 0;
        club.Box.Add(count, minutes == 5 ? 13 : 2);
        club.PenaltyMinutes += minutes;
        var chain = !chained && OriginalMatch.LRnd(random, 0, 3) == 0 && count == 0;
        // [ORIGINAL] 0x35A26–0x35B22: Über-/Unterzahl zählen, vor der Spielerwahl (docs/spielberechnung.md §18).
        var counted = CountPowerPlayStart(club, opponent);
        LivePlayer? player = null;
        if (club.PenaltyPlayers is not null)
        {
            // [ORIGINAL] 0x35B26–0x35C17: Spieler 0x378C5; keiner (100) → 0x35B33 `cmp [bp-0x1],0x64` → 0x3583B: Rückgabe 0
            // ohne Anzeige (0x130:0x48 an 0x35C73) und ohne Kettenstrafe. Strafbank, Feldspieler und
            // Strafminuten des Vereins sind da schon gesetzt (0x35941–0x35986). Ein Torhüter bleibt auf dem Eis und bekommt
            // keine Strafe angerechnet; ein Feldspieler geht vom Eis (+0x0A = 0) bis zum Freiwerden.
            player = PenalizedPlayer(club, random);
            if (player is null)
                return 0;
            if (!player.Goalie)
            {
                player.Dressed = false;
                player.PenaltyMinutes = minutes; // A808: [ORIGINAL] +0x0D = Strafcode & 7 (Datei 0x35C07–0x35C0C)
                club.Box.Occupants[count] = player;
                club.Box.Record?.Enter(count);
            }
        }
        events.Add(new MatchEvent(minute, side, MatchEventKind.Penalty, minutes,
            player is { Goalie: false } ? player.Player : null));
        // [ORIGINAL] Reporter 0x52520 (Datei 0x35C1C–0x35C73) zieht den Strafgrund vor dem Kettenzug.
        PenaltyReason(club, opponent, side, minute, minutes, random);
        // [ORIGINAL] 0x35C7B–0x35CB2: bleibt die Kettenstrafe aus (Rückgabe 0), wird der zuletzt gezählte Wert zurückgenommen.
        if (chain && Penalty(opponent, club, 1 - side, minute, chained: true, events, random) == 0 && counted is { } last)
            CountPowerPlay(last.Team, last.Counter, -1);
        return minutes;
    }

    /// <summary>
    /// Ein ganzes Spiel Minute für Minute (Paarung ohne Manager). [ORIGINAL] Ablauf 0x36B5D/0x37A62 (Liga 0x37DCF–0x380A4):
    /// drittelweise 1–20, 21–40, 41–60; je Minute Torchancen 0x9F5C, Abschluss je Chance (Heim zuerst), dann Strafen für
    /// Heim und Gast (außer in Minute 60 und 70). Bei <see cref="MatchRules.KnockOut"/> und Gleichstand Verlängerung 61–65
    /// und 66–70.
    /// [ORIGINAL] 0x36B5D ruft 0x37A62(61–65) und (66–70) (Datei 0x37176–0x37295); das erste Tor der Verlängerung beendet die
    /// Paarung sofort (<see cref="PlayMinute"/>, Datei 0x383DF; <see cref="MatchReport.DecidedInOvertime"/>). Die Ergebnismarken
    /// (+ 30) des Originals bildet <see cref="CupMatch.FromReport"/> aus <see cref="MatchReport.Overtime"/> (C07, A098:
    /// Verlängerungstor eine, Penaltyschießen zwei).
    /// </summary>
    internal static MatchReport Play(LiveTeam home, LiveTeam away, MatchRules rules, RandomSource random)
    {
        MinuteLoopCalls++;
        var report = new MatchReport();
        PlayPeriod(home, away, rules, 1, 20, report, random);
        PlayPeriod(home, away, rules, 21, 40, report, random);
        PlayPeriod(home, away, rules, 41, 60, report, random);
        if (rules.KnockOut && report.HomeGoals == report.AwayGoals)
        {
            report.Overtime = true;
            PlayPeriod(home, away, rules, 61, 65, report, random);
            PlayPeriod(home, away, rules, 66, 70, report, random);
        }
        report.HomePenaltyMinutes = home.PenaltyMinutes;
        report.AwayPenaltyMinutes = away.PenaltyMinutes;
        return report;
    }

    private static void PlayPeriod(LiveTeam home, LiveTeam away, MatchRules rules, int from, int to, MatchReport report, RandomSource random)
    {
        if (from != 1)
        {
            // [ORIGINAL] 0x37A86: in jeder Drittelpause (auch vor der Verlängerung) 0x84D7(1).
            RecoverEnergy(home);
            RecoverEnergy(away);
        }
        using var scope = Draws.Scope("Minutenschleife");
        WarmUp(from, random);
        for (var minute = from; minute <= to; minute++)
            PlayMinute(home, away, rules, minute, to, report, random);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x37A8C–0x37A92: vor der Minutenschleife eines Drittels mit Anfang unter 60 (also vor Minute 1, 21 und
    /// 41, nicht vor der Verlängerung) Aufwärmen 0x25AF9 (<see cref="OriginalRandom.WarmUp"/>) – einmal je Aufruf von 0x37A62,
    /// also einmal für alle Paarungen des Termins. Nur mit den Original-Strömen (nicht mit vorgegebenen Zügen in Tests).
    /// </summary>
    internal static void WarmUp(int periodStart, RandomSource random)
    {
        if (periodStart < 60 && random is OriginalRandom streams)
            streams.WarmUp();
    }

    /// <summary>Eine Spielminute einer Paarung ohne Manager (Reihenfolge der Züge wie im Original).</summary>
    internal static void PlayMinute(LiveTeam home, LiveTeam away, MatchRules rules, int minute, int periodEnd, MatchReport report, RandomSource random)
    {
        // [ORIGINAL] Datei 0x38206: eine in der Verlängerung entschiedene Paarung (Heimbyte 0x5A) rechnet keine Minute mehr.
        if (report.DecidedInOvertime)
            return;
        // [ORIGINAL] 0x37ECF–0x37F06: hat einer der Vereine einen Manager (Vereinsfeld 0x16, nicht die Reihenliste – A840),
        // vor den Torchancen Verletzungen 0x38B8F.
        if (home.Managed || away.Managed)
        {
            if (InjuriesPossible(rules, minute))
                Injuries(home, away, minute, report, random);
            else
            {
                MatchEngine.RecountSkaters(home); // 0x38A36 am Anfang von 0x38B8F (Datei 0x38BA9–0x38BBA) läuft immer
                MatchEngine.RecountSkaters(away);
            }
        }
        var h = Strengths(home, away, minute);
        var a = Strengths(away, home, minute);
        var flags = OriginalMatch.MinuteChances(
            new MatchSide(h.Normal, home.Box.Skaters, home.AttackLevel, home.GoaliePulled),
            new MatchSide(a.Normal, away.Box.Skaters, away.AttackLevel, away.GoaliePulled),
            minute, periodEnd, rules.WorldCup, rules.Playoff, random);
        // Verlängerung: Heimergebnis mit Marke ≥ 10 (siehe Shot).
        var mark = minute > 60 ? 30 : 0;
        // [ORIGINAL] 0x37E2D/0x37E62: Spielstand einmal je Minute in lokale Variablen ([bp-0xd]/[bp-0xe]); die Tore dieser
        // Minute ändern sie nicht, 0x80CB und 0x939A bekommen den Stand davor.
        var (homeBefore, awayBefore) = (report.HomeGoals, report.AwayGoals);
        if ((flags & 1) != 0)
            Score(home, away, 0, h, a, minute, rules, report, mark, random);
        if ((flags & 2) != 0)
            Score(home, away, 1, h, a, minute, rules, report, mark, random);
        if (minute > 60 && (report.HomeGoals != homeBefore || report.AwayGoals != awayBefore))
        {
            // [ORIGINAL] Datei 0x383DF–0x38418 (Pokalzeilen der Minutenschleife 0x37A62): ein Tor in der Verlängerung entscheidet
            // sofort. 0x36AAA trägt das Ergebnis in die Liste DGROUP 0xA918/0xA928 ein (Heim + 30, die eine Marke des
            // Verlängerungstors) und setzt das Heimbyte auf 0x5A; der Rest der Minute (Energie, Reihen, Strafen) entfällt, die
            // folgenden Minuten überspringen die Paarung (Datei 0x38206), 0x369C7 schreibt nach der Schleife das Ergebnis aus
            // der Liste zurück. Mitschnitt FILE52 Tag 6: Tor in Minute 61 (Nr 25071–25073), danach keine Strafwürfe und keine
            // Minute 62 dieser Paarung. Treffen beide in derselben Minute, gilt nur das Gasttor ([bp-0x4] = 2:
            // Heim + 0, Gast + 1, Datei 0x383EB–0x38402). [ORIGINAL] Das Heimtor bleibt dabei als Ereignis mit Schütze und Vorlage
            // stehen: Die Zeile ruft 0xA484 für Heim und Gast nacheinander ohne Bedingung (Datei 0x38376, 0x383CF), und 0xA484 zählt
            // Schütze, Vorlage und Gegentor schon beim Tor (0x541D9, 0xA3F7); nur der Endstand aus 0x36AAA lässt es weg.
            if (report.HomeGoals != homeBefore && report.AwayGoals != awayBefore)
                report.HomeGoals = homeBefore;
            report.DecidedInOvertime = true;
            return;
        }
        if (rules.League)
        {
            CountGoalieMinute(home);
            CountGoalieMinute(away);
        }
        var (x, y, sx, sy) = (home, away, 0, 1);
        if (rules.ManagerMatch)
        {
            // [ORIGINAL] 0x37F9B–0x38073, nur Managerpaarungen: Energie (0x87F7), Seiten zufällig tauschen (random(0, 1)),
            // ungerade Minute Modus/Torhüter der Computer (0x80CB), Reihenwechsel (0x8EF2), gerade Minute Taktik (0x939A).
            DrainEnergy(home, random);
            DrainEnergy(away, random);
            if (OriginalMatch.Rnd(random, 0, 1) != 0)
                (x, y, sx, sy) = (away, home, 1, 0);
            var gx = sx == 0 ? homeBefore : awayBefore;
            var gy = sx == 0 ? awayBefore : homeBefore;
            if (minute % 2 != 0)
                ComputerLineModes(x, y, gx, gy, minute, sx == 0 ? h.Normal : a.Normal, sx == 0 ? a.Normal : h.Normal);
            ChangeLines(x, y);
            ChangeLines(y, x);
            if (minute % 2 == 0)
            {
                FollowTactics(x, gx - gy);
                FollowTactics(y, gy - gx);
            }
        }
        if (minute != 60 && minute != 70)
        {
            Penalty(x, y, sx, minute, chained: false, report.WritableEvents, random);
            Penalty(y, x, sy, minute, chained: false, report.WritableEvents, random);
        }
    }

    /// <summary>
    /// Einsatz und Angriff nach dem Spielstand (nur mit <see cref="LiveTeam.Tactics"/>, siehe dort). [ORIGINAL] 0x939A,
    /// gerade Minuten der Managerpaarung für beide Vereine: Grundwert + Zuschlag des Spielstands, dazu bei einer
    /// Energie der Reihen auf dem Eis ((Abwehr + Sturm) / 2) unter 50 deren Differenz zu 50; begrenzt auf 0 … 100. Bei
    /// „MANUELL“ schreibt das Original keinen Einsatz (Datei 0x9516: DGROUP 0xA6FA + Manager = 2) und keinen Angriff
    /// (Datei 0x94E2: DGROUP 0xA706 + Manager ≥ 2); es bleibt der Wert vor dem Spiel. „AUTOM.“: <see cref="Tactics.FollowedEffort"/>.
    /// </summary>
    internal static void FollowTactics(LiveTeam team, int goalDifference)
    {
        if (team.Tactics is not { } tactics)
            return;
        if (tactics.EffortMode != TacticMode.Manual)
        {
            var effort = tactics.FollowedEffort(team.TacticsBlock, goalDifference, team.TacticsStrength, team.TacticsOpponentStrength);
            var energy = (team.LineEnergy(0, team.DefenseLine) + team.LineEnergy(1, team.AttackLine)) >> 1;
            if (energy < 50)
                effort += energy - 50;
            team.Effort = Math.Clamp(effort, 0, 100);
        }
        if (tactics.AttackMode != TacticMode.Manual)
            team.AttackLevel = tactics.FollowedAttack(team.TacticsBlock, goalDifference, team.TacticsStrength, team.TacticsOpponentStrength);
    }

    /// <summary>
    /// Minute des Torhüters. [ORIGINAL] 0x874D für Heim und Gast nach den Abschlüssen jeder Ligaminute (Datei 0x37F87–0x37F93, nicht in
    /// den Pokalzeilen): jeder eingesetzte (+0x0A), aufgestellte (+0x15 ≠ 0) Torhüter des Managervereins bekommt Spielerfeld 0x1F + 1
    /// (Datei 0x87B3–0x87E8). Nach einem Wechsel oder einer Verletzung zählt also der, der gerade spielt; ohne Torhüter keiner.
    /// </summary>
    internal static void CountGoalieMinute(LiveTeam team)
    {
        if (team.PenaltyPlayers is not { } squad)
            return;
        foreach (var p in squad.Players)
            if (p.Goalie && p.Dressed && p.Position != 0)
                p.GoalieMinutes++;
    }

    /// <summary>
    /// Gegentor beim Torhüter auf dem Eis. [ORIGINAL] 0xA3F7 (Datei 0xA9A5–0xA9D3, je Tor gegen einen Verein mit Manager), nur im
    /// Ligaspiel (Datei 0xA3FD–0xA402): jeder eingesetzte, aufgestellte Torhüter Kaderplatz +0x03 + 1, solange das Byte unter 0xFF
    /// steht (Datei 0xA447–0xA476).
    /// </summary>
    internal static void CountGoalAgainst(LiveTeam team)
    {
        if (team.PenaltyPlayers is not { } squad)
            return;
        foreach (var p in squad.Players)
            if (p.Goalie && p.Dressed && p.Position != 0 && p.Player.GoalsAgainst + p.GoalsAgainst < byte.MaxValue)
                p.GoalsAgainst++;
    }

    private static void Score(LiveTeam home, LiveTeam away, int side, (int Normal, int Defensive, int Offensive) h,
        (int Normal, int Defensive, int Offensive) a, int minute, MatchRules rules, MatchReport report, int mark, RandomSource random)
    {
        var defender = side == 0 ? away : home;
        var shooter = side == 0 ? home : away;
        // [ORIGINAL] 0xA642–0xA650: Abbruch in der Verlängerung vor jeder Wertung (ohne Szene, siehe Shot).
        var aborted = minute > 60 && report.HomeGoals + mark < 10;
        // [ORIGINAL] 0xA491–0xA4BC: Feldspieler beider Vereine (Vereinsfeld 0x32) zu Beginn des Abschlusses.
        var (homeSkaters, awaySkaters) = (home.Box.Skaters, away.Box.Skaters);
        var goal = Shot(h.Defensive, h.Offensive, a.Defensive, a.Offensive, side == 1, report.HomeGoals + mark,
            report.AwayGoals + mark, minute, rules.WorldCup, defender.OpenNet, random);
        if (goal)
        {
            if (side == 0)
                report.HomeGoals++;
            else
                report.AwayGoals++;
            GoalScored(home, away, side, homeSkaters, awaySkaters);
            if (rules.League)
                CountGoalAgainst(defender);
        }
        // A1/A4: [ORIGINAL] Torszene 0x53C57 bei Paarung mit Anzeigereihe (Datei 0xAB47–0xAB90).
        if (!aborted)
            GoalScene(minute, side, goal, shooter, random);
        // A832: [ORIGINAL] Tormeldung der Paarung ohne Reihe (Datei 0xAB47–0xAB4B → 0xABB4).
        if (!aborted && goal)
            GoalNotice(minute, report.HomeGoals, report.AwayGoals);
        // [ORIGINAL] 0xAB47–0xAB90: in der Paarung mit Reihe nach jedem Abschluss Szene/Torschütze 0x541D9 (ScoringPlayers); ohne Reihe
        // (Datei 0xA9D6–0xAA04, [bp-9] = 0x1E) nur nach einem Tor eines Vereins mit Manager (Vereinsfeld 0x16 ≠ 0).
        var players = !aborted && (rules.ManagerMatch || (goal && shooter.Managed)) ? ScoringPlayers(shooter, goal, random) : null;
        if (rules.ManagerMatch && players is { Assist: { } named })
            NameChance(side, players.Value.Scorer.Player, named.Player); // A456: auch die vergebene Chance hat einen Schützen
        else if (rules.ManagerMatch && !aborted)
            NameLastScorers(side, shooter);
        if (!goal)
            return;
        // [ORIGINAL] Verein ohne eigenen Managersatz, aber mit Feld 965B + 0x14 eines freien Satzes: Tor auf dessen Platz [0xE2A7]
        // (Datei 0x5427E–0x54333, ScorerRegister).
        if (rules.ManagerMatch && !aborted && players is null && shooter.VacantRecord is { } vacant && shooter.Scorers is { } register)
            report.VacantGoals.Add(new VacantGoal(vacant, register.Slot));
        if (players is { } scoring)
            scoring.Scorer.MatchGoals++;
        report.WritableEvents.Add(new MatchEvent(minute, side, MatchEventKind.Goal, Player: players?.Scorer.Player,
            Assist: players?.Assist?.Player));
    }

    /// <summary>Testhaken: Zahl der Aufrufe des schnellen Wegs 0x3731F je Thread (kein Spielzustand, nicht gespeichert).</summary>
    [ThreadStatic]
    internal static int FastCupCalls;

    /// <summary>Testhaken: Zahl der Aufrufe der Minutenschleife <see cref="Play"/> je Thread (kein Spielzustand).</summary>
    [ThreadStatic]
    internal static int MinuteLoopCalls;

    /// <summary>
    /// Schneller Weg der Pokale ohne Manager und ohne Anzeige. [ORIGINAL] Datei 0x3731F–0x377A3:
    /// <list type="number">
    /// <item>s = Stärke (0x368B1, Gewichtung 1, Minute 0) + 6 für Vereine (Index &lt; 0x40), k = min(4, |s_H/3 − s_G/3|).</item>
    /// <item>Endstand (h, g) aus 0x9F5C(…, 0, 60) (<see cref="OriginalMatch.FullResult"/>).</item>
    /// <item>Glättung ohne WM: mit 1/4 – oder, wenn der Gast stärker ist, mit 2/3 – h −= lrandom(0, h); dann mit 1/4 – oder
    ///   bei stärkerem Gast mit 1/2 – g += lrandom(0, 4). In der WM statt dessen h −= lrandom(0, h), h += lrandom(0, h)
    ///   bzw. h += lrandom(0, h), h −= lrandom(0, h) (der Gast bleibt unverändert, übernommen).</item>
    /// <item>Ist lrandom(0, k) ≠ 0 und passt die Torreihenfolge nicht zur Stärke (h ≤ g bei stärkerem Heim, h ≥ g bei
    ///   stärkerem Gast), alles noch einmal ab Schritt 2.</item>
    /// <item>K.-o.-Gleichstand: random(0, 2) je Seite dazu, bis ungleich; Heim + 30 als Penaltymarke (hier
    ///   <c>Shootout</c>).</item>
    /// </list>
    /// Zusätzlich der Gleichstand vor dem Penaltyschießen.
    /// (A873), Play-offs (<paramref name="playoff"/> und <paramref name="knockOut"/>): [ORIGINAL] Nach dem Eintragen ruft
    /// 0x376E1 die Markierung 0x32AA3 über alle offenen Paarungen der Zeile 2 (Gleichstand → Heimbyte + 30, Datei 0x32C8E–0x32D84;
    /// Paarungen mit Ergebnisbyte &gt; 0x63 und die Aufstiegsrunde ausgenommen). Meldet sie eine, würfelt 0x376F0 für die eben
    /// gerechnete Paarung random(0, 2) je Seite dazu (Datei 0x376F0–0x377A3):
    /// <list type="bullet">
    /// <item>eigener Gleichstand: das eigene Heimbyte trägt schon die Marke, der Vergleich 0x37748 ist also nie gleich – genau ein
    ///   Wurf; bleibt es gleich (x = y), zählt der Gleichstand für den Gast (Datei 0x3166E <c>jnc</c>).</item>
    /// <item>sonst nur bei <paramref name="playoffExtraRoll"/>: eine noch nicht gerechnete Paarung des Termins steht auf 0:0 (Zeile 2
    ///   leer seit dem letzten Termin), also bei der ersten gerechneten Paarung eines Termins – dann wird bis ungleich gewürfelt
    ///   und die Zusatztore zählen zum Ergebnis (Wertung 0x315E9 nach Abzug der Marke).</item>
    /// </list>
    /// DEB-Pokal (<paramref name="debCup"/>, <c>docs/archiv/analyse/re-reste-23.md</c> §1): [ORIGINAL] 0x32AA3
    /// markiert auch die Zeile 0 (0x32AF4 <c>cmp byte [bp+0x6],0x1</c>; Gleichstand → Heimbyte + 30, Datei 0x32B9D–0x32BAA), der
    /// Vergleich 0x37748 ist also auch hier nie gleich – genau ein Wurf, der Gleichstand bleibt bei x = y stehen; die Wertung
    /// 0x34C76 (<c>cmp al,[bx+0x5c4c]; jnc</c>) zählt Heim ≥ Gast für den Heimverein (<see cref="CupMatch.FromReport"/>).
    /// Vorher würfelte das Remake im DEB-Pokal bis ungleich (A003). Europapokal und WM-Endrunde (Zeilen 2/3 in 0x32AA3 nicht
    /// gelesen) wie bisher: bis ungleich, eine Marke.
    /// Ungleiches Ergebnis im DEB-Pokal mit <paramref name="debExtraRoll"/> (<see cref="MatchEngine.DebCupExtraRoll"/>):
    /// [ORIGINAL] 0x32AA3 meldet auch eine noch offene Paarung des Termins (0:0 bzw. 30:0) als Gleichstand, 0x376F0 würfelt dann
    /// für die eben gerechnete Paarung bis Heim + x ≠ Gast + y (0x37724–0x37748, Heimbyte ohne Marke), 0x3775D setzt eine Marke;
    /// <c>Shootout</c> mit <c>Tie</c> = Heimtore und <c>AwayBeforeRoll</c> = Gasttore vor dem Wurf (<see cref="CupMatch.FromReport"/>:
    /// Endstand = Summe, eine Marke, Sieger nach der Summe 0x34C76). Bei eigenem Gleichstand gilt <c>AwayBeforeRoll</c> = <c>Tie</c>.
    /// WM-Endrunde mit <paramref name="worldCupExtraRoll"/> (<see cref="MatchEngine.WorldCupExtraRoll"/>): derselbe Zusatzwurf
    /// bis Heim + x ≠ Gast + y auch bei ungleichem Ergebnis.
    /// </summary>
    internal static (int Home, int Away, bool Shootout, int Tie, int AwayBeforeRoll) FastCupResultWithTie(MatchSide home,
        MatchSide away, bool homeIsClub, bool awayIsClub, bool worldCup, bool playoff, bool knockOut, RandomSource random,
        bool playoffExtraRoll = false, bool debCup = false, bool debExtraRoll = false, bool worldCupExtraRoll = false)
    {
        FastCupCalls++;
        var si = home.Strength + (homeIsClub ? 6 : 0);
        var di = away.Strength + (awayIsClub ? 6 : 0);
        var k = Math.Min(4, Math.Abs(si / 3 - di / 3));
        int h, g;
        while (true)
        {
            (h, g) = OriginalMatch.FullResult(home, away, worldCup, playoff, random);
            if (!worldCup)
            {
                if (OriginalMatch.LRnd(random, 0, 3) == 0 || (si < di && OriginalMatch.LRnd(random, 0, 2) != 0))
                    h -= OriginalMatch.LRnd(random, 0, h);
                if (OriginalMatch.LRnd(random, 0, 3) == 0 || (si < di && OriginalMatch.LRnd(random, 0, 1) != 0))
                    g += OriginalMatch.LRnd(random, 0, 4);
            }
            else
            {
                if (OriginalMatch.LRnd(random, 0, 3) == 0 || (si < di && OriginalMatch.LRnd(random, 0, 2) != 0))
                {
                    h -= OriginalMatch.LRnd(random, 0, h);
                    h += OriginalMatch.LRnd(random, 0, h);
                }
                if (OriginalMatch.LRnd(random, 0, 3) == 0 || (si > di && OriginalMatch.LRnd(random, 0, 1) != 0))
                {
                    h += OriginalMatch.LRnd(random, 0, h);
                    h -= OriginalMatch.LRnd(random, 0, h);
                }
            }
            if (OriginalMatch.LRnd(random, 0, k) == 0)
                break;
            if (h <= g && si > di)
                continue;
            if (h >= g && si < di)
                continue;
            break;
        }
        if (knockOut && playoff)
        {
            var ownTie = h == g;
            if (!ownTie && !playoffExtraRoll)
                return (h, g, false, 0, 0);
            int px, py;
            do
            {
                px = OriginalMatch.Rnd(random, 0, 2);
                py = OriginalMatch.Rnd(random, 0, 2);
            }
            while (!ownTie && h + px == g + py);
            return (h + px, g + py, ownTie, ownTie ? h : 0, ownTie ? g : 0);
        }
        if (!knockOut || (h != g && !(debCup && debExtraRoll) && !worldCupExtraRoll))
            return (h, g, false, 0, 0);
        int x, y;
        do
        {
            x = OriginalMatch.Rnd(random, 0, 2);
            y = OriginalMatch.Rnd(random, 0, 2);
        }
        // [ORIGINAL] DEB-Pokal, eigener Gleichstand: ein Wurf, das Heimbyte trägt die Marke aus 0x32B9D; ungleiches
        // Ergebnis mit Zusatzwurf: Heimbyte ohne Marke, 0x37748 schleift bis Heim + x ≠ Gast + y.
        while (h + x == g + y && !(debCup && h == g));
        return (h + x, g + y, true, h, g);
    }

    /// <summary>
    /// Stärken einer Mannschaft in dieser Minute: Gewichtung 1 (Torchancen 0x9F5C), 0 (Abwehr) und 2 (Angriff) für den
    /// Abschluss 0xA484 – alle aus denselben Reihenwerten (0xA484 ruft 0x368B1 mit „neu“ = 0, also aus dem Puffer).
    /// </summary>
    internal static (int Normal, int Defensive, int Offensive) Strengths(LiveTeam team, LiveTeam opponent, int minute)
    {
        var advantage = team.Box.Skaters - opponent.Box.Skaters;
        PartValues defense, attack;
        if (team.Squad is { } squad)
        {
            // [ORIGINAL] 0x98F8: Managervereine bilden die Werte aus den Spielern der Reihen auf dem Eis.
            defense = MatchEngine.ManagedLineValues(squad, team.DefenseLine, 0, advantage, team.Effort, minute, inMatch: true,
                squad.NationalCoach);
            attack = MatchEngine.ManagedLineValues(squad, team.AttackLine, 1, advantage, team.Effort, minute, inMatch: true,
                squad.NationalCoach);
            team.OpenNet = !squad.HasGoalie;
        }
        else
        {
            defense = OriginalMatch.LineValues(team.Defense, team.DefenseLine, attack: false, advantage,
                team.LineEnergy(0, team.DefenseLine), team.Effort, inMatch: true);
            attack = OriginalMatch.LineValues(team.Attack, team.AttackLine, attack: true, advantage,
                team.LineEnergy(1, team.AttackLine), team.Effort, inMatch: true);
        }
        return (OriginalMatch.TeamStrength(defense, attack, 1, minute, team.ClubForm),
            OriginalMatch.TeamStrength(defense, attack, 0, minute, team.ClubForm),
            OriginalMatch.TeamStrength(defense, attack, 2, minute, team.ClubForm));
    }
}
