using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;
using System.Reflection;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Übrige Bildschirme (Laden/Speichern, Spielvorbereitung, Saisonende, Optionen, oberste Ebene) auf der Session nach
/// <c>docs/analyse/p8-muster.md</c>: nur neue Signaturen; Ersetzen (neues Spiel, Laden, Import, Spielende) und Aktionen (Optionen,
/// „Neuer“, Saisonwechsel) laufen über <see cref="ScreenHost.Session"/>, ohne Rücksprung und ohne Wechsel des Objekts.
/// </summary>
public sealed class SessionRestGruppeTests : IDisposable
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>Bildschirme der obersten Ebene, die anderen Spuren gehören (Hauptmenü: Kern; Tabelle; Spieltag).</summary>
    private static readonly Type[] OtherGroups = [typeof(MainMenuScreen), typeof(TableScreen), typeof(MatchDayScreen)];

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-p8-rest-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static List<Type> GroupTypes() =>
        ScreenReflection.AllScreenTypes()
            .Where(t => t.Namespace is "EishockeyManager.UI.Screens" or "EishockeyManager.UI.Screens.SaveLoad")
            .Where(t => !OtherGroups.Contains(t))
            .ToList();

    public static TheoryData<Type> GroupScreens()
    {
        var data = new TheoryData<Type>();
        foreach (var type in GroupTypes())
            data.Add(type);
        return data;
    }

    private static bool Overrides(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, Declared, parameters) is { } m && m.GetBaseDefinition().DeclaringType == typeof(Screen);

    /// <summary>Kein Bildschirm der Gruppe überschreibt noch <c>Update(InputState)</c> oder <c>Draw(Surface)</c>.</summary>
    [Theory]
    [MemberData(nameof(GroupScreens))]
    public void Gruppe_NurNeueSignatur(Type screen)
    {
        Assert.False(Overrides(screen, nameof(Screen.Update), typeof(InputState)), screen.Name + ".Update(InputState)");
        Assert.False(Overrides(screen, nameof(Screen.Draw), typeof(Surface)), screen.Name + ".Draw(Surface)");
    }

    [Fact]
    public void Gruppe_EnthaeltDieBildschirmeDerSpur()
    {
        var types = GroupTypes();
        Assert.Contains(typeof(SaveLoadScreen), types);
        Assert.Contains(typeof(SetupScreen), types);
        Assert.Contains(typeof(SeasonEndSummaryScreen), types);
        Assert.Contains(typeof(GameOptionsScreen), types);
        Assert.DoesNotContain(typeof(MainMenuScreen), types);
    }

    /// <summary>Spielende: „Das wars...“ beendet die Session (<see cref="GameSession.End"/>) und zeigt den Titel.</summary>
    [Fact]
    public void Spielende_BeendetSession()
    {
        var host = new ScreenHost(null!) { Session = new GameSession(SyntheticGame()) };
        var session = host.Session!;
        var screen = new SeasonEndGameOverScreen(host, null, null);

        screen.Update(new InputState { LeftClick = true }, host.Actions);

        Assert.True(session.Ended);
        Assert.Same(session, host.Session);
        Assert.False(host.View.HasGame);
        Assert.IsType<TitleScreen>(host.Current);
    }

    private static GameState SyntheticGame()
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        return Core.NewGame.Create(Formats.ClubDatabase.Parse(data), setup, 7);
    }

    // ---- mit Originaldaten ------------------------------------------------------------------------

    private ScreenDriver NewDriver()
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        d.StartNewGame();
        return d;
    }

    /// <summary>„Los jetzt!“ legt die Session an; ihr Stand ist der neue Spielstand, ohne Rücksprung.</summary>
    [GameDataFact]
    public void NeuesSpiel_LegtSessionAn()
    {
        var d = NewDriver();
        var session = Assert.IsType<GameSession>(d.Host.Session);
        Assert.Same(session.Game, d.Host.View.GameOrNull);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(0, session.Replacements);
    }

    /// <summary>
    /// Laden über den Dialog ersetzt den Stand der Session (dieselbe Session, <see cref="GameSession.Replacements"/> + 1); Sichern
    /// liest nur (keine Aktion, kein Ersetzen).
    /// </summary>
    [GameDataFact]
    public void SichernUndLaden_UeberSession()
    {
        var d = NewDriver();
        var session = d.Host.Session!;
        var saved = SaveGame.Save(d.Host.View.Game);
        var commits = session.Commits;

        d.OpenTile("Sichern");
        d.Type("sitzung");
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(commits, session.Commits);
        Assert.Equal(0, session.Replacements);

        d.PlayMatchDay();
        var before = d.Host.View.Game;
        d.OpenTile("Laden");
        d.Type("sitzung");
        d.Press(Key.Enter);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Same(session, d.Host.Session);
        Assert.Equal(1, session.Replacements);
        Assert.Equal(0, session.Rollbacks);
        Assert.NotSame(before, d.Host.View.GameOrNull);
        Assert.Same(session.Game, d.Host.View.GameOrNull);
        Assert.Equal(saved, SaveGame.Save(d.Host.View.Game));
    }

    /// <summary>
    /// Import eines Originalspielstands über den Dialog ersetzt den Stand der Session: dieselbe Session,
    /// <see cref="GameSession.Replacements"/> = 1, kein Rücksprung; der neue Stand ist der importierte.
    /// </summary>
    [GameDataFact]
    public void Import_UeberSession()
    {
        var d = NewDriver();
        Directory.CreateDirectory(_directory);
        File.Copy(HokImportAccessTests.OriginalSave("FILE05.HOK"), Path.Combine(_directory, "FILE05.HOK"));
        var session = d.Host.Session!;
        var before = d.Host.View.Game;

        d.OpenTile("Laden");
        d.Type("file05");
        d.Press(Key.Enter);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Same(session, d.Host.Session);
        Assert.Equal(1, session.Replacements);
        Assert.Equal(0, session.Rollbacks);
        Assert.NotSame(before, d.Host.View.Game);
        Assert.Same(session.Game, d.Host.View.Game);
        Assert.Contains("20. Sept.  1993", d.Host.View.Game.DateText);
    }

    /// <summary>
    /// Optionen: jeder Klick auf einen Schalter mit Wirkung ist genau eine Aktion der Session (Wert umgeschaltet), die festen
    /// Schalter (Hintergrundgrafik, Scrolling) sind keine; zweimal umgeschaltet ist der Stand wie vorher.
    /// </summary>
    [GameDataFact]
    public void Optionen_JederSchalterEineAktion()
    {
        var d = NewDriver();
        var session = d.Host.Session!;
        var game = d.Host.View.Game;
        var saved = SaveGame.Save(game);
        d.OpenTile("Einstellungen");
        var screen = Assert.IsType<GameOptionsScreen>(d.Host.Current);

        int[] withEffect = [0, 1, 2, 3, 4, 5, 6, 7, 8, GameOptionsScreen.DebCupSwitch, 11, 12, GameOptionsScreen.ManagerDaySwitch];
        foreach (var index in withEffect)
        {
            var value = screen.SwitchValue(index);
            var commits = session.Commits;
            ScreenDriverClicks.Click(d, GameOptionsScreen.SwitchRect(index));
            Assert.Equal(commits + 1, session.Commits);
            Assert.NotEqual(value, screen.SwitchValue(index));
            ScreenDriverClicks.Click(d, GameOptionsScreen.SwitchRect(index));
            Assert.Equal(value, screen.SwitchValue(index));
        }
        foreach (var index in new[] { GameOptionsScreen.BackgroundSwitch, GameOptionsScreen.ScrollingSwitch })
        {
            var commits = session.Commits;
            ScreenDriverClicks.Click(d, GameOptionsScreen.SwitchRect(index));
            Assert.Equal(commits, session.Commits);
        }

        // Torszenen: dreistufig, je Klick eine Aktion; drei Klicks führen zurück.
        var liveMode = game.Options.LiveMode;
        for (var click = 0; click < 3; click++)
        {
            var commits = session.Commits;
            ScreenDriverClicks.Click(d, GameOptionsScreen.SwitchRect(GameOptionsScreen.GoalScenesSwitch));
            Assert.Equal(commits + 1, session.Commits);
            if (screen.MessageLines.Count > 0)
                d.Click(OriginalDialog.Window.X + 20, OriginalDialog.Window.Y + 40);
        }
        Assert.Equal(liveMode, game.Options.LiveMode);

        Assert.Same(game, d.Host.View.GameOrNull);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(saved, SaveGame.Save(game));

        // Spielgeschwindigkeit: ein Klick, eine Aktion (Regler ganz links: Wert 0).
        var speedCommits = session.Commits;
        d.Click(GameOptionsScreen.SpeedArea.X + 1, GameOptionsScreen.SpeedArea.Y + 5);
        Assert.Equal(speedCommits + 1, session.Commits);
        Assert.Equal(0, game.Options.MatchSpeed);
    }

    /// <summary>„Neuer“: „Los jetzt!“ legt alle neuen Manager in genau einer Aktion der Session an, ohne Rücksprung.</summary>
    [GameDataFact]
    public void Neuer_EineAktionDerSession()
    {
        var d = NewDriver();
        var session = d.Host.Session!;
        var game = d.Host.View.Game;
        d.OpenTile("Neuer");
        Assert.IsType<SetupScreen>(d.Host.Current);
        d.Click(20, 40 + SetupScreen.SlotPitch + 5); // neue Zeile → Kopfauswahl
        var head = SetupScreen.HeadCell(5);
        d.Click(head.X + 5, head.Y + 5);
        d.Type("Zweiter");
        d.Press(Key.Enter);
        d.Click(150, 40 + SetupScreen.SlotPitch + 5); // Logo → Vereinsauswahl
        var cell = SetupScreen.ClubCell(1);
        d.Click(cell.X + 5, cell.Y + 5);
        var commits = session.Commits;

        d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);

        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(2, game.Managers.Count);
        Assert.Same(game, d.Host.View.GameOrNull);
        Assert.Equal(0, session.Rollbacks);
        // „Los jetzt!“ ist eine Aktion; der Aufbau des Hauptmenüs danach ist keine (OnMainMenu läuft noch direkt).
        Assert.Equal(commits + 1, session.Commits);
    }

    /// <summary>
    /// Mehrsaisonprobe über die Session: vier Saisonwechsel durch die Oberfläche (Saisonende, „Ereignisse“, Verträge) ohne
    /// Rücksprung und ohne Wechsel des Objekts. Passiv: nur „Tag weiter“. Aktiv: je Saison Optionen hin und zurück und Sichern
    /// mit Laden über den Dialog (Ersetzen); danach muss der Stand gleich sein und das Spiel weiterlaufen.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mehrsaisonprobe_VierSaisonwechselUeberSession(bool active)
    {
        var d = NewDriver();
        var session = d.Host.Session!;
        var startSeason = d.Host.View.Game.Season;
        var seenSummary = 0;
        var replacements = 0;
        var lastActiveSeason = -1;
        var guard = 0;
        while (d.Host.View.Game.Seasons.History.Count < 4 || d.Host.Current is not MainMenuScreen)
        {
            Assert.True(guard++ < 40000, "Vier Saisonwechsel nicht erreicht");
            var game = d.Host.View.Game;
            // Kader halten (sonst ab Saison 3 entlassen) als Aktion der Session, nur wenn es etwas anzunehmen gibt (je Aktion ein
            // Rückfallpunkt).
            if (game.Managers.Any(m => game.Clubs[m.ClubIndex].Players.Any(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1)))
                d.Host.Actions.Do(g => SquadKeeper.KeepSquads(g));
            if (active && d.Host.Current is MainMenuScreen && game.Season != lastActiveSeason)
            {
                lastActiveSeason = game.Season;
                replacements++;
                ActiveTurn(d, game.Seasons.History.Count);
                Assert.Equal(replacements, session.Replacements);
            }
            var before = d.Host.View.GameOrNull;
            d.Advance();
            if (d.Host.Current is SeasonEndSummaryScreen)
                seenSummary++;
            Assert.Same(before, d.Host.View.GameOrNull);
        }

        Assert.Equal(4, d.Host.View.Game.Seasons.History.Count);
        Assert.Equal(startSeason + 4, d.Host.View.Game.Season);
        Assert.True(seenSummary >= 4);
        Assert.Same(session, d.Host.Session);
        Assert.Equal(0, session.Rollbacks);
        Assert.Equal(active ? 4 : 0, session.Replacements);
        Assert.False(d.Host.View.Game.Managers[0].Dismissed);
    }

    /// <summary>Aktiver Zug am ersten Tag einer Saison: Optionen hin und zurück, Sichern, Laden; der Stand bleibt gleich.</summary>
    private static void ActiveTurn(ScreenDriver d, int season)
    {
        var saved = SaveGame.Save(d.Host.View.Game);
        d.OpenTile("Einstellungen");
        var rect = GameOptionsScreen.SwitchRect(GameOptionsScreen.DebCupSwitch);
        ScreenDriverClicks.Click(d, rect);
        ScreenDriverClicks.Click(d, rect);
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);

        var name = "SAISON" + season;
        d.OpenTile("Sichern");
        d.Type(name);
        d.Press(Key.Enter);
        d.OpenTile("Laden");
        d.Type(name);
        d.Press(Key.Enter);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(saved, SaveGame.Save(d.Host.View.Game));
    }
}
