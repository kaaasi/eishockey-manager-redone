using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Statistics;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// H-D17 – „Stärken Länderteams“ mit Bundestrainer (Handbuch S. 39). [ORIGINAL] em.exe 0x51206 (Datei 0x515CD–0x51607): Zeile gelb
/// (0x18), wenn das Vereinsfeld (DGROUP 0x966F + 0x1AF · j) eines Managersatzes j &lt; Managerzahl oder des Satzes 5 (Bundestrainer)
/// das Team der Zeile ist; Satz 5 trägt im Amt Deutschland, sonst 0xFD (Datei 0x5580E). DOSBox-Beleg FILE80 (WM-Modus): „7.
/// DEUTSCHLAND“ gelb (<c>dreste_f80_staerken_wm.png</c> im Referenz-Repo).
/// </summary>
public class StrengthNationalCoachTests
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

    private static HashSet<byte> RowColors(Surface s, int row)
    {
        var colors = new HashSet<byte>();
        var baseline = StrengthScreen.FirstBaseline + StrengthScreen.RowPitch * row;
        for (var y = baseline - 5; y <= baseline; y++)
            for (var x = StrengthScreen.NameX; x < StrengthScreen.NameX + 90; x++)
                colors.Add(s.Pixels[y * 320 + x]);
        return colors;
    }

    [GameDataFact]
    public void File80_NationalCoach_GermanyYellow()
    {
        var d = FlowTests.CreateDriver();
        var result = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("FILE80.HOK")), ClubDatabase.Load(TestGameData.Load()), 1);
        var game = result.Game ?? throw new InvalidOperationException(result.Error);
        Assert.NotNull(game.National.NationalCoach);
        d.Host.Start(game);
        var screen = new StrengthScreen(d.Host, new MainMenuScreen(d.Host), null);
        d.Host.Show(screen);
        d.Move(300, 235);

        var rows = screen.Rows;
        var germany = rows.ToList().FindIndex(r => r.Club.Index == NationalTeams.Germany);
        Assert.True(germany >= 0);
        Assert.Contains(Colors.Yellow, RowColors(d.Surface, germany));
        for (var n = 0; n < rows.Count; n++)
            if (n != germany)
                Assert.DoesNotContain(Colors.Yellow, RowColors(d.Surface, n));
    }
}
