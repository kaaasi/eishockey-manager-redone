using System.Runtime.CompilerServices;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// S07 (A898): Spiele eines Managervereins zählen wie im Original vor dem Spiel und beim Aufstellen im Spiel,
/// nicht am Spielende.
/// <list type="bullet">
/// <item>[ORIGINAL] Die Spielabrechnung 0x544C0 läuft vor den Minuten (<c>MatchGate.cs</c>) und zählt dort jeden Aufgestellten (+0x15 ≠ 0
///   und +0x0A ≠ 0) mit Spiel +0x06/+0x1C + Wettbewerb und setzt „hat gespielt“ (+0x1A Bit 7, Datei 0x54910–0x54973,
///   0x5494C–0x5499E).</item>
/// <item>[ORIGINAL] Im Spiel zählt das Aufstellen 0x41533 jeden neu Aufgestellten ohne Bit 7 sofort, im Wettbewerb nach DGROUP 0xD0C2
///   (Datei 0x415B7–0x41622, <see cref="InMatchSlot"/>); wer danach wieder herausgenommen wird – auch im selben Eingriff –, behält
///   das Spiel.</item>
/// <item>[ORIGINAL] S07 (A874): Für das Land des Bundestrainers gilt dasselbe am Kaderplatz des Satzes 5 (Abrechnung 0x544C0 mit
///   Manager 5, Aufstellen 0x41533 im Spiel mit Kennwert DGROUP 0x2D6 + 5, Datei 0x415B7–0x41622; <see cref="NationalCoach.ClickPlayerInMatch"/>).
///   Gezählt wird im Feld der bisherigen Abrechnung am Spielende (<see cref="NationalSlot"/>).</item>
/// </list>
/// Darstellungszustand der laufenden Paarung, nicht im Spielstand (wie <see cref="LiveTeam"/>); ohne Anmeldung beim Spielbeginn
/// (<see cref="CreditPlayers"/> direkt aufgerufen) zählt die Abrechnung am Spielende wie bisher.
/// </summary>
public static partial class MatchEngine
{
    private sealed record LiveCredit(LiveTeam Team, MatchCompetition Competition, bool National = false);

    /// <summary>Paarung, in der ein Managerverein gerade spielt und deren Spiele schon gezählt sind.</summary>
    private static readonly ConditionalWeakTable<Club, LiveCredit> LiveCredits = new();

    /// <summary>Spielkader, deren Aufgestellte beim Spielbeginn gezählt wurden (<see cref="CreditLineup"/> zählt sie nicht erneut).</summary>
    private static readonly ConditionalWeakTable<LiveSquad, object> CountedSquads = new();

    /// <summary>
    /// Anschluss in <see cref="BeginMatch"/> nach dem Anlegen der Spielkader: die Aufgestellten eines Managervereins zählen ihr Spiel
    /// ([ORIGINAL] Datei 0x54910–0x5499E, vor den Minuten). Das Land des Bundestrainers zählt die Aufgestellten und Eingesetzten
    /// seines Spielkaders (A874, Kaderplätze des Satzes 5). Ein Managerverein ohne Reihe zählt ebenso (0x544C0 fragt die Reihenliste dafür
    /// nicht); für Computervereine nichts (deren Abrechnung bleibt am Spielende).
    /// </summary>
    private static void CountAtKickOff(GameState game, Club club, LiveTeam? team, MatchCompetition competition)
    {
        LiveCredits.Remove(club);
        var national = game.National.NationalCoach is { } trainer && club.Index == trainer.Nation ? trainer : null;
        // [ORIGINAL] Dieselbe Kaderplatzschleife begrenzt die Belastung aller Plätze auf 50 … 150 (Datei 0x549A2–0x549BB; A184), also vor
        // den Minuten; der Zuwachs dieses Spiels bleibt bis zur nächsten Begrenzung stehen. Die Energie des Spiels ist da schon gesetzt
        // (0x84D7 am Anfang von 0x36B5D, Datei 0x36C4F).
        if (national is not null)
            TrainingRules.ClampStrain(national.Squad.Select(m => m.Player));
        else if (club.Players.Count > 0 && IsManaged(game, club))
            TrainingRules.ClampStrain(club.Players);
        if (national is not null)
        {
            if (team?.PenaltyPlayers is not { NationalCoach: true } nationalSquad)
                return;
            // [ORIGINAL] Datei 0x54910–0x5499E am Satz 5, mit und ohne Reihe: +0x0A ≠ 0 und +0x15 ≠ 0, danach „hat gespielt“.
            foreach (var p in nationalSquad.Players.Where(p => p.Position != 0 && p.Dressed))
            {
                p.Played = true;
                p.Player.CountGame(NationalSlot);
            }
            CountedSquads.AddOrUpdate(nationalSquad, nationalSquad);
            LiveCredits.AddOrUpdate(club, new LiveCredit(team, competition, National: true));
            return;
        }
        if (team?.PenaltyPlayers is not { } squad)
            return;
        if (club.Index >= FirstForeignClub || club.Players.Count == 0 || !IsManaged(game, club))
            return;
        var slot = CompetitionSlots.Of(competition);
        foreach (var p in squad.Players.Where(p => p.Played))
            p.Player.CountGame(slot, competition);
        CountedSquads.AddOrUpdate(squad, squad);
        LiveCredits.AddOrUpdate(club, new LiveCredit(team, competition));
    }

    /// <summary>Wurden die Spiele dieses Spielkaders schon beim Spielbeginn gezählt?</summary>
    private static bool CountedAtKickOff(LiveSquad squad) => CountedSquads.TryGetValue(squad, out _);

    /// <summary>
    /// Aufstellen im Spiel (<see cref="Club.ClickPlayerInMatch"/>, <see cref="LiveLineup.Apply"/>): ein Spieler ohne „hat gespielt“ bekommt
    /// das Kennzeichen und sofort ein Spiel im Wettbewerb nach DGROUP 0xD0C2 ([ORIGINAL] Datei 0x415B7–0x41622). Ohne laufende Paarung
    /// mit Zählung beim Spielbeginn nichts.
    /// </summary>
    /// <returns>true, wenn der Spieler jetzt gezählt wurde.</returns>
    internal static bool CountPlacedInMatch(Club club, Player player)
    {
        if (!LiveCredits.TryGetValue(club, out var credit) || credit.Team.PenaltyPlayers is not { } squad
            || squad.Players.FirstOrDefault(p => ReferenceEquals(p.Player, player)) is not { } live || live.Played)
            return false;
        live.Played = live.PlayedFromBench = true;
        player.CountGame(credit.National ? NationalSlot : InMatchSlot(credit.Competition));
        return true;
    }

    /// <summary>
    /// Feld der Länderspiele (A874). [ORIGINAL] WM und Freundschaftsspiel rechnen mit Wettbewerb 8 ab (Datei 0x30F5F, 0x3039C) →
    /// Europapokal-Feld +0x08/+0x20 (Datei 0x5494C–0x5499E, <see cref="CreditNationalSquad"/>); beim Aufstellen im Spiel ebenso Feld 2
    /// (Codes 8, 10 und 0xD, Datei 0x415E9–0x41606).
    /// </summary>
    private const CompetitionSlot NationalSlot = CompetitionSlot.Europe;

    /// <summary>
    /// Torindex DGROUP 0xD0BF eines Spiels. [ORIGINAL] Jeder Spieltagsablauf setzt ihn (siehe <see cref="CompetitionSlot"/>), nur das
    /// Freundschaftsspiel 0x30365 nicht: Dort gilt der Wert des letzten Spieltags, nach einem Pokaltag zählen die Tore also im Pokalfeld.
    /// Er steht nicht im Spielstand; das Remake liest ihn aus dem Kalender (im Modus „nur Weltkugel“ gibt es nur WM-Tage, Index 0).
    /// </summary>
    internal static CompetitionSlot GoalSlotOf(GameState game, MatchCompetition competition)
    {
        if (competition != MatchCompetition.Friendly)
            return CompetitionSlots.Of(competition);
        for (var day = game.National.WorldOnly ? -1 : game.CurrentDay - 1; day >= 0; day--)
        {
            // Reihenfolge des Tageslaufs: Liga, DEB-Pokal, Europapokal, Play-offs (Datei 0x5502E–0x55063); der letzte Ablauf gilt.
            var events = SeasonCalendar.Events(day);
            if ((events & (DayEvents.Playoffs | DayEvents.WorldCup)) != 0)
                return CompetitionSlot.League;
            if ((events & DayEvents.EuropeanCup) != 0)
                return CompetitionSlot.Europe;
            if ((events & DayEvents.DebCup) != 0)
                return CompetitionSlot.Cup;
            if ((events & DayEvents.League) != 0)
                return CompetitionSlot.League;
        }
        return CompetitionSlot.League;
    }

    /// <summary>Wurden die Spiele des Spielkaders der laufenden Paarung schon beim Spielbeginn gezählt (A874, Abrechnung am Spielende)?</summary>
    private static bool CountedAtKickOff(LiveTeam? team) => team?.PenaltyPlayers is { } squad && CountedAtKickOff(squad);

    /// <summary>Hat die laufende Paarung des Vereins ihre Spiele schon gezählt (S07)?</summary>
    internal static bool CountsInMatch(Club club) => LiveCredits.TryGetValue(club, out _);

    /// <summary>
    /// Zähler der Spieler nach einem Spiel.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Nur Vereine mit Index &lt; 0x40 (keine Europapokal-Gegner; Nationalteams spielen ohne Kader).</item>
    /// <item>Vereine ohne Manager: [ORIGINAL] 0x5028 aus dem Endstand (Tore, Vorlagen, Spiele), in der Liga Torhüter
    ///   0x4DB6 (<see cref="MatchStatistics"/>); keine Strafen je Spieler. Gilt auch für eine Spielwertung 0:2 (das
    ///   Original wertet das gespeicherte Ergebnis).</item>
    /// <item>Managervereine: Spiele + 1 für die Aufstellung; Torhüter der Aufstellung bekommt die Gegentore (nur Liga)
    ///   ([ORIGINAL] 0xA3F7: Torhüter auf dem Eis) und die Ligaminuten ([ORIGINAL] 0x874D), beides je Minute gezählt.
    ///   [ORIGINAL] Torschütze und Vorlage aus 0x541D9/0x386D1 im Spiel (<see cref="OriginalMinutes.ScoringPlayers"/>);
    ///   die Strafe bekommt der Spieler aus 0x378C5 (Managerverein und Nationalteam des Bundestrainers).
    ///   Bei einer Spielwertung zählt hier nichts; Spiele und Belastung der Manager mit kleinerem Index als der nicht spielfähige
    ///   zählt die Vorbereitung (<c>MatchModule.PrepareForfeitGate</c>, A961).</item>
    /// </list>
    /// </summary>
    /// <param name="homeTeam">Spielkader des Spiels (A677: Kennzeichen „hat gespielt“, <see cref="LivePlayer.Played"/>); ohne
    /// ihn zählt die Aufstellung am Spielende.</param>
    /// <param name="awayTeam">wie <paramref name="homeTeam"/>.</param>
    internal static void CreditPlayers(GameState game, Club home, Club away, MatchCompetition competition, MatchReport report, RandomSource random,
        LiveTeam? homeTeam = null, LiveTeam? awayTeam = null)
    {
        Credit(game, home, report.HomeGoals, report.AwayGoals, 0, competition, report, random, homeTeam);
        Credit(game, away, report.AwayGoals, report.HomeGoals, 1, competition, report, random, awayTeam);
        foreach (var goal in report.VacantGoals)
            game.Squads.CountVacantGoal(goal, CompetitionSlots.Of(competition)); // [ORIGINAL] Datei 0x542AC–0x54333 (ScorerRegister)
    }

    private static void Credit(GameState game, Club club, int goals, int against, int side, MatchCompetition competition,
        MatchReport report, RandomSource random, LiveTeam? team)
    {
        // Das Nationalteam des Bundestrainers (RatedNation ohne Kader) zählt über die
        // Aufstellung des Bundestrainers wie ein Managerverein ([ORIGINAL] Ereignisse im Spiel 0x541D9/0x35818; die
        // Statistik nach dem Spieltag 0x52CF überspringt Index ≥ 0x40 und Managervereine).
        if (game.National.NationalCoach is { } coach && club.Index == coach.Nation)
        {
            if (report.Forfeit)
                return;
            // A628: Satz 5, nicht der Vereinsplatz (MatchEngine.National.cs); S07 A874: Spiele schon beim Spielbeginn gezählt.
            CreditNationalSquad(coach, side, report, countGames: !CountedAtKickOff(team),
                hasManagerSlot: p => game.Managers.Any(m => game.Clubs[m.ClubIndex].Players.Contains(p)),
                goalSlot: team?.PenaltyPlayers?.Slot ?? CompetitionSlot.League);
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
            var own = OriginalRandom.FromSeed(unchecked(((game.Season * 397 + game.Day) * 211 + game.Cups.PlayedMatchDays) * 131 + club.Index * 2 + side));
            using (Draws.Pause())
            {
                MatchStatistics.CreditSkaters(club.Players, goals, own);
                MatchStatistics.CreditGoalies(GoaliesOf(game, club), against, own);
            }
            return;
        }
        if (club.Players.Count == 0 || report.Forfeit)
            return;
        CreditLineup(club.Lineup.Players.ToList(), club.Lineup.Goalkeeper, against, side, report,
            competition == MatchCompetition.League, CompetitionSlots.Of(competition), team?.PenaltyPlayers, competition);
        foreach (var shot in OriginalMinutes.ShootoutShots(report))
            if (shot.Side == side && shot.Assist is { } assist)
                assist.CountAssist(); // [ORIGINAL] Treffer im Penaltyschießen zählt nur die Vorlage (Datei 0x54248–0x542B5)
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
        // Beides zählt die Minutenrechnung am Spielkader; ohne ihn (direkter Aufruf) der Torhüter der Aufstellung.
        if (squad is not null)
        {
            foreach (var p in squad.Players)
            {
                p.Player.CountGoalie(p.GoalsAgainst, p.GoalieMinutes);
            }
        }
        else if (keeper is { } goalie && league)
        {
            goalie.CountGoalie(against, MatchStatistics.MatchMinutes);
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
                    assist.CountAssist();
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
            .OrderBy(p => game.Transfers.TransferMarket.PoolIndexOf(p)).ToList();
}
