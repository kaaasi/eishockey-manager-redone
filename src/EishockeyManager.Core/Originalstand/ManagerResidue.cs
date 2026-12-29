using EishockeyManager.Formats;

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
/// Remake nicht (FILE09, FILE29–FILE31). Der Import behält ihre Bytes samt Betrag als Rest,
/// der Wurf löscht den Betrag (<see cref="ClearOfferAmount"/>; Verlauf FILE73 TAG11: Fernsehen 5 und 9).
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

    /// <summary>[ORIGINAL] Datei 0x3FDB5–0x3FDBE auf einem Platz ohne Angebot des Remakes (Fernsehen 5–9): Betrag +0…+3 = 0.</summary>
    internal void ClearOfferAmount(AdSlotKind kind, int partner)
    {
        for (var b = 0; b < 4; b++)
            _offerResidue[OfferTableKind(kind), partner * OfferLength + b] = 0;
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

/// <summary>Gespeicherter Managerwert im Managersatz (DGROUP 0x974B + 0x1AF · m, Managersatz +0xF0).</summary>
/// <remarks>
/// [ORIGINAL] Nur 0x952C mit Schalter ≠ 0 schreibt das Byte (Datei 0x09672–0x096E2): 100 bei weniger als neun aufgestellten und
/// eingesetzten Spielern, sonst clamp(d / 5 + 20, 0, 40) (<see cref="MatchEngine.ManagedTeamValues"/>). Schalter 1 haben nur die
/// Aufrufe im Tageslauf nach den Managerzügen (Datei 0x54FBF, Schleife m &lt; [0x386]) und die Ligapaarungen im Spielablauf (Datei
/// 0x4F1D5); alle übrigen Aufrufe (Spielstart 0x2A073, Tag mit Ereignis 0x54DAA, Verlassen der Aufstellung 0x4151A, Laden 0x55317 …)
/// rufen mit 0 und lassen das Byte stehen. Spielstart: 0 (FILE01, FILE02). Werte: FILE03 17, FILE14 100 (zu wenige Spieler),
/// FILE38 13, FILE44 10. Gelesen wird es von den Verletzungen im Spiel 0x38B8F und den Strafen 0x35890; das Remake rechnet den Wert
/// dort aus demselben Stand (<c>MatchEngine.Live.cs</c>), hier steht nur, was der Spielstand trägt.
/// [APPROX] Den Aufruf aus den Ligapaarungen im Spielablauf (Datei 0x4F1C1–0x4F1E4, nach dem Fenster der Seite 7) bildet das
/// Remake nicht nach: ein Bildschirm ändert keinen Spielstand (AGENTS.md §4), und zwischen Tageslauf und Spiel ändert sich die
/// Aufstellung nur durch Verletzungen im Spiel.
/// </remarks>
public sealed partial class Manager
{
    /// <summary>Versatz im Managersatz 965B (DGROUP 0x974B − 0x965B).</summary>
    internal const int StoredManagerValueField = 0xF0;

    private int _storedManagerValue;

    /// <summary>Managerwert, den der letzte Tageslauf nach den Zügen gespeichert hat (0 vor dem ersten).</summary>
    internal int StoredManagerValue => _storedManagerValue;

    internal void SetStoredManagerValue(int value) => _storedManagerValue = value & 0xFF;
}

/// <summary>
/// Leerer Saisonverlauf eines im laufenden Spiel hinzugekommenen Managers (Managersatz 965B +0x18, 50 Einträge zu 4 Byte).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Spielvorbereitung richtet einen über „Neuer“ hinzugekommenen Manager ein und setzt dabei das Ligabyte aller 50
/// Einträge seines Saisonverlaufs auf 0xFF (Datei 0x29913–0x29938, Manager DGROUP 0xA70E); die Manager des Spielstarts behalten 0
/// (FILE01, FILE64). Die Anzeige überspringt solche Einträge (<see cref="OriginalImport.HistoryEmpty"/>). Belege FILE65, FILE84B
/// (Satz 1: 50 × 0xFF), FILE85/F85TAG (49 × 0xFF nach dem ersten Saisonwechsel).
/// </remarks>
public sealed partial class StatisticsModule
{
    /// <summary>Manager (Index in <see cref="GameState.Managers"/>), deren freie Verlaufseinträge das Ligabyte 0xFF tragen.</summary>
    private readonly HashSet<int> _historyEmptyManagers = [];

    /// <summary>Hinzugekommener Manager: freie Einträge seines Saisonverlaufs als leer kennzeichnen.</summary>
    internal void MarkHistoryEmpty(int manager) => _historyEmptyManagers.Add(manager);

    /// <summary>Import: Manager, in deren Verlauf hinter den abgelaufenen Saisons ein leerer Eintrag steht.</summary>
    private void KeepHistoryEmpty(OriginalSaveGame save)
    {
        _historyEmptyManagers.Clear();
        var records = save.Block("965B");
        for (var m = 0; m < _game.Managers.Count; m++)
            if (records[m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * (OriginalImport.HistoryEntries - 1)]
                == OriginalImport.HistoryEmpty)
                _historyEmptyManagers.Add(m);
    }

    /// <summary>Export: Ligabyte aller Einträge auf 0xFF; die Einträge abgelaufener Saisons schreibt der Export danach darüber.</summary>
    private void WriteHistoryEmpty(Span<byte> records)
    {
        foreach (var m in _historyEmptyManagers.Where(m => m < _game.Managers.Count))
            for (var i = 0; i < OriginalImport.HistoryEntries; i++)
                records[m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i] = OriginalImport.HistoryEmpty;
    }
}
