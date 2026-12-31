using EishockeyManager.Formats;

namespace EishockeyManager.Core;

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

    /// <summary>
    /// Verein im Poolsatz (+0x1D) nach einem Wechsel. [ORIGINAL] 0x42CB1 trägt mit jedem neuen Kaderplatz den Managerverein ein (Datei
    /// 0x42F95–0x42FBA), die angenommenen Angebote den Käufer (Datei 0x4745B, 0x46F85). Ihn lesen Umverteilung und Umbenennen am
    /// Saisonwechsel. Ohne Poolplatz geschieht nichts.
    /// </summary>
    internal void SetPoolClub(Player player, Club club)
    {
        if (SlotOf(player) is { } slot)
            slot.Club = club.Index;
    }

    /// <summary>
    /// Ende einer Leihe vom Markt am Saisonende: Der Spieler bleibt an seinem Poolplatz und ist wieder frei. [ORIGINAL] Pool +0x1A = 6 (Datei
    /// 0x275F1–0x275FF), Kaderplatz frei (Datei 0x27628); Name, Alter und Verein +0x1D (seit der Leihe der des Entleihers) bleiben, die
    /// Werte des Kaderplatzes entfallen. [REMAKE] Ohne Poolplatz (Import: der Poolsatz trägt einen eigenen Spieler) wird er vertragslos.
    /// </summary>
    /// <returns>steht wieder im Pool; der Aufrufer nimmt ihm die Werte des Kaderplatzes (<see cref="Player.LeaveSquadForPool"/>).</returns>
    internal bool EndMarketLoan(Club from, Player player)
    {
        if (SlotOf(player) is not { } slot)
        {
            Release(from, player);
            return false;
        }
        slot.Owner = PoolOwner.Free;
        slot.Manager = -1;
        return true;
    }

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
    internal void ReservePool(GameState game, TransferPoolLayout? layout = null, bool managerSlots = true)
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
    /// <param name="countryDraws">Ländermischung des Programmstarts (<see cref="OriginalStartMix.CountryDraws"/>); die Weltmeisterschaft
    /// entsteht erst danach.</param>
    internal void RenameStartNationals(GameState game, HashSet<string> held, IReadOnlyList<int> countryDraws)
    {
        NameNationalSlots(game, game.OriginalRandom, held, NationalModule.StartNationRecords(countryDraws));
        AssignPoolIds(game);
        var nationals = PoolLayout.NationalNaming.Start;
        RemovePoolNamesFromSquads(game, s => s.Index >= nationals);
    }

    private void AssignPoolIds(GameState game)
    {
        foreach (var slot in _pool.Where(s => s.Player.Id == 0 && game.Squads.NextPlayerId > 1 && !IsPlaceholder(s)))
            game.Squads.AssignPlayerId(slot.Player);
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
                TakeFromSquad(club, taken);
        }
    }

    /// <summary>Ein Datenbankspieler verlässt den Kader seines Computervereins, die Aufstellung rückt nach.</summary>
    private static void TakeFromSquad(Club club, Player player)
    {
        club.RemovePlayer(player);
        club.Lineup.FillGaps(club.Players);
    }

    /// <summary>
    /// Kaderplätze der Datenbank aus den Kadern beim Spielstart. [ORIGINAL] Ein leerer Platz bleibt leer, auch zwischen zwei Spielern der Art
    /// (EC HARZ BRAUNLAGE Platz 7; Prüfung beim Ziehen Datei 0x5AB77). [REMAKE] Spieler ohne gemerkten Platz (Aufbauten ohne
    /// <see cref="NewGame.Create"/>) zählen ab Anfang der Art.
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
                    _databaseNames.Add(new PoolDatabaseName
                    {
                        Club = club.Index, Slot = SquadSetup.DatabaseSlotOf(players[j]) ?? start + j, Name = players[j].Name,
                    });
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
        game.Clubs.SelectMany(c => c.Players).Concat(FreeAgents).Concat(game.Transfers.RetiredPlayers)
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
    /// Nationalspieler (0x2A0B5 → 0x5ACA0 mit Art 0, <see cref="NameNationalSlots"/>).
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
            var p = new Player { Name = "", Role = layout.RoleOf(i) };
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
            slot.Player.SetTalent(TransferRules.Random16(random, 0, 9));
            if (slot.Player.Name.Length == 0 && slot.Owner == PoolOwner.Free)
                NameFromLeague(game, slot, role, random, names, held);
        }
        foreach (var slot in _pool)
            slot.Player.SetRoleValue(TransferPoolRules.RollRoleValue(layout, slot.Index, random));
        if (!start)
            NameNationalSlots(game, random, held, game.National.NationRecords(game.Cups.WorldCup));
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
                        TakeFromSquad(from, taken);
                    return Player.Create(drawn.Name, role, taken?.IsForeigner ?? false);
                },
                p =>
                {
                    p.SetContractYears(SquadSetup.StartContractYears);
                    p.SetStrain(TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax));
                    p.RollTrend(random);
                    p.SetAge(TransferRules.Random16(random, SquadSetup.MinAge, SquadSetup.MaxAge));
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
                player.SetTalent(slot.Player.Talent);
                Seat(slot, player, club, seated);
            }
        }
        foreach (var slot in _pool.Where(IsPlaceholder))
        {
            Rename(game, slot, $"POOLSPIELER {slot.Index}");
            if (slot.Player.Id == 0 && game.Squads.NextPlayerId > 1)
                game.Squads.AssignPlayerId(slot.Player);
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
    /// gibt (dann ohne Wurf). [ORIGINAL] Auch ein Name, der für einen leeren Kaderplatz eines Managers gezogen wurde, steht schon im Pool (Datei
    /// 0x5B1AB) und gilt als doppelt: Danach kommt der Verein aus allen drei Ligen (Datei 0x5AB83–0x5ABA9). Hier trägt ihn
    /// <paramref name="held"/>, der Spieler kommt erst später an seinen Poolplatz.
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
            if (!names.TryGetValue((c, s), out var name))
                continue;
            if (held.Contains(name) || _pool.Any(o => o.Player.Name == name))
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
    /// Spielstart: neue Namen und Vereine der Nationalspieler. [ORIGINAL] Datei 0x5ACA0 (0x140:0x48) mit Art 0, gerufen in der
    /// Spielvorbereitung (0x2A0B5): Indizes 179 … 199, Vereine 52 … 63, Wechsel der Kaderart bei 184 und 191 (bei anderer Poolgröße nach
    /// <see cref="TransferPoolLayout"/>). Nur Plätze mit Besitzer 6. Je Platz: Ländersatz c = random(lo, hi), der Satz Deutschlands
    /// (DGROUP 0x6AC) wird sofort neu gezogen (Datei 0x5ADA5–0x5ADC0: Vereinsfeld +0x16 = 0, beim Spielstart gibt es keinen
    /// Bundestrainer); Kaderplatz s = random(Anfang, Ende − 1) der Art, mit random(0, 15) = 0 stattdessen random(0, 1) (ein
    /// Torhütername); leerer oder vergebener Name → neuer Versuch; dann Name und +0x1D = c. Der Saisonwechsel ruft dieselbe Funktion für beide Arten
    /// (<see cref="RenameFreeSlots"/>, Transfer.PoolNames.cs). Beleg: 0x5ACA0 aus den Bytes
    /// (<c>tools/reverse-engineering/abgleich/r36_regeln.py</c>); in 92 Ständen des Originals ist keiner der 1.711 freien
    /// Nationalspieler Deutscher.
    /// </summary>
    /// <param name="nations">Länder in der Folge ihrer Sätze 52 … 63.</param>
    private void NameNationalSlots(GameState game, RandomSource random, HashSet<string> held, IReadOnlyList<int> nations)
    {
        var naming = PoolLayout.NationalNaming;
        var (lo, hi) = (NationalTeams.First, NationalTeams.Last);
        var names = NameMap();
        var poolNames = _pool.Select(o => o.Player.Name).ToHashSet(StringComparer.Ordinal);
        var candidates = names.Where(kv => kv.Key.Club >= lo && kv.Key.Club <= hi && kv.Key.Club != NationalTeams.Germany && !held.Contains(kv.Value))
            .Select(kv => kv.Value).ToHashSet(StringComparer.Ordinal);
        var role = 0;
        for (var i = naming.Start; i < PoolLayout.Size; i++)
        {
            if (i == naming.Defenders || i == naming.Forwards)
                role++;
            var slot = _pool[i - 1];
            if (slot.Owner != PoolOwner.Free || IsManaged(game, game.Clubs[slot.Club]))
                continue;
            slot.Player.SetTalent(0); // [ORIGINAL] N1: Byte 18 des Namens überschreibt Talent +0x12 (Datei 0x5AED6–0x5AEFC)
            if (!candidates.Any(n => !poolNames.Contains(n)))
                continue;
            for (var attempt = 0; attempt < 100_000; attempt++)
            {
                int c;
                do
                    c = nations[TransferRules.Random16(random, lo, hi) - lo];
                while (c == NationalTeams.Germany);
                var s = DrawNameSlot(role, random);
                var name = NameAt(names, held, c, s);
                if (name is null || poolNames.Contains(name))
                    continue;
                poolNames.Remove(slot.Player.Name);
                poolNames.Add(name);
                Rename(game, slot, name);
                slot.Club = c;
                break;
            }
        }
    }

    /// <summary>Kaderplatz eines Namens der Art: random(Anfang, Ende − 1), mit random(0, 15) = 0 random(0, 1) (Datei 0x5ADDD–0x5AE07).</summary>
    private static int DrawNameSlot(int role, RandomSource random)
    {
        var s = TransferRules.Random16(random, SlotBounds[role], SlotBounds[role + 1] - 1);
        return TransferRules.Random16(random, 0, 15) == 0 ? TransferRules.Random16(random, 0, 1) : s;
    }

    /// <summary>
    /// Neuer Name eines Platzes. [REMAKE] Das Original überschreibt den Namen am Platz; im Remake ist der Name fest, der Platz
    /// bekommt einen neuen Spieler mit den Werten des alten (und eine neue ID, wenn der alte schon eine hatte). Freie
    /// Poolspieler stehen nirgends sonst, der alte Spieler entfällt. Länderspiele beginnen bei 0 (<see cref="WithName"/>).
    /// </summary>
    private static void Rename(GameState game, PoolSlot slot, string name) => slot.Player = WithName(game, slot.Player, name);
}
