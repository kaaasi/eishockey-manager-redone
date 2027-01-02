using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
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
        var root = SyntheticGameFolder.Create(Path.Combine(_temp, name), kb);
        if (!exe)
            File.Delete(Path.Combine(root, "EM.EXE"));
        return root;
    }

    private GameFolderNotice Notice(Func<string?>? picker = null) => Notice(picker is null ? null : _ => picker());

    private GameFolderNotice Notice(Func<CancellationToken, string?>? picker) =>
        new("Kein 'gamedata'-Ordner mit den Originaldateien gefunden. " + GameData.Hint, picker, Path.Combine(_temp, "gemerkt.txt"));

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
    public void NoticeDrawsTextAndMentionsHelpFile()
    {
        var notice = Notice();
        var surface = new Surface();
        notice.Draw(surface);

        Assert.True(surface.Pixels.Count(p => p != 0) > 2000, "Fenster gezeichnet");
        Assert.True(surface.Pixels.Distinct().Count() >= 4, "Rahmen, Text, Titel, Knopf");
        Assert.Contains(GameFolderNotice.Wrap(GameData.Hint), l => l.Contains("INSTALLATION.txt"));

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

    /// <summary>
    /// Wartet, bis die nebenläufige Ordnerwahl übernommen ist (Update liest das Ergebnis im nächsten Bild). Ohne Höchstzahl an
    /// Bildern: Belegen parallele Tests alle Threads des Pools, beginnt die Wahl erst Sekunden später. Endet sie nie, bricht der
    /// Hängeschutz den Lauf ab und nennt den Test.
    /// </summary>
    private static void Settle(GameFolderNotice notice)
    {
        while (notice.Picking)
        {
            Thread.Sleep(1);
            notice.Update(new InputState());
        }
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

    /// <summary>Ein Picker, der bis zum Abbruch offen bleibt (wie ein Dialog, den niemand bedient).</summary>
    private sealed class OpenDialog
    {
        public readonly ManualResetEventSlim Started = new(), Cancelled = new();

        public string? Pick(CancellationToken cancel)
        {
            Started.Set();
            if (cancel.WaitHandle.WaitOne(TimeSpan.FromSeconds(40)))
                Cancelled.Set();
            return null;
        }
    }

    /// <summary>
    /// Ein Klick ins Spielfenster verdeckt die offene Wahl: Jeder Klick und Enter holen sie wieder nach vorn, „Beenden“ beendet, und ohne offene
    /// Wahl geschieht nichts.
    /// </summary>
    [Fact]
    public void ClickWhilePicking_RaisesPicker()
    {
        var dialog = new OpenDialog();
        var raised = 0;
        using var notice = new GameFolderNotice("", dialog.Pick, Path.Combine(_temp, "gemerkt.txt"), raisePicker: () => raised++);
        notice.Update(Click(100, 100));
        notice.Update(Click(40, 195));
        Assert.True(notice.Picking);
        Assert.Equal(0, raised);

        notice.Update(new InputState());
        Assert.Equal(0, raised);
        notice.Update(Click(40, 195)); // „Wahl läuft ...“
        notice.Update(Click(100, 100));
        var enter = new InputState();
        enter.Keys.Add(Key.Enter);
        notice.Update(enter);
        Assert.Equal(3, raised);
        Assert.True(notice.Picking);

        notice.Update(Click(200, 195));
        Assert.True(notice.ExitRequested);
        Assert.Equal(3, raised);
    }

    /// <summary>Das Programm übergibt der Meldung die Ordnerwahl samt dem Weg, sie nach vorn zu holen; ohne ihn bliebe sie verdeckt.</summary>
    [Fact]
    public void DesktopGame_PassesRaisePicker()
    {
        var source = File.ReadAllText(Path.Combine(CoreAssemblies.RepositoryRoot(), "src", "EishockeyManager.Desktop", "DesktopGame.cs"));
        var calls = System.Text.RegularExpressions.Regex.Matches(source, @"new GameFolderNotice\(.*\);");
        Assert.All(calls, c => Assert.Contains("raisePicker: FolderPicker.BringToFront", c.Value));
        Assert.Single(calls);
    }

    /// <summary>Zeichen, die der eingebauten Schrift fehlen, erscheinen in der Startmeldung vereinfacht statt als Lücke.</summary>
    [Fact]
    public void Wrap_ReplacesCharactersTheFontLacks()
    {
        const string text = "„kb“ fehlt – siehe ‚Köln‘ …";
        Assert.Contains(text, c => !EmergencyFont.Has(c));
        var line = Assert.Single(GameFolderNotice.Wrap(text));
        Assert.Equal("\"kb\" fehlt - siehe 'Köln' ...", line);
        Assert.All(line, c => Assert.True(EmergencyFont.Has(c)));
    }

    /// <summary>Beenden bei offener Wahl bricht die Wahl ab, damit kein Dialog ohne Fenster offen bleibt.</summary>
    [Fact]
    public void EscapeWhilePicking_CancelsPicker()
    {
        var dialog = new OpenDialog();
        var notice = Notice(dialog.Pick);
        notice.Update(Click(40, 195));
        Assert.True(notice.Picking);
        dialog.Started.Wait(); // Dialog ist offen; Beginn ohne Frist wie in Settle

        var input = new InputState();
        input.Keys.Add(Key.Escape);
        notice.Update(input);

        Assert.True(notice.ExitRequested);
        Assert.True(dialog.Cancelled.Wait(TimeSpan.FromSeconds(30)), "Wahl nicht abgebrochen");
    }

    /// <summary>Schließt der Nutzer das Fenster selbst (ohne Beenden-Knopf), bricht Dispose die offene Wahl ab.</summary>
    [Fact]
    public void DisposeWhilePicking_CancelsPicker()
    {
        var dialog = new OpenDialog();
        var notice = Notice(dialog.Pick);
        notice.Update(Click(40, 195));
        Assert.True(notice.Picking);
        dialog.Started.Wait(); // ohne Frist wie in Settle

        notice.Dispose();

        Assert.True(dialog.Cancelled.Wait(TimeSpan.FromSeconds(30)), "Wahl nicht abgebrochen");
    }

    /// <summary>Auch lange Meldungen (Pfad als Startargument, Hinweis zur Wahl) enden über den Knöpfen.</summary>
    [Fact]
    public void LongProblemAndError_StayAboveButtons()
    {
        var path = @"C:\Users\Spieler\Documents\Spiele\Eishockey Manager\Sicherung";
        Assert.Null(GameData.TryLocate(path, out var problem, Path.Combine(_temp, "nix.txt"), "", programFolders: false));
        var notice = new GameFolderNotice(problem, _ => null, Path.Combine(_temp, "gemerkt.txt"));
        notice.Offer(Path.Combine(_temp, "gibt-es-nicht-und-hat-einen-langen-namen"));
        Assert.NotNull(notice.Error);

        var surface = new Surface();
        notice.Draw(surface);
        if (Environment.GetEnvironmentVariable("EM_SCREENSHOT_DIR") is { Length: > 0 } dir) // Bildschirmfoto für den PR (nicht eingecheckt)
        {
            Directory.CreateDirectory(dir);
            IndexedPngWriter.Save(Path.Combine(dir, "spielordner-meldung-lang.png"), surface.ToImage(), surface.Palette);
        }

        const byte warning = 4;
        var lowest = Enumerable.Range(0, Surface.Height).Last(y =>
            Enumerable.Range(0, Surface.Width).Any(x => surface.Pixels[y * Surface.Width + x] == warning));
        Assert.True(lowest < 188, $"Fehlerzeile reicht bis y={lowest}, Knöpfe beginnen bei y=188");
        Assert.All(GameFolderNotice.Wrap(notice.Error!), l => Assert.All(l, c => Assert.True(EmergencyFont.Has(c), $"Zeichen '{c}' fehlt in der Schrift")));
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
