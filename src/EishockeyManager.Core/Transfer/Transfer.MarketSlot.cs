using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Einsortieren eines neuen Markt-Platzes (Satz 4) nach Spielerart.
/// </summary>
/// <remarks>
/// [ORIGINAL] „Kaderplatz anlegen“ 0x42CB1 behandelt den Markt wie einen Managerkader (<see cref="PlayerFactory.InsertSlot"/>): Es sucht
/// ab Platz 0 den ersten leeren Platz oder den ersten mit größerer Spielerart (0x04180: Torhüter, Verteidiger, Stürmer; Datei
/// 0x42D55–0x42DA1). Ist der Platz belegt, rücken die Plätze bis einschließlich des letzten (Argument 10) samt den Resten hinter der
/// Liste um einen nach hinten (memmove, Datei 0x42DCD–0x42E22). Aufrufer für Satz 4 sind der Listenwechsel (Datei 0x4970A) und das
/// Angebot eines Managers (Datei 0x47066). Belege: Verlauf FILE84 TAG05 (Pool 33, 63, 184, 117, 157, 136, 151 = drei Verteidiger, vier
/// Stürmer); in allen Original-Ständen ist die Liste nach Spielerart geordnet.
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>Legt <paramref name="listing"/> als neuen Markt-Platz an (0x42CB1 mit Satz 4).</summary>
    private void InsertListing(TransferListing listing)
    {
        var at = _listings.FindIndex(l => l.Player.Role > listing.Player.Role);
        if (at < 0)
        {
            _listings.Add(listing);
            return;
        }
        for (var k = LastMarketSlot; k > _listings.Count; k--)
            for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
                _marketResidue[k, i] = _marketResidue[k - 1, i];
        _listings.Insert(at, listing);
    }

    // Zähler im Markt-Platz eines Poolangebots (Kaderplatz des Satzes 4, +0x03 Tore bzw. Gegentore, +0x06 Spiele).
    // [ORIGINAL] Ein gelisteter Poolspieler hat zwei Wertesätze: Der Listenwechsel 0x494EF legt den Markt-Platz mit 0x42CB1 an, das die
    // Zähler aus dem Poolsatz kopiert (+0x1B → +0x03, +0x1C → +0x06, Datei 0x42E93–0x42EB5). Danach zählt nur der Poolsatz weiter
    // (Gutschrift nach dem Spieltag 0x5028/0x4DB6), auch über den Saisonwechsel hinaus steht der Markt-Platz auf dem Wert vom Listen.
    // Belege: Verlauf FILE52 TAG01–TAG08 Platz 1, 3, 6 (Markt 0, Pool 1 … 6 Spiele), FILE36 Platz 0 (Markt 12, Pool 14 Spiele), FILE44 →
    // FILE44A (Pool nach dem Saisonwechsel 0, Markt 111 Tore/41 Spiele). Der Spieler des Remakes trägt die Werte des Poolsatzes; die
    // Werte des Markt-Platzes stehen am Angebot (TransferListing.SlotGoals).

    /// <summary>Pool +0x1B beim Anlegen des Markt-Platzes: Gegentore beim Torhüter, sonst Tore.</summary>
    internal static int MarketSlotGoals(Player p) =>
        OriginalExport.Byte(p.Role == PlayerRole.Goalkeeper ? p.GoalsAgainst : p.Goals);

    /// <summary>Pool +0x1C beim Anlegen des Markt-Platzes.</summary>
    internal static int MarketSlotGames(Player p) => OriginalExport.Byte(p.Games);

    // Laufzeit +0x0B im Markt-Platz eines Poolangebots (Kaderplatz des Satzes 4).
    // [ORIGINAL] Der Listenwechsel legt den Platz mit +0x0B = 0 an (0x42CB1). Das Saisonende 0x26F20 zählt in der Schleife des ersten
    // Managers jeden Kaderplatz herunter, auch die Markt-Plätze (Datei 0x27500 dec byte [es:bx+0xb], nicht im Modus „nur
    // Weltkugel“): ein Angebot über den Saisonwechsel steht danach auf 0xFF (FILE14, FILE23, FILE44A, FILE46 Platz 0–7). Einen
    // Vertrag hat der Spieler damit nicht; der Wert steht am Angebot (TransferListing.SlotContract).

    /// <summary>[ORIGINAL] Saisonende: Laufzeit der Markt-Plätze der Poolangebote herunterzählen (Byte, 0 → 0xFF).</summary>
    internal void CountDownMarketContracts()
    {
        foreach (var listing in _listings.Where(l => l.FromPool))
            listing.SlotContract = (listing.SlotContract - 1) & 0xFF;
    }
}
