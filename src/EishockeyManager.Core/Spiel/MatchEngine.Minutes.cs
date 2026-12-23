namespace EishockeyManager.Core;

/// <summary>
/// Strafbank einer Mannschaft im Spiel (Vereinsfeld 0x33) und Feldspieler auf dem Eis (Vereinsfeld 0x32).
/// [ORIGINAL] Datei 0x35540 (zählen/herunterzählen), 0x35691 (Spieler zurück aufs Eis), 0x35941–0x35963 (Strafe eintragen):
/// zwei Plätze mit je 3 Bit Restminuten (Bits 0–2 Platz 0, Bits 4–6 Platz 1) und je einer Marke (Bit 3 bzw. Bit 7) für
/// Strafen, die ein Gegentor nicht beendet (5 Minuten: Code 13 = Marke + 5).
/// </summary>
public sealed class PenaltyBox
{
    /// <summary>Gepackter Zustand wie Vereinsfeld 0x33.</summary>
    public int State { get; internal set; }

    /// <summary>Feldspieler auf dem Eis (Vereinsfeld 0x32, beim Anpfiff 5).</summary>
    public int Skaters { get; internal set; } = OriginalMatch.FullStrength;

    /// <summary>Belegte Plätze ohne Herunterzählen (0x35540 mit Schalter 0).</summary>
    public int Count => ((State & 7) != 0 ? 1 : 0) + (((State >> 4) & 7) != 0 ? 1 : 0);

    /// <summary>
    /// [ORIGINAL] 0x35540(Verein, 1): beide Uhren um eine Minute herunterzählen. Eine Uhr, die von 1 auf 0 geht, gibt den
    /// Spieler frei (0x35691 mit Zwang). Ist Platz 0 frei und läuft Platz 1 weiter, rückt Platz 1 nach Platz 0 (mit Marke).
    /// </summary>
    /// <returns>Danach noch belegte Plätze (so zählt das Original: ein in dieser Minute nachgerückter Platz zählt mit).</returns>
    public int Tick()
    {
        var count = 0;
        var slot0Free = true;
        var t0 = State & 7;
        if (t0 != 0)
        {
            slot0Free = false;
            count++;
            State = (State & 0xF8) | (t0 - 1);
            if (t0 == 1)
            {
                Release(0, force: true);
                slot0Free = true;
                count = 0;
            }
        }
        var t1 = (State >> 4) & 7;
        if (t1 == 0)
            return count;
        count++;
        State = (State & 0x8F) | ((t1 - 1) << 4);
        if (t1 == 1)
        {
            Release(1, force: true);
            return count - 1;
        }
        if (slot0Free)
        {
            State = ((State & 0x80) != 0 ? 8 : 0) | (t1 - 1);
            MoveOccupant();
        }
        return count;
    }

    /// <summary>
    /// [ORIGINAL] 0x35691(Verein, Platz, Zwang): Spieler zurück aufs Eis (Feldspieler + 1). Ohne Zwang (Gegentor) bleibt
    /// eine markierte Strafe stehen; ist Platz 0 markiert oder Platz 1 belegt, wird stattdessen die Uhr von Platz 1 frei (so im
    /// Original – auch wenn Platz 0 eine gewöhnliche Strafe ist). Der Spieler, der zurückkommt, ist dabei trotzdem der von
    /// Platz 0: Die Funktion behält die Platznummer 0 (Datei 0x356D9 → 0x35706, `[bp+0x8]` unverändert), setzt den Satz
    /// DGROUP 0xD095 + 6 · Manager von Platz 0 wieder ein und kopiert den von Platz 1 dorthin (Datei 0x35726–0x35806); der
    /// Spieler von Platz 1 bleibt mit der Restzeit von Platz 0 draußen (Mitschnitt FILE52 Tag 6, Nr 2342: nach dem Gegentor
    /// steht der zuerst bestrafte Verteidiger wieder auf dem Eis).
    /// </summary>
    public void Release(int slot, bool force)
    {
        var before = Skaters;
        ReleaseCore(slot, force);
        if (Skaters != before)
            Released?.Invoke();
    }

    /// <summary>
    /// Nach dem Freiwerden eines Platzes: [ORIGINAL] 0x35691 ruft für Managervereine die Neuzählung 0x38A36 (Datei 0x35810,
    /// <see cref="MatchEngine.RecountSkaters"/>). Gehört nicht zum Spielstand.
    /// </summary>
    public Action? Released { get; internal set; }

    private void ReleaseCore(int slot, bool force)
    {
        if (slot == 0)
        {
            if ((State & 0xF8) != 0 && !force)
            {
                if ((State & 0xF0) == 0 || (State & 0x80) != 0)
                    return;
                State &= 0x0F;
                Return(0);
                MoveOccupant();
                Skaters++;
                return;
            }
            State &= 0xF0;
            Return(0);
            if ((State & 0x80) != 0)
            {
                State = ((State >> 4) & 7) | 8;
                MoveOccupant();
            }
            Skaters++;
            return;
        }
        if (ReleaseSlot1(force))
            Skaters++;
    }

    private bool ReleaseSlot1(bool force)
    {
        if ((State & 0x80) != 0 && !force)
            return false;
        State &= 0x0F;
        Return(1);
        return true;
    }

    /// <summary>
    /// Spieler eines Managervereins auf den Plätzen (DGROUP 0xD095 + 6 · Manager + 3 · Platz: Kaderplatz + 1, +0x0A,
    /// Art). [ORIGINAL] 0x35691 setzt ihn beim Freiwerden wieder ein (+0x0A aus dem Satz).
    /// </summary>
    public LivePlayer?[] Occupants { get; } = new LivePlayer?[2];

    /// <summary>Satz DGROUP 0xD095 des Managervereins für Freigaben ohne Eintrag (GameState.PenaltyBoxResidue.cs); sonst null.</summary>
    internal PenaltyBoxRecord? Record { get; set; }

    private void Return(int slot)
    {
        Record?.Return(slot);
        if (Occupants[slot] is { } p)
            p.Dressed = true;
        Occupants[slot] = null;
    }

    private void MoveOccupant()
    {
        Record?.MoveUp();
        Occupants[0] = Occupants[1];
        Occupants[1] = null;
    }

    /// <summary>[ORIGINAL] 0x35941–0x35963: Feldspieler − 1, Code auf Platz <paramref name="slot"/> (= belegte Plätze).</summary>
    public void Add(int slot, int code)
    {
        Skaters--;
        State |= code << (4 * slot);
    }
}

/// <summary>Art eines Ereignisses der Minutenrechnung.</summary>
public enum MatchEventKind
{
    Goal,
    Penalty,

    /// <summary>Verletzung im Spiel (0x38B8F, Ereignis 4 der Szene 0x53C57).</summary>
    Injury,
}

/// <summary>
/// Ein Ereignis: Minute (1 … 70), Seite (0 Heim, 1 Gast), bei Strafen die Minuten (2 oder 5). Spieler: bestrafter bzw.
/// verletzter Spieler, beim Tor einer gemanagten Mannschaft der Schütze (0x386D1) mit <paramref name="Assist"/>.
/// </summary>
public readonly record struct MatchEvent(int Minute, int Side, MatchEventKind Kind, int PenaltyMinutes = 0, Player? Player = null,
    Player? Assist = null);

/// <summary>
/// Eine Mannschaft während der Minutenrechnung (Vereinsfelder des Originals, die die Rechnung liest und schreibt).
/// </summary>
public sealed class LiveTeam
{
    /// <summary>Teamwerte Abwehr (Vereinsfelder 0x18, 0x1A, 0x1C) für <see cref="OriginalMatch.LineValues"/>.</summary>
    public PartValues Defense { get; init; }

    /// <summary>Teamwerte Sturm (Vereinsfelder 0x19, 0x1B, 0x1D).</summary>
    public PartValues Attack { get; init; }

    /// <summary>Tagesform (Vereinsfeld 0x17, beim Spielbeginn random(47, 53)).</summary>
    public int ClubForm { get; init; } = 50;

    /// <summary>Einsatz 0–100 (Vereinsfeld 0x26).</summary>
    public int Effort { get; internal set; } = 60;

    /// <summary>Angriff 0–7 (Vereinsfeld 0x2C, Bits 4–6).</summary>
    public int AttackLevel { get; internal set; }

    /// <summary>
    /// Taktik, nach der der Minutenablauf Einsatz und Angriff dem Spielstand anpasst, oder null (fest wie bei der
    /// Spielvorbereitung). Nur in Managerpaarungen: [ORIGINAL] 0x939A läuft in geraden Minuten der Managerpaarung für beide
    /// Vereine (Datei 0x3803F ff.); 0x80CB in ungeraden setzt nur Linienwechsel-Modus und Torhüter.
    /// </summary>
    public Tactics? Tactics { get; init; }

    /// <summary>
    /// Eigene und gegnerische Stärke für die Automatik der Taktik (Datei 0x8365, doppelte Differenz; 0x939A liest die von
    /// 0x8365 geschriebenen Zeilen). [ORIGINAL] Stärke 0x368B1 mit Gewichtung 1 zu Minute 0 (<see cref="MatchEngine.PrepareMatch"/>).
    /// </summary>
    public int TacticsStrength { get; internal set; }

    public int TacticsOpponentStrength { get; internal set; }

    /// <summary>Reihe auf dem Eis 0–2 je Teil (Vereinsfelder 0x2E/0x30). Computervereine wechseln nur in Managerpaarungen.</summary>
    public int DefenseLine { get; internal set; }

    public int AttackLine { get; internal set; }

    /// <summary>Energie der Reihen beim Anpfiff (Vereinsfeld 0x1E + 4 · Teil + Reihe) 0–100; Startwert von <see cref="LineEnergy"/>.</summary>
    public int Energy { get; init; } = 100;

    private int[,]? _lineEnergy;

    /// <summary>Energie einer Reihe (Vereinsfeld 0x1E + 4 · Teil + Reihe); ändert sich nur in Managerpaarungen (0x87F7).</summary>
    public int LineEnergy(int part, int line) => _lineEnergy?[part, line] ?? Energy;

    public void SetLineEnergy(int part, int line, int value)
    {
        if (_lineEnergy is null)
        {
            _lineEnergy = new int[2, 4];
            for (var p = 0; p < 2; p++)
                for (var l = 0; l < 4; l++)
                    _lineEnergy[p, l] = Energy;
        }
        _lineEnergy[part, line] = value;
    }

    /// <summary>Reihe auf dem Eis eines Teils (0 Abwehr, 1 Sturm).</summary>
    public int Line(int part) => part == 0 ? DefenseLine : AttackLine;

    public void SetLine(int part, int line)
    {
        if (part == 0)
            DefenseLine = line;
        else
            AttackLine = line;
    }

    /// <summary>Minuten der Reihe auf dem Eis je Teil (Vereinsfelder 0x2F/0x31).</summary>
    public int[] OnIceMinutes { get; } = new int[2];

    /// <summary>Linienwechsel-Modus (Vereinsfeld 0x2C Bits 0–2): 0 kein Wechsel (Spielvorbereitung 0x84D7), sonst 1–4.</summary>
    public int LineMode { get; internal set; }

    /// <summary>Verein mit Manager (Vereinsfeld 0x16 ≠ 0), auch das Nationalteam des Bundestrainers.</summary>
    public bool Managed { get; init; }

    /// <summary>Linienwechsel-Einstellung des Managers (DGROUP 0xA700 + Manager); null bei Computervereinen.</summary>
    public LineChangeMode? LineChange { get; init; }

    /// <summary>Kader des Managervereins für die Reihenwerte aus den Spielern (0x98F8); null bei Computervereinen.</summary>
    public LiveSquad? Squad { get; init; }

    /// <summary>
    /// Kader nur für die Spielerwahl der Strafen (0x378C5), wenn <see cref="Squad"/> fehlt. Das Nationalteam des Bundestrainers
    /// spielt mit <see cref="Squad"/>. [ORIGINAL] 0x35AB8–0x35B2C ruft 0x378C5 für jeden Verein mit Vereinsfeld 0x16 ≠ 0, also auch für das
    /// Nationalteam (Manager 5, Kaderplätze DGROUP 0x5DC3 + 5 · 0x618).
    /// </summary>
    public LiveSquad? PenaltySquad { get; init; }

    /// <summary>Kader der Strafen: <see cref="Squad"/>, sonst <see cref="PenaltySquad"/>.</summary>
    public LiveSquad? PenaltyPlayers => Squad ?? PenaltySquad;

    /// <summary>
    /// Managerwert, der auf den Einsatz bei Strafen wirkt (DGROUP 0x974B + 0x1AF · Vereinsfeld 0x16, Wert − 20). Computer: 20.
    /// </summary>
    public int PenaltyManagerValue { get; init; } = 20;

    /// <summary>Torhüter draußen (Vereinsfeld 0x2C, Bit 3).</summary>
    public bool GoaliePulled { get; internal set; }

    /// <summary>
    /// Nur Managervereine: im Original setzt ein Gegner jeden Abschluss ins Tor, wenn DGROUP 0xDE15 + Manager = 0
    /// (Datei 0xA83E–0xA883; Bedeutung noch offen, vermutlich „kein Torhüter aufgestellt“).
    /// </summary>
    public bool OpenNet { get; internal set; }

    public PenaltyBox Box { get; } = new();

    /// <summary>Managerverein mit weniger als 8 fitten Spielern (0x120:0x66): Strafen werden gezogen, aber nicht verhängt.</summary>
    public bool FewFitPlayers { get; init; }

    /// <summary>Strafminuten dieses Spiels (im Original nur in der Liga gezählt: DGROUP 0x82A1 + 0x50 · Verein).</summary>
    public int PenaltyMinutes { get; internal set; }

    /// <summary>
    /// Managersatz (0 … Zahl der Manager − 1, Bundestrainer 5 = <see cref="NationalCoach.ManagerRecord"/>) für die Verletzungen
    /// im Spiel (0x38B8F), nur Managervereine bzw. das Land des Bundestrainers mit Kader in der Managerpaarung; null sonst
    /// (siehe <see cref="OriginalMinutes.Injuries"/>).
    /// </summary>
    public int? InjuryManager { get; init; }

    /// <summary>Managerwert des eigenen Managers (DGROUP 0x974B + 0x1AF · Manager, 0x952C) für die Verletzungen.</summary>
    public int ManagerValue { get; init; } = 20;

    /// <summary>
    /// Vereinsfeld 0x16 − 1: Managersatz des Vereins, null ohne Manager (A071, <see cref="TurnManagerRegister"/>); das Land des
    /// Bundestrainers (Feld 0x16 = 6) 5 = <see cref="NationalCoach.ManagerRecord"/> (A912).
    /// </summary>
    public int? ManagerSlot { get; internal set; }

    /// <summary>Merker „Manager am Zug“ DGROUP 0xA70E des Spieltagsablaufs (A071); null außerhalb der Minutenschleife.</summary>
    public TurnManagerRegister? TurnManager { get; internal set; }

    /// <summary>Merker [0xE2A7] des Torschützen 0x541D9 (<see cref="ScorerRegister"/>); null ohne Spielstand (Testaufbauten).</summary>
    public ScorerRegister? Scorers { get; internal set; }

    /// <summary>
    /// Freier Managersatz, dem 0x541D9 die Tore dieses Vereins gutschreibt (<see cref="GameState.VacantScorerRecord"/>); null sonst.
    /// </summary>
    public int? VacantRecord { get; init; }

    /// <summary>
    /// Über-/Unterzahl-Zähler des Managers (DGROUP 0x97D2 + 0x1AF · Manager, <see cref="Manager.PowerPlayCounts"/>), die
    /// die Minutenrechnung fortschreibt (<see cref="OriginalMinutes.GoalScored"/>, <see cref="OriginalMinutes.Penalty"/>);
    /// null bei Computervereinen. [ORIGINAL] Land des Bundestrainers (Vereinsfeld 0x16 = 6): Satz 5
    /// (<see cref="NationalCoach.PowerPlayCounts"/>, A097); andere Länder null.
    /// </summary>
    public int[]? PowerPlayCounts { get; init; }
}

/// <summary>Rahmen eines Spiels für die Minutenrechnung.</summary>
/// <param name="WorldCup">WM-Spiel (<c>[0x12B]</c> = 1).</param>
/// <param name="Playoff">Wettbewerbscode 1 (Play-off/Aufstieg): Torbudget halbiert, je Minute + 1.</param>
/// <param name="KnockOut">Bei Gleichstand nach 60 Minuten Verlängerung 61–65 und 66–70 (Prüfung 0xE8:0x70).</param>
/// <param name="ManagerMatch">Managerpaarung (0x130:0x4D): Energie, Reihenwechsel, Taktik je Minute (0x37F9B ff.).</param>
public readonly record struct MatchRules(bool WorldCup = false, bool Playoff = false, bool KnockOut = false, bool ManagerMatch = false);

/// <summary>Ergebnis der Minutenrechnung mit Ereignissen.</summary>
public sealed class MatchReport
{
    public int HomeGoals { get; internal set; }
    public int AwayGoals { get; internal set; }
    public bool Overtime { get; internal set; }

    /// <summary>
    /// Tor in der Verlängerung: die Paarung ist entschieden, weitere Minuten entfallen ([ORIGINAL] 0x36AAA, Heimbyte 0x5A;
    /// <see cref="OriginalMinutes.PlayMinute"/>).
    /// </summary>
    public bool DecidedInOvertime { get; internal set; }

    public List<MatchEvent> Events { get; } = [];

    /// <summary>Tore, die 0x541D9 einem freien Managersatz gutschreibt (<see cref="ScorerRegister"/>).</summary>
    public List<VacantGoal> VacantGoals { get; } = [];
    public int HomePenaltyMinutes { get; internal set; }
    public int AwayPenaltyMinutes { get; internal set; }

    /// <summary>Spielwertung ohne Berechnung (0:2/2:0, nicht spielfähiger Managerverein).</summary>
    public bool Forfeit { get; internal set; }

    /// <summary>Penaltyschießen: true Heim, false Gast, null keins (siehe <see cref="MatchEngine.PlayWithEvents"/>).</summary>
    public bool? ShootoutHomeWins { get; internal set; }

    /// <summary>
    /// Tore des Penaltyschießens: Minutenweg nach der Verlängerung (<see cref="OriginalMinutes.Shootout"/>, je 2 … 5), schneller
    /// Weg der Pokale die Zusatztore random(0, 2) je Seite (0x376F0); sonst null. Der Spielstand oben bleibt der Gleichstand.
    /// </summary>
    public (int Home, int Away)? ShootoutGoals { get; internal set; }

    /// <summary>
    /// Zusatztore aus dem schnellen Weg der Pokale (0x376F0, <see cref="OriginalMinutes.FastCupResultWithTie"/>) statt aus dem
    /// Penaltyschießen 0x3901B des Minutenwegs; <see cref="CupMatch.FromReport"/> bildet daraus zwei Marken (DEB-Pokal und
    /// WM-Endrunde) und im DEB-Pokal den stehenden Gleichstand für den Heimverein.
    /// </summary>
    public bool FastCupPath { get; internal set; }
}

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
    public static bool Shot(int homeDefensive, int homeOffensive, int awayDefensive, int awayOffensive, bool awayShoots,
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
    /// Managervereine: [ORIGINAL] mit weniger als 8 fitten Spielern (0x120:0x66) keine Strafe, der Zug findet trotzdem
    /// statt (<see cref="LiveTeam.FewFitPlayers"/>). Einsatz + Managerwert − 20 (<see cref="LiveTeam.PenaltyManagerValue"/>,
    /// Datei 0x35873–0x358B4); Spieler aus 0x378C5 (<see cref="PenalizedPlayer"/>), Spielstrecke §13.
    /// </summary>
    /// <returns>Minuten der eigenen Strafe (0, 2 oder 5).</returns>
    public static int Penalty(LiveTeam club, LiveTeam opponent, int side, int minute, bool chained, List<MatchEvent> events, RandomSource random)
    {
        var count = club.Box.Tick();
        if (count >= 2)
            return 0;
        var effort = club.Managed ? club.Effort + club.PenaltyManagerValue - 20 : club.Effort;
        var minutes = OriginalMatch.PenaltyMinutes(effort, count == 0, random);
        if (minutes == 0 || club.FewFitPlayers)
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
    public static MatchReport Play(LiveTeam home, LiveTeam away, MatchRules rules, RandomSource random)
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
    public static void PlayMinute(LiveTeam home, LiveTeam away, MatchRules rules, int minute, int periodEnd, MatchReport report, RandomSource random)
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
            Penalty(x, y, sx, minute, chained: false, report.Events, random);
            Penalty(y, x, sy, minute, chained: false, report.Events, random);
        }
    }

    /// <summary>
    /// Einsatz und Angriff nach dem Spielstand (nur mit <see cref="LiveTeam.Tactics"/>, siehe dort). [ORIGINAL] 0x939A,
    /// gerade Minuten der Managerpaarung für beide Vereine: Grundwert + Zuschlag des Spielstands, dazu bei einer
    /// Energie der Reihen auf dem Eis ((Abwehr + Sturm) / 2) unter 50 deren Differenz zu 50; begrenzt auf 0 … 100. Bei
    /// „MANUELL“ schreibt das Original keinen Einsatz (Datei 0x9516: DGROUP 0xA6FA + Manager = 2) und keinen Angriff
    /// (Datei 0x94E2: DGROUP 0xA706 + Manager ≥ 2); es bleibt der Wert vor dem Spiel.
    /// </summary>
    public static void FollowTactics(LiveTeam team, int goalDifference)
    {
        if (team.Tactics is not { } tactics)
            return;
        if (tactics.EffortMode != TacticMode.Manual)
        {
            var effort = tactics.EffectiveEffort(0, goalDifference, team.TacticsStrength, team.TacticsOpponentStrength);
            var energy = (team.LineEnergy(0, team.DefenseLine) + team.LineEnergy(1, team.AttackLine)) >> 1;
            if (energy < 50)
                effort += energy - 50;
            team.Effort = Math.Clamp(effort, 0, 100);
        }
        if (tactics.AttackMode != TacticMode.Manual)
            team.AttackLevel = tactics.EffectiveAttack(0, goalDifference, team.TacticsStrength, team.TacticsOpponentStrength);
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
        }
        // A1/A4: [ORIGINAL] Torszene 0x53C57 bei Paarung mit Anzeigereihe (Datei 0xAB47–0xAB90).
        if (!aborted)
            GoalScene(minute, side, goal, shooter, random);
        // A832: [ORIGINAL] Tormeldung der Paarung ohne Reihe (Datei 0xAB47–0xAB4B → 0xABB4).
        if (!aborted && goal)
            GoalNotice(minute, report.HomeGoals, report.AwayGoals);
        // [ORIGINAL] 0xAB47–0xAB90: in der Managerpaarung nach jedem Abschluss Szene/Torschütze 0x541D9 (ScoringPlayers).
        var players = rules.ManagerMatch && !aborted ? ScoringPlayers(shooter, goal, random) : null;
        if (players is { } named)
            NameChance(side, named.Scorer.Player, named.Assist.Player); // A456: auch die vergebene Chance hat einen Schützen
        if (!goal)
            return;
        // [ORIGINAL] Verein ohne eigenen Managersatz, aber mit Feld 965B + 0x14 eines freien Satzes: Tor auf dessen Platz [0xE2A7]
        // (Datei 0x5427E–0x54333, ScorerRegister).
        if (rules.ManagerMatch && !aborted && players is null && shooter.VacantRecord is { } vacant && shooter.Scorers is { } register)
            report.VacantGoals.Add(new VacantGoal(vacant, register.Slot));
        if (players is { } scoring)
            scoring.Scorer.MatchGoals++;
        report.Events.Add(new MatchEvent(minute, side, MatchEventKind.Goal, Player: players?.Scorer.Player,
            Assist: players?.Assist.Player));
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
    public static (int Home, int Away, bool Shootout, int Tie, int AwayBeforeRoll) FastCupResultWithTie(MatchSide home,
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
    public static (int Normal, int Defensive, int Offensive) Strengths(LiveTeam team, LiveTeam opponent, int minute)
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
