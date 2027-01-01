using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>Unvollständige oder beschädigte Kopien der Originaldateien: Die Ordnerwahl lehnt sie ab, statt das Spiel abstürzen zu lassen.</summary>
public sealed class SpielordnerUnvollstaendigTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "em-unvollstaendig-" + Guid.NewGuid().ToString("N"));

    public SpielordnerUnvollstaendigTests() => Directory.CreateDirectory(_temp);

    public void Dispose() => Directory.Delete(_temp, true);

    private GameFolderNotice Offer(string folder)
    {
        var notice = new GameFolderNotice("", _ => null, Path.Combine(_temp, "gemerkt.txt"));
        notice.Offer(folder);
        return notice;
    }

    private void AssertRejected(string folder, string name)
    {
        var notice = Offer(folder);
        Assert.Null(notice.Chosen);
        Assert.Contains(name, notice.Error);
        Assert.False(notice.ExitRequested);
        notice.Remember();
        Assert.Null(GameFolderSearch.ReadRemembered(Path.Combine(_temp, "gemerkt.txt")));
    }

    [Fact]
    public void EmptyKb_IsRejectedWithFileNames()
    {
        var folder = SyntheticGameFolder.Create(Path.Combine(_temp, "leer"));
        foreach (var file in Directory.GetFiles(Path.Combine(folder, "kb")))
            File.Delete(file);
        AssertRejected(folder, "kb\\");
    }

    [Theory]
    [InlineData("kb/197.vga", "kb\\197.vga")]
    [InlineData("kb/80.vga", "kb\\80.vga")]
    [InlineData("kb/23.vga", "kb\\23.vga")]
    [InlineData("em.exe", "em.exe")]
    public void MissingEmptyOrHalfFile_IsRejectedByName(string file, string shown)
    {
        var folder = SyntheticGameFolder.Create(Path.Combine(_temp, "einzeln"));
        var path = Path.Combine(folder, file);
        var content = File.ReadAllBytes(path);
        Assert.NotNull(Offer(folder).Chosen);

        File.WriteAllBytes(path, []);
        AssertRejected(folder, shown);
        File.WriteAllBytes(path, content[..(content.Length / 2)]);
        AssertRejected(folder, shown);
        File.Delete(path);
        AssertRejected(folder, shown);

        File.WriteAllBytes(path, content);
        Assert.NotNull(Offer(folder).Chosen);
    }

    /// <summary>Schriften aus einer gekürzten em.exe: an jeder Schnittstelle <see cref="InvalidDataException"/>, die der Start abfängt.</summary>
    [Fact]
    public void FontsFromCutExe_ThrowInvalidData()
    {
        var exe = SyntheticGameFolder.Exe();
        var path = Path.Combine(_temp, "em.exe");
        foreach (var length in new[] { 0, 1, 0x1F, 0x20, 30_000, 0xBBF0, 0xBC10, 0xBC10 + 0x6CD, 0xBC10 + 0x6D1, 0xBC10 + 0x802, 0xBC10 + 0x850, 0xBC10 + 0x900, 0xBC10 + 0x903 })
        {
            File.WriteAllBytes(path, exe[..length]);
            Assert.Throws<InvalidDataException>(() => BitmapFont.LoadFromExe(path, FontKind.Mini));
        }
    }
}
