using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Import eines Original-Spielstands: Spielerpool far:8253 und Transferliste
/// (Kaderplätze DGROUP 0x5DC3, Satz 4). Fundstellen je Feld in der Feldkarte (<c>docs/formate/spielstand-original.md</c>,
/// Abschnitt „Pool, Markt, Nationalkader, Nachrichten “).
/// </summary>
public static partial class OriginalImport
{
    /// <summary>Kaderplatz-Satz des Transfermarkts im Block 0x5DC3 (0–3 Manager, 4 Markt, 5 Bundestrainer).</summary>
    public const int MarketRecord = 4;

    /// <summary>Kaderplatz-Satz des Bundestrainers (Nationalkader).</summary>
    public const int NationalRecord = 5;

    /// <summary>[ORIGINAL] Pool +0x1A: 0–3 Manager, 4 Transfermarkt, 6 frei (FILE01–FILE49A; transfer.md).</summary>
    public const byte PoolOwnerMarket = 4;

    /// <summary>Kaderplatz <paramref name="i"/> des Satzes <paramref name="record"/> im Block 0x5DC3.</summary>
    public static ReadOnlySpan<byte> SquadSlot(OriginalSaveGame save, int record, int i) =>
        save.Block("5DC3").AsSpan(record * 0x618 + i * OriginalSaveGame.SquadSlotLength, OriginalSaveGame.SquadSlotLength);

    /// <summary>Poolsatz <paramref name="index"/> (0–199) im Block far:8253.</summary>
    public static ReadOnlySpan<byte> PoolEntry(OriginalSaveGame save, int index) =>
        save.Block("far:8253").AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);

    /// <summary>Art aus dem Rollenwert +0x18 (0 Torhüter, unter 50 Abwehr, sonst Sturm; Feldkarte „Player.Role“).</summary>
    public static PlayerRole RoleOf(byte roleValue) =>
        roleValue == 0 ? PlayerRole.Goalkeeper : roleValue < 50 ? PlayerRole.Defender : PlayerRole.Forward;
}

public sealed partial class TransferMarket
{
    /// <summary>
    /// Übernahme aus dem Import: Pool, Liste und offene Gebote ersetzen die des Nachspielens. Vertragslose verwirft der Import (im
    /// HOK nicht belegt, Feldkarte U); der Stand gilt als am Tag <paramref name="playedMatchDays"/> fortgeschrieben.
    /// </summary>
    internal void ImportOriginal(IEnumerable<PoolSlot> pool, IEnumerable<TransferListing> listings, IEnumerable<TransferBid> bids,
        int playedMatchDays)
    {
        _pool.Clear();
        _pool.AddRange(pool);
        _listings.Clear();
        _listings.AddRange(listings);
        _bids.Clear();
        _bids.AddRange(bids);
        _freeAgents.Clear();
        // [ORIGINAL] Die Zähler DGROUP 0x48FB–0x48FD stehen in keinem Block des Spielstands: nach Programmstart und Laden 0, nicht der
        // Stand nach dem Hilfsaufbau des Imports (TAG06 → TAG07: 55 Plätze ab Zählerstand 0 verteilt).
        for (var league = 0; league < 3; league++)
            SetPoolTurn(league, 0);
        UpdatedDay = playedMatchDays;
    }
}

public sealed partial class TransferModule
{
    /// <summary>
    /// Pool und Transferliste. [ORIGINAL] Poolsatz far:8253 + 33 · i (i = 1–199): +0x00 Name, +0x12 Talent, +0x14 Alter,
    /// +0x15–0x17 Grundwerte, +0x18 Rollenwert, +0x1A Besitzer, +0x1D Verein (Regel 1); Markt = Satz 4 der Kaderplätze in
    /// Platzfolge, +0x0F Poolindex, +0x10–0x14 Werte, +0x19 verdeckte Werte, +0x1A Sperre, +0x2C Preis (Drittel-DM).
    /// <list type="bullet">
    /// <item>Besitzer 0–3 mit Platz in einem übernommenen Managerkader: derselbe Spieler, vergeben. [APPROX] Ohne übernommenen
    ///   Kader („nur Weltkugel“) der gleichnamige Spieler des Managervereins, sonst frei. Besitzer 0–3 ohne Kaderplatz (mit
    ///   übernommenem Kader): nach Vertragsende verlorener Spieler, Platz bleibt vergeben (FILE46 KJELLBERG) und
    /// merkt sich den Manager (<see cref="PoolSlot.Manager"/>).</item>
    /// <item>Marktplatz mit Besitzer 4: Angebot aus dem Pool (<see cref="TransferListing.FromPool"/>); mit Besitzer 0–3: Angebot
    ///   dieses Managers, der Spieler steht nur auf dem Markt-Platz, nicht im Kader (Feldbelege L7; A380 wie
    /// <see cref="TransferMarket.Offer"/>). [ORIGINAL] Ein Platz mit Poolindex 0 ist der Rest des
    ///   aufgerückten Satzes (FILE41 Platz 11) und kein Eintrag; seine Bytes bleiben stehen (SquadResidue.cs); Vertragslose (Preis 0) sind an keinem Stand belegt und gelten
    ///   wie Poolangebote.</item>
    /// <item>[APPROX] Gleichnamige Spieler gleicher Art aus dem Pool des Nachspielens behalten Objekt und ID. Jeder Name nur
    /// einmal im Spiel: ein Poolname im Kader eines Computervereins weicht dort einem nicht
    ///   mehr gebrauchten Poolspieler des Nachspielens gleicher Art (wie der Tausch beim Umbenennen), sonst einem neuen Spieler mit
    ///   seinen Werten und einem freien Datenbanknamen; die Kader behalten ihre Größe.</item>
    /// <item>[ORIGINAL] A607: Gehalt +0x28 (Drittel-DM) des Marktplatzes übernimmt der Import wie
    ///   jeden Kaderplatz (<c>ApplySlot</c>): Der Listenwechsel schreibt +0x28 = Wert(Gehalt) des neuen Platzes (Datei 0x497A1 in
    ///   0x494EF, <c>docs/transfer.md</c>); an allen Ständen FILE01–FILE49A ist +0x28 jedes Poolangebots ≠ 0. Der Vertrag bleibt 0:
    ///   Der neue Platz hat +0x0B = 0 (0x42CB1), 0xFF steht nur nach dem Herunterzählen aller Plätze am Saisonende (Datei 0x27500;
    ///   FILE14, FILE23, FILE44A, FILE46), ein Vertrag ist das nicht. Preis +0x2C steht im Angebot
    ///   (<see cref="TransferListing.Price"/>), nicht im Spieler.</item>
    /// <item>[ORIGINAL] Offenes Gebot für einen eigenen Spieler auf dem Markt: Marktplatz mit Pool +0x1A = Manager, +0x09 Bit 0x80
    ///   und Verein in +0x16 (Tageswurf Datei 0x07355–0x0736E, Bieter 0x238:0x1838; Satznummer wie +0x16 im Kader, Regel 1). Die Höhe
    ///   würfelt erst das Anklicken (Datei 0x47347, <see cref="TransferMarket.RollBid"/>), das HOK führt sie nicht. A706: BURKHARD,
    ///   Marktplatz 0, +0x09 = 0x80, +0x16 = 40 (TEV MIESBACH), Meldung im Nachrichtenspeicher (Pool +0x1E).</item>
    /// <item>[ORIGINAL] Pool +0x1D eines Nominierten zeigt das Land; sein Verein steht im Satz 5 (<see cref="NationalSquadMember.Club"/>)
    ///   und kommt erst mit dem Herausnehmen oder am Saisonende zurück (<see cref="NationalModule.ReturnNominatedClubs"/>).</item>
    /// <item>[APPROX] Verein +0x1D außerhalb der 150 Sätze → Verein 0 (an keinem Stand beobachtet).</item>
    /// </list>
    /// </summary>
    /// <returns>Spieler je Poolindex 1–199.</returns>
    internal Dictionary<int, Player> ApplyPoolAndMarket(OriginalSaveGame save, int[] clubOf, Dictionary<int, Player> squadPlayers)
    {
        var market = TransferMarket;
        var spare = market.Pool.Where(s => s.Owner != PoolOwner.Taken).Select(s => s.Player).ToList();
        var byName = spare.GroupBy(p => (p.Name, p.Role)).ToDictionary(g => g.Key, g => g.First());
        var slots = new List<PoolSlot>();
        var players = new Dictionary<int, Player>();
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            var e = OriginalImport.PoolEntry(save, i);
            var name = GameState.CName(e[..0x12]);
            var role = OriginalImport.RoleOf(e[0x18]);
            var owner = e[0x1A];
            var club = e[0x1D] < clubOf.Length ? clubOf[e[0x1D]] : 0;
            Player? player = null;
            var taken = false;
            if (owner < _game.Managers.Count)
            {
                player = squadPlayers.GetValueOrDefault(i)
                         ?? _game.Clubs[_game.Managers[owner].ClubIndex].Players.FirstOrDefault(p => p.Name == name && p.Role == role);
                // [ORIGINAL] Besitzer 0–3 ohne Kader- und Marktplatz ist ein nach Vertragsende verlorener Spieler
                // (Datei 0x27DE3–0x27E9D schreibt +0x1A nicht zurück); der Platz bleibt vergeben, 0x494EF zieht nur Besitzer 6
                // (FILE46 Pool 196 KJELLBERG). Das gilt auch im Modus „nur Weltkugel“ (Kader von Satz 0 übernommen, ApplySquad).
                taken = true;
            }
            if (player is null)
            {
                byName.Remove((name, role), out player);
                player = _game.Squads.ApplyPoolPlayer(player, name, role, e);
            }
            SquadModule.ApplyPoolPlace(player, e);
            players[i] = player;
            slots.Add(new PoolSlot
            {
                Index = i,
                Player = player,
                Club = club,
                Owner = taken ? PoolOwner.Taken : owner == OriginalImport.PoolOwnerMarket ? PoolOwner.Market : PoolOwner.Free,
                Manager = taken ? owner : -1, // Besitzer +0x1A (bestimmend nur ohne Spieler im Managerkader)
            });
        }

        var listings = new List<TransferListing>();
        var bids = new List<TransferBid>();
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var s = OriginalImport.SquadSlot(save, OriginalImport.MarketRecord, k);
            int index = s[0x0F];
            if (index == 0 && k <= TransferMarket.LastMarketSlot)
                market.SetMarketResidue(k, s); // Rest eines freigegebenen Platzes (0x425B6, SquadResidue.cs)
            if (index == 0 || index >= TransferPoolRules.Size)
                continue;
            var e = OriginalImport.PoolEntry(save, index);
            var slot = slots[index - 1];
            var price = (BinaryPrimitives.ReadUInt32LittleEndian(s[0x2C..]) & 0x7FFF_FFFF) / 3;
            if (slot.Owner == PoolOwner.Market)
            {
                var p = slot.Player;
                _game.Squads.ApplyMarketSlot(p, s, e, clubOf);
                listings.Add(new TransferListing
                {
                    Player = p, From = _game.Clubs[slot.Club], Price = price, ListedDay = _game.Cups.PlayedMatchDays, FromPool = true, RejectedBy = s[0x1A],
                    SlotGoals = s[0x03], SlotGames = s[0x06], // Zähler vom Listen (Transfer.MarketSlot.cs)
                    SlotContract = s[0x0B], // Laufzeit des Markt-Platzes (Transfer.MarketSlot.cs)
                });
            }
            else if (slot.Owner == PoolOwner.Taken && e[0x1A] < _game.Managers.Count
                     && _game.Clubs[_game.Managers[e[0x1A]].ClubIndex] is var own
                     && (squadPlayers.GetValueOrDefault(index) == slot.Player || own.Players.Contains(slot.Player)))
            {
                var listing = new TransferListing
                {
                    Player = slot.Player, From = own, Price = price, Seller = _game.Managers[e[0x1A]], ListedDay = _game.Cups.PlayedMatchDays,
                    RejectedBy = s[0x1A],
                };
                listings.Add(listing);
                if ((s[0x09] & 0x80) != 0 && s[0x16] < clubOf.Length && _game.Clubs[clubOf[s[0x16]]] is var buyer && buyer != own)
                    bids.Add(new TransferBid(listing, buyer));
            }
        }

        _game.Squads.ReplacePoolNamesInSquads(slots, players, spare);
        market.ImportOriginal(slots, listings, bids, _game.Cups.PlayedMatchDays);
        return players;
    }
}
