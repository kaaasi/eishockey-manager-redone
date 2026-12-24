namespace EishockeyManager.Core;

/// <summary>Neue Namen der freien Poolplätze beim Saisonwechsel (em.exe Datei 0x5ACA0).</summary>
/// <remarks>
/// [ORIGINAL] 0x5ACA0 (0x140:0x48), gerufen Datei 0x56467 (Art 0) und 0x56470 (Art 1) nach dem Saisonende 0x26F20, mit Satz DGROUP
/// 0x55F4 + 6 · Art: Art 0 Indizes 179 … 199, Vereinssätze 52 … 63, Wechsel der Kaderart bei 184 und 191; Art 1 Indizes 1 … 179,
/// Vereinssätze 0 … 23, Wechsel bei 21 und 97 (Ende in der Tabelle ausschließend: 200 und 180, Datei 0x5AF25–0x5AF2C; bei anderer
/// Poolgröße nach <see cref="TransferPoolLayout"/>). Platz 179 liegt in beiden Runden, die zweite überschreibt die erste.
/// Nur Plätze mit Besitzer 6, deren Verein (+0x1D) kein Managerverein ist (Datei 0x5AD22–0x5AD6E). Je Platz bis zum ersten gültigen Namen:
/// <list type="number">
/// <item>Vereinssatz c = random(lo, hi) (Datei 0x5AD9B); der Satz Deutschlands (DGROUP 0x6AC) wird ohne Bundestrainer
///   (Vereinsfeld +0x16 = 0) sofort neu gezogen (Datei 0x5ADA5–0x5ADC0). Das Amt endet vorher (Datei 0x5580E), also immer.
///   0x5AA34 sucht den Kader über den Namen des Satzes (<see cref="NameSource"/>).</item>
/// <item>Kaderplatz s = random(Anfang, Ende − 1) der Art, mit random(0, 15) = 0 stattdessen random(0, 1) (Datei 0x5ADDD–0x5AE07).</item>
/// <item>Leerer Name → neuer Versuch. Gleicher Name an einem Platz j derselben Art → neuer Versuch, außer der Platz ist frei und
///   liegt nicht vor dem eigenen (Datei 0x5AE90–0x5AEB3): Er wird danach selbst umbenannt. [ABWEICHUNG] Im Remake gilt das nur für
///   Plätze, die wirklich noch umbenannt werden, und über beide Arten: Das Original überspringt auch freie Plätze mit dem Satz eines
///   Managervereins (Datei 0x5AD3C–0x5AD6E) und vergleicht nur innerhalb der Art, danach steht ein Name mitunter doppelt im Pool.</item>
/// <item>Name (0x14 Byte samt Talent +0x12 = 0 und Ausländer-Byte +0x13) und +0x1D = c (Datei 0x5AED6–0x5AF12).</item>
/// </list>
/// Beleg: Mitschnitt FILE84 Tag 1 (582 Züge, Nr 6310–6891) mit gleichen Grenzen und Ergebnissen.
/// <para>[REMAKE] Computervereine führen im Remake Kader aus derselben Datenbank, die das Original nicht hat. Ihre Spieler ändern die
/// Züge nicht; steht der gezogene Name in einem Computerkader oder bei den Vertragslosen, tauschen Pool und Kader danach
/// (<see cref="SettleNames"/>), damit der Name außerhalb des Pools nur einmal vorkommt.</para>
/// </remarks>
public sealed partial class TransferMarket
{
    private void RenameFreeSlots(GameState game, RandomSource random)
    {
        var names = NameMap();
        // Name je Poolplatz während des Umbenennens; die Spieler folgen in SettleNames.
        var current = _pool.Select(o => o.Player.Name).ToArray();
        // [APPROX] Managerspieler ohne Poolplatz (nur ältere Spielstände) behalten ihren Namen: im Original steht jeder im Pool.
        var blocked = game.Managers.SelectMany(m => game.Clubs[m.ClubIndex].Players).Where(p => SlotOf(p) is null)
            .Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var renamed = new List<PoolSlot>();

        var layout = PoolLayout;
        var naming = layout.NationalNaming;
        var league = layout.LeagueRoleStarts;
        var nations = game.Cups.WorldCup?.NextOrder ?? game.Cups.WorldCup?.Order ?? game.National.NationSlotOrder
            ?? Enumerable.Range(NationalTeams.First, NationalTeams.Last - NationalTeams.First + 1).ToList();
        IReadOnlyList<int> clubs = [.. game.Seasons.LeagueSlots(League.Bundesliga), .. game.Seasons.LeagueSlots(League.ZweiteLiga)];
        var original = IsOriginalPoolNames;
        // Plätze, die ihren Namen behalten oder schon einen neuen haben: Ihre Namen sind vergeben.
        var settled = _pool.Select(s => !IsRenamed(s)).ToArray();
        DrawNames(naming.Start, layout.Size, naming.Defenders, naming.Forwards, nations, NationalTeams.First);
        DrawNames(1, layout.LeagueLast + 1, league.Defenders, league.Forwards, clubs, 0);
        var statistics = game.National.WorldOnly ? renamed.Select(s => (Slot: s, From: s.Player)).ToList() : [];
        SettleNames(game, renamed.Where(s => current[s.Index - 1] != s.Player.Name).ToList(), current);
        game.National.RenewForeigners(renamed); // Pool +0x13 (CupsNational.GameState.cs)
        // [ABWEICHUNG] Ein neuer Spieler beginnt mit 0 Toren und Vorlagen. Das Original schreibt nur 0x14 Byte und +0x1D, die Zähler des
        // Vorgängers (+0x1B, +0x1C, +0x1F) gehören dort dem neuen Namen. Nur im Modus „nur Weltkugel“ sind sie hier nicht schon gelöscht
        // (MatchModule.ResetMatchCounters; Datei 0x26F2F–0x26F4C). Länderspiele: WithName, Exchange.
        foreach (var (slot, from) in statistics)
            if (!ReferenceEquals(slot.Player, from))
            {
                if (IsOriginalSlotCounters)
                    slot.Player.TakeSeasonCounters(from);
                else
                    from.ClearSeasonCounters(); // kann im Tausch in einen Computerkader gehen
            }

        bool IsRenamed(PoolSlot slot) => slot.Owner == PoolOwner.Free && !IsManaged(game, game.Clubs[slot.Club]);

        void DrawNames(int start, int end, int defenders, int forwards, IReadOnlyList<int> records, int firstRecord)
        {
            var sources = records.Where(c => c != NationalTeams.Germany).Select(c => NameSource(game, c)).ToHashSet();
            var possible = Possible(0);
            for (var i = start; i < end; i++)
                settled[i - 1] = !IsRenamed(_pool[i - 1]); // Platz 179 bekommt in der zweiten Runde noch einen Namen
            var role = 0;
            for (var i = start; i < end; i++)
            {
                if (i == defenders || i == forwards)
                    possible = Possible(++role);
                var slot = _pool[i - 1];
                if (!IsRenamed(slot))
                    continue;
                slot.Player.Talent = 0;
                if (!renamed.Contains(slot))
                    renamed.Add(slot); // Platz 179 steht in beiden Runden
                // Namen, die einen Versuch verwerfen: vergebene Plätze und die Plätze davor, im Original nur die der Art.
                var taken = new HashSet<string>(blocked, StringComparer.Ordinal);
                for (var j = 1; j <= _pool.Count; j++)
                    if (j != i && (original ? j >= start && j < end && (_pool[j - 1].Owner != PoolOwner.Free || j < i) : settled[j - 1]))
                        taken.Add(current[j - 1]);
                settled[i - 1] = true;
                // [REMAKE] Ohne freien Namen (synthetische Datenbank) zöge das Original endlos: hier kein Wurf, der Platz behält seinen Namen.
                // [ABWEICHUNG] Ebenso nach 100.000 Versuchen, im Original endet die Schleife nur mit einem Namen.
                var attempts = possible.IsSubsetOf(taken) ? 0 : 100_000;
                for (var attempt = 0; attempt < attempts; attempt++)
                {
                    int record;
                    do
                        record = TransferRules.Random16(random, firstRecord, firstRecord + records.Count - 1) - firstRecord;
                    while (records[record] == NationalTeams.Germany);
                    var name = NameAt(names, blocked, NameSource(game, records[record]), DrawNameSlot(role, random));
                    if (name is null || taken.Contains(name))
                        continue;
                    current[i - 1] = name;
                    slot.Club = records[record];
                    break;
                }
                // [REMAKE] Hat inzwischen ein früherer Platz den behaltenen Namen bekommen, heißt dieser wie ein namenloser Platz.
                for (var n = i; !original && taken.Contains(current[i - 1]); n += layout.Size)
                    current[i - 1] = $"POOLSPIELER {n}";
            }

            // Datenbanknamen, die ein Platz der Art ziehen kann (DrawNameSlot): Kaderplätze der Art und die beiden Torhüter.
            HashSet<string> Possible(int kind) => names
                .Where(kv => sources.Contains(kv.Key.Club) && !blocked.Contains(kv.Value)
                             && (kv.Key.Slot < SlotBounds[1] || kv.Key.Slot >= SlotBounds[kind] && kv.Key.Slot < SlotBounds[kind + 1]))
                .Select(kv => kv.Value).ToHashSet(StringComparer.Ordinal);
        }
    }

    private static readonly ComparisonSwitch s_originalPoolNames = new();

    /// <summary>
    /// [REMAKE] Vergleichsschalter „vergebene Poolnamen wie im Original prüfen“ (<see cref="ComparisonSwitch"/>; Datei 0x5AE90–0x5AEB3,
    /// <see cref="RenameFreeSlots"/>): Freie Plätze mit dem Satz eines Managervereins sperren ihren Namen nicht für frühere Plätze.
    /// </summary>
    public static ComparisonScope OriginalPoolNames() => s_originalPoolNames.Begin();

    /// <summary>Gilt der Vergleichsschalter <see cref="OriginalPoolNames"/> im laufenden Ablauf?</summary>
    public static bool IsOriginalPoolNames => s_originalPoolNames.IsOn;

    /// <summary>
    /// Verein, aus dessen Datenbankkader ein Vereinssatz seine Namen bekommt. [ABWEICHUNG] Im Modus „nur Weltkugel“ ist das für den
    /// Managerverein immer der Kader Deutschlands. Das Original sucht den Kader über den Namen des Satzes (0x5AA34), und erst das Sichern
    /// schreibt „DEUTSCHLAND“ über den Vereinsnamen (Datei 0x5B54F–0x5B57F): Dort hinge der weitere Verlauf davon ab, ob schon einmal
    /// gesichert wurde. Nach dem Sichern oder Laden rechnet es ebenso (TAG06 → TAG07, Zug Nr 11762: Satz 11, Platz 0, „H. DE RAAF“ an
    /// Poolplatz 5); +0x1D ist weiter der Satz des Managervereins.
    /// </summary>
    private static int NameSource(GameState game, int club) =>
        game.National.WorldOnly && IsManaged(game, game.Clubs[club]) ? NationalTeams.Germany : club;

    /// <summary>
    /// [REMAKE] Setzt die gezogenen Namen in Spieler um. Steht der Name in einem Computerkader, tauschen Pool und Kader innerhalb
    /// derselben Art: Der Kaderspieler wird Poolspieler mit den Werten des Platzes, der bisherige Poolspieler übernimmt den Kaderplatz mit
    /// dessen Werten (<see cref="Exchange"/>). Sonst bekommt der Platz einen neuen Spieler; ein Träger des Namens außerhalb des Pools
    /// weicht einem neuen Spieler mit gleichen Werten und einem der frei gewordenen Namen. Kadergrößen, Besetzung je Art und die
    /// Eindeutigkeit der Namen außerhalb des Pools bleiben. Zieht keinen Zufall.
    /// </summary>
    private void SettleNames(GameState game, List<PoolSlot> changed, string[] current)
    {
        var inPool = current.ToHashSet(StringComparer.Ordinal);
        // Talente tragen mitunter den Namen eines vorhandenen Spielers (PlayerFactory.TalentName): mehrere Träger sind möglich.
        var holders = game.Clubs.SelectMany(c => c.Players, (Club, Player) => (Club, Player, Free: false))
            .Concat(_freeAgents.Select(l => (Club: l.From, l.Player, Free: true)))
            .Where(h => SlotOf(h.Player) is null)
            .GroupBy(h => h.Player.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var freed = changed.Select(s => s.Player.Name).Distinct(StringComparer.Ordinal)
            .Where(n => !inPool.Contains(n) && !holders.ContainsKey(n)).ToList();

        foreach (var slot in changed)
        {
            var name = current[slot.Index - 1];
            var old = slot.Player;
            game.Squads.ClearPoolNameResidue(slot.Index);
            if (!holders.Remove(name, out var bearers))
            {
                Rename(game, slot, name);
                continue;
            }
            var first = bearers[0];
            if (!first.Free && freed.Contains(old.Name) && first.Player.Role == old.Role && !first.Player.OnLoan)
            {
                freed.Remove(old.Name);
                Exchange(slot, first.Club, first.Player);
                bearers.RemoveAt(0);
            }
            else
                Rename(game, slot, name);
            foreach (var (club, player, free) in bearers)
            {
                // Der alte Name des Platzes, sonst der nächste freie; ohne freien Namen (alle Namen der Datenbank vergeben) ein eigener.
                var replacement = freed.Contains(old.Name) ? old.Name : freed.FirstOrDefault() ?? $"SPIELER {slot.Index}";
                freed.Remove(replacement);
                var fresh = WithName(game, player, replacement);
                if (free)
                {
                    Sign(player);
                    Release(club, fresh);
                }
                else
                {
                    club.RemovePlayer(player);
                    PlayerFactory.Join(club, fresh, Math.Max(1, player.ContractYears), loan: false, managerSquad: false);
                    club.Lineup.FillGaps(club.Players);
                }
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
        (old.Talent, player.Talent) = (player.Talent, old.Talent); // Platzwert 0 (N1)
        (old.Condition, player.Condition) = (player.Condition, old.Condition);
        (old.Technique, player.Technique) = (player.Technique, old.Technique);
        (old.Form, player.Form) = (player.Form, old.Form);
        // [ABWEICHUNG] Beide sind vorhandene Spieler und behalten ihre Länderspiele; im Original bleiben sie am Platz (WithName).
        if (IsOriginalSlotCounters)
            (old.Caps, player.Caps) = (player.Caps, old.Caps);
        var years = Math.Max(1, player.ContractYears);
        club.RemovePlayer(player);
        player.UnsolicitedOffer = null;
        player.ContractYears = 0;
        player.MonthlySalary = 0;
        player.Insured = false;
        player.Notice = ContractNotice.None;
        if (old.Strain >= TrainingRules.DefaultStrain)
            old.Strain = TrainingRules.DefaultStrain - PlayerFactory.TalentEnergy; // [REMAKE] Energie gibt es nur am Kaderplatz (+0x13); wie ein Talent
        PlayerFactory.Join(club, old, years, loan: false, managerSquad: false);
        club.Lineup.FillGaps(club.Players);
        slot.Player = player;
    }

    private static readonly ComparisonSwitch s_originalSlotCounters = new();

    /// <summary>
    /// [REMAKE] Vergleichsschalter „Zähler bleiben am Poolplatz wie im Original“ (<see cref="ComparisonSwitch"/>; 0x5ACA0 kopiert nur 0x14 Byte,
    /// Datei 0x5AED6–0x5AEFC): Ein neuer Spieler übernimmt Länderspiele, WM-Tore und WM-Vorlagen des Vorgängers.
    /// </summary>
    public static ComparisonScope OriginalSlotCounters() => s_originalSlotCounters.Begin();

    /// <summary>Gilt der Vergleichsschalter <see cref="OriginalSlotCounters"/> im laufenden Ablauf?</summary>
    public static bool IsOriginalSlotCounters => s_originalSlotCounters.IsOn;

    /// <summary>
    /// Neuer Spieler mit den Werten von <paramref name="old"/> und anderem Namen (der Name eines Spielers ist fest). [ABWEICHUNG] Seine
    /// Länderspiele beginnen bei 0; im Original bleibt Pool +0x19 am Platz (0x5ACA0 kopiert nur 0x14 Byte, Datei 0x5AED6–0x5AEFC;
    /// TAG06 → TAG07: 21 umbenannte Plätze behalten ihren Zähler).
    /// </summary>
    private static Player WithName(GameState game, Player old, string name)
    {
        var fresh = new Player
        {
            Name = name, Role = old.Role, Age = old.Age, Talent = old.Talent, Condition = old.Condition,
            Technique = old.Technique, Form = old.Form, Strain = old.Strain,
            Caps = IsOriginalSlotCounters ? old.Caps : 0,
        };
        if (old.Id != 0)
            game.Squads.AssignPlayerId(fresh);
        return fresh;
    }
}
