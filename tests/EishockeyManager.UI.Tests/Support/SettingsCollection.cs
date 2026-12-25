using EishockeyManager.UI.Screens;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Tests, die <see cref="GameSettings.Current"/> ändern. Die Einstellungen gelten für den ganzen Prozess, und jeder Fehlerbericht und jedes
/// automatische Speichern liest sie: Diese Tests laufen deshalb nie gleichzeitig mit anderen und stellen den Stand danach wieder her.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SettingsCollection
{
    public const string Name = "Einstellungen";

    /// <summary>Gelten die Standardwerte, auf die sich alle übrigen Tests verlassen?</summary>
    public static void AssertDefaults()
    {
        var (current, defaults) = (GameSettings.Current, new GameSettings());
        Assert.Equal((defaults.EffectsVolume, defaults.Fullscreen, defaults.AutoSave, null),
            (current.EffectsVolume, current.Fullscreen, current.AutoSave, GameSettings.StorePath));
    }
}
