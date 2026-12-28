using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class FinanceModule
{
    /// <summary>Kursverlauf 0xD0F4 + 0x48 · Aktie (36 Wörter, Drittel-DM), Basiswert 0x1FD, Restdauer 0xA891, Tendenz 0xA895.</summary>
    internal void WriteStocks(OriginalSaveWriter w)
    {
        var history = w.Block("D0F4");
        for (var i = 0; i < Math.Min(Stocks.Stocks.Count, 4); i++)
        {
            var stock = Stocks.Stocks[i];
            var values = stock.History.TakeLast(Stock.HistoryLength).ToList();
            if (values.Count == 0)
                values.Add(stock.Price);
            // Vorn mit dem ältesten Wert auffüllen; das letzte Wort ist der Kurs.
            while (values.Count < Stock.HistoryLength)
                values.Insert(0, values[0]);
            values[^1] = stock.Price;
            for (var k = 0; k < Stock.HistoryLength; k++)
                OriginalExport.Write16(history, 0x48 * i + 2 * k, (int)Math.Clamp(values[k] * 3L, 0, ushort.MaxValue));
            OriginalExport.Write32(w.Block("01FD"), 4 * i, stock.Base);
            w.Block("A891")[i] = OriginalExport.Byte(stock.Countdown);
            w.Block("A895")[i] = OriginalExport.Byte(stock.Direction);
        }
    }

    /// <summary>
    /// Werbeverträge 0xC15B + 0x6E · m (11 Flächen zu 10 Byte) und Angebote 0xC313 + 0x1F4 · m + 0x64 · Art + 10 · Partner.
    /// [ORIGINAL] Logo +7 = Partner (FILE05, FILE76); Option +6 mit Bit 0x80 = „Kündbar.“ (A582). [ORIGINAL] A614: bei
    /// Banden +4 = Vertragsnummer aus DGROUP 0x17C, danach 0x17C + 1 (Datei 0x2BB5B–0x2BB80, FILE76: Nummern 1 und 2, 0x17C = 3).
    /// [APPROX] Nummern 1 … n in der Folge der Verträge (Manager, dann Abschluss), 0x17C = n + 1 – das Original zählt auch
    /// abgelaufene Verträge; bei Trikot, Fernsehen und Eis ist +4 im Original die Bandenzahl des Angebots, die der Vertrag im Remake
    /// nicht führt (Export: Partner wie bisher).
    /// </summary>
    internal static void WriteSponsoring(OriginalSaveWriter w, int m, Sponsoring sponsoring, ref int contractNumber)
    {
        var contracts = w.Block("C15B");
        foreach (var c in sponsoring.Contracts)
        {
            var areas = c.Kind == AdSlotKind.Bande ? c.Boards : [AreaOf(c.Kind)];
            var number = c.Kind == AdSlotKind.Bande ? contractNumber++ : c.Sponsor;
            foreach (var area in areas)
            {
                var at = 0x6E * m + 10 * area;
                OriginalExport.Write32(contracts, at, c.MonthlyAmountThirds);
                contracts[at + 4] = OriginalExport.Byte(number);
                contracts[at + 5] = OriginalExport.Byte(c.MonthsLeft);
                contracts[at + 6] = (byte)(OriginalExport.Byte(c.OptionMonths & 0x7F) | (c.Cancellable ? 0x80 : 0)); // [ORIGINAL] Bit 0x80 = „Kündbar.“ (0x2713F)
                contracts[at + 7] = OriginalExport.Byte(c.Sponsor);
                contracts[at + 8] = OriginalExport.Byte(c.SignedRating);
            }
        }
        var offers = w.Block("C313");
        for (var k = 0; k < 5; k++)
        {
            for (var p = 0; p < Sponsoring.OfferSlots; p++)
            {
                // Plätze ohne Angebot: Rest des zuletzt dort stehenden Angebots (ManagerResidue.cs).
                sponsoring.CopyOfferResidue(k, p, offers.AsSpan(0x1F4 * m + 0x64 * k + 10 * p, Sponsoring.OfferLength));
                offers[0x1F4 * m + 0x64 * k + 10 * p + 7] = (byte)p; // [ORIGINAL] Logo = Partner, auch ohne Angebot (FILE01)
            }
            if (!sponsoring.Offers.TryGetValue(OriginalImport.OfferKind(k), out var byPartner))
                continue;
            foreach (var (p, o) in byPartner)
            {
                if (p is < 0 or >= 10)
                    continue;
                var at = 0x1F4 * m + 0x64 * k + 10 * p;
                OriginalExport.Write32(offers, at, o.MonthlyAmountThirds);
                offers[at + 4] = OriginalExport.Byte(o.Boards);
                offers[at + 5] = OriginalExport.Byte(o.Months);
                offers[at + 6] = OriginalExport.Byte(o.OptionMonths);
                offers[at + 7] = (byte)p;
                offers[at + 8] = OriginalExport.Byte(o.Rating);
            }
        }
    }

    /// <summary>Fläche des Originals je Art (Umkehrung von <see cref="OriginalImport.AreaKind"/> ohne Banden).</summary>
    private static int AreaOf(AdSlotKind kind) => kind switch
    {
        AdSlotKind.Trikot => 7,
        AdSlotKind.Fernsehen => 8,
        AdSlotKind.Eisflaeche => 9,
        _ => 10,
    };

    /// <summary>
    /// Nachrichten 0xD294 + 0x71 · k (24 Sätze): +0 Bits 0–2 Manager, Bit 3 ohne Spieler, oberes Halbbyte Restlaufzeit; +1 Schlüssel
    /// (Tag + 1, höchstens 255); +2 Poolspieler; ab +3 Text, Datum und Zeilen durch „^“ getrennt. Umkehrung von <c>ApplyMessages</c>.
    /// [APPROX] Erledigte Nachrichten und Kreditwünsche führt das Original anders (Feldkarte U); der Export schreibt nur offene.
    /// </summary>
    internal void WriteMessages(OriginalSaveWriter w)
    {
        var block = w.Block("D294");
        var pool = w.Block("far:8253");
        if (UnchangedMessageResidue() is { } residue) // Speicher des Imports (MessageResidue.cs)
        {
            residue.AsSpan(0, Math.Min(residue.Length, block.Length)).CopyTo(block);
            for (var slot = 0; slot < FinanceModule.MessageCapacity; slot++)
            {
                var r = block.AsSpan(slot * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
                if (r[0] != 0 && (r[0] & 8) == 0 && r[2] < pool.Length / OriginalSaveGame.PoolRecordLength)
                    pool[OriginalSaveGame.PoolRecordLength * r[2] + 0x1E] = (byte)(slot + 1);
            }
            return;
        }
        var indexOf = _game.Transfers.PoolIndices();
        if (WriteMessageSlots(block, pool, indexOf)) // Sätze des Imports weiterführen (MessageResidue.cs)
            return;
        var k = 0;
        for (var m = 0; m < _game.Managers.Count; m++)
            foreach (var message in _game.Finance(_game.Managers[m]).Inbox.Reverse()) // erster Satz steht zuletzt
            {
                if (k >= FinanceModule.MessageCapacity || message.Done)
                    continue;
                var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
                var withPlayer = message.Player is { } p && indexOf.ContainsKey(p);
                r[0] = (byte)(m | (withPlayer ? 0 : 8) | (Math.Clamp(message.DaysLeft, 1, 15) << 4));
                r[1] = OriginalExport.Byte(message.Day + 1);
                r[2] = (byte)(withPlayer ? indexOf[message.Player!] : 0);
                // [ORIGINAL] Pool +0x1E = Nummer + 1 des Satzes, der den Spieler nennt (0x4B2F6 setzt, 0x4B270 löscht; FILE44 Pool 28).
                if (withPlayer)
                    pool[OriginalSaveGame.PoolRecordLength * indexOf[message.Player!] + 0x1E] = (byte)(k + 1);
                WriteMessageText(r, message);
                k++;
            }
    }
}
