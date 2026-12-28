using System.Security;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „.“, „..“ und Verzeichniswechsel im Laden/Sichern-Dialog ([ORIGINAL] em.exe Datei 0x5E59A–0x5E5DF, DOSBox-Bilder <c>pixel_laden</c> und
/// <c>pixel_sichern</c>). Alle Ordner sind synthetisch: <c>…/welt/spiel</c> ist der Spielstandordner.
/// </summary>
public sealed class SaveLoadDirectoryTests : IDisposable
{
    private readonly string _base = Path.Combine(Path.GetTempPath(), "em-verzeichnis-" + Guid.NewGuid().ToString("N"));

    private string World => Path.Combine(_base, "welt");
    private string Game => Path.Combine(World, "spiel");

    public SaveLoadDirectoryTests() => Directory.CreateDirectory(Game);

    public void Dispose()
    {
        if (Directory.Exists(_base))
            Directory.Delete(_base, recursive: true);
    }

    private ScreenDriver NewDriver(string? directory = null)
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = directory ?? Game;
        context.AutoSaveOverride = false;
        d.StartNewGame();
        return d;
    }

    private static SaveLoadScreen Open(ScreenDriver d, string tile)
    {
        d.OpenTile(tile);
        return Assert.IsType<SaveLoadScreen>(d.Host.Current);
    }

    private static Rect RectOf(SaveLoadScreen screen, string name)
    {
        var index = screen.Entries.ToList().FindIndex(e => e.FileName == name);
        Assert.True(index >= 0, $"{name} fehlt in der Liste.");
        return SaveLoadScreen.EntryRect(index / SaveLoadScreen.RowsPerColumn, index % SaveLoadScreen.RowsPerColumn);
    }

    private static void ClickEntry(ScreenDriver d, SaveLoadScreen screen, string name)
    {
        var r = RectOf(screen, name);
        d.Click(r.X + 3, r.Y + 3);
    }

    private static void SaveAs(ScreenDriver d, string name)
    {
        d.Type(name);
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    // ---- Liste und Pfade ---------------------------------------------------------------------------

    /// <summary>
    /// „.“ und „..“ stehen vor allem anderen; versteckte Einträge fehlen ([ORIGINAL] Suche mit Attribut 0x10, Datei 0x5DF2F). Unter Unix
    /// gelten Namen mit Punkt am Anfang als versteckt.
    /// </summary>
    [Fact]
    public void List_StartsWithDots_AndSkipsHiddenEntries()
    {
        Directory.CreateDirectory(Path.Combine(Game, "-VOR"));
        foreach (var hidden in new[] { ".ordner", ".datei" })
        {
            var path = Path.Combine(Game, hidden);
            if (hidden == ".ordner")
                Directory.CreateDirectory(path);
            else
                File.WriteAllBytes(path, []);
            if (OperatingSystem.IsWindows())
                File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.Hidden);
        }
        File.WriteAllBytes(Path.Combine(Game, "A.ems"), []);
        var list = SaveFiles.List(Game);
        Assert.Equal([".", "..", "-VOR", "A.ems"], list.Select(e => e.FileName));
        Assert.Equal([".", "..", "-VOR", "A.EMS"], list.Select(e => e.DisplayName));
        Assert.All(list.Take(3), e => Assert.Equal(SaveEntryKind.Directory, e.Kind));
    }

    [Fact]
    public void List_OfMissingDirectory_ShowsOnlyDots()
    {
        var missing = Path.Combine(Game, "FEHLT");
        Assert.Equal([".", ".."], SaveFiles.List(missing).Select(e => e.FileName));
        Assert.Null(SaveFiles.TryList(missing));
    }

    /// <summary>Verweigerte Rechte und Gerätefehler, sofort oder erst beim Lesen eines Eintrags, ergeben „nicht lesbar“ statt einer Ausnahme.</summary>
    [Fact]
    public void TryList_AccessErrors_ReturnNull()
    {
        static IEnumerable<string> Late(Exception e)
        {
            yield return "A";
            throw e;
        }
        foreach (var error in new Exception[] { new UnauthorizedAccessException(), new SecurityException(), new IOException(), new PathTooLongException() })
        {
            Assert.Null(SaveFiles.TryList(Game, _ => throw error, _ => []));
            Assert.Null(SaveFiles.TryList(Game, _ => Late(error), _ => []));
            Assert.Null(SaveFiles.TryList(Game, _ => [], _ => Late(error)));
        }
    }

    [Fact]
    public void PathOfDirectory_ResolvesDots_AndEndsAtRoot()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(Game))!;
        Assert.Equal(World, SaveFiles.PathOfDirectory(Game, ".."));
        Assert.Equal(World, SaveFiles.PathOfDirectory(Game + Path.DirectorySeparatorChar, "..")); // Trenner am Ende zählt nicht als Ebene
        Assert.Equal(Game, SaveFiles.PathOfDirectory(Game, "."));
        Assert.Equal(Game, SaveFiles.PathOfDirectory(World, "spiel"));
        Assert.Null(SaveFiles.PathOfDirectory(root, ".."));
        Assert.Equal(root, SaveFiles.PathOfDirectory(root, "."));
        var steps = 0;
        for (var path = Game; path is not null; path = SaveFiles.PathOfDirectory(path, ".."))
            Assert.True(++steps < 100, "Wurzel nicht erreicht");
    }

    // ---- Dialog --------------------------------------------------------------------------------------

    /// <summary>
    /// „.“ und „..“ in den ersten beiden Zeilen in Farbe 6 wie im DOSBox-Bild <c>pixel_laden</c>: die Punkte des Zeichensatzes liegen bei
    /// (48 | 60) und (48 | 67), (50 | 67).
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden")]
    [InlineData("Sichern")]
    public void Dots_AreDrawnInTheFirstTwoRows(string tile)
    {
        var d = NewDriver();
        Open(d, tile);
        d.Move(0, 239);
        var dots = new List<(int, int)>();
        for (var y = 56; y < 70; y++)
            for (var x = 48; x < 122; x++)
                if (d.Surface.Pixels[y * Surface.Width + x] == 6)
                    dots.Add((x, y));
        Assert.Equal([(48, 60), (48, 67), (50, 67)], dots);
    }

    /// <summary>
    /// Links- und Rechtsklick wechseln in beiden Dialogen hinaus und wieder hinein; Namensfeld und Spielzustand bleiben, die Seite beginnt
    /// vorn. „.“ liest nur neu.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden", false)]
    [InlineData("Laden", true)]
    [InlineData("Sichern", false)]
    [InlineData("Sichern", true)]
    public void Directories_ChangeOutAndBack(string tile, bool right)
    {
        for (var i = 0; i < 60; i++)
            File.WriteAllBytes(Path.Combine(World, $"X{i:D2}.ems"), []);
        var d = NewDriver();
        var before = StateFingerprint.Of(d.Host.View.Game);
        var screen = Open(d, tile);
        d.Type("name");
        void Go(string name)
        {
            var r = RectOf(screen, name);
            if (right)
                d.RightClick(r.X + 3, r.Y + 3);
            else
                d.Click(r.X + 3, r.Y + 3);
            Assert.Same(screen, d.Host.Current);
            Assert.Empty(screen.MessageLines);
            Assert.Equal("NAME", screen.FileName);
        }

        Go("..");
        Assert.Equal(World, screen.Directory);
        Assert.Contains(screen.Entries, e => e is { FileName: "spiel", Kind: SaveEntryKind.Directory });
        d.Click(SaveLoadScreen.PageDownRect.X + 3, SaveLoadScreen.PageDownRect.Y + 3);
        d.Frame();
        Assert.Equal(1, screen.Page);
        d.Click(SaveLoadScreen.PageUpRect.X + 3, SaveLoadScreen.PageUpRect.Y + 3);
        d.Frame();

        File.WriteAllBytes(Path.Combine(World, "NEU.ems"), []);
        Go(".");
        Assert.Equal(World, screen.Directory);
        Assert.Contains(screen.Entries, e => e.FileName == "NEU.ems");
        Go("spiel");
        Assert.Equal(Game, screen.Directory);
        Assert.Equal(0, screen.Page);
        Assert.Equal([".", ".."], screen.Entries.Select(e => e.FileName));
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
    }

    /// <summary>
    /// Sichern und Laden außerhalb des Spielstandordners. Der Dialog öffnet wieder dort ([ORIGINAL] DGROUP 0x5570, auch nach Abbruch), das
    /// automatische Speichern bleibt im Spielstandordner.
    /// </summary>
    [GameDataFact]
    public void SaveAndLoadOutside_DialogRemembersDirectory_AutoSaveDoesNot()
    {
        var d = NewDriver();
        var context = SaveContext.For(d.Host);
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, "..");
        SaveAs(d, "aussen");
        Assert.True(File.Exists(Path.Combine(World, "AUSSEN.ems")));
        Assert.Empty(Directory.GetFiles(Game));
        var saved = SaveGame.Save(d.Host.View.Game);
        d.PlayMatchDay();
        Assert.NotEqual(saved, SaveGame.Save(d.Host.View.Game));

        screen = Open(d, "Laden");
        Assert.Equal(World, screen.Directory);
        d.Press(Key.Escape);
        screen = Open(d, "Laden");
        Assert.Equal(World, screen.Directory);
        ClickEntry(d, screen, "AUSSEN.ems");
        ClickEntry(d, screen, "AUSSEN.ems");
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(saved, SaveGame.Save(d.Host.View.Game));

        Assert.Equal(Game, context.Directory);
        context.AutoSaveOverride = true;
        for (var guard = 0; context.AutoSaveWrites == 0; guard++)
        {
            Assert.True(guard < 2 * AutoSave.Interval, "Kein automatisches Speichern");
            d.PlayMatchDay();
        }
        Assert.Equal([Path.Combine(Game, "AUTOSAVE.ems")], Directory.GetFiles(Game));
    }

    /// <summary>„..“ bis zur Wurzel und darüber hinaus: Meldung, der Dialog bleibt in der Wurzel und bedienbar.</summary>
    [GameDataFact]
    public void ParentOfRoot_ShowsMessage_AndStays()
    {
        var d = NewDriver();
        var screen = Open(d, "Laden");
        var root = Path.GetPathRoot(Path.GetFullPath(Game))!;
        for (var guard = 0; screen.Directory != root; guard++)
        {
            Assert.True(guard < 50, "Wurzel nicht erreicht");
            ClickEntry(d, screen, "..");
            Assert.Empty(screen.MessageLines);
        }
        Assert.Equal([".", ".."], screen.Entries.Take(2).Select(e => e.FileName));
        ClickEntry(d, screen, "..");
        Assert.Equal(["Achtung !", "Es gibt kein Verzeichnis darüber.", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(root, screen.Directory);
        d.CloseMessage();
        Assert.Empty(screen.MessageLines);
        ClickEntry(d, screen, ".");
        Assert.Equal(root, screen.Directory);
        Assert.Empty(screen.MessageLines);
    }

    /// <summary>
    /// Ein Ordner, der sich nicht lesen lässt (hier seit dem Lesen der Liste gelöscht; verweigerte Rechte liefern dasselbe, siehe
    /// <see cref="TryList_AccessErrors_ReturnNull"/>): Meldung, das Verzeichnis bleibt.
    /// </summary>
    [GameDataFact]
    public void UnreadableDirectory_ShowsMessage_AndStays()
    {
        var gone = Path.Combine(Game, "WEG");
        Directory.CreateDirectory(gone);
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        Directory.Delete(gone);
        ClickEntry(d, screen, "WEG");
        Assert.Equal(["Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(Game, screen.Directory);
        d.CloseMessage();
        SaveAs(d, "geht");
        Assert.True(File.Exists(Path.Combine(Game, "GEHT.ems")));
    }

    /// <summary>Gibt es das gemerkte Verzeichnis beim nächsten Öffnen nicht mehr, zeigt der Dialog wieder den Spielstandordner.</summary>
    [GameDataFact]
    public void RememberedDirectoryGone_FallsBackToSaveFolder()
    {
        var other = Path.Combine(World, "STICK");
        Directory.CreateDirectory(other);
        var d = NewDriver();
        var screen = Open(d, "Laden");
        ClickEntry(d, screen, "..");
        ClickEntry(d, screen, "STICK");
        Assert.Equal(other, screen.Directory);
        d.Press(Key.Escape);
        Directory.Delete(other);
        Assert.Equal(Game, Open(d, "Laden").Directory);
    }

    /// <summary>Vor dem ersten Sichern gibt es den Spielstandordner noch nicht: „..“ führt zum nächsten vorhandenen Ordner, ohne etwas anzulegen.</summary>
    [GameDataFact]
    public void MissingSaveFolder_ParentLeadsToNextExistingFolder()
    {
        var missing = Path.Combine(World, "PROFIL", "SPIELSTAENDE");
        var d = NewDriver(missing);
        var screen = Open(d, "Laden");
        Assert.Equal([".", ".."], screen.Entries.Select(e => e.FileName));
        ClickEntry(d, screen, ".");
        Assert.Equal(missing, screen.Directory);
        ClickEntry(d, screen, "..");
        Assert.Empty(screen.MessageLines);
        Assert.Equal(World, screen.Directory);
        Assert.False(Directory.Exists(Path.GetDirectoryName(missing)));
    }

    /// <summary>
    /// Verweigertes Schreiben außerhalb des Spielstandordners: Meldung „Fehler beim Dateizugriff !“, der Dialog bleibt offen. Ein Ordner
    /// mit dem Namen der Zwischendatei löst dieselbe <see cref="UnauthorizedAccessException"/> aus wie fehlende Rechte, auch für den Superuser.
    /// </summary>
    [GameDataFact]
    public void SaveWithoutWritePermission_ShowsMessage()
    {
        var blocked = Path.Combine(World, "PROBE.ems" + SaveFiles.TempSuffix);
        Directory.CreateDirectory(blocked);
        Assert.Throws<UnauthorizedAccessException>(() => File.WriteAllBytes(blocked, []));
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, "..");
        d.Type("probe");
        d.Press(Key.Enter);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(["Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(World, screen.Directory);
    }

    /// <summary>
    /// Fremde Namen, die der Zeichensatz nicht kennt (Emoji = Ersatzpaar, bei zwölf Zeichen mitten im Paar gekürzt; kyrillisch; privater
    /// Codepunkt), werden mit „?“ gezeichnet statt das Spiel zu beenden – in Liste, Verzeichniszeile und Spielstand-Info.
    /// </summary>
    [GameDataFact]
    public void ForeignUnicodeNames_AreDrawn()
    {
        const string odd = "Bilder 2026\U0001F3D2 \u0416\uE000";
        Directory.CreateDirectory(Path.Combine(World, odd));
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, "..");
        d.Frame();
        Assert.Equal("BILDER 2026?", screen.Entries.Single(e => e.FileName == odd).DisplayName);
        ClickEntry(d, screen, odd);
        d.Frame();
        Assert.Equal(Path.Combine(World, odd), screen.Directory);
        SaveAs(d, "da");
        screen = Open(d, "Laden");
        var r = RectOf(screen, "DA.ems");
        d.Frame(i => { i.MouseX = r.X + 3; i.MouseY = r.Y + 3; i.RightClick = true; i.RightDown = true; });
        Assert.EndsWith("/DA.EMS", screen.InfoLines[0]);
    }

    /// <summary>Die Verzeichniszeile endet auch bei breiten Zeichen vor dem rechten Rahmen des Panels.</summary>
    [GameDataFact]
    public void DirectoryLine_StaysInsidePanel()
    {
        var wide = Path.Combine(World, new string('W', 60));
        Directory.CreateDirectory(wide);
        var narrow = NewDriver();
        Open(narrow, "Laden");
        var d = NewDriver(wide);
        Open(d, "Laden");
        for (var y = 184; y < 196; y++)
            for (var x = SaveLoadScreen.Panel.Right - 6; x < Surface.Width; x++)
                Assert.Equal(narrow.Surface.Pixels[y * Surface.Width + x], d.Surface.Pixels[y * Surface.Width + x]);
    }
}
