namespace EishockeyManager.Core;

/// <summary>
/// Verein des letzten unaufgeforderten Angebots im Kaderplatz +0x16, auch nachdem das Angebot erloschen ist.
/// </summary>
/// <remarks>
/// [ORIGINAL] Verfall (Datei 0x07626–0x07673), Anklicken (Datei 0x46E04–0x46ED2) und Saisonende (Datei 0x274EB) löschen nur
/// Bit 0x40 von +0x09 und die Meldung; der Verein in +0x16 bleibt stehen (FILE44A, FILE44B, FILE46 Satz 0 Platz 10: 0x1E bzw.
/// 0x14 ohne Angebot). Ein neuer Kaderplatz beginnt leer (memset Datei 0x42E3A, <see cref="ApplyNewSlot"/>).
/// </remarks>
public sealed partial class Player
{
    private Club? _unsolicitedOffer;

    /// <summary>Verein des zuletzt gesetzten Angebots (+0x16), null ohne Angebot seit dem Beginn des Kaderplatzes.</summary>
    public Club? OfferClubResidue { get; internal set; }
}
