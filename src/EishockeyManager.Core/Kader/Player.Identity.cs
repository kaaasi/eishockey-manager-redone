namespace EishockeyManager.Core;

/// <summary>Spieler – dauerhafte Kennung und Ausländerkennung.</summary>
public sealed partial class Player
{
    /// <summary>
    /// Dauerhafte Spieler-ID (ab 1; 0 = noch nicht im Spiel). Wird beim Spielstart und für jedes Talent genau einmal
    /// vergeben und nie wiederverwendet – auch nicht nach dem Laufbahnende. Spielstände sichern Verweise auf Spieler
    /// (Kader, Aufstellung, Markt, Pool, Leihe, Nationalkader, Laufbahnende) über diese ID.
    /// [REMAKE] Das Original kennt keine IDs; sie gehören nur zum eigenen Spielstandformat.
    /// </summary>
    public int Id { get; private set; }

    internal void SetId(int value) => Id = value;

    /// <summary>
    /// Ausländer: in „Spieler in WM-Kader“ in Farbe 3 und nicht aufnehmbar. [ORIGINAL] Pool +0x13 (Leser Datei 0x3C603, 0x3C952,
    /// 0x3CC81). Der Import liest das Byte, nicht den Namen: Bis zum ersten Saisonwechsel steht ein freier Poolspieler mit dem Namen
    /// eines Ausländers auf 0 und darf in den WM-Kader (FILE80 Pool 110 PURVES). Spielstart und Saisonwechsel: <c>CupsNational.GameState.cs</c>.
    /// </summary>
    public bool IsForeigner { get; private set; }

    internal void SetIsForeigner(bool value) => IsForeigner = value;

    /// <summary>Neuer Spieler ohne Werte und ohne ID.</summary>
    internal static Player Create(string name, Formats.PlayerRole role, bool isForeigner) =>
        new() { Name = name, Role = role, IsForeigner = isForeigner };
}

/// <summary>Spielstand – Vergabe und Prüfung der Spieler-IDs.</summary>
public sealed partial class SquadModule
{
    /// <summary>Nächste freie Spieler-ID. Steigt nur; alle vergebenen IDs sind kleiner.</summary>
    public int NextPlayerId { get; private set; } = 1;

    /// <summary>Vergibt die nächste ID an einen neuen Spieler. Ein Spieler mit ID ist ein Programmfehler.</summary>
    internal void AssignPlayerId(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (player.Id != 0)
            throw new InvalidOperationException($"{player.Name} hat schon die ID {player.Id}.");
        player.SetId(NextPlayerId++);
    }

    /// <summary>Spielstart: alle Kaderspieler in Vereins- und Kaderreihenfolge (verbraucht keinen Zufall).</summary>
    internal void AssignStartPlayerIds()
    {
        foreach (var club in _game.Clubs)
            foreach (var player in club.Players)
                AssignPlayerId(player);
        foreach (var slot in _game.Transfers.TransferMarket.Pool.Where(s => s.Player.Id == 0)) // Spielerpool; ohne Managerkader
            AssignPlayerId(slot.Player);
    }

    /// <summary>
    /// Alle Spieler des Spielstands: Kader, Vertragslose, Laufbahnende, freie bzw. angebotene Poolspieler und eigene Spieler
    /// auf der Transferliste außerhalb des Kaders (A380).
    /// </summary>
    public IEnumerable<Player> AllPlayers
    {
        get
        {
            var transfers = _game.Transfers;
            var market = transfers.TransferMarket;
            return _game.Clubs.SelectMany(c => c.Players).Concat(market.FreeAgents).Concat(transfers.RetiredPlayers)
                .Concat(market.PoolPlayers).Concat(market.ListedOutsideSquads(_game));
        }
    }

    /// <summary>Spieler zur ID oder null.</summary>
    public Player? FindPlayer(int id) => id <= 0 ? null : AllPlayers.FirstOrDefault(p => p.Id == id);

    /// <summary>
    /// Prüft IDs und Spielerverweise (leere Liste = in Ordnung): jeder Spieler genau einmal mit eindeutiger ID
    /// unter <see cref="NextPlayerId"/>; Aufstellung, Transfermarkt, Gebote, Leihen und Nationalkader zeigen nur auf
    /// vorhandene Spieler bzw. Vereine.
    /// </summary>
    public IReadOnlyList<string> ValidatePlayerIdentity()
    {
        var problems = new List<string>();
        var all = AllPlayers.ToList();
        var known = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        var ids = new Dictionary<int, Player>();
        foreach (var p in all)
        {
            if (!known.Add(p))
                problems.Add($"{p.Name} (ID {p.Id}) steht mehrfach im Spielstand.");
            if (p.Id <= 0 || p.Id >= NextPlayerId)
                problems.Add($"{p.Name} hat die ungültige ID {p.Id} (nächste freie {NextPlayerId}).");
            else if (ids.TryGetValue(p.Id, out var other) && !ReferenceEquals(other, p))
                problems.Add($"ID {p.Id} doppelt: {other.Name} und {p.Name}.");
            else
                ids[p.Id] = p;
        }

        var clubs = new HashSet<Club>(_game.Clubs, ReferenceEqualityComparer.Instance);
        foreach (var club in clubs)
        {
            foreach (var p in club.Lineup.Players.Where(p => !club.Players.Contains(p)))
                problems.Add($"Aufstellung von {club.Name}: {p.Name} (ID {p.Id}) gehört nicht zum Kader.");
            foreach (var p in club.Players.Where(p => p.Loan is not null))
            {
                if (!clubs.Contains(p.Loan!.Origin))
                    problems.Add($"Leihe {p.Name} (ID {p.Id}): Stammverein fehlt.");
                else if (!p.Loan.IsValidIn(club))
                    problems.Add($"Leihe {p.Name} (ID {p.Id}): an den eigenen Stammverein.");
            }
        }

        var market = _game.Transfers.TransferMarket;
        foreach (var listing in market.Listings.Where(l => !known.Contains(l.Player)))
            problems.Add($"Transfermarkt: {listing.Player.Name} (ID {listing.Player.Id}) fehlt im Spielstand.");
        foreach (var bid in market.Bids.Where(b => !market.Listings.Contains(b.Listing)))
            problems.Add($"Gebot auf {bid.Listing.Player.Name} (ID {bid.Listing.Player.Id}) ohne Angebot.");
        if (_game.National.NationalCoach is { } coach)
        {
            // A412: Der Kaderplatz des Satzes 5 ist ein eigener Spieler mit eigener ID, sein Spieler im
            // Verein/Pool muss im Spielstand stehen. Ein vergebener Poolplatz ohne Kader (Vertragsende im Managerkader, Verkauf an einen
            // Computerverein: PoolOwner.Taken, Transfer.KeepLostSlot) bleibt Kandidat, wie im Original (Pool 1 … 0xB3, A020).
            var pooled = new HashSet<Player>(market.Pool.Select(slot => slot.Player), ReferenceEqualityComparer.Instance);
            var squad = coach.Squad;
            foreach (var member in squad.Where(m => !known.Contains(m.Source) && !pooled.Contains(m.Source)))
                problems.Add($"Nationalkader: {member.Source.Name} (ID {member.Source.Id}) fehlt im Spielstand.");
            foreach (var member in squad.Where(m => m.Player != m.Source))
                if (member.Player.Id <= 0 || member.Player.Id >= NextPlayerId || ids.ContainsKey(member.Player.Id))
                    problems.Add($"Nationalkader: Kaderplatz {member.Player.Name} hat die ungültige ID {member.Player.Id}.");
        }
        return problems;
    }
}
