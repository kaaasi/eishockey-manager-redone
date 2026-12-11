using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Statistics;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „Ewige Tabelle“ nach dem HOK-Import von FILE85 gegen das Originalbild `pixel_frueher` (Referenz-Repo). [ORIGINAL] em.exe Datei
/// 0x2E356: Liste aus dem Zwischenbild ab (0 | 2) (Datei 0x2EAC4–0x2EAF0), Bilanzwerte in Farbe 24, Paare bei x = 110 + 52 Spalte,
/// Einzelwerte bei x = 120 + 52 Spalte (Datei 0x2E950–0x2E98A).
/// </summary>
public class EternalTableFile85Tests
{
    private static string OriginalSave(string name)
    {
        var folder = Environment.GetEnvironmentVariable("EM_SAVEGAMES");
        if (string.IsNullOrEmpty(folder))
        {
            var root = TestGameData.Load().RootDirectory;
            var real = Directory.ResolveLinkTarget(root.TrimEnd('/', '\\'), true)?.FullName ?? root;
            folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(real).TrimEnd('/', '\\'))!, "spielstaende");
        }
        return Path.Combine(folder, name);
    }

    /// <summary>
    /// Regressionstest: Die Liste stand 2 Pixel zu weit links (Ausschnitt ab x = 2), die Bilanzwerte in Farbe 30 und die
    /// Einzelwerte (SIEGE, NIEDERLAGEN, UNENTSCH.) 10 Pixel zu weit links. Original FILE85: erste Zeile „1. ESV KAUFBEUREN“ ab
    /// x = 72, Zeile SIEGE „35 … 20 … 15“ zwischen x = 130 und 242.
    /// </summary>
    [GameDataFact]
    public void File85_ListAndBalance_PlacedAsInOriginal()
    {
        var d = FlowTests.CreateDriver();
        var result = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("FILE85.HOK")), ClubDatabase.Load(TestGameData.Load()), 1);
        d.Host.Game = result.Game ?? throw new InvalidOperationException(result.Error);
        d.Host.Show(new EternalTableScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Move(5, 5);
        var pixels = d.Surface.Pixels;
        var background = pixels[70 * 320 + 60];

        int Left(int x0, int x1, int y0, int y1)
        {
            for (var x = x0; x < x1; x++)
                for (var y = y0; y < y1; y++)
                    if (pixels[y * 320 + x] != background)
                        return x;
            return -1;
        }

        Assert.Equal(72, Left(57, 257, 58, 64));
        Assert.Equal(130, Left(108, 250, 200, 207));
        var colors = new HashSet<byte>();
        for (var y = 186; y < 221; y++)
            for (var x = 113; x < 257; x++)
                if (pixels[y * 320 + x] != background)
                    colors.Add(pixels[y * 320 + x]);
        Assert.Equal([Colors.Yellow], colors);
    }
}
