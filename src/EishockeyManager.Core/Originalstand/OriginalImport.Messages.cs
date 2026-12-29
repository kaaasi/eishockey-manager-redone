using System.Globalization;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class OriginalImport
{
    /// <summary>[ORIGINAL] Nachrichtenspeicher DGROUP 0xD294: 24 Sätze zu 0x71 Byte (re-rest.md, Abschnitt H).</summary>
    public const int MessageRecordLength = 0x71;

    /// <summary>
    /// [ORIGINAL] Sätze des Blocks 0xD294 im HOK (Datei 0x4B101: Suche über 0 … 23). Der Posteingang des Remakes fasst mehr
    /// (<see cref="FinanceModule.MessageCapacity"/>).
    /// </summary>
    public const int MessageSlots = 24;

    /// <summary>
    /// Zeilen des Nachrichtentexts ab Satz +3: nullterminiert, Zeilen durch „^“ getrennt (FILE20/FILE48: Datum, Kopf, Spieler).
    /// </summary>
    public static string[] MessageLines(ReadOnlySpan<byte> record)
    {
        var text = record[3..];
        var end = text.IndexOf((byte)0);
        return GameText.Decode(end < 0 ? text : text[..end]).Split('^', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Tag, Datum und Zeilen eines belegten Satzes. [ORIGINAL] Der Text beginnt mit dem um random(0, 3) zurückgesetzten Datum
    /// („11. April 1994^…“, Datei 0x4B33E–0x4B427); es geht in <see cref="OriginalMessage.DateBack"/> und
    /// <see cref="OriginalMessage.Season"/> auf, die Zeilen beginnen dahinter. Der Tag ist der Schlüssel +1 weniger 1. Ab Tageszähler
    /// 255 ist der Schlüssel abgeschnitten (Datei 0x4B581–0x4B587; Meldungen aus dem Sommer, FILE85 „23. Juni 1994“): Dann gilt der
    /// angezeigte Tag, soweit er dahinter liegt.
    /// [APPROX] Ein Text ohne lesbare Datumszeile (an keinem Original-Stand belegt) behält alle Zeilen, Datum = Tag des Schlüssels.
    /// </summary>
    internal static OriginalMessage ReadMessage(ReadOnlySpan<byte> record)
    {
        var lines = MessageLines(record);
        var day = Math.Max(0, record[1] - 1);
        if (lines.Length == 0 || FindDate(lines[0]) is not var (dateDay, season))
            return new OriginalMessage(day, 0, null, lines);
        if (record[1] == 255)
            day = Math.Max(day, dateDay);
        return new OriginalMessage(day, day - dateDay, season, lines[1..]);
    }

    /// <summary>
    /// Saisontag und Saison zu einer Datumszeile (Umkehrung von <see cref="SeasonCalendar.FormatShort"/>); null, wenn die Zeile kein
    /// Datum ist. Die Tage reichen vom 1. September (−9, zurückgesetztes Datum am Saisonanfang) bis zum 31. August.
    /// </summary>
    private static (int Day, int Season)? FindDate(string line)
    {
        if (!int.TryParse(line.AsSpan(line.LastIndexOf(' ') + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var year))
            return null;
        for (var day = -9; day < 356; day++)
        {
            var season = SeasonCalendar.Year(day, 0) == 0 ? year : year - 1;
            if (SeasonCalendar.FormatShort(day, season) == line)
                return (day, season);
        }
        return null;
    }
}

/// <summary>Inhalt eines Satzes 0xD294 (<see cref="OriginalImport.ReadMessage"/>); Saison null = Text ohne Datumszeile.</summary>
internal sealed record OriginalMessage(int Day, int DateBack, int? Season, string[] Lines)
{
    /// <summary>Übernommene Nachricht dieses Satzes: gleicher Tag und Text, bei einer Datumszeile auch gleiches Datum.</summary>
    public bool Matches(Message message) => message.Day == Day && message.Lines.SequenceEqual(Lines)
        && (Season is not { } season || (message.Season, message.DateBack) == (season, DateBack));
}

public sealed partial class FinanceModule
{
    /// <summary>
    /// Nachrichten. [ORIGINAL] Satz DGROUP 0xD294 + 0x71 · k (k &lt; 24): +0 Bits 0–2 Manager, Bit 3 = ohne Spieler,
    /// oberes Halbbyte Restlaufzeit, 0 = frei; +1 Sortierschlüssel (Tageszähler, höchstens 255); +2 Poolspieler; ab +3 der Text
    /// (<see cref="OriginalImport.ReadMessage"/>). FILE20: zwei Verletzungsmeldungen an Manager 0, Tageszähler 217 und 221.
    /// Die Satzfolge bleibt: Das Original zeigt die Sätze eines Managers in dieser Folge (0x4B9CD) und ordnet erst vor dem nächsten Menü
    /// (<see cref="SortMessages"/>); FILE44 und FILE20 aus der WM-Schleife sind nicht nach dem Schlüssel geordnet.
    /// [APPROX] Ohne Datumszeile gilt die laufende Saison. Sätze eines
    /// Managers, den es nicht gibt, entfallen. Die Nachrichten des Nachspielens entfallen.
    /// </summary>
    internal void ApplyMessages(OriginalSaveGame save, Dictionary<int, Player> pool)
    {
        foreach (var manager in _game.Managers)
            _game.Finance(manager).WritableInbox.Clear();
        var block = save.Block("D294");
        for (var k = 0; k < OriginalImport.MessageSlots; k++)
        {
            var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
            var m = r[0] & 7;
            if (r[0] == 0 || m >= _game.Managers.Count)
                continue;
            var stored = OriginalImport.ReadMessage(r);
            var message = new Message
            {
                Kind = MessageKind.Info,
                Day = stored.Day,
                DateBack = stored.DateBack,
                Lines = stored.Lines,
                Season = stored.Season ?? _game.Season,
                DaysLeft = r[0] >> 4,
                Player = (r[0] & 8) == 0 ? pool.GetValueOrDefault(r[2]) : null,
            };
            _game.Finance(_game.Managers[m]).WritableInbox.Insert(0, message); // Satzfolge bleibt, erster Satz zuletzt
        }
    }
}
