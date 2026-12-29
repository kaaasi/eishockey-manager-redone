using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class TransferModule
{
    /// <summary>
    /// Spielerpool far:8253, Kaderplätze 0x5DC3 der Managervereine (Satz 0–3) und der Transfermarkt (Satz 4); Nationalkader (Satz 5) in
    /// <see cref="NationalModule.WriteNational"/>. Umkehrung von <c>ApplySquad</c>, <c>ApplySlot</c> und <c>ApplyPoolAndMarket</c>.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Pool +0x00 Name, +0x12 Talent, +0x14 Alter, +0x15–0x17 Grundwerte, +0x18 Rollenwert, +0x1A Besitzer (0–3 Manager,
    ///   4 Markt, 6 frei), +0x1D Verein (Satzplatz, 0xFF keiner), +0x1F Vorlagen bzw. beim Torhüter Spielminuten.</item>
    /// <item>[ORIGINAL] Pool +0x13 Ausländerkennung und +0x19 Länderspiele aus dem Spieler, Umkehrung von <c>ApplyPoolIdentity</c>.</item>
    /// <item>[ORIGINAL] Kaderplatz: Felder wie <c>ApplySlot</c>; Platz = Kaderfolge (Nr. − 1), Angebote eines Managers stehen im Marktsatz
    ///   mit Pool-Besitzer = Manager (A380, FILE41).</item>
    /// <item>[ORIGINAL] Jeder Spieler eines Managerkaders steht auf seinem Poolplatz (<see cref="TransferMarket.SeatManagerSquads"/>);
    ///   die frühere Ersatzregel (freier Ligaplatz, dessen Poolspieler entfällt) gibt es nicht mehr. Die Bytes hinter dem Namen
    ///   trägt danach <see cref="SquadModule.WritePoolResidue"/> aus dem importierten Stand ein; +0x1E (offene Meldung)
    ///   <see cref="FinanceModule.WriteMessages"/>.</item>
    /// <item>[ORIGINAL] Pool +0x1B Tore bzw. Gegentore und +0x1C Spiele der Poolplätze
    ///   ohne Managerkader (frei, Markt, verloren) wie <c>ApplyPoolStatistics</c> (Schreiber 0x5028/0x4DB6, FILE84 Pool 12: 103/42);
    ///   im Managerkader aus dem Kaderplatz (<see cref="SquadModule.WriteManagerPoolStatistics"/>), der Import liest sie dort aus dem Kaderplatz.</item>
    /// </list>
    /// </summary>
    internal void WriteSquadsAndPool(OriginalSaveWriter w, int[] slotOf, byte[]? clubDatabase)
    {
        var names = clubDatabase is null ? [] : OriginalExport.DatabasePlayerNames(clubDatabase);
        void WritePoolEntry(byte[] pool, int index, Player p, byte owner, int clubSlot) =>
            SquadModule.WritePoolEntry(pool, index, p, owner, clubSlot, names);
        var pool = w.Block("far:8253");
        var squad = w.Block("5DC3");
        var indexOf = PoolIndices();
        // [ORIGINAL] Satz 0 ist leer bis auf Besitzer 6 (FILE01).
        pool[0x1A] = 6;
        foreach (var slot in TransferMarket.Pool)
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
                SquadModule.WritePoolStatistics(pool, slot.Index, slot.Player);
        }

        var marketTwins = TransferMarket.Pool
            .Where(s => s.Owner == PoolOwner.Market && indexOf.Any(e => e.Value == s.Index && !ReferenceEquals(e.Key, s.Player)))
            .Select(s => s.Index).ToHashSet();
        // Kader von Satz 0 auch im Modus „nur Weltkugel“ (Gegenstück zum Import, Rundreise FILE18–FILE20, FILE47–FILE49A).
        for (var m = 0; m < _game.Managers.Count; m++)
        {
            var club = _game.Clubs[_game.Managers[m].ClubIndex];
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
                _game.Squads.WriteSlot(squad.AsSpan(at, OriginalSaveGame.SquadSlotLength), p, index, slotOf, club);
                var s = squad.AsSpan(at, OriginalSaveGame.SquadSlotLength);
                s[0x0A] = (byte)(club.IsDressed(p) ? 1 : 0);
                s[0x15] = (byte)club.SlotLine(p); // 0 Reserve, sonst Teil (Bit 7) und Reihe + 1; Feldspieler im Tor 1 (A672)
                if (!marketTwins.Contains(index))
                    _game.Squads.WriteManagerPoolStatistics(pool, index, p, s);
            }
        }

        // Transfermarkt: Satz 4 in Listenfolge (+0x0F Poolindex, Werte, +0x1A Sperre, +0x2C Preis).
        var k = 0;
        foreach (var listing in TransferMarket.Listings)
        {
            if (k >= OriginalSaveGame.SquadSlotsPerManager)
                break;
            if (!indexOf.TryGetValue(listing.Player, out var index))
                continue;
            var marketSlot = squad.AsSpan(OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength,
                OriginalSaveGame.SquadSlotLength);
            WriteMarketSlot(marketSlot, listing, index, slotOf);
            if (listing.Seller is { } seller && _game.Managers.ToList().IndexOf(seller) is var m and >= 0)
            {
                pool[index * OriginalSaveGame.PoolRecordLength + 0x1A] = (byte)m;
                // [ORIGINAL] Angebot eines Managers: Der Platz kommt aus dem Kader (A380), der Poolsatz trägt die Zähler wie im Kader
                // (FILE26 Pool 99: 1 Tor, 3 Spiele wie Markt-Platz 7).
                _game.Squads.WriteManagerPoolStatistics(pool, index, listing.Player, marketSlot);
            }
            k++;
        }
        // [ORIGINAL] Hinter der Liste die Reste freigegebener Plätze bis Platz 10 (0x425B6, SquadResidue.cs).
        for (; k <= TransferMarket.LastMarketSlot; k++)
            TransferMarket.CopyMarketResidue(k, squad.AsSpan(OriginalImport.MarketRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength,
                OriginalSaveGame.SquadSlotLength));
    }

    /// <summary>Markt-Platz eines Angebots (Satz 4): Kaderplatz des Spielers, +0x1A Sperre, offenes Gebot, +0x2C Preis.</summary>
    private void WriteMarketSlot(Span<byte> s, TransferListing listing, int index, int[] slotOf)
    {
        _game.Squads.WriteSlot(s, listing.Player, index, slotOf, null);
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
        if (listing.Seller is not null && TransferMarket.Bids.FirstOrDefault(b => b.Listing == listing) is { } bid)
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
            WriteMarketSlot(s, listing, index, OriginalExport.Slots(_game));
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
        foreach (var slot in TransferMarket.Pool)
            if (slot.Index is >= 1 and < TransferPoolRules.Size)
                map.TryAdd(slot.Player, slot.Index);
        var managed = _game.Managers.Select(m => m.ClubIndex).ToHashSet();
        foreach (var club in managed.Select(i => _game.Clubs[i]))
            foreach (var p in club.Players.Where(p => !map.ContainsKey(p)))
            {
                var twin = TransferMarket.Pool.FirstOrDefault(s => s.Owner != PoolOwner.Taken && s.Player.Name == p.Name
                                                                   && s.Player.Role == p.Role && s.Index < TransferPoolRules.Size);
                if (twin is not null && !map.Any(e => e.Value == twin.Index && club.Players.Contains(e.Key)))
                    map[p] = twin.Index;
            }
        // A412: Kaderplätze des Satzes 5 verweisen auf den Poolplatz ihres Spielers (+0x0F).
        if (_game.National.NationalCoach is { } coach)
            foreach (var member in coach.Squad)
                if (map.TryGetValue(member.Source, out var index))
                    map.TryAdd(member.Player, index);
        return map;
    }

    /// <summary>
    /// Pool-Besitzer +0x1A eines Spielers im Kader von Manager <paramref name="holder"/>. [ORIGINAL] A629 (FILE76): ein an
    /// einen Mitmanager geliehener Spieler gehört weiter dem Verleiher (Pool 100: +0x1A = 0, +0x1D = Verein des Entleihers); die
    /// Rückkehr am Saisonende richtet sich nach diesem Besitzer (Datei 0x27547–0x27665). Bei einer Leihe vom Computermarkt bleibt der
    /// Besitzer 4 (Datei 0x479B9–0x479C5 überspringt das Schreiben; FILE44 VALLIERE, Pool 179).
    /// </summary>
    private int LoanPoolOwner(Player player, int holder)
    {
        if (player.Loan is not { } loan)
            return holder;
        if (loan.Owner is not { } origin)
            return OriginalImport.PoolOwnerMarket;
        for (var m = 0; m < _game.Managers.Count && m < OriginalImport.MarketRecord; m++)
            if (_game.Managers[m].ClubIndex == origin.Index)
                return m;
        return holder;
    }

    private int? ManagerOf(Player player)
    {
        for (var m = 0; m < _game.Managers.Count; m++)
            if (_game.Clubs[_game.Managers[m].ClubIndex].Players.Contains(player)
                || TransferMarket.Listings.Any(l => l.Player == player && l.Seller == _game.Managers[m]))
                return m;
        return null;
    }

    private Club? ClubOf(Player player) => _game.Clubs.FirstOrDefault(c => c.Players.Contains(player))
        ?? TransferMarket.Listings.FirstOrDefault(l => l.Player == player && l.Seller is not null)?.From;
}
