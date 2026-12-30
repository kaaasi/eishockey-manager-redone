using System.Text;

namespace EishockeyManager.Core;

/// <summary>Ein Eintrag der Bestenliste (58 Byte in der Datei <c>high\h.&lt;Schlüssel&gt;</c>).</summary>
/// <param name="Name">Name des Managers (Platz 26 Byte, mit 0 abgeschlossen).</param>
/// <param name="Club">Name des Vereins (Platz 23 Byte).</param>
/// <param name="TitlesA">Meisterschaften (erste Zahl im Bild „(X/X/X)“).</param>
/// <param name="TitlesB">Pokalsiege (zweite Zahl).</param>
/// <param name="TitlesC">Europapokalsiege (dritte Zahl).</param>
/// <param name="Score">Punkte (16 Bit mit Vorzeichen); 0 = leerer Platz.</param>
/// <param name="Stamp">Kennung der Sitzung, in der der Eintrag geschrieben wurde (32 Bit).</param>
public readonly record struct HighscoreEntry(string Name, string Club, byte TitlesA, byte TitlesB, byte TitlesC, short Score, uint Stamp)
{
    public const int Size = 58;
    public const int NameLength = 26;
    public const int ClubLength = 23;

    public static HighscoreEntry Empty => new("", "", 0, 0, 0, 0, 0);

    public bool IsEmpty => Score == 0;

    /// <summary>Titel in der Reihenfolge der Anzeige „(Meister/Pokal/Europa)“.</summary>
    public string TitleText => $"({TitlesA}/{TitlesB}/{TitlesC})";

    public static HighscoreEntry Read(ReadOnlySpan<byte> data) => new(
        ReadText(data[..NameLength]),
        ReadText(data.Slice(NameLength, ClubLength)),
        data[49], data[50], data[51],
        BitConverter.ToInt16(data.Slice(52, 2)),
        BitConverter.ToUInt32(data.Slice(54, 4)));

    internal void Write(Span<byte> data)
    {
        data[..Size].Clear();
        WriteText(data[..NameLength], Name);
        WriteText(data.Slice(NameLength, ClubLength), Club);
        data[49] = TitlesA;
        data[50] = TitlesB;
        data[51] = TitlesC;
        BitConverter.TryWriteBytes(data.Slice(52, 2), Score);
        BitConverter.TryWriteBytes(data.Slice(54, 4), Stamp);
    }

    private static string ReadText(ReadOnlySpan<byte> field)
    {
        var end = field.IndexOf((byte)0);
        return Encoding.Latin1.GetString(end < 0 ? field : field[..end]);
    }

    private static void WriteText(Span<byte> field, string text)
    {
        var bytes = Encoding.Latin1.GetBytes(text);
        bytes.AsSpan(0, Math.Min(bytes.Length, field.Length - 1)).CopyTo(field);
    }
}

/// <summary>
/// Bestenliste („Highscore“): acht Einträge, absteigend nach Punkten, je Spielvorbereitung eine eigene Liste.
/// </summary>
/// <remarks>
/// [ORIGINAL] em.exe, Overlay-Funktionen Datei 0x5D04F (Punkte), 0x5D4C2 (Eintrag bauen), 0x5D617 (Datei laden/schreiben),
/// 0x5D73D (Einfügen und Sortieren), 0x5D90D (Bildschirm); Aufrufer 0x56647 (Saisonwechsel, je Manager, nur eintragen),
/// 0x5642E (Spielende: eintragen und zeigen) und die Kachel „Highscore“ (Datei 0x45773):
/// <list type="bullet">
/// <item>Datei <c>high\h.&lt;Schlüssel&gt;</c>, 464 Byte = 8 × 58: Name (26) | Verein (23) | Titel (3 × 1) | Punkte (16 Bit) | Kennung (32 Bit).
///   Gibt es sie nicht, ist die Liste leer (alles 0).</item>
/// <item>Einfügen (<see cref="Insert"/>): Gibt es schon einen Eintrag mit gleichem Namen <b>und</b> Verein, ersetzt der neue ihn
///   an derselben Stelle – aber nur, wenn überhaupt ein Platz mit weniger Punkten vorhanden ist (Eigenheit des Originals: ein
///   schlechterer neuer Wert überschreibt den besseren). Sonst rutschen die Einträge ab dem ersten Platz mit weniger Punkten
///   nach unten (der letzte fällt heraus). Danach sortiert ein Austausch-Sortieren (absteigend nach Punkten).</item>
/// </list>
/// </remarks>
public sealed class HighscoreTable
{
    public const int Length = 8;
    public const int FileLength = Length * HighscoreEntry.Size;

    private readonly HighscoreEntry[] _entries = new HighscoreEntry[Length];

    public HighscoreTable()
    {
        Array.Fill(_entries, HighscoreEntry.Empty);
    }

    public IReadOnlyList<HighscoreEntry> Entries => _entries;

    /// <summary>Liest eine Datei von 464 Byte; andere Längen ergeben eine leere Liste.</summary>
    public static HighscoreTable Parse(ReadOnlySpan<byte> data)
    {
        var table = new HighscoreTable();
        if (data.Length != FileLength)
            return table;
        for (var i = 0; i < Length; i++)
            table._entries[i] = HighscoreEntry.Read(data.Slice(i * HighscoreEntry.Size, HighscoreEntry.Size));
        return table;
    }

    public byte[] ToBytes()
    {
        var data = new byte[FileLength];
        for (var i = 0; i < Length; i++)
            _entries[i].Write(data.AsSpan(i * HighscoreEntry.Size, HighscoreEntry.Size));
        return data;
    }

    /// <summary>[ORIGINAL] Datei 0x5D73D; siehe Klassenbeschreibung.</summary>
    public void Insert(HighscoreEntry entry)
    {
        var same = -1;
        for (var i = 0; i < Length; i++)
            if (_entries[i].Name == entry.Name && _entries[i].Club == entry.Club)
            {
                same = i;
                break;
            }

        var slot = -1;
        for (var i = 0; i < Length; i++)
            if (_entries[i].Score < entry.Score)
            {
                slot = i;
                break;
            }
        if (slot >= 0)
        {
            if (same >= 0)
                slot = same;
            else
                for (var k = Length - 1; k > slot; k--)
                    _entries[k] = _entries[k - 1];
            _entries[slot] = entry;
        }

        for (var i = 0; i < Length - 1; i++)
            for (var j = i + 1; j < Length; j++)
                if (_entries[i].Score < _entries[j].Score)
                    (_entries[i], _entries[j]) = (_entries[j], _entries[i]);
    }
}
