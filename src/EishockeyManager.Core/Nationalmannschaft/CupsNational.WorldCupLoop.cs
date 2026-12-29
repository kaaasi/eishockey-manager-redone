namespace EishockeyManager.Core;

/// <summary>
/// WM-Schleife des Originals: die Tage nach dem
/// 13. April in den Spielarten mit Vereinssaison, mit und ohne Bundestrainer.
/// </summary>
/// <remarks>
/// [ORIGINAL] Tagesfunktion 0x54C9F, selbst nachgelesen (<c>tools/reverse-engineering/disasm.py gamedata/em.exe 0x55374 0x55760</c>):
/// <list type="bullet">
/// <item>Am Tag mit Markierung 255 geht es nach den Managermenüs über 0x553A2 nach 0x553FF: Ernennung nur bei Modus ≠ 2 und einem
///   Manager unter den ersten fünf (Datei 0x55436–0x554BF, DGROUP 0x9EDA := 0x6AC bei 0x55485). Ohne Ernennung würfelt das
///   Original die Werte Deutschlands (Datei 0x554D9–0x5556D, <see cref="RerollNationalRatings"/>) und läuft danach
///   <b>in dieselbe Schleife</b> Datei 0x55570–0x55740 – im Modus 2 („nur Fahne“) genauso wie im Modus 4 ohne Ernennung.
///   Der Modus 1 („nur Weltkugel“) springt schon am Saisonanfang dorthin (Datei 0x54CEE–0x54D38: Zähler bis zum ersten WM-Tag
/// weiter, Datei 0x54CF7, dann 0x553FF) und läuft ab dem ersten WM-Tag ebenso durch die Schleife (<see cref="OpenWorldOnlyLoopDay"/>).</item>
/// <item>Ein Tag der Schleife: (a) nur mit Bundestrainer und Tagesbyte ≠ 0 sein Menü, 0x37F/0x380 und 0x952C(5, 0) (Datei
///   0x55587–0x555D6, <see cref="NationalCoach"/>); (b) Modus ≠ 2 und Tagesbyte ≠ 0: WM-Spiele 0x30E7B(1) (Datei 0x555DD–0x555F3);
///   (c) Tageszähler DGROUP 0x3B7 ≡ 0 oder 4 (mod 7), geprüft vor dem Weiterzählen: Tagesablauf 0x07169 (Datei 0x5561A–0x5565C,
///   siehe <see cref="WorldCupLoopDailyRun"/>). Der Zähler steht an den Spielen von Tag d auf d + 1 (<see cref="DayCounter"/>),
///   (c) trifft also die WM-Tage 216, 220 und 230 (Zähler 217, 221, 231);
///   (d) nächster Tag (Datei 0x55670 zählt weiter), je Manager 0x3ED01 und 0x3F833 (Datei 0x5569A–0x556B1), am Zähler ≡ 0
///   (mod 7) 0x3D316 (Datei 0x556B5–0x556CD), je Kaderplatz des Managers 0x07C12 (Datei 0x556D2–0x55712); Tagesbyte 0x10 oder
///   0 → nächster Schleifentag (Datei 0x55724–0x55740), 255 → Saisonwechsel.</item>
/// <item>In der Schleife gibt es keine kleine Wanderung 0x9D1B (nur bei Datei 0x56448, Saisonwechsel), keine Talentsuche 0x06FA5
///   (nur Datei 0x5528A im Hauptweg), keine Jugendteams 0x39DEC (Datei 0x5501C), keinen Listenwechsel 0x494EF des Markts
///   (Datei 0x54E71–0x54E7C, Hauptweg) und kein Training außer in 0x07169.</item>
/// </list>
/// </remarks>
public sealed partial class NationalModule
{
    /// <summary>
    /// Läuft der Tag in der WM-Schleife des Originals? [ORIGINAL] Alle Tage nach dem Tag mit Markierung 255 (13. April) bis zum
    /// Saisonwechsel, in jeder Spielart mit Vereinssaison und unabhängig von der Ernennung (siehe Klassenkommentar) –
    /// ohne den ersten: Dessen Tageslauf (Wechsel nach den Spielen des 13. April) rechnet noch der Hauptweg
    /// (<see cref="IsWorldCupEntryDay"/>). Der Modus 1 hat seinen eigenen Anschluss (<see cref="OpenWorldOnlyLoopDay"/>).
    /// </summary>
    internal bool InWorldCupLoop(int day) => !WorldOnly && day > SeasonCalendar.ClubSeasonEnd + 1;

    /// <summary>
    /// Erster Tag nach dem 13. April (Tag <see cref="SeasonCalendar.ClubSeasonEnd"/> + 1) in den Spielarten mit Vereinssaison:
    /// Sein Tageslauf ist im Remake der Tageswechsel nach den Spielen des Tages mit Markierung 255, Zähler
    /// <see cref="DayCounter.Of"/>(day) = 217.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Selbst nachgelesen (<c>disasm.py gamedata/em.exe 0x54D41 0x55300</c>): Markierung 255 springt bei Datei 0x54D65
    /// nach 0x55073 und läuft ohne Sprung bis 0x55204; dort zählt 0x3B7 auf 217, je Manager folgen 0x3ED01/0x3F833 (Datei
    /// 0x5522B/0x55230), bei 217 ≡ 0 (mod 7) Talentsuche 0x06FA5 (0x5528A), kleine Wanderung 0x9D1B (0x55292), 0x07169 je
    /// Manager (0x552A6) und Stadionbau 0x3D316 (0x552C3). Erst Datei 0x552D5 prüft die Markierung des gespielten Tags (255) und
    /// geht über die Ernennung in die Schleife. FILE22/FILE44 (Modus 4, 14.04.) haben 0x3B7 = 217: kein weiterer Zählschritt.
    /// Im Remake läuft dieser Tag also über den Hauptweg (<c>OpenClubSeasonDay</c>) mit Tagesabschluss und Talentsuche
    /// (<see cref="GameState.AdvanceFinance"/> mit <c>clubDay: true</c>; Jugendteams nur an Ligaspieltagen), Wanderung, Heilung und
    /// Aufstellungsautomatik; an seiner Stelle von 0x952C des Hauptwegs Schritt (a) der Schleife (<see cref="OnDayWorldCupEntry"/>).
    /// [ORIGINAL] 0x07169 je Manager am Takt 217 ≡ 0 (<see cref="GameState.MainPathDailyRun"/>); kein Listenwechsel 0x494EF, den der
    /// Tag mit Markierung 255 überspringt (Datei 0x54E71 liegt in 0x54D68–0x55072; <see cref="GameState.IsListChangeDay"/>).
    /// </remarks>
    internal bool IsWorldCupEntryDay(int day) => !WorldOnly && day == SeasonCalendar.ClubSeasonEnd + 1;

    /// <summary>
    /// Am Eintrittstag der Schleife statt 0x952C(5, 1) des Hauptwegs: [ORIGINAL] Schritt (a) der Schleife, an einem WM-Tag mit
    /// Bundestrainer dessen Menü und 0x952C(5, 0) (Datei 0x555D6), nach dem Takt des Hauptwegs (Wanderung Datei 0x55292 würfelt
    /// die Form, 0x952C rechnet danach die Werte aus der Aufstellung). Keine Neuaufstellung „Tag mit Ereignis“ (Datei
    /// 0x54D41–0x54DAA liegt im übersprungenen Teil).
    /// </summary>
    internal void OnDayWorldCupEntry(int day)
    {
        if (NationalCoachPlaysOn(day))
            UpdateNationalTeamValues();
    }

    /// <summary>
    /// Tageswechsel zu einem Tag der WM-Schleife (Datei 0x55570–0x55740) vor dessen Menüs, also nach den Spielen
    /// des Vortags:
    /// <list type="number">
    /// <item>[ORIGINAL] Schritt (c) des Vortags: Er läuft im Original nach den WM-Spielen des Vortags (Datei 0x5565C hinter 0x555F3)
    ///   (<see cref="WorldCupLoopStepC"/>).</item>
    /// <item>[ORIGINAL] Schritt (d) zum Tag <paramref name="day"/>: Tagesabschluss ohne Talentsuche und Jugendteams
    ///   (<see cref="GameState.AdvanceFinance"/> mit <c>clubDay: false</c>; darin der Stadionbau am Zähler ≡ 0, Datei 0x556B5–0x556CD), Heilung
    ///   je Kaderplatz der Manager (0x07C12, Datei 0x556D2–0x55712, nach dem Weiterzählen, Zähler <see cref="DayCounter.Of"/>(day)
    ///   ≡ 0 mod 7; <see cref="GameState.HealManagerSquads"/>). [APPROX] Spieler ohne Kaderplatz eines Managers heilen ebenso
    ///   (<see cref="GameState.HealUnmanaged"/>; das Original kennt für sie keine Verletzung). Der WM-Kader heilt nie (A497,
    ///   <see cref="HoldsWorldCupInjury"/>).</item>
    /// </list>
    /// Kein Training und kein Markt an den übrigen Tagen, keine Talentsuche, keine Jugendteams, keine Wanderung, keine
    /// Aufstellungsautomatik außer in Schritt (c) und nach einer Heilung, keine Neuaufstellung „Tag mit Ereignis“ (0x54D41).
    /// </summary>
    internal void OpenWorldCupLoopDay(int day)
    {
        _game.Squads.TrainedUntil = (_game.Season, day); // Training nur in Schritt (c)
        WorldCupLoopStepC(day);
        _game.AdvanceFinance(day, clubDay: false);
        _game.HealManagerSquads(day);
        _game.HealUnmanaged(day);
    }

    /// <summary>
    /// [ORIGINAL] Schritt (a) der WM-Schleife nach den Menüs: an WM-Tagen mit Bundestrainer nach dessen Menü 0x952C(5, 0) (Datei
    /// 0x555D6, <see cref="UpdateNationalTeamValues"/>). Kein 0x952C(5, 1) des Hauptwegs: Es spielt die Aufstellung, die der
    /// Bundestrainer zuletzt gesehen hat. Schritt (b) sind die Wettbewerbe des Tages danach.
    /// </summary>
    internal void WorldCupLoopStepA(int day)
    {
        if (NationalCoachPlaysOn(day))
            UpdateNationalTeamValues();
    }

    /// <summary>
    /// Modus 1 („nur Weltkugel“) ab dem ersten WM-Tag: dieselbe Schleife (Datei 0x54D38 → 0x553FF → 0x55570),
    /// Tageswechsel vor dem Menü des Tages <paramref name="day"/>; Schritt (a) folgt nach dem Menü
    /// (<c>OnDayManager</c>).
    /// <list type="bullet">
    /// <item>[ORIGINAL] Schritt (c) des Vortags mit dem Markt-Verfall wie in den übrigen Modi (<see cref="WorldCupLoopStepC"/>);
    ///   Beleg FILE18 → FILE48 und FILE19 → FILE20 (siehe dort).</item>
    /// <item>[ORIGINAL] Schritt (d): Tagesabschluss 0x3ED01/0x3F833 je Manager ohne Modusprüfung (Datei 0x5568B–0x5569F) samt
    /// Stadionbau 0x3D316 am Zähler ≡ 0 (<see cref="GameState.AdvanceFinance"/> mit <c>clubDay: false</c>) – Satz 0 bucht also auch im Modus 1 (FILE19 → FILE20 ohne Monatsletzten: Konto 500.000 DM unverändert; FILE20 →
    ///   FILE21 −2.030.327 DM). Heilung 0x07C12 (Datei 0x556D2–0x55712) je Kaderplatz der Manager wie in den übrigen Modi
    /// (<see cref="GameState.HealManagerSquads"/>, A497 vorher alle Spieler), der WM-Kader nie
    ///   (<see cref="HoldsWorldCupInjury"/>); [APPROX] Spieler ohne Kaderplatz eines Managers wie dort (<see cref="GameState.HealUnmanaged"/>).</item>
    /// <item>[ORIGINAL] Am ersten WM-Tag nichts: Der Sprung Datei 0x54CF7–0x54D38 zählt ohne Tageslauf bis zum ersten WM-Tag, die
    ///   Schleife beginnt mit dessen Spielen; (c) und (d) gibt es erst danach. Der Finanztag springt deshalb ohne Abrechnung auf den
    ///   Vortag (die übersprungene Vereinssaison bucht nichts).</item>
    /// </list>
    /// </summary>
    internal void OpenWorldOnlyLoopDay(int day)
    {
        if (day > FirstWorldCupDay)
        {
            WorldCupLoopStepC(day);
            _game.Finances.FinanceDay = Math.Max(_game.Finances.FinanceDay, _game.FinanceTarget(day) - 1); // Sprung ohne Tagesabschluss (Datei 0x54CF7–0x54D38)
            _game.AdvanceFinance(day, clubDay: false); // Schritt (d), 0x3ED01/0x3F833 je Manager (Datei 0x5568B–0x5569F)
            _game.HealManagerSquads(day); // A497: 0x07C12 je Kaderplatz der Manager (Datei 0x556D2–0x55712), nicht Satz 5
            _game.HealUnmanaged(day);
        }
    }

    /// <summary>
    /// Schritt (c) der WM-Schleife für die Spiele des Vortags (<paramref name="day"/> − 1): Datei 0x5561A–0x5565C prüft den Zähler
    /// dieser Spiele vor dem Weiterzählen (Datei 0x55670), also <see cref="DayCounter.Of"/>(day − 1) ≡ 0/4 (mod 7), und ruft
    /// 0x07169 (<see cref="WorldCupLoopDailyRun"/>); wirksam nur nach WM-Spielen (<see cref="WorldCupPlayedOn"/>).
    /// </summary>
    private void WorldCupLoopStepC(int day)
    {
        var previous = day - 1;
        if (previous > SeasonCalendar.ClubSeasonEnd && MatchEngine.IsDriftDay(_game.Counter(previous))
            && WorldCupPlayedOn(previous) && _worldCupLastPenaltyCoachDay != previous)
            FinanceModule.DatePreviousDay(() => WorldCupLoopDailyRun(previous)); // Meldungen mit dem Zähler vor dem Weiterzählen
    }

    /// <summary>
    /// WM-Tag, an dem die letzte Strafe der Spiele das Land des Bundestrainers traf (A498), sonst 0. [ORIGINAL] Jede verhängte Strafe
    /// schreibt DGROUP 0xA70E := Vereinsfeld +0x16 des bestraften Vereins, bei ≠ 0 minus 1 (Datei 0x35AA8–0x35AC6, nach Strafbank
    /// und Strafminuten, vor der Spielerwahl 0x378C5); 0x36B5D setzt es vor den Spielen auf 0 (Datei 0x36B7A). Für das Land des
    /// Bundestrainers (+0x16 = 6, Datei 0x55494) bleibt 0xA70E = 5 ≥ Zahl der Manager, und Schritt (c) endet in 0x07169 sofort
    /// (Datei 0x07172–0x0717B → 0x07C0C).
    /// </summary>
    private int _worldCupLastPenaltyCoachDay;

    /// <summary>Lesezugriff für Tests (<see cref="_worldCupLastPenaltyCoachDay"/>).</summary>
    internal int WorldCupLastPenaltyCoachDay => _worldCupLastPenaltyCoachDay;

    /// <summary>
    /// Merkt nach den WM-Spielen eines Tages, ob die letzte Strafe das Land des Bundestrainers traf (A498,
    /// <see cref="_worldCupLastPenaltyCoachDay"/>). Reihenfolge des Originals: Minute für Minute alle Paarungen in der Reihenfolge
    /// des Termins (0x37A62), je Paarung Heim vor Gast mit dem Kettenwurf gleich nach der auslösenden Strafe – also die Strafe mit
    /// der höchsten Minute, bei gleicher Minute die der späteren Paarung, innerhalb der Paarung die zuletzt eingetragene.
    /// Paarungen auf dem schnellen Weg (0x3731F) haben keine Strafen.
    /// [APPROX] Bleibt eine Strafe ohne Spieler aus 0x378C5 (Datei 0x35B33, kein Ereignis), schreibt das Original 0xA70E trotzdem;
    /// das Remake sieht nur die eingetragenen Strafen. Die Paarungsfolge des Termins ist die des Remakes (Gruppe 1, Gruppe 2).
    /// </summary>
    internal void NoteWorldCupPenalties(int day, IReadOnlyList<(int Home, int Away, MatchReport Report)> pairings)
    {
        // Durchlauf in Paarungs- und Ereignisfolge: Bei gleicher Minute ist die spätere Paarung bzw. das spätere Ereignis später.
        (int Minute, int Club)? last = null;
        foreach (var (home, away, report) in pairings)
            foreach (var e in report.Events)
                if (e.Kind == MatchEventKind.Penalty && (last is not { } l || e.Minute >= l.Minute))
                    last = (e.Minute, e.Side == 0 ? home : away);
        _worldCupLastPenaltyCoachDay = NationalCoach is { } coach && last is { } hit && hit.Club == coach.Nation ? day : 0;
    }

    /// <summary>
    /// Behält der Spieler seine Verletzung (A497)? [ORIGINAL] Die Heilung 0x07C12 hat nur die Aufrufer 0x07169
    /// und die WM-Schleife (Datei 0x55683–0x5571F), beide je Manager m &lt; DGROUP [0x386] (Datei 0x07172) – den Satz 5 des
    /// Bundestrainers (WM-Kader) heilt nie jemand, seine Verletzungen aus den WM-Spielen bleiben. [ORIGINAL] Im Remake (A412) ist
    /// der Satz 5 ein eigener Kaderplatz, den keine Heilschleife erreicht; der Spieler im Verein heilt wie jeder Kaderplatz. Die
    /// Prüfung trifft nur noch einen Kaderplatz des Satzes 5 (Schutz, falls ein Ablauf ihn heilen will).
    /// </summary>
    private bool HoldsWorldCupInjury(Player player) =>
        NationalCoach is { } coach && coach.Squad.Any(m => m.Player == player && m.Player != m.Source);

    /// <summary>Heilung eines Kaderplatzes (<see cref="PlayerInjuries.Heal"/>) außer im WM-Kader (<see cref="HoldsWorldCupInjury"/>).</summary>
    internal bool HealSlot(Player player) => !HoldsWorldCupInjury(player) && PlayerInjuries.Heal(player);

    /// <summary>
    /// Hatte der Schleifentag WM-Spiele? [ORIGINAL] Datei 0x555DD–0x555ED: Modus ≠ 2 (DGROUP 0xD0B9) und Tagesbyte ≠ 0; in der
    /// Schleife sind die Tagesbytes ≠ 0 die WM-Tage (0x10).
    /// </summary>
    private bool WorldCupPlayedOn(int day) =>
        Mode != GameMode.ClubOnly && _game.Cups.WorldCup is not null && SeasonCalendar.Events(day).HasFlag(DayEvents.WorldCup);

    /// <summary>Grenze und Abzug des Markt-Verfalls in 0x07169. [ORIGINAL] Datei 0x071BB–0x071C8: +0x13 &gt; 0x38 → +0x13 − 10.</summary>
    public const int MarketDecayAbove = 0x38, MarketDecay = 10;

    /// <summary>Kleinste Belastung nach dem Markt-Verfall ohne Untergrenze (A499): 0x39 − 10 = 47.</summary>
    public const int MinMarketStrain = MarketDecayAbove + 1 - MarketDecay;

    /// <summary>
    /// Schritt (c) der WM-Schleife: Tagesablauf 0x07169 (Datei 0x5565C) für den Manager DGROUP 0xA70E nach den WM-Spielen des
    /// Tages <paramref name="day"/> (Zähler <see cref="DayCounter.Of"/>(day)).
    /// <list type="bullet">
    /// <item>[ORIGINAL] 0xA70E ist vor den Spielen 5 (Datei 0x55581/0x555BC); 0x30E7B setzt es über 0x36B5D auf 0 (Datei 0x36B7A),
    ///   und die Strafen der Paarungen ohne Manager (0x35818 aus 0x37A62) schreiben Feld +0x16 des Landes, bei allen Ländern ohne
    ///   Bundestrainer 0 (Datei 0x35AB8–0x35AC3). 0x07169 endet bei 0xA70E ≥ Zahl der Manager sofort (Datei 0x07172–0x0717B →
    ///   0x07C0C). Also wirkt (c) nur nach WM-Spielen und nur für Manager 0; an den übrigen Tagen mit Zähler ≡ 0/4 (Tage 223 und
    ///   227, ohne WM-Spiele) nichts.</item>
    /// <item>[ORIGINAL] Mit Bundestrainer: Traf die letzte Strafe des Spieltags sein Land (Feld +0x16 = 6 nach Datei 0x55494),
    /// bleibt 0xA70E = 5 und (c) wirkungslos (A498; <see cref="NoteWorldCupPenalties"/>).</item>
    /// <item>[ORIGINAL] Markt (nur Manager 0, Datei 0x0718F–0x071CC): Belastung +0x13 der Marktspieler über 0x38 sinkt um 10
    ///   (<see cref="MarketDecayAbove"/>). Belege (Modus 1, <c>emtool hok dump</c>): FILE18 (Zähler 217) → FILE48 (219) alle
    ///   Marktspieler E −6/−7 (eine Ausführung), FILE19 (217) → FILE20 (231) E −13/−14 (zwei), Liste gleich. Kein Listenwechsel
    ///   (0x494EF hat nur die Aufrufer 0x437D5 und 0x54E7C im Hauptweg). [ORIGINAL] Ohne Untergrenze (57–59 → 47–49; A499): bis <see cref="MinMarketStrain"/>.</item>
    /// <item>Inhalt für Manager 0 (auch im Modus 1, A408): Heilung seiner Kaderplätze (Datei 0x07B4E → 0x07C12 mit dem Zähler der Spiele,
    ///   <see cref="PlayerInjuries.IsHealingDay"/>), danach je Platz das Training (Datei 0x07B5E → 0x0659C,
    ///   <see cref="TrainingRules.Apply"/>, Kosten wie im Tageslauf), Tendenz (Datei 0x07B64–0x07BFC),
    ///   Aufstellungsautomatik (Datei 0x07C07); gemeinsam mit dem Hauptweg in <see cref="GameState.ManagerSquadRun"/>.
    ///   [ORIGINAL] Verträge (Ankündigungen, Verlängerungen, Sperren; Datei 0x073E3–0x07AEF) über <see cref="TransferModule.AnnounceContractEnds"/>
    ///   nur für Manager 0 (Kaderplätze 0x5DC3 + 0xA70E · 0x618, Datei 0x07402), Verfall offener Gebote (Datei 0x07215–0x0726A)
    ///   und Angebotswurf auf seine Markt-Plätze (Datei 0x072DD) über <see cref="TransferMarket.CatchUpManagerDay"/>, in der
    ///   Reihenfolge des Originals: Markt, Verträge, Heilung und Training, Aufstellung.</item>
    /// <item>[ORIGINAL] A408: Modus 1 wie die übrigen Modi – 0x07169 liest DGROUP 0xD0B9 nicht
    ///   (<c>a408_tageslauf_modus1.py</c>: FILE19 mit Modus 1 und erzwungen 0 dieselben 683 Aufrufe). FILE18 → FILE48: Belastung von
    ///   Satz 0 wie im Original (13 Plätze −1), Konto unverändert (Trainingskosten 0x97EE = 0, Datei 0x07AF2);
    ///   <c>WeltkugelSatz0TageslaufTests</c>.</item>
    /// </list>
    /// </summary>
    private void WorldCupLoopDailyRun(int day)
    {
        if (_game.Managers.Count == 0)
            return;
        var manager = _game.Managers[0];
        // Verfall, Gebotsverfall und Angebotswurf von Manager 0 (Datei 0x0718F–0x073CE): auch wenn Manager 0
        // entlassen ist (0x07169 läuft für Platz 0 unabhängig davon).
        _game.DailyRunMarket(day, manager);
        // A408: [ORIGINAL] auch im Modus „nur Weltkugel“ – 0x07169 liest DGROUP 0xD0B9 nicht.
        // Nur die Kaderplätze von Manager 0 (Datei 0x07402: Satz 0x5DC3 + 0xA70E · 0x618). [ORIGINAL] Der Verletzungswurf 0x0748C liest
        // in Schritt (c) das Ereignisbyte des Tages mit den WM-Spielen, nicht das des Vortags (Mitschnitt FILE84 Tag 1, Nr 1262 und
        // 3721: Grenzen ohne +0x32, Tagesbyte 0x10).
        _game.Transfers.AnnounceContractEnds(day, manager, eventDay: day);
        if (!manager.Dismissed)
            _game.ManagerSquadRun(day, manager); // Heilung, Training, Tendenz je Kaderplatz, Aufstellung (Datei 0x07AF2–0x07C07)
    }
}
