using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Statistics;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Stärken-Ansicht bei Gleichstand nach dem HOK-Import von FILE85. [ORIGINAL] em.exe Datei 0x51429–0x515A1: Liste in der
/// Satzfolge der Liga, dann Tauschsortierung nach der Summe (nicht stabil).
/// </summary>
public class StrengthFile85Tests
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
    /// Regressionstest: Oberliga mit ESC WOLFSBURG und EC KASSEL bei Summe 45/45 – das Original (`pixel_staerken_oberliga`) zeigt
    /// Wolfsburg vorn, das Remake zeigte Kassel vorn (stabil nach Vereinsindex).
    /// </summary>
    [GameDataFact]
    public void File85_Oberliga_TieOrderAsInOriginal()
    {
        var d = FlowTests.CreateDriver();
        var result = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("FILE85.HOK")), ClubDatabase.Load(TestGameData.Load()), 1);
        d.Host.Game = result.Game ?? throw new InvalidOperationException(result.Error);
        var screen = new StrengthScreen(d.Host, new MainMenuScreen(d.Host), League.Oberliga);
        var names = screen.Rows.Select(r => r.Club.Name).ToList();
        var wolfsburg = names.IndexOf("ESC WOLFSBURG");
        var kassel = names.IndexOf("EC KASSEL");
        Assert.Equal(screen.Rows[wolfsburg].Sum, screen.Rows[kassel].Sum);
        Assert.True(wolfsburg < kassel, string.Join(", ", names));
    }
}
