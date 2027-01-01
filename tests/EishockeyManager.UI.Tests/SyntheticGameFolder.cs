using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Vollständiger Spielordner aus selbst erzeugten Dateien (einfarbige Bilder, leere Datenbank, Schriften aus gefüllten Rechtecken), keine
/// Originalinhalte. Die Nummern stehen hier unabhängig von <see cref="GameFolderCheck"/>.
/// </summary>
internal static class SyntheticGameFolder
{
    private const int HeaderLength = 0x20, Segment = HeaderLength + BitmapFont.GraphicsSegment * 16;

    public static readonly int[] Images =
        [.. Enumerable.Range(0, 17), 19, 20, 22, 24, 25, 33, 36, 38, .. Enumerable.Range(80, 64), 150, 151, 152, 195, 197];

    /// <summary>Länge von <see cref="Exe"/> ohne den Overlay-Teil.</summary>
    public const int ImageLength = Segment + 0x1000;

    public static string Create(string root, string kb = "kb")
    {
        var upper = kb == "KB";
        var graphics = Directory.CreateDirectory(Path.Combine(root, kb)).FullName;
        File.WriteAllBytes(Path.Combine(root, upper ? "EM.EXE" : "em.exe"), Exe());
        var image = new VgaImage(8, 8, new byte[64]).ToBytes();
        foreach (var number in Images)
            File.WriteAllBytes(Path.Combine(graphics, number + (upper ? ".VGA" : ".vga")), image);
        File.WriteAllBytes(Path.Combine(graphics, "23" + (upper ? ".VGA" : ".vga")), new byte[ClubDatabase.FileLength]);
        return root;
    }

    /// <summary>DOS-Programmdatei mit Schriften im Grafiksegment und 256 Byte Overlay hinter dem Ladebild.</summary>
    public static byte[] Exe()
    {
        const int overlay = 256, font = 0x800, glyph = 0x900;
        var exe = new byte[ImageLength + 16 + overlay];
        "MZ"u8.CopyTo(exe);
        Word(2, ImageLength % 512);
        Word(4, (ImageLength + 511) / 512);
        Word(8, HeaderLength / 16);
        foreach (var kind in Enum.GetValues<FontKind>())
            Word(Segment + BitmapFont.FontTableOffset + (int)kind * 2, font);
        Word(Segment + font, 0x7F0); // Name: leer
        Word(Segment + font + 2, 6);
        Word(Segment + font + 4, 5);
        for (var c = 0; c < BitmapFont.CharCount; c++)
            Word(Segment + font + 6 + c * 2, glyph);
        exe[Segment + glyph] = 4;
        exe.AsSpan(Segment + glyph + 1, 6).Fill(0xE0);
        "FBOV"u8.CopyTo(exe.AsSpan(ImageLength));
        BinaryPrimitives.WriteInt32LittleEndian(exe.AsSpan(ImageLength + 4), overlay);
        return exe;

        void Word(int at, int value) => BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan(at), (ushort)value);
    }
}
