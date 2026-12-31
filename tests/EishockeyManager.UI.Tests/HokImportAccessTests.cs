using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// (Zugang): Der Laden-Dialog listet Original-Spielstände <c>*.HOK</c> und importiert sie beim Laden
/// (<see cref="OriginalImport.TryImport"/>); eine falsche Prüfsumme zeigt „Der kleine Mogelguru“ und lädt nichts.
/// Die Spielstände kommen aus dem Referenz-Repo (<c>original/spielstaende</c>, nie im Code-Repo).
/// </summary>
public sealed class HokImportAccessTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-hoktest-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private ScreenDriver NewDriver()
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        d.StartNewGame();
        return d;
    }

    private void Copy(string name, string? target = null)
    {
        Directory.CreateDirectory(_directory);
        File.Copy(OriginalSave(name), Path.Combine(_directory, target ?? name));
    }

    private static string Saved(GameState game) => Convert.ToBase64String(SaveGame.Save(game));

    private static Rect EntryRectOf(string directory, string fileName)
    {
        var index = SaveFiles.List(directory).ToList().FindIndex(e => e.FileName == fileName);
        Assert.True(index >= 0, $"{fileName} fehlt in der Liste.");
        return SaveLoadScreen.EntryRect(index / SaveLoadScreen.RowsPerColumn, index % SaveLoadScreen.RowsPerColumn);
    }

    // ---- Dateiliste (ohne Originaldaten) ------------------------------------------------------------

    [Fact]
    public void List_MarksHokFilesAsOriginal()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllBytes(Path.Combine(_directory, "B.ems"), []);
        File.WriteAllBytes(Path.Combine(_directory, "FILE05.HOK"), []);
        File.WriteAllBytes(Path.Combine(_directory, "file16a.hok"), []);
        File.WriteAllBytes(Path.Combine(_directory, "ZUVIELEZEICHEN.HOK"), []);
        var list = SaveFiles.List(_directory).Skip(2).ToList(); // ohne „.“ und „..“
        Assert.Equal(["B.ems", "FILE05.HOK", "file16a.hok", "ZUVIELEZEICHEN.HOK"], list.Select(e => e.FileName));
        Assert.Equal([SaveEntryKind.Save, SaveEntryKind.Original, SaveEntryKind.Original, SaveEntryKind.Other], list.Select(e => e.Kind));
        Assert.Equal("FILE16A", list[2].BaseName);
    }

    [Fact]
    public void TryImport_RejectsNonOriginalData_WithoutChecksumFlag()
    {
        var result = OriginalImport.TryImport(new byte[100], ClubDatabaseStub, 1);
        Assert.False(result.Success);
        Assert.False(result.ChecksumError);
        Assert.False(string.IsNullOrEmpty(result.Error));
    }

    // Die Datenbank wird bei einer zu kurzen Datei nicht gebraucht.
    private static ClubDatabase ClubDatabaseStub => null!;

    // ---- Laden-Dialog mit Originaldaten -------------------------------------------------------------

    [GameDataFact]
    public void LoadDialog_ImportsHok_ByTypedName()
    {
        Copy("FILE05.HOK");
        var d = NewDriver();
        var expected = OriginalImport.Load(OriginalSave("FILE05.HOK"), d.Host.Assets.Database, d.Host.Seed!.Value);
        expected.OnMainMenu(expected.ActiveManager, isReturn: false); // Aufbau des Hauptmenüs

        d.OpenTile("Laden");
        d.Type("file05");
        d.Press(Key.Enter);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(Saved(expected), Saved(d.Host.View.Game));
        Assert.Contains("20. Sept.  1993", d.Host.View.Game.DateText);
    }

    /// <summary>
    /// Ohne vorgegebene Saat (<see cref="ScreenHost.Seed"/> leer, Desktop-Standard) startet der Import beide Original-Ströme mit
    /// <c>time(0)</c> der DOS-Uhr (<see cref="OriginalClock.Now"/>) wie beim neuen Spiel, nicht mit der Systemlaufzeit. Erwartet
    /// wird ein Treffer unter den Uhrsekunden unmittelbar vor und nach Enter.
    /// </summary>
    [GameDataFact]
    public void LoadDialog_ImportsHok_WithoutSeed_UsesDosClock()
    {
        Copy("FILE05.HOK");
        var d = NewDriver();
        d.Host.Seed = null;
        var database = d.Host.Assets.Database;
        d.OpenTile("Laden");
        d.Type("file05");

        var before = DateTime.Now;
        d.Press(Key.Enter);
        var after = DateTime.Now;

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        var actual = Saved(d.Host.View.Game);
        var candidates = new List<int>();
        for (var t = before.AddTicks(-(before.Ticks % TimeSpan.TicksPerSecond)); t <= after; t = t.AddSeconds(1))
            candidates.Add(OriginalClock.Seed(t));
        var matches = candidates.Distinct().Count(seed =>
        {
            var expected = OriginalImport.Load(OriginalSave("FILE05.HOK"), database, seed);
            expected.OnMainMenu(expected.ActiveManager, isReturn: false); // Aufbau des Hauptmenüs
            return Saved(expected) == actual;
        });
        Assert.Equal(1, matches);
    }

    [GameDataFact]
    public void LoadDialog_ImportsHok_ByClickTwice()
    {
        Copy("FILE29.HOK");
        var d = NewDriver();
        d.OpenTile("Laden");
        var rect = EntryRectOf(_directory, "FILE29.HOK");
        d.Click(rect.X + 3, rect.Y + 3);
        Assert.Equal("FILE29", Assert.IsType<SaveLoadScreen>(d.Host.Current).FileName);
        d.Click(rect.X + 3, rect.Y + 3);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal("dsfs", d.Host.View.Game.Managers[0].Name);
    }

    /// <summary>Gleicher Name als Remake- und Original-Spielstand: Tippen lädt den Remake-Stand, der Klick auf den HOK-Eintrag den HOK.</summary>
    [GameDataFact]
    public void SameName_TypedLoadsRemakeSave_ClickOnHokImports()
    {
        var d = NewDriver();
        d.OpenTile("Sichern");
        d.Type("file05");
        d.Press(Key.Enter);
        var remake = Saved(d.Host.View.Game);
        Copy("FILE05.HOK");

        d.OpenTile("Laden");
        d.Type("file05");
        d.Press(Key.Enter);
        Assert.Equal(remake, Saved(d.Host.View.Game));

        d.OpenTile("Laden");
        var rect = EntryRectOf(_directory, "FILE05.HOK");
        d.Click(rect.X + 3, rect.Y + 3);
        d.Click(rect.X + 3, rect.Y + 3);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.NotEqual(remake, Saved(d.Host.View.Game));
        Assert.Contains("20. Sept.  1993", d.Host.View.Game.DateText);
    }

    /// <summary>
    /// (M45): Name getippt, dann **ein** Klick auf den gleichnamigen HOK-Eintrag → der angeklickte HOK wird importiert,
    /// nicht der gleichnamige Remake-Stand (<c>_selected</c> muss beim Ausführen auf den Eintrag zeigen).
    /// </summary>
    [GameDataFact]
    public void SameName_TypedThenSingleClickOnHok_Imports()
    {
        var d = NewDriver();
        d.OpenTile("Sichern");
        d.Type("file05");
        d.Press(Key.Enter);
        var remake = Saved(d.Host.View.Game);
        Copy("FILE05.HOK");

        d.OpenTile("Laden");
        d.Type("file05");
        var rect = EntryRectOf(_directory, "FILE05.HOK");
        d.Click(rect.X + 3, rect.Y + 3);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.NotEqual(remake, Saved(d.Host.View.Game));
        Assert.Contains("20. Sept.  1993", d.Host.View.Game.DateText);
    }

    /// <summary>[ORIGINAL] KAPUTT.HOK zeigt im Original „Der kleine Mogelguru“ (Bild kaputt_mogelguru.png); geladen wird nichts.</summary>
    [GameDataFact]
    public void ChecksumError_ShowsMogelguru_AndKeepsRunningGame()
    {
        Copy("KAPUTT.HOK");
        var d = NewDriver();
        var before = Saved(d.Host.View.Game);

        d.OpenTile("Laden");
        d.Type("kaputt");
        d.Press(Key.Enter);
        Assert.IsType<MogelguruScreen>(d.Host.Current);
        Assert.Equal(before, Saved(d.Host.View.Game));

        d.Click(160, 120);
        Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Equal(before, Saved(d.Host.View.Game));
    }

    /// <summary>
    /// Kommt oder verschwindet eine Datei, während „Der kleine Mogelguru“ steht, rückt die Liste nach. Die Markierung bleibt bei der
    /// gewählten Datei, und ein einzelner Klick auf eine andere wählt nur (vorher zeigte die alte Nummer auf eine andere Datei, die der erste Klick
    /// sofort lud oder beim Sichern überschreiben wollte).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AfterMogelguru_ListChanged_SelectionFollowsFile(bool added)
    {
        Copy("FILE05.HOK");
        Copy("FILE11.HOK");
        Copy("KAPUTT.HOK");
        File.Copy(OriginalSave("FILE11.HOK"), Path.Combine(_directory, "ZULETZT.HOK"));
        var d = NewDriver();
        var before = Saved(d.Host.View.Game);
        void Click(string name)
        {
            var rect = EntryRectOf(_directory, name);
            d.Click(rect.X + 3, rect.Y + 3);
        }

        d.OpenTile("Laden");
        Click("KAPUTT.HOK");
        Click("KAPUTT.HOK");
        Assert.IsType<MogelguruScreen>(d.Host.Current);
        if (added)
            File.Copy(OriginalSave("FILE11.HOK"), Path.Combine(_directory, "ANFANG.HOK"));
        else
            File.Delete(Path.Combine(_directory, "FILE05.HOK"));
        d.Click(160, 120);

        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Equal("KAPUTT.HOK", screen.SelectedFileName);
        Click(added ? "FILE11.HOK" : "ZULETZT.HOK"); // steht jetzt an der alten Stelle von KAPUTT.HOK
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(added ? "FILE11.HOK" : "ZULETZT.HOK", screen.SelectedFileName);
        Assert.Equal(before, Saved(d.Host.View.Game));
    }

    /// <summary>Ist die gewählte Datei selbst weg, ist nichts mehr markiert; ihr Name bleibt im Feld.</summary>
    [GameDataFact]
    public void AfterMogelguru_SelectedFileGone_NothingSelected()
    {
        Copy("KAPUTT.HOK");
        File.Copy(OriginalSave("FILE11.HOK"), Path.Combine(_directory, "ZULETZT.HOK"));
        var d = NewDriver();
        d.OpenTile("Laden");
        var rect = EntryRectOf(_directory, "KAPUTT.HOK");
        d.Click(rect.X + 3, rect.Y + 3);
        d.Click(rect.X + 3, rect.Y + 3);
        File.Delete(Path.Combine(_directory, "KAPUTT.HOK"));
        d.Click(160, 120);

        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Null(screen.SelectedFileName);
        Assert.Equal("KAPUTT.HOK", screen.ShownFileName);
        d.Click(rect.X + 3, rect.Y + 3); // jetzt ZULETZT.HOK
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("ZULETZT.HOK", screen.SelectedFileName);
    }

    /// <summary>
    /// Verschwindet der gezeigte Unterordner, während „Der kleine Mogelguru“ steht, gilt wieder der Spielstandordner. Eine Datei gleichen Namens
    /// dort ist eine andere: Der erste Klick wählt sie nur, der zweite lädt sie.
    /// </summary>
    [GameDataFact]
    public void AfterMogelguru_FolderGone_SameNameInSaveFolderIsOnlySelected()
    {
        var sub = Path.Combine(_directory, "SUB");
        Copy("FILE11.HOK", "KAPUTT.HOK"); // gültiger Stand unter dem Namen der beschädigten Datei
        Directory.CreateDirectory(sub);
        File.Copy(OriginalSave("KAPUTT.HOK"), Path.Combine(sub, "KAPUTT.HOK"));
        var d = NewDriver();
        var before = Saved(d.Host.View.Game);
        void Click(string directory, string name)
        {
            var rect = EntryRectOf(directory, name);
            d.Click(rect.X + 3, rect.Y + 3);
        }

        d.OpenTile("Laden");
        Click(_directory, "SUB");
        Click(sub, "KAPUTT.HOK");
        Click(sub, "KAPUTT.HOK");
        Assert.IsType<MogelguruScreen>(d.Host.Current);
        Directory.Delete(sub, recursive: true);
        d.Click(160, 120);

        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Equal(_directory, screen.Directory);
        Assert.Null(screen.SelectedFileName);
        Assert.Equal("", screen.ShownFileName);
        Click(_directory, "KAPUTT.HOK");
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("KAPUTT.HOK", screen.SelectedFileName);
        Assert.Equal(before, Saved(d.Host.View.Game));
        Click(_directory, "KAPUTT.HOK");
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    [GameDataFact]
    public void TryImport_FlagsChecksumError_AndImportsValidSave()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var broken = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("KAPUTT.HOK")), database, 1);
        Assert.True(broken.ChecksumError);
        Assert.Null(broken.Game);

        var ok = OriginalImport.TryImport(File.ReadAllBytes(OriginalSave("FILE11.HOK")), database, 1);
        Assert.True(ok.Success, ok.Error);
        Assert.Null(ok.Error);
    }

    /// <summary>
    /// Auch der Speichern-Dialog übernimmt den Namen eines Original-Spielstands (0x5E66A–0x5E6AA ohne Abfrage des Modus). Sichern schreibt daneben
    /// die eigene <c>.ems</c> und überschreibt nie eine <c>*.HOK</c>; vor einer vorhandenen <c>.ems</c> steht die Rückfrage. Dabei nennt
    /// „FILENAME“ die Datei, die überschrieben wird, und die Liste hebt sie hervor, auch noch nach „Bloß nicht !“.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE05.HOK", "FILE05.ems", false)]
    [InlineData("file05.hok", "FILE05.ems", true)]
    [InlineData("FILE05.ems.HOK", "FILE05.ems", false)]
    public void SaveDialog_SelectsHok_ButNeverOverwritesIt(string hok, string written, bool enter)
    {
        Copy("FILE05.HOK", hok);
        var original = File.ReadAllBytes(Path.Combine(_directory, hok));
        var d = NewDriver();
        for (var round = 0; round < 2; round++)
        {
            d.OpenTile("Sichern");
            var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
            var rect = EntryRectOf(_directory, hok);
            d.Click(rect.X + 3, rect.Y + 3);
            Assert.Equal(hok.ToUpperInvariant(), screen.ShownFileName);
            Assert.Same(screen, d.Host.Current);
            if (enter)
                d.Press(Key.Enter);
            else
                d.Click(rect.X + 3, rect.Y + 3);
            Assert.Equal(round == 0 ? null : written.ToUpperInvariant(), screen.ConfirmFileName);
            if (round == 1)
            {
                Assert.Equal(written.ToUpperInvariant(), screen.ShownFileName);
                var before = File.ReadAllBytes(Path.Combine(_directory, written));
                d.Click(OriginalDialog.RightButton.X + 5, OriginalDialog.RightButton.Y + 5);
                Assert.Equal(written.ToUpperInvariant(), screen.ShownFileName);
                Assert.True(IsHighlighted(d, EntryRectOf(_directory, written)));
                Assert.False(IsHighlighted(d, rect));
                Assert.Equal(before, File.ReadAllBytes(Path.Combine(_directory, written)));
                d.Press(Key.Enter);
                Assert.Equal(written.ToUpperInvariant(), screen.ConfirmFileName);
                d.Click(OriginalDialog.LeftButton.X + 5, OriginalDialog.LeftButton.Y + 5);
            }
            Assert.IsType<MainMenuScreen>(d.Host.Current);
            Assert.Equal(original, File.ReadAllBytes(Path.Combine(_directory, hok)));
            Assert.NotNull(SaveGame.Load(File.ReadAllBytes(Path.Combine(_directory, written))).Game);
            Assert.Equal(2, Directory.GetFiles(_directory).Length);
        }
    }

    /// <summary>
    /// Nach dem Laden eines Original-Spielstands ist beim Sichern die vorhandene eigene Datei vorbelegt, auch in anderer Schreibweise; es entsteht keine
    /// zweite zum selben Namen.
    /// </summary>
    [GameDataFact]
    public void SaveDialog_AfterLoadingHok_PresetsExistingFileInAnyCase()
    {
        Copy("FILE05.HOK");
        var own = Path.Combine(_directory, "file05.ems");
        File.WriteAllText(own, "alt");
        var d = NewDriver();
        d.OpenTile("Laden");
        var rect = EntryRectOf(_directory, "FILE05.HOK");
        d.Click(rect.X + 3, rect.Y + 3);
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        d.OpenTile("Sichern");
        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Equal("FILE05.EMS", screen.ShownFileName);
        d.Press(Key.Enter);
        Assert.True(screen.IsConfirming);
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.NotNull(SaveGame.Load(File.ReadAllBytes(own)).Game);
        Assert.Equal(2, Directory.GetFiles(_directory).Length);
    }

    /// <summary>Ein getippter Name ohne Endung bleibt nach „Bloß nicht !“ stehen und lässt sich weiter ergänzen.</summary>
    [GameDataFact]
    public void SaveDialog_TypedName_StaysEditableAfterNo()
    {
        var d = NewDriver();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "SPIEL.ems"), "alt");
        d.OpenTile("Sichern");
        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        d.Type("spiel");
        d.Press(Key.Enter);
        Assert.Equal("SPIEL.EMS", screen.ConfirmFileName);
        d.Press(Key.Escape);
        d.Type("2");
        Assert.Equal("SPIEL2", screen.ShownFileName);
    }

    private static bool IsHighlighted(ScreenDriver d, Rect entry)
    {
        for (var y = entry.Y; y < entry.Bottom; y++)
            for (var x = entry.X; x < entry.Right; x++)
                if (d.Surface.Pixels[y * Surface.Width + x] == Colors.White)
                    return true;
        return false;
    }

    /// <summary>
    /// Ordner mit den Original-Spielständen: <c>EM_SAVEGAMES</c> oder <c>spielstaende</c> neben dem (aufgelösten) Ordner
    /// <c>gamedata</c> (wie <c>OriginalImportTests</c>).
    /// </summary>
    internal static string OriginalSave(string name)
    {
        var folder = Environment.GetEnvironmentVariable("EM_SAVEGAMES");
        if (string.IsNullOrEmpty(folder))
        {
            var root = TestGameData.Load().RootDirectory;
            var real = Directory.ResolveLinkTarget(root.TrimEnd('/', '\\'), true)?.FullName ?? root;
            folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(real).TrimEnd('/', '\\'))!, "spielstaende");
        }
        var path = Path.Combine(folder, name);
        return File.Exists(path) ? path
            : throw new FileNotFoundException($"Original-Spielstand {name} fehlt in {folder} (Ordner per EM_SAVEGAMES angeben).");
    }
}
