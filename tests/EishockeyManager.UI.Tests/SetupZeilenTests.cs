using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Spielvorbereitung: Zeilen, Köpfe, Namen und das Bild unten links (em.exe 0x28165).</summary>
public class SetupZeilenTests
{
    private static (ScreenDriver Driver, SetupScreen Screen) Open()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        return (d, Assert.IsType<SetupScreen>(d.Host.Current));
    }

    private static void ClickHead(ScreenDriver d, int head) => d.Click(SetupScreen.HeadCell(head).X + 5, SetupScreen.HeadCell(head).Y + 5);

    private static void Add(ScreenDriver d, int row, int head, string name, int? club = null)
    {
        d.Click(SetupScreen.HeadArea(row).X + 5, SetupScreen.HeadArea(row).Y + 5);
        ClickHead(d, head);
        d.Type(name);
        d.Press(Key.Enter);
        if (club is { } c)
            d.ChooseClub(c, row);
    }

    private static string[] Names(SetupScreen s) => [.. s.Setup.Managers.Select(m => m.Name)];

    private static byte[] Row(ScreenDriver d, int row)
    {
        d.Move(250, 20);
        d.Frame();
        var pixels = new List<byte>();
        for (var y = 38 + row * SetupScreen.SlotPitch; y < 82 + row * SetupScreen.SlotPitch; y++)
            pixels.AddRange(d.Surface.Pixels.AsSpan(y * Surface.Width + 3, 175));
        return [.. pixels];
    }

    /// <summary>Ein vergebener Kopf nimmt keinen Klick an, auch der eigene nicht (0x2924E–0x2927B).</summary>
    [GameDataFact]
    public void VergebenerKopf_IstGesperrt()
    {
        var (d, screen) = Open();
        Add(d, 0, 4, "Erster");
        d.Click(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
        ClickHead(d, 4);
        Assert.Equal(-1, screen.Setup.Managers[1].Head);
        ClickHead(d, 5); // die Kopfwahl ist noch offen
        d.Type("Zweiter");
        d.Press(Key.Enter);
        Assert.Equal([4, 5], screen.Setup.Managers.Select(m => m.Head));

        d.Click(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
        ClickHead(d, 5); // eigener: ohne Wirkung, die Wahl bleibt offen
        ClickHead(d, 7);
        Assert.Equal([4, 7], screen.Setup.Managers.Select(m => m.Head));
    }

    /// <summary>Im laufenden Spiel ist auch der Kopf eines vorhandenen Managers vergeben.</summary>
    [GameDataFact]
    public void VergebenerKopf_ImLaufendenSpiel()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var taken = d.Host.View.Game.Managers[0].Head;
        d.OpenTile("Neuer");
        var screen = Assert.IsType<SetupScreen>(d.Host.Current);
        d.Click(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
        ClickHead(d, taken);
        Assert.Equal(-1, screen.Setup.Managers[0].Head);
        ClickHead(d, (taken + 1) % ManagerSetup.HeadCount);
        Assert.Equal((taken + 1) % ManagerSetup.HeadCount, screen.Setup.Managers[0].Head);
    }

    /// <summary>
    /// Ein Name braucht zwei Zeichen (0x293EC, 0x29450): Ein kürzerer neuer beginnt von vorn, ein kürzerer geänderter weicht dem vorigen;
    /// Enter und Klick daneben gleich.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Name_BrauchtZweiZeichen(bool click)
    {
        void Leave(ScreenDriver d)
        {
            if (click)
                d.Click(250, 150);
            else
                d.Press(Key.Enter);
        }
        var (d, screen) = Open();
        d.Click(20, 60);
        ClickHead(d, 0);
        Leave(d); // leer
        d.Type("A");
        Leave(d);
        Assert.Equal("", screen.Setup.Managers[0].Name);
        d.Type("BC");
        Leave(d);
        Assert.Equal("BC", screen.Setup.Managers[0].Name);
        d.Type("D"); // die Eingabe ist zu Ende
        Assert.Equal("BC", screen.Setup.Managers[0].Name);

        d.Click(SetupScreen.NameArea(0).X + 5, SetupScreen.NameArea(0).Y + 20);
        d.Press(Key.Backspace);
        Leave(d);
        Assert.Equal("BC", screen.Setup.Managers[0].Name);
        d.Type("D");
        Assert.Equal("BC", screen.Setup.Managers[0].Name);
    }

    /// <summary>
    /// Esc verwirft den getippten Namen (0x0BBEF–0x0BBFD): Ohne vorigen Namen beginnt die Eingabe neu, sonst gilt der vorige (0x293EC–0x29407).
    /// </summary>
    [GameDataFact]
    public void Name_EscVerwirftDasGetippte()
    {
        var (d, screen) = Open();
        d.Click(20, 60);
        ClickHead(d, 0);
        d.Type("Falsch");
        d.Press(Key.Escape);
        var manager = Assert.Single(screen.Setup.Managers);
        Assert.Equal("", manager.Name);
        d.Type("Richtig"); // die Eingabe läuft weiter
        d.Press(Key.Enter);
        Assert.Equal("Richtig", manager.Name);

        d.Click(20, 60);
        ClickHead(d, 1);
        d.Type("Anders");
        d.Press(Key.Escape);
        Assert.Equal((1, "Richtig"), (manager.Head, manager.Name));
        d.Type("X"); // die Eingabe ist zu Ende
        Assert.Equal("Richtig", manager.Name);
        d.Click(SetupScreen.NameArea(0).X + 5, SetupScreen.NameArea(0).Y + 20);
        d.Type("er");
        d.Press(Key.Escape);
        Assert.Equal("Richtig", manager.Name);
        Assert.Same(screen, d.Host.Current);
    }

    /// <summary>Das Namensfeld einer leeren Zeile (x 45 … 136) öffnet kein Fenster (0x28A8F–0x28A9C), beim neuen Spiel und im laufenden.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeeresNamensfeld_OhneWirkung(bool running)
    {
        var (d, screen) = running ? OpenRunning() : Open();
        for (var row = running ? 1 : 0; row < GameSetup.MaxManagers; row++)
            foreach (var x in new[] { 47, 90, 133 })
            {
                d.Click(x, SetupScreen.NameArea(row).Y + 20);
                Assert.Empty(screen.Setup.Managers);
            }
        d.Press(Key.Escape); // keine Auswahl offen: verlässt die Vorbereitung
        Assert.NotSame(screen, d.Host.Current);
    }

    private static (ScreenDriver Driver, SetupScreen Screen) OpenRunning()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Neuer");
        return (d, Assert.IsType<SetupScreen>(d.Host.Current));
    }

    /// <summary>
    /// „Los jetzt!“ nimmt eine Zeile ohne Kopf oder ohne Verein nicht an (0x2964C–0x29693), beim neuen Spiel und bei der Kachel „Neuer“, und
    /// ergänzt nichts. [REMAKE] Eine Meldung nennt Zeile und Grund.
    /// </summary>
    [GameDataTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void UnvollstaendigeZeile_NenntDenGrund(bool running, bool key)
    {
        var (d, screen) = running ? OpenRunning() : Open();
        var row = running ? 2 : 1;
        void Rejected(string? reason)
        {
            if (key)
                d.Press(Key.Enter);
            else
                d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
            Assert.Same(screen, d.Host.Current);
            Assert.Equal(reason, screen.Message);
        }

        d.ChooseClub(5, row);
        Rejected($"Manager {row + 1}: Kopf fehlt noch.");
        var manager = Assert.Single(screen.Setup.Managers);
        Assert.Equal((-1, ""), (manager.Head, manager.Name));
        d.RightClick(20, SetupScreen.HeadArea(row).Y + 5);
        Add(d, row, 7, "Neu");
        Rejected($"Manager {row + 1}: Verein fehlt noch.");
        Assert.Null(Assert.Single(screen.Setup.Managers).ClubIndex);
        Add(d, row + 1, 8, "Zweiter", club: 6); // eine vollständige Zeile darunter ändert nichts
        Rejected($"Manager {row + 1}: Verein fehlt noch.");
        d.ChooseClub(5, row);
        d.Press(Key.Enter);
        Assert.NotSame(screen, d.Host.Current);
        Assert.Equal(["Neu", "Zweiter"], d.Host.View.Game.Managers.Skip(running ? 1 : 0).Select(m => m.Name));
        Assert.Equal([7, 8], d.Host.View.Game.Managers.Skip(running ? 1 : 0).Select(m => m.Head));
    }

    /// <summary>
    /// Ein Klick auf das Wappenfeld einer leeren Zeile öffnet die Vereinswahl, nicht die Kopfwahl (0x28A9F–0x28AC4: Feld 2 gleich, was in der
    /// Zeile steht). Der Verein bleibt ohne Kopf und Namen stehen; ohne Wahl bleibt die Zeile leer.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeeresWappenfeld_OeffnetDieVereinswahl(bool rightClick)
    {
        var (d, screen) = Open();
        var empty = Row(d, 1);
        void ClickLogo() => d.Click(SetupScreen.LogoArea(1).X + 10, SetupScreen.LogoArea(1).Y + 10);
        ClickLogo();
        Assert.Equal(-1, Assert.Single(screen.Setup.Managers).Head);
        if (rightClick)
            d.RightClick(250, 150);
        else
            d.Press(Key.Escape);
        Assert.Empty(screen.Setup.Managers);
        Assert.Equal(empty, Row(d, 1));

        ClickLogo();
        var cell = SetupScreen.ClubCell(4);
        d.Click(cell.X + 5, cell.Y + 5);
        var manager = Assert.Single(screen.Setup.Managers);
        Assert.Equal((-1, ""), (manager.Head, manager.Name));
        Assert.Equal((0, 4), screen.CellOf(manager.ClubIndex!.Value));
        Assert.NotEqual(empty, Row(d, 1));

        d.Click(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
        ClickHead(d, 6);
        d.Type("Neu");
        d.Press(Key.Enter);
        Assert.Same(manager, Assert.Single(screen.Setup.Managers));
        Assert.Equal((6, "Neu"), (manager.Head, manager.Name));
        Assert.NotNull(manager.ClubIndex);
    }

    /// <summary>
    /// Nach jeder Kopfwahl fragt das Spiel den Namen neu: Das Feld beginnt leer (0x0BB4F), der alte Name gilt nur weiter, wenn weniger als zwei
    /// Zeichen kommen (0x2931A–0x29455).
    /// </summary>
    [GameDataFact]
    public void Kopfwahl_FragtDenNamenNeu()
    {
        var (d, screen) = Open();
        Add(d, 0, 4, "Erster");
        var manager = Assert.Single(screen.Setup.Managers);
        d.Click(SetupScreen.HeadArea(0).X + 5, SetupScreen.HeadArea(0).Y + 5);
        ClickHead(d, 7);
        Assert.Equal((7, ""), (manager.Head, manager.Name));
        d.Type("Anders");
        d.Press(Key.Enter);
        Assert.Equal("Anders", manager.Name);

        d.Click(SetupScreen.HeadArea(0).X + 5, SetupScreen.HeadArea(0).Y + 5);
        ClickHead(d, 8);
        d.Type("X");
        d.Press(Key.Enter);
        Assert.Equal((8, "Anders"), (manager.Head, manager.Name));
        d.Type("Y"); // die Eingabe ist zu Ende
        Assert.Equal("Anders", manager.Name);
    }

    /// <summary>
    /// Rechtsklick leert die Zeile; die übrigen bleiben an ihrem Platz (0x28B7F–0x28B90). Die Reihenfolge der Manager folgt den Zeilen,
    /// auch wenn die leere Zeile wieder gefüllt wird (0x2969B–0x297C7).
    /// </summary>
    [GameDataFact]
    public void GeleerteZeile_BleibtLeer()
    {
        var (d, screen) = Open();
        var empty = Row(d, 0);
        Add(d, 0, 0, "Erster");
        Add(d, 1, 1, "Zweiter");
        Add(d, 2, 2, "Dritter", club: 4);
        var second = Row(d, 1);
        var third = Row(d, 2);

        d.RightClick(20, 60);
        Assert.Equal(["Zweiter", "Dritter"], Names(screen));
        Assert.Equal(empty, Row(d, 0));
        Assert.Equal(second, Row(d, 1));
        Assert.Equal(third, Row(d, 2));

        d.Click(SetupScreen.NameArea(2).X + 5, SetupScreen.NameArea(2).Y + 20);
        d.Type("X");
        d.Press(Key.Enter);
        Assert.Equal(["Zweiter", "DritterX"], Names(screen));

        Add(d, 0, 5, "Neu");
        Assert.Equal(["Neu", "Zweiter", "DritterX"], Names(screen));
        Add(d, 3, 6, "Vierter", club: 7);
        d.RightClick(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
        d.RightClick(SetupScreen.HeadArea(0).X + 5, SetupScreen.HeadArea(0).Y + 5);
        d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
        Assert.Equal(["DritterX", "Vierter"], d.Host.View.Game.Managers.Select(m => m.Name));
        Assert.Equal([2, 6], d.Host.View.Game.Managers.Select(m => m.Head));
    }

    /// <summary>
    /// Endet die Kopfwahl einer neuen Zeile ohne Kopf, bleibt die Zeile leer: „Los jetzt!“ überspringt sie (0x296AA–0x296B1). Eine schon
    /// gefüllte Zeile bleibt unverändert.
    /// </summary>
    [GameDataTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void KopfwahlOhneKopf_LaesstDieZeileLeer(bool worldOnly, bool rightClick)
    {
        var (d, screen) = Open();
        Add(d, 1, 4, "Zweiter", club: 2);
        if (worldOnly)
            d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
        void Cancel()
        {
            if (rightClick)
                d.RightClick(250, 150);
            else
                d.Press(Key.Escape);
        }
        var clicked = worldOnly ? 1 : 0; // bei „nur Weltkugel“ wirkt jede Zeile auf die erste (0x28ACF)
        d.Click(SetupScreen.HeadArea(clicked).X + 5, SetupScreen.HeadArea(clicked).Y + 20);
        Assert.Equal(2, screen.Setup.Managers.Count);
        Cancel();
        Assert.Equal(["Zweiter"], Names(screen));
        if (!worldOnly)
        {
            d.Click(SetupScreen.HeadArea(1).X + 5, SetupScreen.HeadArea(1).Y + 5);
            Cancel();
            Assert.Equal(4, Assert.Single(screen.Setup.Managers).Head);
        }
        d.Press(Key.Enter);
        Assert.Equal(["Zweiter"], d.Host.View.Game.Managers.Select(m => m.Name));
    }

    /// <summary>[REMAKE] Zwei Manager bei „nur Weltkugel“: „Los jetzt!“ startet nicht und nennt den Grund.</summary>
    [GameDataFact]
    public void NurWeltkugel_MitZweiManagern_NenntDenGrund()
    {
        var (d, screen) = Open();
        Add(d, 1, 4, "Zweiter", club: 2);
        d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
        Add(d, 1, 5, "Erster");
        Assert.Equal(["Erster", "Zweiter"], Names(screen));
        d.Press(Key.Enter);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal("Nur ein Manager kann Bundestrainer sein.", screen.Message);
        d.RightClick(SetupScreen.HeadArea(0).X + 5, SetupScreen.HeadArea(0).Y + 5);
        d.Press(Key.Enter);
        Assert.Equal(["Zweiter"], d.Host.View.Game.Managers.Select(m => m.Name));
    }

    /// <summary>
    /// Unten links hängt der Notizblock nur, wenn die Einstellungen für die Bestenliste zählen, sonst der leere Haken: kb\1 (113 | 38) und
    /// (113 | 0) (0x284CA, 0x2899D–0x28A23), auch ohne Manager.
    /// </summary>
    [GameDataFact]
    public void Notizblock_NurWennDieBestenlisteZaehlt()
    {
        var (d, screen) = Open();
        void Check(bool counts)
        {
            Assert.Equal(counts, screen.Setup.CountsForHighscore);
            d.Move(250, 20);
            d.Frame();
            var image = d.Host.Assets.Image(SetupScreen.Elements);
            for (var y = 0; y < 38; y++)
                Assert.True(d.Surface.Pixels.AsSpan((194 + y) * Surface.Width + 194, 54)
                    .SequenceEqual(image.Pixels.AsSpan(((counts ? 38 : 0) + y) * image.Width + 113, 54)), $"Zeile {y}");
        }
        void Click(Rect r) => d.Click(r.X + 5, r.Y + 5);

        Check(true); // Level 3, Mittelfeld
        d.StepSetup(SetupSlider.Level, -1);
        Check(false);
        Click(SetupScreen.ModeFlagHit); // nur Weltkugel: zählt immer
        Check(true);
        Click(SetupScreen.ModeGlobeHit); // kein Modus
        Check(false);
        Click(SetupScreen.ModeFlagHit);
        Check(false);
        d.StepSetup(SetupSlider.Level, 1);
        Check(true);
        d.StepSetup(SetupSlider.StartStrength, 1);
        Check(false);
        for (var i = 0; i < 3; i++)
            d.StepSetup(SetupSlider.Duration, -1);
        Check(true); // eine Saison in der Bundesliga
    }
}
