using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Nachrichtenspeicher DGROUP 0xD294 (24 Sätze zu 0x71 Byte) aus dem importierten Stand.</summary>
/// <remarks>
/// [ORIGINAL] Eine neue Nachricht belegt den ersten Satz mit +0 = 0 (0x4B101); Löschen (0x4B270) und Ablauf der Restlaufzeit (Datei
/// 0x54F39–0x54F5D) setzen nur +0 bis +2 auf 0, der Text dahinter bleibt; vor dem Menü ordnet 0x4B127 (Aufruf Datei 0x54EA9) die
/// Sätze durch Tauschen ganzer Sätze. Das Remake hält je Manager einen Posteingang; für den Export führt es dazu die Sätze des
/// importierten Stands bei jedem Anlegen, Löschen und Ordnen weiter (<see cref="FollowMessageStore"/>),
/// ohne eigenes Feld: Die Nachricht eines Satzes findet es über Manager, Tag, Datum und Text. So bleibt auch der Text einer Meldung
/// stehen, die zwischen zwei Menüs entstanden und schon gelöscht ist (FILE84 → TAG01: Satz 2, Meldung vom 26. April). Solange die
/// Posteingänge dem Abdruck des Imports gleichen, schreibt der Export den Block unverändert.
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
    /// Offene Nachrichten aller Manager für die 24 Sätze des Originals, je Manager in Satzfolge. [ABWEICHUNG] Der Speicher des Remakes
    /// fasst mehr (<see cref="MessageCapacity"/>): Dann kommen zuerst die Nachrichten zu einem offenen Angebot (mit Spieler), danach die
    /// neuesten. Für die übrigen bleibt Pool +0x1E 0, wie im Original ohne Meldung.
    /// </summary>
    private List<(int Manager, Message Message)> OpenMessages()
    {
        var open = _game.Managers.SelectMany((manager, m) => _game.Finance(manager).Inbox.Reverse().Where(x => !x.Done).Select(x => (Manager: m, Message: x)))
            .ToList();
        if (open.Count <= OriginalImport.MessageSlots)
            return open;
        return open.Select((o, i) => (Entry: o, Index: i))
            .OrderByDescending(x => x.Entry.Message.Player is not null).ThenByDescending(x => x.Entry.Message.Season)
            .ThenByDescending(x => x.Entry.Message.Day).ThenByDescending(x => x.Index)
            .Take(OriginalImport.MessageSlots).OrderBy(x => x.Index).Select(x => x.Entry).ToList();
    }

    /// <summary>
    /// Offene Nachricht zu jedem belegten Satz des Blocks: gleicher Manager, Tag, Datum und Text (wie <c>ApplyMessages</c>
    /// sie übernimmt bzw. <see cref="WriteMessageText"/> sie schreibt), jede höchstens einmal; null, wenn der Satz frei ist oder seine
    /// Nachricht nicht mehr offen.
    /// </summary>
    private Message?[] MessagesOfSlots(byte[] block, List<(int Manager, Message Message)> open)
    {
        var slots = new Message?[OriginalImport.MessageSlots];
        for (var k = 0; k < OriginalImport.MessageSlots; k++)
        {
            var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength).ToArray();
            var m = r[0] & 7;
            if (r[0] == 0 || m >= _game.Managers.Count)
                continue;
            var own = open.Where(o => o.Manager == m && !slots.Any(s => ReferenceEquals(s, o.Message))).Select(o => o.Message).ToList();
            slots[k] = own.Find(x => HasTextOf(r, x));
            if (slots[k] is null && own.Count > 0)
            {
                var stored = OriginalImport.ReadMessage(r);
                slots[k] = own.Find(stored.Matches);
            }
        }
        return slots;
    }

    /// <summary>Trägt der Satz den Schlüssel und den Text, die <see cref="WriteMessageText"/> für die Nachricht schreibt?</summary>
    private static bool HasTextOf(byte[] record, Message message)
    {
        if (record[1] != OriginalExport.Byte(message.Day + 1))
            return false;
        var written = record.ToArray();
        WriteMessageText(written, message);
        return written.AsSpan().SequenceEqual(record);
    }

    /// <summary>
    /// Sätze nach einer Änderung der Posteingänge nachführen; ohne importierten Block nichts. [ORIGINAL] Sätze, deren Nachricht nicht mehr
    /// offen ist, werden frei wie bei Ablauf und Löschen (+0 bis +2 = 0, Datei 0x54F47, 0x4B296), der Text bleibt stehen; eine neue
    /// Nachricht belegt den ersten Satz mit +0 = 0 (0x4B101) mit Text „Datum^Zeilen^“ (Verlauf FILE84 TAG02:
    /// „13. Sept. 1994^HANEMANN bietet Ihnen an, von 1 auf 3^Jahre zu verl{ngern.^“). [APPROX] Das Original kopiert immer 0x6E Byte
    /// aus dem Stapel (Datei 0x4B5A5–0x4B5C4); hinter dem Text steht dort, was der Stapel gerade trug (im Original von Lauf zu Lauf
    /// verschieden, Verlauf FILE84 TAG02 gegen Lauf B). Hier bleiben die Bytes des Satzes stehen.
    /// </summary>
    /// <param name="sorted">Die Posteingänge sind neu geordnet (<see cref="SortMessages"/>).</param>
    /// <param name="shown">Meldung des Saisonendes, die nur gezeigt und gleich gelöscht wurde (<see cref="ShowAtSeasonEnd"/>).</param>
    private void FollowMessageStore(bool sorted, Message? shown)
    {
        if (_messageResidue is not { } block)
            return;
        if (sorted)
            SortMessageSlots(block);
        else if (shown is not null)
            KeepShownMessage(block, shown);
        else
            FollowMessageSlots(block, player => _game.Transfers.TransferMarket.PoolIndexOf(player) is var i and < byte.MaxValue ? i : -1);
    }

    private Message?[] FollowMessageSlots(byte[] block, Func<Player, int> indexOf)
    {
        const int length = OriginalImport.MessageRecordLength;
        var open = OpenMessages();
        var slots = MessagesOfSlots(block, open);
        for (var k = 0; k < OriginalImport.MessageSlots; k++)
        {
            if (slots[k] is { } message)
                WriteMessageHeader(block.AsSpan(k * length, length), open.First(o => ReferenceEquals(o.Message, message)).Manager, message, indexOf);
            else
                block.AsSpan(k * length, 3).Clear();
        }
        foreach (var (m, message) in open)
        {
            if (slots.Any(s => ReferenceEquals(s, message)))
                continue;
            var free = FreeMessageSlot(block);
            if (free < 0)
                break;
            var r = block.AsSpan(free * length, length);
            WriteMessageHeader(r, m, message, indexOf);
            WriteMessageText(r, message);
            slots[free] = message;
        }
        return slots;
    }

    /// <summary>[ORIGINAL] Erster Satz mit +0 = 0 (0x4B101), −1 ohne freien.</summary>
    private static int FreeMessageSlot(byte[] block) =>
        Enumerable.Range(0, OriginalImport.MessageSlots).FirstOrDefault(k => block[k * OriginalImport.MessageRecordLength] == 0, -1);

    /// <summary>
    /// Sofort gezeigte Meldung des Saisonendes (<see cref="ShowAtSeasonEnd"/>): Sie belegt den ersten freien Satz, der Aufrufer löscht ihn
    /// gleich danach (Datei 0x2791D → 0x4B270); nur der Text bleibt.
    /// </summary>
    private static void KeepShownMessage(byte[] block, Message message)
    {
        if (FreeMessageSlot(block) is >= 0 and var free)
            WriteMessageText(block.AsSpan(free * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength), message);
    }

    /// <summary>
    /// [ORIGINAL] 0x4B127 vor dem Menü des ersten Managers (<see cref="SortMessages"/>): für i = 0 … 23 und j = i + 1 … 23 tauscht es Satz i
    /// und j ganz, auch freie, wenn Schlüssel +1 von j größer ist als der von i (Datei 0x4B184–0x4B191). Verlauf FILE84: TAG01 der freie
    /// Satz 0 (Schlüssel 0) nach hinten, TAG03 freier Satz 5 (Gastronomie) hinter den vier neuen Meldungen.
    /// </summary>
    private static void SortMessageSlots(byte[] bytes)
    {
        const int length = OriginalImport.MessageRecordLength;
        var tmp = new byte[length];
        for (var i = 0; i < OriginalImport.MessageSlots; i++)
            for (var j = i + 1; j < OriginalImport.MessageSlots; j++)
            {
                if (bytes[j * length + 1] <= bytes[i * length + 1])
                    continue;
                bytes.AsSpan(i * length, length).CopyTo(tmp);
                bytes.AsSpan(j * length, length).CopyTo(bytes.AsSpan(i * length, length));
                tmp.CopyTo(bytes.AsSpan(j * length, length));
            }
    }

    /// <summary>Block des Imports, wenn die Posteingänge seither unverändert sind, sonst null.</summary>
    private byte[]? UnchangedMessageResidue() =>
        _messageResidue is { } residue && _messageResiduePrint == InboxPrint() ? residue : null;

    /// <summary>Abdruck aller Posteingänge: je Nachricht Manager, Art, Saison, Tag, Restlaufzeit, erledigt, Spieler und Text.</summary>
    private string InboxPrint() => string.Join("\n", _game.Managers.SelectMany((manager, m) => _game.Finance(manager).Inbox.Select(message =>
        $"{m}|{message.Kind}|{message.Season}|{message.Day}|{message.DaysLeft}|{message.Done}|{message.Player?.Name}|{string.Join("^", message.Lines)}")));

    /// <summary>
    /// Schreibt die weitergeführten Sätze (<see cref="FollowMessageStore"/>); false ohne importierten Block. [ORIGINAL] Pool +0x1E der
    /// genannten Spieler = Satz + 1 (Datei 0x4B200–0x4B24E). Zuletzt stehen die Nachrichten jedes Managers in seinen Sätzen in der Folge
    /// seines Posteingangs, wie das Spiel sie zeigt.
    /// </summary>
    private bool WriteMessageSlots(Span<byte> block, Span<byte> pool, Dictionary<Player, int> indexOf)
    {
        if (_messageResidue is not { } residue)
            return false;
        const int length = OriginalImport.MessageRecordLength;
        var bytes = residue.ToArray();
        var open = OpenMessages();
        var slots = FollowMessageSlots(bytes, player => indexOf.GetValueOrDefault(player, -1));

        for (var m = 0; m < _game.Managers.Count; m++)
        {
            var own = Enumerable.Range(0, OriginalImport.MessageSlots)
                .Where(k => slots[k] is { } s && open.Any(o => o.Manager == m && ReferenceEquals(o.Message, s))).ToList();
            var records = own.Select(k => (Message: slots[k]!, Bytes: bytes.AsSpan(k * length, length).ToArray())).ToList();
            var order = open.Where(o => o.Manager == m).Select(o => records.Find(x => ReferenceEquals(x.Message, o.Message))).Where(x => x.Message is not null);
            foreach (var (k, record) in own.Zip(order))
                record.Bytes.CopyTo(bytes.AsSpan(k * length, length));
        }

        bytes.AsSpan(0, Math.Min(bytes.Length, block.Length)).CopyTo(block);
        for (var k = 0; k < OriginalImport.MessageSlots; k++)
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
    private static void WriteMessageHeader(Span<byte> r, int m, Message message, Func<Player, int> indexOf)
    {
        var index = message.Player is { } p ? indexOf(p) : -1;
        r[0] = (byte)(m | (index >= 0 ? 0 : 8) | (Math.Clamp(message.DaysLeft, 1, 15) << 4));
        r[1] = OriginalExport.Byte(message.Day + 1);
        r[2] = (byte)Math.Max(index, 0);
    }
}
