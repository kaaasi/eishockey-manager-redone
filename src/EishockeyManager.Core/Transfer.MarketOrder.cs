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
}
