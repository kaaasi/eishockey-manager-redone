using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Regeln des Kaderlebenszyklus: Vertragsankündigungen, Ruhestand und Kader-KI der Computervereine.
/// </summary>
/// <remarks>
/// [ORIGINAL] Texte aus em.exe und Ablauf aus dem 75-Minuten-Video: Spieler im letzten Vertragsjahr melden sich
/// über die ganze Saison verteilt im Posteingang (belegt vom 13. September bis 30. März), meist mit
/// „… bietet Ihnen an, von 1 auf 2 Jahre zu verlängern.“ (im Video 15 verschiedene: 12-mal „auf 2“, 2-mal „auf 3“, einmal „auf 4“),
/// selten mit „… kündigt an, daß er seinen Vertrag nicht mehr verlängern wird.“ (einmal). Die Verlängerung selbst
/// geschieht im Bildschirm „Verträge“. Das Laufbahnende meldet „… gibt das Eishockeyspielen im Alter von # Jahren
/// endgültig auf.“, die Verhandlung „… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ bzw.
/// „… ist im Moment nicht verhandlungsbereit.“
/// Ruhestand und Verlängerungsangebote der Managerkader nach dem Tagesablauf 0x07169
/// (<see cref="RetirementRoll"/>, <see cref="OfferLimit"/>, <see cref="OfferedYears"/>). Laufbahnende der Computerkader
/// wie das der Poolplätze (<see cref="CareerEnds"/>, A232/A238). [REMAKE] Verlängerungschance, Laufzeiten und Nachbesetzung der
/// Kader-KI: Das Original verwaltet Computervereine nur über Teamwerte (siehe <see cref="SquadSetup"/>), die Kader-KI ist eine
/// Ergänzung des Remakes.
/// </remarks>
public static class SquadRules
{
    /// <summary>
    /// Grenzen des Laufbahnendes außerhalb der Managerkader: Alter &gt; random(<see cref="CareerEndMin"/>, <see cref="CareerEndMax"/>).
    /// [ORIGINAL] Saisonende Datei 0x2788F–0x278A1 (A232/A238): frühestens mit 38, sicher ab 43. Gilt im Remake auch für die
    /// Computerkader (<see cref="CareerEnds"/>, Saisonwechsel); die frühere Kader-KI-Regel 33–37 Jahre ist entfallen.
    /// </summary>
    public const int CareerEndMin = 37, CareerEndMax = 42;

    /// <summary>Computervereine verlängern einen auslaufenden Vertrag mit dieser Chance. [REMAKE]</summary>
    public const double ComputerExtendChance = 0.75;

    /// <summary>Laufzeit neuer Verträge der Computervereine (Verlängerung und Neuzugang). [REMAKE]</summary>
    public const int ComputerMinYears = 1, ComputerMaxYears = 3;

    /// <summary>Spieler aus dem Pool vertragsloser Spieler kommen nur bis zu diesem Alter unter. [REMAKE]</summary>
    public const int FreeAgentMaxAge = 32;

    /// <summary>Anteil der Neuzugänge aus dem Pool, solange passende Spieler da sind; sonst Talente. [REMAKE]</summary>
    public const double FreeAgentShare = 0.6;

    /// <summary>Höchstgröße eines Computerkaders (größter Startkader). [REMAKE]</summary>
    public const int MaxComputerSquad = 25;

    /// <summary>Mindestbesetzung eines Computerkaders: wie beim Spielstart (<see cref="SquadSetup"/>).</summary>
    public static int MinimumOf(PlayerRole role) => role switch
    {
        PlayerRole.Goalkeeper => 2,
        PlayerRole.Defender => 8,
        _ => 10,
    };

    /// <summary>
    /// Laufbahnende ohne Managerkader im Saisonende. [ORIGINAL] Datei 0x2787A–0x279DA (Saisonende 0x26F20, Pool-Schleife 1–199):
    /// Alter &gt; random(37, 42) (<c>docs/archiv/analyse/re-nachtrag.md</c>, Abschnitt 1). Gilt für Computerspieler und Vertragslose;
    /// der Managerkader folgt der Ruhestandsmeldung (<see cref="RetirementRoll"/>).
    /// </summary>
    internal static bool CareerEnds(int age, RandomSource random) => age > TransferRules.Random16(random, CareerEndMin, CareerEndMax);

    /// <summary>
    /// Wurf je Takt „kündigt an, daß er seinen Vertrag nicht mehr verlängern wird“ (Kaderplatz +0x18 Bit 0x80). [ORIGINAL]
    /// Tagesablauf 0x07169, Datei 0x0754D–0x0760F, je Platz des Managers am Zug und Tag: c = 100 − 15 bei einem Torhüter
    /// (Rollenwert Pool +0x18 = 0); Technik − Kondition &gt; 0 → c − (Technik − Kondition) / 2; v = Alter · c / 10; wahr bei
    /// random(350, 450) &lt; v. Feldspieler unter 36 nie, Torhüter unter 42 nie (<c>docs/archiv/analyse/re-nachtrag.md</c>, Abschnitt 1).
    /// Der Wurf fällt immer; die Bedingungen (kein Bit 0x80, kein offenes Verlängerungsangebot +0x18 ≥ 100) prüft der Aufrufer.
    /// </summary>
    internal static bool RetirementRoll(Player p, RandomSource random)
    {
        var c = p.Role == PlayerRole.Goalkeeper ? 85 : 100;
        if (p.Technique - p.Condition > 0)
            c -= (p.Technique - p.Condition) / 2;
        var v = p.Age * c / 10;
        return TransferRules.Random16(random, 350, 450) < v;
    }

    /// <summary>
    /// Grenze p des Verlängerungswurfs random(0, p) = 0. [ORIGINAL] Datei 0x076FA–0x07951: s = (Kondition + Technik + Form) / 3,
    /// a = 100 − 100 · min(8, |25 − Alter|) / 8, e = min(5, (+0x1C + +0x1E + +0x20) / 36), p = (60 · s + 40 · a) / 100,
    /// p − p · e / 10. Spiele beim Verein je Wettbewerb seit A135 (<see cref="Player.ClubGames"/>).
    /// </summary>
    public static int OfferLimit(Player p)
    {
        var s = (p.Condition + p.Technique + p.Form) / 3;
        var a = 100 - 100 * Math.Min(8, Math.Abs(25 - p.Age)) / 8;
        var e = Math.Min(5, (p.ClubGames(CompetitionSlot.League) + p.ClubGames(CompetitionSlot.Cup)
                             + p.ClubGames(CompetitionSlot.Europe)) / 36);
        var limit = (60 * s + 40 * a) / 100;
        return limit - limit * e / 10;
    }

    /// <summary>
    /// Angebotene Gesamtlaufzeit „von 1 auf n Jahre“. [ORIGINAL] Datei 0x07865 ff.: r = random(0, 100); r &gt; 90 → 4, r &gt; 70 → 3,
    /// sonst 2 (71 / 20 / 10 von 101).
    /// </summary>
    public static int OfferedYears(int roll) => roll > 90 ? 4 : roll > 70 ? 3 : 2;

    public static string[] OfferText(Player p, int years) =>
        [$"{p.Name} bietet Ihnen an, von 1 auf {years}", "Jahre zu verlängern."];

    /// <summary>Meldung Art 4 (DGROUP 0xCA0 + 16): die Ankündigung des Ruhestands (+0x18 Bit 0x80, <see cref="RetirementRoll"/>).</summary>
    public static string[] RefusalText(Player p) =>
        [$"{p.Name} kündigt an, daß er seinen Vertrag", "nicht mehr verlängern wird."];

    public static string[] RetirementText(Player p) =>
        [$"{p.Name} gibt das Eishockeyspielen im Alter von", $"{p.Age} Jahren endgültig auf."];

    /// <summary>
    /// Meldung Art 6: Sportinvalide ohne Versicherung verlässt den Kader. [ORIGINAL] em.exe Meldungstexte ab Datei 0x19500,
    /// Eintrag 53 + 6 (Zuordnung Art n → 53 + n wie Art 3 <see cref="RetirementText"/> und Art 4 <see cref="RefusalText"/>).
    /// </summary>
    public static string[] SportInvalidText(Player p) =>
        [$"{p.Name} ist Sportinvalide.", "Er verläßt Ihre Mannschaft endgültig."];
}

public sealed partial class TransferModule
{
    internal OriginalRandom? _contractRandom;

    /// <summary>Spieler, die ihre Laufbahn beendet haben, in der Reihenfolge ihres Abschieds.</summary>
    internal List<Player> RetiredPlayers { get; } = [];

    /// <summary>
    /// Eigene Zufallsquelle der Computerkader zum Saisonwechsel (Laufbahnende, Verlängern, Auffüllen, Vertragslose). Für alle Stellen mit Gegenstück im Original gibt es keine eigene
    /// Quelle – Verhandlung (Datei 0x49A3B, 0x4AD3E), unaufgefordertes Angebot (Datei 0x46E0E) und Ablöse am Saisonende (Datei
    /// 0x27DE3) ziehen aus <see cref="GameState.OriginalRandom"/>. [REMAKE] Die Kader der Computervereine haben im Original kein Gegenstück (dort
    /// gibt es nur Teamwerte und den Spielerpool); ihre Würfe bleiben deshalb außerhalb des gemeinsamen Stroms, damit er nur Würfe
    /// des Originals trägt (wie <see cref="SquadSetup.ComputerSquadSource"/>): eigene Ströme vom Typ <see cref="GameState.OriginalRandom"/>,
    /// rand-Zustand aus Saison und Managern. Ihre Züge stehen im Zugprotokoll unter <see cref="ComputerSquadScope"/>.
    /// </summary>
    internal OriginalRandom ComputerSquadRandom
    {
        get => _contractRandom ??= OriginalRandom.FromState(
            unchecked((uint)(_game.Season * 104_729 + _game.Managers.Sum(m => m.ClubIndex * 37 + m.Head) + 5)));
        init => _contractRandom = value;
    }

    /// <summary>Bereich des Zugprotokolls für die Würfe ohne Gegenstück im Original (Computerkader, <see cref="ComputerSquadRandom"/>).</summary>
    public const string ComputerSquadScope = "Computerkader";

    /// <summary>
    /// [REMAKE] Ein Wurf mit Wahrscheinlichkeit <paramref name="chance"/> (Promille genau) aus <see cref="ComputerSquadRandom"/>.
    /// </summary>
    private bool ComputerSquadChance(double chance) => ComputerSquadRandom.Next(0, 1000) < (int)Math.Round(chance * 1000);

    /// <summary>
    /// Am Takttag (Zeitleiste) je Spieler des Managers. [ORIGINAL] Tagesablauf 0x07169 bis zum Saisonende (Zähler &lt; 233):
    /// <list type="number">
    /// <item>Ruhestand (Datei 0x0754D): <see cref="SquadRules.RetirementRoll"/> für jeden Platz, auch Leihspieler und unabhängig von
    ///   der Laufzeit; ohne Ruhestand-Bit und ohne offenes Verlängerungsangebot → <see cref="ContractNotice.Retiring"/>, Meldung
    ///   Art 4 „… kündigt an, daß er seinen Vertrag nicht mehr verlängern wird.“ Der Spieler hört bei Vertragsende auf.</item>
    /// <item>Verlängerungsangebot (Datei 0x076FA–0x07951), nur ohne Leihe: random(0, <see cref="SquadRules.OfferLimit"/>) = 0 und
    ///   random(0, 3) = 0 (der zweite Wurf nur nach dem ersten), keine offene Meldung, kein Ruhestand-Bit, Restlaufzeit +0x0B = 1 →
    ///   „von 1 auf n“ (<see cref="SquadRules.OfferedYears"/>). Keine Frist: Wer sich nicht meldet, kommt in die Verhandlung am
    ///   Saisonende (0x27D05).</item>
    /// </list>
    /// Eine eigene Absage gibt es im Original nicht (A230): „nicht mehr verlängern“ ist die Ruhestandsmeldung.
    /// Ein offenes Angebot verfällt mit random(0, 5) = 0 je Lauf von 0x07169 (Datei 0x0767A): Meldung gelöscht, Verhandlungssperre
    /// random(9, 17) Takte (zählt sie je Takt).
    /// Offene Meldung = Pool +0x1E ≠ 0 (<see cref="FinanceModule.HasMessageAbout"/>), auch die eines Vereinsangebots: Mit ihr entsteht kein
    /// Verlängerungsangebot (Datei 0x0784E), ohne sie verfällt keines (Datei 0x076AA) und ein neues ersetzt es.
    /// [ORIGINAL] (A720, A248, A726): alle Würfe aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/> in der
    /// Reihenfolge von 0x07169 – erst die Schleife über die Kaderplätze (Datei 0x07402–0x0795D), je Platz Ruhestand random(350, 450)
    /// (0x075CA), Verfall des unaufgeforderten Angebots random(0, 3) (0x0762D, der Wurf fällt für jeden Platz), Verfall des
    /// Verlängerungsangebots random(0, 5) und Sperre random(9, 17) (0x07692, 0x076B9), Verlängerungsangebot (0x0781E, 0x07833,
    /// 0x07876); danach die zweite Schleife über dieselben Plätze mit dem Angebotswurf (Datei 0x07996–0x07AEF,
    /// <see cref="RollUnsolicitedOffers"/>). [ORIGINAL] Die Verletzung außerhalb des Spiels (Datei 0x07462–0x07548, random bei 0x0748C
    /// vor dem Ruhestand) rechnet das Remake je Kaderplatz (<c>RollInjuryOutsideMatch</c>, A864).
    /// [ORIGINAL] 0x07169 rechnet die Kaderplätze des Managers DGROUP 0xA70E (Satz 0x5DC3 + Manager · 0x618, Datei 0x07402);
    /// mit <paramref name="only"/> nur dessen Plätze (Hauptweg je Manager, WM-Schleife Schritt (c) nur Manager 0).
    /// <paramref name="eventDay"/>: Kalendertag, dessen Ereignisbyte der Verletzungswurf liest (<see cref="InjuryOutsideMatchLimit"/>);
    /// ohne Angabe der Vortag von <paramref name="day"/> (Hauptweg).
    /// </summary>
    internal void AnnounceContractEnds(int day, Manager? only = null, int? eventDay = null)
    {
        AdvanceNegotiationLocks(only); // Sperre +0x18 (Tagesablauf 0x76F6)
        if (AfterSeasonEnd)
            return;
        foreach (var manager in _game.Seasons.ActiveManagers.Where(m => only is null || m == only))
        {
            var club = _game.Clubs[manager.ClubIndex];
            foreach (var p in club.Players.ToArray())
            {
                RollInjuryOutsideMatch(eventDay ?? day - 1, manager, club, p); // A864: Datei 0x07462–0x07548, vor dem Ruhestandswurf
                if (SquadRules.RetirementRoll(p, _game.OriginalRandom) && p.Notice is not (ContractNotice.Retiring or ContractNotice.Offered))
                {
                    p.Notice = ContractNotice.Retiring;
                    p.NoticeYears = 0;
                    NotifyClub(club, SquadRules.RefusalText(p), p);
                }
                ExpireUnsolicitedOffer(p); // [ORIGINAL] Datei 0x07626–0x07673, zwischen Ruhestand und Verlängerungsangebot
                // [ORIGINAL] Verfall eines Verlängerungsangebots (Datei 0x0767A–0x076E3): random(0, 5) = 0 → Sperre random(9, 17), Meldung weg.
                if (p.Notice == ContractNotice.Offered && TransferRules.Random16(_game.OriginalRandom, 0, 5) == 0 && HasOpenMessage(p))
                {
                    p.Notice = ContractNotice.None;
                    p.NoticeYears = 0;
                    DropOpenMessage(p); // [ORIGINAL] Datei 0x0767A–0x076E3 → 0x4B270
                    p.NegotiationLock = TransferRules.Random16(_game.OriginalRandom, 9, 17);
                }
                if (p.OnLoan)
                    continue;
                if (TransferRules.Random16(_game.OriginalRandom, 0, SquadRules.OfferLimit(p)) != 0
                    || TransferRules.Random16(_game.OriginalRandom, 0, 3) != 0)
                    continue;
                if (HasOpenMessage(p) || p.Notice is not (ContractNotice.None or ContractNotice.Offered) || p.ContractYears != 1)
                    continue;
                p.Notice = ContractNotice.Offered;
                p.NegotiationLock = 0; // [ORIGINAL] +0x18 = 100 + n ersetzt eine laufende Sperre (Datei 0x07951)
                p.NoticeYears = SquadRules.OfferedYears(TransferRules.Random16(_game.OriginalRandom, 0, 100));
                NotifyClub(club, SquadRules.OfferText(p, p.NoticeYears), p);
            }
            RollUnsolicitedOffers(manager); // +0x09 Bit 0x40 (zweite Schleife, Datei 0x07996)
        }
    }

    /// <summary>
    /// A864: Verletzung außerhalb des Spiels, je Kaderplatz im Lauf von 0x07169 vor dem Ruhestandswurf. [ORIGINAL] Datei
    /// 0x07462–0x07548: Der Platz würfelt nur mit +0x0D = 0 (nicht verletzt, 0xFF zählt als verletzt) und +0x09 = 0 (kein
    /// unaufgefordertes Angebot Bit 0x40); x = 0x140 − 2 · Belastung (+0x13) + 0x32, wenn der Vortag kein Ereignis hat (DGROUP
    /// 0x828 + T = 0), mindestens 0x28 (0x7437–0x745D); Wurf random(0, 30 · (5 − Level) + x + 100) = 0 (0x7479–0x7495, DGROUP 0xED8 =
    /// 5 − Level). Treffer: Verletzung 0x05B1A mit Schalter 0, also alle 28 Arten (<see cref="PlayerInjuries.Inflict"/>, 0x74A9),
    /// Meldung „Verletzung außerhalb des Spieles:“ (DGROUP 0xD30) / Name, Leerzeichen (0x490F) und der Text von 0x05B1A (0x74BE–0x7522):
    /// „ (“ (DGROUP 0x4855), Art, „)“ (0x4858; Datei 0x05C55–0x05C99), zusammen „NAME  (Art)“ mit zwei Leerzeichen, bei
    /// Versicherung (+0x30/+0x32 ≠ 0) die Leistung 0x07089 (0x752D–0x7542), dann Neuaufstellung 0x426BC (0x7548).
    /// Im Modus „nur Weltkugel“ führt das Remake keine Vereinssaison, dort läuft der Tageslauf nicht.
    /// </summary>
    /// <param name="eventDay">Kalendertag des Ereignisbytes DGROUP 0x828 + T (siehe <see cref="InjuryOutsideMatchLimit"/>).</param>
    private void RollInjuryOutsideMatch(int eventDay, Manager manager, Club club, Player p)
    {
        if (p.InjuredGames != 0 || p.UnsolicitedOffer is not null)
            return;
        var difficulty = TrainingRules.LevelValue(manager.Level);
        if (TransferRules.Random16(_game.OriginalRandom, 0, InjuryOutsideMatchLimit(eventDay + 1, p.Strain, difficulty)) != 0)
            return;
        var kind = PlayerInjuries.Inflict(p, inMatch: false, difficulty, _game.OriginalRandom);
        var text = $"{p.Name}  ({InjuryKinds.Name(kind)})";
        _game.Finances.Notify(manager, "Verletzung außerhalb des Spieles:", text);
        PayInsurance(manager, p, careerEnd: false, text); // [ORIGINAL] derselbe Puffer (Datei 0x0753B–0x07540)
        PlayerInjuries.RefillLineup(club);
    }

    /// <summary>
    /// Obere Grenze des Verletzungswurfs außerhalb des Spiels (<see cref="RollInjuryOutsideMatch"/>) am Tageslauf vor den Spielen von
    /// <paramref name="day"/>. [ORIGINAL] Datei 0x0743A–0x0743E: Ereignisbyte [0x828 + T] mit dem Tagesindex T = DGROUP 0xA969 des
    /// laufenden Durchlaufs; [0x828 + T] ist der Kalendertag T − 1 (Datei 0x16DD0 + 0x829 = 7, erster Ligaspieltag), also der
    /// Tag, dessen Durchlauf gerade endet – im Remake der Vortag von <paramref name="day"/> (Mitschnitt FILE52 Tag 1:
    /// random(0, 312) an 0x0748C im Durchlauf des 12. September ohne Ereignis, vor dem Ligaspieltag 13. September). In Schritt (c)
    /// der WM-Schleife (Datei 0x5565C, vor dem Weiterzählen 0x55670) ist es der Tag mit den WM-Spielen selbst (der Aufrufer übergibt
    /// dann dessen Folgetag).
    /// </summary>
    internal static int InjuryOutsideMatchLimit(int day, int strain, int difficulty)
    {
        var x = Math.Max(0x28, 0x140 - 2 * strain + (SeasonCalendar.Events(day - 1) == DayEvents.None ? 0x32 : 0));
        return 30 * difficulty + x + 100;
    }

    private void NotifyClub(Club club, string[] text, Player? about = null, bool showNow = false)
    {
        foreach (var manager in _game.Managers.Where(m => m.ClubIndex == club.Index && !m.Dismissed))
            if (about is not null && about.Notice == ContractNotice.Offered)
                _game.Finances.NotifyAbout(manager, about, text); // offene Meldung des Spielers (Pool +0x1E)
            else
                _game.Finances.Notify(manager, showNow, text);
    }

    /// <summary>Laufbahnende: Spieler verlässt Kader bzw. Pool endgültig; Manager des Vereins bekommen eine Nachricht.</summary>
    private void Retire(Club? club, Player p, bool showNow = false)
    {
        if (club is not null)
        {
            club.RemovePlayer(p);
            DropOpenMessage(p);
            NotifyClub(club, SquadRules.RetirementText(p), showNow: showNow);
        }
        p.ContractYears = 0;
        p.MonthlySalary = 0;
        p.Insured = false;
        p.InsuranceLocked = false;
        p.OnLoan = false;
        p.Loan = null;
        RetiredPlayers.Add(p);
    }

    /// <summary>Saisonwechsel, Computerverein: Laufbahnende bei Alter &gt; random(37, 42) mit Nachfolger (U5), sonst auslaufende Verträge verlängern oder freigeben.</summary>
    internal void ComputerContractDecision(Club owner, Club current, Player p)
    {
        using var scope = Draws.Scope(ComputerSquadScope);
        if (SquadRules.CareerEnds(p.Age, ComputerSquadRandom))
        {
            current.RemovePlayer(p);
            Retire(owner, p);
            // [ORIGINAL] Neuanlage im selben Pooleintrag (Datei 0x279DA): ein junger Spieler übernimmt den Platz im Verein.
            if (owner.Players.Count < PlayerFactory.MaxNumber)
            {
                var names = _game.Clubs.SelectMany(c => c.Players).Concat(TransferMarket.FreeAgents).ToList();
                var successor = PlayerFactory.CreateRenewal(_game, p, PlayerFactory.TalentName(names, ComputerSquadRandom),
                    ComputerSquadRandom);
                PlayerFactory.Join(owner, successor, SquadSetup.Between(ComputerSquadRandom, SquadRules.ComputerMinYears,
                    SquadRules.ComputerMaxYears), loan: false, managerSquad: false);
            }
            return;
        }
        if (p.ContractYears > 0)
            return;
        if (ComputerSquadChance(SquadRules.ComputerExtendChance))
        {
            p.ContractYears = SquadSetup.Between(ComputerSquadRandom, SquadRules.ComputerMinYears, SquadRules.ComputerMaxYears);
            p.MonthlySalary = Contracts.Demand(p);
        }
    }

    /// <summary>
    /// Saisonwechsel: Computervereine füllen ihre Kader je Position wieder auf (mindestens wie zum Spielstart, höchstens
    /// bis zur Größe vor dem Wechsel bzw. <see cref="SquadRules.MaxComputerSquad"/>), aus dem Pool oder mit Talenten.
    /// </summary>
    internal void RefillComputerSquads(IReadOnlyDictionary<Club, Dictionary<PlayerRole, int>> before)
    {
        using var scope = Draws.Scope(ComputerSquadScope);
        var order = before.Keys.OrderBy(c => c.Index).ToList();
        for (var i = order.Count - 1; i > 0; i--)
        {
            var j = ComputerSquadRandom.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        var names = _game.Clubs.SelectMany(c => c.Players).Concat(TransferMarket.FreeAgents).ToList();

        foreach (var club in order)
        {
            var roles = Enum.GetValues<PlayerRole>();
            // Zuerst die Mindestbesetzung, dann bis zur bisherigen Stärke je Position.
            foreach (var role in roles)
                while (club.Players.Count(p => p.Role == role) < SquadRules.MinimumOf(role))
                    Sign(club, role);
            foreach (var role in roles)
                while (club.Players.Count(p => p.Role == role) < before[club][role]
                       && club.Players.Count < SquadRules.MaxComputerSquad)
                    Sign(club, role);
        }

        void Sign(Club club, PlayerRole role)
        {
            var level = SquadSetup.BaseValue(club.Strength);
            var candidates = TransferMarket.FreeAgents
                .Where(p => p.Role == role && p.Age <= SquadRules.FreeAgentMaxAge)
                .OrderBy(p => Math.Abs(p.Strength - level)).ThenBy(p => p.Name, StringComparer.Ordinal)
                .Take(3).ToList();
            var years = SquadSetup.Between(ComputerSquadRandom, SquadRules.ComputerMinYears, SquadRules.ComputerMaxYears);
            if (candidates.Count > 0 && ComputerSquadChance(SquadRules.FreeAgentShare))
            {
                var p = candidates[ComputerSquadRandom.Next(candidates.Count)];
                TransferMarket.Sign(p);
                PlayerFactory.Join(club, p, years, loan: false, managerSquad: false);
                return;
            }
            var talent = PlayerFactory.CreateTalent(_game, PlayerFactory.TalentName(names, ComputerSquadRandom), role, club.Strength, ComputerSquadRandom);
            PlayerFactory.Join(club, talent, Math.Max(2, years), loan: false, managerSquad: false);
            names.Add(talent);
        }
    }

    /// <summary>Saisonwechsel: Pool altert, Alte hören auf; danach höchstens <see cref="TransferMarket.MaxFreeAgents"/>.</summary>
    internal void AgeFreeAgents()
    {
        TransferMarket.AgeLostPlayers(_game); // A391: Plätze früher verlorener Spieler vor dem Kaderlauf
        foreach (var p in TransferMarket.FreeAgents.ToArray())
        {
            p.Age++;
            p.NegotiationLock = 0;
            p.Notice = ContractNotice.None;
            bool ends;
            using (Draws.Scope(ComputerSquadScope))
                ends = SquadRules.CareerEnds(p.Age, ComputerSquadRandom);
            if (ends)
            {
                TransferMarket.Sign(p);
                Retire(null, p);
            }
        }
    }

    /// <summary>
    /// Saisonwechsel, Poolplatz ohne Kaderplatz eines Managers: Laufbahnende bei Alter &gt; random(37, 42) und Neuanlage im selben
    /// Platz (<see cref="PlayerFactory.CreateRenewal"/>; Verein und Platz bleiben). [ORIGINAL] Datei 0x2787A–0x279DA. Gerufen aus
    /// <see cref="TransferMarket.RunPoolTurn"/> nach dem Altern des Platzes. Spieler in einem Kader, bei den Vertragslosen
    /// (<see cref="AgeFreeAgents"/>) oder beim Bundestrainer überspringt das Remake. [ORIGINAL] (A721):
    /// Wurf random(37, 42) (Datei 0x27897) und Neuanlage (Alter 0x2794F, s 0x27972, Grundstärken 0x27985/0x279BF) aus dem
    /// gemeinsamen Strom <see cref="GameState.OriginalRandom"/>, je Platz in Poolfolge nach dem Altern. A631: [ORIGINAL] Name,
    /// Talent und Form bleiben die des Platzes, kein weiterer Wurf (Datei 0x27947–0x279D6, <see cref="PlayerFactory.CreateRenewal"/>).
    /// [ORIGINAL] A945: auch der Platz eines verlorenen Spielers (Besitzer und Manager bleiben), nicht die Plätze der
    /// Transferliste (<see cref="TransferMarket.WithoutSquadPlace"/>); einmal je Manager.
    /// [ORIGINAL] A1050: Steht der Spieler im Kader eines Managers, gilt der Weg „Kaderplatz“ des Schleifenkopfs (Datei
    /// 0x2770C–0x27732): im Zug eines anderen Managers nichts, im Zug des eigenen <see cref="RunSquadPlace"/>.
    /// </summary>
    /// <param name="turn">Manager am Zug (DGROUP 0xA70E), Index in <see cref="GameState.Managers"/>.</param>
    internal void RenewAgedPoolPlayer(PoolSlot slot, int turn = 0)
    {
        var old = slot.Player;
        var holder = SquadPlaceHolder(old);
        if (holder >= 0)
        {
            if (holder == turn)
                RunSquadPlace(slot, _game.Managers[holder]);
            return;
        }
        if (!TransferMarket.WithoutSquadPlace(_game, slot) || !SquadRules.CareerEnds(old.Age, _game.OriginalRandom)
            || _game.Clubs.Any(c => c.Players.Contains(old)) || TransferMarket.FreeAgents.Contains(old)
            || _game.National.NationalCoach?.Contains(old) == true)
            return;
        var successor = PlayerFactory.CreateRenewal(_game, old, old.Name, _game.OriginalRandom);
        Retire(null, old);
        slot.Player = successor;
    }

    /// <summary>Manager, in dessen Kader der Spieler steht (Kaderplatz in Satz 0–3), sonst −1.</summary>
    private int SquadPlaceHolder(Player player)
    {
        for (var m = 0; m < _game.Managers.Count; m++)
            if (!_game.Managers[m].Dismissed && _game.Clubs[_game.Managers[m].ClubIndex].Players.Contains(player))
                return m;
        return -1;
    }

    /// <summary>
    /// A1050: Poolplatz mit Kaderplatz des Managers am Zug in der zweiten Schleife des Saisonendes 0x26F20.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Sportinvalide (Kaderplatz +0x0D = 0xFF, <see cref="PlayerInjuries.Permanent"/>; Datei 0x2772B): mit
    ///   Versicherung (+0x30 ≠ 0) Leistung · 60 und „NAME ist invalide.“ (Datei 0x27768–0x27877, Nachricht Art 2), sonst
    ///   Nachricht Art 6 „NAME ist Sportinvalide.“ (Datei 0x2773F–0x27765, <see cref="SquadRules.SportInvalidText"/>); kein Wurf
    ///   random(37, 42).</item>
    /// <item>[ORIGINAL] Sonst Wurf random(37, 42) (Datei 0x27897; das Ergebnis zählt mit Kaderplatz nicht, Datei 0x278A3) und
    ///   Laufbahnende nur bei Laufzeit +0x0B = 0 und angekündigtem Ruhestand +0x18 &amp; 0x80 (Datei 0x278AB–0x278C2, Nachricht
    ///   Art 3).</item>
    /// <item>[ORIGINAL] Wer geht: Meldung (0x4B2F6), offene Meldung weg (0x4B270), Kaderplatz frei (Datei 0x2792C), Besitzer 6
    ///   (Datei 0x27942), neue Startwerte im selben Platz (Datei 0x27947–0x279D6, <see cref="PlayerFactory.CreateRenewal"/>).
    ///   Der Nachfolger trägt den Namen des alten: das Umbenennen danach (0x5ACA0, <see cref="TransferMarket.StartSeason"/>)
    ///   überspringt die Plätze eines Managervereins (<c>IsManaged</c>; Test <c>AbgleichDosbox22cTests</c>).</item>
    /// </list>
    /// Beleg: <c>tools/reverse-engineering/abgleich/a1050_kaderlauf.py</c> (Pool 11/12). Den Wurf random(0, 3) für das Datum
    /// der Nachricht (Datei 0x4B33E) zieht <see cref="FinanceModule.ShowAtSeasonEnd"/> (<see cref="FinanceModule.RollMessageDate"/>).
    /// </summary>
    private void RunSquadPlace(PoolSlot slot, Manager manager)
    {
        var old = slot.Player;
        var club = _game.Clubs[manager.ClubIndex];
        if (old.InjuredGames == PlayerInjuries.Permanent)
        {
            if (PayInsurance(manager, old, careerEnd: true) == 0)
                _game.Finances.ShowAtSeasonEnd(manager, SquadRules.SportInvalidText(old));
            club.RemovePlayer(old);
            DropOpenMessage(old);
            Retire(null, old);
        }
        else
        {
            _ = SquadRules.CareerEnds(old.Age, _game.OriginalRandom);
            if (old.ContractYears != 0 || old.Notice != ContractNotice.Retiring || old.OnLoan)
                return;
            Retire(club, old, showNow: true);
        }
        slot.Owner = PoolOwner.Free;
        slot.Manager = -1;
        slot.Player = PlayerFactory.CreateRenewal(_game, old, old.Name, _game.OriginalRandom);
    }

    /// <summary>
    /// A1050: Rückfall für Spieler mit Laufzeit 0 und angekündigtem Ruhestand, die die Poolschleife nicht erreicht hat (ohne
    /// Poolplatz, leerer Pool) oder deren Kaderplatz einem ausgeschiedenen Manager gehört (<see cref="SquadPlaceHolder"/> überspringt
    /// ihn; nur ältere Spielstände). [ORIGINAL] Die Managerschleife von 0x26F20 läuft bis [0x386], auch für Entlassene (Datei
    /// 0x279ED–0x279FA, R1173 P3-1). [APPROX] Im Original hat jeder Kaderplatz einen Poolplatz (+0x0F); Laufbahnende ohne
    /// Neuanlage.
    /// </summary>
    internal void RetireRemainingAtContractEnd()
    {
        foreach (var manager in _game.Managers)
        {
            var club = _game.Clubs[manager.ClubIndex];
            foreach (var p in club.Players.Where(p => p.ContractYears == 0 && p.Notice == ContractNotice.Retiring && !p.OnLoan)
                         .ToList())
                Retire(club, p);
        }
    }

    internal void LimitFreeAgents()
    {
        // [REMAKE] Überzählige beenden die Laufbahn: die ältesten, bei Gleichstand die schwächsten.
        var surplus = TransferMarket.FreeAgents
            .OrderByDescending(p => p.Age).ThenBy(p => p.Strength).ThenBy(p => p.Name, StringComparer.Ordinal)
            .Take(Math.Max(0, TransferMarket.FreeAgents.Count() - TransferMarket.MaxFreeAgents)).ToList();
        foreach (var p in surplus)
        {
            TransferMarket.Sign(p);
            Retire(null, p);
        }
    }

    /// <summary>
    /// Startwerte, Preis und Gehalt der Kaderplätze eines Managers (Spielstart und neuer Manager) aus dem gemeinsamen Strom
    /// <see cref="GameState.OriginalRandom"/>. [ORIGINAL] Managerschleife der Spielvorbereitung nach dem
    /// Platztausch, Datei 0x29DA4–0x29EF7 mit Basis DGROUP 0x4B42 [Start-Liga · 3 + Start-Stärke]
    /// (<see cref="SquadSetup.StartBase"/>): je Kaderplatz drei Würfe random(Basis − 2, Basis + 2) (Datei 0x29E00) – der erste ist
    /// die Kondition (Kaderplatz +0x10, Pool +0x15), der zweite die Technik (+0x11, Pool +0x16), der dritte wird verworfen –, dann
    /// Form random(40, 60) (Datei 0x29E18; +0x12, Pool +0x17), +0x2C = Wert(Preis) (Datei 0x29EB4) und +0x28 = Wert(Gehalt)
    /// (Datei 0x29EE4), die keinen Zufall ziehen (Art 1 bzw. Art 0 ohne Angebot, 0x4A0F9). Computervereine haben im Original kein
    /// Gehaltsfeld; ihr Gehalt bleibt <see cref="Contracts.BaseSalary"/>.
    /// </summary>
    internal void RollStartValues(Manager manager, int startBase) => RollStartValues(manager, startBase, _game.OriginalRandom);

    internal void RollStartValues(Manager manager, int startBase, RandomSource random)
    {
        foreach (var p in _game.Clubs[manager.ClubIndex].Players)
        {
            p.Condition = Player.Clamp(TransferRules.Random16(random, startBase - 2, startBase + 2));
            p.Technique = Player.Clamp(TransferRules.Random16(random, startBase - 2, startBase + 2));
            _ = TransferRules.Random16(random, startBase - 2, startBase + 2);
            p.Form = TransferRules.Random16(random, 40, 60);
            // [ORIGINAL] 0x29EB4 vor 0x29EE4: erst +0x2C = Wert(Preis), dann +0x28 = Wert(Gehalt).
            p.PurchasePrice = Contracts.ValuePrice(_game, manager, p);
            p.MonthlySalary = Contracts.ValueSalary(_game, manager, p);
        }
    }

    /// <summary>
    /// Kaderplätze der Manager ohne Steuerbyte nachziehen (Import eines Originalspielstands, Modus „nur Weltkugel“, Aufbauten ohne
    /// <see cref="NewGame.Create"/>): Tendenz und Steuerbyte (A134, <see cref="Player.RollTrend"/>), +0x19
    /// (<see cref="HiddenSkills.Roll"/>) aus dem gemeinsamen Strom, je Manager und Kaderplatz in Platzfolge; Preis und Gehalt für
    /// alle Plätze (ohne Zufall). Der Spielstart würfelt beides schon an der Stelle des Originals (Poolaufbau Datei 0x5B1CD–0x5B245,
    /// <see cref="TransferMarket.ReserveStartPool"/>; Startwerte <see cref="RollStartValues(Manager, int)"/>) – dort ist das
    /// Steuerbyte gesetzt (Zähler 1–13, nie 0), und hier fällt kein Wurf.
    /// </summary>
    internal void ApplyStartSalaries()
    {
        foreach (var manager in _game.Managers)
        {
            foreach (var p in _game.Clubs[manager.ClubIndex].Players)
            {
                if (p.TrendControl == 0)
                {
                    // A134: [ORIGINAL] 0x42CB1 ruft nach der Energie 0x4907A (Datei 0x42E6B): Tendenz +0x0E = random(35, 65),
                    // Steuerbyte +0x14; A676: danach +0x19 = random(3, 12) · 16 + random(3, 12).
                    p.RollTrend(_game.OriginalRandom);
                    HiddenSkills.Roll(p, _game.OriginalRandom);
                }
                // [ORIGINAL] 0x29EB4 vor 0x29EE4: erst +0x2C = Wert(Preis), dann +0x28 = Wert(Gehalt).
                p.PurchasePrice = Contracts.ValuePrice(_game, manager, p);
                p.MonthlySalary = Contracts.ValueSalary(_game, manager, p);
            }
        }
    }

    /// <summary>Gezogener Faktor der Gehaltsforderung des laufenden Managerzugs (85–115); 0 = noch nicht gezogen.</summary>
    internal int _contractTurnFactor;
}
