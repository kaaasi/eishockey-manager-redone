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
    internal int Tick()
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
    internal void Release(int slot, bool force)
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
    internal LivePlayer?[] Occupants { get; } = new LivePlayer?[2];

    /// <summary>Satz DGROUP 0xD095 des Managervereins für Freigaben ohne Eintrag (SquadResidue.cs); sonst null.</summary>
    internal PenaltyBoxRecord? Record { get; set; }

    private void Return(int slot)
    {
        Record?.Return(slot);
        if (Occupants[slot] is { } p)
            p.Dressed = true;
        Occupants[slot] = null;
    }

    /// <summary>
    /// Spieler von Platz 1 nach Platz 0. [ABWEICHUNG] Das Original kopiert den Satz (Datei 0x3563A–0x35686, 0x357BD–0x35806), ohne
    /// Platz 1 zu löschen: Der Spieler bleibt dort eingetragen, und das Tagesende setzt ihn ein zweites Mal ein (Datei 0x550DE–0x55194:
    /// +0x0A = 1, +0x0D = 0). Hat er sich im selben Spiel verletzt, ist er danach gesund und eingesetzt (Mitschnitt FILE84 TAG02:
    /// drei Fälle, schreibende Befehle 0x55186 und 0x55168). Das ist ein Fehler des Originals; hier ist Platz 1 danach leer.
    /// </summary>
    private void MoveOccupant()
    {
        Record?.MoveUp();
        Occupants[0] = Occupants[1];
        Occupants[1] = null;
    }

    /// <summary>[ORIGINAL] 0x35941–0x35963: Feldspieler − 1, Code auf Platz <paramref name="slot"/> (= belegte Plätze).</summary>
    internal void Add(int slot, int code)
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
    public PartValues Defense { get; internal set; }

    /// <summary>Teamwerte Sturm (Vereinsfelder 0x19, 0x1B, 0x1D).</summary>
    public PartValues Attack { get; internal set; }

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
    public Tactics? Tactics { get; internal set; }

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

    internal void SetLineEnergy(int part, int line, int value)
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

    internal void SetLine(int part, int line)
    {
        if (part == 0)
            DefenseLine = line;
        else
            AttackLine = line;
    }

    /// <summary>Minuten der Reihe auf dem Eis je Teil (Vereinsfelder 0x2F/0x31).</summary>
    internal int[] OnIceMinutes { get; } = new int[2];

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
    /// Nur Managervereine: im Original setzt ein Gegner jeden Abschluss ins Tor, wenn DGROUP 0xDE15 + Vereinsfeld 0x16 = 0
    /// (Datei 0xA83E–0xA883: kein eingesetzter Torhüter auf +0x15 = 1). Mit Reihe bildet 0x98F8 den Wert je Minute neu
    /// (<see cref="OriginalMinutes.Strengths"/>); ohne Reihe gilt der Stand des Tageslaufs vor den Spielen (0x952C, Datei 0x54FBF), bis im
    /// Spiel eine Aufstellung verlassen wird (<see cref="MatchEngine.OnLineupLeftInMatch"/>).
    /// </summary>
    public bool OpenNet { get; internal set; }

    public PenaltyBox Box { get; } = new();

    /// <summary>
    /// Managerverein mit weniger als 8 eingesetzten Spielern der Aufstellung (0x120:0x66 Modus 1, Datei 0x358F6–0x35908): Strafen werden
    /// gezogen, aber nicht verhängt. Gezählt wird bei jeder Strafe neu; Bestrafte und im Spiel Verletzte sind nicht eingesetzt.
    /// </summary>
    public bool TooFewForPenalty =>
        Managed && PenaltyPlayers is { } squad && OriginalMinutes.LineupPlayers(squad) < MatchEngine.MinimumFitForPenalties;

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
    /// Leistung der Versicherung für einen im Spiel verletzten Spieler (0x07089, <see cref="TransferModule.PayInsurance"/>); null ohne
    /// Manager. Satz 5 des Bundestrainers hat keine Prämien (+0x30 = 0 nach dem Leeren des Platzes, Datei 0x42E3A).
    /// </summary>
    internal Action<Player>? PayInsurance { get; init; }

    /// <summary>
    /// Nimmt dem im Spiel Verletzten „eingesetzt“ im Kader des Vereins bzw. des Bundestrainers ([ORIGINAL] +0x0A = 0, Datei 0x5C50): Spiel und
    /// Aufstellung lesen im Original denselben Kaderplatz.
    /// </summary>
    internal Action? DropInjuredFromDressed { get; init; }

    /// <summary>
    /// Schreibt die Vereinsfelder 0x18–0x1D (Abwehr, Sturm) in den Verein bzw. das Land (<see cref="MatchEngine.OnLineupLeftInMatch"/>);
    /// null ohne Manager.
    /// </summary>
    internal Action<PartValues, PartValues>? StoreTeamValues { get; set; }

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
    /// Freier Managersatz, dem 0x541D9 die Tore dieses Vereins gutschreibt (<see cref="MatchModule.VacantScorerRecord"/>); null sonst.
    /// </summary>
    public int? VacantRecord { get; init; }

    /// <summary>
    /// Über-/Unterzahl-Zähler des Managers (DGROUP 0x97D2 + 0x1AF · Manager, <see cref="Manager.PowerPlayCounts"/>), die
    /// die Minutenrechnung fortschreibt (<see cref="OriginalMinutes.GoalScored"/>, <see cref="OriginalMinutes.Penalty"/>);
    /// null bei Computervereinen. [ORIGINAL] Land des Bundestrainers (Vereinsfeld 0x16 = 6): Satz 5
    /// (<see cref="NationalCoach.PowerPlayCounts"/>, A097); andere Länder null.
    /// </summary>
    internal int[]? PowerPlayCounts { get; init; }
}

/// <summary>Rahmen eines Spiels für die Minutenrechnung.</summary>
/// <param name="WorldCup">WM-Spiel (<c>[0x12B]</c> = 1).</param>
/// <param name="Playoff">Wettbewerbscode 1 (Play-off/Aufstieg): Torbudget halbiert, je Minute + 1.</param>
/// <param name="KnockOut">Bei Gleichstand nach 60 Minuten Verlängerung 61–65 und 66–70 (Prüfung 0xE8:0x70).</param>
/// <param name="ManagerMatch">Managerpaarung (0x130:0x4D): Energie, Reihenwechsel, Taktik je Minute (0x37F9B ff.).</param>
/// <param name="League">Ligaspiel (Wettbewerbscode 7): Minuten und Gegentore der Torhüter (0x874D, 0xA3F7).</param>
public readonly record struct MatchRules(bool WorldCup = false, bool Playoff = false, bool KnockOut = false, bool ManagerMatch = false,
    bool League = false);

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

    public IReadOnlyList<MatchEvent> Events => WritableEvents;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Events"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Events))]
    internal List<MatchEvent> WritableEvents { get; } = [];

    /// <summary>Tore, die 0x541D9 einem freien Managersatz gutschreibt (<see cref="ScorerRegister"/>).</summary>
    internal List<VacantGoal> VacantGoals { get; } = [];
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
