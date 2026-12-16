namespace EishockeyManager.Core;

/// <summary>
/// Laufzeit +0x0B im Markt-Platz eines Poolangebots (Kaderplatz des Satzes 4).
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Listenwechsel legt den Platz mit +0x0B = 0 an (0x42CB1). Das Saisonende 0x26F20 zählt in der Schleife des ersten
/// Managers jeden Kaderplatz herunter, auch die Markt-Plätze (Datei 0x27500 <c>dec byte [es:bx+0xb]</c>, nicht im Modus „nur
/// Weltkugel“): ein Angebot über den Saisonwechsel steht danach auf 0xFF (FILE14, FILE23, FILE44A, FILE46 Platz 0–7). Einen
/// Vertrag hat der Spieler damit nicht; der Wert steht am Angebot (<see cref="TransferListing.SlotContract"/>).
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>[ORIGINAL] Saisonende: Laufzeit der Markt-Plätze der Poolangebote herunterzählen (Byte, 0 → 0xFF).</summary>
    internal void CountDownMarketContracts()
    {
        foreach (var listing in _listings.Where(l => l.FromPool))
            listing.SlotContract = (listing.SlotContract - 1) & 0xFF;
    }
}
