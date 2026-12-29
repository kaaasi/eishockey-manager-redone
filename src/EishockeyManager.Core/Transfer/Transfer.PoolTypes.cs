using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Besitzer eines Platzes im Spielerpool (Pool +0x1A).</summary>
public enum PoolOwner
{
    /// <summary>Frei (Besitzer 6): kann vom Listenwechsel gezogen werden.</summary>
    Free,

    /// <summary>Auf dem Transfermarkt (Besitzer 4, Kaderplatz-Satz 4).</summary>
    Market,

    /// <summary>
    /// Vergeben: Spieler eines Managerkaders (Startkader, gekauft, geliehen, Talent) oder nach Vertragsende verloren.
    /// [ORIGINAL] Besitzer = Nummer des Managers (0–3; Datei 0x5B1E9, 0x479DA, 0x06ED7). auch die Startkader
    /// stehen im Pool (<see cref="TransferMarket.SeatManagerSquads"/>). [APPROX] Das Original gibt den Platz beim Verkauf an
    /// einen Computerverein sofort frei (Datei 0x46FCA); das Remake erst beim Saisonwechsel
    /// (<see cref="TransferMarket.AgePool"/>), weil der Spieler im Kader des Computervereins weiterlebt.
    /// </summary>
    Taken,
}

/// <summary>Ein Platz im Spielerpool far:8253 (200 × 33 Byte, Index 1–199; Platz 0 ist leer).</summary>
public sealed class PoolSlot
{
    /// <summary>Index im Pool (1–199).</summary>
    public required int Index { get; init; }

    /// <summary>
    /// Spieler des Platzes (Name +0x00, Talent +0x12, Alter +0x14, Grundstärken +0x15–0x17, Rollenwert +0x18). [ORIGINAL] Der
    /// Rollenwert bleibt am Platz (einziger Schreiber Poolaufbau Datei 0x5B3BB–0x5B49D, K11): ein neuer Spieler des Platzes gleicher
    /// Art übernimmt den Wert seines Vorgängers (<see cref="Core.Player.RoleValue"/>).
    /// </summary>
    public required Player Player
    {
        get;
        set
        {
            if (field is not null && !ReferenceEquals(field, value) && field.Role == value.Role)
                value.TakeRoleValueOf(field);
            field = value;
        }
    }

    /// <summary>Verein bzw. Nationalteam (+0x1D), Index in <see cref="GameState.Clubs"/>.</summary>
    public required int Club { get; set; }

    /// <summary>Besitzer (+0x1A).</summary>
    public PoolOwner Owner { get; internal set; }

    /// <summary>
    /// Nummer des Managers (Pool +0x1A = 0–3) eines vergebenen Platzes, dessen Spieler in keinem
    /// Managerkader steht – nach Vertragsende ganz verloren ([ORIGINAL] Datei 0x27DE3–0x27E9D lässt +0x1A stehen; FILE46
    /// Pool 196 KJELLBERG). Sonst −1: Für Spieler eines Managerkaders oder Angebote eines Managers bestimmt der Kader den Besitzer (Export
    /// <c>TransferModule.WriteSquadsAndPool</c>).
    /// </summary>
    public int Manager { get; internal set; } = -1;
}

/// <summary>
/// Aufteilung des Spielerpools nach Index: Ligaspieler (Torhüter, Verteidiger, Stürmer) und Nationalspieler (ebenso).
/// [ORIGINAL] <see cref="Original"/> = 200 Plätze (Index 0 leer): 1–20 Torhüter, 21–96 Verteidiger, 97–179 Stürmer,
/// 180–183 Torhüter, 184–190 Verteidiger, 191–199 Stürmer (Rollenwerte Datei 0x5B391–0x5B4A9, Ziehung 0x495D8, Namen
/// 0x5ACA0 mit Satz DGROUP 0x55F4). Andere Größen (<see cref="For"/>) teilen im selben Verhältnis auf – Vorbereitung für
/// größere Pools (Wunsch z. B. 400), nicht Teil des Originals.
/// </summary>
public sealed record TransferPoolLayout(
    int Size, int LeagueGoalkeepers, int LeagueDefenders, int LeagueForwards,
    int NationalGoalkeepers, int NationalDefenders, int NationalForwards)
{
    /// <summary>Pool des Originals: 200 × 33 Byte (far:8253).</summary>
    public static readonly TransferPoolLayout Original = new(200, 20, 76, 83, 4, 7, 9);

    /// <summary>Aufteilung für <paramref name="size"/> Plätze (Index 0 leer): 200 wie im Original, sonst im Verhältnis des Originals.</summary>
    public static TransferPoolLayout For(int size)
    {
        if (size == Original.Size)
            return Original;
        if (size < 8)
            throw new ArgumentOutOfRangeException(nameof(size), size, "Der Pool braucht mindestens je einen Platz jeder Art.");
        var factor = (size - 1) / (double)(Original.Size - 1);
        int Part(int n) => Math.Max(1, (int)Math.Round(n * factor));
        var (lg, ld, ng, nd, nf) = (Part(20), Part(76), Part(4), Part(7), Part(9));
        var lf = size - 1 - lg - ld - ng - nd - nf;
        return new TransferPoolLayout(size, lg, ld, Math.Max(1, lf), ng, nd, nf);
    }

    /// <summary>Letzter Index der Ligaspieler (Original 179).</summary>
    public int LeagueLast => LeagueGoalkeepers + LeagueDefenders + LeagueForwards;

    /// <summary>Erster Index der Nationalspieler (Original 180).</summary>
    public int FirstNational => LeagueLast + 1;

    /// <summary>Letzter Index (Original 199).</summary>
    public int Last => Size - 1;

    /// <summary>Art nach Index.</summary>
    public PlayerRole RoleOf(int index)
    {
        if (index <= LeagueGoalkeepers)
            return PlayerRole.Goalkeeper;
        if (index <= LeagueGoalkeepers + LeagueDefenders)
            return PlayerRole.Defender;
        if (index <= LeagueLast)
            return PlayerRole.Forward;
        if (index <= LeagueLast + NationalGoalkeepers)
            return PlayerRole.Goalkeeper;
        if (index <= LeagueLast + NationalGoalkeepers + NationalDefenders)
            return PlayerRole.Defender;
        return PlayerRole.Forward;
    }

    /// <summary>Wechsel der Kaderart beim Benennen der Ligaspieler (Original 21, 97; DGROUP 0x382).</summary>
    public (int Defenders, int Forwards) LeagueRoleStarts => (LeagueGoalkeepers + 1, LeagueGoalkeepers + LeagueDefenders + 1);

    /// <summary>
    /// Nationalspieler beim Benennen: ab dem letzten Ligaindex (Original 179, Satz DGROUP 0x55F4 – der Platz 179 bekommt so
    /// einen Nationalspielernamen), Wechsel der Kaderart bei 184 und 191.
    /// </summary>
    public (int Start, int Defenders, int Forwards) NationalNaming =>
        (LeagueLast, FirstNational + NationalGoalkeepers, FirstNational + NationalGoalkeepers + NationalDefenders);
}

/// <summary>Spieler auf einem Kaderplatz der Datenbank (kb\23), vor dem Aufbau der Kader festgehalten.</summary>
public sealed class PoolDatabaseName
{
    /// <summary>Verein (Index in <see cref="GameState.Clubs"/>).</summary>
    public required int Club { get; init; }

    /// <summary>Kaderplatz 0–24 (0–1 Torhüter, 2–11 Verteidiger, 12–24 Stürmer).</summary>
    public required int Slot { get; init; }

    public required string Name { get; init; }
}

/// <summary>
/// Regeln des Spielerpools und des Listenwechsels nach em.exe. Fundstellen in <c>docs/transfer.md</c>.
/// </summary>
/// <remarks>
/// Das Original verwaltet nur diese 200 Spieler im Detail (Managerkader und Transfermarkt); Computervereine haben keine
/// Spieler. Der Transfermarkt zieht deshalb aus dem Pool, nicht aus Vereinskadern. Das Remake behält seine Kader der
/// Computervereine (Statistik, Kader-KI), nimmt die Datenbankspieler des Pools aber vor dem Aufbau heraus
/// (<see cref="TransferMarket.ReservePool"/>): jeder Name steht nur einmal im Spiel.
/// Unterschieden werden Spieler ohnehin über ihre ID (<see cref="Player.Id"/>).
/// </remarks>
public static class TransferPoolRules
{
    /// <summary>Größe des Pools im Original (Index 0 … 199; Index 0 bleibt leer). [ORIGINAL] 200 × 33 Byte, far:8253.</summary>
    public const int Size = 200;

    /// <summary>Kaderplätze des Markt-Satzes, die der Listenwechsel bedient. [ORIGINAL] Datei 0x49516 (Argument 10).</summary>
    public const int MarketSlots = 10;

    /// <summary>Versuche beim Ziehen eines freien Poolspielers. [ORIGINAL] Datei 0x49624 (0x5DC), danach Abbruch.</summary>
    public const int MaxDrawAttempts = 1500;

    /// <summary>Art eines Platzes im Pool des Originals (<see cref="TransferPoolLayout.Original"/>).</summary>
    public static PlayerRole RoleOf(int index) => TransferPoolLayout.Original.RoleOf(index);

    /// <summary>
    /// Startwerte eines Poolplatzes. [ORIGINAL] Datei 0x5AFB2–0x5B0B1 (je Index 1–199 in dieser Reihenfolge): Alter +0x14 =
    /// random(18, 33); b = random(30, 89), unter 45 mit random(0, 1) ≠ 0 neu random(40, 89); +0x16 = b + 10 − random(0, 20);
    /// Form +0x17 = random(45, 55); +0x15 = b + 10 − random(0, 20); +0x19 = 0. Kondition = +0x15, Technik = +0x16
    /// (Kaderplatz +0x10/+0x11, kopiert in 0x42EC9–0x42EEB).
    /// </summary>
    internal static void RollStartValues(Player p, RandomSource random)
    {
        p.SetAge(TransferRules.Random16(random, 18, 33));
        var b = TransferRules.Random16(random, 30, 89);
        if (b < 45 && TransferRules.Random16(random, 0, 1) != 0)
            b = TransferRules.Random16(random, 40, 89);
        p.SetTechnique((byte)(b + 10 - TransferRules.Random16(random, 0, 20)));
        p.SetForm(TransferRules.Random16(random, 45, 55));
        p.SetCondition((byte)(b + 10 - TransferRules.Random16(random, 0, 20)));
    }

    /// <summary>[ORIGINAL] Grundwerte des Rollenwerts (Datei 0x5B3BB–0x5B49D): Verteidiger 25, Stürmer 75, dazu random(0, 16).</summary>
    public const int DefenderRoleBase = 25, ForwardRoleBase = 75, RoleValueSpread = 16;

    /// <summary>
    /// Rollenwert +0x18 eines Poolplatzes. [ORIGINAL] Datei 0x5B3BB–0x5B49D: Torhüter 0 (ohne Wurf),
    /// Verteidiger 25 + random(0, 16), Stürmer 75 + random(0, 16); die Art folgt dem Index (<see cref="RoleOf"/>). Beleg
    /// <c>k11_rollenwert.py</c>. Gespeichert in <see cref="Player.RoleValue"/>.
    /// </summary>
    internal static int RollRoleValue(TransferPoolLayout layout, int index, RandomSource random) => layout.RoleOf(index) switch
    {
        PlayerRole.Goalkeeper => 0,
        PlayerRole.Defender => DefenderRoleBase + TransferRules.Random16(random, 0, RoleValueSpread),
        _ => ForwardRoleBase + TransferRules.Random16(random, 0, RoleValueSpread),
    };

    /// <summary>
    /// Grundstärken beim Listenwechsel aus den Teamwerten des Vereins. [ORIGINAL] Datei 0x4981E–0x4991C (Ov 0x118):
    /// t = 1 bei einem Nationalteam (0x128:0x20 = 0x4D2F0, Index 52 … 63), sonst 0; Kondition +0x15 = Vereinsfeld 0x19 +
    /// random(10 · t, 14) − 10, begrenzt auf 10 … 99 (0x120:0x52); Technik +0x16 = Vereinsfeld 0x1B + random(10 · t, 14) − 10,
    /// mit random(0, 4) = 0 zusätzlich + random(12, 20), begrenzt auf 10 … 99. random(0, 14) bzw. random(10, 14).
    /// Vereinsfelder eines Nationalteams: [ORIGINAL] Lader 0x2EF1B setzt Kondition/Technik aus der Ländertabelle DGROUP 0x4C4E
    /// (ohne Streuung), Deutschland ohne Bundestrainer neu gewürfelt (0x55506) – <see cref="NationalModule.NationalRatings"/> (A209).
    /// [ORIGINAL] Nationalteams: <see cref="NationalModule.NationalRatings"/> (Deutschland mit den Länderwerten der Aufstellung des
    /// Bundestrainers, 0x952C); Vereine: Vereinsfelder in der Speicherform Datenbankstärke + Abweichung
    /// (<see cref="MatchEngine.TeamValuesOf"/>, Speichermodell A842); ohne <paramref name="game"/> die Tabelle (A707,
    /// `docs/analyse/abgleich-dosbox-22b.md` Abschnitt A707, Nachbildung `a707_grundstaerken.py`).
    /// </summary>
    internal static void RollMarketStrengths(Player p, Club club, RandomSource random, GameState? game = null)
    {
        var national = club.Index is >= NationalTeams.First and <= NationalTeams.Last;
        var t = national ? 1 : 0;
        int condition, techniqueBase;
        if (national)
        {
            var (_, _, ca, ta) = game?.National.NationalRatings(club.Index) ?? NationalTeamRatings.Of(club.Index);
            (condition, techniqueBase) = (ca, ta);
        }
        else
        {
            var values = MatchEngine.TeamValuesOf(club);
            (condition, techniqueBase) = (club.Strength + values.AttackCondition, club.Strength + values.AttackTechnique);
        }
        var newCondition = Math.Clamp(condition + TransferRules.Random16(random, 10 * t, 14) - 10, 10, 99);
        var technique = techniqueBase + TransferRules.Random16(random, 10 * t, 14) - 10;
        if (TransferRules.Random16(random, 0, 4) == 0)
            technique += TransferRules.Random16(random, 12, 20);
        p.SetPoolStrengths(newCondition, Math.Clamp(technique, 10, 99), hasSlot: false); // Pool +0x15/+0x16 eines freien Platzes
    }

    /// <summary>
    /// Kaderplatz-Felder des neuen Markt-Platzes, soweit das Remake sie führt. [ORIGINAL] 0x42E4C: Energie +0x13 =
    /// random(80, 120); 0x42E6B: Nachbearbeitung 0x118:0x4D = Datei 0x4907A (Tendenz und Steuerbyte, <see cref="Player.RollTrend"/>);
    /// Datei 0x497C7–0x49803: +0x19 = random(3, 12) · 16 + random(3, 12) (Über-/Unterzahl, <see cref="HiddenSkills"/>).
    /// A708: Energie, Tendenz und +0x19 ziehen in dieser Reihenfolge aus derselben Quelle
    /// <paramref name="random"/> – im Spiel der gemeinsame Strom <see cref="GameState.OriginalRandom"/> (Listenwechsel 0x494EF).
    /// Der Markt-Platz ist ein neu angelegter Kaderplatz (<see cref="Player.ApplyNewSlot"/>):
    /// Strafen, Pokalzähler, Verletzung und +0x18 = 0, Liga-Tore/-Spiele aus dem Pool (A545).
    /// </summary>
    internal static void RollSlotFields(Player p, RandomSource random)
    {
        // [ORIGINAL] Belastung random(80, 120) (Datei 0x42E4C–0x42E5E; A184), dann 0x42E6B → 0x4907A (Tendenz);
        // A066: Kaderplatz +0x12 = Pool +0x17 (Datei 0x42EFF–0x42F06) – alles in 0x42CB1 (Squad.SlotValues.cs).
        p.ApplyNewSlot(SquadSlotRules.Roll(random), fromManager: false);
        HiddenSkills.Roll(p, random); // +0x19 wie gezogen (A185, A186), Datei 0x497C7–0x49803
    }

    /// <summary>
    /// Form des Poolspielers beim Listenwechsel (Füllen). [ORIGINAL] Pool +0x17 = random(45, 55); der neue Kaderplatz übernimmt sie
    /// (<see cref="RollSlotFields"/>, Datei 0x42EFF–0x42F06). Eine abweichende Poolform nach einer Verletzung
    /// (<see cref="Player.PoolForm"/>) wird dabei überschrieben.
    /// </summary>
    internal static void RollPoolForm(Player p, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(p);
        p.SetForm(TransferRules.Random16(random, 45, 55));
        p.SetPoolForm(null); // die gewürfelte Form ist die Poolform, eine alte abweichende verfällt
    }

    /// <summary>
    /// Index eines Poolspielers für den Listenwechsel. [ORIGINAL] Datei 0x495D8–0x9628: random(1, 179), mit random(0, 5) = 0
    /// stattdessen random(180, 199) (Nationalspieler); bei anderer Poolgröße die Bereiche von <paramref name="layout"/>.
    /// </summary>
    internal static int DrawIndex(TransferPoolLayout layout, RandomSource random)
    {
        var index = TransferRules.Random16(random, 1, layout.LeagueLast);
        if (TransferRules.Random16(random, 0, 5) == 0)
            index = TransferRules.Random16(random, layout.FirstNational, layout.Last);
        return index;
    }

    /// <summary>Index im Pool des Originals (<see cref="TransferPoolLayout.Original"/>).</summary>
    internal static int DrawIndex(RandomSource random) => DrawIndex(TransferPoolLayout.Original, random);

    /// <summary>
    /// Ersatzverein für die Grundstärken, wenn der Poolverein ein Team mit Manager ist. [ORIGINAL] Datei 0x496BA–0x496EB:
    /// random(0x7C6[2l], 0x7C7[2l]) (0 … 11, 12 … 23, 24 … 35) zieht einen Vereinssatz der Liga l = <see cref="StandInLeague"/>, bis
    /// ein Verein ohne Manager getroffen ist. Der Poolverein (+0x1D) bleibt. Der Satz ist im Remake die Stelle in der Satzfolge
    /// der Liga (<see cref="SeasonModule.LeagueSlots"/>).
    /// </summary>
    /// <param name="slots">Vereine der Liga in Satzfolge.</param>
    internal static int StandIn(int club, League league, IReadOnlyList<int> slots, Func<int, bool> managed, RandomSource random)
    {
        var first = 12 * (int)league;
        for (var attempt = 0; attempt < 10_000; attempt++)
        {
            var at = TransferRules.Random16(random, first, first + 11) - first;
            if (at < slots.Count && !managed(slots[at]))
                return slots[at];
        }
        return club; // [REMAKE] alle Vereine der Liga mit Manager (nur synthetisch denkbar)
    }

    /// <summary>
    /// Liga, aus der <see cref="StandIn"/> den Ersatzverein zieht. [ORIGINAL] Datei 0x49683–0x496B5: erste Liga l mit Start
    /// DGROUP 0x7C0[l] ≤ Satz &lt; Start + 12 (0x7B1), also die heutige Liga des Vereins; ohne Liga (Land des Bundestrainers) 2. Im
    /// Original läuft die Suche im Schleifenzähler [bp−2] des Listenwechsels, im Spiel nicht (<see cref="TransferMarket.ChangeList"/>).
    /// </summary>
    public static League StandInLeague(Club club) => club.League ?? League.Oberliga;
}
