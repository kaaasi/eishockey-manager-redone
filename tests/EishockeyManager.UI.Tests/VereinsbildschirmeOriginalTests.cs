using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;
using static EishockeyManager.Tests.Support.ScreenDriverClicks;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Finanzen, Werbung, Jugend, Stadion, WM-Vorbereitung und Meisterfoto gegen das Original. Sollwerte aus der Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_funde_verein.py</c> und den DOSBox-Bildern des Referenz-Repos.
/// </summary>
public class VereinsbildschirmeOriginalTests
{
    private static ScreenDriver Start()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        return d;
    }

    private static byte At(ScreenDriver d, int x, int y) => d.Surface.Pixels[y * Surface.Width + x];

    /// <summary>Umschließendes Rechteck aller Pixel einer Farbe in einem Bereich: x0, x1, y0, y1.</summary>
    private static (int X0, int X1, int Y0, int Y1) Bounds(ScreenDriver d, Rect area, byte color)
    {
        var hits = (from y in Enumerable.Range(area.Y, area.H)
                    from x in Enumerable.Range(area.X, area.W)
                    where At(d, x, y) == color
                    select (X: x, Y: y)).ToList();
        Assert.True(hits.Count > 0, $"Farbe {color} fehlt in {area}");
        return (hits.Min(h => h.X), hits.Max(h => h.X), hits.Min(h => h.Y), hits.Max(h => h.Y));
    }

    // ---- Finanzen --------------------------------------------------------------------------

    /// <summary>
    /// Beträge mit Mindestbreite 9 (Datei 0x57D35, 0x57EDA): „−701.000 DM“ füllt nicht auf und steht unter der Bank bei x 31–79 (Bild
    /// <c>file08_2</c>), in der Übersicht beginnt jeder Betrag bei x 246.
    /// </summary>
    [GameDataFact]
    public void Finanzen_Betraege_AufgefuelltUndLinksbuendig()
    {
        var d = Start();
        var game = d.Game;
        var bank = game.Finance(game.ActiveManager).Bank;
        bank.Savings = -701_000;
        game.ActiveManager.SetMoney(-5_000);
        d.OpenTile("Finanzen");
        d.Move(319, 239);

        Assert.Equal((31, 79, 58, 62), Bounds(d, new Rect(0, 56, 118, 8), 16));
        Assert.Equal((246, 113), (Bounds(d, new Rect(243, 111, 75, 8), 16).X0, Bounds(d, new Rect(243, 111, 75, 8), 16).Y0));

        // Höchster Kredit: Der Knopf „Buch“ des Remakes verdeckt auch „−2.000.000 DM“ nicht
        bank.Savings = -2_000_000;
        d.Frame();
        var widest = Bounds(d, new Rect(0, 58, 118, 5), 16);
        Assert.True(widest.X0 >= FinanceScreen.BookButton.Right, $"Betrag ab x {widest.X0}");

        // „0 DM“ wird mit acht Leerstellen aufgefüllt und steht deshalb rechts der Mitte 56 + 0
        bank.Savings = 0;
        d.Frame();
        Assert.True(Bounds(d, new Rect(35, 58, 60, 5), FinanceScreen.SummaryLabelColor).X0 > 60);
    }

    /// <summary>Aktien (Datei 0x582FD–0x583D6): Bezeichnung ab x 48, Wert ab x 70, Zeilen ab y 106, 140, 175 und 210.</summary>
    [GameDataTheory]
    [InlineData(0, 106)]
    [InlineData(1, 140)]
    [InlineData(2, 175)]
    [InlineData(3, 210)]
    public void Finanzen_Aktientexte_ZweiSpalten(int stock, int top)
    {
        var d = Start();
        d.OpenTile("Finanzen");
        d.Move(319, 239);
        var color = FinanceScreen.StockColors[stock];
        var first = Bounds(d, new Rect(47, top - 1, 81, 7), color);
        Assert.Equal((48, top), (first.X0, first.Y0));
        // Spalte zwischen Bezeichnung und Wert: der Wert beginnt frühestens bei x 70
        Assert.Equal(70, Bounds(d, new Rect(68, top - 1, 60, 28), color).X0);
    }

    /// <summary>Hinweis und Betrag im Streifen auf den Grundlinien 80, 86 und 95 (Datei 0x59A94, 0x59ABA, 0x58589; Bilder <c>file41_3</c> bis <c>_6</c>).</summary>
    [GameDataFact]
    public void Finanzen_HinweisUndBalken_Oberkanten()
    {
        var d = Start();
        d.OpenTile("Finanzen");
        d.Click(95, 30);
        d.Move(118, 93);
        d.Click(118, 93);
        var hint = Bounds(d, new Rect(36, 73, 100, 7), FinanceScreen.BarTextColor);
        Assert.Equal(76, hint.Y0);
        Assert.Equal(82, Bounds(d, new Rect(36, 82, 100, 5), FinanceScreen.BarTextColor).Y0);
        Assert.Equal(91, Bounds(d, new Rect(36, 89, 118, 8), FinanceScreen.BarTextColor).Y0);
    }

    /// <summary>
    /// Mitspieler: Kopf 38 × 38 bei (128 + 71 · i | 10) (Datei 0x58B87–0x58BB7), darunter Betrag und Monatszins auf den Grundlinien 62 und 70,
    /// zentriert zwischen den Grenzen aus DGROUP 0x5520 (0, 112, 181, 253, 315; Datei 0x57E7B–0x57EA6).
    /// </summary>
    [GameDataTheory]
    [InlineData(1, 128, 112, 181)]
    [InlineData(2, 199, 181, 253)]
    [InlineData(3, 270, 253, 315)]
    public void Finanzen_Mitspieler_KopfBetragUndZins(int box, int headX, int left, int right)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        foreach (var (name, head, club) in new[] { ("Anna", 2, 2), ("Bert", 7, 14), ("Carl", 3, 5), ("Dora", 4, 8) })
            setup.Managers.Add(new ManagerSetup { Name = name, Head = head, ClubIndex = club });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        var self = game.CurrentManager;
        var other = Enumerable.Range(0, 4).Where(i => i != self).ElementAt(box - 1);
        game.Managers[other].SetMoney(5_000_000);
        Assert.Equal(400_000, game.Finances.PayToManager(other, self, 400_000));
        d.Host.Show(new FinanceScreen(d.Host, new MainMenuScreen(d.Host)));
        d.Move(319, 239);

        var source = Widgets.HeadSource(game.Managers[other].Head);
        var heads = d.Host.Assets.Image(0);
        for (var y = 0; y < 38; y++)
            for (var x = 0; x < 38; x++)
                Assert.Equal(heads.Pixels[(source.Y + 1 + y) * heads.Width + source.X + 1 + x], At(d, headX + x, 10 + y));

        // Schulden stehen ohne Auffüllung in Farbe 16
        AssertCentered("-400.000 DM", 62);
        AssertCentered("-10.000 DM/M.", 70);

        void AssertCentered(string text, int baseline)
        {
            var expected = new Surface();
            var mini = d.Host.Assets.Mini;
            CompetitionWidgets.Left(expected, mini, left + (right - left) / 2 - mini.Measure(text) / 2, baseline, text, 16);
            for (var y = baseline - 4; y <= baseline; y++)
                for (var x = left; x < right; x++)
                    Assert.True((expected.Pixels[y * Surface.Width + x] == 16) == (At(d, x, y) == 16), $"„{text}“ bei ({x}|{y})");
        }
    }

    // ---- Werbung ---------------------------------------------------------------------------

    /// <summary>Videowürfel bei HALLE, Schriftzug bei MEGAFROST (Datei 0x2B14C–0x2B1BC), sonst der unveränderte Hintergrund.</summary>
    [GameDataTheory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 2)]
    public void Werbung_TeileDerHoechststufen(int roof, int ice)
    {
        var d = Start();
        var stadium = d.Game.Finance(d.Game.ActiveManager).Stadium;
        stadium.SetLevel(StadiumFeature.Ueberdachung, roof);
        stadium.SetLevel(StadiumFeature.Kuehlanlage, ice);
        d.OpenTile("Werbung");
        d.Move(319, 239);
        Check(new Rect(0, 0, 24, 30), 152, 87, roof == 2);
        Check(new Rect(24, 0, 56, 10), 136, 145, ice == 2);

        void Check(Rect source, int destX, int destY, bool shown)
        {
            var part = d.Host.Assets.Image(24);
            var background = d.Host.Assets.Image(AdvertisingScreen.Background);
            var painted = 0;
            for (var y = 0; y < source.H; y++)
                for (var x = 0; x < source.W; x++)
                {
                    var color = part.Pixels[(source.Y + y) * part.Width + source.X + x];
                    var plain = background.Pixels[(destY + y) * background.Width + destX + x];
                    var visible = shown && color != StadiumScreen.PartMask;
                    painted += visible && color != plain ? 1 : 0;
                    Assert.Equal(visible ? color : plain, At(d, destX + x, destY + y));
                }
            Assert.Equal(shown, painted > 0);
        }
    }

    /// <summary>Firmen-Info: Titel Farbe 7 (Grundlinie 100), Zeilen Farbe 1 ab Grundlinie 113, beide mit Schatten 5 (Datei 0x2BD67–0x2BDE0).</summary>
    [GameDataFact]
    public void Werbung_FirmenInfo_FarbenUndSchatten()
    {
        var d = Start();
        d.OpenTile("Werbung");
        Click(d, AdvertisingScreen.BoardRect(0));
        Click(d, AdvertisingScreen.InfoButton);
        Assert.True(Assert.IsType<AdvertisingScreen>(d.Host.Current).ShowsInfo);
        d.Frame();
        var title = Bounds(d, new Rect(40, 94, 240, 8), 7);
        Assert.Equal((96, 100), (title.Y0, Math.Min(title.Y1, 100)));
        var shadow = Bounds(d, new Rect(40, 94, 240, 8), 5);
        Assert.Equal((title.X0 + 1, title.Y0 + 1), (shadow.X0, shadow.Y0));
        Assert.Equal(109, Bounds(d, new Rect(40, 103, 240, 12), 1).Y0);
        Assert.Equal(110, Bounds(d, new Rect(40, 103, 240, 12), 5).Y0);
    }

    // ---- Jugend ----------------------------------------------------------------------------

    /// <summary>Linksklicks ins Leere bleiben ohne Wirkung, nur die rechte Taste kehrt zurück (Datei 0x3A85C).</summary>
    [GameDataFact]
    public void Jugend_SchliesstNurMitRechterTaste()
    {
        var d = Start();
        d.OpenTile("Jugend");
        d.Click(2, 2);
        d.Click(300, 230);
        d.Click(150, 100);
        Assert.IsType<YouthScreen>(d.Host.Current);
        d.RightClick(2, 2);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>Linien, Achsen und Teilstriche der Ligatafel (Datei 0x3A314–0x3A631), Farben als Index.</summary>
    [GameDataFact]
    public void Jugend_Ligatafel_LinienAchsenTeilstriche()
    {
        var d = Start();
        d.OpenTile("Jugend");
        d.Move(319, 239);
        for (var l = 0; l < 3; l++)
        {
            var y = 53 + 24 * l;
            Assert.Equal((18, 18), (At(d, 56, y), At(d, 242, y)));
            Assert.NotEqual(18, At(d, 243, y));
            Assert.Equal((9, 9), (At(d, 58, y + 1), At(d, 242, y + 1)));
            Assert.NotEqual(9, At(d, 57, y + 1));
        }
        Assert.Equal((18, 29), (At(d, 240, 125), At(d, 240, 126)));

        Assert.Equal((29, 5, 29), (At(d, 53, 53), At(d, 54, 52), At(d, 55, 53)));
        Assert.Equal((29, 5, 29), (At(d, 53, 120), At(d, 54, 120), At(d, 55, 120)));
        Assert.Equal((29, 5, 29), (At(d, 242, 126), At(d, 243, 127), At(d, 242, 128)));
        var ticks = Enumerable.Range(54, 72).Where(y => At(d, 56, y) == 29 && At(d, 57, y) == 29);
        Assert.Equal(Enumerable.Range(0, 36).Select(i => 54 + 2 * i), ticks);
        Assert.Equal(161, Bounds(d, new Rect(120, 158, 38, 9), 1).Y0); // Beschriftung der Förderung in Farbe 1
    }

    /// <summary>
    /// Ligatafel: Rahmen (31 | 21)–(270 | 134) (Datei 0x3A277–0x3A28B), Titel Farbe 7 mit Schatten 1 (Datei 0x3A2C9–0x3A2EB), Fahnentext mit
    /// zweistelliger Liga (Datei 0x3A483–0x3A541, DGROUP 0x374 = 2).
    /// </summary>
    [GameDataFact]
    public void Jugend_Ligatafel_RahmenTitelFahnentext()
    {
        var d = Start();
        var team = d.Game.Finance(d.Game.ActiveManager).Youth[0];
        (team.League, team.Rank) = (2, 3);
        d.OpenTile("Jugend");
        d.Move(319, 239);

        var background = d.Host.Assets.Image(MainMenuScreen.Background);
        bool Plain(int y) => Enumerable.Range(31, 240).All(x => At(d, x, y) == background.Pixels[y * background.Width + x]);
        Assert.True(Plain(20));
        Assert.False(Plain(21));
        Assert.False(Plain(134));
        Assert.True(Plain(135));

        var title = Bounds(d, new Rect(60, 25, 180, 21), 7);
        var shadow = Bounds(d, new Rect(60, 25, 180, 21), 1);
        Assert.Equal((title.X0 + 1, title.X1 + 1, title.Y0 + 1, title.Y1 + 1), shadow);

        // Stange bei x 60 ab y 54 + 24 + 4 = 82, Text ab x 62 auf Grundlinie 82 + 16 − 5 = 93; vor der Liga steht eine Ziffernbreite Abstand
        var mini = d.Host.Assets.Mini;
        var expected = new Surface();
        var color = YouthScreen.TeamColors[0];
        CompetitionWidgets.Left(expected, mini, 62, 93, "3.Platz", color);
        CompetitionWidgets.Left(expected, mini, 62 + mini.Measure("3.Platz") + mini.Measure("0"), 93, "2.Liga", color);
        for (var y = 89; y <= 93; y++)
            for (var x = 62; x < 128; x++)
                Assert.True((expected.Pixels[y * Surface.Width + x] == color) == (At(d, x, y) == color), $"({x}|{y})");
    }

    // ---- Stadion ---------------------------------------------------------------------------

    private static (ScreenDriver Driver, StadiumScreen Screen, Stadium Stadium) Stadion(long money)
    {
        var d = Start();
        d.Game.ActiveManager.SetMoney(money);
        d.OpenTile("Stadion");
        return (d, Assert.IsType<StadiumScreen>(d.Host.Current), d.Game.Finance(d.Game.ActiveManager).Stadium);
    }

    private static readonly StadiumScreen.Choice Kino = new(StadiumProject.Feature, StadiumFeature.Kino);

    /// <summary>Nur fünf Bereiche haben eine Fläche im Bild; die Zeilen der Tabellen liegen bei y 173 + 7 n bzw. 172 und 179 (Datei 0x3DC59–0x3DCB7).</summary>
    [Fact]
    public void Stadion_Trefferflaechen()
    {
        Assert.Equal(StadiumScreen.PartOrder, StadiumScreen.Hotspots.Select(h => h.Feature));
        Assert.Null(StadiumScreen.HotspotAt(150, 56)); // Reihe über der Halle
        for (var i = 0; i < Stadium.FeatureCount; i++)
            Assert.Equal(new Rect(0, 173 + 7 * i, 185, i == 8 ? 5 : 7), StadiumScreen.FeatureRow(i));
        Assert.Equal(new Rect(213, 172, 107, 7), StadiumScreen.SeatsRow);
        Assert.Equal(new Rect(213, 179, 107, 7), StadiumScreen.StandingRow);
        Assert.Equal(new Rect(213, 208, 103, 11), StadiumScreen.LevelBox);
    }

    /// <summary>Die rechte Taste bricht nur die Stufenwahl ab, oben wie unten, und schaltet dabei die Tabelle nicht um (Datei 0x3E080).</summary>
    [GameDataTheory]
    [InlineData(50, 50)]
    [InlineData(50, 230)]
    public void Stadion_RechteTasteBeendetNurDieStufenwahl(int x, int y)
    {
        var (d, screen, _) = Stadion(2_000_000);
        d.Click(50, 50);
        Assert.Equal(Kino, screen.Selected);
        d.RightClick(x, y);
        Assert.Same(screen, d.Host.Current);
        Assert.Null(screen.Selected);
        Assert.False(screen.ShowsBuildTable);
        d.RightClick(50, 50);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>Während der Stufenwahl wirken nur die Pfeile der Stufe und das Feld (Datei 0x3E05B–0x3E1FB).</summary>
    [GameDataFact]
    public void Stadion_StufenwahlSperrtAllesAndere()
    {
        var (d, screen, stadium) = Stadion(2_000_000);
        d.Click(50, 50);
        var price = stadium.TicketPrice;
        Click(d, StadiumScreen.TicketUp);
        Assert.Equal(price, stadium.TicketPrice);
        Click(d, StadiumScreen.FeatureRow((int)StadiumFeature.Kuehlanlage));
        Assert.Equal(Kino, screen.Selected);
        Click(d, StadiumScreen.LevelUp);
        Assert.Equal(2, screen.Target);

        // Überfahren ändert die Hinweiszeile nicht
        var hint = Hint(d);
        d.Move(260, 100);
        Assert.Equal(hint, Hint(d));
        d.RightClick(260, 100);
        d.Move(261, 100);
        Assert.NotEqual(hint, Hint(d));

        static byte[] Hint(ScreenDriver d) =>
            [.. Enumerable.Range(201, 6).SelectMany(y => Enumerable.Range(213, 103).Select(x => At(d, x, y)))];
    }

    /// <summary>
    /// Feld der Stufe: Klick bei 212 &lt; x &lt; 316. Reicht das Konto nicht, endet die Auswahl ohne Frage (Datei 0x3E229 → 0x3E490); im Minus gibt es
    /// abweichend vom Original kein Angebot.
    /// </summary>
    [GameDataTheory]
    [InlineData(2_000_000, 212, false, true)]
    [InlineData(2_000_000, 213, true, true)]
    [InlineData(2_000_000, 315, true, true)]
    [InlineData(2_000_000, 316, false, true)]
    [InlineData(1_000, 250, false, false)]
    [InlineData(-50_000, 250, false, false)]
    public void Stadion_FeldDerStufe(long money, int x, bool asks, bool stillSelected)
    {
        var (d, screen, _) = Stadion(money);
        d.Click(50, 50);
        Assert.Equal(Kino, screen.Selected);
        d.Click(x, 213);
        Assert.Equal(asks, screen.AsksConfirmation);
        Assert.Equal(stillSelected, screen.Selected is not null);
        Assert.Equal(money, d.Game.ActiveManager.Money);
    }

    /// <summary>Farben: Beschriftung 30, „Konto“ samt Betrag 11, Rahmen der Stufe 2 bei (213 | 208)–(315 | 218), Linie y 168 Farbe 0.</summary>
    [GameDataFact]
    public void Stadion_Farben()
    {
        var (d, _, _) = Stadion(2_000_000);
        d.Click(50, 50);
        d.Move(319, 239);
        Assert.Equal((213, 208), (Bounds(d, new Rect(212, 207, 108, 13), 2).X0, Bounds(d, new Rect(212, 207, 108, 13), 2).Y0));
        Assert.Equal((315, 218), (Bounds(d, new Rect(212, 207, 108, 13), 2).X1, Bounds(d, new Rect(212, 207, 108, 13), 2).Y1));
        Assert.Equal((213, 232), (Bounds(d, new Rect(205, 230, 110, 9), 11).X0, Bounds(d, new Rect(205, 230, 110, 9), 11).Y0));
        Assert.Equal((1, 173), (Bounds(d, new Rect(0, 169, 54, 10), 30).X0, Bounds(d, new Rect(0, 169, 54, 10), 30).Y0));
        Assert.Equal(0, At(d, 160, 168));
    }

    /// <summary>
    /// Kosten der Stufe: Farbe 8, wenn das Konto reicht, sonst 17; eine höhere Stufe nur, wenn das Konto sie deckt. Im Minus gilt das Konto
    /// abweichend vom Original (Datei 0x3E11F–0x3E12A, 0x3E5B0–0x3E5B7) als zu klein.
    /// </summary>
    [GameDataTheory]
    [InlineData(2_000_000, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(-50_000, false)]
    public void Stadion_KostenfarbeUndHoehereStufe(long money, bool affordable)
    {
        var (d, screen, _) = Stadion(money);
        d.Click(50, 50);
        var costs = new Rect(213, 221, 103, 5);
        int Count(byte color) => Enumerable.Range(costs.Y, costs.H).Sum(y => Enumerable.Range(costs.X, costs.W).Count(x => At(d, x, y) == color));
        Assert.Equal((affordable, !affordable), (Count(8) > 0, Count(17) > 0));
        Click(d, StadiumScreen.LevelUp);
        Assert.Equal(affordable ? 2 : 1, screen.Target);
    }

    /// <summary>
    /// Mit dem Ende der Stufenwahl verschwindet die Hinweiszeile (Datei 0x3E490); sie erscheint erst wieder, wenn die Maus einen anderen Bereich
    /// erreicht (Datei 0x3DCBA).
    /// </summary>
    [GameDataFact]
    public void Stadion_HinweiszeileNachDemAbbruch()
    {
        var (d, screen, _) = Stadion(2_000_000);
        d.Click(50, 50);
        Assert.True(HasHint());
        d.RightClick(50, 50);
        Assert.Null(screen.Selected);
        Assert.False(HasHint());
        d.Move(51, 51); // noch im Kino
        Assert.False(HasHint());
        d.Move(260, 100);
        Assert.True(HasHint());

        bool HasHint() => Enumerable.Range(201, 5).Any(y => Enumerable.Range(213, 100).Any(x => At(d, x, y) == 31));
    }

    /// <summary>Restwochen der Tabelle „Bau“ mit Mindestbreite 2 (Datei 0x3D582–0x3D5A3, 0x3D6FC–0x3D71D), die Lücke ist so breit wie „0“.</summary>
    [Theory]
    [InlineData(1, "SITZE MIT KISSEN (Noch \u20071 Woche)", "3.500 (\u20071)")]
    [InlineData(8, "SITZE MIT KISSEN (Noch \u20078 Wochen)", "3.500 (\u20078)")]
    [InlineData(12, "SITZE MIT KISSEN (Noch 12 Wochen)", "3.500 (12)")]
    public void Stadion_BauTabelle_RestwochenZweistellig(int weeks, string feature, string places)
    {
        var stadium = new Stadium { Seats = 3_000, Standing = 3_000 };
        stadium.Begin(StadiumProject.Feature, StadiumFeature.Sitzkomfort, 1, weeks);
        stadium.Begin(StadiumProject.Sitzplaetze, default, 1, weeks);
        stadium.Begin(StadiumProject.Stehplaetze, default, 1, weeks);
        Assert.Equal(feature, StadiumScreen.FeatureValue(stadium, StadiumFeature.Sitzkomfort, buildMode: true));
        Assert.Equal(places, StadiumScreen.PlacesValue(stadium, StadiumProject.Sitzplaetze, buildMode: true));
        Assert.Equal(places, StadiumScreen.PlacesValue(stadium, StadiumProject.Stehplaetze, buildMode: true));
    }

    /// <summary>
    /// Vor jeder Tabelle wird nur bis x 188 gelöscht (Datei 0x3D46A): Nach dem Zurückschalten bleibt die Klammer von „(Noch 8 Wochen)“ bei x 189
    /// und 190 stehen (Bild <c>file43_7</c>), vor dem ersten Umschalten ist dort nichts.
    /// </summary>
    [GameDataFact]
    public void Stadion_KlammerDerBauTabelleBleibtStehen()
    {
        var (d, screen, stadium) = Stadion(2_000_000);
        stadium.Begin(StadiumProject.Feature, StadiumFeature.Sitzkomfort, 1, 8);
        var free = new Rect(189, 169, 3, 71);
        d.Move(319, 239);
        Assert.Equal(0, Marks(free));
        d.RightClick(100, 232);
        Assert.True(screen.ShowsBuildTable);
        var bracket = Marks(free);
        Assert.Equal((189, 190, 194, 198), Bounds(d, free, 1));
        d.RightClick(100, 232);
        Assert.False(screen.ShowsBuildTable);
        Assert.Equal(bracket, Marks(free));
        Assert.Equal((189, 190, 194, 198), Bounds(d, free, 1));
        Assert.Equal(0, Marks(new Rect(0, 169, 189, 71)));

        int Marks(Rect area) => Enumerable.Range(area.Y, area.H).Sum(y => Enumerable.Range(area.X, area.W).Count(x => At(d, x, y) == 1));
    }

    // ---- WM-Vorbereitung und Meisterfoto ---------------------------------------------------

    /// <summary>„Sie haben nicht / genug Geld !“ ist eine Kurzmeldung (Datei 0x3C2A3 → 0x3C2C5), die von selbst verschwindet.</summary>
    [GameDataFact]
    public void WmVorbereitung_ZuWenigGeld_IstKurzmeldung()
    {
        var d = Start();
        var game = d.Game;
        game.National.AppointNationalCoach(game.Managers[0]);
        var screen = new FriendliesScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        game.National.NationalAccount = 0;
        var tile = FriendliesScreen.Tile(Enumerable.Range(0, WorldCup.Teams).First(i => screen.Nations[i] != NationalTeams.Germany));
        Click(d, tile);
        d.Click(tile.X + 5, tile.Y + 5);
        var message = Assert.IsType<ShortMessage>(screen.Message.Short);
        Assert.Equal(("Sie haben nicht", "genug Geld !"), (message.Line1, message.Line2));
        d.Frames(message.TotalFrames);
        Assert.Null(screen.Message.Short);
        Assert.False(screen.Message.Visible);
    }

    /// <summary>
    /// Nach der Kurzmeldung bleibt das Land gewählt (Datei 0x3C2CD → 0x3C346): Jeder weitere Klick darauf meldet wieder, n Klicks ergeben
    /// n − 1 Meldungen. Verlässt die Maus das Land, verfällt die Wahl (Datei 0x3C2E4–0x3C342).
    /// </summary>
    [GameDataTheory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void WmVorbereitung_LandBleibtNachDerKurzmeldungGewaehlt(int clicks)
    {
        var d = Start();
        var game = d.Game;
        game.National.AppointNationalCoach(game.Managers[0]);
        var screen = new FriendliesScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        game.National.NationalAccount = 0;
        var tile = FriendliesScreen.Tile(Enumerable.Range(0, WorldCup.Teams).First(i => screen.Nations[i] != NationalTeams.Germany));
        var messages = 0;
        for (var i = 0; i < clicks; i++)
        {
            Click(d, tile);
            if (screen.Message.Short is not { } message)
                continue;
            messages++;
            d.Frames(message.TotalFrames);
            Assert.False(screen.Message.Visible);
        }
        Assert.Equal(clicks - 1, messages);
        Assert.NotNull(screen.Selected);
        d.Move(5, 120);
        Assert.Null(screen.Selected);
        Assert.Empty(game.National.NationalCoach!.Friendlies);
    }

    /// <summary>Ein Spiel hebt die Wahl auf (Datei 0x3C298), die Kurzmeldung nach dem achten nicht (Datei 0x3C2B5 → 0x3C346).</summary>
    [GameDataFact]
    public void WmVorbereitung_WahlNachSpielUndNachAchtSpielen()
    {
        var d = Start();
        var game = d.Game;
        game.National.AppointNationalCoach(game.Managers[0]);
        game.National.AutoNominate();
        game.National.NationalAccount = 10_000_000;
        var screen = new FriendliesScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        var tile = FriendliesScreen.Tile(Enumerable.Range(0, WorldCup.Teams).First(i => screen.Nations[i] != NationalTeams.Germany));
        for (var i = 0; i < NationalCoach.MaxFriendlies; i++)
        {
            Click(d, tile);
            Assert.NotNull(screen.Selected);
            Click(d, tile);
            Assert.Null(screen.Selected);
            Assert.Equal(i + 1, game.National.NationalCoach!.Friendlies.Count);
        }
        Click(d, tile);
        Click(d, tile);
        Assert.Equal("Nicht mehr als", Assert.IsType<ShortMessage>(screen.Message.Short).Line1);
        Assert.NotNull(screen.Selected);
    }

    /// <summary>Das Meisterfoto wartet auf eine Maustaste (Datei 0x0B908), links wie rechts.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Meisterfoto_BleibtBisZurMaustaste(bool right)
    {
        var d = Start();
        var back = d.Host.Current!;
        var photo = new SeasonEndTrophyScreen(d.Host, new TrophyStep(0, Title.GermanChampion, d.Game.ActiveManager.ClubIndex), back);
        d.Host.Show(photo);
        d.Frames(2_000);
        Assert.Same(photo, d.Host.Current);
        if (right)
            d.RightClick(10, 10);
        else
            d.Click(10, 10);
        Assert.Same(back, d.Host.Current);
    }
}
