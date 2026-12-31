using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Spielvorbereitung: Klicks in die Managerzeilen bei offener Kopf- oder Vereinswahl und die Namenseingabe (em.exe 0x28165, 0x0BAFB).</summary>
public class SetupAuswahlOffenTests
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

    private static void Add(ScreenDriver d, int row, int head, string name)
    {
        OpenPicker(d, row, crest: false);
        ClickHead(d, head);
        d.Type(name);
        d.Press(Key.Enter);
    }

    private static void OpenPicker(ScreenDriver d, int row, bool crest) =>
        d.Click(crest ? 157 : 20, 60 + row * SetupScreen.SlotPitch);

    /// <summary>Offenes Fenster, am Bild erkannt: Zeile y 205 seiner Grafik (kb\7) liegt bei beiden Auswahlen frei.</summary>
    private static bool PickerOpen(ScreenDriver d)
    {
        d.Move(250, 20);
        var panel = d.Host.Assets.Image(SetupScreen.PickerPanel);
        const int Y = 205;
        return Enumerable.Range(190, 100).All(x =>
            d.Surface.Pixels[Y * Surface.Width + x] == panel.Pixels[(Y - SetupScreen.PickerY) * panel.Width + x - SetupScreen.PickerX]);
    }

    /// <summary>
    /// Ein Linksklick bei x 46 bis 135 und ab y 45 schließt das Fenster, gleich in welcher Zeile, auch zwischen und unter den Namensfeldern
    /// (0x28F5E–0x28F7B); daneben bleibt es offen. Name und Eingabe bleiben unberührt.
    /// </summary>
    [GameDataTheory]
    [InlineData(45, 87, false)]
    [InlineData(46, 60, true)]
    [InlineData(135, 60, true)]
    [InlineData(136, 60, false)]
    [InlineData(90, 44, false)]
    [InlineData(90, 45, true)]
    [InlineData(90, 86, true)]
    [InlineData(90, 160, true)]
    [InlineData(90, 235, true)]
    public void KlickInsNamensfeld_SchliesstDasFenster(int x, int y, bool closes)
    {
        foreach (var crest in new[] { false, true })
        {
            var (d, screen) = Open();
            Add(d, 0, 4, "Erster");
            Assert.False(PickerOpen(d));
            OpenPicker(d, 1, crest);
            Assert.True(PickerOpen(d));
            d.Click(x, y);
            Assert.Equal(!closes, PickerOpen(d));
            d.Type("X");
            Assert.Equal("Erster", screen.Setup.Managers[0].Name);
            Assert.Equal(closes ? 1 : 2, screen.Setup.Managers.Count); // die neue Zeile ohne Wahl bleibt leer
        }
    }

    /// <summary>Kopf- und Wappenfelder wechseln bei offenem Fenster direkt zu ihrer Zeile und Auswahl (0x28A6D–0x28BC8).</summary>
    [GameDataFact]
    public void LinksklickAufEinAnderesFeld_WechseltDirekt()
    {
        var (d, screen) = Open();
        OpenPicker(d, 0, crest: false);
        OpenPicker(d, 2, crest: false); // Kopfwahl Zeile 1 → Zeile 3
        ClickHead(d, 6);
        d.Type("Dritter");
        d.Press(Key.Enter);
        var third = Assert.Single(screen.Setup.Managers);
        Assert.Equal((6, "Dritter"), (third.Head, third.Name));

        OpenPicker(d, 2, crest: false);
        OpenPicker(d, 2, crest: true); // Kopfwahl → Vereinswahl derselben Zeile
        var cell = SetupScreen.ClubCell(4);
        d.Click(cell.X + 5, cell.Y + 5);
        Assert.Equal((0, 4), screen.CellOf(third.ClubIndex!.Value));
        Assert.Equal(6, third.Head);

        OpenPicker(d, 2, crest: true);
        OpenPicker(d, 0, crest: false); // Vereinswahl → Kopfwahl einer leeren Zeile
        ClickHead(d, 1);
        d.Type("Erster");
        d.Press(Key.Enter);
        Assert.Equal([(1, "Erster"), (6, "Dritter")], screen.Setup.Managers.Select(m => (m.Head, m.Name)));
    }

    /// <summary>Beim Wechsel der Zeile bleibt die Vereinswahl stehen, auch ihre Seite (0x28B9E → 0x28D59).</summary>
    [GameDataFact]
    public void VereinswahlEinerAnderenZeile_BehaeltDieSeite()
    {
        var (d, screen) = Open();
        OpenPicker(d, 0, crest: true);
        d.Wheel(-1);
        d.Wheel(-1);
        OpenPicker(d, 1, crest: true);
        var cell = SetupScreen.ClubCell(3);
        d.Click(cell.X + 5, cell.Y + 5);
        Assert.Equal((2, 3), screen.CellOf(Assert.Single(screen.Setup.Managers).ClubIndex!.Value));
        d.RightClick(20, 60 + SetupScreen.SlotPitch); // der Verein steht in Zeile 2
        Assert.Empty(screen.Setup.Managers);
    }

    /// <summary>Rechtsklick auf Kopf oder Wappen leert die Zeile und schließt das Fenster, sonst schließt er es nur (0x28B14–0x28B95, 0x28F57).</summary>
    [GameDataTheory]
    [InlineData(20, 1, "Erster")]
    [InlineData(157, 1, "Erster")]
    [InlineData(20, 0, "Zweiter")]
    [InlineData(90, 1, "Erster,Zweiter")]
    [InlineData(250, 1, "Erster,Zweiter")]
    public void Rechtsklick_LeertDieZeile(int x, int row, string left)
    {
        foreach (var crest in new[] { false, true })
        {
            var (d, screen) = Open();
            Add(d, 0, 4, "Erster");
            Add(d, 1, 5, "Zweiter");
            OpenPicker(d, 0, crest);
            d.RightClick(x, 60 + row * SetupScreen.SlotPitch);
            Assert.False(PickerOpen(d));
            Assert.Equal(left.Split(','), screen.Setup.Managers.Select(m => m.Name));
        }
    }

    /// <summary>Kachel „Neuer“: Auf den Zeilen der vorhandenen Manager bleibt der Linksklick auch bei offenem Fenster ohne Wirkung (0x286AD–0x286D7).</summary>
    [GameDataFact]
    public void VorhandeneManager_BleibenOhneWirkung()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var before = StateFingerprint.Of(d.Host.View.Game);
        d.OpenTile("Neuer");
        var screen = Assert.IsType<SetupScreen>(d.Host.Current);
        OpenPicker(d, 1, crest: false);
        foreach (var x in new[] { 20, 90, 157 })
        {
            d.Click(x, 60);
            Assert.True(PickerOpen(d));
        }
        OpenPicker(d, 2, crest: true);
        d.Click(90, 60 + SetupScreen.SlotPitch); // Namensfeld einer neuen Zeile
        Assert.False(PickerOpen(d));
        Assert.Empty(screen.Setup.Managers);
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
    }

    /// <summary>Bei „nur Weltkugel“ öffnet der Kopf jeder Zeile die Auswahl der ersten (0x28ACF), das Wappenfeld keine; der Rechtsklick gilt der Zeile.</summary>
    [GameDataFact]
    public void NurWeltkugel_OffeneKopfwahl()
    {
        var (d, screen) = Open();
        Add(d, 2, 4, "Unten");
        d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
        Assert.Equal(GameMode.WorldOnly, screen.Setup.Mode);
        OpenPicker(d, 0, crest: false);
        OpenPicker(d, 1, crest: true);
        Assert.True(PickerOpen(d));
        ClickHead(d, 6); // weiterhin die Kopfwahl, nicht die Vereinswahl
        Assert.Equal([6, 4], screen.Setup.Managers.Select(m => m.Head));
        d.Press(Key.Enter);
        OpenPicker(d, 3, crest: false);
        ClickHead(d, 7);
        d.Type("Oben");
        d.Press(Key.Enter);
        Assert.Equal(["Oben", "Unten"], screen.Setup.Managers.Select(m => m.Name));
        OpenPicker(d, 0, crest: false);
        d.RightClick(20, 60 + 2 * SetupScreen.SlotPitch);
        Assert.False(PickerOpen(d));
        Assert.Equal("Oben", Assert.Single(screen.Setup.Managers).Name);
    }

    /// <summary>
    /// [ABWEICHUNG] Bei „nur Weltkugel“ leert der Rechtsklick auf Kopf oder Wappenfeld die angeklickte Zeile; im Original die erste (0x28ACF).
    /// </summary>
    [GameDataTheory]
    [InlineData(20, 0, "Unten")]
    [InlineData(157, 0, "Unten")]
    [InlineData(20, 2, "Oben")]
    [InlineData(157, 2, "Oben")]
    [InlineData(20, 1, "Oben,Unten")]
    [InlineData(90, 2, "Oben,Unten")]
    public void NurWeltkugel_RechtsklickLeertDieAngeklickteZeile(int x, int row, string left)
    {
        var (d, screen) = Open();
        Add(d, 0, 4, "Oben");
        Add(d, 2, 5, "Unten");
        screen.Setup.ToggleClubCompetitions();
        if (screen.Setup.Mode != GameMode.WorldOnly)
        {
            // Mit zwei Managern ist die Fahne gesperrt: zuerst umschalten, dann den zweiten Manager anlegen.
            (d, screen) = Open();
            Add(d, 2, 5, "Unten");
            d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
            Add(d, 0, 4, "Oben");
        }
        Assert.Equal(GameMode.WorldOnly, screen.Setup.Mode);
        d.RightClick(x, 60 + row * SetupScreen.SlotPitch);
        Assert.Equal(left.Split(','), screen.Setup.Managers.Select(m => m.Name));
    }

    private static string Typed(string text)
    {
        var (d, screen) = Open();
        OpenPicker(d, 0, crest: false);
        ClickHead(d, 0);
        d.Type(text);
        return screen.Setup.Managers[0].Name;
    }

    /// <summary>
    /// Höchstens 19 Zeichen und schmaler als 80 Pixel; das Original misst ein Zeichen hinter dem Text mit (0x0BCAD–0x0BCFC, Aufruf 0x2939D–0x293D1).
    /// Längen aus der Nachbildung <c>tools/reverse-engineering/abgleich/r36_bedienung.py</c>.
    /// </summary>
    [GameDataTheory]
    [InlineData('W', 12)]
    [InlineData('M', 12)]
    [InlineData('A', 15)]
    [InlineData('a', 15)]
    [InlineData('e', 15)]
    [InlineData('1', 15)]
    [InlineData('i', 19)]
    [InlineData('l', 19)]
    [InlineData('.', 19)]
    [InlineData('I', 19)]
    public void Name_LaengeUndBreite(char ch, int length) => Assert.Equal(new string(ch, length), Typed(new string(ch, 40)));

    /// <summary>
    /// Buchstaben, Ziffern und die Tabelle DGROUP 0x4A45 (0x0BE71–0x0BECC); „\“ steht im Spielzeichensatz an der Stelle von „Ö“.
    /// </summary>
    [GameDataFact]
    public void Name_ErlaubteZeichen()
    {
        var accepted = string.Concat(Enumerable.Range(0x20, 0x160).Select(c => (char)c).Where(c => Typed(c.ToString()).Length == 1));
        Assert.Equal(" ',.0123456789:ABCDEFGHIJKLMNOPQRSTUVWXYZ\\_abcdefghijklmnopqrstuvwxyzÄÖÜßäöü", accepted);
        Assert.Equal("Ö", Typed("\\"));
    }

    /// <summary>
    /// Ein Name aus 19 Zeichen übersteht Spielstart, Sichern und den Export als Original-Spielstand; bei „nur Weltkugel“ auch im Satz des
    /// Bundestrainers (Satz 5, 0x5546B–0x55482).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Name_19ZeichenBleibenErhalten(bool worldOnly)
    {
        const string Name = "Willi Fillilli Jill";
        Assert.Equal(ManagerSetup.MaxNameLength, Name.Length);
        ScreenDriver d;
        if (worldOnly)
        {
            (d, _) = Open();
            Add(d, 0, 4, Name);
            d.Click(SetupScreen.ModeFlagHit.X + 5, SetupScreen.ModeFlagHit.Y + 5);
            d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
        }
        else
        {
            d = FlowTests.CreateDriver();
            d.StartNewGame(name: Name);
        }
        var game = d.Host.View.Game;
        Assert.Equal(worldOnly, game.National.WorldOnly);
        Assert.Equal(Name, game.Managers[0].Name);
        Assert.Equal(Name, SaveGame.Load(SaveGame.Save(game)).Game!.Managers[0].Name);
        var original = OriginalExport.Export(game, File.ReadAllBytes(d.Host.Assets.Game.GraphicsPath(23)));
        Assert.Equal(Name, OriginalSaveHeader.TryRead(original)!.Managers[0].Name);
        Assert.Equal(Name, OriginalImport.TryImport(original, d.Host.Assets.Database, 1).Game!.Managers[0].Name);
        if (worldOnly)
            Assert.Equal(OriginalSaveWriter.ManagerName(Name), OriginalSaveGame.Read(original).Block("965B")
                .AsSpan(OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength, Name.Length).ToArray());
    }
}
