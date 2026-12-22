using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Mehrmals sichern und laden über den Dialog im Modus „nur Weltkugel“: Das Nationalkonto bleibt.</summary>
public sealed class WorldOnlyRepeatedLoadTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-worldonly-load-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    /// <summary>
    /// [ABWEICHUNG] Das Original bucht den Etat bei jedem Laden noch einmal (Datei 0x43B09 → 0x554A6), das Remake nur bei der Ernennung
    /// (<see cref="NationalModule.ReappointNationalCoachAfterLoad"/>).
    /// </summary>
    [GameDataFact]
    public void SaveAndLoadThroughDialog_ThreeTimes_KeepsNationalAccount()
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        setup.ToggleClubCompetitions();
        var game = NewGame.Create(d.Host.Assets.Database, setup, 3);
        game.Seasons.Continue(); // Sprung zum ersten WM-Tag, Ernennung
        Assert.True(game.National.WorldOnly);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();

        for (var load = 0; load < 3; load++)
        {
            var before = d.Host.View.Game;
            foreach (var tile in new[] { "Sichern", "Laden" })
            {
                d.OpenTile(tile);
                Assert.IsType<SaveLoadScreen>(d.Host.Current);
                d.Type("konto" + load);
                d.Press(Key.Enter);
                Assert.IsType<MainMenuScreen>(d.Host.Current);
            }
            Assert.NotSame(before, d.Host.View.Game);
            Assert.Equal(NationalCoach.FirstBudget, d.Host.View.Game.National.NationalAccount);
            Assert.Single(d.Host.View.Game.National.NationalBookings);
        }
    }
}
