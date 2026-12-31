using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Spielvorbereitung bei „nur Weltkugel“ ohne Verein, Spielmodus und Namensfeld. Bewusste Abweichungen: Das Original verlangt den Verein in jedem
/// Modus (em.exe Datei 0x29617–0x29693), und sein Namensfeld öffnet keine Eingabe (0x28A8F–0x28A9C).
/// </summary>
public class SetupNurWeltkugelTests
{
    private static (ScreenDriver Driver, SetupScreen Screen) Open()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        return (d, Assert.IsType<SetupScreen>(d.Host.Current));
    }

    private static void Click(ScreenDriver d, Rect r) => d.Click(r.X + 5, r.Y + 5);

    private static void Add(ScreenDriver d, int row, int head, string name)
    {
        Click(d, SetupScreen.HeadArea(row));
        Click(d, SetupScreen.HeadCell(head));
        d.Type(name);
        d.Press(Key.Enter);
    }

    private static void Start(ScreenDriver d, bool key)
    {
        if (key)
            d.Press(Key.Enter);
        else
            Click(d, SetupScreen.StartButton);
        if (d.Host.Current is Screens.Competitions.DebCupDrawLiveScreen)
            d.Press(Key.Escape);
    }

    /// <summary>Bild der Zeile ohne Kopf: Name, Vereinsname und Wappen.</summary>
    private static byte[] NameAndLogo(ScreenDriver d, int row)
    {
        d.Move(250, 20);
        var pixels = new List<byte>();
        for (var y = 38; y < 82; y++)
            pixels.AddRange(d.Surface.Pixels.AsSpan((y + row * SetupScreen.SlotPitch) * Surface.Width + 47, 131));
        return [.. pixels];
    }

    /// <summary>„Los jetzt!“ startet ohne Verein; der Spielstart vergibt den, den der Managersatz braucht.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void NurWeltkugel_StartetOhneVerein(bool key)
    {
        var (d, screen) = Open();
        Click(d, SetupScreen.ModeFlagHit);
        Start(d, key);
        Assert.Equal("Bitte zuerst einen Manager anlegen.", screen.Message);
        Add(d, 0, 4, "Trainer");
        Start(d, key);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        var manager = Assert.Single(game.Managers);
        Assert.Equal(("Trainer", 4), (manager.Name, manager.Head));
        Assert.InRange(manager.ClubIndex, 0, NewGame.SelectableClubs - 1);
        Assert.Null(Assert.Single(game.Setup.Managers).ClubIndex);
        Assert.NotNull(game.National.NationalCoach);
    }

    /// <summary>Das Wappenfeld bleibt leer und nimmt keinen Linksklick an, in gefüllten und in leeren Zeilen; der Rechtsklick auf leere Zeilen ändert nichts.</summary>
    [GameDataFact]
    public void NurWeltkugel_WappenfeldBleibtLeerUndOhneWirkung()
    {
        var (d, screen) = Open();
        Add(d, 0, 4, "Trainer");
        Click(d, SetupScreen.ModeFlagHit);
        var without = NameAndLogo(d, 0);
        Click(d, SetupScreen.ModeFlagHit);
        d.ChooseClub(2);
        var with = NameAndLogo(d, 0);
        Assert.NotEqual(without, with);

        Click(d, SetupScreen.ModeFlagHit);
        Assert.Equal(without, NameAndLogo(d, 0));
        for (var row = 0; row < GameSetup.MaxManagers; row++)
        {
            Click(d, SetupScreen.LogoArea(row));
            if (row > 0)
                d.RightClick(SetupScreen.LogoArea(row).X + 5, SetupScreen.LogoArea(row).Y + 5);
            Assert.Equal("Trainer", Assert.Single(screen.Setup.Managers).Name);
            Assert.Equal(without, NameAndLogo(d, 0));
        }

        Click(d, SetupScreen.ModeFlagHit); // mit Fahne gilt der gewählte Verein wieder
        Assert.Equal(with, NameAndLogo(d, 0));
        Start(d, key: true);
        Assert.Equal(2, Assert.Single(d.Host.View.Game.Managers).ClubIndex);
    }

    /// <summary>Leere Zeilen: Ein Klick auf das Wappenfeld legt bei „nur Weltkugel“ nichts an.</summary>
    [GameDataFact]
    public void NurWeltkugel_WappenfeldEinerLeerenZeile_LegtNichtsAn()
    {
        var (d, screen) = Open();
        Click(d, SetupScreen.ModeFlagHit);
        for (var row = 0; row < GameSetup.MaxManagers; row++)
        {
            Click(d, SetupScreen.LogoArea(row));
            Assert.Empty(screen.Setup.Managers);
        }
        d.Press(Key.Escape); // keine Auswahl offen: verlässt die Vorbereitung
        Assert.NotSame(screen, d.Host.Current);
    }

    /// <summary>
    /// Start in allen drei Modi nach mehrmaligem Wechseln: Nur „nur Weltkugel“ kommt ohne Verein aus, auch wenn vorher einer gewählt war; die
    /// anderen verlangen ihn und nehmen den gewählten.
    /// </summary>
    [GameDataTheory]
    [InlineData(GameMode.WorldOnly, false)]
    [InlineData(GameMode.WorldOnly, true)]
    [InlineData(GameMode.ClubOnly, false)]
    [InlineData(GameMode.ClubOnly, true)]
    [InlineData(GameMode.Full, false)]
    [InlineData(GameMode.Full, true)]
    public void AlleModi_StartenAuchNachWechseln(GameMode mode, bool chosenBefore)
    {
        var (d, screen) = Open();
        Add(d, 0, 4, "Trainer");
        if (chosenBefore)
            d.ChooseClub(2);
        Click(d, SetupScreen.ModeFlagHit);   // nur Weltkugel
        Click(d, SetupScreen.ModeGlobeHit);  // keiner
        Click(d, SetupScreen.ModeFlagHit);   // nur Fahne
        Click(d, SetupScreen.ModeGlobeHit);  // beide
        if (mode == GameMode.WorldOnly)
            Click(d, SetupScreen.ModeFlagHit);
        else if (mode == GameMode.ClubOnly)
            Click(d, SetupScreen.ModeGlobeHit);
        Assert.Equal(mode, screen.Setup.Mode);

        Start(d, key: false);
        if (mode != GameMode.WorldOnly && !chosenBefore)
        {
            Assert.Same(screen, d.Host.Current);
            Assert.Equal("Manager 1: Verein fehlt noch.", screen.Message);
            d.ChooseClub(2);
            Start(d, key: false);
        }
        var game = d.Host.View.Game;
        Assert.Equal(mode, game.National.Mode);
        var manager = Assert.Single(game.Managers);
        Assert.Equal("Trainer", manager.Name);
        Assert.Equal(mode == GameMode.WorldOnly ? null : 2, Assert.Single(game.Setup.Managers).ClubIndex);
        if (mode != GameMode.WorldOnly)
            Assert.Equal(2, manager.ClubIndex);
    }

    /// <summary>
    /// Kopf und Name bleiben auch bei „nur Weltkugel“ Pflicht: Eine Zeile, in der nur ein Verein steht, sieht leer aus und ist kein Manager. Gelöscht
    /// wird sie dabei nicht.
    /// </summary>
    [GameDataFact]
    public void NurWeltkugel_VerlangtKopfUndName()
    {
        var (d, screen) = Open();
        d.ChooseClub(5);
        Click(d, SetupScreen.ModeFlagHit);
        Start(d, key: true);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("Bitte zuerst einen Manager anlegen.", screen.Message);
        Assert.Equal(5, Assert.Single(screen.Setup.Managers).ClubIndex);
        Click(d, SetupScreen.NameArea(0)); // die Zeile wirkt leer: keine Eingabe
        d.Type("Nein");
        Assert.Equal("", screen.Setup.Managers[0].Name);
        Add(d, 0, 4, "Trainer");
        Start(d, key: true);
        Assert.Equal("Trainer", Assert.Single(d.Host.View.Game.Managers).Name);
    }

    /// <summary>
    /// „Los jetzt!“ übergeht bei „nur Weltkugel“ Zeilen, in denen nur ein Verein steht, über und unter dem Manager; mit Fahne sind sie wieder da
    /// und unvollständig.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(2, 0, 1, 3)]
    public void NurWeltkugel_ZeilenNurMitVerein_ZaehlenNicht(int managerRow, params int[] clubRows)
    {
        var (d, screen) = Open();
        foreach (var row in clubRows)
            d.ChooseClub(5 + row, row);
        Add(d, managerRow, 4, "Trainer");
        d.ChooseClub(2, managerRow);
        Start(d, key: true);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal($"Manager {clubRows[0] + 1}: Kopf fehlt noch.", screen.Message);
        Assert.Equal(clubRows.Length + 1, screen.Setup.Managers.Count);

        Click(d, SetupScreen.ModeFlagHit);
        Start(d, key: false);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        Assert.Equal(("Trainer", 4), (Assert.Single(game.Managers).Name, game.Managers[0].Head));
        Assert.Equal("Trainer", Assert.Single(game.Setup.Managers).Name);
    }

    /// <summary>
    /// [ABWEICHUNG] Der Rechtsklick auf den Kopf einer tieferen Zeile leert auch bei „nur Weltkugel“ diese Zeile; ein Verein in der ersten bleibt. Im
    /// Original leert er die erste (Datei 0x28ACF, <c>r36_regeln.py</c>).
    /// </summary>
    [GameDataFact]
    public void NurWeltkugel_RechtsklickAufTiefereZeile_LeertDieseZeile()
    {
        var (d, screen) = Open();
        d.ChooseClub(5);
        Add(d, 2, 4, "Trainer");
        d.ChooseClub(2, 2);
        Click(d, SetupScreen.ModeFlagHit);
        Assert.Equal(GameMode.WorldOnly, screen.Setup.Mode);
        var before = NameAndLogo(d, 0);

        var head = SetupScreen.HeadArea(2);
        d.RightClick(head.X + 5, head.Y + 5);

        Assert.Equal(("", -1, 5), (Assert.Single(screen.Setup.Managers).Name, screen.Setup.Managers[0].Head, screen.Setup.Managers[0].ClubIndex));
        Assert.Equal(before, NameAndLogo(d, 0));
    }

    /// <summary>Zwei Manager und eine Zeile nur mit Verein: Die Meldung zu den zwei Managern bleibt, keine Zeile geht verloren.</summary>
    [GameDataFact]
    public void NurWeltkugel_ZweiManagerUndZeileNurMitVerein_StartetNicht()
    {
        var (d, screen) = Open();
        Add(d, 1, 4, "Zweiter");
        d.ChooseClub(5, 2);
        Click(d, SetupScreen.ModeFlagHit);
        Add(d, 0, 6, "Erster");
        Start(d, key: true);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("Nur ein Manager kann Bundestrainer sein.", screen.Message);
        Assert.Equal(["Erster", "Zweiter", ""], screen.Setup.Managers.Select(m => m.Name));
        Assert.Equal(5, screen.Setup.Managers[2].ClubIndex);
    }

    /// <summary>[REMAKE] Ohne Spielmodus nennt „Los jetzt!“ den Grund, mit vollständiger und mit unvollständiger Zeile.</summary>
    [GameDataTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void OhneSpielmodus_NenntDenGrund(bool complete, bool key)
    {
        var (d, screen) = Open();
        if (complete)
            Add(d, 0, 4, "Trainer");
        d.ChooseClub(5);
        Click(d, SetupScreen.ModeFlagHit);
        Click(d, SetupScreen.ModeGlobeHit);
        Assert.Null(screen.Setup.Mode);
        Start(d, key);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("Bitte einen Spielmodus wählen.", screen.Message);
        Click(d, SetupScreen.ModeFlagHit);
        Assert.Null(screen.Message);
        Start(d, key);
        Assert.Equal(complete, d.Host.Current != screen);
    }

    /// <summary>Vor „Los jetzt!“ ändert ein Klick auf das Namensfeld den Namen jeder gefüllten Zeile, in jedem Modus genau in dieser Zeile.</summary>
    [GameDataTheory]
    [InlineData(GameMode.Full)]
    [InlineData(GameMode.ClubOnly)]
    [InlineData(GameMode.WorldOnly)]
    public void Namensfeld_AendertDenNamenDerZeile(GameMode mode)
    {
        var (d, screen) = Open();
        void Rename(int row, string more)
        {
            Click(d, SetupScreen.NameArea(row));
            d.Type(more);
            d.Press(Key.Enter);
        }
        string[] expected;
        if (mode == GameMode.WorldOnly)
        {
            Add(d, 2, 4, "Unten");
            Click(d, SetupScreen.ModeFlagHit);
            Rename(2, "A");
            Assert.Equal("UntenA", Assert.Single(screen.Setup.Managers).Name);
            Add(d, 0, 5, "Oben");
            Rename(0, "B");
            Rename(2, "C");
            expected = ["ObenB", "UntenAC"];
        }
        else
        {
            if (mode == GameMode.ClubOnly)
                Click(d, SetupScreen.ModeGlobeHit);
            for (var row = 0; row < GameSetup.MaxManagers; row++)
                Add(d, row, row, "Name" + row);
            for (var row = 0; row < GameSetup.MaxManagers; row++)
                Rename(row, "X");
            expected = ["Name0X", "Name1X", "Name2X", "Name3X"];
        }
        Assert.Equal(expected, screen.Setup.Managers.Select(m => m.Name));
    }

    /// <summary>
    /// Kachel „Neuer“: Der Name ist nur in der neuen Zeile änderbar. Name, Kopf und Verein der vorhandenen Manager bleiben, auch nach „Los jetzt!“.
    /// </summary>
    [GameDataFact]
    public void Neuer_NurDerNeueNameIstAenderbar()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        (string, int, int)[] Managers() => [.. d.Host.View.Game.Managers.Select(m => (m.Name, m.Head, m.ClubIndex))];
        var old = Assert.Single(Managers());
        d.OpenTile("Neuer");
        var screen = Assert.IsType<SetupScreen>(d.Host.Current);
        var before = StateFingerprint.Of(d.Host.View.Game);
        void TryOldRow()
        {
            foreach (var area in new[] { SetupScreen.NameArea(0), SetupScreen.HeadArea(0), SetupScreen.LogoArea(0) })
            {
                Click(d, area);
                d.Type("XY");
                d.Press(Key.Backspace);
                d.RightClick(area.X + 5, area.Y + 5);
            }
            Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
        }
        TryOldRow();
        Assert.Empty(screen.Setup.Managers);

        Add(d, 1, (old.Item2 + 1) % ManagerSetup.HeadCount, "Neu");
        Click(d, SetupScreen.NameArea(1));
        d.Type("er");
        d.Press(Key.Enter);
        Assert.Equal("Neuer", Assert.Single(screen.Setup.Managers).Name);
        TryOldRow();
        Assert.Equal("Neuer", Assert.Single(screen.Setup.Managers).Name);
        d.ChooseClub(5, 1);
        Start(d, key: false);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(old, Managers()[0]);
        Assert.Equal("Neuer", Managers()[1].Item1);

        // Der gerade hinzugefügte ist jetzt im Spiel und damit fest.
        d.OpenTile("Neuer");
        screen = Assert.IsType<SetupScreen>(d.Host.Current);
        before = StateFingerprint.Of(d.Host.View.Game);
        Click(d, SetupScreen.NameArea(1));
        d.Type("XY");
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
        Assert.Empty(screen.Setup.Managers);
    }

    /// <summary>
    /// Der vergebene Verein erscheint nirgends als Verein des Spielers: Hieße er anders und trüge er ein anderes Wappen, sähe kein Bild anders aus,
    /// über alle offenen Kacheln und den Verlauf bis in die zweite Saison. Spielstand-Info und Fehlerbericht nennen Deutschland.
    /// </summary>
    [GameDataFact]
    public void VergebenerVerein_ErscheintNirgends()
    {
        var (d, _) = Open();
        Click(d, SetupScreen.ModeFlagHit);
        Add(d, 0, 4, "Trainer");
        Start(d, key: true);
        var seen = new SortedDictionary<string, int>();
        var differing = new SortedSet<string>();
        void Check(string where)
        {
            seen[where] = seen.GetValueOrDefault(where) + 1;
            if (d.Host.View.GameOrNull is not { } game)
                return;
            var club = game.Clubs[game.Managers[0].ClubIndex];
            var (name, logo) = (club.Name, club.LogoGraphic);
            var plain = new Surface();
            var changed = new Surface();
            d.Host.Draw(plain);
            Set(club, "QQQQ", logo == 1 ? 2 : 1);
            try
            {
                d.Host.Draw(changed);
            }
            finally
            {
                Set(club, name, logo);
            }
            if (!plain.Pixels.AsSpan().SequenceEqual(changed.Pixels))
                differing.Add(where);
        }
        static void Set(Club club, string name, int? logo)
        {
            typeof(Club).GetProperty(nameof(Club.Name))!.SetValue(club, name);
            typeof(Club).GetProperty(nameof(Club.LogoGraphic))!.SetValue(club, logo);
        }

        string Where() => d.Host.Current!.GetType().Name;
        void Tiles()
        {
            foreach (var tile in MenuTiles.AllNames.Except(["Laden", "Sichern"]))
            {
                var menu = d.Host.Current;
                d.OpenTile(tile);
                if (d.Host.Current == menu)
                    continue;
                Check(Where());
                for (var y = 30; y < 230; y += 16)
                    for (var x = 20; x < 320; x += 60)
                    {
                        d.Move(x, y);
                        Check(Where());
                    }
                if (d.Host.Current is Screens.Competitions.NationalSquadScreen squad)
                    for (var first = -1; first != squad.First;)
                    {
                        first = squad.First;
                        d.Press(Key.PageDown);
                        Check(Where());
                    }
                if (d.Host.Current is Screens.Competitions.NationalLineupScreen)
                {
                    d.RightClick(60, 45); // Spielerdaten
                    Check(Where());
                }
                for (var i = 0; d.Host.Current is not MainMenuScreen && i < 20; i++)
                {
                    d.Press(Key.Escape);
                    if (d.Host.Current is not MainMenuScreen)
                        d.RightClick(2, 2);
                }
                Assert.IsType<MainMenuScreen>(d.Host.Current);
            }
        }

        Check(Where());
        Tiles();
        d.Host.Actions.National.AutoNominate();
        Tiles();
        var season = d.Host.View.Game.Season;
        for (var steps = 0; d.Host.View.Game.Season == season && steps < 5000; steps++)
        {
            d.Advance();
            Check(Where());
        }
        Assert.Equal(season + 1, d.Host.View.Game.Season);
        while (d.Host.Current is not MainMenuScreen)
            d.Advance();
        Tiles();
        Assert.True(seen.Count >= 8, string.Join(", ", seen));
        Assert.True(differing.Count == 0, string.Join(", ", differing));

        var info = SaveInfo.Read(SaveGame.Save(d.Host.View.Game), SaveEntryKind.Save)!;
        Assert.Equal(new SaveInfoManager("Trainer", "DEUTSCHLAND", null), Assert.Single(info.Managers));
        var files = new BugReportCapture(d.Surface, new InputState(), d.Host, new InputRecorder(), new(960, 720), new DateTime(2026, 12, 29)).Files("");
        var report = System.Text.Encoding.UTF8.GetString(files.Single(f => f.Name == "bericht.md").Data);
        Assert.Contains($"- Manager am Zug: 1 von 1 ({d.Host.View.Game.Clubs[NationalTeams.Germany].Name})\n", report);
    }
}
