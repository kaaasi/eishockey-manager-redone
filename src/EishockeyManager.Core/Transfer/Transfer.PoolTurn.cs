using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Alterung des Spielerpools und Listenwechsel.</summary>
public sealed partial class TransferMarket
{
    /// <summary>
    /// Saisonwechsel des Pools. [ORIGINAL] Saisonende 0x274A7: Alter +0x14 aller Poolplätze + 1; danach Laufbahnende und
    /// Neuanlage im selben Platz (<see cref="TransferModule.RenewAgedPoolPlayer"/>, Datei 0x2787A). Das Umbenennen verjüngt nicht
    /// (Originaltreue; Verjüngung beim Umbenennen ist als Erweiterung nach v1.0 vorgemerkt,
    /// <c>docs/anforderungen/zusatzfunktionen.md</c>); Datei 0x56467/0x56470: neue Namen der freien Plätze (Art 0, dann Art 1).
    /// [REMAKE] Vergebene Plätze, deren Spieler nicht mehr in einem Managerkader steht, bekommen einen neuen Spieler mit den
    /// Werten des alten (im Original wird der Platz beim Verkauf wieder frei); der alte bleibt, wo er ist, und behält seinen
    /// Namen – der neue Platz wird beim Umbenennen neu benannt oder heißt „POOLSPIELER n“. [ORIGINAL] Ausnahme ist
    /// der Spieler nach Vertragsende ganz verloren, bleibt der Platz vergeben (Pool +0x1A = Manager, FILE46 KJELLBERG).
    /// </summary>
    internal void AgePool(GameState game)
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
                if (managed.Any(c => c.Players.Contains(slot.Player)) || slot.Player.Loan?.Owner is { } owner && managed.Contains(owner))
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
            if (game.National.WorldOnly)
                continue;
            slot.Player.AgeOneYear();
        }
    }

    /// <summary>
    /// Zweite Poolschleife des Saisonendes im Zug eines Managers. [ORIGINAL] Laufbahnende und Neuanlage im Poolplatz (Datei
    /// 0x2787A). A945: Die Schleife über die Plätze 1–199 (Datei 0x2769E–0x279EA) liegt in der Managerschleife von 0x26F20 (Datei
    /// 0x26FB0–0x279FA, bis [0x386], auch Entlassene) und läuft nach Prämien und Jugend jedes Managers, beim ersten auch nach der
    /// ersten Poolschleife (<see cref="SquadModule.EndSquadSeason"/>); im Modus „nur Weltkugel“ gar nicht. Zufallsfolge in Poolfolge
    /// (A100). A1050: auch die Plätze mit Kaderplatz des Managers am Zug (Wurf, Sportinvalide, Ruhestand bei Vertragsende;
    /// <see cref="TransferModule.RenewAgedPoolPlayer"/>).
    /// </summary>
    /// <param name="turn">Manager am Zug (DGROUP 0xA70E), Index in <see cref="GameState.Managers"/>.</param>
    internal void RunPoolTurn(GameState game, int turn)
    {
        foreach (var slot in _pool)
            game.Transfers.RenewAgedPoolPlayer(slot, turn);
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
        if (game.National.WorldOnly)
            return;
        foreach (var slot in _pool)
            if (slot.Owner == PoolOwner.Taken && IsLost(game, slot.Player))
                slot.Player.AgeOneYear();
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
        && !game.Transfers.RetiredPlayers.Contains(player) && game.National.NationalCoach?.Contains(player) != true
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
    internal void ChangeList(GameState game, RandomSource random)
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
            // [REMAKE] Hängeschutz für den Vergleichsschalter: Gehören alle freien Poolspieler Managervereinen, setzt jeder Durchgang den
            // Zähler zurück (siehe unten) und die Schleife des Originals endet nie; nur synthetisch denkbar.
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
                stand = TransferPoolRules.StandIn(slot.Club, league, game.Seasons.LeagueSlots(league), c => HasManagerField(game, game.Clubs[c]), random);
                // [ABWEICHUNG] Die Ligasuche des Originals (Datei 0x49683–0x496B5) überschreibt den Schleifenzähler [bp−2]; danach geht
                // es dort mit Durchgang Liga + 1 weiter (inc, Datei 0x49807), der Listenwechsel tauscht also meist mehr Spieler und
                // endet nie, wenn alle freien Poolspieler Managervereinen gehören. Das ist ein Fehler des Originals: Hier bleibt der
                // Zähler erhalten, nur der Vergleichsschalter rechnet wie das Original.
                if (s_originalListRounds.Value)
                    j = (int)league;
            }
            TransferPoolRules.RollMarketStrengths(p, game.Clubs[stand], random, game);
            TransferPoolRules.RollSlotFields(p, random);
            p.SetContractYears(0);
            // [ORIGINAL] 0x42CB1 leert den Platz (setmem, Datei 0x42E2A–0x42E3A): kein Spiel, Energie +0x1B = 0 (Verlauf FILE84 TAG05).
            p.RecordMatchSlot(played: false, energy: 0);
            // [ORIGINAL] Datei 0x497A1 (call 0x118:0x70, Art 1) schreibt +0x28 = Wert(Gehalt) des neuen Platzes, ohne Zufall,
            // nach +0x2C = Wert(Preis) (0x4975C); Beleg: an allen Ständen FILE01–FILE49A ist +0x28 jedes Poolangebots ≠ 0
            // (HokImportWerteTests) und stimmt mit Wert(Gehalt) im Verein des Platzes und dem Level des ziehenden Managers überein.
            // [ORIGINAL] Level: Manager am Zug (ActiveManager), beim Spielstart der erste Manager; das Original liest DGROUP [0xA70D].
            // Das Hauptmenü setzt 0xA70D = 0xA70E (Datei 0x44EB1 `mov al,[0xa70e]` / `mov [0xa70d],al`), das erklärt 0xA70D = 0xA70E
            // an allen 72 Originalständen (gesichert wird aus dem Hauptmenü). Belegt ist die Gleichheit damit für den Managerzug nach
            // dem Hauptmenü und beim Spielstart (0x5B0CF); Aufrufe aus anderen Abläufen sind nicht geprüft.
            // Beide Werte liest 0x49D36 am neuen Platz: Zähler aus dem Pool, Spiele beim Verein und Strafen 0.
            var inputs = PlayerValue.NewSlotInputs(p, new SlotStart(p.Strain, p.TrendScore, p.TrendControl), game.Clubs[slot.Club], ActorLevel(game))
                with { ClubClass = game.National.ValueClass(game.Clubs[slot.Club]) };
            p.SetMonthlySalary(Math.Max(Contracts.MinSalary, PlayerValue.Compute(inputs, PlayerValueKind.Salary, PlayerValue.NoDraw) / 3));
            slot.Owner = PoolOwner.Market;
            InsertListing(new TransferListing
            {
                Player = p,
                From = game.Clubs[slot.Club],
                Price = PlayerValue.Compute(inputs, PlayerValueKind.Price, PlayerValue.NoDraw) / 3,
                ListedDay = game.Cups.PlayedMatchDays,
                FromPool = true,
                SlotGoals = MarketSlotGoals(p),
                SlotGames = MarketSlotGames(p),
            });
        }
    }

    private static readonly AsyncLocal<bool> s_originalListRounds = new();

    /// <summary>
    /// [REMAKE] Vergleichsschalter „Durchgangszähler des Listenwechsels wie im Original“ für Verlaufsvergleich (Szenario
    /// <c>verlauf-tag</c>) und Tests; im Spiel aus. Bis zum Ende des Bereichs überschreibt die Ligasuche des Ersatzvereins den Zähler
    /// (Datei 0x49683–0x496B5, <see cref="ChangeList"/>), damit die Zugfolge mit dem Original vergleichbar bleibt. Er gilt für den laufenden
    /// Ablauf (<see cref="AsyncLocal{T}"/>), ist kein Spielstandsfeld und hat keine Einstellung im Spiel.
    /// </summary>
    public static ListRoundScope OriginalListRounds()
    {
        var previous = s_originalListRounds.Value;
        s_originalListRounds.Value = true;
        return new ListRoundScope(previous);
    }

    /// <summary>Gilt der Vergleichsschalter im laufenden Ablauf?</summary>
    public static bool IsOriginalListRounds => s_originalListRounds.Value;

    /// <summary>
    /// Ende des Bereichs aus <see cref="OriginalListRounds"/>. Ein bedingter Bereich nimmt <c>ListRoundScope?</c> mit <c>null</c>, nicht
    /// <c>default</c>.
    /// </summary>
    public readonly struct ListRoundScope : IDisposable
    {
        private readonly bool _previous;

        internal ListRoundScope(bool previous) => _previous = previous;

        /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
        public void Dispose() => s_originalListRounds.Value = _previous;
    }

    /// <summary>
    /// Vereinsfeld +0x16 ≠ 0 (Datei 0x4967C, 0x496E6): Verein eines Managers (Manager + 1) oder Land des Bundestrainers (6, Datei
    /// 0x55494).
    /// </summary>
    private static bool HasManagerField(GameState game, Club club) =>
        IsManaged(game, club) || game.National.NationalCoach?.Nation == club.Index;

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
    internal static bool ListChangeRoll(int managers, RandomSource random) => TransferRules.Random16(random, 0, managers + 2) == 0;
}
