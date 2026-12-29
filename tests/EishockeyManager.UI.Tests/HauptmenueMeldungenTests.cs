using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Hauptmenü des Originals: Nachrichtenleiste als eigene Warteschleife (em.exe Datei 0x4B5F4), Zug des Bundestrainers (0x45270), Infoleiste ohne
/// eigenes Spiel (0x44F0E), Auswahl nach dem Laden (0x458F3).
/// </summary>
public class HauptmenueMeldungenTests
{
    private static (int X, int Y) Center(Rect r) => (r.X + r.W / 2, r.Y + r.H / 2);

    private static byte[] Pixels(ScreenDriver d)
    {
        d.Move(0, 239);
        return d.Surface.Pixels.ToArray();
    }

    private static (ScreenDriver Driver, GameState Game, MainMenuScreen Menu) Start()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        return (d, d.Host.View.Game, Assert.IsType<MainMenuScreen>(d.Host.Current));
    }

    /// <summary>
    /// Die Leiste des Menüaufbaus steht vor Umriss und Kachelreihe (Datei 0x45291 vor 0x45297), nimmt jeden Klick und schließt nur mit der linken
    /// Taste oberhalb von y 201 (Datei 0x4B7F6–0x4B956); erst danach reagiert das Menü.
    /// </summary>
    [GameDataFact]
    public void NewsBar_BlocksMenuUntilClickAbove()
    {
        var (d, game, menu) = Start();
        menu.SelectedBigTile = 0;
        var withoutBar = Pixels(d);
        game.Finances.Notify(game.ActiveManager, "Erste", "Nachricht");
        menu.Enter();
        Assert.True(menu.NewsBarVisible);
        var withBar = Pixels(d);
        var tile = MainMenuScreen.BigTile(0);
        Assert.NotEqual(Colors.Yellow, withBar[(tile.Y + 4) * Surface.Width + tile.X + 4]);
        Assert.Equal(Colors.Yellow, withoutBar[(tile.Y + 4) * Surface.Width + tile.X + 4]);

        var (logoX, logoY) = Center(MainMenuScreen.ContinueLogo);
        var day = game.CurrentDay;
        d.RightClick(logoX, logoY);
        d.Press(Key.Up);
        Assert.True(menu.NewsBarVisible);
        Assert.Same(menu, d.Host.Current);
        d.Click(logoX, logoY); // schließt nur
        Assert.False(menu.NewsBarVisible);
        Assert.Same(menu, d.Host.Current);
        Assert.Equal(day, game.CurrentDay);
        Assert.Equal(withoutBar, Pixels(d));

        var (x, y) = Center(MainMenuScreen.BigTile(1));
        d.Click(x, y);
        Assert.Equal(1, menu.SelectedBigTile);
    }

    /// <summary>Jedes Öffnen beginnt beim ersten Satz, auch wenn die Leiste zuletzt woanders stand (Datei 0x4B68C–0x4B69C).</summary>
    [GameDataFact]
    public void NewsBar_ReopensAtFirstRecord()
    {
        var (d, game, menu) = Start();
        foreach (var line in new[] { "Erste", "Zweite", "Dritte" })
            game.Finances.Notify(game.ActiveManager, line, "Nachricht");
        menu.Enter();
        var first = NewsBar.Shown(game);
        var (upX, upY) = Center(NewsBar.ScrollUp);
        d.Click(upX, upY);
        Assert.Equal(first - 1, NewsBar.Shown(game));
        d.Click(160, 150);
        Assert.False(menu.NewsBarVisible);
        var (x, y) = Center(MainMenuScreen.ManagerHead);
        d.Click(x, y);
        Assert.True(menu.NewsBarVisible);
        Assert.Equal(first, NewsBar.Shown(game));
    }

    /// <summary>Die Leiste schließt nur oberhalb von y 201 (Datei 0x4B7F6–0x4B956); auf ihrer ersten Zeile nicht.</summary>
    [Theory]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void NewsBar_ClosesAboveItsFirstRow(int y, bool closes) =>
        Assert.Equal(closes, NewsBar.Closes(new InputState { MouseX = 160, MouseY = y, LeftClick = true }));

    /// <summary>Ein weiterer Klick auf die gewählte Kachel ändert nichts (Datei 0x45568 → 0x4569B → 0x45927).</summary>
    [GameDataFact]
    public void ClickOnSelectedTile_ChangesNothing()
    {
        var (d, _, menu) = Start();
        var (x, y) = Center(MainMenuScreen.BigTile(2));
        d.Click(x, y);
        var before = Pixels(d);
        d.Click(x, y);
        d.RightClick(x, y);
        Assert.Equal(2, menu.SelectedBigTile);
        Assert.Same(menu, d.Host.Current);
        Assert.Equal(before, Pixels(d));
    }

    /// <summary>
    /// Im Zug des Bundestrainers bleibt das Kennzeichen des Vereinsmanagers stehen, und keine Leiste erscheint (Datei 0x45270–0x45277); seine
    /// eigene Leiste ist leer (Datei 0x4B9F0). Lampe 1 zeigt dort Meldungen zu Spielern des WM-Kaders (Datei 0x42AC4–0x42B6C).
    /// </summary>
    [GameDataFact]
    public void NationalCoachTurn_KeepsMessageOfClubManager()
    {
        var (d, game, _) = Start();
        var manager = game.ActiveManager;
        game.National.AppointNationalCoach(manager);
        for (var guard = 0; !game.National.NationalTurn; guard++)
        {
            Assert.True(guard < 3000, "Kein Zug des Bundestrainers");
            SquadKeeper.KeepSquads(game);
            manager.SetMoney(Math.Max(manager.Money, 10_000_000));
            game.Continue();
        }
        game.National.AutoNominate();
        foreach (var inbox in game.Managers.Select(m => game.Finance(m).WritableInbox))
            inbox.Clear();
        Assert.False(MenuLamps.Red(game)[1]);
        game.Finances.NotifyAbout(manager, game.National.NationalCoach!.Squad[0].Player, "Angebot", "für einen Nationalspieler");
        Assert.True(manager.HasNewMessage);

        var menu = new MainMenuScreen(d.Host);
        d.Host.Show(menu);
        d.Frame();
        Assert.False(menu.NewsBarVisible);
        Assert.True(manager.HasNewMessage);
        Assert.True(MenuLamps.Red(game)[1]);

        var (x, y) = Center(MainMenuScreen.ManagerHead);
        d.Click(x, y);
        Assert.True(menu.NewsBarVisible);
        var actual = Pixels(d);
        var expected = new Surface();
        NewsBar.Draw(expected, d.Host.Assets, (Message?)null);
        for (var py = NewsBar.Area.Y; py < NewsBar.Area.Bottom; py++)
            for (var px = NewsBar.Area.X; px < NewsBar.Area.Right; px++)
                Assert.Equal(expected.Pixels[py * Surface.Width + px], actual[py * Surface.Width + px]);
        Assert.True(manager.HasNewMessage);

        game.Finance(manager).WritableInbox.Clear();
        game.Finances.NotifyAbout(manager, game.Clubs[manager.ClubIndex].Players.First(p => game.National.NationalCoach!.Squad.All(m => m.Player != p)), "Angebot", "sonst");
        Assert.False(MenuLamps.Red(game)[1]);
    }

    /// <summary>
    /// Ohne eigenes Spiel am heutigen Termin steht „Spielfrei“ und das Symbol des Termins, nicht das nächste Ligaspiel (Datei 0x44F0E–0x44FB5,
    /// Symbol 0x450A7–0x450ED).
    /// </summary>
    [GameDataFact]
    public void DayWithoutOwnMatch_IsSpielfrei_WithSymbolOfTheDay()
    {
        // Zwei Manager: Das Menü hält auch an Terminen, an denen nur einer von beiden spielt.
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Anna", Head = 2, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "Bert", Head = 7, ClubIndex = 14 });
        // Ob ein Manager früh aus Pokal und Play-offs ausscheidet, hängt am Verlauf: Saaten probieren, bis beide Symbole vorkamen, höchstens 12.
        var database = FlowTests.CreateDriver().Host.Assets.Database;
        var seen = new HashSet<Rect>();
        var wanted = new[] { SeasonInfo.IconSource(Competition.DebCup), SeasonInfo.IconSource(Competition.Playoffs) };
        for (var seed = 5; seed < 17 && !wanted.All(seen.Contains); seed++)
            PlaySeason(NewGame.Create(database, setup, seed), seen);
        Assert.All(wanted, icon => Assert.Contains(icon, seen));
    }

    /// <summary>Eine Saison; prüft an jedem Halt ohne eigenes Spiel das Symbol und sammelt es.</summary>
    private static void PlaySeason(GameState game, HashSet<Rect> seen)
    {
        ManagedSquads.PlayAtTopStrength(game);
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 3000);
            var own = game.ActiveManager.ClubIndex;
            if (game.Seasons.MatchOn(game.CurrentDay, own) is null)
            {
                Assert.Null(game.Seasons.UpcomingMatch(own));
                var events = SeasonCalendar.Events(game.CurrentDay);
                var icon = SeasonInfo.CompetitionIcon(game, null);
                if (events.HasFlag(DayEvents.EuropeanCup) && !events.HasFlag(DayEvents.Playoffs))
                    Assert.Equal(SeasonInfo.IconSource(Competition.EuropeanCup), icon);
                if (events == DayEvents.DebCup)
                    Assert.Equal(SeasonInfo.IconSource(Competition.DebCup), icon);
                if (events.HasFlag(DayEvents.Playoffs))
                    Assert.Equal(SeasonInfo.IconSource(Competition.Playoffs), icon);
                if (events != DayEvents.None)
                    seen.Add(icon);
            }
            SquadKeeper.KeepSquads(game);
            game.ActiveManager.SetMoney(Math.Max(game.ActiveManager.Money, 10_000_000));
            game.Continue();
        }
    }

    /// <summary>
    /// Aus dem Hauptmenü geladen bleibt die Kachel mit ihrer Reihe gewählt (Datei 0x458F3–0x4590F springt hinter die Vorbelegung 0x44E2C).
    /// </summary>
    [GameDataFact]
    public void LoadingFromMenu_KeepsSelectedTile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "em-auswahltest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var (d, game, _) = Start();
            var context = SaveContext.For(d.Host);
            context.Directory = directory;
            context.AutoSaveOverride = false;
            File.WriteAllBytes(Path.Combine(directory, "PROBE.ems"), SaveGame.Save(game));
            d.OpenTile("Laden");
            var load = Assert.IsType<SaveLoadScreen>(d.Host.Current);
            d.Type("PROBE");
            d.Press(Key.Enter);
            Assert.NotSame(load, d.Host.Current);
            var menu = Assert.IsType<MainMenuScreen>(d.Host.Current);
            Assert.NotSame(game, d.Host.View.Game);
            Assert.Equal(Array.FindIndex(MenuTiles.Small, r => r.Any(t => t.Name == "Laden")), menu.SelectedBigTile);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
