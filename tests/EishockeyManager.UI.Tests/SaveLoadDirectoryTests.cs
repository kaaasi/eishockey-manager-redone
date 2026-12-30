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

    private static void ClickLine(ScreenDriver d, Rect line, bool right = false)
    {
        if (right)
            d.RightClick(line.Right - 1, line.Bottom - 1);
        else
            d.Click(line.X, line.Y);
    }

    /// <summary>
    /// Linksklick auf die Verzeichniszeile leert sie und nimmt ein getipptes Verzeichnis an, relativ oder ganz ([ORIGINAL] Datei
    /// 0x5E4BF–0x5E4FF → 0x5E5D8); Namensfeld und Spielzustand bleiben. Esc lässt das Verzeichnis stehen und liest die Liste neu.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden")]
    [InlineData("Sichern")]
    public void DirectoryLine_IsEditableByClick(string tile)
    {
        var d = NewDriver();
        var before = StateFingerprint.Of(d.Host.View.Game);
        var screen = Open(d, tile);
        d.Type("name");
        void Go(string path, string expected)
        {
            ClickLine(d, SaveLoadScreen.DirectoryLine);
            Assert.Equal("", screen.DirectoryInput);
            d.Type(path);
            Assert.Equal(path, screen.DirectoryInput);
            d.Press(Key.Enter);
            Assert.Null(screen.DirectoryInput);
            Assert.Empty(screen.MessageLines);
            Assert.Equal(expected, screen.Directory);
            Assert.Equal("NAME", screen.FileName);
            Assert.Same(screen, d.Host.Current);
        }

        Go("..", World);
        Assert.Contains(screen.Entries, e => e.FileName == "spiel");
        Go("spiel", Game);
        Go(@"..\spiel\..", World); // „\“ trennt auf jeder Plattform
        if (Game.Length <= SaveLoadScreen.MaxDirectoryInput && d.Host.Assets.Mini.Measure(Game) < SaveLoadScreen.MaxDirectoryInputWidth)
            Go(Game, Game);
        else
            Go("spiel", Game);

        File.WriteAllBytes(Path.Combine(Game, "NEU.ems"), []);
        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Type("..x");
        d.Press(Key.Backspace);
        Assert.Equal("..", screen.DirectoryInput);
        d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5); // die Eingabe liest nur die Tastatur
        d.RightClick(5, 5);
        Assert.Equal("..", screen.DirectoryInput);
        d.Press(Key.Escape);
        Assert.Null(screen.DirectoryInput);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(Game, screen.Directory);
        Assert.Contains(screen.Entries, e => e.FileName == "NEU.ems");
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
    }

    /// <summary>Ein unbekanntes Verzeichnis meldet der Dialog und bleibt; die Eingabe endet nach 60 Zeichen und vor 140 Pixeln.</summary>
    [GameDataFact]
    public void DirectoryLine_UnknownDirectory_AndLimits()
    {
        var d = NewDriver();
        var screen = Open(d, "Laden");
        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Type("fehlt\0\n");
        Assert.Equal("fehlt", screen.DirectoryInput); // keine Steuerzeichen
        d.Press(Key.Enter);
        Assert.Equal(["Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(Game, screen.Directory);
        d.CloseMessage();

        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Type(new string('.', 80));
        Assert.Equal(60, screen.DirectoryInput!.Length);
        d.Press(Key.Escape);
        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Type(new string('W', 80));
        var width = d.Host.Assets.Mini.Measure(screen.DirectoryInput!);
        Assert.InRange(width, 140 - d.Host.Assets.Mini.Measure("W"), 139);
    }

    /// <summary>
    /// Ein getippter Pfad auf einem anderen Laufwerk wird sofort gezeigt, auch ohne Knopf (ab „H:“). Das verlassene Verzeichnis bleibt je Laufwerk
    /// gemerkt: für die Knöpfe und für Pfade relativ zum Laufwerk (INT 21h/3Bh, Datei 0x020F7).
    /// </summary>
    [GameDataTheory]
    [InlineData('E')]
    [InlineData('H')]
    [InlineData('Z')]
    public void DirectoryLine_WithOtherDrive_IsShownAtOnce(char other)
    {
        var root = Path.Combine(_base, "LW" + other);
        Directory.CreateDirectory(Path.Combine(root, "OBEN", "UNTEN"));
        var d = NewDriver();
        SaveContext.For(d.Host).DriveRoot = letter => letter == 'C' ? World + Path.DirectorySeparatorChar
            : letter == other ? root + Path.DirectorySeparatorChar : null;
        var screen = Open(d, "Laden");
        void Enter(string path, string expected)
        {
            ClickLine(d, SaveLoadScreen.DirectoryLine);
            d.Type(path);
            d.Press(Key.Enter);
            Assert.Empty(screen.MessageLines);
            Assert.Equal(expected, Path.TrimEndingDirectorySeparator(screen.Directory!));
        }

        var above = Path.Combine(root, "OBEN");
        Enter(char.ToLowerInvariant(other) + @":\OBEN", above);
        Assert.Contains(screen.Entries, e => e.FileName == "UNTEN");
        ClickDrive(d, 'C');
        Assert.Equal(Game, screen.Directory); // dort stand der Dialog auf C:
        Enter(other + ":", above);
        Enter(other + ":UNTEN", Path.Combine(above, "UNTEN"));
        Enter("..", above);
        Enter("C:..", World);
        Enter(other + ":UNTEN", Path.Combine(above, "UNTEN"));
        Enter("C:", World);
        Enter(@"\spiel", Game);

        Directory.Delete(Path.Combine(above, "UNTEN"));
        Enter(other + ":", root); // gemerktes Verzeichnis gelöscht: Wurzel
        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Type("G:");
        d.Press(Key.Enter);
        Assert.Equal(["Achtung !", "Kein Zugriff auf Laufwerk G: !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(root, Path.TrimEndingDirectorySeparator(screen.Directory!));
    }

    /// <summary>Lage der Klickfelder: x 43 … 265, y 184 … 193 Verzeichnis, y 194 … 202 Name (0x5E43F–0x5E471).</summary>
    [GameDataFact]
    public void InputLines_HaveTheOriginalEdges()
    {
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        foreach (var (x, y, hit) in new[]
                 { (43, 184, true), (265, 193, true), (42, 184, false), (266, 193, false), (43, 183, false), (265, 194, false) })
        {
            d.Click(x, y);
            Assert.True(hit == (screen.DirectoryInput is not null), $"Verzeichnis ({x} | {y})");
            if (hit)
                d.Press(Key.Escape);
        }
        foreach (var (x, y, hit) in new[]
                 { (43, 194, true), (265, 202, true), (42, 194, false), (266, 202, false), (43, 203, false) })
        {
            d.Type("alt");
            d.Click(x, y);
            Assert.True(hit == (screen.FileName.Length == 0), $"Name ({x} | {y})");
            d.Click(43, 194);
        }
        Assert.Same(screen, d.Host.Current);
    }

    /// <summary>
    /// Esc in der Namenszeile leert den Namen und lässt den Dialog offen (0x0BBEF, 0x5E53B, 0x5E594), gleich ob die Eingabe mit einem Klick oder mit
    /// dem Tippen begann. Ohne Eingabe bricht Esc ab.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden")]
    [InlineData("Sichern")]
    public void Escape_InNameLine_KeepsDialogOpen(string tile)
    {
        File.WriteAllBytes(Path.Combine(Game, "DA.ems"), []);
        var d = NewDriver();
        var screen = Open(d, tile);
        void EscapeEmpties()
        {
            d.Press(Key.Escape);
            Assert.Same(screen, d.Host.Current);
            Assert.Equal("", screen.ShownFileName);
        }
        d.Type("name");
        EscapeEmpties();
        ClickLine(d, SaveLoadScreen.FileNameLine);
        EscapeEmpties();
        ClickEntry(d, screen, "DA.ems");
        d.Press(Key.Backspace);
        EscapeEmpties();
        ClickEntry(d, screen, "DA.ems"); // gewählt, nicht getippt
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Single(Directory.GetFiles(Game));
    }

    /// <summary>
    /// Rechtsklick auf Verzeichnis- oder Namenszeile führt mit dem Namen im Feld aus; ohne Namen bleibt der Dialog offen
    /// ([ORIGINAL] Datei 0x5E42E–0x5E594).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void RightClickOnLines_Executes(bool nameLine)
    {
        var line = nameLine ? SaveLoadScreen.FileNameLine : SaveLoadScreen.DirectoryLine;
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickLine(d, line, right: true);
        Assert.Same(screen, d.Host.Current);
        d.Type("rechts");
        ClickLine(d, line, right: true);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.True(File.Exists(Path.Combine(Game, "RECHTS.ems")));

        Open(d, "Sichern");
        d.RightClick(line.X - 1, line.Y); // daneben: Abbruch
        Assert.IsType<MainMenuScreen>(d.Host.Current);

        screen = Open(d, "Laden");
        d.Type("alt");
        ClickLine(d, SaveLoadScreen.FileNameLine); // Linksklick auf die Namenszeile beginnt einen neuen Namen
        Assert.Equal("", screen.FileName);
        d.Type("rechts");
        ClickLine(d, line, right: true);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal("RECHTS.ems", SaveContext.For(d.Host).LastFileName);
    }

    /// <summary>Während der Eingabe steht der Text ab x 88 mit Eingabemarke; das gezeigte Verzeichnis ist weg.</summary>
    [GameDataFact]
    public void DirectoryLine_DrawsInput()
    {
        var d = NewDriver();
        Open(d, "Laden");
        ClickLine(d, SaveLoadScreen.DirectoryLine);
        d.Move(0, 239);
        var line = SaveLoadScreen.DirectoryLine;
        int Pixels(byte color)
        {
            var count = 0;
            for (var y = 187; y < 195; y++)
                for (var x = 88; x < line.Right + 30; x++)
                    if (d.Surface.Pixels[y * Surface.Width + x] == color)
                        count++;
            return count;
        }
        Assert.Equal(0, Pixels(1));
        Assert.Equal(5, Pixels(Colors.Yellow));
        d.Type(@"A\B");
        d.Move(0, 239);
        Assert.True(Pixels(1) > 0);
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
    /// Schreiben außerhalb des Spielstandordners scheitert: Meldung „Fehler beim Dateizugriff !“, der Dialog bleibt offen, keine
    /// Zwischendatei bleibt liegen. Ein Ordner mit dem Namen der Zieldatei verhindert das Umbenennen auch für den Superuser.
    /// </summary>
    [GameDataFact]
    public void SaveWithoutWritePermission_ShowsMessage()
    {
        Directory.CreateDirectory(Path.Combine(World, "PROBE.ems"));
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, "..");
        d.Type("probe");
        d.Press(Key.Enter);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(["Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal(World, screen.Directory);
        Assert.Empty(Directory.GetFiles(World));
    }

    /// <summary>
    /// Sichern lässt fremde Dateien und Links in Ruhe, die wie eine Zwischendatei heißen; die Liste blendet sie aus, der Nutzer sieht sie nicht.
    /// </summary>
    [GameDataFact]
    public void Save_KeepsForeignTempFiles()
    {
        var foreign = Path.Combine(World, "PROBE.ems" + SaveFiles.TempSuffix);
        var target = Path.Combine(World, "ziel.txt");
        var link = Path.Combine(World, "LINK.ems" + SaveFiles.TempSuffix);
        File.WriteAllText(foreign, "fremd");
        File.WriteAllText(target, "wichtig");
        if (!OperatingSystem.IsWindows()) // Links brauchen dort besondere Rechte
            File.CreateSymbolicLink(link, target);
        var before = Directory.GetFiles(World).Length;
        var d = NewDriver();
        ClickEntry(d, Open(d, "Sichern"), "..");
        SaveAs(d, "probe");
        Open(d, "Sichern");
        SaveAs(d, "link");
        Assert.Equal("fremd", File.ReadAllText(foreign));
        Assert.Equal("wichtig", File.ReadAllText(target));
        Assert.Null(new FileInfo(Path.Combine(World, "LINK.ems")).LinkTarget);
        Assert.Equal(before + 2, Directory.GetFiles(World).Length);
        Assert.NotNull(SaveGame.Load(File.ReadAllBytes(Path.Combine(World, "LINK.ems"))).Game);
    }

    /// <summary>Ein fremder Ordner, der inzwischen gelöscht ist, entsteht beim Sichern nicht neu: Meldung. Der Spielstandordner schon.</summary>
    [GameDataFact]
    public void Save_IntoDeletedForeignFolder_ShowsMessage()
    {
        var other = Path.Combine(World, "X");
        Directory.CreateDirectory(other);
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, "..");
        ClickEntry(d, screen, "X");
        Directory.Delete(other);
        d.Type("neu");
        d.Press(Key.Enter);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(["Achtung !", "Fehler beim Dateizugriff !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.False(Directory.Exists(other));
        d.CloseMessage();
        d.Press(Key.Escape);
        Directory.Delete(Game);
        Assert.Equal(Game, Open(d, "Sichern").Directory);
        SaveAs(d, "neu");
        Assert.True(File.Exists(Path.Combine(Game, "NEU.ems")));
    }

    /// <summary>Der Wechsel beginnt auf der ersten Seite und ohne Auswahl, auch wenn das neue Verzeichnis lang ist.</summary>
    [GameDataFact]
    public void ChangeDirectory_ResetsPageAndSelection()
    {
        var target = Path.Combine(World, "ZIEL");
        Directory.CreateDirectory(target);
        for (var i = 0; i < 60; i++)
        {
            Directory.CreateDirectory(Path.Combine(World, $"A{i:D2}"));
            File.WriteAllBytes(Path.Combine(target, $"X{i:D2}.ems"), []);
        }
        var d = NewDriver();
        var screen = Open(d, "Laden");
        ClickEntry(d, screen, "..");
        d.Click(SaveLoadScreen.PageDownRect.X + 3, SaveLoadScreen.PageDownRect.Y + 3);
        d.Frame();
        Assert.Equal(1, screen.Page);
        var index = screen.Entries.ToList().FindIndex(e => e.FileName == "ZIEL") - SaveLoadScreen.EntriesPerPage;
        var r = SaveLoadScreen.EntryRect(index / SaveLoadScreen.RowsPerColumn, index % SaveLoadScreen.RowsPerColumn);
        d.Click(r.X + 3, r.Y + 3);
        Assert.Equal(target, screen.Directory);
        Assert.Equal(0, screen.Page);

        ClickEntry(d, screen, "X03.ems");
        d.Move(0, 239);
        Assert.True(WhiteListPixels(d) > 0);
        ClickEntry(d, screen, ".");
        d.Move(0, 239);
        Assert.Equal(0, WhiteListPixels(d));
        Assert.Equal("X03", screen.FileName);
    }

    private static int WhiteListPixels(ScreenDriver d)
    {
        var count = 0;
        for (var y = 56; y < 168; y++)
            for (var x = 48; x < 290; x++)
                if (d.Surface.Pixels[y * Surface.Width + x] == Colors.White)
                    count++;
        return count;
    }

    // ---- Laufwerke -------------------------------------------------------------------------------------

    private static void ClickDrive(ScreenDriver d, char letter)
    {
        var r = SaveLoadScreen.DriveButton(letter - 'A');
        d.Click(r.X + 5, r.Y + 5);
    }

    /// <summary>
    /// Die Knöpfe „A:“ bis „G:“ wechseln in das zuletzt gezeigte Verzeichnis des Laufwerks ([ORIGINAL] em.exe Datei 0x5E786–0x5E793); das
    /// Namensfeld bleibt, der Spielzustand auch. Die Laufwerke sind hier Ordner.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden")]
    [InlineData("Sichern")]
    public void DriveButtons_ChangeDrive_AndRememberDirectoryPerDrive(string tile)
    {
        var roots = Enumerable.Range(0, SaveLoadScreen.DriveCount).ToDictionary(i => (char)('A' + i), i => Path.Combine(_base, "LW" + (char)('A' + i)));
        roots['C'] = World;
        foreach (var root in roots.Values)
            Directory.CreateDirectory(Path.Combine(root, "TIEF"));
        foreach (var letter in "AB")
            for (var i = 0; i < 60; i++)
                File.WriteAllBytes(Path.Combine(roots[letter], $"X{i:D2}.ems"), []);
        var d = NewDriver();
        SaveContext.For(d.Host).DriveRoot = letter => roots[letter] + Path.DirectorySeparatorChar;
        var before = StateFingerprint.Of(d.Host.View.Game);
        var screen = Open(d, tile);
        d.Type("name");
        foreach (var letter in "ABDEFG")
        {
            ClickDrive(d, letter);
            Assert.Empty(screen.MessageLines);
            Assert.Equal(roots[letter] + Path.DirectorySeparatorChar, screen.Directory);
            Assert.Contains(screen.Entries, e => e.FileName == "TIEF");
            Assert.Equal(0, screen.Page);
            d.Click(SaveLoadScreen.PageDownRect.X + 3, SaveLoadScreen.PageDownRect.Y + 3);
            d.Frame();
            Assert.Equal(letter is 'A' or 'B' ? 1 : 0, screen.Page);
        }
        ClickEntry(d, screen, "TIEF");
        ClickDrive(d, 'C');
        Assert.Equal(Game, screen.Directory); // dort stand der Dialog auf C:
        File.WriteAllBytes(Path.Combine(Game, "SPAET.ems"), []);
        ClickDrive(d, 'C'); // dasselbe Laufwerk: Verzeichnis bleibt, Liste neu
        Assert.Equal(Game, screen.Directory);
        Assert.Contains(screen.Entries, e => e.FileName == "SPAET.ems");
        ClickDrive(d, 'G');
        Assert.Equal(Path.Combine(roots['G'], "TIEF"), screen.Directory);
        Assert.Equal("NAME", screen.FileName);

        d.Press(Key.Escape); // leert den getippten Namen
        d.Press(Key.Escape);
        screen = Open(d, tile);
        Assert.Equal(Path.Combine(roots['G'], "TIEF"), screen.Directory);
        ClickDrive(d, 'C');
        Directory.Delete(Path.Combine(roots['G'], "TIEF"));
        ClickDrive(d, 'G');
        Assert.Empty(screen.MessageLines);
        Assert.Equal(roots['G'] + Path.DirectorySeparatorChar, screen.Directory); // gemerktes Verzeichnis gelöscht: Wurzel
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
        Assert.Equal(Game, SaveContext.For(d.Host).Directory); // automatisches Speichern bleibt
    }

    /// <summary>Kein solches Laufwerk oder kein Datenträger: Meldung, Verzeichnis und Dialog bleiben.</summary>
    [GameDataFact]
    public void MissingDrive_ShowsMessage_AndStays()
    {
        var d = NewDriver();
        SaveContext.For(d.Host).DriveRoot = letter => letter == 'A' ? Path.Combine(_base, "LEER") : null;
        var screen = Open(d, "Laden");
        foreach (var letter in "AG")
        {
            ClickDrive(d, letter);
            Assert.Equal(["Achtung !", $"Kein Zugriff auf Laufwerk {letter}: !", "Vorgang abgebrochen."], screen.MessageLines);
            Assert.Equal(Game, screen.Directory);
            d.CloseMessage();
            Assert.Empty(screen.MessageLines);
        }
    }

    /// <summary>
    /// Der Datenträger des gezeigten Laufwerks ist weg: Derselbe Laufwerksknopf und „.“ melden es, statt eine leere Liste zu zeigen. Fehlt nur
    /// das gezeigte Verzeichnis, führt der Knopf in die Wurzel.
    /// </summary>
    [GameDataFact]
    public void ShownDriveRemoved_ShowsMessage()
    {
        var root = Path.Combine(_base, "LWE");
        Directory.CreateDirectory(Path.Combine(root, "TIEF"));
        File.WriteAllBytes(Path.Combine(root, "X.ems"), []);
        var d = NewDriver();
        SaveContext.For(d.Host).DriveRoot = letter => letter == 'E' ? root + Path.DirectorySeparatorChar : null;
        var screen = Open(d, "Laden");
        ClickDrive(d, 'E');
        ClickEntry(d, screen, "TIEF");
        Directory.Delete(Path.Combine(root, "TIEF"));
        ClickDrive(d, 'E');
        Assert.Empty(screen.MessageLines);
        Assert.Equal(root + Path.DirectorySeparatorChar, screen.Directory);
        Assert.Contains(screen.Entries, e => e.FileName == "X.ems");

        Directory.Delete(root, recursive: true);
        ClickDrive(d, 'E');
        Assert.Equal(["Achtung !", "Kein Zugriff auf Laufwerk E: !", "Vorgang abgebrochen."], screen.MessageLines);
        Assert.Equal([".", ".."], screen.Entries.Select(e => e.FileName));
        d.CloseMessage();
        ClickEntry(d, screen, ".");
        Assert.Equal(["Achtung !", "Kein Zugriff auf das Verzeichnis !", "Vorgang abgebrochen."], screen.MessageLines);
        d.CloseMessage();
        Assert.Same(screen, d.Host.Current);
    }

    /// <summary>Der eigene Spielstandordner entsteht erst beim ersten Sichern: Sein Laufwerksknopf meldet nichts und bleibt dort.</summary>
    [GameDataFact]
    public void MissingSaveFolder_OwnDriveButton_StaysSilently()
    {
        var missing = Path.Combine(World, "PROFIL");
        var d = NewDriver(missing);
        SaveContext.For(d.Host).DriveRoot = letter => letter == 'C' ? World + Path.DirectorySeparatorChar : null;
        var screen = Open(d, "Sichern");
        ClickDrive(d, 'C');
        Assert.Empty(screen.MessageLines);
        Assert.Equal(missing, screen.Directory);
    }

    /// <summary>Ein Laufwerkswechsel hebt die Auswahl auf: Der erste Klick auf die Datei an derselben Stelle wählt nur.</summary>
    [GameDataFact]
    public void ChangeDrive_ResetsSelection()
    {
        var other = Path.Combine(_base, "LWB");
        Directory.CreateDirectory(other);
        File.WriteAllBytes(Path.Combine(Game, "EINS.ems"), []);
        File.WriteAllBytes(Path.Combine(other, "ZWEI.ems"), []);
        var d = NewDriver();
        SaveContext.For(d.Host).DriveRoot = letter => letter == 'B' ? other + Path.DirectorySeparatorChar : null;
        var screen = Open(d, "Laden");
        ClickEntry(d, screen, "EINS.ems");
        ClickDrive(d, 'B');
        ClickEntry(d, screen, "ZWEI.ems");
        Assert.Empty(screen.MessageLines); // ein Ladeversuch der leeren Datei gäbe eine Meldung
        Assert.Equal("ZWEI.EMS", screen.ShownFileName);
    }

    /// <summary>
    /// „LÖSCHEN“ löscht nach der Rückfrage genau die Datei hinter „FILENAME“, auch einen Original-Spielstand ([ORIGINAL] Datei 0x5E720–0x5E783),
    /// nie den gleichnamigen der anderen Art. Die Rückfrage nennt den Namen mit Endung.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden", "SPIEL.HOK", "SPIEL.ems")]
    [InlineData("Laden", "SPIEL.ems", "SPIEL.HOK")]
    [InlineData("Laden", "spiel.hok", "SPIEL.ems")]
    [InlineData("Laden", "SPIEL.HOK", null)]
    [InlineData("Laden", "SPIEL.ems.HOK", "SPIEL.HOK")]
    [InlineData("Laden", "SPIEL.HOK", "SPIEL.ems.HOK")]
    [InlineData("Sichern", "SPIEL.HOK", "SPIEL.ems")]
    [InlineData("Sichern", "SPIEL.ems", "SPIEL.HOK")]
    [InlineData("Sichern", "SPIEL.ems.HOK", "SPIEL.HOK")]
    [InlineData("Sichern", "SPIEL.ems.HOK", "SPIEL.ems")]
    public void Delete_RemovesExactlyTheShownFile(string tile, string shown, string? twin)
    {
        File.WriteAllText(Path.Combine(Game, shown), "gemeint");
        if (twin is not null)
            File.WriteAllText(Path.Combine(Game, twin), "Zwilling");
        File.WriteAllText(Path.Combine(World, shown), "anderes Verzeichnis");
        var d = NewDriver();
        var screen = Open(d, tile);
        void Delete() => d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
        ClickEntry(d, screen, shown);
        Delete();
        Assert.Empty(screen.MessageLines);
        Assert.Equal(shown.ToUpperInvariant(), screen.ConfirmFileName);
        d.Press(Key.Escape);
        Assert.True(File.Exists(Path.Combine(Game, shown)));
        Delete();
        d.Press(Key.Enter);
        Assert.False(screen.IsConfirming);
        Assert.Empty(screen.MessageLines);
        Assert.Equal(twin is null ? [] : new[] { Path.Combine(Game, twin) }, Directory.GetFiles(Game));
        Assert.True(File.Exists(Path.Combine(World, shown)));
        Assert.Equal("", screen.FileName);
        Assert.DoesNotContain(screen.Entries, e => e.FileName == shown);
        Delete(); // ohne Namen ohne Wirkung
        Assert.False(screen.IsConfirming);
    }

    /// <summary>
    /// Liegen auf einem Dateisystem mit Groß-/Kleinschreibung zwei Namen nebeneinander, die sich nur darin unterscheiden, gilt die angeklickte
    /// Datei: beim Löschen, auch nach einem Umweg über ein anderes Verzeichnis, und beim Laden.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden", "NAME.HOK", "name.hok")]
    [InlineData("Laden", "name.hok", "NAME.HOK")]
    [InlineData("Sichern", "NAME.HOK", "name.hok")]
    [InlineData("Sichern", "name.hok", "NAME.HOK")]
    [InlineData("Sichern", "name.ems", "NAME.ems")]
    [InlineData("Sichern", "NAME.ems", "name.ems")]
    public void Delete_NamesDifferingOnlyInCase_RemovesTheClickedFile(string tile, string clicked, string other)
    {
        File.WriteAllText(Path.Combine(Game, clicked), "gemeint");
        File.WriteAllText(Path.Combine(Game, other), "Zwilling");
        if (Directory.GetFiles(Game).Length < 2)
            return; // Dateisystem ohne Unterscheidung: den Fall gibt es dort nicht
        var d = NewDriver();
        var screen = Open(d, tile);
        ClickEntry(d, screen, other);
        ClickEntry(d, screen, clicked); // eine andere Datei: wählt nur
        Assert.Empty(screen.MessageLines);
        Assert.False(screen.IsConfirming);
        ClickEntry(d, screen, "..");
        ClickEntry(d, screen, "spiel");
        d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
        d.Press(Key.Enter);
        Assert.Equal([Path.Combine(Game, other)], Directory.GetFiles(Game));
    }

    /// <summary>
    /// Verschwindet die ausgewählte Datei vor „LÖSCHEN“ oder während der Rückfrage, wird keine andere gelöscht, auch keine, deren Name sich nur in der
    /// Schreibweise oder der Endung unterscheidet.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden", "DUP.HOK", "dup.hok", false)]
    [InlineData("Laden", "dup.ems", "DUP.ems", false)]
    [InlineData("Sichern", "DUP.HOK", "dup.hok", false)]
    [InlineData("Sichern", "dup.hok", "DUP.HOK", false)]
    [InlineData("Sichern", "DUP.ems", "dup.ems", false)]
    [InlineData("Sichern", "dup.ems", "DUP.ems", false)]
    [InlineData("Sichern", "DUP.HOK", "dup.hok", true)]
    [InlineData("Sichern", "DUP.ems", "dup.ems", true)]
    [InlineData("Laden", "DUP.ems", "DUP.HOK", false)]
    [InlineData("Laden", "DUP.HOK", "DUP.ems", false)]
    public void Delete_SelectedFileVanished_KeepsTheOther(string tile, string clicked, string other, bool whileAsking)
    {
        if (!WriteTwins(clicked, other))
            return; // Dateisystem ohne Unterscheidung: den Fall gibt es dort nicht
        var d = NewDriver();
        var screen = Open(d, tile);
        ClickEntry(d, screen, clicked);
        if (!whileAsking)
            File.Delete(Path.Combine(Game, clicked));
        d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
        Assert.Equal(whileAsking, screen.IsConfirming); // ohne Datei keine Rückfrage
        if (whileAsking)
        {
            File.Delete(Path.Combine(Game, clicked));
            d.Press(Key.Enter);
        }
        Assert.Empty(screen.MessageLines);
        Assert.Equal("Zwilling", File.ReadAllText(Assert.Single(Directory.GetFiles(Game))));
    }

    /// <summary>Verschwindet die ausgewählte Datei vor dem Laden, lädt der Dialog keine andere, sondern meldet sie als nicht vorhanden.</summary>
    [GameDataTheory]
    [InlineData("DUP.HOK", "dup.hok")]
    [InlineData("dup.hok", "DUP.HOK")]
    [InlineData("DUP.ems", "dup.ems")]
    [InlineData("dup.ems", "DUP.ems")]
    [InlineData("DUP.ems", "DUP.HOK")]
    [InlineData("DUP.HOK", "DUP.ems")]
    public void Load_SelectedFileVanished_ReportsItMissing(string clicked, string other)
    {
        if (!WriteTwins(clicked, other))
            return; // Dateisystem ohne Unterscheidung: den Fall gibt es dort nicht
        var d = NewDriver();
        var game = d.Host.View.Game;
        var screen = Open(d, "Laden");
        ClickEntry(d, screen, clicked);
        File.Delete(Path.Combine(Game, clicked));
        d.Press(Key.Enter);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(["Die Datei", clicked.ToUpperInvariant(), "kann nicht geladen werden.", "Sie ist nicht vorhanden."], screen.MessageLines);
        Assert.Same(game, d.Host.View.Game);
        d.CloseMessage();
        ClickEntry(d, screen, other); // eine andere Datei: wählt nur
        Assert.Empty(screen.MessageLines);
    }

    /// <summary>Verschwindet die ausgewählte Datei vor dem Sichern, entsteht sie neu; eine andere Schreibweise desselben Namens bleibt unberührt.</summary>
    [GameDataTheory]
    [InlineData("DUP.ems", "dup.ems")]
    [InlineData("dup.ems", "DUP.ems")]
    public void Save_SelectedFileVanished_KeepsTheOther(string clicked, string other)
    {
        if (!WriteTwins(clicked, other))
            return; // Dateisystem ohne Unterscheidung: den Fall gibt es dort nicht
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        ClickEntry(d, screen, clicked);
        File.Delete(Path.Combine(Game, clicked));
        d.Press(Key.Enter);
        Assert.False(screen.IsConfirming);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.NotNull(SaveGame.Load(File.ReadAllBytes(Path.Combine(Game, clicked))).Game);
        Assert.Equal("Zwilling", File.ReadAllText(Path.Combine(Game, other)));
    }

    /// <summary>Legt zwei Dateien an; <c>false</c>, wenn das Dateisystem ihre Namen nicht unterscheidet.</summary>
    private bool WriteTwins(string clicked, string other)
    {
        File.WriteAllText(Path.Combine(Game, clicked), "gemeint");
        File.WriteAllText(Path.Combine(Game, other), "Zwilling");
        return Directory.GetFiles(Game).Length == 2;
    }

    /// <summary>
    /// Die Rückfrage ist das Fragefenster 0x4C246 mit „FILE“, dem Namen und „Wirklich löschen ?“, Knöpfe „Mach schon!“ und „Oh nein!“ (0x5E729–0x5E75B);
    /// ein Klick daneben lässt sie offen.
    /// </summary>
    [GameDataTheory]
    [InlineData("Laden", true)]
    [InlineData("Laden", false)]
    [InlineData("Sichern", true)]
    [InlineData("Sichern", false)]
    public void Delete_AsksInTheOriginalWindow(string tile, bool yes)
    {
        var path = Path.Combine(Game, "SPIEL.HOK");
        File.WriteAllText(path, "original");
        var d = NewDriver();
        var screen = Open(d, tile);
        ClickEntry(d, screen, "SPIEL.HOK");
        d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
        var question = screen.Question!;
        Assert.Equal(OriginalDialogKind.Question, question.Kind);
        Assert.Equal(d.Host.View.Game.ActiveManager.Name, question.Title);
        Assert.Equal(["FILE", "SPIEL.HOK", "Wirklich löschen ?"], question.TextLines);
        Assert.Equal(("Mach schon!", "Oh nein!"), (question.LeftText, question.RightText));
        var expected = new Surface();
        expected.Palette = d.Surface.Palette;
        question.Draw(expected, d.Host.Assets);
        var w = OriginalDialog.Window;
        for (var y = w.Y + 1; y < w.Bottom - 1; y++)
            for (var x = w.X + 1; x < w.Right - 1; x++)
                Assert.True(expected.Pixels[y * Surface.Width + x] == d.Surface.Pixels[y * Surface.Width + x], $"({x} | {y})");
        d.Click(SaveLoadScreen.DeleteButton.X + 30, SaveLoadScreen.DeleteButton.Y + 5);
        Assert.True(screen.IsConfirming);
        var button = yes ? OriginalDialog.LeftButton : OriginalDialog.RightButton;
        d.Click(button.X + 5, button.Y + 5);
        Assert.False(screen.IsConfirming);
        Assert.Null(screen.Question);
        Assert.Equal(!yes, File.Exists(path));
        Assert.Equal(yes ? "" : "SPIEL.HOK", screen.ShownFileName);
        Assert.Same(screen, d.Host.Current);
    }

    /// <summary>
    /// Vor dem Überschreiben fragt dasselbe Fenster „File existiert“, „bereits.“, „Überschreiben ?“, „Ach bitte !“ / „Bloß nicht !“
    /// (0x5BAB1–0x5BAEA). Nur „Ach bitte !“ (oder Enter) schreibt; danach und nach Nein ist der Dialog wie im Original.
    /// </summary>
    [GameDataTheory]
    [InlineData("links", true)]
    [InlineData("enter", true)]
    [InlineData("rechts", false)]
    [InlineData("esc", false)]
    [InlineData("rechtsklick", false)]
    public void Overwrite_AsksInTheOriginalWindow(string answer, bool yes)
    {
        var path = Path.Combine(Game, "SPIEL.ems");
        File.WriteAllText(path, "alt");
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        d.Type("spiel");
        d.Press(Key.Enter);
        var question = screen.Question!;
        Assert.Equal((OriginalDialogKind.Question, d.Host.View.Game.ActiveManager.Name), (question.Kind, question.Title));
        Assert.Equal(["File existiert", "bereits.", "Überschreiben ?"], question.TextLines);
        Assert.Equal(("Ach bitte !", "Bloß nicht !"), (question.LeftText, question.RightText));
        var expected = new Surface();
        question.Draw(expected, d.Host.Assets);
        var w = OriginalDialog.Window;
        for (var y = w.Y + 1; y < w.Bottom - 1; y++)
            for (var x = w.X + 1; x < w.Right - 1; x++)
                Assert.True(expected.Pixels[y * Surface.Width + x] == d.Surface.Pixels[y * Surface.Width + x], $"({x} | {y})");
        d.Click(w.X + 30, w.Y + 40); // daneben: bleibt offen
        Assert.True(screen.IsConfirming);
        Assert.Equal("alt", File.ReadAllText(path));

        switch (answer)
        {
            case "links": d.Click(OriginalDialog.LeftButton.X + 5, OriginalDialog.LeftButton.Y + 5); break;
            case "rechts": d.Click(OriginalDialog.RightButton.X + 5, OriginalDialog.RightButton.Y + 5); break;
            case "enter": d.Press(Key.Enter); break;
            case "esc": d.Press(Key.Escape); break;
            default: d.RightClick(5, 5); break;
        }
        Assert.Null(screen.Question);
        Assert.Equal([path], Directory.GetFiles(Game));
        if (yes)
        {
            Assert.IsType<MainMenuScreen>(d.Host.Current);
            Assert.NotNull(SaveGame.Load(File.ReadAllBytes(path)).Game);
        }
        else
        {
            Assert.Same(screen, d.Host.Current);
            Assert.False(screen.IsConfirming);
            Assert.Equal("alt", File.ReadAllText(path));
        }
    }

    /// <summary>
    /// „Sichern“ schreibt in die angeklickte <c>*.ems</c>, auch wenn daneben eine liegt, deren Name sich nur in der Schreibweise unterscheidet; ein
    /// getippter Name meint die Datei in Großbuchstaben.
    /// </summary>
    [GameDataTheory]
    [InlineData("NAME.ems", "name.ems", false)]
    [InlineData("name.ems", "NAME.ems", false)]
    [InlineData("name.EMS", "NAME.ems", false)]
    [InlineData("NAME.ems", "name.ems", true)]
    public void Save_NamesDifferingOnlyInCase_WritesTheClickedFile(string meant, string other, bool typed)
    {
        File.WriteAllText(Path.Combine(Game, meant), "gemeint");
        File.WriteAllText(Path.Combine(Game, other), "Zwilling");
        if (Directory.GetFiles(Game).Length < 2)
            return; // Dateisystem ohne Unterscheidung: den Fall gibt es dort nicht
        var d = NewDriver();
        var screen = Open(d, "Sichern");
        if (typed)
            d.Type("name");
        else
            ClickEntry(d, screen, meant);
        for (var round = 0; round < 2; round++) // danach ist dieselbe Datei vorbelegt
        {
            d.Press(Key.Enter);
            Assert.True(screen.IsConfirming);
            d.Press(Key.Enter);
            Assert.IsType<MainMenuScreen>(d.Host.Current);
            Assert.NotNull(SaveGame.Load(File.ReadAllBytes(Path.Combine(Game, meant))).Game);
            Assert.Equal("Zwilling", File.ReadAllText(Path.Combine(Game, other)));
            Assert.Equal(2, Directory.GetFiles(Game).Length);
            File.WriteAllText(Path.Combine(Game, meant), "gemeint");
            screen = Open(d, "Sichern");
        }
    }

    /// <summary>
    /// Ein getippter Name ohne Endung meint beim Laden wie „Ausführen“ zuerst den Remake-, sonst den Original-Spielstand; beim Sichern steht
    /// er nur für den Remake-Stand.
    /// </summary>
    [GameDataFact]
    public void Delete_TypedName_FollowsExecute()
    {
        var original = Path.Combine(Game, "SPIEL.HOK");
        File.WriteAllText(original, "original");
        File.WriteAllText(Path.Combine(Game, "SPIEL.ems"), "remake");
        var d = NewDriver();
        var screen = Open(d, "Laden");
        void Delete() => d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
        d.Type("spiel");
        Delete();
        Assert.Equal("SPIEL.EMS", screen.ConfirmFileName);
        d.Press(Key.Enter);
        Assert.Equal([original], Directory.GetFiles(Game));
        d.Press(Key.Escape);

        screen = Open(d, "Sichern");
        d.Type("spiel");
        Delete();
        Assert.False(screen.IsConfirming);
        d.Press(Key.Escape); // leert den getippten Namen
        d.Press(Key.Escape);

        screen = Open(d, "Laden");
        d.Type("spiel");
        Delete();
        Assert.Equal("SPIEL.HOK", screen.ConfirmFileName);
        d.Press(Key.Enter);
        Assert.Empty(Directory.GetFiles(Game));
    }

    /// <summary>Ohne Testersatz: Laufwerke gibt es nur unter Windows, dort mit der Wurzel <c>X:\</c>.</summary>
    [GameDataFact]
    public void DefaultDrives_FollowPlatform()
    {
        var root = SaveContext.For(FlowTests.CreateDriver().Host).DriveRoot('C');
        Assert.Equal(OperatingSystem.IsWindows() ? "C:\\" : null, root);
    }

    // ---- Anzeige ---------------------------------------------------------------------------------------

    /// <summary>
    /// Verzeichniszeile mit „\“ in Farbe 1 ohne Schatten: „D:\“ Punkt für Punkt wie im DOSBox-Bild <c>pixel_laden</c> (x 87–96, y 188–192).
    /// </summary>
    [GameDataFact]
    public void DirectoryLine_UsesBackslash_LikeTheOriginalPicture()
    {
        Assert.Equal("D:\\", SaveFiles.DisplayPath("D:\\", 38));
        Assert.Equal("\\a\\b", SaveFiles.DisplayPath("/a/b", 38));
        var s = new Surface();
        s.Text(FlowTests.CreateDriver().Host.Assets.Mini, 35, 188, SaveFiles.Glyphs("VERZEICHNIS: D:\\"), 1);
        var rows = Enumerable.Range(188, 6).Select(y => string.Concat(Enumerable.Range(86, 12).Select(x => s.Pixels[y * Surface.Width + x] == 1 ? '#' : '.')));
        Assert.Equal([".###....#...", ".#..#.#.#...", ".#..#....#..", ".#..#.....#.", ".###..#...#.", "............"], rows);
    }

    /// <summary>In einer Wurzel steht vor dem Dateinamen der Spielstand-Info nur ein Trenner ([ORIGINAL] Datei 0x5E60D–0x5E625).</summary>
    [Theory]
    [InlineData("C:\\", "SPIELSTAND:C:\\A.EMS")]
    [InlineData("C:\\X", "SPIELSTAND:C:\\X\\A.EMS")]
    [InlineData("/", "SPIELSTAND:\\A.EMS")]
    public void InfoPath_HasSingleSeparatorAtRoot(string directory, string expected) =>
        Assert.Equal(expected, SaveLoadScreen.InfoPathLine(directory, "a.ems", _ => 0));

    // ---- Vorbelegtes Namensfeld --------------------------------------------------------------------------

    /// <summary>
    /// „FILENAME“ zeigt beim Öffnen den zuletzt geladenen oder gesicherten Namen mit Endung, nach einem Abbruch nichts ([ORIGINAL] DGROUP 0xA780,
    /// Datei 0x5DDC6, 0x5E7A4–0x5E801; Bild <c>pixel_laden</c> mit „FILE85.HOK“). Tippen beginnt einen neuen Namen.
    /// </summary>
    [GameDataFact]
    public void FileName_IsPresetWithLastFile_UntilCancelled()
    {
        var d = NewDriver();
        var before = StateFingerprint.Of(d.Host.View.Game);
        Assert.Equal("", Open(d, "Sichern").ShownFileName);
        SaveAs(d, "erster");
        var screen = Open(d, "Laden");
        Assert.Equal("ERSTER.EMS", screen.ShownFileName);
        d.Type("a");
        Assert.Equal("A", screen.ShownFileName);
        d.Press(Key.Escape);
        Assert.Equal("", Open(d, "Laden").ShownFileName);
        d.RightClick(5, 5);
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));

        screen = Open(d, "Laden");
        ClickEntry(d, screen, "ERSTER.ems");
        Assert.Equal("ERSTER.EMS", screen.ShownFileName);
        d.Press(Key.Enter);
        screen = Open(d, "Sichern");
        Assert.Equal("ERSTER.EMS", screen.ShownFileName);
        d.Press(Key.Backspace);
        Assert.Equal("ERSTE", screen.ShownFileName);
        d.RightClick(5, 5);
        Assert.Equal("", Open(d, "Sichern").ShownFileName);
    }

    /// <summary>
    /// Nach dem Import steht der HOK-Name da; Enter lädt wieder ihn, auch wenn es daneben einen gleichnamigen Remake-Stand gibt. Beim Sichern
    /// steht dort die Endung, die geschrieben wird.
    /// </summary>
    [GameDataFact]
    public void FileName_AfterImport_KeepsOriginalExtension()
    {
        File.Copy(HokImportAccessTests.OriginalSave("FILE85.HOK"), Path.Combine(Game, "FILE85.HOK"));
        File.WriteAllText(Path.Combine(Game, "FILE85.ems"), "kein Spielstand");
        var d = NewDriver();
        ClickEntry(d, Open(d, "Laden"), "FILE85.HOK");
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        var screen = Open(d, "Laden");
        Assert.Equal("FILE85.HOK", screen.ShownFileName);
        ClickEntry(d, screen, "FILE85.ems"); // andere Endung: erst wählen
        Assert.Equal("FILE85.EMS", screen.ShownFileName);
        ClickEntry(d, screen, "FILE85.HOK");
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Open(d, "Laden");
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        screen = Open(d, "Sichern");
        Assert.Equal("FILE85.EMS", screen.ShownFileName);
        d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5); // gemeint ist die gezeigte Datei
        Assert.True(screen.IsConfirming);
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
        Assert.EndsWith("\\DA.EMS", screen.InfoLines[0]);
    }

    /// <summary>
    /// Die Verzeichniszeile endet auch bei breiten Zeichen vor dem rechten Rahmen des Panels: gekürzt nach Zeichen (langer Pfad) und nach
    /// Pixeln (ein Pfad mit genau 38 Zeichen).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectoryLine_StaysInsidePanel(bool exactLength)
    {
        var wide = exactLength
            ? Path.Combine(Path.GetPathRoot(Path.GetFullPath(Game))!, new string('W', 38 - Path.GetPathRoot(Path.GetFullPath(Game))!.Length))
            : Path.Combine(World, new string('W', 60));
        if (exactLength)
            Assert.Equal(38, SaveFiles.DisplayPath(wide, 38).Length); // der Ordner muss dafür nicht bestehen
        else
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
