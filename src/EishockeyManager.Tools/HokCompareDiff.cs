using System.Globalization;
using System.Text;
using EishockeyManager.Formats;

namespace EishockeyManager.Tools;

/// <summary>Eine abweichende Stelle: Block, Satz (−1 ohne), Bereich im Block, Feld, Bytes beider Stände, toleriert.</summary>
public sealed record HokDiffEntry(string Block, int Record, int From, int To, HokField? Field, byte[] A, byte[] B, bool Tolerated)
{
    /// <summary>Zeile der Ausgabe, z. B. <c>965B Managersätze, Satz 0 +0x18F–0x192 Konto (Drittel-DM): 3000 → 3003</c>.</summary>
    public override string ToString()
    {
        var map = HokFieldMap.Map(Block);
        var start = map is { RecordLength: > 0 } && Record >= 0 ? From - map.RecordStart - Record * map.RecordLength : From;
        var end = start + (To - From);
        var where = Record >= 0 ? $", {map!.RecordLabel(Record)} +0x{start:X}" : $" +0x{start:X}";
        if (end != start)
            where += $"–0x{end:X}";
        var name = HokFieldMap.BlockName(Block);
        var field = Field is null ? "ungedeutet" : Field.Name;
        return $"{Block}{(name.Length > 0 ? " " + name : "")}{where} {field}: {Show(A)} → {Show(B)}{(Tolerated ? " (toleriert)" : "")}";
    }

    /// <summary>Wert eines ganzen Felds als Zahl bzw. Text, sonst die Bytes hexadezimal.</summary>
    private string Show(byte[] bytes)
    {
        var whole = Field is not null && To - From == Field.To - Field.From;
        return (whole ? Field!.Type : HokFieldType.Bytes) switch
        {
            HokFieldType.Int16 => BitConverter.ToInt16(bytes).ToString(CultureInfo.InvariantCulture),
            HokFieldType.Int32 => BitConverter.ToInt32(bytes).ToString(CultureInfo.InvariantCulture),
            HokFieldType.Text => $"„{Text(bytes)}“",
            _ => string.Join(" ", bytes.Select(b => b.ToString("X2", CultureInfo.InvariantCulture))),
        };
    }

    private static string Text(byte[] bytes)
    {
        var end = Array.IndexOf(bytes, (byte)0);
        var text = GameText.Decode(end < 0 ? bytes : bytes.AsSpan(0, end));
        return end < 0 || bytes.AsSpan(end).IndexOfAnyExcept((byte)0) < 0 ? text : text + " + Rest hinter dem Nullbyte";
    }
}

/// <summary>
/// Regel einer Toleranzdatei: Block, Bereich im Satz (bzw. im Block ohne Satzaufbau, <see cref="HokFieldMap"/>), optional Satznummern.
/// </summary>
public sealed record HokTolerance(string Block, int From, int To, IReadOnlySet<int>? Records, string Reason)
{
    public bool Covers(string block, HokFieldPosition position) =>
        block == Block && From <= position.At && position.At <= To && (Records is null || Records.Contains(position.Record));
}

/// <summary>
/// <c>emtool hok diff &lt;a.hok&gt; &lt;b.hok&gt; [--toleranz &lt;datei&gt;] [--alle]</c>: zwei Original-Spielstände feldweise vergleichen
/// (entschlüsselte Blöcke und Klartextkopf), Felder mit Namen aus der Feldkarte (<see cref="HokFieldMap"/>). Rückgabe 0 ohne
/// Abweichung außerhalb der Toleranz, 1 mit Abweichung, 2 bei falschem Aufruf oder unlesbarer Datei.
/// </summary>
/// <remarks>
/// Nicht verglichen: Spielstand-ID, Füllbyte, Startschlüssel und Prüfsummen (würfelt jedes Sichern neu bzw. folgen aus Schlüssel und
/// Inhalt; eine falsche Prüfsumme meldet der Diff als Fehler) und Kopfeinträge hinter der Managerzahl (nicht initialisierter Stapel).
/// Toleranzdatei: je Zeile <c>&lt;block&gt; [+&lt;von&gt;[-&lt;bis&gt;]] [satz=&lt;n&gt;[,&lt;n&gt;…]] [# Grund]</c>; Versatz hexadezimal mit
/// <c>0x</c> oder dezimal, relativ zum Satz bei Blöcken mit Satzaufbau (z. B. <c>965B +0x18F-0x192 satz=0,1 # Konto</c>), ohne
/// Bereich der ganze Block; <c>#</c> leitet einen Kommentar ein.
/// </remarks>
public static class HokDiff
{
    public static int Run(IReadOnlyList<string> args)
    {
        const string usage = "Aufruf: emtool hok diff <a.hok> <b.hok> [--toleranz <datei>] [--alle]";
        if (args.Count < 2)
        {
            Console.Error.WriteLine(usage);
            return 2;
        }
        try
        {
            var tolerances = new List<HokTolerance>();
            var all = false;
            for (var i = 2; i < args.Count; i++)
            {
                switch (args[i])
                {
                    case "--toleranz": tolerances.AddRange(ParseTolerances(File.ReadAllLines(Next(args, ref i)))); break;
                    case "--alle": all = true; break;
                    default: throw new ArgumentException($"Unbekannte Option „{args[i]}“. {usage}");
                }
            }
            var a = OriginalSaveGame.Read(File.ReadAllBytes(args[0]));
            var b = OriginalSaveGame.Read(File.ReadAllBytes(args[1]));
            foreach (var (save, name) in new[] { (a, args[0]), (b, args[1]) })
                if (!save.ChecksumsValid)
                    throw new InvalidDataException($"{name}: Prüfsumme falsch.");
            var entries = Compare(File.ReadAllBytes(args[0]), a, File.ReadAllBytes(args[1]), b, tolerances);
            Print(entries, all, Console.Out);
            return entries.Any(e => !e.Tolerated) ? 1 : 0;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or IOException or InvalidDataException or UnauthorizedAccessException
                                       or OverflowException)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    // Eigene Kopie statt HokArgs.Next: die Core-Tests binden nur HokCompare*.cs ein.
    private static string Next(IReadOnlyList<string> args, ref int i) =>
        ++i < args.Count ? args[i] : throw new ArgumentException($"{args[i - 1]} braucht einen Wert.");

    /// <summary>Ausgabe: abweichende Felder (mit <paramref name="all"/> auch tolerierte), dann eine Summenzeile.</summary>
    public static void Print(IReadOnlyList<HokDiffEntry> entries, bool all, TextWriter output)
    {
        foreach (var e in entries.Where(e => all || !e.Tolerated))
            output.WriteLine(e);
        var open = entries.Where(e => !e.Tolerated).ToList();
        output.WriteLine(entries.Count == 0
            ? "Keine Abweichung."
            : $"{open.Count} Felder ({open.Sum(e => e.A.Length)} Byte) abweichend, {entries.Count - open.Count} toleriert.");
    }

    /// <summary>Feldweiser Vergleich zweier Stände (Dateiinhalt für den Kopf, gelesene Blöcke).</summary>
    public static IReadOnlyList<HokDiffEntry> Compare(byte[] fileA, OriginalSaveGame a, byte[] fileB, OriginalSaveGame b,
        IReadOnlyList<HokTolerance>? tolerances = null)
    {
        tolerances ??= [];
        var result = new List<HokDiffEntry>();
        CompareBlock(HokFieldMap.HeaderBlock, HeaderBytes(fileA, a), HeaderBytes(fileB, b), tolerances, result);
        foreach (var (block, _, data) in a.Blocks)
            CompareBlock(block.Name, data, b.Block(block.Name), tolerances, result);
        return result;
    }

    /// <summary>Klartextkopf ohne die gewürfelten Felder 0xB4–0xB9 und ohne Einträge hinter der größeren Managerzahl (auf 0 gesetzt).</summary>
    private static byte[] HeaderBytes(byte[] file, OriginalSaveGame save)
    {
        var header = file.AsSpan(0, 0xB4).ToArray();
        var used = 0x10 + 0x28 * Math.Min(save.HeaderManagerCount, 4);
        header.AsSpan(used, 0xB0 - used).Clear();
        return header;
    }

    /// <summary>
    /// Abweichende Bytes eines Blocks: je Feld (Satz, Feld, toleriert) ein Eintrag vom ersten bis zum letzten abweichenden Byte,
    /// Zahl- und Textfelder ganz; ungedeutete Bytes in Läufen von höchstens 16 Byte.
    /// </summary>
    private static void CompareBlock(string block, byte[] a, byte[] b, IReadOnlyList<HokTolerance> tolerances, List<HokDiffEntry> result)
    {
        var length = Math.Min(a.Length, b.Length);
        var first = result.Count;
        HokDiffEntry? open = null;
        for (var i = 0; i < length; i++)
        {
            if (a[i] == b[i])
                continue;
            var position = HokFieldMap.Locate(block, i);
            var tolerated = tolerances.Any(t => t.Covers(block, position));
            var sameField = open is not null && open.Record == position.Record && open.Field == position.Field && open.Tolerated == tolerated
                            && (position.Field is not null || (open.To == i - 1 && i - open.From < 16));
            if (sameField)
            {
                open = open! with { To = i };
                result[^1] = open;
                continue;
            }
            open = new HokDiffEntry(block, position.Record, i, i, position.Field, [], [], tolerated);
            result.Add(open);
        }
        for (var n = first; n < result.Count; n++)
        {
            var e = result[n];
            int start = e.From, end = e.To;
            if (e.Field is { Type: not HokFieldType.Bytes } field)
            {
                start = e.From - (HokFieldMap.Locate(block, e.From).At - field.From);
                end = Math.Min(start + field.To - field.From, length - 1);
            }
            result[n] = e with { From = start, To = end, A = a[start..(end + 1)], B = b[start..(end + 1)] };
        }
    }

    /// <summary>Liest die Regeln einer Toleranzdatei (Aufbau siehe Klasse); fehlerhafte Zeile → <see cref="FormatException"/> mit Zeilennummer.</summary>
    public static IReadOnlyList<HokTolerance> ParseTolerances(IEnumerable<string> lines)
    {
        var list = new List<HokTolerance>();
        var number = 0;
        foreach (var raw in lines)
        {
            number++;
            var hash = raw.IndexOf('#');
            var reason = hash < 0 ? "" : raw[(hash + 1)..].Trim();
            var parts = (hash < 0 ? raw : raw[..hash]).Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                continue;
            try
            {
                var block = parts[0];
                if (block != HokFieldMap.HeaderBlock && OriginalSaveGame.Layout.All(b => b.Name != block || b.IsChecksum))
                    throw new FormatException($"Block „{block}“ unbekannt");
                int from = 0, to = int.MaxValue;
                HashSet<int>? records = null;
                foreach (var part in parts.Skip(1))
                {
                    if (part.StartsWith('+'))
                    {
                        var range = part[1..].Split('-', '–');
                        from = Number(range[0]);
                        to = range.Length > 1 ? Number(range[1]) : from;
                        if (range.Length > 2 || to < from)
                            throw new FormatException($"Bereich „{part}“ ungültig");
                    }
                    else if (part.StartsWith("satz=", StringComparison.Ordinal))
                    {
                        if (HokFieldMap.Map(block) is not { RecordLength: > 0 })
                            throw new FormatException($"Block „{block}“ hat keine Sätze");
                        records = [.. part[5..].Split(',').Select(Number)];
                    }
                    else
                        throw new FormatException($"„{part}“ unverständlich");
                }
                list.Add(new HokTolerance(block, from, to, records, reason));
            }
            catch (FormatException ex)
            {
                throw new FormatException($"Toleranzdatei Zeile {number}: {ex.Message}.");
            }
        }
        return list;
    }

    private static int Number(string text) =>
        text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? int.Parse(text.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
}
