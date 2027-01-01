using System.Buffers.Binary;
using System.Globalization;

namespace EishockeyManager.Formats;

/// <summary>Ergebnis von <see cref="GameFolderCheck.Inspect"/>; Namen wie <c>em.exe</c> oder <c>kb\197.vga</c>.</summary>
/// <param name="Missing">Dateien, die fehlen und ohne die das Spiel nicht läuft.</param>
/// <param name="Damaged">Vorhandene Dateien, die sich nicht lesen lassen oder deren Inhalt abgeschnitten ist.</param>
public sealed record GameFolderReport(IReadOnlyList<string> Missing, IReadOnlyList<string> Damaged)
{
    private const int ShownNames = 3;

    public bool IsComplete => Missing.Count == 0 && Damaged.Count == 0;

    /// <summary>Verständliche Meldung, was fehlt; "" bei vollständigem Ordner. Die Namen stehen vorn, weil lange Meldungen hinten gekürzt werden.</summary>
    public string Describe(string folder)
    {
        if (IsComplete)
            return "";
        var parts = new List<string>();
        if (Missing.Count > 0)
            parts.Add((Missing.Count == 1 ? "Es fehlt eine Originaldatei: " : $"Es fehlen {Missing.Count} Originaldateien: ") + Names(Missing) + ".");
        if (Damaged.Count > 0)
            parts.Add("Beschädigt oder unvollständig: " + Names(Damaged) + ".");
        parts.Add($"Bitte die DOS-Version noch einmal vollständig kopieren. Ordner: '{folder}'.");
        return string.Join(" ", parts);
    }

    private static string Names(IReadOnlyList<string> names) =>
        string.Join(", ", names.Take(ShownNames)) + (names.Count > ShownNames ? $" und {names.Count - ShownNames} weitere" : "");
}

/// <summary>
/// Prüft vor dem Start, ob der Spielordner alles enthält, woran das Spiel sonst mitten im Betrieb abstürzte: Die Oberfläche lädt Bilder,
/// Datenbank und Torszenen erst, wenn sie gebraucht werden. Jede Datei wird mit ihrem Lader gelesen, damit auch leere und abgeschnittene
/// Dateien auffallen; Prüfsummen gibt es nicht, andere Ausgaben der DOS-Version bleiben zulässig.
/// [REMAKE] Das Original meldet fehlende Dateien beim Laden („DISK-Error“).
/// </summary>
/// <remarks>
/// Verzichtbar und nur geprüft, wenn vorhanden: Standardpalette (ohne sie Graustufen), Klänge und Musik (stumm), Ordner <c>tore</c> samt
/// den Grafiken der Eisfläche (keine Torszenen). <c>infofile</c>, <c>high</c> und <c>tore\anzahl</c> braucht das Spiel nicht.
/// </remarks>
public static class GameFolderCheck
{
    public const string ExeName = "em.exe";

    /// <summary>Vereinsdatenbank (<see cref="ClubDatabase"/>).</summary>
    public const int DatabaseGraphic = 23;

    /// <summary>Standardpalette (<see cref="GameData.LoadDefaultPalette"/>).</summary>
    public const int PaletteGraphic = 21;

    /// <summary>Musik (CMF).</summary>
    public const int MusicGraphic = 248;

    /// <summary>Bilder der Bildschirme: Bausteine, Hintergründe, Vereinslogos und Flaggen (80–143), Spielstart, Bestenliste, Titel.</summary>
    public static IReadOnlyList<int> Images { get; } =
        [.. Enumerable.Range(0, 17), 19, 20, 22, 24, 25, 33, 36, 38, .. Enumerable.Range(80, 64), 150, 151, 152, 195, 197];

    /// <summary>Klänge (VOC).</summary>
    public static IReadOnlyList<int> Sounds { get; } = [237, 238, 239, 240, 241];

    /// <summary>Kacheln der Eisfläche (<see cref="RinkTileSet"/>).</summary>
    public static IReadOnlyList<int> SceneTiles { get; } = [231, 232];

    /// <summary>Figuren der Torszenen (<see cref="SpriteSheet"/>).</summary>
    public static IReadOnlyList<int> SceneFigures { get; } = [233, 234, 235];

    /// <summary>Kachelkarten der fünf Hallenstufen (<see cref="GoalSceneRink.MapGraphic"/>).</summary>
    public static IReadOnlyList<int> SceneMaps { get; } = [236, 242, 243, 244, 245];

    /// <summary>
    /// Torszenen, die der Spielkern wählen kann: normale Szenen 2–11 je Seite (<c>h</c>, <c>a</c>) und Ausgang (<c>t</c>, <c>v</c>), dazu
    /// Szene 2 als Penalty (<c>e</c>) und mit sechs Feldspielern (<c>j</c>).
    /// </summary>
    public static IReadOnlyList<string> Scenes { get; } =
    [
        .. from side in "ha" from result in "tv" from n in Enumerable.Range(2, 10) select $"{n}.{side}{result}",
        .. from side in "ha" from result in "tv" from kind in "ej" select $"2.{side}{result}{kind}",
    ];

    /// <summary>Meldung zu einem unvollständigen Spielordner, null bei vollständigem Ordner (für <see cref="GameData.TryLocate"/>).</summary>
    public static string? Problem(string folder) => Inspect(folder) is { IsComplete: false } report ? report.Describe(folder) : null;

    public static GameFolderReport Inspect(string folder)
    {
        var missing = new List<string>();
        var damaged = new List<string>();
        var root = Entries(folder);
        var graphics = Entries(root.GetValueOrDefault("kb"));
        var scenes = Entries(root.GetValueOrDefault("tore"));

        Check(root, ExeName, "", true, CheckExe);
        Graphic(DatabaseGraphic, true, data => ClubDatabase.Parse(data));
        foreach (var number in Images)
            Graphic(number, true, data => VgaImage.Parse(data));
        Graphic(PaletteGraphic, false, CheckPalette);
        foreach (var number in Sounds)
            Graphic(number, false, data => VocFile.Parse(data).Decode());
        Graphic(MusicGraphic, false, data => CmfFile.Parse(data));

        // Ohne den Ordner tore zeigt das Spiel keine Torszenen; gibt es ihn, liest es jede gewählte Szene.
        if (root.TryGetValue("tore", out var sceneFolder) && Directory.Exists(sceneFolder))
        {
            var tiles = new Dictionary<int, int>();
            foreach (var number in SceneTiles)
                Graphic(number, true, data => tiles[number] = new RinkTileSet(PackedData.Decode(data)).Count);
            foreach (var number in SceneFigures)
                Graphic(number, true, data => CheckFigures(number, new SpriteSheet(PackedData.Decode(data))));
            foreach (var number in SceneMaps)
                Graphic(number, true, data => CheckMap(data, tiles));
            Graphic(GoalSceneRink.HeaderGraphic, true, data => GoalSceneRink.DecodeHeader(data));
            Graphic(GoalSceneRink.PaletteGraphic, true, CheckPalette);
            foreach (var scene in Scenes)
                Check(scenes, scene, "tore\\", true, data => GoalScene.Parse(data));
        }
        return new GameFolderReport(missing, damaged);

        // Karte und Kacheln gehören zusammen: Fehlt eine Kachel, liegt es an der Kacheldatei, wenn sie nicht voll ist, sonst an der Karte.
        void CheckMap(byte[] data, Dictionary<int, int> tiles)
        {
            RinkMap.Parse(data);
            if (tiles.Count < SceneTiles.Count || GoalSceneRink.FindMissingTile(data, tiles[SceneTiles[0]], tiles[SceneTiles[1]]) is not { } tile)
                return;
            var source = SceneTiles[tile < GoalSceneRink.TilesPerGraphic ? 0 : 1];
            if (tiles[source] >= GoalSceneRink.TilesPerGraphic)
                throw new InvalidDataException($"Kachel {tile} fehlt.");
            var name = $"kb\\{source}.vga";
            if (!damaged.Contains(name))
                damaged.Add(name);
        }

        void Graphic(int number, bool required, Action<byte[]> parse) =>
            Check(graphics, number.ToString(CultureInfo.InvariantCulture) + ".vga", "kb\\", required, parse);

        void Check(Dictionary<string, string> entries, string name, string prefix, bool required, Action<byte[]> parse)
        {
            if (!entries.TryGetValue(name, out var path))
            {
                if (required)
                    missing.Add(prefix + name);
                return;
            }
            try
            {
                parse(File.ReadAllBytes(path));
            }
            catch (Exception) // jeder Fehler des Laders beendete sonst das laufende Spiel
            {
                damaged.Add(prefix + name);
            }
        }
    }

    /// <summary>
    /// Einträge eines Ordners ohne Unterschied der Schreibweise, in einem Durchgang gelesen. Bei mehreren Schreibweisen gewinnt dieselbe wie in
    /// <see cref="GameFolderSearch.Resolve"/>: die kleingeschriebene, sonst die erste.
    /// </summary>
    private static Dictionary<string, string> Entries(string? directory)
    {
        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (directory is null || !Directory.Exists(directory))
            return entries;
        try
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(directory).Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileName(path);
                if (name == name.ToLowerInvariant())
                    entries[name] = path;
                else
                    entries.TryAdd(name, path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            entries.Clear(); // nicht lesbar: wie leer
        }
        return entries;
    }

    private static void CheckExe(byte[] exe)
    {
        if (exe.Length < ExpectedExeLength(exe))
            throw new InvalidDataException("em.exe ist abgeschnitten.");
        foreach (var kind in Enum.GetValues<FontKind>())
            BitmapFont.FromExe(exe, kind);
        GoalSceneFigures.BuiltInFromExe(exe);
    }

    /// <summary>
    /// Mindestlänge laut Dateikopf: Ladebild (Seiten zu 512 Byte, letzte Seite) und, wenn dahinter die Kennung <c>FBOV</c> der Overlays steht,
    /// 16 Byte Kopf und die dort genannte Länge. Kürzere Dateien liefen auch unter DOS nicht; längere bleiben zulässig.
    /// </summary>
    private static long ExpectedExeLength(ReadOnlySpan<byte> exe)
    {
        if (exe.Length < 0x20)
            return 0x20;
        var lastPage = BinaryPrimitives.ReadUInt16LittleEndian(exe[2..]);
        var image = BinaryPrimitives.ReadUInt16LittleEndian(exe[4..]) * 512 - (lastPage == 0 ? 0 : 512 - lastPage);
        if (image < 0 || exe.Length < image + 8 || !exe[image..].StartsWith("FBOV"u8))
            return image;
        return image + 16L + BinaryPrimitives.ReadUInt32LittleEndian(exe[(image + 4)..]);
    }

    /// <summary>Die Torszene greift ohne Nachsehen auf jede Figur zu, die zu dieser Tafel gehört.</summary>
    private static void CheckFigures(int graphic, SpriteSheet sheet)
    {
        for (var figure = 0; figure <= GoalSceneFigures.MaxFigure; figure++)
            if (GoalSceneFigures.Resolve(figure) is { } source && source.Graphic == graphic && source.Index >= sheet.Count)
                throw new InvalidDataException($"Figur {figure} fehlt.");
    }

    private static void CheckPalette(byte[] data)
    {
        if (data.Length < Palette.StoredLength)
            throw new InvalidDataException("Palette ist abgeschnitten.");
    }
}
