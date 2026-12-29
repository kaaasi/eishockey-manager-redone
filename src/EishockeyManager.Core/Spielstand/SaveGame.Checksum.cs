using System.Security.Cryptography;
using System.Text.Json;

namespace EishockeyManager.Core;

public static partial class SaveGame
{
    private const string ChecksumName = "pruefsumme";
    private const int ChecksumLength = 2 * SHA256.HashSizeInBytes;

    /// <summary>Kopf eines Spielstands: Kennung passt, Schemanummer (<c>null</c> = keine gültige) und Ort der Prüfsumme (0 = fehlt).</summary>
    private readonly record struct Header(bool Known, int? Schema, int ChecksumStart);

    /// <summary>
    /// Liest nur den Kopf. [REMAKE] Ein Fehler im Text beendet die Suche ohne Meldung: Bei einer abgeschnittenen Datei sind Kennung und
    /// Schema schon gelesen, sie gilt dann als beschädigt und nicht als fremd.
    /// </summary>
    private static Header ReadHeader(ReadOnlySpan<byte> data)
    {
        var header = new Header();
        var schemaSeen = false;
        try
        {
            var json = new Utf8JsonReader(data, new JsonReaderOptions { MaxDepth = MaxDepth });
            if (!json.Read() || json.TokenType != JsonTokenType.StartObject)
                return header;
            while (!(header.Known && schemaSeen && header.ChecksumStart > 0) && json.Read() && json.TokenType == JsonTokenType.PropertyName)
            {
                var name = json.GetString();
                json.Read();
                if (name == "kennung")
                {
                    if (json.TokenType != JsonTokenType.String || json.GetString() != Identifier)
                        return new Header();
                    header = header with { Known = true };
                }
                else if (name == "schema" && !schemaSeen)
                {
                    schemaSeen = true;
                    header = header with { Schema = json.TokenType == JsonTokenType.Number && json.TryGetInt32(out var schema) ? schema : null };
                }
                else if (name == ChecksumName && json.TokenType == JsonTokenType.String && json.ValueSpan.Length == ChecksumLength)
                    header = header with { ChecksumStart = (int)json.TokenStartIndex + 1 };
                json.Skip();
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            // Der bis hier gelesene Kopf gilt.
        }
        return header;
    }

    /// <summary>Prüfsumme (SHA-256, Hexziffern) über alle Bytes der Datei außer ihren eigenen Ziffern.</summary>
    private static byte[] Checksum(ReadOnlySpan<byte> data, int start)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(data[..start]);
        hash.AppendData(data[(start + ChecksumLength)..]);
        return System.Text.Encoding.ASCII.GetBytes(Convert.ToHexString(hash.GetHashAndReset()));
    }

    /// <summary>
    /// Trägt die Prüfsumme an ihrem Platz ein: beim Sichern und in Tests, die den Inhalt eines Spielstands absichtlich ändern. Ohne
    /// Platz für die Prüfsumme bleibt die Datei, wie sie ist.
    /// </summary>
    internal static void Seal(Span<byte> data)
    {
        if (ReadHeader(data).ChecksumStart is > 0 and var start)
            Checksum(data, start).CopyTo(data[start..]);
    }
}
