using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Aufstellung und Taktik des Nationalteams zusammen mit dem
/// Laden/Sichern-Dialog im Menü des Bundestrainers und den Kachelsperren.
/// </summary>
public class NationalLineupSaveDialogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-integration4-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private ScreenDriver StartWorldOnly()
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        d.Click(20, 60);
        var cell = SetupScreen.HeadCell(3);
        d.Click(cell.X + 5, cell.Y + 5);
        d.Type("LetsShow");
        d.Press(Key.Enter);
        d.ChooseClub(2);
        d.Click(SetupScreen.ModeFlag.X + 5, SetupScreen.ModeFlag.Y + 5); // nur Weltkugel
        d.Click(SetupScreen.StartButton.X + 5, SetupScreen.StartButton.Y + 5);
        Assert.Equal(GameMode.WorldOnly, d.Host.View.Game.National.Mode);
        // „Los jetzt!“ springt schon zum ersten WM-Termin (Ernennung)
        Assert.NotNull(d.Host.View.Game.National.NationalCoach);
        return d;
    }

    /// <summary>
    /// Eine selbst gesetzte Aufstellung und Taktik des Nationalteams übersteht Sichern und Laden über die Kacheln
    /// im Menü des Bundestrainers (Schema 4); die Bildschirme Aufstellung/Taktik öffnen danach ohne Zustandsänderung.
    /// </summary>
    [GameDataFact]
    public void NationalLineup_SurvivesSaveLoadThroughDialog_InCoachMenu()
    {
        var d = StartWorldOnly();
        var game = d.Host.View.Game;
        var coach = game.National.NationalCoach!;
        game.National.AutoNominate(); // WM-Kader wie mit „A“ im Bildschirm „Spieler in WM-Kader“
        Assert.NotEmpty(coach.Squad);
        var keeper = coach.Squad.Select(m => m.Player).First(p => p.InjuredGames == 0 && p.SuspendedGames == 0);
        var slot = new LineupSlot(0, keeper.Role, 0);
        if (coach.Formation[slot] is not null)
            coach.ClearSlot(slot);
        Assert.Equal(LineupResult.Assigned, coach.Assign(slot, keeper));
        // A009: Der Eingriff schaltet „automatisch aufstellen“ nur für den Zug ab (0x37F); erst das Weiterschalten sichert
        // es (0x380 := 0x37F). Ohne das stellte der Neubeginn des Zugs nach dem Laden wieder auf (0x37F := 0x380, FILE47).
        d.PlayMatchDay();
        Assert.False(coach.AutoLineupEnabled);
        Assert.Same(keeper, coach.Formation[slot]);
        coach.Tactics.AttackMode = TacticMode.Semi;
        var strength = game.National.NationalMatchStrength(NationalTeams.Germany);
        var saved = Convert.ToBase64String(SaveGame.Save(game));

        d.OpenTile("Sichern");
        d.Type("nt4");
        d.Press(Key.Enter);
        d.PlayMatchDay();
        d.OpenTile("Laden");
        d.Type("nt4");
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);

        var loaded = d.Host.View.Game;
        // Das Laden selbst ändert nur die Sicherung des Schalters „WM-Spiele“ (Datei 0x5541F), nicht das Nationalkonto.
        var expected = SaveGame.Load(Convert.FromBase64String(saved)).Game!;
        Assert.Equal(expected.National.NationalAccount, loaded.National.NationalAccount);
        expected.National.ReappointNationalCoachAfterLoad();
        Assert.Equal(Convert.ToBase64String(SaveGame.Save(expected)), Convert.ToBase64String(SaveGame.Save(loaded)));
        Assert.Same(loaded.National.NationalCoach!.Formation[slot],
            loaded.National.NationalCoach.Squad.Select(m => m.Player).Single(p => p.Id == keeper.Id));
        Assert.Equal(TacticMode.Semi, loaded.National.NationalCoach.Tactics.AttackMode);
        Assert.Equal(strength, loaded.National.NationalMatchStrength(NationalTeams.Germany));

        // Das Verlassen schreibt ohne Bedingung (0x952C Datei 0x41513, 0x48E62 Datei 0x48E19) – die Kern-Ereignisse
        // vorab, damit hier nur Öffnen und Laden geprüft werden (beide Ereignisse ändern beim zweiten Aufruf nichts).
        loaded.National.OnNationalLineupLeft();
        loaded.Squads.OnNationalTacticsLeft();
        var before = StateFingerprint.Of(loaded);
        foreach (var tile in new[] { "Aufstellung", "Taktik" })
        {
            d.OpenTile(tile);
            Assert.IsNotType<MainMenuScreen>(d.Host.Current);
            d.Frames(2);
            d.Press(Key.Escape);
            Assert.IsType<MainMenuScreen>(d.Host.Current);
        }
        Assert.Equal(before, StateFingerprint.Of(loaded));
    }

    /// <summary>
    /// Die neuen Sperren der Spielvorbereitung („Werbung“, „Neuer“) ändern das Menü des Bundestrainers nicht:
    /// dort ist die Reihe Manager ohnehin gesperrt (DGROUP 0x5159 + 42), Laden/Sichern bleiben frei. Ausnahme „Highscore“:
    /// im Modus 1 offen (Datei 0x45020–0x4504A, DOSBox `dosbox/nur-weltkugel/07`; Sollwert geändert).
    /// </summary>
    [GameDataFact]
    public void CoachMenu_ManagerRowLocked_SaveLoadFree_WithSetupLocks()
    {
        var d = StartWorldOnly();
        var game = d.Host.View.Game;
        foreach (var tile in MenuTiles.Small[0].Where(t => !t.IsEmpty))
            Assert.Equal(tile.Name != "Highscore", NationalMenu.IsLocked(game, tile));
        foreach (var name in new[] { "Laden", "Sichern", "Einstellungen", "Aufstellung", "Taktik" })
            Assert.False(NationalMenu.IsLocked(game, MenuTiles.Small.SelectMany(r => r).Single(t => t.Name == name)), name);
    }
}
