using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Screens.Statistics;

namespace EishockeyManager.UI.Tests;

/// <summary>Die Anleitung des Pakets nennt Ordner, Dateien, Tasten und Meldungen, wie das Programm sie benutzt.</summary>
public sealed class InstallationstextTests
{
    private static string Desktop => Path.Combine(CoreAssemblies.RepositoryRoot(), "src", "EishockeyManager.Desktop");

    private static string Text => File.ReadAllText(Path.Combine(Desktop, GameData.HelpFileName));

    /// <summary>Pfad im Benutzerprofil in der Schreibweise von Windows.</summary>
    private static string InProfile(string path) =>
        "%APPDATA%\\" + Path.GetRelativePath(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), path).Replace('/', '\\');

    [Fact]
    public void NamesFoldersAndFilesOfTheProgram()
    {
        var text = Text;
        Assert.Contains(InProfile(SaveContext.UserDirectory), text);
        var host = new ScreenHost(null!);
        SaveContext.For(host).Directory = SaveContext.UserDirectory;
        Assert.Contains(InProfile(HighscoreStore.For(host).Directory!), text);
        Assert.Contains(InProfile(GameFolderSearch.DefaultRememberedFile), text);
        Assert.Contains(InProfile(GameSettings.DefaultPath), text);
        Assert.Contains(Path.GetFileName(SaveFiles.PathOf("", SaveFiles.AutoSaveBaseName)), text);
        Assert.Contains($"\"{BugReportWriter.FolderName}\"", text);
        Assert.Contains($"\"{GameData.FolderName}\"", text);
        Assert.Contains(GameFolderSearch.EnvironmentVariable, text);
    }

    /// <summary>Tasten und Meldung stehen als feste Werte im Programm; die Anleitung nennt jede Funktionstaste.</summary>
    [Fact]
    public void NamesEveryFunctionKeyAndTheStartMessage()
    {
        var text = Text;
        var keys = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(Desktop, "DesktopGame.cs")), @"XnaKeys\.(F\d+)")
            .Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.Equal(3, keys.Count);
        Assert.All(keys, key => Assert.Contains($"\n  {key} ", text));
        var notice = File.ReadAllText(Path.Combine(CoreAssemblies.RepositoryRoot(), "src", "EishockeyManager.UI", "Screens", "GameFolderNotice.cs"));
        foreach (var shown in new[] { "\"Spielordner fehlt oder ist unvollständig\"", "\"Ordner wählen\"" })
        {
            Assert.Contains(shown, notice);
            Assert.Contains(shown, text);
        }
    }

    /// <summary>Die Startmeldung verweist auf die Datei, und das Projekt legt sie neben das Programm.</summary>
    [Fact]
    public void StartMessagePointsToTheFileInThePackage()
    {
        Assert.Contains(GameData.HelpFileName, GameData.Hint);
        Assert.Contains(GameData.HelpFileName, GameFolderNotice.AlternativeHint);
        Assert.Contains($"<Content Include=\"{GameData.HelpFileName}\" CopyToOutputDirectory=\"PreserveNewest\" />",
            File.ReadAllText(Path.Combine(Desktop, "EishockeyManager.Desktop.csproj")));
    }
}
