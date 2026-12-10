using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// H-C1 – Farbe der Kreditkästen im Finanzbildschirm (Handbuch S. 19). [ORIGINAL] em.exe 0x57CFB (Datei 0x57E1A–0x57E68): Betrag
/// und Monatszins je Kasten in 0x1E − 14 · (Wert &lt; 0) − 18 · (Wert &gt; 0), also 16 bei Schuld, 12 bei Guthaben, sonst 30
/// (dieselbe Regel wie die Übersicht rechts). DOSBox-Beleg FILE08: Bank „−701.000 DM“ und „−28.040 DM/M.“ rot
/// (<c>dreste_f08_finanzen.png</c> im Referenz-Repo).
/// </summary>
public class FinanceLoanColorTests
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

    [GameDataFact]
    public void File08_BankDebt_DrawnRed()
    {
        var d = FlowTests.CreateDriver();
        var result = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("FILE08.HOK")), ClubDatabase.Load(TestGameData.Load()), 1);
        var game = result.Game ?? throw new InvalidOperationException(result.Error);
        d.Host.Game = game;
        Assert.True(game.Finance(game.ActiveManager).Bank.Balance < 0);
        Assert.True(game.Finance(game.ActiveManager).Bank.MonthlyInterest < 0);
        d.Host.Show(new FinanceScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Move(160, 230);

        // Kasten 0 (Bank): beide Zeilen der Beschriftung, Grundlinien 62 und 70.
        foreach (var (top, bottom) in new[] { (57, 63), (65, 71) })
        {
            var colors = new HashSet<byte>();
            for (var y = top; y < bottom; y++)
                for (var x = 30; x < 120; x++)
                    colors.Add(d.Surface.Pixels[y * 320 + x]);
            Assert.Contains(FinanceScreen.SummaryValueColor(-1), colors);
            Assert.DoesNotContain((byte)212, colors);
        }
    }

    [Theory]
    [InlineData(-1, 16)]
    [InlineData(0, 30)]
    [InlineData(1, 12)]
    public void ValueColor_BySign(long amount, byte color) => Assert.Equal(color, FinanceScreen.SummaryValueColor(amount));
}
