using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Spielerpool far:8253, Kaderplätze 0x5DC3 der Managervereine (Satz 0–3) und der Transfermarkt (Satz 4); Nationalkader (Satz 5) in
    /// <see cref="WriteNational"/>. Umkehrung von <c>ApplySquad</c>, <c>ApplySlot</c> und <c>ApplyPoolAndMarket</c>.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Pool +0x00 Name, +0x12 Talent, +0x14 Alter, +0x15–0x17 Grundwerte, +0x18 Rollenwert, +0x1A Besitzer (0–3 Manager,
    ///   4 Markt, 6 frei), +0x1D Verein (Satzplatz, 0xFF keiner), +0x1F Vorlagen bzw. beim Torhüter Spielminuten.</item>
    /// <item>[ORIGINAL] Pool +0x13 Ausländerkennung und +0x19 Länderspiele aus dem Spieler, Umkehrung von <c>ApplyPoolIdentity</c>.</item>
    /// <item>[ORIGINAL] Kaderplatz: Felder wie <c>ApplySlot</c>; Platz = Kaderfolge (Nr. − 1), Angebote eines Managers stehen im Marktsatz
    ///   mit Pool-Besitzer = Manager (A380, FILE41).</item>
    /// <item>[ORIGINAL] Jeder Spieler eines Managerkaders steht auf seinem Poolplatz (<see cref="TransferMarket.SeatManagerSquads"/>);
    ///   die frühere Ersatzregel (freier Ligaplatz, dessen Poolspieler entfällt) gibt es nicht mehr. Die Bytes hinter dem Namen
    ///   trägt danach <see cref="WritePoolResidue"/> aus dem importierten Stand ein; +0x1E (offene Meldung)
    ///   <see cref="WriteMessages"/>.</item>
    /// <item>[ORIGINAL] Pool +0x1B Tore bzw. Gegentore und +0x1C Spiele der Poolplätze
    ///   ohne Managerkader (frei, Markt, verloren) wie <c>ApplyPoolStatistics</c> (Schreiber 0x5028/0x4DB6, FILE84 Pool 12: 103/42);
    ///   im Managerkader aus dem Kaderplatz (<see cref="WriteManagerPoolStatistics"/>), der Import liest sie dort aus dem Kaderplatz.</item>
    /// </list>
    /// </summary>
    private void WriteSquadsAndPool(OriginalSaveWriter w, int[] slotOf, byte[]? clubDatabase)
    {
        var names = clubDatabase is null ? [] : OriginalExport.DatabasePlayerNames(clubDatabase);
        void WritePoolEntry(byte[] pool, int index, Player p, byte owner, int clubSlot) =>
            GameState.WritePoolEntry(pool, index, p, owner, clubSlot, names);
        var pool = w.Block("far:8253");
        var squad = w.Block("5DC3");
        var indexOf = PoolIndices();
        // [ORIGINAL] Satz 0 ist leer bis auf Besitzer 6 (FILE01).
        pool[0x1A] = 6;
        foreach (var slot in Transfers.TransferMarket.Pool)
        {
            if (slot.Index is < 1 or >= TransferPoolRules.Size)
                continue;
            var owner = slot.Owner switch
            {
                PoolOwner.Market => OriginalImport.PoolOwnerMarket,
                // ohne Spieler im Managerkader der gemerkte Manager (verloren, „nur Weltkugel“), sonst 6.
                PoolOwner.Taken => (byte)(ManagerOf(slot.Player) is { } holder ? LoanPoolOwner(slot.Player, holder)
                    : slot.Manager is >= 0 and < 4 ? slot.Manager : 6),
                _ => (byte)6,
            };
            var club = slot.Owner == PoolOwner.Taken && ClubOf(slot.Player) is { } c ? c.Index : slot.Club;
            WritePoolEntry(pool, slot.Index, slot.Player, owner, club >= 0 && club < slotOf.Length ? slotOf[club] : 0xFF);
            if (ManagerOf(slot.Player) is null)
                WritePoolStatistics(pool, slot.Index, slot.Player);
        }

        var marketTwins = Transfers.TransferMarket.Pool
            .Where(s => s.Owner == PoolOwner.Market && indexOf.Any(e => e.Value == s.Index && !ReferenceEquals(e.Key, s.Player)))
            .Select(s => s.Index).ToHashSet();
        // Kader von Satz 0 auch im Modus „nur Weltkugel“ (Gegenstück zum Import, Rundreise FILE18–FILE20, FILE47–FILE49A).
        for (var m = 0; m < Managers.Count; m++)
        {
            var club = Clubs[Managers[m].ClubIndex];
            var players = club.Players.ToList();
            for (var i = 0; i < Math.Min(players.Count, OriginalSaveGame.SquadSlotsPerManager); i++)
            {
                var p = players[i];
                if (!indexOf.TryGetValue(p, out var index))
                    continue; // [APPROX] kein Poolplatz mehr frei
                // Ein Marktsatz gleichen Namens bleibt Marktsatz (FILE41: Pool 179 Besitzer 4 zugleich Kaderplatz 24).
                if (!marketTwins.Contains(index))
                    WritePoolEntry(pool, index, p, (byte)LoanPoolOwner(p, m), slotOf[club.Index]);
                var at = m * 0x618 + i * OriginalSaveGame.SquadSlotLength;
                WriteSlot(squad.AsSpan(at, OriginalSaveGame.SquadSlotLength), p, index, slotOf, club);
                var s = squad.AsSpan(at, OriginalSaveGame.SquadSlotLength);
                s[0x0A] = (byte)(club.IsDressed(p) ? 1 : 0);
                s[0x15] = (byte)club.SlotLine(p); // 0 Reserve, sonst Teil (Bit 7) und Reihe + 1; Feldspieler im Tor 1 (A672)
                if (!marketTwins.Contains(index))
                    WriteManagerPoolStatistics(pool, index, p, s);
            }
        }

        // Transfermarkt: Satz 4 in Listenfolge (+0x0F Poolindex, Werte, +0x1A Sperre, +0x2C Preis).
        var k = 0;
        foreach (var listing in Transfers.TransferMarket.Listings)
        {
            if (k >= OriginalSaveGame.SquadSlotsPerManager)
                break;
            if (!indexOf.TryGetValue(listing.Player, out var index))
                continue;
            var marketSlot = squad.AsSpan(OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength,
                OriginalSaveGame.SquadSlotLength);
            WriteMarketSlot(marketSlot, listing, index, slotOf);
            if (listing.Seller is { } seller && Managers.ToList().IndexOf(seller) is var m and >= 0)
            {
                pool[index * OriginalSaveGame.PoolRecordLength + 0x1A] = (byte)m;
                // [ORIGINAL] Angebot eines Managers: Der Platz kommt aus dem Kader (A380), der Poolsatz trägt die Zähler wie im Kader
                // (FILE26 Pool 99: 1 Tor, 3 Spiele wie Markt-Platz 7).
                WriteManagerPoolStatistics(pool, index, listing.Player, marketSlot);
            }
            k++;
        }
        // [ORIGINAL] Hinter der Liste die Reste freigegebener Plätze bis Platz 10 (0x425B6, SquadResidue.cs).
        for (; k <= TransferMarket.LastMarketSlot; k++)
            Transfers.TransferMarket.CopyMarketResidue(k, squad.AsSpan(OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength,
                OriginalSaveGame.SquadSlotLength));
    }

    /// <summary>Markt-Platz eines Angebots (Satz 4): Kaderplatz des Spielers, +0x1A Sperre, offenes Gebot, +0x2C Preis.</summary>
    private void WriteMarketSlot(Span<byte> s, TransferListing listing, int index, int[] slotOf)
    {
        WriteSlot(s, listing.Player, index, slotOf, null);
        // [ORIGINAL] Zähler des Markt-Platzes vom Listen, der Poolsatz zählt weiter (Transfer.MarketSlot.cs).
        if (listing.SlotGoals >= 0)
            s[0x03] = (byte)listing.SlotGoals;
        if (listing.SlotGames >= 0)
            s[0x06] = (byte)listing.SlotGames;
        if (listing.FromPool)
        {
            s[0x0B] = (byte)listing.SlotContract; // [ORIGINAL] 0xFF nach dem Saisonende (Transfer.MarketSlot.cs)
            // [ORIGINAL] Vereinszähler +0x1C–0x27 bleiben 0: 0x42CB1 leert den Platz (Datei 0x42E2A–0x42E3A, setmem 0x34 Byte) und
            // kopiert nur +0x03/+0x06; der Spieler zählt danach nur im Poolsatz (Verlauf FILE52 TAG01–TAG08 Platz 1, 3, 6).
            s[0x1C..0x28].Clear();
        }
        s[0x1A] = OriginalExport.Byte(listing.RejectedBy);
        // [ORIGINAL] Offenes Gebot: +0x09 Bit 0x80, Verein in +0x16 (Datei 0x07355–0x0736E; Umkehrung von ApplyPoolAndMarket).
        if (listing.Seller is not null && Transfers.TransferMarket.Bids.FirstOrDefault(b => b.Listing == listing) is { } bid)
        {
            s[0x09] |= 0x80;
            s[0x16] = (byte)slotOf[bid.Buyer.Index];
        }
        BitConverter.GetBytes((int)Math.Min(listing.Price * 3, int.MaxValue)).CopyTo(s[0x2C..]);
    }

    /// <summary>
    /// Bild des Markt-Platzes eines Angebots, wie der Export ihn schreibt; Rest beim Freigeben (SquadResidue.cs).
    /// Ohne Poolplatz bleibt es leer.
    /// </summary>
    internal byte[] MarketSlotImage(TransferListing listing)
    {
        var s = new byte[OriginalSaveGame.SquadSlotLength];
        if (PoolIndices().TryGetValue(listing.Player, out var index))
            WriteMarketSlot(s, listing, index, OriginalExport.Slots(this));
        return s;
    }

    /// <summary>
    /// Poolindex je Spieler (Pool des Transfermarkts, Satz 1–199). [ORIGINAL] Die Spieler der Managervereine stehen im Pool (Besitzer =
    /// Manager, FILE01/05: 25 vergeben); im Remake ebenso (<see cref="TransferMarket.SeatManagerSquads"/>; A411,
    /// auch im Modus „nur Weltkugel“, der Ersatzweg für Kaderspieler ohne Poolplatz samt A848 ist entfallen), jeder Index gehört
    /// genau einem Spieler. Einzige Ausnahme: ein Kaderspieler, dessen Poolsatz gleichen Namens und gleicher Art
    /// im Original auf dem Markt blieb (Import, FILE41 Kaderplatz 24 → Pool 179, Besitzer 4) – derselbe Spieler, der Kaderplatz verweist
    /// auf diesen Satz, der Satz bleibt Marktsatz. [APPROX] Ein Kaderspieler ohne Platz (nur denkbar, wenn beim Laden eines Altstands
    /// kein Ligaplatz seiner Art frei war, und für Stände im Modus „nur Weltkugel“ mit Schema 65, in denen der
    /// Kader von Satz 0 nicht im Pool steht) entfällt im Export.
    /// </summary>
    internal Dictionary<Player, int> PoolIndices()
    {
        var map = new Dictionary<Player, int>(ReferenceEqualityComparer.Instance);
        foreach (var slot in Transfers.TransferMarket.Pool)
            if (slot.Index is >= 1 and < TransferPoolRules.Size)
                map.TryAdd(slot.Player, slot.Index);
        var managed = Managers.Select(m => m.ClubIndex).ToHashSet();
        foreach (var club in managed.Select(i => Clubs[i]))
            foreach (var p in club.Players.Where(p => !map.ContainsKey(p)))
            {
                var twin = Transfers.TransferMarket.Pool.FirstOrDefault(s => s.Owner != PoolOwner.Taken && s.Player.Name == p.Name
                                                                   && s.Player.Role == p.Role && s.Index < TransferPoolRules.Size);
                if (twin is not null && !map.Any(e => e.Value == twin.Index && club.Players.Contains(e.Key)))
                    map[p] = twin.Index;
            }
        // A412: Kaderplätze des Satzes 5 verweisen auf den Poolplatz ihres Spielers (+0x0F).
        if (National.NationalCoach is { } coach)
            foreach (var member in coach.Squad)
                if (map.TryGetValue(member.Source, out var index))
                    map.TryAdd(member.Player, index);
        return map;
    }

    /// <summary>
    /// Pool-Besitzer +0x1A eines Spielers im Kader von Manager <paramref name="holder"/>. [ORIGINAL] A629 (FILE76): ein an
    /// einen Mitmanager geliehener Spieler gehört weiter dem Verleiher (Pool 100: +0x1A = 0, +0x1D = Verein des Entleihers); die
    /// Rückkehr am Saisonende richtet sich nach diesem Besitzer (Datei 0x27547–0x27665). [APPROX] Leihe von einem Computerverein:
    /// Besitzer = Entleiher (nicht aufgenommen).
    /// </summary>
    private int LoanPoolOwner(Player player, int holder)
    {
        if (player.Loan?.Origin is not { } origin)
            return holder;
        for (var m = 0; m < Managers.Count && m < OriginalImport.MarketRecord; m++)
            if (Managers[m].ClubIndex == origin.Index)
                return m;
        return holder;
    }

    private int? ManagerOf(Player player)
    {
        for (var m = 0; m < Managers.Count; m++)
            if (Clubs[Managers[m].ClubIndex].Players.Contains(player)
                || Transfers.TransferMarket.Listings.Any(l => l.Player == player && l.Seller == Managers[m]))
                return m;
        return null;
    }

    private Club? ClubOf(Player player) => Clubs.FirstOrDefault(c => c.Players.Contains(player))
        ?? Transfers.TransferMarket.Listings.FirstOrDefault(l => l.Player == player && l.Seller is not null)?.From;

    private static void WritePoolEntry(byte[] pool, int index, Player p, byte owner, int clubSlot, Dictionary<string, byte[]> names)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        // [ORIGINAL] Namen aus der Datenbank kopiert das Original roh (Ö meist 0x99, BRANNSTRÖM als 0x5C; FILE01); andere Namen in der
        // Schreibweise der Stände (OriginalSaveWriter.Encode).
        // Das ganze Feld schreiben (Name, Endnull, Rest 0), sonst bleibt ein vorher hier geschriebener Name stehen.
        e[..0x12].Clear();
        if (names.TryGetValue(p.Name, out var raw))
            raw.AsSpan(0, Math.Min(raw.Length, 0x11)).CopyTo(e);
        else
            OriginalSaveWriter.Name(p.Name, 0x12).CopyTo(e);
        e[0x12] = OriginalExport.Byte(p.Talent);
        e[0x13] = (byte)(p.IsForeigner ? 1 : 0);
        e[0x14] = OriginalExport.Byte(p.Age);
        // [ORIGINAL] Pool +0x15/+0x16 = Poolwerte (Drift 0x054D9 auch bei Spielern mit Kaderplatz, A714).
        e[0x15] = OriginalExport.Byte(p.PoolStrengths.Condition);
        e[0x16] = OriginalExport.Byte(p.PoolStrengths.Technique);
        e[0x17] = OriginalExport.Byte(p.PoolForm ?? p.Form); // A066
        e[0x18] = OriginalExport.Byte(p.RoleValue); // [ORIGINAL] Pool +0x18 (K11, Player.RoleValue)
        e[0x19] = OriginalExport.Byte(p.Caps);
        e[0x1A] = owner;
        e[0x1D] = (byte)clubSlot;
        BitConverter.GetBytes((ushort)Math.Clamp(p.Role == PlayerRole.Goalkeeper ? p.GoalieMinutes : p.Assists, 0, ushort.MaxValue))
            .CopyTo(e[0x1F..]);
    }

    /// <summary>
    /// Pool +0x1B Tore bzw. Gegentore und +0x1C Spiele (je ein Byte) eines Poolplatzes ohne Managerkader; Umkehrung von
    /// <c>ApplyPoolStatistics</c>. Die Vorlagen bzw. Minuten (+0x1F) schreibt <see cref="WritePoolEntry"/>.
    /// </summary>
    private static void WritePoolStatistics(byte[] pool, int index, Player p)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        e[0x1B] = OriginalExport.Byte(p.Role == PlayerRole.Goalkeeper ? p.GoalsAgainst : p.Goals);
        e[0x1C] = OriginalExport.Byte(p.Games);
    }

    /// <summary>
    /// Pool +0x1B Tore und +0x1C Spiele eines Spielers im Managerkader. [ORIGINAL] Die Spielabrechnung 0x544C0 zählt je Spiel der
    /// Liga (Wettbewerb 0) neben dem Kaderplatz +0x06 auch Pool +0x1C hoch (Datei 0x54937–0x54948), ein Tor zählt am Poolsatz +0x1B
    /// (Datei 0x542AC–0x542F0, ebenfalls nur Wettbewerb 0); an allen Ständen FILE01–FILE93 und im Verlauf FILE52 TAG01–08 gleich Kaderplatz +0x06 bzw. +0x03 (Ligatore
    /// der Feldspieler). Beim Torhüter kopiert erst die Rangliste 0x25E30 die Gegentore nach +0x1B (Datei 0x25E6E, gekappt auf 99,
    /// FILE39–FILE43 Pool 3: 99); eine Anzeige, die das Remake nicht nachbildet (AGENTS.md §4). [APPROX] Der Export schreibt den Wert
    /// des importierten Stands (<see cref="KeptPoolByte"/>), ohne Import 0. Spiele in Play-offs und Aufstiegsrunde zählen nur am
    /// Kaderplatz (<see cref="Player.PlayoffGames"/>).
    /// </summary>
    private void WriteManagerPoolStatistics(byte[] pool, int index, Player p, ReadOnlySpan<byte> slot)
    {
        var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
        e[0x1B] = p.Role != PlayerRole.Goalkeeper ? slot[0x03] : KeptPoolByte(index, 0x1B);
        e[0x1C] = OriginalExport.Byte(slot[0x06] - p.PlayoffGames);
    }

    /// <summary>Kaderplatz (0x34 Byte) aus einem Spieler; Umkehrung von <c>ApplySlot</c>.</summary>
    private void WriteSlot(Span<byte> s, Player p, int poolIndex, int[] slotOf, Club? club)
    {
        s[0x00] = OriginalExport.Byte(p.Penalties5);
        s[0x01] = OriginalExport.Byte(p.Penalties2);
        if (p.Role == PlayerRole.Goalkeeper)
        {
            // [APPROX] Gegentore ohne Wettbewerb: alles in die Liga (+0x03); Vereinswert +0x22 bleibt 0 (FILE05, FILE41).
            s[0x03] = OriginalExport.Byte(p.GoalsAgainst);
        }
        else
        {
            s[0x03] = OriginalExport.Byte(p.Goals - p.CupGoals - p.EuropeGoals);
            s[0x04] = OriginalExport.Byte(p.CupGoals);
            s[0x05] = OriginalExport.Byte(p.EuropeGoals);
            BitConverter.GetBytes((short)(s[0x03] + p.ClubGoalsCarry)).CopyTo(s[0x22..]);
            BitConverter.GetBytes((short)(s[0x04] + p.ClubCupGoalsCarry)).CopyTo(s[0x24..]);
            BitConverter.GetBytes((short)(s[0x05] + p.ClubEuropeGoalsCarry)).CopyTo(s[0x26..]);
        }
        s[0x06] = OriginalExport.Byte(p.Games - p.CupGames - p.EuropeGames);
        s[0x07] = OriginalExport.Byte(p.CupGames);
        s[0x08] = OriginalExport.Byte(p.EuropeGames);
        BitConverter.GetBytes((short)(s[0x06] + p.ClubGamesCarry)).CopyTo(s[0x1C..]);
        BitConverter.GetBytes((short)(s[0x07] + p.ClubCupGamesCarry)).CopyTo(s[0x1E..]);
        BitConverter.GetBytes((short)(s[0x08] + p.ClubEuropeGamesCarry)).CopyTo(s[0x20..]);
        var flags = 0;
        if (p.InjuredGames > 0)
        {
            flags |= 0x02;
            s[0x0D] = OriginalExport.Byte(p.InjuredGames);
        }
        // [ORIGINAL] Art der letzten Verletzung, auch nach der Heilung (0x7C12 lässt +0x17 stehen; Player.InjuryKind).
        if (p.InjuryKind >= 0)
            s[0x17] = OriginalExport.Byte(p.InjuryKind);
        if (p.UnsolicitedOffer is { } offer && club is not null)
        {
            flags |= 0x40;
            s[0x16] = (byte)slotOf[offer.Index];
        }
        else if (club is not null && p.OfferClubResidue is { } former)
            s[0x16] = (byte)slotOf[former.Index]; // [ORIGINAL] Verein eines erloschenen Angebots (SquadResidue.cs)
        s[0x09] = (byte)flags;
        s[0x0B] = OriginalExport.Byte(p.ContractYears);
        if (club is not null && p.OnLoan && p.Loan is { } loan)
            s[0x0C] = (byte)(0x80 | (slotOf[loan.Origin.Index] & 0x7F));
        s[0x0E] = OriginalExport.Byte(p.TrendScore);
        s[0x02] = OriginalExport.Byte(p.PlayedLine); // A093: eingespielte Reihe (Squad.SlotValues.cs)
        s[0x0F] = (byte)poolIndex;
        s[0x10] = OriginalExport.Byte(p.Condition);
        s[0x11] = OriginalExport.Byte(p.Technique);
        s[0x12] = OriginalExport.Byte(p.Form);
        s[0x13] = OriginalExport.Byte(p.Strain);
        s[0x14] = OriginalExport.Byte(p.TrendControl);
        s[0x18] = p.Notice switch
        {
            ContractNotice.Retiring => 0x80,
            ContractNotice.Offered => OriginalExport.Byte(100 + p.NoticeYears),
            _ => OriginalExport.Byte(p.NegotiationLock),
        };
        // [ORIGINAL] +0x1A Bit 7 „hat gespielt“ und +0x1B Energie vom letzten Spiel (Player.Slot.cs). [APPROX] Ohne festgehaltenes
        // Spiel nach dem ersten Tag 90, sonst 0.
        s[0x1A] = (byte)(p.PlayedLastMatch ? 0x80 : 0);
        s[0x1B] = (byte)(p.MatchEnergy ?? (CurrentDay > 0 || Season > FirstSeason ? 90 : 0));
        s[0x19] = (byte)((p.HiddenSkill1 & 0x0F) | ((p.HiddenSkill2 & 0x0F) << 4));
        BitConverter.GetBytes(p.MonthlySalaryThirds).CopyTo(s[0x28..]);
        var price = (uint)Math.Min(p.PurchasePrice * 3L, 0x7FFF_FFFF) | (p.InsuranceLocked ? 0x8000_0000u : 0);
        BitConverter.GetBytes(price).CopyTo(s[0x2C..]);
        BitConverter.GetBytes(p.InsurancePremiumThirds).CopyTo(s[0x30..]);
    }

    /// <summary>Modi 0xA6FB/0xA707/0xA701 + Satz, Werte 0xCAE9 + 0x30 · Satz, Minuten 0xCC43 + 8 · Satz, Umrechnung 0xCC73 + 8 · Satz (Umkehrung von <c>ApplyTacticValues</c>).</summary>
    private static void WriteTacticValues(OriginalSaveWriter w, Tactics tactics, int record)
    {
        w.Block("A6FB")[record] = (byte)tactics.EffortMode;
        w.Block("A707")[record] = (byte)tactics.AttackMode;
        w.Block("A701")[record] = (byte)tactics.LineChange;
        var values = w.Block("CAE9");
        for (var b = 0; b < Tactics.Blocks; b++)
            for (var i = 0; i < Tactics.Situations; i++)
            {
                values[0x30 * record + 6 * b + i] = OriginalExport.Byte(tactics.Effort(b, (ScoreSituation)i));
                values[0x30 * record + 0x18 + 6 * b + i] = OriginalExport.Byte(tactics.Attack(b, (ScoreSituation)i));
            }
        var minutes = w.Block("CC43");
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < Lineup.Blocks; line++)
                minutes[8 * record + 4 * part + line] = OriginalExport.Byte(tactics.Minutes(line, part == 1));
        // [ORIGINAL] Umrechnung, die 0x48E62 beim Verlassen des Taktikbildschirms gesichert hat (Squad.Tactics.MatchCarryOver.cs).
        var quota = w.Block("CC73");
        for (var i = 0; i < 2 * Tactics.Blocks; i++)
            quota[8 * record + i] = OriginalExport.Byte(tactics.SavedMinuteQuota(i));
    }
}
