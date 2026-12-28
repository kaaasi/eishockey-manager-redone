using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Nachrichtenspeicher DGROUP 0xD294 (24 Sätze zu 0x71 Byte) aus dem importierten Stand.</summary>
/// <remarks>
/// [ORIGINAL] Eine neue Nachricht belegt den ersten Satz mit +0 = 0 (0x4B101); Löschen (0x4B270) und Ablauf der Restlaufzeit (Datei
/// 0x54F39–0x54F5D) setzen nur +0 bis +2 auf 0, der Text dahinter bleibt; vor dem Menü ordnet 0x4B127 (Aufruf Datei 0x54EA9) die
/// Sätze durch Tauschen ganzer Sätze. Das Remake hält je Manager einen Posteingang; für den Export führt es dazu die Sätze des
/// importierten Stands weiter (<see cref="WriteMessageSlots"/>), ohne eigenes Feld: Die Nachricht eines Satzes findet es über
/// Manager, Tag, Datum und Text. Solange die Posteingänge dem Abdruck des Imports gleichen, schreibt
/// der Export den Block unverändert.
/// </remarks>
public sealed partial class FinanceModule
{
    /// <summary>Block 0xD294 des importierten Stands.</summary>
    private byte[]? _messageResidue;

    /// <summary>Abdruck der Posteingänge nach dem Import (<see cref="InboxPrint"/>).</summary>
    private string? _messageResiduePrint;

    /// <summary>Import: Block und Abdruck der übernommenen Nachrichten festhalten.</summary>
    internal void KeepMessageResidue(byte[] block)
    {
        _messageResidue = block.ToArray();
        _messageResiduePrint = InboxPrint();
    }

    /// <summary>
    /// Offene Nachricht zu jedem belegten Satz des importierten Blocks: gleicher Manager, Tag, Datum und Text (wie <c>ApplyMessages</c>
    /// sie übernimmt), jede höchstens einmal; null, wenn der Satz frei ist oder seine Nachricht nicht mehr offen.
    /// </summary>
    private Message?[] ImportedMessageSlots(byte[] residue, List<(int Manager, Message Message)> open)
    {
        var slots = new Message?[FinanceModule.MessageCapacity];
        for (var k = 0; k < FinanceModule.MessageCapacity; k++)
        {
            var r = residue.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
            var m = r[0] & 7;
            if (r[0] == 0 || m >= _game.Managers.Count)
                continue;
            var stored = OriginalImport.ReadMessage(r);
            slots[k] = open.Where(o => o.Manager == m && stored.Matches(o.Message))
                .Select(o => o.Message).FirstOrDefault(x => !slots.Any(s => ReferenceEquals(s, x)));
        }
        return slots;
    }

    /// <summary>Block des Imports, wenn die Posteingänge seither unverändert sind, sonst null.</summary>
    private byte[]? UnchangedMessageResidue() =>
        _messageResidue is { } residue && _messageResiduePrint == InboxPrint() ? residue : null;

    /// <summary>Abdruck aller Posteingänge: je Nachricht Manager, Art, Saison, Tag, Restlaufzeit, erledigt, Spieler und Text.</summary>
    private string InboxPrint() => string.Join("\n", _game.Managers.SelectMany((manager, m) => _game.Finance(manager).Inbox.Select(message =>
        $"{m}|{message.Kind}|{message.Season}|{message.Day}|{message.DaysLeft}|{message.Done}|{message.Player?.Name}|{string.Join("^", message.Lines)}")));

    /// <summary>
    /// Schreibt die offenen Nachrichten in die Sätze des importierten Stands; false ohne importierten Block.
    /// [ORIGINAL] Sätze, deren Nachricht nicht mehr offen ist, werden frei wie bei Ablauf und Löschen (+0 bis +2 = 0, Datei 0x54F47,
    /// 0x4B296); eine neue Nachricht belegt den ersten Satz mit +0 = 0 (0x4B101) mit Text „Datum^Zeilen^“ (Verlauf FILE84 TAG02:
    /// „13. Sept. 1994^HANEMANN bietet Ihnen an, von 1 auf 3^Jahre zu verl{ngern.^“); danach ordnet 0x4B127 die Sätze: für i = 0 …
    /// 23 und j = i + 1 … 23 tauscht es Satz i und j ganz, wenn Schlüssel +1 von j größer ist als der von i (Datei 0x4B184–0x4B191),
    /// und setzt Pool +0x1E der genannten Spieler auf Satz + 1 (Datei 0x4B200–0x4B24E). Verlauf FILE84: TAG03 freier Satz 5
    /// (Gastronomie) hinter den vier neuen Meldungen, TAG04 dazu Satz 4 (Kino, an Tag 4 abgelaufen).
    /// Zuletzt stehen die Nachrichten jedes Managers in seinen Sätzen in der Folge seines Posteingangs, wie das Spiel sie zeigt.
    /// [APPROX] Der Export ordnet einmal am Ende; im Original ordnet jedes Menü von Manager 0, und neue Nachrichten zwischen zwei
    /// Menüs belegen freie Sätze in der Reihenfolge ihres Entstehens (hier je Manager in der Folge des Posteingangs, nach allen
    /// Freigaben). Die Bytes hinter dem Text bleiben vom Import stehen.
    /// </summary>
    private bool WriteMessageSlots(Span<byte> block, Span<byte> pool, Dictionary<Player, int> indexOf)
    {
        if (_messageResidue is not { } residue)
            return false;
        const int length = OriginalImport.MessageRecordLength;
        var bytes = residue.ToArray();
        var open = _game.Managers.SelectMany((manager, m) => _game.Finance(manager).Inbox.Reverse().Where(x => !x.Done).Select(x => (m, x))).ToList();
        var slots = ImportedMessageSlots(residue, open);

        for (var k = 0; k < FinanceModule.MessageCapacity; k++)
        {
            if (slots[k] is { } message)
                WriteMessageHeader(bytes.AsSpan(k * length, length), open.First(o => ReferenceEquals(o.x, message)).m, message, indexOf);
            else
                bytes.AsSpan(k * length, 3).Clear();
        }
        foreach (var (m, message) in open)
        {
            if (slots.Any(s => ReferenceEquals(s, message)))
                continue;
            var free = Enumerable.Range(0, FinanceModule.MessageCapacity).FirstOrDefault(k => bytes[k * length] == 0, -1);
            if (free < 0)
                break;
            var r = bytes.AsSpan(free * length, length);
            WriteMessageHeader(r, m, message, indexOf);
            WriteMessageText(r, message);
            slots[free] = message;
        }

        // [ORIGINAL] 0x4B127: Tausch ganzer Sätze nach Schlüssel +1, absteigend.
        var tmp = new byte[length];
        for (var i = 0; i < FinanceModule.MessageCapacity; i++)
            for (var j = i + 1; j < FinanceModule.MessageCapacity; j++)
            {
                if (bytes[j * length + 1] <= bytes[i * length + 1])
                    continue;
                bytes.AsSpan(i * length, length).CopyTo(tmp);
                bytes.AsSpan(j * length, length).CopyTo(bytes.AsSpan(i * length, length));
                tmp.CopyTo(bytes.AsSpan(j * length, length));
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

        for (var m = 0; m < _game.Managers.Count; m++)
        {
            var own = Enumerable.Range(0, FinanceModule.MessageCapacity)
                .Where(k => slots[k] is { } s && open.Any(o => o.m == m && ReferenceEquals(o.x, s))).ToList();
            var records = own.Select(k => (Message: slots[k]!, Bytes: bytes.AsSpan(k * length, length).ToArray())).ToList();
            var order = open.Where(o => o.m == m).Select(o => records.Find(x => ReferenceEquals(x.Message, o.x))).Where(x => x.Message is not null);
            foreach (var (k, record) in own.Zip(order))
                record.Bytes.CopyTo(bytes.AsSpan(k * length, length));
        }

        bytes.AsSpan(0, Math.Min(bytes.Length, block.Length)).CopyTo(block);
        for (var k = 0; k < FinanceModule.MessageCapacity; k++)
        {
            var r = block.Slice(k * length, length);
            if (r[0] != 0 && (r[0] & 8) == 0 && r[2] < pool.Length / OriginalSaveGame.PoolRecordLength)
                pool[OriginalSaveGame.PoolRecordLength * r[2] + 0x1E] = (byte)(k + 1);
        }
        return true;
    }

    /// <summary>
    /// Text eines Satzes ab +3. [ORIGINAL] „Datum^Zeile^…^“: 0x4B2F6 stellt das Datum mit „^“ voran (Datei
    /// 0x4B393–0x4B427), die Vorlagen enden mit „^“ (alle Sätze der Original-Stände); Umkehrung von <see cref="OriginalImport.ReadMessage"/>.
    /// Es kopiert höchstens 0x6E = 110 Zeichen (Datei 0x4B5A5–0x4B5C4) und füllt damit den Satz: Ein längerer Text endet ohne Nullbyte
    /// (Stadionmeldung, Verlauf FILE73 TAG09).
    /// </summary>
    internal static void WriteMessageText(Span<byte> r, Message message)
    {
        var text = OriginalSaveWriter.Encode( // Ö = 0x99 wie FILE44
            string.Join("^", message.Lines.Prepend(SeasonCalendar.FormatShort(message.DateDay, message.Season))) + "^");
        var n = Math.Min(text.Length, OriginalImport.MessageRecordLength - 3);
        text.AsSpan(0, n).CopyTo(r[3..]);
        if (3 + n < OriginalImport.MessageRecordLength)
            r[3 + n] = 0;
    }

    /// <summary>Kopf eines Satzes: +0 Manager, Bit 3 ohne Spieler, Restlaufzeit; +1 Schlüssel (Tag + 1); +2 Poolspieler.</summary>
    private static void WriteMessageHeader(Span<byte> r, int m, Message message, Dictionary<Player, int> indexOf)
    {
        var withPlayer = message.Player is { } p && indexOf.ContainsKey(p);
        r[0] = (byte)(m | (withPlayer ? 0 : 8) | (Math.Clamp(message.DaysLeft, 1, 15) << 4));
        r[1] = OriginalExport.Byte(message.Day + 1);
        r[2] = (byte)(withPlayer ? indexOf[message.Player!] : 0);
    }
}
