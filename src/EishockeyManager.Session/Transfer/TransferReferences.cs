namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Verweise der Oberfläche (offenes Fenster der Transferliste, laufender Kauf, Spieler einer Aktion) im laufenden Spielstand
/// wiederfinden, für die Bildschirme und den Aktionskatalog (<see cref="GameActions"/>): Nach einem Rücksprung der
/// Session (<see cref="GameSession.Version"/>) ist der Spielstand ein neues Objekt mit denselben Werten, die gehaltenen Objekte
/// gehören zum alten. Spieler über die ID, Vereine über ihre Nummer, Manager über ihren Verein; null, wenn es das Gesuchte nicht
/// gibt. Das Original rechnet direkt im Speicher und kennt keinen Rückweg.
/// </summary>
public static class TransferReferences
{
    /// <summary>
    /// Ein Manager dieses Stands bleibt er selbst. Sonst der Manager desselben Vereins, der noch spielt: Ein ausgeschiedener behält seine
    /// Vereinsnummer, der Verein allein wäre dann nicht eindeutig.
    /// </summary>
    public static Manager? Find(this GameState game, Manager old) =>
        game.Managers.Contains(old) ? old : game.Managers.FirstOrDefault(m => !m.Dismissed && m.ClubIndex == old.ClubIndex);

    /// <summary>Der Spieler dieses Stands mit derselben ID; ohne Treffer der übergebene.</summary>
    public static Player Current(this GameState game, Player player) => game.Squads.FindPlayer(player.Id) ?? player;

    public static TransferListing? Find(this GameState game, TransferListing old) =>
        game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.Player.Id == old.Player.Id);

    public static TransferBid? Find(this GameState game, TransferBid old) =>
        game.Transfers.TransferMarket.Bids.FirstOrDefault(b => b.Listing.Player.Id == old.Listing.Player.Id && b.Buyer.Index == old.Buyer.Index);

    public static UnsolicitedOffer? Find(this GameState game, UnsolicitedOffer old) =>
        game.Find(old.Manager) is { } manager && game.Squads.FindPlayer(old.Player.Id) is { } player
            && game.Clubs.FirstOrDefault(c => c.Index == old.Buyer.Index) is { } buyer
            ? old with { Manager = manager, Player = player, Buyer = buyer }
            : null;

    public static SponsorSubsidyOffer? Find(this GameState game, SponsorSubsidyOffer old) =>
        game.Find(old.Manager) is { } manager ? old with { Manager = manager } : null;

    public static SellerQuestion? Find(this GameState game, SellerQuestion old) =>
        game.Find(old.Listing) is { } listing && game.Find(old.Buyer) is { } buyer && game.Find(old.Seller) is { } seller
            ? old with { Listing = listing, Buyer = buyer, Seller = seller }
            : null;

    public static TransferPurchase? Find(this GameState game, TransferPurchase old) =>
        game.Find(old.Listing) is { } listing && game.Find(old.Buyer) is { } buyer
            ? old with { Listing = listing, Buyer = buyer }
            : null;
}
