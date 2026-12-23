using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Wettbewerb eines Spiels für die Spielberechnung (Regeln und Zähler hängen davon ab).</summary>
public enum MatchCompetition
{
    League,
    Playoff,
    Relegation,
    DebCup,
    EuropeanCup,
    WorldCup,

    /// <summary>
    /// Länder-Freundschaftsspiel des Bundestrainers. [ORIGINAL] Datei 0x30365: Wettbewerbscode DGROUP 0xD0C2 = 0xD (0x30390),
    /// Spieltagsablauf 0x36B5D mit denselben Argumenten wie das WM-Gruppenspiel (Liste 3, Gruppenmaske 8, kein K.-o.;
    /// 0x30395–0x303A2 gegen 0x30F58–0x30F65), aber ohne WM-Merker DGROUP 0x12B (den setzen nur 0x30F4E/0x31012, Anfangswert 0).
    /// Es gelten also die Regeln ohne WM (Torbudget 0x9F5C, Abschluss 0xA484, schneller Weg 0x374EF). Code 0xD prüft keinen
    /// Anzeigeschalter (0x3702E–0x37085 → 0x3731F); weil der Bundestrainer (Manager 5, Verein DGROUP 0x9EDA) mitspielt, setzt
    /// 0x544C0 (aus 0x36F9C) seinen Satz aktiv (DGROUP 0xA729 + 5, Datei 0x545A6) und das Spiel läuft über den Merker
    /// 0x36FEA/0x37028 durch die Minutenschleife 0x37088.
    /// </summary>
    Friendly,
}

/// <summary>
/// Anschluss der Spielberechnung des Originals an die Vereine des Remakes.
/// Fundstellen: <c>docs/spielberechnung.md</c> §11.
/// </summary>
public static partial class MatchEngine
{
    /// <summary>
    /// [ORIGINAL] Energie der Reihen bei der Spielvorbereitung: Datei 0x85B4 setzt Vereinsfeld 0x1E = 0x5B, die Schleife
    /// 0x860B–0x8637 zählt danach einmal herunter (solange der alte Wert über 0x5B liegt) – also 0x5A. Auf die Technik
    /// wirkt sie mit Energie / 4 + 75 % (für 90 und 91 gleich).
    /// </summary>
    public const int PreparedEnergy = 0x5A;

    /// <summary>[ORIGINAL] Statistik nach dem Spieltag nur für Vereine mit Index &lt; 0x40 (Datei 0x52CF).</summary>
    public const int FirstForeignClub = 0x40;

    /// <summary>[ORIGINAL] Unter 8 fitten Spielern verhängt das Original gegen Managervereine keine Strafen (0x120:0x66).</summary>
    public const int MinimumFitForPenalties = 8;

    /// <summary>
    /// Spiel mit der Berechnung des Originals, Ereignissen und Spielerzählern.
    /// <list type="number">
    /// <item>[ORIGINAL] Spielwertung 0:2/2:0 ohne Berechnung bei nicht spielfähigem Managerverein (0x36DC5).</item>
    /// <item>[ORIGINAL] Spiele ohne Managerverein (Pokale, Play-offs, Aufstiegsrunde): schneller Weg 0x3731F
    ///   (<see cref="OriginalMinutes.FastCupResultWithTie"/>), wenn der Anzeigeschalter des Wettbewerbs aus ist (DGROUP 0x227–0x229
    ///   für DEB-Pokal, Europapokal und WM-Gruppe; Feld „Ergebnisse“ der Meldungsmatrix 0x21E/0x221/0x224 für Play-offs und
    ///   Aufstiegsrunde; die WM-Endrunde prüft keinen Schalter und nimmt immer den schnellen Weg;
    ///   <see cref="GameOptions.CupMatchUsesMinuteLoop"/>). Sonst Minute für Minute (<see cref="OriginalMinutes.Play"/>).</item>
    /// <item>Zähler der Spieler (<see cref="CreditPlayers"/>).</item>
    /// </list>
    /// Ein Unentschieden im K.-o.-Spiel nach Verlängerung bleibt im Bericht stehen; den Sieger des Penaltyschießens liefern
    /// beide Wege in <see cref="MatchReport.ShootoutHomeWins"/> (schneller Weg 0x376F0, Minutenweg 0x3901B,
    /// <see cref="OriginalMinutes.Shootout"/>); <see cref="KnockoutMatch.Play(GameState, int, Club, Club, MatchCompetition, RandomSource)"/>
    /// übernimmt ihn.
    /// </summary>
    public static MatchReport PlayWithEvents(GameState game, Club home, Club away, MatchCompetition competition,
        bool knockOut, RandomSource random)
    {
        // Vorbereitung und Abschluss gemeinsam mit dem Minutenschritt (MatchEngine.LiveStep.cs),
        // herausgelöst ohne Verhaltensänderung (gleiche Züge in gleicher Reihenfolge).
        if (PlayWithDriver(game, home, away, competition, knockOut, random) is { } live)
            return live; // Managerpaarung über den Live-Bildschirm (MatchEngine.LiveDriver.cs)
        var match = BeginMatch(game, home, away, competition, knockOut, random);
        if (match.Report is null)
            FinishMinuteLoop(match, PlayWithScoreboard(match.Row,
                () => OriginalMinutes.Play(match.HomeTeam, match.AwayTeam, match.Rules, random), game.Options, match.DayActive,
                NoticeTarget(match))); // A832: Tormeldung der Paarungen ohne Reihe (MatchEngine.Scoreboard.cs)
        return EndMatch(match);
    }

    /// <summary>
    /// Vorbereitete Paarung: Ergebnis der Vorbereitung von <see cref="PlayWithEvents"/> bis vor die
    /// Minutenschleife. <see cref="Report"/> ist bei Spielwertung und schnellem Weg schon gesetzt, sonst null.
    /// </summary>
    internal sealed class MatchSetup
    {
        public required GameState Game { get; init; }
        public required Club Home { get; init; }
        public required Club Away { get; init; }
        public required MatchCompetition Competition { get; init; }
        public required bool KnockOut { get; init; }
        public required RandomSource Random { get; init; }
        public LiveTeam HomeTeam { get; init; } = null!;
        public LiveTeam AwayTeam { get; init; } = null!;
        public MatchRules Rules { get; init; }
        public LiveScoreboardRow? Row { get; init; }

        /// <summary>
        /// Live-Anzeige am Spieltag (DGROUP 0x5A56). Beim Anlegen der Stand bis zu dieser Paarung; im Minutenschritt setzt
        /// <see cref="LiveMatchDay.Begin"/> nach der Vorbereitung aller Paarungen den Wert des ganzen Ablaufs.
        /// </summary>
        public bool DayActive { get; internal set; }

        public bool Forfeit { get; init; }
        public MatchReport? Report { get; internal set; }
    }

    /// <summary>
    /// Nimmt die Paarung den schnellen Pokalweg 0x3731F statt der Minutenschleife (ohne Spielwertung geprüft)? Gemeinsam für
    /// <see cref="BeginMatch"/> und die Termine mit mehreren Paarungen (<see cref="PlayDate"/>).
    /// Siehe die Fundstellen in <see cref="BeginMatch"/>.
    /// </summary>
    internal static bool FastCupPath(GameState game, Club home, Club away, MatchCompetition competition, bool knockOut)
    {
        var minuteLoop = competition == MatchCompetition.WorldCup && knockOut
            ? false
            : game.Options.CupMatchUsesMinuteLoop(competition);
        if (GameState.ManagerDayFlag)
            minuteLoop = true; // [ORIGINAL] Merker 0x36FEA: Managerverein spielt an diesem Tag → alle Paarungen Minute für Minute
        // [ORIGINAL] Der schnelle Pokalweg richtet sich nach dem Merker 0x36FEA (aus DGROUP 0xA729 + m, nur von 0x544C0 für den
        // Managerverein gesetzt; keine Reihenliste 0x233, siehe BeginMatch). IsManaged ist gleichwertig; je Tag statt je Paarung: A1015.
        return !IsManaged(game, home) && !IsManaged(game, away) && competition is MatchCompetition.DebCup
                or MatchCompetition.EuropeanCup or MatchCompetition.WorldCup or MatchCompetition.Playoff
                or MatchCompetition.Relegation or MatchCompetition.Friendly
            && !minuteLoop;
    }

    /// <summary>Gemeinsame Vorbereitung von <see cref="PlayWithEvents"/> und Minutenschritt (bis vor die Minutenschleife).</summary>
    internal static MatchSetup BeginMatch(GameState game, Club home, Club away, MatchCompetition competition, bool knockOut,
        RandomSource random)
    {
        EnsureTeamValues(game);
        // A838: [ORIGINAL] 0x84D7(0) zu Spieltagsbeginn (Datei 0x36C4F) vor der Vorbereitung 0x8365 (Datei 0x36D12, auch vor
        // der Spielwertung 0x544C0): Abwehrreihe 2 nach einem Spielende ohne Torhüter (Squad.Tactics.GoaliePulled.cs).
        FieldTactics(game, home).StartMatchAfterPulledGoalie();
        FieldTactics(game, away).StartMatchAfterPulledGoalie();
        if (home.ForfeitsMatch || away.ForfeitsMatch)
        {
            TrackPenaltyBox(home, null); // A808: Spielwertung ohne Strafbank
            TrackPenaltyBox(away, null);
            game.PrepareForfeitGate(home, away, competition); // A913: [ORIGINAL] 0x544C0 bis zum nicht spielfähigen Manager (MatchGate.cs)
            var forfeit = game.HomeForfeits(home, away) // A191: Manager in Indexreihenfolge (0x544C0)
                ? new MatchReport { HomeGoals = 0, AwayGoals = 2, Forfeit = true }
                : new MatchReport { HomeGoals = 2, AwayGoals = 0, Forfeit = true };
            return new MatchSetup
            {
                Game = game, Home = home, Away = away, Competition = competition, KnockOut = knockOut, Random = random,
                Forfeit = true, Report = forfeit,
            };
        }
        var homeManaged = IsManaged(game, home);
        var awayManaged = IsManaged(game, away);
        // [ORIGINAL] Anzeigereihe aus der Spielabrechnung 0x544C0 (nach der Spielwertung, vor dem Spiel).
        game.PrepareMatchGate(home, away, competition); // [ORIGINAL] Zuschauer aus 0x544C0 vor dem Spiel (MatchGate.cs)
        var scoreboardRow = ScoreboardRow(game, home, away, competition);
        // A837/A840: [ORIGINAL] Managerpaarung = Paarung steht in der Reihenliste DGROUP 0x233
        // (0x52B91, Datei 0x37E7B Liga bzw. 0x38277 Pokal: Merker [bp-0xF] je Minute; 0x977F Datei 0x097E6). Die Reihe hängt
        // 0x544C0 an, wenn Heim- oder Gastverein zum Zusehen markiert ist (LiveScoreboard); beide Vereine der Paarung stehen
        // dann in der Liste. Vereinsfeld 0x16 (IsManaged) entscheidet nur Verletzungen (0x37ECF), Strafspieler (0x35AB8) und
        // den schnellen Pokalweg unten.
        var managerMatch = scoreboardRow is not null;
        var rules = new MatchRules(
            WorldCup: competition == MatchCompetition.WorldCup, // [ORIGINAL] DGROUP 0x12B nur in der WM (A008: nicht im Freundschaftsspiel)
            Playoff: competition is MatchCompetition.Playoff or MatchCompetition.Relegation,
            KnockOut: knockOut,
            ManagerMatch: managerMatch);
        var homeTeam = LiveTeamOf(game, home, away, homeManaged, managerMatch);
        var awayTeam = LiveTeamOf(game, away, home, awayManaged, managerMatch);
        foreach (var squad in new[] { homeTeam.Squad, awayTeam.Squad })
            if (squad is not null)
                squad.Slot = CompetitionSlots.Of(competition); // Torzähler des Spiels (0x386D1 liest +0x03)
        TrackPenaltyBox(home, homeTeam); // A808: Strafbank-Stand für die Aufstellung im Spiel (MatchEngine.PenaltyBoxQuery.cs)
        TrackPenaltyBox(away, awayTeam);
        CountAtKickOff(game, home, homeTeam, competition); // S07: [ORIGINAL] Spiele vor den Minuten (MatchEngine.LiveCredit.cs)
        CountAtKickOff(game, away, awayTeam, competition);
        PrepareFromClubFields(game, home, away, homeTeam, awayTeam, homeManaged, awayManaged);
        // A071: Merker [0xA70E] des Spieltagsablaufs für die Minutenschleife (MatchEngine.TurnManager.cs).
        // A472: mit Dauer-Eisfeld ist 0x5A56 in den Minuten 0 (OriginalMinutes.PermanentRink).
        homeTeam.TurnManager = awayTeam.TurnManager = TurnManagerOf(game, competition,
            (game.LiveScoreboard?.Active ?? false) && !OriginalMinutes.PermanentRink(game.Options));
        MatchReport? report = null;
        // [ORIGINAL] Datei 0x3702E–0x37085: Pokalspiel mit eingeschaltetem Anzeigeschalter (DGROUP 0x227 DEB-Pokal, Code 6;
        // 0x228 Europapokal, Code 3/5; 0x229 WM-Gruppe, Code 8; GameOptions.CupMatchUsesMinuteLoop) läuft durch die
        // Minutenschleife 0x37088, sonst der schnelle Weg 0x3731F. Die WM-Endrunde (Code 10, 0x31017) prüft keinen Schalter
        // und nimmt ohne den Merker unten immer den schnellen Weg.
        // Play-offs/Aufstiegsrunde (Code 1) ebenso, Schalter = Feld „Ergebnisse“ der Meldungsmatrix (0x37058–0x37085).
        // [APPROX] Das Original entscheidet je Spieltag (Merker 0x36FEA „ein Managerverein spielt“, einmal je Tag in
        // GameState.ManagerDayFlag gebildet: dann laufen alle Paarungen des Spieltags durch die Minutenschleife; da 0x37028 vor
        // den Codeprüfungen liegt, auch die der WM-Endrunde, Mitschnitte file80-weltkugel/mitschnitt/tag05 und tag06), das Remake
        // je Paarung (Vorgabe); das Verhalten des Originals gibt es als Einstellung
        // GameOptions.ManagerDayMinuteLoop. Den WM-Schalter setzt im Bundestrainer-Abschnitt
        // die Ernennung (0x5541F/0x5545F, Sicherung 0x22C) und stellt das Saisonende zurück (0x5575A; GameState.Watch.cs, A541).
        LastRules = rules;
        if (FastCupPath(game, home, away, competition, knockOut))
        {
            var h = OriginalMinutes.Strengths(homeTeam, awayTeam, 0);
            var a = OriginalMinutes.Strengths(awayTeam, homeTeam, 0);
            var (hg, ag, shootout, tie, awayBefore) = OriginalMinutes.FastCupResultWithTie(
                new MatchSide(h.Normal, homeTeam.Box.Skaters, homeTeam.AttackLevel),
                new MatchSide(a.Normal, awayTeam.Box.Skaters, awayTeam.AttackLevel),
                home.Index < FirstForeignClub, away.Index < FirstForeignClub,
                rules.WorldCup, rules.Playoff, knockOut, random,
                playoffExtraRoll: competition == MatchCompetition.Playoff && knockOut && FirstPlayoffPairingOfDate(game, home, away),
                debCup: competition == MatchCompetition.DebCup,
                debExtraRoll: competition == MatchCompetition.DebCup && knockOut && DebCupExtraRoll(game, home, away),
                worldCupExtraRoll: competition == MatchCompetition.WorldCup && knockOut && WorldCupExtraRoll(game, home, away));
            report = new MatchReport { HomeGoals = hg, AwayGoals = ag, FastCupPath = true };
            if (shootout)
            {
                // [ORIGINAL] 0x376F0–0x377A3: random(0, 2) je Seite bis ungleich, Heim + 30 als Penaltymarke (Play-offs und
                // DEB-Pokal: ein Wurf, Gleichstand bleibt und zählt für den Gast bzw. im DEB-Pokal für den Heimverein).
                // DEB-Pokal mit offener Paarung dahinter: auch ein ungleiches Ergebnis
                // bekommt den Wurf (bis ungleich, eine Marke) – dann ist der Stand vor dem Wurf kein Gleichstand.
                // Der Bericht hält den Stand vor dem Wurf (Spielerzähler nur für echte Tore) und die Zusatztore getrennt; den
                // Endstand mit Marke bildet CupMatch.FromReport.
                report.ShootoutHomeWins = hg > ag;
                report.ShootoutGoals = (hg - tie, ag - awayBefore);
                report.HomeGoals = tie;
                report.AwayGoals = awayBefore;
            }
        }
        return new MatchSetup
        {
            Game = game, Home = home, Away = away, Competition = competition, KnockOut = knockOut, Random = random,
            HomeTeam = homeTeam, AwayTeam = awayTeam, Rules = rules, Row = scoreboardRow,
            DayActive = game.LiveScoreboard?.Active ?? false, Report = report,
        };
    }

    /// <summary>
    /// Spielvorbereitung 0x8365 (<see cref="PrepareMatch"/>) mit den Stärken, die das Original zu diesem Zeitpunkt liest (A080). [ORIGINAL] 0x977F bildet die Reihenwerte eines Managervereins (Vereinsfeld 0x16 ≠ 0) im Spiel nur
    /// dann aus den Spielern (0x98F8), wenn der Verein in der Liste DGROUP 0x233 steht (Datei 0x097DC–0x097F0, 0x52B91), sonst aus
    /// den Vereinsfeldern 0x18–0x1D (Datei 0x097F3–0x0984F). Der Spieltagsablauf 0x36B5D leert die Liste (Datei 0x36B8E–0x36BBF)
    /// und ruft 0x8365 für alle Paarungen (Datei 0x36D12/0x36D49), bevor der Live-Bildschirm 0x5353C sie in der Minutenschleife
    /// 0x37A62 füllt – die Vorbereitung vergleicht also die Stärke 0x368B1 aus den Vereinsfeldern, die 0x952C im Tageslauf vor den
    /// Spielen aus der Aufstellung schreibt (Datei 0x54FBF, <see cref="GameState.UpdateManagerTeamValues"/>). Beleg: Zeile der
    /// Automatik (Vereinsfelder 0x27–0x2B, 0x2D, 0x35–0x3A) von Managerverein und Gegner in FILE31, FILE66, FILE67, FILE61 und
    /// FILE73 (<c>TeamwertAufstellungTests</c>). Die Minutenrechnung nimmt danach wie bisher die Spieler (<see cref="LiveSquad"/>).
    /// Das Nationalteam des Bundestrainers bleibt wie bisher (<see cref="PrepareMatch"/> rechnet Länderspiele nicht).
    /// </summary>
    private static void PrepareFromClubFields(GameState game, Club home, Club away, LiveTeam homeTeam, LiveTeam awayTeam,
        bool homeManaged, bool awayManaged)
    {
        if (IsNation(home) || IsNation(away) || (homeTeam.Squad is null && awayTeam.Squad is null))
        {
            PrepareMatch(game, home, away, homeTeam, awayTeam);
            return;
        }
        // Same teams without the squads: 0x977F reads the club fields while DGROUP 0x233 is still empty.
        var homeFields = homeTeam.Squad is null ? homeTeam : LiveTeamOf(game, home, away, homeManaged, managerMatch: false);
        var awayFields = awayTeam.Squad is null ? awayTeam : LiveTeamOf(game, away, home, awayManaged, managerMatch: false);
        PrepareMatch(game, home, away, homeFields, awayFields);
        CopyPreparation(homeFields, homeTeam);
        CopyPreparation(awayFields, awayTeam);
    }

    private static void CopyPreparation(LiveTeam from, LiveTeam to)
    {
        if (ReferenceEquals(from, to))
            return;
        to.Effort = from.Effort;
        to.AttackLevel = from.AttackLevel;
        to.TacticsStrength = from.TacticsStrength;
        to.TacticsOpponentStrength = from.TacticsOpponentStrength;
    }

    /// <summary>Nach der Minutenschleife: Bericht übernehmen, bei Gleichstand im K.-o.-Spiel Penaltyschießen.</summary>
    internal static void FinishMinuteLoop(MatchSetup match, MatchReport report)
    {
        match.Report = report;
        if (match.KnockOut && report.HomeGoals == report.AwayGoals)
        {
            // [ORIGINAL] nach der Verlängerung noch unentschieden → Penaltyschießen 0x3901B (aus 0x32AA3).
            // A077: [ORIGINAL] Zuordnung der Zeilen DGROUP 0x5C4B + 32 · Zeile: 0x36B5D ruft
            // 0x32AA3 nur mit K.-o.-Merker (Argument 3, Datei 0x371F0) – erst ohne Schalter (Gleichstand + 30 markieren,
            // 0x37211), nach der Verlängerung 61–70 mit Schalter 1 (0x3728B → 0x32DE3–0x32DF5). Mit K.-o.-Merker rufen nur
            // DEB-Pokal (Maske 1 = Zeile 0, Datei 0x5504A/0x35E81), Play-offs (Maske 4 bzw. 0xC = Zeile 2, Datei
            // 0x31A28/0x31A3C/0x31ABC) und WM-Endrunde (Maske 8 = Zeile 3, Datei 0x3101C); Zeile 3 in Maske 0xC (Aufstiegsrunde)
            // überspringt 0x32D13–0x32D1F, Europapokal (0x314A4), WM-Gruppe (0x30F58) und Freundschaftsspiel (0x30395)
            // haben keinen K.-o.-Merker. Das ist genau knockOut des Remakes (Liga, Aufstiegsrunde, Gruppen: false).
            // [APPROX] Plätze mit Ergebnisbyte > 0x63 (DGROUP 0xD014/0xCCB2, Paarung ohne Spiel) führt das Remake nicht.
            // A101; A472/T7: Schüsse und Szenen für das eigene Eis des Penaltyschießens.
            var goals = OriginalMinutes.Shootout(match.Random, match.Home.WatchedLive || match.Away.WatchedLive, report,
                match.Game.Options);
            report.ShootoutGoals = goals;
            report.ShootoutHomeWins = goals.Home > goals.Away;
        }
    }

    /// <summary>
    /// Gemeinsamer Abschluss einer einzelnen Paarung: Vereinsfelder halten, Tagesform, Spielerzähler (Spielwertung ohne
    /// Vereinsfelder). Reihenfolge wie im Spieltag (<see cref="EndMatches"/>).
    /// </summary>
    internal static MatchReport EndMatch(MatchSetup match) => EndMatches([match])[0];

    /// <summary>
    /// Abschluss aller Paarungen eines Termins in ihrer Reihenfolge. [ORIGINAL] 0x36B5D rechnet nach der Minutenschleife je Liga
    /// (Ligen 0 → 2) erst die Tabelle aller Paarungen der Liga (0x50CB1 → 0x50283 → Tagesform 0x4F527, Zug Datei 0x4F564),
    /// danach die Statistik der Spieler dieser Paarungen (0x385E0 → 0x53C5 → 0x4DB6/0x5028); Mitschnitt FILE52 Tag 1
    /// (<c>mitschnitt/tag01/zuege-original.tsv.gz</c>: Nr 26605–26616 an 0x4F564, ab Nr 26617 an 0x04E6E/0x05112, je Liga
    /// wiederholt). Paarungen außerhalb der Liga schließen einzeln ab (Tagesform zieht dort nicht).
    /// </summary>
    internal static IReadOnlyList<MatchReport> EndMatches(IReadOnlyList<MatchSetup> matches)
    {
        var reports = new List<MatchReport>(matches.Count);
        foreach (var match in matches)
        {
            var report = match.Report ?? throw new InvalidOperationException("Paarung ist noch nicht fertig gerechnet.");
            if (!match.Forfeit)
            {
                KeepMatchFields(match.Game, match.Home, match.HomeTeam);
                KeepMatchFields(match.Game, match.Away, match.AwayTeam);
            }
            reports.Add(report);
        }
        for (var start = 0; start < matches.Count;)
        {
            var end = start + 1;
            if (matches[start].Competition == MatchCompetition.League)
            {
                while (end < matches.Count && matches[end].Competition == MatchCompetition.League
                       && matches[end].Home.League == matches[start].Home.League)
                    end++;
            }
            using (Draws.Scope("Tabelle"))
            {
                for (var i = start; i < end; i++)
                    AfterMatch(matches[i].Home, matches[i].Away, matches[i].Competition, reports[i], matches[i].Random);
            }
            using (Draws.Scope("Statistik"))
            {
                for (var i = start; i < end; i++)
                {
                    var m = matches[i];
                    CreditPlayers(m.Game, m.Home, m.Away, m.Competition, reports[i], m.Random, m.HomeTeam, m.AwayTeam);
                }
            }
            start = end;
        }
        // [ORIGINAL] Strafbank der Managervereine leeren (Datei 0x550A0, MatchEngine.PenaltyBoxDayEnd.cs).
        foreach (var match in matches.Where(m => !m.Forfeit))
        {
            EmptyManagerPenaltyBox(match.Game, match.Home, match.HomeTeam);
            EmptyManagerPenaltyBox(match.Game, match.Away, match.AwayTeam);
        }
        return reports;
    }

    /// <summary>
    /// Testhaken: Regeln des letzten <see cref="PlayWithEvents"/> je Thread (kein Spielzustand, nicht gespeichert). Nur für
    /// <c>EishockeyManager.Core.Tests</c> sichtbar (InternalsVisibleTo).
    /// </summary>
    [ThreadStatic]
    internal static MatchRules? LastRules;

    /// <summary>[ORIGINAL] Tabellenrechnung 0x50283 → 0x4F527: Tagesform beider Vereine nach einem Ligaspiel.</summary>
    private static void AfterMatch(Club home, Club away, MatchCompetition competition, MatchReport report, RandomSource random)
    {
        if (competition != MatchCompetition.League)
            return;
        UpdateDayForm(home, report.HomeGoals - report.AwayGoals, random);
        UpdateDayForm(away, report.AwayGoals - report.HomeGoals, random);
    }

    /// <summary>Hat der Verein einen (nicht entlassenen) Manager oder ist er das Team des Bundestrainers?</summary>
    public static bool IsManaged(GameState game, Club club) =>
        game.IsClubActivelyManaged(club.Index)
        || (club.Index is >= NationalTeams.First and <= NationalTeams.Last && game.NationalCoach?.Nation == club.Index);

    /// <summary>
    /// Mannschaft eines Vereins für die Minutenrechnung.
    /// <list type="bullet">
    /// <item>Teamwerte: Kondition und Technik je Teil aus den Vereinsfeldern 0x18–0x1B (<see cref="ClubFieldValues"/>).
    ///   [ORIGINAL] Der Lader 0x2EF1B setzt sie beim Programmstart aus den Stärkebytes der Datenbank
    ///   (v − random(0, v/10) + random(0, v/10), <see cref="LoadTeamValues(GameState)"/>), danach wandern sie
    ///   (<see cref="DriftTeamValues"/>). [ORIGINAL] A836: der Sturm aus Byte 1 (weicht nur bei den Europapokal-Gegnern ab; im
    ///   Lader als Abweichung von Byte 0 gezogen, <see cref="LoadTeamValues(IEnumerable{Club}, RandomSource, IReadOnlyDictionary{int, int})"/>).</item>
    /// <item>Form 0x1C/0x1D: [ORIGINAL] random(45, 55), Europapokal-Gegner (Index &gt; 64) 5 weniger, aus dem Lader.
    ///   Tagesform 0x17: [ORIGINAL] random(47, 53) aus dem Lader, nach Ligaspielen nachgeführt (<see cref="UpdateDayForm"/>).</item>
    /// <item>Einsatz 0x26 und Angriff 0x2C: hier vorläufig Automatik bzw. eigene Taktik beim Stand 0:0 gegen den Teamwert;
    /// die Spielvorbereitung 0x8365 (<see cref="PrepareMatch"/>) setzt sie in <see cref="PlayWithEvents"/> wie im
    ///   Original. In Managerpaarungen führt der Minutenablauf sie nach dem Spielstand nach.</item>
    /// <item>Energie 0x1E = <see cref="PreparedEnergy"/>. Reihe 0 bleibt auf dem Eis: [ORIGINAL] für Paarungen ohne
    ///   Manager; in Managerpaarungen Energie und Reihenwechsel je Minute (0x87F7, 0x8EF2, <c>docs/spielberechnung.md</c> §13).</item>
    /// <item>Managervereine: [ORIGINAL] Vereinsfelder 0x18–0x1D aus der Aufstellung (0x952C, A080) – sie gelten, solange der
    ///   Verein nicht in der Liste DGROUP 0x233 steht, also in der Spielvorbereitung (<see cref="PrepareFromClubFields"/>). In der
    ///   Managerpaarung Reihenwerte aus den eingesetzten Spielern (<see cref="LiveSquad"/>, <see cref="ManagedLineValues"/>,
    ///   0x98F8); Strafen mit dem Managerwert des nächsten Managersatzes (0x35890, <see cref="ManagedTeamValues"/>).
    ///   [ORIGINAL] A837: Managerpaarung nur mit Reihe (Verein zum Zusehen markiert, Liste 0x233, 0x52B91; <paramref name="managerMatch"/>)
    ///   – ohne sie spielt der Managerverein die Minuten mit den Vereinsfeldern (0x977F, Datei 0x097E6–0x0984F), ohne
    ///   Taktik je Minute; Strafen und Verletzungen wählen dann ihre Spieler aus dem ganzen Kader
    ///   (<see cref="LiveTeam.PenaltySquad"/>, 0x378C5 Datei 0x379A3).</item>
    /// <item>Nationalteams (Vereinsplätze 52–63 ohne Kader, auch das Land des Bundestrainers): [ORIGINAL] eigene Teamwerte,
    ///   beim Bundestrainer Kader, Taktik und Strafspieler – <see cref="NationalLiveTeam"/>.</item>
    /// </list>
    /// </summary>
    public static LiveTeam LiveTeamOf(GameState game, Club club, Club opponent, bool managed, bool managerMatch)
    {
        if (IsNation(club))
        {
            var nation = NationalLiveTeam(game, club.Index, game.NationalMatchStrength(club.Index),
                IsNation(opponent) ? game.NationalMatchStrength(opponent.Index) : TeamValue(game, opponent), managerMatch);
            // A912: [ORIGINAL] Vereinsfeld 0x16 des Bundestrainer-Landes = 6 (A084); Strafe (Datei 0x35ABC–0x35AC6) und
            // Energieschritt (Datei 0x08834/0x08A3E) setzen [0xA70E] = 0x16 − 1 = 5 (a912_verletzungsmerker.py, Abschnitt 1).
            if (game.NationalCoach is { } coach && coach.Nation == club.Index)
                nation.ManagerSlot = NationalCoach.ManagerRecord;
            nation.Scorers = game.ScorerRegister;
            return nation;
        }
        var value = TeamValue(game, club);
        var opponentValue = TeamValue(game, opponent);
        var loaded = TeamValuesOf(club);
        // A080: [ORIGINAL] Vereinsfelder 0x18–0x1D für alle Vereine. Bei Managervereinen schreibt sie 0x952C aus der Aufstellung
        // (Datei 0x09721–0x09771, im Tageslauf vor den Spielen Datei 0x54FBF, GameState.UpdateManagerTeamValues); 0x977F liest
        // sie, solange der Verein nicht in der Liste DGROUP 0x233 steht (Datei 0x097F3–0x0984F), sonst die Spieler (0x98F8,
        // LiveSquad). Die Tagesform 0x17 gilt für alle Vereine.
        // [ORIGINAL] Der Lader begrenzt nicht (Byte bis v + v/10, also bis 101); begrenzt wird erst in 0x977F
        // (OriginalMatch.LineValues). Untergrenze: Streuung ≥ −v/10, also nie negativ.
        var (defense, attack) = ClubFieldValues(club);
        var manager = game.ActiveManagers.FirstOrDefault(m => m.ClubIndex == club.Index);
        LiveSquad? squad = null;
        var penaltyValue = 20;
        var ownValue = 20;
        int? injuryManager = null;
        if (managed && manager is not null && club.Players.Count > 0)
        {
            squad = LiveSquad.Create(club, TrainingRules.LevelValue(manager.Level), club.Tactics, MinuteCountersOf(manager)); // A549
            // Eigener Managerwert und Managersatz für die Verletzungen 0x38B8F ([ORIGINAL] aus demselben Stand wie
            // der Wert der Strafen; 0x974B nur von 0x952C im Tageslauf, Datei 0x54F9C–0x54FBF).
            ownValue = ManagedTeamValues(squad, nineOrMore: !game.IsShortHanded(club)).ManagerValue;
            injuryManager = game.Managers.ToList().IndexOf(manager);
            // [ORIGINAL] Strafen lesen den Managerwert über Vereinsfeld 0x16 = Manager + 1 (Datei 0x35890), also den Satz
            // des nächsten Managers (übernommen). [ORIGINAL] A082: Ohne nächsten Manager 0 – der nicht belegte Satz behält
            // DGROUP 0x974B + 0x1AF · m = 0 über alle Spieltage (FILE03/05/31/32/36/41, Manager 1–5; re-runde-14.md).
            // [ORIGINAL] Gelesen wird der gespeicherte Wert DGROUP 0x974B, den nur 0x952C schreibt – mit Schalter 1
            // im Tageslauf 0x54C9F für jeden Manager vor den Spielen des Tages (0x54F9C–0x54FBF), bei weniger als neun
            // aufgestellten und eingesetzten Spielern 100 (0x9698–0x96A8). [ORIGINAL] Das Remake rechnet ihn hier aus
            // demselben Stand: zwischen Tageslauf und Spiel ändert sich die Aufstellung nicht (wie bei
            // GameState.MarkShortHandedClubs); weniger als neun = GameState.IsShortHanded.
            var index = game.Managers.ToList().IndexOf(manager);
            var next = index + 1 < game.Managers.Count ? game.Managers[index + 1] : null;
            penaltyValue = next is not null && game.Clubs.FirstOrDefault(c => c.Index == next.ClubIndex) is { Players.Count: > 0 } nextClub
                ? ManagedTeamValues(LiveSquad.Create(nextClub, 0, null), nineOrMore: !game.IsShortHanded(nextClub)).ManagerValue
                : 0;
        }
        var fewFit = managed && club.Players.Count > 0 && club.Players.Count(p => p.Available) < MinimumFitForPenalties;
        var team = new LiveTeam
        {
            Defense = defense,
            Attack = attack,
            ClubForm = loaded.DayForm,
            // A553: [ORIGINAL] Vereine beginnen mit den Feldern 0x26/0x2C aus dem Vorspiel bzw. vom Verlassen des Taktikbildschirms
            // (GameState.OnTacticsLeft); 0x8365 überschreibt 0x26 nur ohne Manager oder bei „AUTOM.“, 0x2C nie (PrepareMatch).
            Effort = IsNation(club) ? club.Tactics.EffectiveEffort(0, 0, value, opponentValue) : club.Tactics.MatchEffort,
            AttackLevel = IsNation(club) ? club.Tactics.EffectiveAttack(0, 0, value, opponentValue) : club.Tactics.MatchAttack,
            Energy = PreparedEnergy,
            // [ORIGINAL] Die Spielvorbereitung 0x84D7 lässt die Reihen 0x2E/0x30 aus dem Vorspiel stehen (Datei 0x84EB–0x857D,
            // nur die Minuten 0x2F/0x31 auf 0); Squad.Tactics.Lines.cs. A838: 0x2C Bit 3 (Torhüter draußen am Ende des
            // Vorspiels) setzt vorher Abwehrreihe 2 (BeginMatch, Squad.Tactics.GoaliePulled.csb).
            DefenseLine = club.Tactics.MatchDefenseLine,
            AttackLine = club.Tactics.MatchAttackLine,
            Tactics = managerMatch ? club.Tactics : null,
            Managed = managed,
            LineChange = managed ? club.Tactics.LineChange : null,
            Squad = managerMatch ? squad : null,
            PenaltySquad = managerMatch ? null : squad, // A837: [ORIGINAL] 0x378C5 für Vereinsfeld 0x16 ≠ 0 auch ohne Reihe
            PenaltyManagerValue = penaltyValue,
            TacticsStrength = value,
            TacticsOpponentStrength = opponentValue,
            FewFitPlayers = fewFit,
            // A840: [ORIGINAL] Verletzungen 0x38B8F für jeden Verein mit Vereinsfeld 0x16 ≠ 0 (Datei 0x37ECF–0x37F06), der Merker
            // [bp-0xF] geht als Argument mit, 0x38B8F liest ihn nicht.
            InjuryManager = squad is not null ? injuryManager : null,
            ManagerValue = ownValue,
            ManagerSlot = managed && manager is not null ? game.Managers.ToList().IndexOf(manager) : null, // A071: 0x16 − 1
            // [ORIGINAL] Zähler des Managers (Vereinsfeld 0x16 = Manager + 1 → DGROUP 0x97D2 + 0x1AF · Manager).
            PowerPlayCounts = managed ? manager?.PowerPlayCounts : null,
            Scorers = game.ScorerRegister,
            VacantRecord = managerMatch ? game.VacantScorerRecord(club) : null,
        };
        // A089/A070: [ORIGINAL] 0x35691 zählt beim Freiwerden neu (0x38A36); nur Managervereine (siehe Methode).
        team.Box.Released = () => RecountSkaters(team);
        if (team.ManagerSlot is { } record and < OriginalImport.MarketRecord)
            team.Box.Record = PenaltyBoxRecord.Of(game, record); // DGROUP 0xD095 (GameState.PenaltyBoxResidue.cs)
        return team;
    }

    /// <summary>Vereinsplatz eines Nationalteams ohne eigenen Kader (Spielpartner aus <see cref="GameState.RatedNation"/>).</summary>
    private static bool IsNation(Club club) =>
        club.Index is >= NationalTeams.First and <= NationalTeams.Last && club.Players.Count == 0;

    /// <summary>
    /// Teamwert eines Vereins (Maßstab der Vereinsfelder 0x18–0x1B, also der Datenbankstärke).
    /// <list type="bullet">
    /// <item>Computervereine (auch Nationalteams aus <c>RatedNation</c> und Europapokal-Gegner): [ORIGINAL] nur die
    ///   Datenbankstärke – 0x977F liest die Vereinsfelder, das Original führt für Computervereine keine Spieler (Datei
    ///   0x9C63 ff., docs/spielberechnung.md §7); die Felder wandern über 0x9D1B/0x58DC (<see cref="DriftTeamValues"/>,
    /// Streuung in <see cref="ClubFieldValues"/>). A174: Die Aufstellung des Remakes verschiebt diese Stärke nicht.</item>
    /// <item>Managervereine (<see cref="IsManaged"/>): <see cref="ManagedClubValue"/> – Vereinsfelder aus der Aufstellung.</item>
    /// </list>
    /// </summary>
    public static int TeamValue(GameState game, Club club) =>
        IsManaged(game, club) ? ManagedClubValue(club) : ComputerTeamValue(club);

    /// <summary>Teamwert eines Computervereins: Datenbankstärke, begrenzt auf 0 … 100 (siehe <see cref="TeamValue(GameState, Club)"/>).</summary>
    public static int ComputerTeamValue(Club club) => Math.Clamp(club.Strength, 0, 100);

    /// <summary>
    /// Teamwert eines Managervereins (A544): aus den Vereinsfeldern 0x18–0x1B, die 0x952C aus der
    /// Aufstellung schreibt (<see cref="TeamStrength.FieldValue"/>, dort Fundstellen und die Näherung der einen Zahl). Vorher
    /// Datenbankstärke plus Veränderung der Aufstellung nach einer eigenen Gewichtung; die Datenbankstärke geht bei
    /// Managervereinen nicht mehr ein (im Original spielt sie für sie keine Rolle, <c>docs/spielberechnung.md</c> §14).
    /// </summary>
    public static int ManagedClubValue(Club club) =>
        club.Players.Count == 0
            ? ComputerTeamValue(club) // Vereinsplatz ohne Kader (Land des Bundestrainers, IsManaged): wie bisher
            : TeamStrength.FieldValue(club);

    /// <summary>
    /// Zähler der Spieler nach einem Spiel.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Nur Vereine mit Index &lt; 0x40 (keine Europapokal-Gegner; Nationalteams spielen ohne Kader).</item>
    /// <item>Vereine ohne Manager: [ORIGINAL] 0x5028 aus dem Endstand (Tore, Vorlagen, Spiele), in der Liga Torhüter
    ///   0x4DB6 (<see cref="MatchStatistics"/>); keine Strafen je Spieler. Gilt auch für eine Spielwertung 0:2 (das
    ///   Original wertet das gespeicherte Ergebnis).</item>
    /// <item>Managervereine: Spiele + 1 für die Aufstellung; Torhüter der Aufstellung bekommt die Gegentore (nur Liga)
    ///   ([ORIGINAL] 0xA3F7: Torhüter auf dem Eis) und die Spielminuten 60/70 ([ORIGINAL] 0x874D zählt je Minute).
    ///   [ORIGINAL] Torschütze und Vorlage aus 0x541D9/0x386D1 im Spiel (<see cref="OriginalMinutes.ScoringPlayers"/>);
    ///   die Strafe bekommt der Spieler aus 0x378C5 (Managerverein und Nationalteam des Bundestrainers).
    ///   Bei einer Spielwertung zählt hier nichts; Spiele und Belastung der Manager mit kleinerem Index als der nicht spielfähige
    ///   zählt die Vorbereitung (<c>GameState.PrepareForfeitGate</c>, A961).</item>
    /// </list>
    /// </summary>
    /// <param name="homeTeam">Spielkader des Spiels (A677: Kennzeichen „hat gespielt“, <see cref="LivePlayer.Played"/>); ohne
    /// ihn zählt die Aufstellung am Spielende.</param>
    /// <param name="awayTeam">wie <paramref name="homeTeam"/>.</param>
    public static void CreditPlayers(GameState game, Club home, Club away, MatchCompetition competition, MatchReport report, RandomSource random,
        LiveTeam? homeTeam = null, LiveTeam? awayTeam = null)
    {
        Credit(game, home, report.HomeGoals, report.AwayGoals, 0, competition, report, random, homeTeam);
        Credit(game, away, report.AwayGoals, report.HomeGoals, 1, competition, report, random, awayTeam);
        foreach (var goal in report.VacantGoals)
            game.CountVacantGoal(goal, CompetitionSlots.Of(competition)); // [ORIGINAL] Datei 0x542AC–0x54333 (ScorerRegister)
    }

    private static void Credit(GameState game, Club club, int goals, int against, int side, MatchCompetition competition,
        MatchReport report, RandomSource random, LiveTeam? team)
    {
        // Das Nationalteam des Bundestrainers (RatedNation ohne Kader) zählt über die
        // Aufstellung des Bundestrainers wie ein Managerverein ([ORIGINAL] Ereignisse im Spiel 0x541D9/0x35818; die
        // Statistik nach dem Spieltag 0x52CF überspringt Index ≥ 0x40 und Managervereine).
        if (game.NationalCoach is { } coach && club.Index == coach.Nation)
        {
            if (report.Forfeit)
                return;
            var national = coach.Lineup();
            if (competition == MatchCompetition.WorldCup)
            {
                // A628: Satz 5, nicht der Vereinsplatz (MatchEngine.National.cs); S07 A874: Spiele schon beim Spielbeginn gezählt.
                CreditWorldCupSquad(coach, side, report, countGames: !CountedAtKickOff(team),
                    hasManagerSlot: p => game.Managers.Any(m => game.Clubs[m.ClubIndex].Players.Contains(p)));
                return;
            }
            // Die Strafe zählt beim Spieler aus 0x378C5 (wie beim Managerverein), kein eigener Zufallszug mehr.
            CreditLineup(national.Players.ToList(), national.Goalkeeper, against, side, report, league: false,
                squad: CountedAtKickOff(team) ? team!.Squad : null); // S07 A874: dann zählt nur der Spielkader (schon gezählt)
            return;
        }
        if (club.Index >= FirstForeignClub)
            return;
        if (!IsManaged(game, club))
        {
            // [ORIGINAL] Die Statistik der Poolspieler 0x18:0x114F ruft nur die Minutenschleife der Ligen (0x37A62 mit Ligamaske
            // [bp+0x6], Datei 0x38592–0x385E0, in Minute 60 je Liga); die Pokalzeilen (Datei 0x3860D ff.) und der schnelle Weg
            // haben keinen Aufruf. Mitschnitt FILE52 Tag 5 und 6 (K.-o.-Termine): kein Zug an 0x04E6E/0x05112.
            if (competition != MatchCompetition.League)
                return;
            // [ORIGINAL] 0x5028 schreibt die Werte den Poolspielern des Vereins gut (Gegentore
            // 0x4DB6, dann Spiele, Tore, Vorlagen); Ranglisten und Einzelprämien lesen nur den Pool.
            var pool = PlayerStatistics.FreePoolPlayers(game, club);
            MatchStatistics.CreditGoalies(pool.Where(p => p.Role == PlayerRole.Goalkeeper).ToList(), against, random);
            MatchStatistics.CreditSkaters(pool, goals, random);
            if (club.Players.Count == 0)
                return;
            // [APPROX] Die Datenbankkader des Remakes zählen danach zusätzlich (Kader- und Spieleranzeigen). Sie haben im Original
            // kein Gegenstück; ihre Würfe kommen deshalb aus einer eigenen Quelle je Verein und Tag, nicht aus dem gemeinsamen
            // Strom, und stehen nicht im Zugprotokoll (Mitschnitt FILE52 Tag 1: nach den Poolzügen eines Vereins folgt sofort
            // 0x4DB6/0x5028 des nächsten).
            var own = OriginalRandom.FromSeed(unchecked(((game.Season * 397 + game.Day) * 211 + game.PlayedMatchDays) * 131 + club.Index * 2 + side));
            using (Draws.Pause())
            {
                MatchStatistics.CreditSkaters(club.Players, goals, own);
                MatchStatistics.CreditGoalies(GoaliesOf(game, club), against, own);
            }
            return;
        }
        if (club.Players.Count == 0 || report.Forfeit)
            return;
        // [ORIGINAL] Spielabrechnung 0x544C0, Kaderplatzschleife ab Datei 0x548A8: Belastung aller Spieler 50 … 150
        // (Datei 0x549A2–0x549BB; A184). Bei „nicht spielfähig“ endet die Abrechnung vorher.
        TrainingRules.ClampStrain(club.Players);
        CreditLineup(club.Lineup.Players.ToList(), club.Lineup.Goalkeeper, against, side, report,
            competition == MatchCompetition.League, CompetitionSlots.Of(competition), team?.PenaltyPlayers, competition);
        PlayerInjuries.AfterMatch(club, injured: report.Events.Any(e => e.Kind == MatchEventKind.Injury && e.Side == side));
    }

    /// <summary>Zähler einer gemanagten Mannschaft aus ihrer Aufstellung (Managerverein oder Nationalteam des Bundestrainers).</summary>
    /// <param name="league">[ORIGINAL] Gegentore nur im Ligaspiel – 0xA3F7 (je Tor aus 0xA484) bricht bei Wettbewerbscode
    /// DGROUP 0xD0C2 ≠ 7 ab (Datei 0x0A3FD–0x0A402); Pokal, Europapokal, Play-offs und Länderspiele zählen keine.</param>
    /// <param name="squad">A677: Spielkader mit dem Kennzeichen „hat gespielt“; dann zählen dessen Spieler statt
    /// <paramref name="lineup"/>.</param>
    private static void CreditLineup(List<Player> lineup, Player? keeper, int against, int side, MatchReport report,
        bool league, CompetitionSlot slot = CompetitionSlot.League, LiveSquad? squad = null,
        MatchCompetition competition = MatchCompetition.League)
    {
        // [ORIGINAL] A135: Spiele je Wettbewerb (+0x06/+0x1C + Wettbewerb, Datei 0x5494C–0x5499E), Tore +0x03/+0x22 + Wettbewerb.
        // A677: [ORIGINAL] Die Spielabrechnung 0x544C0 zählt vor dem Spiel die Aufgestellten und setzt +0x1A Bit 7 (Datei
        // 0x54910–0x54973); im Spiel zählt das Aufstellen 0x41533 jeden neu Aufgestellten ohne Bit 7 sofort, im Wettbewerb
        // nach DGROUP 0xD0C2: 7 Liga, 6 DEB-Pokal, sonst Feld 2 (Europapokal, auch Play-offs; Datei 0x415CD–0x41622).
        if (squad is not null)
        {
            // S07: [ORIGINAL] schon beim Spielbeginn und beim Aufstellen im Spiel gezählt (MatchEngine.LiveCredit.cs).
            foreach (var p in squad.Players.Where(p => p.Played && !CountedAtKickOff(squad)))
                p.Player.CountGame(p.PlayedFromBench ? InMatchSlot(competition) : slot, competition);
        }
        else
        {
            foreach (var p in lineup)
                p.CountGame(slot, competition);
        }
        // [ORIGINAL] Torhüterminuten (Spielerfeld 0x1F) zählt 0x874D je Minute für den eingesetzten, aufgestellten Torhüter des
        // Managervereins (Datei 0x87AE–0x87E8); gerufen nur aus der Minutenschleife der Ligen (0x28:0x68D an Datei 0x37F8B), nicht
        // aus den Pokalzeilen (Datei 0x38424 ruft nur die Energie 0x28:0x737). Mitschnitt FILE52 Tag 5/6: Minuten bleiben stehen.
        if (keeper is { } goalie && league)
        {
            goalie.GoalsAgainst += against;
            goalie.GoalieMinutes += MatchStatistics.MatchMinutes;
        }
        foreach (var e in report.Events)
        {
            // [ORIGINAL] 0x54248–0x54337: Vorlage Spielerfeld 0x1F + 1, Tor Kaderplatz +0x22 + 1 (Liga und Pokal).
            // [ORIGINAL] je Wettbewerb DGROUP 0xD0BF (Datei 0x542F4–0x54333, A135). [APPROX] Spielerfeld 0x1B (nur Wettbewerb 0)
            // und die Grenze 255 führt das Remake nicht getrennt.
            if (e.Kind == MatchEventKind.Goal && e.Side == side && e.Player is { } scorer)
            {
                scorer.CountGoal(slot);
                if (e.Assist is { } assist)
                    assist.Assists++;
                continue;
            }
            // [ORIGINAL] 0x35B7D–0x35B8E: Kaderplatz +0 (5 Minuten) bzw. +1 (2 Minuten) des Spielers aus 0x378C5;
            // beim Torhüter zählt keiner (ohne Spieler gibt es kein Ereignis).
            if (e.Kind != MatchEventKind.Penalty || e.Side != side || e.Player is not { } penalized)
                continue;
            if (e.PenaltyMinutes == 5)
                penalized.Penalties5++;
            else
                penalized.Penalties2++;
        }
    }

    /// <summary>A677: [ORIGINAL] Wettbewerbsfeld des Aufstellens im Spiel nach DGROUP 0xD0C2 (Datei 0x415E9–0x41606).</summary>
    internal static CompetitionSlot InMatchSlot(MatchCompetition competition) => competition switch
    {
        MatchCompetition.League => CompetitionSlot.League,
        MatchCompetition.DebCup => CompetitionSlot.Cup,
        _ => CompetitionSlot.Europe,
    };

    /// <summary>
    /// Torhüter eines Computervereins in Poolreihenfolge. [ORIGINAL] A104: Gegentore und Minuten (Datei 0x4DB6)
    /// gehen an die ersten Torhüter des Vereins in der Reihenfolge des Spielerpools, nicht an den aufgestellten.
    /// [REMAKE] Torhüter ohne Poolplatz (Datenbankspieler eines Computervereins) folgen in Kaderreihenfolge.
    /// </summary>
    private static List<Player> GoaliesOf(GameState game, Club club) =>
        club.Players.Where(p => p.Role == PlayerRole.Goalkeeper)
            .OrderBy(p => game.TransferMarket.PoolIndexOf(p)).ToList();
}

public sealed partial class GameState
{
    /// <summary>
    /// Neue Saison: Spielerzähler der Spielberechnung (Spiele, Tore, Vorlagen, Strafen, Gegentore, Torhüterminuten)
    /// auf 0. Länderspiele (<see cref="Player.Caps"/>) bleiben.
    /// [ORIGINAL] A088 (L14, re-runde-14 Sitzung 4): Kaderplätze der Manager, Datei 0x27A0C–0x27AA8; am Stand belegt FILE44 → FILE46
    /// (Satz 0) für 5-Minuten-Strafen +0x00 (<see cref="Player.Penalties5"/>), 2-Minuten-Strafen +0x01 (<see cref="Player.Penalties2"/>),
    /// Tore Liga/Pokal +0x03/+0x04 (<see cref="Player.Goals"/>, <see cref="Player.CupGoals"/>) und Spiele Liga/Pokal +0x06/+0x07
    /// (<see cref="Player.Games"/>, <see cref="Player.CupGames"/>) → 0; die Zähler beim Verein +0x1C–+0x26 bleiben
    /// (<see cref="CarryGamesForClub"/>), ebenso +0x02.
    /// [ORIGINAL] Europapokal +0x05/+0x08 nur nach dem Code (Datei 0x27A0C–0x27AA8, A088; am Stand schon vorher 0); Vorlagen, Gegentore und
    /// Torhüterminuten haben kein belegtes Feld im Kaderplatz; Spieler der Computervereine, im Pool und auf dem Markt (im Original
    /// ohne Kaderplatz bzw. Pool +0x1B/+0x1F) nicht verglichen.
    /// [ORIGINAL] Im Modus „nur Weltkugel“ beginnen beide Managerschleifen von 0x26F20 hinter dem letzten Manager (Datei 0x26F2F–0x26F4C,
    /// 0x279F1, 0x27A03): Die Zähler der Poolplätze (WM-Tore und -Vorlagen) bleiben stehen (TAG06 → TAG07: 11 Plätze).
    /// </summary>
    internal void ResetMatchCounters()
    {
        // [ORIGINAL] auch die Poolplätze (+0x1B, +0x1C, +0x1F); FILE85 nach dem Saisonwechsel FILE84 → FILE85: alle 0.
        var pool = TransferMarket.Pool.Select(s => s.Player).ToHashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var p in Clubs.SelectMany(c => c.Players).Concat(TransferMarket.FreeAgents)
                     .Concat(TransferMarket.Pool.Select(s => s.Player)).Distinct(ReferenceEqualityComparer.Instance).Cast<Player>())
        {
            if (WorldOnly && pool.Contains(p))
                continue;
            p.Games = p.Goals = p.Assists = p.Penalties2 = p.Penalties5 = p.GoalsAgainst = p.GoalieMinutes = 0;
            p.ResetCompetitionCounters(); // A135: +0x04/+0x05, +0x07/+0x08
        }
    }
}
