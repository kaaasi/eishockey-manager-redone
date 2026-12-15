namespace EishockeyManager.Core;

/// <summary>
/// Reste der Angebotstabelle DGROUP 0xC313 + 0x1F4 · Manager + 0x64 · Art + 10 · Partner auf Plätzen ohne Angebot.
/// </summary>
/// <remarks>
/// [ORIGINAL] Ein Angebot verschwindet, indem nur der Betrag (+0…+3) auf 0 geht: Ausfall beim Erneuern Datei 0x3FDB5–0x3FDBE,
/// Annahme im Werbebildschirm Datei 0x2BCC4–0x2BCCA. Banden +4, Laufzeit +5, Option +6, Logo +7 und Bewertung +8 (Wort) bleiben
/// stehen; bei Bewertung 0 schreibt 0x3FB47 sie mit Betrag 0 neu (Datei 0x3FC73). Belege: TAG01 → TAG02 Eis Partner 1 (Angebot
/// 97291 verschwindet, 01 0C 00 01 42 00 bleibt), TAG07 Fernsehen Partner 0–2 (Betrag 0, Bytes der Angebote von Tag 2).
/// [ORIGINAL] 0x3FB47 bedient je Art zehn Plätze, auch Fernsehen 5–9 (nur fünf Sender): ohne Würfel (Spielstart, Saisonwechsel)
/// mit Angebot, mit Würfeln nach random(0, 2p/3) = 0 gelöscht (Datei 0x3FBDA → 0x3FDB5). Diese Angebote zeigt und übernimmt das
/// Remake nicht (FILE09, FILE29–FILE31). [APPROX] Das Remake bedient Fernsehen 5–9 nicht; der Import behält ihre Bytes samt Betrag
/// als Rest.
/// </remarks>
public sealed partial class Sponsoring
{
    /// <summary>Plätze je Art (Partner 0–9, 10 Byte) in der Angebotstabelle.</summary>
    internal const int OfferSlots = 10;

    internal const int OfferLength = 10;

    /// <summary>Bytes je Art (0 Bande, 1 Trikot, 2 Fernsehen, 3/4 Eis) und Platz; gültig nur auf Plätzen ohne Angebot.</summary>
    private readonly byte[,] _offerResidue = new byte[5, OfferSlots * OfferLength];

    /// <summary>Art der Angebotstabelle (Umkehrung von <see cref="OriginalImport.OfferKind"/>).</summary>
    internal static int OfferTableKind(AdSlotKind kind) => kind switch
    {
        AdSlotKind.Bande => 0,
        AdSlotKind.Trikot => 1,
        AdSlotKind.Fernsehen => 2,
        AdSlotKind.Eisflaeche => 3,
        _ => 4,
    };

    /// <summary>Angebot vom Platz nehmen wie das Original: der Betrag geht auf 0, die übrigen Bytes bleiben als Rest.</summary>
    internal void RetireOffer(Dictionary<int, SponsorOffer> offers, int partner)
    {
        if (offers.Remove(partner, out var offer))
            KeepOfferBytes(offer);
    }

    /// <summary>[ORIGINAL] 0x3FB47 bei Betrag 0: Banden, Laufzeit, Option und Bewertung stehen ohne Angebot auf dem Platz.</summary>
    internal void KeepOfferBytes(SponsorOffer offer)
    {
        if (offer.Sponsor is < 0 or >= OfferSlots)
            return;
        Span<byte> bytes = stackalloc byte[OfferLength];
        bytes[4] = OriginalExport.Byte(offer.Boards);
        bytes[5] = OriginalExport.Byte(offer.Months);
        bytes[6] = OriginalExport.Byte(offer.OptionMonths);
        bytes[7] = (byte)offer.Sponsor;
        bytes[8] = (byte)offer.Rating;
        bytes[9] = (byte)(offer.Rating >> 8);
        SetOfferResidue(OfferTableKind(offer.Kind), offer.Sponsor, bytes);
    }

    /// <summary>Import: Bytes eines Platzes ohne übernommenes Angebot.</summary>
    internal void SetOfferResidue(int kind, int partner, ReadOnlySpan<byte> bytes)
    {
        for (var b = 0; b < OfferLength; b++)
            _offerResidue[kind, partner * OfferLength + b] = bytes[b];
    }

    /// <summary>Export: Rest auf einem Platz ohne Angebot.</summary>
    internal void CopyOfferResidue(int kind, int partner, Span<byte> target)
    {
        for (var b = 0; b < OfferLength; b++)
            target[b] = _offerResidue[kind, partner * OfferLength + b];
    }
}
