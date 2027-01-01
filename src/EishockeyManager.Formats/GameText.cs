using System.Globalization;
using System.Text;

namespace EishockeyManager.Formats;

/// <summary>
/// Zeichensatz des Spiels. Die Bitmapfonts kennen nur 0x20–0x7F; die deutschen Umlaute liegen auf
/// <c>[ \ ] { | } ~</c> = Ä Ö Ü ä ö ü ß. In der Datenbank kommen vereinzelt auch CP437-Umlaute vor.
/// </summary>
public static class GameText
{
    private static readonly Dictionary<byte, char> SpecialToChar = new()
    {
        [(byte)'['] = 'Ä', [(byte)'\\'] = 'Ö', [(byte)']'] = 'Ü',
        [(byte)'{'] = 'ä', [(byte)'|'] = 'ö', [(byte)'}'] = 'ü', [(byte)'~'] = 'ß',
        // CP437
        [0x8E] = 'Ä', [0x99] = 'Ö', [0x9A] = 'Ü', [0x84] = 'ä', [0x94] = 'ö', [0x81] = 'ü', [0xE1] = 'ß',
        [0x82] = 'é', [0x8A] = 'è', [0x85] = 'à', [0x87] = 'ç', [0x83] = 'â', [0x88] = 'ê',
    };

    private static readonly Dictionary<char, byte> CharToSpecial = new()
    {
        ['Ä'] = (byte)'[', ['Ö'] = (byte)'\\', ['Ü'] = (byte)']',
        ['ä'] = (byte)'{', ['ö'] = (byte)'|', ['ü'] = (byte)'}', ['ß'] = (byte)'~',
    };

    /// <summary>Dekodiert einen nullterminierten Text aus den Spieldaten.</summary>
    public static string Decode(ReadOnlySpan<byte> bytes)
    {
        var end = bytes.IndexOf((byte)0);
        if (end >= 0)
            bytes = bytes[..end];

        var sb = new StringBuilder(bytes.Length);
        foreach (var b in bytes)
        {
            if (SpecialToChar.TryGetValue(b, out var c))
                sb.Append(c);
            else if (b is >= 0x20 and < 0x7F)
                sb.Append((char)b);
            else
                sb.Append('?');
        }
        return sb.ToString();
    }

    /// <summary>Kodiert Text für die Originalfonts; nicht darstellbare Zeichen werden ersetzt (é → e).</summary>
    public static byte[] Encode(string text)
    {
        var result = new List<byte>(text.Length);
        foreach (var ch in text)
            result.Add(Code(ch) ?? (byte)'?');
        return result.ToArray();
    }

    /// <summary>Hat der Spielzeichensatz das Zeichen, notfalls ohne Akzent (é → e)? Sonst zeichnen die Originalfonts „?“.</summary>
    public static bool CanEncode(char ch) => Code(ch) is not null;

    /// <summary>
    /// [REMAKE] Ersetzt Zeichen, die eine Schrift nicht hat, durch ähnliche, die sie hat (typografische Anführungszeichen, Gedankenstrich,
    /// Klammern). Für Meldungen, deren Wortlaut nicht feststeht, etwa Texte von Ausnahmen. Was kein Gegenstück hat, bleibt stehen.
    /// </summary>
    /// <param name="has">Zeichen der Schrift; null: Spielzeichensatz (<see cref="CanEncode"/>).</param>
    public static string Simplify(string text, Func<char, bool>? has = null)
    {
        has ??= CanEncode;
        return string.Concat(text.Select(ch => !has(ch) && Similar(ch) is { } similar && similar.All(has) ? similar : ch.ToString()));
    }

    private static string? Similar(char ch) => ch switch
    {
        '„' or '“' or '”' or '«' or '»' => "\"",
        '‚' or '‘' or '’' or '`' or '´' => "'",
        '–' or '—' or '−' or '~' => "-",
        '…' => "...",
        '×' => "x",
        '→' => "->",
        '€' => "EUR",
        '[' or '{' => "(",
        ']' or '}' => ")",
        '\\' or '|' => "/",
        '\n' or '\r' or '\t' or '\u00A0' => " ",
        _ => null,
    };

    /// <summary>Byte im Spielzeichensatz oder null, wenn er das Zeichen nicht hat.</summary>
    private static byte? Code(char ch)
    {
        if (CharToSpecial.TryGetValue(ch, out var special))
            return special;
        if (IsPlainAscii(ch))
            return (byte)ch;
        // Halbe Ersatzpaare (Emojis) und nicht belegte Codepunkte lassen sich nicht zerlegen, Normalize wirft dafür.
        if (char.GetUnicodeCategory(ch) is UnicodeCategory.Surrogate or UnicodeCategory.OtherNotAssigned or UnicodeCategory.PrivateUse)
            return null;
        var plain = ch.ToString().Normalize(NormalizationForm.FormD)[0];
        return IsPlainAscii(plain) ? (byte)plain : null;
    }

    /// <summary>ASCII-Zeichen, die im Spielzeichensatz unverändert darstellbar sind.</summary>
    private static bool IsPlainAscii(char ch) =>
        ch is >= ' ' and < '\u007F' && ch is not ('[' or '\\' or ']' or '{' or '|' or '}' or '~');
}
