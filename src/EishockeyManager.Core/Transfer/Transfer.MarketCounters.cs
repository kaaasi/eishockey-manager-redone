using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Zähler im Markt-Platz eines Poolangebots (Kaderplatz des Satzes 4, +0x03 Tore bzw. Gegentore, +0x06 Spiele).
/// </summary>
/// <remarks>
/// [ORIGINAL] Ein gelisteter Poolspieler hat zwei Wertesätze: Der Listenwechsel 0x494EF legt den Markt-Platz mit 0x42CB1 an, das die
/// Zähler aus dem Poolsatz kopiert (+0x1B → +0x03, +0x1C → +0x06, Datei 0x42E93–0x42EB5). Danach zählt nur der Poolsatz weiter
/// (Gutschrift nach dem Spieltag 0x5028/0x4DB6), auch über den Saisonwechsel hinaus steht der Markt-Platz auf dem Wert vom Listen.
/// Belege: Verlauf FILE52 TAG01–TAG08 Platz 1, 3, 6 (Markt 0, Pool 1 … 6 Spiele), FILE36 Platz 0 (Markt 12, Pool 14 Spiele), FILE44 →
/// FILE44A (Pool nach dem Saisonwechsel 0, Markt 111 Tore/41 Spiele). Der Spieler des Remakes trägt die Werte des Poolsatzes; die
/// Werte des Markt-Platzes stehen am Angebot (<see cref="TransferListing.SlotGoals"/>).
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>Pool +0x1B beim Anlegen des Markt-Platzes: Gegentore beim Torhüter, sonst Tore.</summary>
    internal static int MarketSlotGoals(Player p) =>
        OriginalExport.Byte(p.Role == PlayerRole.Goalkeeper ? p.GoalsAgainst : p.Goals);

    /// <summary>Pool +0x1C beim Anlegen des Markt-Platzes.</summary>
    internal static int MarketSlotGames(Player p) => OriginalExport.Byte(p.Games);
}
