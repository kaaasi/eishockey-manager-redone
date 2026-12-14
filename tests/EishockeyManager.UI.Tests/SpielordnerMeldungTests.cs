using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Ohne Spielordner zeigt der Start die Meldung und endet nicht; gewählte Ordner werden geprüft und
/// gemerkt. Synthetische Ordner, keine Originalinhalte.
/// </summary>
public sealed class SpielordnerMeldungTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "em-meldung-" + Guid.NewGuid().ToString("N"));

    public SpielordnerMeldungTests() => Directory.CreateDirectory(_temp);

    public void Dispose() => Directory.Delete(_temp, true);

    private string Folder(string name, bool exe = true, string kb = "KB")
    {
        var root = Path.Combine(_temp, name);
        Directory.CreateDirectory(Path.Combine(root, kb));
        if (exe)
            File.WriteAllBytes(Path.Combine(root, "EM.EXE"), []);
        return root;
    }

    private GameFolderNotice Notice(Func<string?>? picker = null) =>
        new("Kein 'gamedata'-Ordner mit den Originaldateien gefunden. Siehe README.", picker, Path.Combine(_temp, "gemerkt.txt"));

    private static InputState Click(int x, int y) => new() { MouseX = x, MouseY = y, LeftClick = true };

    /// <summary>Startlogik: ohne Daten gibt es eine Meldung, keine Ausnahme und kein Ende (vorher Rückgabe 1 ohne Fenster).</summary>
    [Fact]
    public void WithoutGameDataStartGivesNoticeAndKeepsRunning()
    {
        Assert.Null(GameData.TryLocate(null, out var problem, Path.Combine(_temp, "nix.txt"), "", programFolders: false));
        var notice = new GameFolderNotice(problem, null, Path.Combine(_temp, "gemerkt.txt"));

        for (var frame = 0; frame < 100; frame++)
            notice.Update(new InputState());

        Assert.False(notice.ExitRequested);
        Assert.Null(notice.Chosen);
    }

    [Fact]
    public void NoticeDrawsTextAndMentionsReadme()
    {
        var notice = Notice();
        var surface = new Surface();
        notice.Draw(surface);

        Assert.True(surface.Pixels.Count(p => p != 0) > 2000, "Fenster gezeichnet");
        Assert.True(surface.Pixels.Distinct().Count() >= 4, "Rahmen, Text, Titel, Knopf");
        Assert.Contains(GameFolderNotice.Wrap("Siehe README, Abschnitt"), l => l.Contains("README"));

        if (Environment.GetEnvironmentVariable("EM_SCREENSHOT_DIR") is { Length: > 0 } dir) // Bildschirmfoto für den PR (nicht eingecheckt)
        {
            Directory.CreateDirectory(dir);
            IndexedPngWriter.Save(Path.Combine(dir, "spielordner-meldung.png"), surface.ToImage(), surface.Palette);
        }
    }

    [Fact]
    public void EscapeAndQuitButtonEnd()
    {
        var byKey = Notice();
        var input = new InputState();
        input.Keys.Add(Key.Escape);
        byKey.Update(input);
        Assert.True(byKey.ExitRequested);

        var byButton = Notice();
        byButton.Update(Click(200, 195));
        Assert.True(byButton.ExitRequested);
    }

    /// <summary>Wartet, bis die nebenläufige Ordnerwahl übernommen ist (Update liest das Ergebnis im nächsten Bild).</summary>
    private static void Settle(GameFolderNotice notice)
    {
        for (var i = 0; i < 2000 && notice.Picking; i++)
        {
            Thread.Sleep(1);
            notice.Update(new InputState());
        }
        Assert.False(notice.Picking);
    }

    /// <summary>Die Ordnerwahl blockiert den Fensterthread nicht: Update kehrt zurück, solange die Wahl offen ist.</summary>
    [Fact]
    public void PickerRunsInBackground_UpdateReturnsWhilePickerIsOpen()
    {
        using var release = new ManualResetEventSlim();
        var folder = Folder("DOS");
        var notice = Notice(() =>
        {
            release.Wait();
            return folder;
        });
        notice.Update(Click(40, 195));
        Assert.True(notice.Picking);
        notice.Update(new InputState());
        Assert.Null(notice.Chosen);
        release.Set();
        Settle(notice);
        Assert.NotNull(notice.Chosen);
    }

    /// <summary>Die letzte Zeile passt in die Textbreite des Fensters.</summary>
    [Fact]
    public void AlternativeHint_FitsTextWidth() =>
        Assert.Single(GameFolderNotice.Wrap(GameFolderNotice.AlternativeHint));

    [Fact]
    public void PickerChoosesFolderAndRemembersItOnlyAfterRemember()
    {
        var folder = Folder("DOS");
        var notice = Notice(() => folder);
        notice.Update(Click(40, 195));
        Settle(notice);

        Assert.NotNull(notice.Chosen);
        Assert.Equal(folder, notice.Chosen!.RootDirectory);
        // Choosing alone writes nothing: the desktop host remembers only after the UI was built (review P3-1).
        Assert.Null(GameFolderSearch.ReadRemembered(Path.Combine(_temp, "gemerkt.txt")));
        notice.Remember();
        Assert.Equal(folder, GameFolderSearch.ReadRemembered(Path.Combine(_temp, "gemerkt.txt")));
        Assert.Null(notice.Error);
    }

    [Fact]
    public void EnterOpensPickerAndCancelChangesNothing()
    {
        var calls = 0;
        var notice = Notice(() =>
        {
            calls++;
            return null;
        });
        var input = new InputState();
        input.Keys.Add(Key.Enter);
        notice.Update(input);
        Settle(notice);

        Assert.Equal(1, calls);
        Assert.Null(notice.Chosen);
        Assert.False(notice.ExitRequested);
        Assert.Null(notice.Error);
    }

    [Fact]
    public void WrongFolderGivesHintAndKeepsNotice()
    {
        var notice = Notice();
        var leer = Path.Combine(_temp, "leer");
        Directory.CreateDirectory(leer);
        notice.Offer(leer);
        Assert.Null(notice.Chosen);
        Assert.Contains("kb", notice.Error);

        notice.Offer(Folder("ohneExe", exe: false));
        Assert.Null(notice.Chosen);
        Assert.Contains("em.exe", notice.Error);
        Assert.Null(GameFolderSearch.ReadRemembered(Path.Combine(_temp, "gemerkt.txt")));
    }

    [Fact]
    public void DroppedParentFolderWithGamedataIsAccepted()
    {
        var parent = Path.Combine(_temp, "eltern");
        Directory.CreateDirectory(parent);
        var inner = Folder(Path.Combine("eltern", "gamedata"), kb: "kb");
        var notice = Notice();
        notice.Offer(parent);
        Assert.Equal(inner, notice.Chosen?.RootDirectory);
    }

    [Fact]
    public void WrapSplitsLongPathsWithoutLosingText()
    {
        var path = "/sehr/langer/" + new string('x', 150);
        var lines = GameFolderNotice.Wrap("Ordner " + path);
        Assert.All(lines, l => Assert.True(l.Length <= 46));
        Assert.Equal("Ordner" + path, string.Concat(lines.Select(l => l.Replace(" ", ""))).Replace(" ", ""));
    }

    [Fact]
    public void FontKnowsGermanLettersAndFallsBack()
    {
        foreach (var c in "äöüÄÖÜß") Assert.True(EmergencyFont.Has(c));
        var surface = new Surface();
        EmergencyFont.Draw(surface, 0, 0, "☃", 7); // unbekannt → „?“
        Assert.Contains((byte)7, surface.Pixels);
    }
}
