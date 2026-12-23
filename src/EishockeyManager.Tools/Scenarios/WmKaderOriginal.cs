using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// „Spieler in WM-Kader“ zu Originalständen, alle Seiten der Liste – Vergleich mit den DOSBox-Bildern des Referenz-Repos:
/// <c>bilder/file11_15 … _26_wmkader_vorher_s01 … s12.png</c> (FILE11, vor „auto“), <c>bilder/file18_01 … _12_wmkader_auto_s01 … s12.png</c>
/// (FILE18, WM-Kader nach „auto“) und <c>verlauf/file80-weltkugel/zweite-saison/auto/wmkader_vorher.png</c>, <c>wmkader_auto.png</c> (TAG07).
/// </summary>
internal static class WmKaderOriginal
{
    [Scenario("wm-kader-original")]
    private static void Lists(ScreenDriver d)
    {
        var source = HokImportAblauf.SaveGamesFolder(d.Host.Assets.Game);
        var directory = Path.Combine(Path.GetTempPath(), "em-wm-kader-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var context = SaveContext.For(d.Host);
            context.Directory = directory;
            context.AutoSaveOverride = false;
            foreach (var (name, file) in new[] { ("FILE11", "FILE11.HOK"), ("FILE18", "FILE18.HOK"), ("TAG07", "verlauf/file80-weltkugel/TAG07.HOK") })
            {
                File.Copy(Path.Combine(source, file), Path.Combine(directory, name + ".HOK"));
                var title = new TitleScreen(d.Host);
                d.Host.Show(title);
                d.Host.Show(new SaveLoadScreen(d.Host, title, SaveLoadMode.Load));
                d.Type(name.ToLowerInvariant());
                d.Press(Key.Enter);
                var screen = new NationalSquadScreen(d.Host, d.Host.Current!);
                d.Host.Show(screen);
                d.Move(319, 239);
                if (name == "TAG07")
                {
                    d.Save("tag07_vorher");
                    d.Click(NationalSquadScreen.ButtonRect(1).X + 5, NationalSquadScreen.ButtonRect(1).Y + 5);
                    d.Move(319, 239);
                    d.Save("tag07_auto");
                    continue;
                }
                for (var page = 1; page <= 12; page++)
                {
                    d.Save($"{name.ToLowerInvariant()}_s{page:00}");
                    d.Click(NationalSquadScreen.ButtonRect(2).X + 5, NationalSquadScreen.ButtonRect(2).Y + 5);
                    d.Move(319, 239);
                }
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
