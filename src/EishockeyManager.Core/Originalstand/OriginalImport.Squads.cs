using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Import eines Original-Spielstands: Kaderplätze und Spieler der Poolsätze.</summary>
public sealed partial class SquadModule
{
    /// <summary>
    /// Kader eines Managervereins aus den Kaderplätzen 5DC3 (Satz m) und dem Pool far:8253 (Feldkarte „Spieler“). Spieler mit
    /// gleichem Namen und gleicher Rolle behalten ihr Objekt (und ihre ID), damit Verweise des Nachspielens gültig bleiben.
    /// Ein Spieler, den der Manager auf die Transferliste gesetzt hat, steht im Original nicht mehr im Kadersatz,
    /// sondern im Marktsatz 4 (Pool-Besitzer = Manager; Feldbelege L7, FILE40 → FILE41). Seit A380 gilt das auch im Remake
    /// (<see cref="TransferMarket.Offer"/>): Der Spieler wird übernommen, steht aber nicht im Kader, nicht in der Aufstellung und
    /// nicht unter den Eingesetzten (+0x0A = 0, Datei 0x47093); das Angebot legt <c>ApplyPoolAndMarket</c> an (Beispiele
    /// FILE26 HOCK, FILE41 HOHENADL). <paramref name="squadPlayers"/> erhält je Poolindex den Spieler.
    /// </summary>
    internal void ApplySquad(OriginalSaveGame save, Club club, int record, int[] clubOf, Dictionary<int, Player> squadPlayers)
    {
        var squad = save.Block("5DC3");
        var pool = save.Block("far:8253");
        var old = club.Players.ToList();
        var players = new List<(Player Player, int Line, bool Forward, bool Dressed)>();
        var onMarket = new List<Player>();
        var lastLines = new Dictionary<Player, int>();
        // [ORIGINAL] N2: Der Satz hat 30 Plätze (0x618 / 0x34). Regulär belegt 0x42CB1 nur 29 (Grenze 0x1D, Suche über
        // +0x0F ≠ 0, Datei 0x42D6E–0x42DA1); das Einsortieren schiebt den letzten aber bis auf Index 29 (A706, Rückkehr von der
        // Liste bei 29 Spielern, A706BN: SOLBACH). Gelesen werden deshalb alle 30, belegt ist ein Platz nur mit Poolindex ≠ 0:
        // FILE77/78 Satz 0 und A706N Satz 1 Platz 29 haben dort einen Rest mit Poolindex 0 – kein Spieler (sonst ein namenloser
        // Torhüter, der am Saisonende verlängert wird).
        var places = Enumerable.Range(0, OriginalSaveGame.SquadSlotsPerManager)
            .Select(i => (Offset: record * 0x618 + i * OriginalSaveGame.SquadSlotLength, Listed: false))
            .Where(o => squad[o.Offset + 0x0F] != 0)
            .Concat(Enumerable.Range(0, OriginalSaveGame.SquadSlotsPerManager)
                .Select(i => (Offset: OriginalImport.MarketRecord * 0x618 + i * OriginalSaveGame.SquadSlotLength, Listed: true))
                .Where(o => squad[o.Offset + 0x0F] != 0 && pool[squad[o.Offset + 0x0F] * OriginalSaveGame.PoolRecordLength + 0x1A] == record));
        foreach (var (offset, listed) in places)
        {
            var slot = squad.AsSpan(offset, OriginalSaveGame.SquadSlotLength);
            if (!slot.ContainsAnyExcept((byte)0))
                continue;
            var entry = pool.AsSpan(slot[0x0F] * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
            var name = GameState.CName(entry[..0x12]);
            var role = entry[0x18] == 0 ? PlayerRole.Goalkeeper : entry[0x18] < 50 ? PlayerRole.Defender : PlayerRole.Forward;
            var player = old.FirstOrDefault(p => p.Name == name && p.Role == role);
            if (player is not null)
                old.Remove(player);
            else
            {
                player = new Player { Name = name, Role = role };
                AssignPlayerId(player);
            }
            ApplySlot(player, slot, entry, clubOf, club);
            // Reste +0x16/+0x17 eines Markt-Platzes führt SquadResidue.cs, nicht Angebotsverein und Verletzungsart.
            if (listed)
            {
                if (player.InjuredGames == 0)
                    player.InjuryKind = InjuryKinds.Unknown;
                player.OfferClubResidue = player.UnsolicitedOffer;
            }
            player.RoleValue = entry[0x18]; // [ORIGINAL] Pool +0x18 (K11, Player.RoleValue)
            squadPlayers[slot[0x0F]] = player;
            if (listed)
            {
                onMarket.Add(player); // A380: nur auf dem Markt-Platz
                lastLines[player] = slot[0x15]; // die Rückkehr kopiert den Platz (0x34 Byte, Datei 0x275D2)
                continue;
            }
            players.Add((player, slot[0x15] & 0x0F, (slot[0x15] & 0x80) != 0, slot[0x0A] != 0));
            lastLines[player] = slot[0x15];
        }

        club.ClearLineup();
        foreach (var p in old)
            club.RemovePlayer(p);
        club.WritablePlayers.Clear();
        club.WritablePlayers.AddRange(players.Select(p => p.Player));
        club.RenumberPlayers(); // Nr. = Kaderplatz + 1 (Feldkarte „Player.Number“)

        // Aufstellung: Reihe 1–3 (+0x15, Bit 0x80 Sturm), Torhüter mit Reihe 1; Plätze in Kaderfolge.
        var used = new Dictionary<(int Block, PlayerRole Role), int>();
        // [ORIGINAL] +0x15 bestimmt den Platz, nicht die Rolle (Ausweichrollen der Automatik, Datei 0x42838; Lineup.Place): Sturm
        // nach Bit 0x80, sonst Verteidigung – ein Torhüter mit Reihe 1 ohne Bit auf den freien Torhüterplatz
        // (Beleg Rundreise, vier Saisonwechsel passiv: Stürmer M.RAUBAL in der Verteidigung).
        foreach (var (player, line, forward, dressed) in players)
        {
            // [ORIGINAL] Eine Reihe ohne eingesetzt (+0x0A = 0, Handbetrieb nach Verletzung oder Abgang) zählt weder im Spiel
            // (0x120:0x66 Modus 1: +0x0A ≠ 0 und +0x15 ≠ 0) noch für die Teamwerte 0x952C, und die Aufstellung zeigt den Spieler
            // in keiner Reihe (FILE24 STEFAN/CHAIDAROV); FILE38–46 KÖLN: Felder 0x18–0x1D = Werte ohne diese Spieler.
            if (line is < 1 or > 3 || !player.Available || !dressed)
                continue;
            LineupSlot? target = player.Role == PlayerRole.Goalkeeper && !forward && line == 1 && club.Lineup.Goalkeeper is null
                ? LineupSlot.Goalkeeper
                : forward
                    ? NextSlot(line - 1, PlayerRole.Forward, Lineup.ForwardsPerBlock)
                    : NextSlot(line - 1, PlayerRole.Defender, line == 1 ? Lineup.DefendersPerBlock + 1 : Lineup.DefendersPerBlock);
            if (target is { } t)
                club.Lineup.Place(t, player);
        }
        // Eingesetzte genau wie +0x0A – erst die von der Automatik zusätzlich Eingesetzten herausnehmen,
        // sonst ist die Zahl schon voll (22) und der Ersatz des HOK käme nicht hinein. Die Einstellung „automatisch aufstellen“
        // setzt danach ApplyTactics aus 0x375 (OriginalImport.Tactics.cs).
        foreach (var (player, _, _, dressed) in players)
            if (!dressed && club.IsDressed(player) && !club.Lineup.Contains(player))
                club.Undress(player);
        foreach (var (player, _, _, dressed) in players)
            if (dressed && !club.Lineup.Contains(player) && club.DressedCount < Club.MaxDressed)
                club.Dress(player);
        // Der Spieler auf dem Markt-Platz stand im Hilfsaufbau noch im Kader, je nach dessen Zufallsfolge als Ersatz: Er ist nicht mehr
        // eingesetzt (+0x0A = 0, Datei 0x47093), auch nicht nach der Rückkehr.
        foreach (var player in onMarket)
            club.ForgetDressed(player);
        // A939: +0x15 der Plätze ohne Platz in der Aufstellung (Verletzte, nicht Ausgewählte der Neuaufstellung) bleibt erhalten
        // (Player.LastLine, Squad.LastLine.cs); der Export schreibt es zurück (Club.SlotLine).
        foreach (var (player, line) in lastLines)
            player.LastLine = club.Lineup.Contains(player) ? 0 : line;
        return;

        LineupSlot? NextSlot(int block, PlayerRole role, int capacity)
        {
            used.TryGetValue((block, role), out var n);
            if (n >= capacity)
                return null;
            used[(block, role)] = n + 1;
            // [ORIGINAL] (A937): Die Abwehrhälfte hat im Gitter drei Zellen (Datei 0x40478–0x404D7); der dritte Spieler der Reihe 1
            // mit +0x15 = 1 (auch der Feldspieler im Tor, A672) steht auf dem sechsten Feldspielerplatz. [APPROX] In den Reihen 2–3 hat
            // das Remake keinen dritten Abwehrplatz; das Original führt ihn dort unsichtbar in Zelle 5 (nicht beobachtet).
            return role == PlayerRole.Defender
                ? n == Lineup.DefendersPerBlock ? LineupSlot.SixthSkater : LineupSlot.Defender(block, n)
                : LineupSlot.Forward(block, n);
        }
    }

    /// <summary>Werte eines Kaderplatzes (0x34 Byte) und des Pool-Spielers (33 Byte). Geld in Drittel-DM (Regel 4).</summary>
    /// <param name="club">Verein des Kaderplatzes (Leihe: nie der Verleiher) oder null für einen Markt-Platz.</param>
    private void ApplySlot(Player p, ReadOnlySpan<byte> slot, ReadOnlySpan<byte> entry, int[] clubOf, Club? club)
    {
        p.Age = entry[0x14];
        p.Talent = entry[0x12];
        ApplyPoolIdentity(p, entry);
        p.Condition = slot[0x10];
        p.Technique = slot[0x11];
        p.Form = slot[0x12];
        p.PoolForm = entry[0x17] != slot[0x12] ? entry[0x17] : null; // A066: Poolform nach einer Verletzung
        // A714: Poolwerte nach der Drift, wenn sie vom Kaderplatz abweichen.
        p.PoolCondition = entry[0x15] != slot[0x10] ? entry[0x15] : null;
        p.PoolTechnique = entry[0x16] != slot[0x11] ? entry[0x16] : null;
        p.Strain = slot[0x13];
        p.TrendControl = slot[0x14];
        // [ORIGINAL] Kennzeichen „hat gespielt“ +0x1A Bit 7 und Energie +0x1B vom letzten Spiel (Player.Slot.cs); im Marktplatz
        // trägt +0x1A die Sperre, der Export schreibt dort die Sperre darüber.
        p.RecordMatchSlot((slot[0x1A] & 0x80) != 0, slot[0x1B]);
        // [ORIGINAL] Tendenzwert Kaderplatz +0x0E (30 … 68, Start random(35, 65) Datei 0x4907A; Anzeige (Wert − 30) / 13, 0x41AE0 –
        // Player.Slot.cs); die Stufe folgt daraus. [APPROX] 0 (nicht gesetzt) lässt die Stufe des Nachspielens stehen.
        p.TrendScore = slot[0x0E];
        p.PlayedLine = slot[0x02]; // A093: eingespielte Reihe, Stand a093 FILE73/FILE74
        if (p.TrendScore != 0)
            p.Trend = Player.TrendOf(p.TrendScore);
        p.Penalties5 = slot[0x00];
        p.Penalties2 = slot[0x01];
        var goals = slot[0x03] + slot[0x04] + slot[0x05];
        p.Games = slot[0x06] + slot[0x07] + slot[0x08];
        // A135 (Schema 43): Zähler je Wettbewerb – Saisonspiele +0x06/+0x07/+0x08 (Byte), beim Verein
        // +0x1C/+0x1E/+0x20 (Wort); der Übertrag ist der Vereinswert ohne die laufende Saison (Player.Competitions.cs).
        p.CupGames = slot[0x07];
        p.EuropeGames = slot[0x08];
        p.PlayoffGames = club is null ? 0 : slot[0x06] - entry[0x1C]; // Pool +0x1C ohne Play-offs und Aufstiegsrunde (Player.Competitions.cs)
        p.ClubGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1C..]) - slot[0x06];
        p.ClubCupGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1E..]) - slot[0x07];
        p.ClubEuropeGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x20..]) - slot[0x08];
        if (p.Role == PlayerRole.Goalkeeper)
        {
            // [ORIGINAL] A624: Gegentore des Torhüters stehen nur in +0x03. Der einzige zählende Schreiber
            // (Datei 0xA3F7, Torhüter auf dem Eis: Rollenwert 0, +0x0A und +0x15 ≠ 0) zählt nur bei Wettbewerbscode DGROUP 0xD0C2 = 7
            // (Liga) und nur +0x03 hoch (Grenze 0xFF); +0x04/+0x05 und die Vereinswerte +0x22–0x27 schreibt nur der Torschütze
            // (Datei 0x542F4–0x54333, Feldspieler). An allen Ständen FILE01–FILE49A sind sie bei jedem Torhüter 0 – das HOK führt
            // keine Gegentore je Wettbewerb und keinen Vereinswert, der Import verliert nichts. Tore je Wettbewerb und Überträge 0.
            // Beim Anlegen des Platzes kopiert 0x42E9A noch Pool +0x1B (kein zählender Schreiber).
            p.CupGoals = p.EuropeGoals = 0;
            p.ClubGoalsCarry = p.ClubCupGoalsCarry = p.ClubEuropeGoalsCarry = 0;
            p.Goals = 0;
            p.GoalsAgainst = slot[0x03];
            p.GoalieMinutes = BinaryPrimitives.ReadUInt16LittleEndian(entry[0x1F..]);
            p.Assists = 0;
        }
        else
        {
            p.Goals = goals;
            p.CupGoals = slot[0x04];
            p.EuropeGoals = slot[0x05];
            p.ClubGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x22..]) - slot[0x03];
            p.ClubCupGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x24..]) - slot[0x04];
            p.ClubEuropeGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x26..]) - slot[0x05];
            p.Assists = BinaryPrimitives.ReadUInt16LittleEndian(entry[0x1F..]);
        }
        p.InjuredGames = (slot[0x09] & 0x02) != 0 ? slot[0x0D] : 0;
        // [ORIGINAL] Die Heilung 0x7C12 löscht nur Bit 0x02 und +0x0D; die Art +0x17 eines Kaderplatzes bleibt stehen (FILE23,
        // FILE37A–FILE46); 0 ohne Verletzung gilt als unbekannt.
        if (p.InjuredGames > 0)
            p.InjuryKind = slot[0x17];
        else if (club is not null)
            p.InjuryKind = slot[0x17] != 0 ? slot[0x17] : InjuryKinds.Unknown;
        // [ORIGINAL] A625: Das Original führt im Spielstand keine Spielsperre. Bit 0 von Kaderplatz +0x09 setzt nur Datei 0x35C03
        // und löschen Datei 0x35796, 0x55164, 0x551E1 und 0x07C73 – eine Laufzeitmarke, beim Sichern immer 0 (alle 97 Stände des
        // Referenz-Repos; DOSBox FILE85 → F85TAG, alle 54 belegten Plätze 0). Der Import setzt die Sperre deshalb auf 0.
        p.SuspendedGames = 0;
        p.ContractYears = slot[0x0B];
        // [ORIGINAL] Kaderplatz +0x18 (docs/transfer.md): Bit 0x80 „wird sich mit Ablauf des Vertrages zur Ruhe setzen“ (Test bei 0x4A6C7 im Zweig ab 0x4A692),
        // > 99 Angebot des Spielers „von 1 auf n Jahre“ mit n = +0x18 − 100 (0x4A3AF; Saisonende 0x27D05 schreibt 101), sonst
        // Verhandlungssperre in Tagen. Die Meldung dazu steht im Pool +0x1E (offene Meldung), nicht im Vertragsfeld.
        var notice = slot[0x18];
        (p.Notice, p.NoticeYears, p.NegotiationLock) = (notice & 0x80) != 0 ? (ContractNotice.Retiring, 0, 0)
            : notice > 99 ? (ContractNotice.Offered, notice - 100, 0)
            : (ContractNotice.None, 0, (int)notice);
        p.HiddenSkill1 = slot[0x19] & 0x0F;
        p.HiddenSkill2 = slot[0x19] >> 4;
        p.MonthlySalaryThirds = BinaryPrimitives.ReadInt32LittleEndian(slot[0x28..]);
        var price = BinaryPrimitives.ReadUInt32LittleEndian(slot[0x2C..]);
        p.InsuranceLocked = (price & 0x8000_0000) != 0;
        p.PurchasePrice = (price & 0x7FFF_FFFF) / 3;
        p.InsurancePremiumThirds = BinaryPrimitives.ReadInt32LittleEndian(slot[0x30..]);
        p.UnsolicitedOffer = (slot[0x09] & 0x40) != 0 && slot[0x16] < clubOf.Length ? _game.Clubs[clubOf[slot[0x16]]] : null;
        // [ORIGINAL] Verein eines erloschenen Angebots bleibt in +0x16 stehen (SquadResidue.cs); 0 gilt als leer.
        p.OfferClubResidue = p.UnsolicitedOffer
                             ?? (club is not null && slot[0x16] is > 0 and var c && c < clubOf.Length ? _game.Clubs[clubOf[c]] : null);
        // A115: Leihe. [ORIGINAL] Kaderplatz +0x0C = Verein + 0x80 (Datei 0x47920–0x47925 bei der Leihe, 0 sonst;
        // Prüfung „… ist leider von <Verein> nur ausgeliehen“ Datei 0x4A692, docs/transfer.md), Pool +0x1A bleibt beim Verleiher
        // (4 = Markt). FILE44 VALLIERE: +0x0C = 0xB9 (Vereinssatz 57, ein Land), Pool +0x1A = 4; am Saisonende frei ohne Ablöse (FILE46,
        // Pool +0x1A = 6, Datei 0x275FF). Der Verein in +0x0C ist der Vereinssatz des Originals (0–47 Ligavereine, ab 52 Länder;
        // Abbildung clubOf wie bei +0x16).
        // [APPROX] Stammvertrag (Laufzeit, Gehalt, Versicherung) in PlayerLoan unbelegt: Werte des Leih-Kaderplatzes; der
        // Saisonwechsel braucht nur den Verleiher (EndSquadSeason).
        var loanSlot = slot[0x0C] & 0x7F;
        if (club is not null && (slot[0x0C] & 0x80) != 0 && loanSlot < clubOf.Length && _game.Clubs[clubOf[loanSlot]] is { } lender
            && (entry[0x1A] >= OriginalImport.PoolOwnerMarket || lender != club))
        {
            p.OnLoan = true;
            p.Loan = new PlayerLoan(lender, p.ContractYears, p.MonthlySalary, p.Insured,
                FromMarket: entry[0x1A] >= OriginalImport.PoolOwnerMarket);
        }
        else
        {
            p.OnLoan = false;
            p.Loan = null;
        }
    }

    /// <summary>
    /// Felder des Poolsatzes, die nur dort stehen. [ORIGINAL] +0x13 Ausländerkennung (<see cref="Player.IsForeigner"/>), +0x19 Länderspiele
    /// (Spalte „Lä-Sp.“ Datei 0x3C7DC, Zuschlag im Spiel Datei 0x9AE5, Zähler Datei 0x872B).
    /// </summary>
    private static void ApplyPoolIdentity(Player p, ReadOnlySpan<byte> entry)
    {
        p.IsForeigner = entry[0x13] != 0;
        p.Caps = entry[0x19];
    }

    /// <summary>
    /// Spieler eines Poolplatzes, der in keinem übernommenen Managerkader steht: der gleichnamige des Nachspielens
    /// (<paramref name="reused"/>, behält Objekt und ID) oder ein neuer, mit den Werten des Poolsatzes und ohne Vertrag.
    /// </summary>
    internal Player ApplyPoolPlayer(Player? reused, string name, PlayerRole role, ReadOnlySpan<byte> e)
    {
        var player = reused;
        if (player is null)
        {
            player = new Player { Name = name, Role = role };
            AssignPlayerId(player);
        }
        player.Age = e[0x14];
        player.Talent = e[0x12];
        player.Condition = e[0x15];
        player.Technique = e[0x16];
        player.Form = e[0x17];
        player.ContractYears = 0;
        player.MonthlySalary = 0;
        ApplyPoolStatistics(player, e);
        return player;
    }

    /// <summary>Felder, die der Poolsatz auch zu einem Spieler im Managerkader führt.</summary>
    internal static void ApplyPoolPlace(Player player, ReadOnlySpan<byte> e)
    {
        ApplyPoolIdentity(player, e);
        player.RoleValue = e[0x18]; // [ORIGINAL] Pool +0x18 bleibt am Platz (K11, Player.RoleValue)
    }

    /// <summary>
    /// Poolspieler auf einem Marktplatz (Satz 4): Kaderplatz <paramref name="s"/> mit Gehalt +0x28 (A607), Statistik aus dem Poolsatz
    /// <paramref name="e"/>, kein Vertrag.
    /// </summary>
    internal void ApplyMarketSlot(Player p, ReadOnlySpan<byte> s, ReadOnlySpan<byte> e, int[] clubOf)
    {
        ApplySlot(p, s, e, clubOf, club: null);
        // [ORIGINAL] Rangliste und Gutschrift nach dem Spieltag führen den Poolsatz (+0x1B/+0x1C/+0x1F, Datei 0x25E30,
        // 0x5028); die Zähler des Marktplatzes bleiben nach dem Saisonwechsel auf der Vorsaison stehen (FILE85 JOORIS +0x03 = 19,
        // Pool 0, Statistik im Original leer). [APPROX] Das Remake führt einen Wertesatz: die Statistik des Poolsatzes; die
        // Vereinswerte (+0x1C–0x27) bleiben die des Marktplatzes, die Überträge gleichen den Unterschied aus.
        ApplyPoolStatistics(p, e);
        KeepMarketClubCounters(p, s);
        p.ContractYears = 0; // +0x0B = 0 bzw. 0xFF nach dem Saisonende (0x27500), kein Vertrag
        p.PurchasePrice = 0;
        p.InsurancePremium = 0;
        p.InsuranceLocked = false;
    }

    /// <summary>
    /// Jeder Name nur einmal: Poolnamen aus den Computerkadern nehmen, Ersatz aus den übrigen Poolspielern des Nachspielens
    /// (<paramref name="spare"/>) oder ein neuer Spieler (Regel bei <see cref="TransferModule.ApplyPoolAndMarket"/>).
    /// </summary>
    internal void ReplacePoolNamesInSquads(List<PoolSlot> slots, Dictionary<int, Player> players, List<Player> spare)
    {
        var names = slots.Select(s => s.Player.Name)
            .Concat(_game.Managers.SelectMany(m => _game.Clubs[m.ClubIndex].Players).Select(p => p.Name)).ToHashSet(StringComparer.Ordinal);
        // Vergebene Plätze ohne Managerkader (verlorene Spieler) zählen mit: ihr Name gehört dem Platz.
        var managerPlayers = _game.Managers.SelectMany(m => _game.Clubs[m.ClubIndex].Players).ToHashSet(ReferenceEqualityComparer.Instance);
        var poolNames = slots.Where(s => s.Owner != PoolOwner.Taken || !managerPlayers.Contains(s.Player))
            .Select(s => s.Player.Name).ToHashSet(StringComparer.Ordinal);
        var used = players.Values.ToHashSet(ReferenceEqualityComparer.Instance);
        var replacements = spare.Where(p => !used.Contains(p) && !names.Contains(p.Name)).ToList();
        var inUse = _game.Clubs.SelectMany(c => c.Players).Concat(_game.Transfers.RetiredPlayers).Select(p => p.Name).Concat(names)
            .ToHashSet(StringComparer.Ordinal);
        var freeNames = new Queue<string>(_game.Transfers.TransferMarket.DatabaseNames.Select(n => n.Name).Distinct()
            .Where(n => !inUse.Contains(n) && replacements.All(r => r.Name != n)));
        foreach (var club in _game.Clubs.Where(c => !_game.Seasons.IsClubManaged(c.Index)))
        {
            var removed = club.Players.Where(p => poolNames.Contains(p.Name)).ToList();
            foreach (var p in removed)
            {
                club.RemovePlayer(p);
                _game.National.NationalCoach?.Remove(p);
                var stand = replacements.FirstOrDefault(r => r.Role == p.Role);
                if (stand is not null)
                    replacements.Remove(stand);
                else
                {
                    // Kein Poolspieler dieser Art übrig: neuer Spieler mit den Werten des alten und einem freien Datenbanknamen.
                    stand = new Player
                    {
                        Name = freeNames.Count > 0 ? freeNames.Dequeue() : $"SPIELER {NextPlayerId}",
                        Role = p.Role, Age = p.Age, Talent = p.Talent, Condition = p.Condition, Technique = p.Technique, Form = p.Form,
                        Strain = p.Strain,
                    };
                    AssignPlayerId(stand);
                }
                stand.UnsolicitedOffer = null;
                PlayerFactory.Join(club, stand, Math.Max(1, p.ContractYears), loan: false, managerSquad: false);
            }
            if (removed.Count > 0)
                club.Lineup.FillGaps(club.Players);
        }
    }

    /// <summary>
    /// Vereinswerte eines Marktplatzes (+0x1C/+0x1E/+0x20 Spiele, +0x22/+0x24/+0x26 Tore, Wort) bei Saisonwerten aus dem Poolsatz:
    /// Übertrag = Vereinswert − Saisonwert, damit Anzeige und Export den Vereinswert des Marktplatzes behalten.
    /// </summary>
    private static void KeepMarketClubCounters(Player p, ReadOnlySpan<byte> slot)
    {
        p.ClubGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1C..]) - (p.Games - p.CupGames - p.EuropeGames);
        p.ClubCupGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x1E..]) - p.CupGames;
        p.ClubEuropeGamesCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x20..]) - p.EuropeGames;
        if (p.Role == PlayerRole.Goalkeeper)
            return;
        p.ClubGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x22..]) - (p.Goals - p.CupGoals - p.EuropeGoals);
        p.ClubCupGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x24..]) - p.CupGoals;
        p.ClubEuropeGoalsCarry = BinaryPrimitives.ReadInt16LittleEndian(slot[0x26..]) - p.EuropeGoals;
    }

    /// <summary>
    /// Statistikwerte eines Poolplatzes ohne Kaderplatz eines Managers (frei, Markt,
    /// verloren). [ORIGINAL] Pool +0x1B Tore bzw. Gegentore (Byte), +0x1C Spiele (Byte), +0x1F Vorlagen bzw. Torhüterminuten (Wort);
    /// Schreiber 0x5028/0x4DB6 nach dem Spieltag (docs/spielberechnung.md §5), Leser Ranglisten und Einzelprämien 0x25E30. FILE84
    /// Pool 12 DIETZSCH: 103 Gegentore, 42 Spiele, 2640 Minuten. Ein Marktplatz übernimmt danach die Werte seines Kaderplatzes
    /// (<c>ApplySlot</c>). Strafen und Zähler je Wettbewerb führt der Pool nicht (0).
    /// </summary>
    private static void ApplyPoolStatistics(Player player, ReadOnlySpan<byte> e)
    {
        player.Games = e[0x1C];
        player.Penalties2 = player.Penalties5 = 0;
        player.ResetCompetitionCounters();
        var word = BinaryPrimitives.ReadUInt16LittleEndian(e[0x1F..]);
        if (player.Role == PlayerRole.Goalkeeper)
        {
            player.Goals = player.Assists = 0;
            player.GoalsAgainst = e[0x1B];
            player.GoalieMinutes = word;
        }
        else
        {
            player.Goals = e[0x1B];
            player.Assists = word;
            player.GoalsAgainst = player.GoalieMinutes = 0;
        }
    }

    /// <summary>
    /// Kaderplatz eines Nominierten. A412: [ORIGINAL] Satz 5 ist ein eigener Kaderplatz (Werte, Belastung, Zähler, Verletzung); der
    /// Spieler im Verein bzw. Pool behält seine Werte.
    /// </summary>
    internal Player CreateNationalSlot(Player player, ReadOnlySpan<byte> s, ReadOnlySpan<byte> e, int[] clubOf)
    {
        var slot = player.CopyForNationalSlot();
        ApplySlot(slot, s, e, clubOf, club: null);
        slot.PoolForm = null;
        AssignPlayerId(slot);
        return slot;
    }
}
