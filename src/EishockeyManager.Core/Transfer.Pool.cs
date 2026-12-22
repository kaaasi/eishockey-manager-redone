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
    /// (<see cref="TransferMarket.StartPoolSeason"/>), weil der Spieler im Kader des Computervereins weiterlebt.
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
    /// <c>GameState.WriteSquadsAndPool</c>).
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
    public static void RollStartValues(Player p, RandomSource random)
    {
        p.Age = TransferRules.Random16(random, 18, 33);
        var b = TransferRules.Random16(random, 30, 89);
        if (b < 45 && TransferRules.Random16(random, 0, 1) != 0)
            b = TransferRules.Random16(random, 40, 89);
        p.Technique = (byte)(b + 10 - TransferRules.Random16(random, 0, 20));
        p.Form = TransferRules.Random16(random, 45, 55);
        p.Condition = (byte)(b + 10 - TransferRules.Random16(random, 0, 20));
    }

    /// <summary>[ORIGINAL] Grundwerte des Rollenwerts (Datei 0x5B3BB–0x5B49D): Verteidiger 25, Stürmer 75, dazu random(0, 16).</summary>
    public const int DefenderRoleBase = 25, ForwardRoleBase = 75, RoleValueSpread = 16;

    /// <summary>
    /// Rollenwert +0x18 eines Poolplatzes. [ORIGINAL] Datei 0x5B3BB–0x5B49D: Torhüter 0 (ohne Wurf),
    /// Verteidiger 25 + random(0, 16), Stürmer 75 + random(0, 16); die Art folgt dem Index (<see cref="RoleOf"/>). Beleg
    /// <c>k11_rollenwert.py</c>. Gespeichert in <see cref="Player.RoleValue"/>.
    /// </summary>
    public static int RollRoleValue(TransferPoolLayout layout, int index, RandomSource random) => layout.RoleOf(index) switch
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
    /// (ohne Streuung), Deutschland ohne Bundestrainer neu gewürfelt (0x55506) – <see cref="GameState.NationalRatings"/> (A209).
    /// [ORIGINAL] Nationalteams: <see cref="GameState.NationalRatings"/> (Deutschland mit den Länderwerten der Aufstellung des
    /// Bundestrainers, 0x952C); Vereine: Vereinsfelder in der Speicherform Datenbankstärke + Abweichung
    /// (<see cref="MatchEngine.TeamValuesOf"/>, Speichermodell A842); ohne <paramref name="game"/> die Tabelle (A707,
    /// `docs/analyse/abgleich-dosbox-22b.md` Abschnitt A707, Nachbildung `a707_grundstaerken.py`).
    /// </summary>
    public static void RollMarketStrengths(Player p, Club club, RandomSource random, GameState? game = null)
    {
        var national = club.Index is >= NationalTeams.First and <= NationalTeams.Last;
        var t = national ? 1 : 0;
        int condition, techniqueBase;
        if (national)
        {
            var (_, _, ca, ta) = game?.NationalRatings(club.Index) ?? NationalTeamRatings.Of(club.Index);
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
    public static void RollSlotFields(Player p, RandomSource random)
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
    public static void RollPoolForm(Player p, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(p);
        p.Form = TransferRules.Random16(random, 45, 55);
        p.PoolForm = null; // die gewürfelte Form ist die Poolform, eine alte abweichende verfällt
    }

    /// <summary>
    /// Index eines Poolspielers für den Listenwechsel. [ORIGINAL] Datei 0x495D8–0x9628: random(1, 179), mit random(0, 5) = 0
    /// stattdessen random(180, 199) (Nationalspieler); bei anderer Poolgröße die Bereiche von <paramref name="layout"/>.
    /// </summary>
    public static int DrawIndex(TransferPoolLayout layout, RandomSource random)
    {
        var index = TransferRules.Random16(random, 1, layout.LeagueLast);
        if (TransferRules.Random16(random, 0, 5) == 0)
            index = TransferRules.Random16(random, layout.FirstNational, layout.Last);
        return index;
    }

    /// <summary>Index im Pool des Originals (<see cref="TransferPoolLayout.Original"/>).</summary>
    public static int DrawIndex(RandomSource random) => DrawIndex(TransferPoolLayout.Original, random);

    /// <summary>
    /// Ersatzverein für die Grundstärken, wenn der Poolverein ein Team mit Manager ist. [ORIGINAL] Datei 0x496BA–0x496EB:
    /// random(0x7C6[2l], 0x7C7[2l]) (0 … 11, 12 … 23, 24 … 35) zieht einen Vereinssatz der Liga l = <see cref="StandInLeague"/>, bis
    /// ein Verein ohne Manager getroffen ist. Der Poolverein (+0x1D) bleibt. Der Satz ist im Remake die Stelle in der Satzfolge
    /// der Liga (<see cref="GameState.LeagueSlots"/>).
    /// </summary>
    /// <param name="slots">Vereine der Liga in Satzfolge.</param>
    public static int StandIn(int club, League league, IReadOnlyList<int> slots, Func<int, bool> managed, RandomSource random)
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
    /// DGROUP 0x7C0[l] ≤ Satz &lt; Start + 12 (0x7B1), also die heutige Liga des Vereins; ohne Liga (Land des Bundestrainers) 2. Die
    /// Suche läuft im Schleifenzähler [bp−2] des Listenwechsels (<see cref="TransferMarket.ChangeList"/>).
    /// </summary>
    public static League StandInLeague(Club club) => club.League ?? League.Oberliga;
}

public sealed partial class TransferMarket
{
    private readonly List<PoolSlot> _pool = [];
    private readonly List<PoolDatabaseName> _databaseNames = [];

    /// <summary>Spielerpool (Index 1 … Größe − 1) in Indexreihenfolge; leer in Spielständen vor bis zum ersten Listenwechsel.</summary>
    public IReadOnlyList<PoolSlot> Pool => _pool;

    /// <summary>Aufteilung des Pools nach seiner Größe (ohne Pool die des Originals).</summary>
    public TransferPoolLayout PoolLayout => _pool.Count == 0 ? TransferPoolLayout.Original : TransferPoolLayout.For(_pool.Count + 1);

    /// <summary>Spieler der Datenbank je Verein und Kaderplatz, festgehalten vor dem Aufbau der Kader (Quelle der Poolnamen).</summary>
    public IReadOnlyList<PoolDatabaseName> DatabaseNames => _databaseNames;

    /// <summary>Poolspieler, die nicht in einem Kader, bei den Vertragslosen oder im Ruhestand stehen (frei oder auf dem Markt).</summary>
    public IEnumerable<Player> PoolPlayers => _pool.Where(s => s.Owner != PoolOwner.Taken).Select(s => s.Player);

    private PoolSlot? SlotOf(Player player) => _pool.FirstOrDefault(s => ReferenceEquals(s.Player, player));

    /// <summary>Poolindex eines Spielers (1 … Größe − 1) oder <see cref="int.MaxValue"/>, wenn er im Pool nicht steht.</summary>
    internal int PoolIndexOf(Player player) => SlotOf(player)?.Index ?? int.MaxValue;

    /// <summary>
    /// Spielstart, vor dem Aufbau der Kader (<see cref="SquadSetup.Initialize"/>): Datenbankspieler festhalten, den Pool
    /// bauen (<see cref="BuildPool"/>) und die so vergebenen Datenbankspieler aus den Kadern der Computervereine nehmen.
    /// Jeder Name steht nur einmal im Spiel, wie im Original, wo Computervereine
    /// keine Spieler haben. Fehlende Plätze ergänzt der Kaderaufbau wie bisher. [ORIGINAL] (A212): Der Pool
    /// zieht aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/> (Poolaufbau 0x5AF50, Aufruf Datei 0x29896 in der
    /// Spielvorbereitung 0x28165). Der Spielstart selbst nutzt <see cref="ReserveStartPool"/> (Kaderplätze der Manager im
    /// Poolaufbau, Nationalspieler erst nach der Managerschleife). Spieler werden über
    /// ihre ID unterschieden; gleiche Namen bleiben möglich, wenn eine geänderte Datenbank sie enthält.
    /// </summary>
    /// <param name="managerSlots">Plätze der Managerkader vormerken (<see cref="BuildPool"/>). Der Import
    /// (<see cref="SquadSetup.Initialize"/> mit <c>forImport</c>) ersetzt Pool und Managerkader aus dem Spielstand und baut den
    /// Pool des Nachspielens ohne sie – damit die Ersatzspieler der Computerkader gleich bleiben.</param>
    public void ReservePool(GameState game, TransferPoolLayout? layout = null, bool managerSlots = true)
    {
        ArgumentNullException.ThrowIfNull(game);
        CaptureDatabaseNames(game);
        BuildPool(game, game.OriginalRandom, layout ?? TransferPoolLayout.Original, new HashSet<string>(), managerSlots);
        RemovePoolNamesFromSquads(game, _ => true);
    }

    /// <summary>
    /// Spielstart: Pool wie <see cref="ReservePool"/>, aber in der Reihenfolge des Originals –
    /// [ORIGINAL] 0x5AF50 legt zwischen den Startwerten und den Talenten die Kaderplätze der Manager an (Datei 0x5B0BB–0x5B2BE,
    /// <see cref="RollStartSquads"/>); die Nationalspieler benennt erst <see cref="RenameStartNationals"/> nach der Managerschleife
    /// (Datei 0x2A0B5). Alle Würfe aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/>.
    /// </summary>
    /// <returns>Namen, die außerhalb des Pools vergeben sind (gezogene Namen leerer Kaderplätze).</returns>
    internal HashSet<string> ReserveStartPool(GameState game)
    {
        ArgumentNullException.ThrowIfNull(game);
        CaptureDatabaseNames(game);
        var held = new HashSet<string>();
        BuildPool(game, game.OriginalRandom, TransferPoolLayout.Original, held, managerSlots: true, start: true);
        // Die Plätze der Nationalspieler tragen bis zum Benennen (RenameStartNationals) vorläufige Liganamen: deren Spieler
        // bleiben in ihren Kadern.
        var nationals = PoolLayout.NationalNaming.Start;
        RemovePoolNamesFromSquads(game, s => s.Index < nationals);
        return held;
    }

    /// <summary>
    /// Spielstart nach der Managerschleife: Nationalspieler des Pools benennen. [ORIGINAL] Datei 0x2A0B5 → 0x5ACA0 mit Art 0, nach
    /// Platzwahl und Startwerten aller Manager (Datei 0x29B57–0x2A0A3); aus dem gemeinsamen Strom.
    /// </summary>
    internal void RenameStartNationals(GameState game, HashSet<string> held)
    {
        Rename(game, nationals: true, game.OriginalRandom, held, exchange: false);
        AssignPoolIds(game);
        var nationals = PoolLayout.NationalNaming.Start;
        RemovePoolNamesFromSquads(game, s => s.Index >= nationals);
    }

    private void AssignPoolIds(GameState game)
    {
        foreach (var slot in _pool.Where(s => s.Player.Id == 0 && game.NextPlayerId > 1 && !IsPlaceholder(s)))
            game.AssignPlayerId(slot.Player);
    }

    /// <summary>Die vom Pool vergebenen Datenbankspieler aus den Kadern der Computervereine nehmen (jeder Name nur einmal).</summary>
    private void RemovePoolNamesFromSquads(GameState game, Func<PoolSlot, bool> filter)
    {
        foreach (var slot in _pool.Where(filter))
        {
            var club = game.Clubs[slot.Club];
            if (slot.Owner != PoolOwner.Free || IsManaged(game, club))
                continue;
            if (club.Players.FirstOrDefault(p => p.Name == slot.Player.Name) is { } taken)
            {
                club.RemovePlayer(taken);
                club.Lineup.FillGaps(club.Players);
            }
        }
    }

    /// <summary>
    /// Kaderplätze der Datenbank aus den Kadern beim Spielstart (<see cref="NewGame"/> übernimmt die Datenbankspieler je Art in
    /// Platzreihenfolge). [APPROX] Leere Plätze sind nicht mehr bekannt: Platz = Anfang der Art + laufende Nummer.
    /// </summary>
    private void CaptureDatabaseNames(GameState game)
    {
        _databaseNames.Clear();
        foreach (var club in game.Clubs)
            foreach (var role in Enum.GetValues<PlayerRole>())
            {
                var start = SlotStart(role);
                var players = club.Players.Where(p => p.Role == role && p.Name.Length > 0).ToList();
                for (var j = 0; j < players.Count && start + j < SlotBounds[(int)RoleIndex(role) + 1]; j++)
                    _databaseNames.Add(new PoolDatabaseName { Club = club.Index, Slot = start + j, Name = players[j].Name });
            }
    }

    private static int RoleIndex(PlayerRole role) => role switch
    {
        PlayerRole.Goalkeeper => 0,
        PlayerRole.Defender => 1,
        _ => 2,
    };

    private static int SlotStart(PlayerRole role) => SlotBounds[RoleIndex(role)];

    /// <summary>Namen, die außerhalb des Pools vergeben sind: Kader, Vertragslose, Laufbahnende.</summary>
    private HashSet<string> HeldNames(GameState game) =>
        game.Clubs.SelectMany(c => c.Players).Concat(FreeAgents).Concat(game.RetiredPlayers)
            .Where(p => SlotOf(p) is null).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

    /// <summary>Datenbankname auf (Verein, Kaderplatz), der noch nicht außerhalb des Pools vergeben ist; sonst null (leerer Platz).</summary>
    private static string? NameAt(Dictionary<(int Club, int Slot), string> names, HashSet<string> held, int club, int slot) =>
        names.TryGetValue((club, slot), out var name) && !held.Contains(name) ? name : null;

    private Dictionary<(int Club, int Slot), string> NameMap() =>
        _databaseNames.GroupBy(n => (n.Club, n.Slot)).ToDictionary(g => g.Key, g => g.First().Name);

    /// <summary>
    /// Pool bauen. [ORIGINAL] Spielvorbereitung 0x5AF50 (66C3:0730): Startwerte je Index (<see cref="TransferPoolRules.RollStartValues"/>),
    /// dann je Index Talent +0x12 = random(0, 9) und für noch namenlose Plätze ein Datenbankname (0x5AAA0,
    /// <see cref="NameFromLeague"/>), dann die Rollenwerte (<see cref="TransferPoolRules.RollRoleValue"/>), zuletzt die
    /// Nationalspieler (0x2A0B5 → 0x5ACA0 mit Art 0, <see cref="Rename(GameState, bool, RandomSource, HashSet{string}, bool)"/>).
    /// [ORIGINAL] Zwischen Startwerten und Talenten belegt 0x5AF50 je Manager und Art die Plätze der
    /// Managerkader (Datei 0x5B0BB–0x5B2BE, <see cref="ManagerSquadIndices"/>); das Benennen (0x5AAA0, 0x5ACA0) überspringt sie, sie
    /// gehören dem Manager. Hier werden sie als vergeben vorgemerkt (Platzhalter ohne Namen, Verein = Managerverein);
    /// die Spieler setzt <see cref="SeatManagerSquads"/> nach dem Kaderaufbau ein. [REMAKE] Das Remake baut die Kader wie bisher
    /// aus der Datenbank (Namen, Werte, Alter aus <see cref="SquadSetup"/>); der Zufall des Alters random(19, 31) (Datei
    /// 0x5B1F5–0x5B20C) wird hier nicht verbraucht. Größe nach <paramref name="layout"/>.
    /// </summary>
    /// <param name="start">Spielstart (<see cref="ReserveStartPool"/>): Kaderplätze der Manager an der Stelle des Originals
    /// anlegen und würfeln (<see cref="RollStartSquads"/>), Nationalspieler nicht benennen.</param>
    internal void BuildPool(GameState game, RandomSource random, TransferPoolLayout layout, HashSet<string> held, bool managerSlots = true,
        bool start = false)
    {
        _pool.Clear();
        for (var i = 1; i < layout.Size; i++)
        {
            var p = new Player { Name = "", Role = layout.RoleOf(i), ContractYears = 0 };
            TransferPoolRules.RollStartValues(p, random);
            _pool.Add(new PoolSlot { Index = i, Player = p, Club = 0, Owner = PoolOwner.Free });
        }
        // A411: [ORIGINAL] auch im Modus „nur Weltkugel“ – 0x5AF50 legt die Kaderplätze ohne
        // Modusabfrage an (DGROUP 0xD0B9 liest der Poolaufbau nur in Datei 0x5B362/0x5B54F/0x5B5C2 für den Verein +0x1D);
        // FILE18/19/54/80 (Modus 1): Satz 0 auf Pool 2–3, 22–31, 98–110, Besitzer 0 (a411_pool_satz0.py).
        foreach (var (manager, _, index) in managerSlots ? ManagerSquadIndices(game, layout, start) : [])
        {
            var slot = _pool[index - 1];
            slot.Owner = PoolOwner.Taken; // Platzhalter: Name leer bis zum Einsetzen
            slot.Club = game.Managers[manager].ClubIndex;
        }
        var names = NameMap();
        if (start)
            RollStartSquads(game, random, layout, names, held);
        var (defenders, forwards) = layout.LeagueRoleStarts;
        var role = 0;
        foreach (var slot in _pool)
        {
            if (slot.Index == defenders || slot.Index == forwards) // [ORIGINAL] Grenzen DGROUP 0x382: 21, 97, 200
                role++;
            slot.Player.Talent = TransferRules.Random16(random, 0, 9);
            if (slot.Player.Name.Length == 0 && slot.Owner == PoolOwner.Free)
                NameFromLeague(game, slot, role, random, names, held);
        }
        foreach (var slot in _pool)
            slot.Player.RoleValue = TransferPoolRules.RollRoleValue(layout, slot.Index, random);
        if (!start)
            Rename(game, nationals: true, random, held, exchange: false);
        AssignPoolIds(game);
    }

    /// <summary>
    /// Kaderplätze der Manager beim Spielstart. [ORIGINAL] Datei 0x5B0BB–0x5B2BE im Poolaufbau
    /// 0x5AF50, je Manager, Art und Platz aus dem gemeinsamen Strom: Name vom Datenbankplatz des Vereins (0x5AA34, Datei 0x5B129)
    /// oder für einen leeren Platz ein gezogener Name (0x5AAA0, Datei 0x5B190; <see cref="DrawLeagueName"/>); Kaderplatz
    /// 0x42CB1 mit Laufzeit 2 (Datei 0x5B1CD: Belastung random(80, 120) Datei 0x42E4C, Tendenz und Steuerbyte Datei 0x42E6B →
    /// 0x4907A); Alter random(19, 31) (Datei 0x5B1F5); +0x19 = random(3, 12) · 16 + random(3, 12) (Datei 0x5B218, 0x5B245).
    /// [REMAKE] Der gezogene Datenbankspieler verlässt den Kader seines Computervereins (im Original hat der keine Spieler; jeder
    /// Name nur einmal im Spiel); ohne freien Namen heißt der Platz „SPIELER n“.
    /// </summary>
    private void RollStartSquads(GameState game, RandomSource random, TransferPoolLayout layout,
        Dictionary<(int Club, int Slot), string> names, HashSet<string> held)
    {
        var placeholders = new SquadSetup.NameDraw(game);
        foreach (var squad in ManagerSquadIndices(game, layout, beforePlacement: true).GroupBy(x => x.Manager))
        {
            var manager = squad.Key;
            var club = game.Clubs[game.Managers[manager].ClubIndex];
            var setup = manager < game.Setup.Managers.Count ? game.Setup.Managers[manager] : new ManagerSetup();
            SquadSetup.BuildManagedSquad(club, SquadSetup.ManagedSquadSize(SquadLeague(club, setup, beforePlacement: true)),
                role =>
                {
                    if (DrawLeagueName(game, RoleIndex(role), random, names, held) is not { } drawn)
                        return placeholders.Placeholder(role);
                    held.Add(drawn.Name);
                    var from = game.Clubs[drawn.Club];
                    var taken = from.Players.FirstOrDefault(p => p.Name == drawn.Name);
                    if (taken is not null)
                    {
                        from.RemovePlayer(taken);
                        from.Lineup.FillGaps(from.Players);
                    }
                    return new Player { Name = drawn.Name, Role = role, IsForeigner = taken?.IsForeigner ?? false };
                },
                p =>
                {
                    p.ContractYears = SquadSetup.StartContractYears;
                    p.Strain = TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax);
                    p.RollTrend(random);
                    p.Age = TransferRules.Random16(random, SquadSetup.MinAge, SquadSetup.MaxAge);
                    HiddenSkills.Roll(p, random);
                });
        }
    }

    /// <summary>Vorgemerkter Platz eines Managerkaders, dessen Spieler noch nicht eingesetzt ist (<see cref="BuildPool"/>).</summary>
    private static bool IsPlaceholder(PoolSlot slot) => slot.Owner == PoolOwner.Taken && slot.Player.Name.Length == 0;

    /// <summary>
    /// Poolplätze der Startkader. [ORIGINAL] Datei 0x5B0BB–0x5B2BE: je Manager m (Reihenfolge der Manager) und Art a (Torhüter,
    /// Verteidiger, Stürmer) so viele Plätze wie <see cref="SquadSetup.ManagedSquadSize"/>; Index = DGROUP 0x382[a] − Zähler[a] + 1,
    /// danach Zähler − 1 (Datei 0x5B0E1–0x5B107), Zähler DGROUP 0x15C (Start 20, 76, 103) laufen über alle Manager weiter: Manager 0
    /// in der Bundesliga Torhüter 2–3, Verteidiger 22–31, Stürmer 98–110, Manager 1 schließt an (FILE01, FILE09, FILE12). Die
    /// Größe richtet sich nach der Liga des Vereins (wie <c>SquadSetup.StartLeagues</c>). Bei anderer Poolgröße beginnt jede Art
    /// beim zweiten Platz ihres Bereichs (<see cref="TransferPoolLayout.LeagueRoleStarts"/>); Plätze jenseits des Pools entfallen.
    /// </summary>
    /// <param name="beforePlacement">Spielstart vor der Platzwahl (Datei 0x29C91 liegt nach dem Pool): Ein fest gewählter Verein
    /// steht dann noch nicht in der Start-Liga; es gilt die Start-Liga der Spielvorbereitung ([ORIGINAL] DGROUP 0x11A, Datei
    /// 0x5B289).</param>
    internal static IEnumerable<(int Manager, PlayerRole Role, int Index)> ManagerSquadIndices(GameState game, TransferPoolLayout layout,
        bool beforePlacement = false)
    {
        var (defenders, forwards) = layout.LeagueRoleStarts;
        var next = new[] { 2, defenders + 1, forwards + 1 };
        var seen = new HashSet<int>();
        for (var m = 0; m < game.Managers.Count; m++)
        {
            var club = game.Clubs[game.Managers[m].ClubIndex];
            if (!seen.Add(club.Index))
                continue;
            var setup = m < game.Setup.Managers.Count ? game.Setup.Managers[m] : new ManagerSetup();
            var (g, d, f) = SquadSetup.ManagedSquadSize(SquadLeague(club, setup, beforePlacement));
            var counts = new[] { g, d, f };
            for (var a = 0; a < 3; a++)
                for (var k = 0; k < counts[a]; k++, next[a]++)
                    if (next[a] < layout.Size)
                        yield return (m, a switch { 0 => PlayerRole.Goalkeeper, 1 => PlayerRole.Defender, _ => PlayerRole.Forward }, next[a]);
        }
    }

    private static League SquadLeague(Club club, ManagerSetup setup, bool beforePlacement) =>
        beforePlacement && setup.ClubIndex is not null ? setup.StartLeague : club.League ?? setup.StartLeague;

    /// <summary>
    /// Spieler der Managerkader in ihre Poolplätze einsetzen, Besitzer „vergeben“ (Spielstart, nur die
    /// vorgemerkten Plätze); danach steht jeder Spieler mit Kaderplatz in einem der Plätze 1–199
    /// (<c>docs/formate/spielstand-original.md</c>, „Managerkader im Spielerpool“).
    /// <list type="number">
    /// <item>[ORIGINAL] Startkader: der k-te Spieler einer Art im Kader auf den k-ten Platz dieser Art (<see cref="ManagerSquadIndices"/>,
    ///   Datei 0x5B0BB–0x5B2BE; FILE01: Satz 0 verweist in Platzfolge auf diese Indizes).</item>
    /// <item>[APPROX] Übrige Platzhalter (kleinerer Kader) werden freie Plätze „POOLSPIELER n“, die das Umbenennen neu benennt.</item>
    /// </list>
    /// Spieler unterscheidet das Remake über ihre ID; der Platz übernimmt den Kaderspieler selbst (Werte, Alter, Name). Der frühere
    /// dritte Schritt für Kaderspieler ohne Platz (Altstände vor) hatte seit dem Entfallen der Migrationen keinen
    /// Aufrufer mehr und ist entfallen.
    /// </summary>
    internal void SeatManagerSquads(GameState game)
    {
        var layout = PoolLayout;
        var seated = new HashSet<Player>(_pool.Select(s => s.Player), ReferenceEqualityComparer.Instance);
        var queues = new Dictionary<(int Club, PlayerRole Role), Queue<Player>>();
        Queue<Player> QueueOf(int club, PlayerRole role)
        {
            if (!queues.TryGetValue((club, role), out var q))
                queues[(club, role)] = q = new Queue<Player>(game.Clubs[club].Players.Where(p => p.Role == role && !seated.Contains(p)));
            return q;
        }
        foreach (var (manager, role, index) in ManagerSquadIndices(game, layout))
        {
            var slot = _pool[index - 1];
            if (!IsPlaceholder(slot))
                continue;
            var club = game.Managers[manager].ClubIndex;
            if (QueueOf(club, role).TryDequeue(out var player))
            {
                // [ORIGINAL] Der Kaderplatz ist der Poolplatz: Talent +0x12 = random(0, 9) aus dem Poolaufbau (Datei 0x5B2E8) gilt
                // auch für die Plätze der Manager (vorher eigene Quelle).
                player.Talent = slot.Player.Talent;
                Seat(slot, player, club, seated);
            }
        }
        foreach (var slot in _pool.Where(IsPlaceholder))
        {
            Rename(game, slot, $"POOLSPIELER {slot.Index}");
            if (slot.Player.Id == 0 && game.NextPlayerId > 1)
                game.AssignPlayerId(slot.Player);
            slot.Owner = PoolOwner.Free;
        }
    }

    private static void Seat(PoolSlot slot, Player player, int club, HashSet<Player> seated)
    {
        slot.Player = player;
        slot.Club = club;
        slot.Owner = PoolOwner.Taken;
        seated.Add(player);
    }

    /// <summary>
    /// Name eines namenlosen Platzes. [ORIGINAL] Datei 0x5AAA0 (66C3:0280): Kaderplatz s = random(DGROUP 0x164[k],
    /// 0x165[k] − 1) mit k = Art (0, 2, 12, 25); Verein c = random(0, 11), nach einem doppelten Namen einmal random(0, 35)
    /// (Merker DGROUP 0x55EE); Managerverein verworfen; leerer Name → neuer Versuch; Name schon im Pool → Merker, neuer
    /// Versuch; danach +0x1D = c. [REMAKE] Gibt es keinen freien Datenbanknamen dieser Art mehr (synthetische Datenbank,
    /// Spielstand vor), heißt der Platz „POOLSPIELER n“ und gehört dem n-ten Verein der Bundesliga ohne Manager.
    /// </summary>
    private void NameFromLeague(GameState game, PoolSlot slot, int role, RandomSource random,
        Dictionary<(int Club, int Slot), string> names, HashSet<string> held)
    {
        if (DrawLeagueName(game, role, random, names, held) is { } drawn)
        {
            Rename(game, slot, drawn.Name);
            slot.Club = drawn.Club;
            return;
        }
        Rename(game, slot, $"POOLSPIELER {slot.Index}");
        var club = (slot.Index - 1) % 12;
        for (var k = 0; k < 36 && IsManaged(game, game.Clubs[club]); k++)
            club = (club + 1) % 36;
        slot.Club = club;
    }

    /// <summary>
    /// Würfe von 0x5AAA0 (siehe <see cref="NameFromLeague"/>): freier Datenbankname der Art und sein Verein; null, wenn es keinen
    /// gibt (dann ohne Wurf).
    /// </summary>
    private (string Name, int Club)? DrawLeagueName(GameState game, int role, RandomSource random,
        Dictionary<(int Club, int Slot), string> names, HashSet<string> held)
    {
        bool Available(int c, int s) => NameAt(names, held, c, s) is { } n && _pool.All(o => o.Player.Name != n);
        var possible = Enumerable.Range(0, 36).Where(c => !IsManaged(game, game.Clubs[c]))
            .Any(c => Enumerable.Range(SlotBounds[role], SlotBounds[role + 1] - SlotBounds[role]).Any(s => Available(c, s)));
        if (!possible)
            return null;
        var wide = false;
        for (var attempt = 0; attempt < 100_000; attempt++)
        {
            var s = TransferRules.Random16(random, SlotBounds[role], SlotBounds[role + 1] - 1);
            int c;
            do
                c = TransferRules.Random16(random, 0, wide ? 35 : 11);
            while (IsManaged(game, game.Clubs[c]));
            var name = NameAt(names, held, c, s);
            if (name is null)
                continue;
            if (_pool.Any(o => o.Player.Name == name))
            {
                wide = true;
                continue;
            }
            return (name, c);
        }
        return null;
    }

    /// <summary>Grenzen der Kaderplätze je Art in der Datenbank. [ORIGINAL] DGROUP 0x164 bzw. 0x55F0: 0, 2, 12, 25.</summary>
    private static readonly int[] SlotBounds = [0, 2, 12, 25];

    /// <summary>
    /// Neue Namen und Vereine der freien Plätze einer Art. [ORIGINAL] Datei 0x5ACA0 (0x140:0x48) mit Satz DGROUP 0x55F4 + 6 · Art:
    /// Art 0 Indizes 179 … 199, Vereine 52 … 63 (DGROUP 0x6AD … + 11), Wechsel der Kaderart bei 184 und 191; Art 1 Indizes
    /// 1 … 179, Vereine 0 … 23, Wechsel bei 21 und 97 (bei anderer Poolgröße nach <see cref="TransferPoolLayout"/>). Nur Plätze
    /// mit Besitzer 6, deren Verein (+0x1D) kein Managerverein ist. Je Platz: Verein c = random(lo, hi), Kaderplatz s =
    /// random(Anfang, Ende − 1) der Art, mit random(0, 15) = 0 stattdessen random(0, 1) (ein Torhütername); leerer Name → neuer
    /// Versuch; Name schon an einem anderen Platz der Art → neuer Versuch; dann Name und +0x1D = c. Gerufen in der
    /// Spielvorbereitung (nur Art 0, 0x2A0B5) und beim Saisonwechsel (Art 0, dann Art 1, 0x56467).
    /// [APPROX] Jeder Name nur einmal im Spiel:
    /// <list type="bullet">
    /// <item>Steht der Datenbankspieler im Kader eines Computervereins und hat er die Art des Platzes, tauschen Pool und Kader:
    ///   Er wird Poolspieler (mit den Werten des Platzes, der bisherige bekommt die des Kaderplatzes), der bisherige
    ///   Poolspieler übernimmt seinen Kaderplatz;
    ///   einer anderen Art (Torhütername mit random(0, 15) = 0) oder ein Poolspieler, dessen Laufbahn am nächsten Saisonwechsel enden kann (ab
    ///   <see cref="SquadRules.CareerEndMin"/> Jahren: erst altern, dann Alter &gt; random(37, 42), Datei 0x274A7/0x2788F), verwirft den Versuch. Im Original hat der
    ///   Computerverein keine Spieler; so bleiben Kadergröße, Namen und IDs eindeutig.</item>
    /// <item>Steht er in einem Managerkader, bei den Vertragslosen, im Ruhestand, ist er geliehen oder nominiert, gilt der Platz
    ///   als leer.</item>
    /// <item>Ein Name an einem anderen Poolplatz verwirft den Versuch immer (das Original lässt freie Plätze mit größerem Index
    ///   zu, die danach selbst umbenannt werden); gibt es im Bereich keinen freien Namen, bleibt der Platz.</item>
    /// </list>
    /// Die Sonderprüfung gegen DGROUP 0x6AC (Startwert 56 = Deutschland, nur ohne Manager verworfen) ist nicht abgebildet –
    /// FILE05 zeigt einen Poolspieler Deutschlands.
    /// </summary>
    private void Rename(GameState game, bool nationals, RandomSource random, HashSet<string> held, bool exchange)
    {
        var layout = PoolLayout;
        var naming = layout.NationalNaming;
        var leagueStarts = layout.LeagueRoleStarts;
        var (start, end, first, second, lo, hi) = nationals
            ? (naming.Start, layout.Size, naming.Defenders, naming.Forwards, NationalTeams.First, NationalTeams.Last)
            : (1, layout.LeagueLast + 1, leagueStarts.Defenders, leagueStarts.Forwards, 0, 23);
        var names = NameMap();
        // Spieler der Computerkader im Bereich, die getauscht werden dürfen.
        var squads = new Dictionary<string, (Club Club, Player Player)>(StringComparer.Ordinal);
        foreach (var club in game.Clubs.Where(c => exchange && c.Index >= lo && c.Index <= hi && !IsManaged(game, c)))
            foreach (var p in club.Players.Where(p => !p.OnLoan && p.Loan is null && game.NationalCoach?.Contains(p) != true))
                squads.TryAdd(p.Name, (club, p));
        var blocked = new HashSet<string>(held, StringComparer.Ordinal);
        blocked.ExceptWith(squads.Keys);
        var poolNames = _pool.Select(o => o.Player.Name).ToHashSet(StringComparer.Ordinal);
        var candidates = names.Where(kv => kv.Key.Club >= lo && kv.Key.Club <= hi && !blocked.Contains(kv.Value))
            .Select(kv => kv.Value).ToHashSet(StringComparer.Ordinal);
        var role = 0;
        for (var i = start; i < end; i++)
        {
            if (i == first || i == second)
                role++;
            var slot = _pool[i - 1];
            if (slot.Owner != PoolOwner.Free || IsManaged(game, game.Clubs[slot.Club]))
                continue;
            // [ORIGINAL] N1: 0x5ACA0 holt den Namen in einen Puffer von 0x14 Byte (Datei
            // 0x5AE29–0x5AE40) und kopiert ihn ganz an den Platz (Datei 0x5AED6–0x5AEFC): Byte 18 des Datenbanksatzes ist immer 0,
            // also Talent +0x12 = 0 – auch beim gleichen Namen und beim Tausch (der neue Poolspieler bekommt den Platzwert 0).
            // FILE78: alle 144 freien Plätze Talent 0; FILE01/09/12/75: Nationalplätze 179–199 Talent 0.
            slot.Player.Talent = 0;
            if (!candidates.Any(n => !poolNames.Contains(n)))
                continue;
            for (var attempt = 0; attempt < 100_000; attempt++)
            {
                var c = TransferRules.Random16(random, lo, hi);
                var s = TransferRules.Random16(random, SlotBounds[role], SlotBounds[role + 1] - 1);
                if (TransferRules.Random16(random, 0, 15) == 0)
                    s = TransferRules.Random16(random, 0, 1);
                var name = NameAt(names, blocked, c, s);
                if (name is null || poolNames.Contains(name))
                    continue;
                var old = slot.Player;
                // Der Kader behält seine Besetzung je Art: getauscht wird nur innerhalb der Art.
                // Ein Poolspieler, dessen Laufbahn am nächsten Saisonwechsel enden kann (A232), kommt in keinen Kader.
                if (squads.TryGetValue(name, out var same)
                    && (same.Player.Role != old.Role || old.Age >= SquadRules.CareerEndMin))
                    continue;
                if (squads.Remove(name, out var holder))
                {
                    Exchange(slot, holder.Club, holder.Player);
                    squads[old.Name] = (holder.Club, old); // steht jetzt im Kader, kann wieder getauscht werden
                }
                else if (old.Games == 0 && game.NationalCoach?.Contains(old) != true)
                    Rename(game, slot, name);
                else
                    break; // [REMAKE] einen Spieler mit Laufbahn nicht verwerfen
                poolNames.Remove(old.Name);
                poolNames.Add(name);
                slot.Club = c;
                break;
            }
        }
    }

    /// <summary>
    /// Tausch beim Umbenennen: Der Kaderspieler <paramref name="player"/> wird Poolspieler des Platzes, der bisherige Poolspieler
    /// übernimmt seinen Platz im Kader (Rückennummer und Vertrag neu wie bei einem Wechsel, Aufstellung wie nach einem Verkauf
    /// eines Computervereins, <see cref="TransferMarket.Move"/>).
    /// </summary>
    private static void Exchange(PoolSlot slot, Club club, Player player)
    {
        var old = slot.Player;
        // [ORIGINAL] Das Umbenennen ändert nur den Namen, die Werte bleiben am Poolplatz (FILE13→14, FILE16A→17, FILE22→23,
        // FILE44→46: 166–170 Plätze umbenannt, Alter + 1, Kondition/Technik ±3, Mittel des Pools unverändert). [REMAKE] Der Tausch
        // tauscht daher auch die Werte: der neue Poolspieler bekommt die des Platzes, der bisherige die seines Kaderplatzes – die
        // Stärke des Computerkaders bleibt.
        (old.Age, player.Age) = (player.Age, old.Age);
        (old.Talent, player.Talent) = (player.Talent, old.Talent); // Platzwert 0 (N1, Rename oben)
        (old.Condition, player.Condition) = (player.Condition, old.Condition);
        (old.Technique, player.Technique) = (player.Technique, old.Technique);
        (old.Form, player.Form) = (player.Form, old.Form);
        (old.Caps, player.Caps) = (player.Caps, old.Caps); // [ORIGINAL] Pool +0x19 bleibt am Platz (Rename unten)
        var years = Math.Max(1, player.ContractYears);
        club.RemovePlayer(player);
        player.UnsolicitedOffer = null;
        player.ContractYears = 0;
        player.MonthlySalary = 0;
        player.Insured = false;
        player.Notice = ContractNotice.None;
        if (old.Strain >= TrainingRules.DefaultStrain)
            old.Strain = TrainingRules.DefaultStrain - PlayerFactory.TalentEnergy; // [REMAKE] Energie gibt es nur am Kaderplatz (+0x13); wie ein Talent
        PlayerFactory.Join(club, old, years, loan: false, managerSquad: false); // nur Computerkader (squads)
        club.Lineup.FillGaps(club.Players);
        slot.Player = player;
    }

    /// <summary>
    /// Neuer Name eines Platzes. [REMAKE] Das Original überschreibt den Namen am Platz; im Remake ist der Name fest, der Platz
    /// bekommt einen neuen Spieler mit den Werten des alten (und eine neue ID, wenn der alte schon eine hatte). Freie
    /// Poolspieler stehen nirgends sonst, der alte Spieler entfällt. [ORIGINAL] Auch die Länderspiele (Pool +0x19) bleiben am Platz:
    /// 0x5ACA0 kopiert nur 0x14 Byte (Datei 0x5AED6–0x5AEFC; TAG06 → TAG07: 21 umbenannte Plätze behalten ihren Zähler).
    /// </summary>
    private static void Rename(GameState game, PoolSlot slot, string name)
    {
        var old = slot.Player;
        var fresh = new Player
        {
            Name = name, Role = old.Role, Age = old.Age, Talent = old.Talent, Condition = old.Condition,
            Technique = old.Technique, Form = old.Form, Strain = old.Strain, Caps = old.Caps,
        };
        if (old.Id != 0)
            game.AssignPlayerId(fresh);
        slot.Player = fresh;
    }

    /// <summary>
    /// Saisonwechsel des Pools. [ORIGINAL] Saisonende 0x274A7: Alter +0x14 aller Poolplätze + 1; danach Laufbahnende und
    /// Neuanlage im selben Platz (<see cref="GameState.RenewAgedPoolPlayer"/>, Datei 0x2787A). Das Umbenennen verjüngt nicht
    /// (Originaltreue; Verjüngung beim Umbenennen ist als Erweiterung nach v1.0 vorgemerkt,
    /// <c>docs/anforderungen/zusatzfunktionen.md</c>); Datei 0x56467/0x56470: neue Namen der freien Plätze (Art 0, dann Art 1).
    /// [REMAKE] Vergebene Plätze, deren Spieler nicht mehr in einem Managerkader steht, bekommen einen neuen Spieler mit den
    /// Werten des alten (im Original wird der Platz beim Verkauf wieder frei); der alte bleibt, wo er ist, und behält seinen
    /// Namen – der neue Platz wird beim Umbenennen neu benannt oder heißt „POOLSPIELER n“. [ORIGINAL] Ausnahme ist
    /// der Spieler nach Vertragsende ganz verloren, bleibt der Platz vergeben (Pool +0x1A = Manager, FILE46 KJELLBERG).
    /// </summary>
    internal void StartPoolSeason(GameState game, RandomSource random)
    {
        if (_pool.Count == 0)
            return;
        var managed = game.Managers.Where(m => !m.Dismissed).Select(m => game.Clubs[m.ClubIndex]).ToList();
        foreach (var slot in _pool)
        {
            if (slot.Owner == PoolOwner.Taken)
            {
                // auch an einen anderen Verein verliehen bleibt der Platz beim Manager ([ORIGINAL] Datei 0x27547–0x275D2:
                // Besitzer 0–3 → Kaderplatz zurück in dessen Kader, Besitzer bleibt). Beim Aufruf aus StartSeason sind Leihen schon
                // beendet (Player.Contract.cs, Rückkehr zum Managerverein) und angebotene Spieler zurück im Kader; die Liste ist
                // geleert, eine Listenklausel griffe nie. Die Leihklausel bleibt als Schutz für Aufrufe ohne Vertragslauf.
                if (managed.Any(c => c.Players.Contains(slot.Player)) || slot.Player.Loan?.Origin is { } origin && managed.Contains(origin))
                    continue;
                if (IsLost(game, slot.Player))
                {
                    // [ORIGINAL] Vertragsende im Managerkader (Datei 0x27DE3–0x27E9D) lässt Pool +0x1A beim Manager;
                    // der Platz bleibt vergeben und kommt nie wieder in den Listenwechsel (FILE46 Pool 196 KJELLBERG: +0x1A = 0,
                    // Alter 32 → 33 wie im Kader). [ORIGINAL] A391: Den Platz altert danach jede Saison die Schleife 0x274A7 über
                    // alle Poolplätze (<see cref="AgeLostPlayers"/>, vor dem Kaderlauf des Saisonwechsels). [ORIGINAL] A945: Ohne
                    // Kaderplatz trifft ihn die Neuanlage bei Alter > random(37, 42) wie einen freien Platz (unten).
                    continue;
                }
                Rename(game, slot, $"POOLSPIELER {slot.Index}");
                slot.Owner = PoolOwner.Free;
                slot.Manager = -1;
            }
            // [ORIGINAL] 0x274A7 liegt in der Managerschleife von 0x26F20, die im Modus „nur Weltkugel“ nicht läuft
            // (FILE20 → FILE21: Alter aller Poolplätze unverändert); umbenannt wird trotzdem (0x56467/0x56470).
            if (game.WorldOnly)
                continue;
            slot.Player.Age++;
        }
        // [ORIGINAL] Laufbahnende und Neuanlage im Poolplatz (Datei 0x2787A). A945: Die Schleife
        // über die Plätze 1–199 (Datei 0x2769E–0x279EA) liegt in der Managerschleife von 0x26F20 (Datei 0x279ED–0x279FA, bis
        // [0x386], auch Entlassene) und läuft nach dem Altern (0x274A7, nur bei Manager 0) im Zug jedes Managers einmal; im Modus
        // „nur Weltkugel“ gar nicht. Zufallsfolge je Zug in Poolfolge (A100).
        // [ORIGINAL] A1050: im Zug des Managers auch die Plätze mit seinem Kaderplatz (Wurf, Sportinvalide, Ruhestand bei
        // Vertragsende; GameState.RunSquadPlace).
        if (!game.WorldOnly)
            for (var turn = 0; turn < game.Managers.Count; turn++)
                foreach (var slot in _pool)
                    game.RenewAgedPoolPlayer(slot, turn);
        // [ORIGINAL] Verhandlungen (Datei 0x27B64 ff.) nach der Poolschleife und vor den neuen Namen (0x56467).
        game.ResolveRenewalsWithoutScreen();
        // Die Umverteilung danach (0x07C7E) ändert Besitzer und Verein; die Plätze stehen deshalb vor dem Umbenennen fest.
        var renamed = _pool.Where(s => s.Owner == PoolOwner.Free && !IsManaged(game, game.Clubs[s.Club])).ToList();
        Rename(game, nationals: true, random, HeldNames(game), exchange: true);
        Rename(game, nationals: false, random, HeldNames(game), exchange: true); // nach dem Tausch neu bestimmt
        game.RenewForeigners(renamed); // Pool +0x13 (CupsNational.Foreigners.cs)
    }

    /// <summary>
    /// Vertragsende im Managerkader: Der Platz des Spielers bleibt vergeben und merkt sich den Manager.
    /// [ORIGINAL] Datei 0x27DE3–0x27E9D gibt nur den Kaderplatz frei (0x425B6), Pool +0x1A bleibt (FILE44 → FILE46 KJELLBERG).
    /// </summary>
    internal void KeepLostSlot(Player player, int manager)
    {
        if (SlotOf(player) is { } slot && manager >= 0)
        {
            slot.Owner = PoolOwner.Taken;
            slot.Manager = manager;
        }
    }

    /// <summary>
    /// A391: Saisonwechsel, vor dem Kaderlauf: Die Plätze der Spieler, die nach einem früheren Vertragsende nirgends mehr im Spiel
    /// sind (<see cref="IsLost"/>), altern um ein Jahr. [ORIGINAL] Datei 0x274A7 (<c>inc</c> Pool +0x14) liegt in der Schleife über
    /// alle 200 Poolplätze und überspringt einen Platz nur bei DGROUP 0xA70E ≠ 0 (Datei 0x2748E–0x27494) – Kaderplatz und Besitzer
    /// spielen keine Rolle; im Modus „nur Weltkugel“ läuft sie nicht. Wer erst in diesem Saisonwechsel verloren geht, steht
    /// noch im Kader und altert dort einmal (FILE44 → FILE46 KJELLBERG 32 → 33), deshalb vor dem Kaderlauf.
    /// </summary>
    internal void AgeLostPlayers(GameState game)
    {
        if (game.WorldOnly)
            return;
        foreach (var slot in _pool)
            if (slot.Owner == PoolOwner.Taken && IsLost(game, slot.Player))
                slot.Player.Age++;
    }

    /// <summary>
    /// Platz ohne Kaderplatz für die Neuanlage am Saisonende (A945): frei oder vergeben mit verlorenem Spieler.
    /// [ORIGINAL] Schleifenkopf Datei 0x2769E–0x27732: 0x4C6B6 sucht den Kaderplatz in den Managersätzen, Satz 4 (Transferliste)
    /// und 5; ein Kaderplatz in einem anderen Satz als DGROUP 0xA70E überspringt den Platz (Datei 0x2770C–0x27714) – Plätze auf
    /// der Liste (Besitzer 4) also nie; kein Kaderplatz → 0x2787A, Besitzer +0x1A bleibt
    /// (<c>tools/reverse-engineering/abweichungen/a945_verlorener_platz.py</c>).
    /// </summary>
    internal bool WithoutSquadPlace(GameState game, PoolSlot slot) =>
        slot.Owner == PoolOwner.Free || slot.Owner == PoolOwner.Taken && IsLost(game, slot.Player);

    /// <summary>Spieler eines vergebenen Platzes ist nirgends mehr im Spiel (Vertragsende im Managerkader).</summary>
    private bool IsLost(GameState game, Player player) =>
        !game.Clubs.Any(c => c.Players.Contains(player)) && !_freeAgents.Any(l => ReferenceEquals(l.Player, player))
        && !game.RetiredPlayers.Contains(player) && game.NationalCoach?.Contains(player) != true
        && !_listings.Any(l => ReferenceEquals(l.Player, player));

    /// <summary>
    /// Wechsel der Transferliste. [ORIGINAL] em.exe Datei 0x494EF (Stub 0x118:0x5C), gerufen beim Saisonstart (0x43A9F) und im
    /// Tageslauf mit random(0, Managerzahl + 2) = 0 (0x54E71), Markt-Satz 4 mit 10 Plätzen:
    /// <list type="number">
    /// <item>Je Platz k = 0 … 9 (0x494FE–0x49549): Platz frei (0x108:0x48 = 0x425B6) – ein Platz eines Managers bleibt und
    ///   zählt, ein Markt-Platz wird entfernt (die folgenden rücken auf, k zählt trotzdem weiter) und der Poolspieler wird
    ///   wieder frei (Besitzer 6).</item>
    /// <item>n = 10 − Managerplätze; n-mal (0x49566–0x4980F): Platz cx = random(0, 9). Gehört er einem Manager, nichts; ein
    ///   Markt-Platz wird entfernt (Besitzer 6). Dann ein freier Poolspieler (<see cref="TransferPoolRules.DrawIndex"/>, bis zu
    ///   1500 Versuche, sonst Abbruch), Form +0x17 = random(45, 55), Grundstärken aus dem Poolverein bzw. bei einem Managerverein
    ///   oder dem Land des Bundestrainers aus einem Ersatzverein (<see cref="TransferPoolRules.StandIn"/>, <see cref="TransferPoolRules.RollMarketStrengths"/>),
    ///   neuer Kaderplatz nach Spielerart (0x108:0x5C, <see cref="InsertListing"/>), Besitzer 4, +0x1D = Poolverein, Preis +0x2C = Wert(Preis), Gehalt +0x28 =
    ///   Wert(Gehalt), +0x19 (<see cref="TransferPoolRules.RollSlotFields"/>).</item>
    /// </list>
    /// Den Pool baut der Spielstart (<see cref="Initialize"/>, <see cref="NewGame.Create"/>) bzw. der Import; einen Rückfall für
    /// Spielstände ohne Pool gibt es nicht.
    /// </summary>
    public void ChangeList(GameState game, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(game);
        var layout = PoolLayout;

        var held = 0;
        for (var k = 0; k < TransferPoolRules.MarketSlots; k++)
        {
            if (k >= _listings.Count)
                continue;
            if (IsHeld(_listings[k]))
                held++;
            else
                RemoveMarketSlot(game, k);
        }

        var n = TransferPoolRules.MarketSlots - held;
        var rounds = 0;
        for (var j = 0; j < n; j++)
        {
            // [REMAKE] Hängeschutz: Gehören alle freien Poolspieler Managervereinen, setzt jeder Durchgang den Zähler zurück (siehe
            // unten) und die Schleife des Originals endet nie; nur synthetisch denkbar.
            if (++rounds > MaxListChangeRounds)
                return;
            var cx = TransferRules.Random16(random, 0, TransferPoolRules.MarketSlots - 1);
            if (cx < _listings.Count)
            {
                if (IsHeld(_listings[cx]))
                    continue;
                RemoveMarketSlot(game, cx);
            }

            PoolSlot? slot = null;
            for (var attempt = 0; attempt < TransferPoolRules.MaxDrawAttempts && slot is null; attempt++)
            {
                var candidate = _pool[TransferPoolRules.DrawIndex(layout, random) - 1];
                if (candidate.Owner == PoolOwner.Free)
                    slot = candidate;
            }
            if (slot is null)
                return; // [ORIGINAL] 0x4962A: nach 1500 Versuchen endet der Wechsel

            var p = slot.Player;
            TransferPoolRules.RollPoolForm(p, random);
            var stand = slot.Club;
            if (HasManagerField(game, game.Clubs[slot.Club]))
            {
                var league = TransferPoolRules.StandInLeague(game.Clubs[slot.Club]);
                stand = TransferPoolRules.StandIn(slot.Club, league, game.LeagueSlots(league), c => HasManagerField(game, game.Clubs[c]), random);
                // [ORIGINAL] Datei 0x49683–0x496B5: Die Ligasuche überschreibt den Schleifenzähler [bp−2]; danach geht es mit
                // Durchgang Liga + 1 weiter (inc, Datei 0x49807), der Listenwechsel zieht also meist mehr Spieler.
                j = (int)league;
            }
            TransferPoolRules.RollMarketStrengths(p, game.Clubs[stand], random, game);
            TransferPoolRules.RollSlotFields(p, random);
            p.ContractYears = 0;
            // [ORIGINAL] 0x42CB1 leert den Platz (setmem, Datei 0x42E2A–0x42E3A): kein Spiel, Energie +0x1B = 0 (Verlauf FILE84 TAG05).
            p.RecordMatchSlot(played: false, energy: 0);
            // [ORIGINAL] Datei 0x497A1 (call 0x118:0x70, Art 1) schreibt +0x28 = Wert(Gehalt) des neuen Platzes, ohne Zufall,
            // nach +0x2C = Wert(Preis) (0x4975C); Beleg: an allen Ständen FILE01–FILE49A ist +0x28 jedes Poolangebots ≠ 0
            // (HokImportWerteTests) und stimmt mit Wert(Gehalt) im Verein des Platzes und dem Level des ziehenden Managers überein.
            // [ORIGINAL] Level: Manager am Zug (ActiveManager), beim Spielstart der erste Manager; das Original liest DGROUP [0xA70D].
            // Das Hauptmenü setzt 0xA70D = 0xA70E (Datei 0x44EB1 `mov al,[0xa70e]` / `mov [0xa70d],al`), das erklärt 0xA70D = 0xA70E
            // an allen 72 Originalständen (gesichert wird aus dem Hauptmenü). Belegt ist die Gleichheit damit für den Managerzug nach
            // dem Hauptmenü und beim Spielstart (0x5B0CF); Aufrufe aus anderen Abläufen sind nicht geprüft.
            p.MonthlySalary = Math.Max(Contracts.MinSalary,
                game.PlayerValueOf(p, game.Clubs[slot.Club], PlayerValueKind.Salary, random, ActorLevel(game)) / 3);
            slot.Owner = PoolOwner.Market;
            InsertListing(new TransferListing
            {
                Player = p,
                From = game.Clubs[slot.Club],
                Price = Price(p),
                ListedDay = game.PlayedMatchDays,
                FromPool = true,
                SlotGoals = MarketSlotGoals(p),
                SlotGames = MarketSlotGames(p),
            });
        }
    }

    /// <summary>
    /// Vereinsfeld +0x16 ≠ 0 (Datei 0x4967C, 0x496E6): Verein eines Managers (Manager + 1) oder Land des Bundestrainers (6, Datei
    /// 0x55494).
    /// </summary>
    private static bool HasManagerField(GameState game, Club club) =>
        IsManaged(game, club) || game.NationalCoach?.Nation == club.Index;

    /// <summary>Höchstzahl der Durchgänge eines Listenwechsels (<see cref="ChangeList"/>).</summary>
    private const int MaxListChangeRounds = 1000;

    /// <summary>Level des Managers, in dessen Zug der Listenwechsel läuft (<see cref="ChangeList"/>); ohne Manager 3.</summary>
    private static int ActorLevel(GameState game) =>
        game.Managers.Count == 0 ? 3 : game.ActiveManager.Level;

    /// <summary>
    /// Platz, den der Listenwechsel nicht räumt: eigener Spieler eines Managers ([ORIGINAL] Besitzer ≠ 4, 0x425F0). Vertragslose
    /// stehen nicht auf der Liste.
    /// </summary>
    private static bool IsHeld(TransferListing listing) => listing.Seller is not null;

    /// <summary>Entfernt den Markt-Platz k (die folgenden rücken auf) und gibt einen Poolspieler frei.</summary>
    private void RemoveMarketSlot(GameState game, int k)
    {
        var listing = _listings[k];
        ShiftMarketResidue(game);
        _listings.RemoveAt(k);
        _bids.RemoveAll(b => b.Listing == listing);
        if (listing.FromPool && SlotOf(listing.Player) is { Owner: PoolOwner.Market } slot)
            slot.Owner = PoolOwner.Free;
    }

    /// <summary>Täglicher Wurf des Listenwechsels. [ORIGINAL] Datei 0x54E65–0x54E7C: random(0, Managerzahl + 2) = 0.</summary>
    public static bool ListChangeRoll(int managers, RandomSource random) => TransferRules.Random16(random, 0, managers + 2) == 0;
}
