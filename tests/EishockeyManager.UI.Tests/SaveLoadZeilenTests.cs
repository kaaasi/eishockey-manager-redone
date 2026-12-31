using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Laden/Sichern: Klickfläche der Dateiliste und Farben der Einträge (em.exe 0x5DBE5).</summary>
public sealed class SaveLoadZeilenTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-zeilen-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private (ScreenDriver Driver, SaveLoadScreen Screen) Open(int saves)
    {
        Directory.CreateDirectory(_directory);
        for (var i = 0; i < saves; i++)
            File.WriteAllText(Path.Combine(_directory, $"S{i:00}.ems"), "");
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        d.StartNewGame();
        d.OpenTile("Laden");
        return (d, Assert.IsType<SaveLoadScreen>(d.Host.Current));
    }

    /// <summary>Datei, die das Original an dieser Stelle wählt: x 43 bis 265, y 54 bis 165, Zeile (y − 54) / 7, Spaltengrenzen 122 und 202.</summary>
    private static string? Expected(int x, int y, IReadOnlyList<SaveEntry> entries)
    {
        if (x is <= 42 or >= 266 || y is <= 53 or >= 166)
            return null;
        var index = (x <= 122 ? 0 : x <= 202 ? 16 : 32) + (y - 54) / 7;
        return index < entries.Count ? entries[index].FileName : null;
    }

    /// <summary>Marker und Klick benutzen dieselbe Zeile auf der ganzen Breite (0x5E221–0x5E269, 0x5E5AB–0x5E5E8).</summary>
    [GameDataFact]
    public void Klick_WaehltDieMarkierteZeile()
    {
        var (d, screen) = Open(43); // mit „.“ und „..“ 45 Einträge, die letzten drei Zeilen bleiben leer
        var differences = new List<string>();
        foreach (var x in new[] { 42, 43, 60, 118, 122, 123, 160, 202, 203, 265, 266 })
            for (var y = 52; y < 168; y++)
            {
                var expected = Expected(x, y, screen.Entries);
                if (expected is "." or "..")
                    continue;
                d.Click(100, 198); // Namenszeile: keine Auswahl
                d.Click(x, y);
                if (screen.SelectedFileName != expected)
                    differences.Add($"({x} | {y}) {screen.SelectedFileName} statt {expected}");
                Assert.Same(screen, d.Host.Current);
            }
        Assert.True(differences.Count == 0, $"{differences.Count}: {string.Join(", ", differences.Take(10))}");
    }

    /// <summary>Der Rechtsklick gilt derselben Zeile: Er zeigt den markierten Spielstand und bricht nur neben der Liste und auf leeren Zeilen ab.</summary>
    [GameDataTheory]
    [InlineData(60, 75, "S01")]
    [InlineData(122, 82, "S02")]
    [InlineData(123, 54, "S14")]
    [InlineData(265, 54, "S30")]
    [InlineData(230, 160, null)]
    [InlineData(266, 54, null)]
    public void Rechtsklick_GiltDerMarkiertenZeile(int x, int y, string? file)
    {
        var (d, screen) = Open(40);
        foreach (var path in Directory.GetFiles(_directory))
            File.WriteAllBytes(path, Core.SaveGame.Save(d.Host.View.Game));
        d.RightClick(x, y);
        Assert.Equal(file is not null, d.Host.Current == screen);
        if (file is not null)
            Assert.EndsWith(file + ".EMS", screen.InfoLines[0]);
    }

    /// <summary>
    /// Verzeichnisse Farbe 6 (0x5E0E1), Spielstände 24, andere Dateien 1 (0x5E151–0x5E194). [REMAKE] Die gewählte Datei ist weiß.
    /// </summary>
    [GameDataFact]
    public void Farben_JeArtDesEintrags()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "KB"));
        File.WriteAllText(Path.Combine(_directory, "INFOFILE"), "");
        var (d, screen) = Open(2);
        d.Move(1, 1);
        byte[] Colors(string name)
        {
            var row = screen.Entries.ToList().FindIndex(e => e.FileName == name);
            return [.. (from y in Enumerable.Range(56 + 7 * row, 5) from x in Enumerable.Range(48, 70) select d.Surface.Pixels[y * Surface.Width + x])
                .Distinct().Where(c => c != 4).Order()];
        }
        Assert.Equal([6], Colors("KB"));
        Assert.Equal([1], Colors("INFOFILE"));
        Assert.Equal([24], Colors("S00.ems"));
        d.Click(60, 56 + 7 * screen.Entries.ToList().FindIndex(e => e.FileName == "S01.ems"));
        d.Move(1, 1);
        Assert.Equal([7], Colors("S01.ems"));
        Assert.Equal([24], Colors("S00.ems"));
    }
}
