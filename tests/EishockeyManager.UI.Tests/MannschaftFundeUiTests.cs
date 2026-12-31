using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Taktik, Training und Aufstellung: Klickflächen, gehaltene Pfeile und Darstellung wie im Original. Beleg der Flächen und Pausen: Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_funde_mannschaft.py</c>.
/// </summary>
public class MannschaftFundeUiTests
{
    private static (ScreenDriver Driver, GameState Game, Club Club) Open(string tile)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.ActiveManager.SetScrolling(false);
        d.OpenTile(tile);
        return (d, game, game.Clubs[game.ActiveManager.ClubIndex]);
    }

    private static byte Pixel(ScreenDriver d, int x, int y) => d.Surface.Pixels[y * Surface.Width + x];

    private static void Hold(ScreenDriver d, int x, int y, int frames, bool click)
    {
        for (var i = 0; i < frames; i++)
        {
            var first = click && i == 0;
            d.Frame(f => { f.MouseX = x; f.MouseY = y; f.LeftDown = true; f.LeftClick = first; });
        }
    }

    // ---- Taktik ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Ein gehaltener Zahlenpfeil zählt nach 15, 12, 9, 6, 3, 3 … weiter (0x130EE: ein Drittel davon in BIOS-Takten, also 16, 13, 10, 7, 3
    /// Bilder). Neben der Hälfte endet es, bis neu geklickt wird. Vorher ein Schritt je Klick.
    /// </summary>
    [GameDataFact]
    public void GehaltenerZahlenpfeil_ZaehltSchnellerWeiter()
    {
        var (d, _, club) = Open("Taktik");
        club.Tactics.EffortMode = TacticMode.Semi;
        var arrows = TacticsScreen.SituationArrows(ScoreSituation.Base, attack: false);
        int Value() => club.Tactics.Effort(0, ScoreSituation.Base);
        var steps = new List<int>();
        var frame = 0;
        var last = 0;
        for (; steps.Count < 7; frame++)
        {
            Assert.True(frame < 200);
            Hold(d, arrows.X + 3, arrows.Y + 3, 1, click: frame == 0);
            if (Value() != last)
                steps.Add(frame);
            last = Value();
        }
        Assert.Equal(7, last);
        Assert.Equal([0, 16, 29, 39, 46, 49, 52], steps);

        Hold(d, arrows.X + 3, arrows.Y + 11, 100, click: false); // andere Hälfte: Ende
        Hold(d, arrows.X + 3, arrows.Y + 3, 100, click: false); // zurück ohne neuen Klick
        Assert.Equal(7, Value());
        d.Move(5, 230);
        Hold(d, arrows.X + 3, arrows.Y + 11, 20, click: true);
        Assert.Equal(5, Value());
        d.Move(5, 230);
        d.Frames(100);
        Assert.Equal(5, Value());
    }

    /// <summary>
    /// [ORIGINAL] Pfeilflächen (Datei 0x48716–0x487B8): Zahlenpfeile y 103–109 plus, 110–118 minus, Moduspfeile y 81–89 zurück, 90–98 weiter; je x 10
    /// Pixel. Vorher 102–108 / 109–116 und 81–88 / 89–97.
    /// </summary>
    [Fact]
    public void Pfeilflaechen_WieImOriginal()
    {
        static (int, int) Span(Rect r, int sign)
        {
            var hits = Enumerable.Range(0, 240).Where(y => TacticsScreen.Step(r, r.X, y) == sign).ToList();
            Assert.Equal(hits.Count, hits[^1] - hits[0] + 1);
            return (hits[0], hits[^1]);
        }

        var number = TacticsScreen.SituationArrows(ScoreSituation.Base, attack: false);
        Assert.Equal(((103, 109), (110, 118)), (Span(number, 1), Span(number, -1)));
        var minutes = TacticsScreen.MinutesArrows(3, forwards: true);
        Assert.Equal(((194, 200), (201, 209)), (Span(minutes, 1), Span(minutes, -1)));
        Assert.Equal(((81, 89), (90, 98)), (Span(TacticsScreen.EffortArrows, 1), Span(TacticsScreen.EffortArrows, -1)));
        Assert.Equal((177, 186), (Enumerable.Range(0, 320).First(x => TacticsScreen.Step(number, x, 104) is not null),
            Enumerable.Range(0, 320).Last(x => TacticsScreen.Step(number, x, 104) is not null)));
    }

    /// <summary>[ORIGINAL] Reiterfläche 24 × 15 ab (182 + 25 · Block | 35) (Datei 0x484EB–0x4853C); vorher 21 × 12 ab y 36.</summary>
    [GameDataTheory]
    [InlineData(207, 35, 1)]
    [InlineData(230, 49, 1)]
    [InlineData(206, 42, 0)]
    [InlineData(231, 42, 0)]
    [InlineData(210, 34, 0)]
    [InlineData(210, 50, 0)]
    public void Reiterflaeche_WieImOriginal(int x, int y, int block)
    {
        var (d, _, _) = Open("Taktik");
        d.Click(x, y);
        Assert.Equal(block, Assert.IsType<TacticsScreen>(d.Host.Current).Block);
    }

    /// <summary>
    /// [ORIGINAL] Knopf „Aufstellung“ x ab 246, y ab 225 bis zum Rand (Datei 0x484CF–0x484DA); ein Linksklick bei y &lt; 14 verlässt (Datei
    /// 0x484AF–0x484B9). Vorher reichte der Knopf von y 224 und nur bis x 317, der Klick oben tat nichts.
    /// </summary>
    [GameDataTheory]
    [InlineData(246, 225, typeof(LineupScreen))]
    [InlineData(319, 239, typeof(LineupScreen))]
    [InlineData(250, 224, typeof(TacticsScreen))]
    [InlineData(245, 230, typeof(TacticsScreen))]
    [InlineData(200, 13, typeof(MainMenuScreen))]
    [InlineData(200, 14, typeof(TacticsScreen))]
    public void Taktik_VerlassenUndKnopf(int x, int y, Type expected)
    {
        var (d, _, _) = Open("Taktik");
        d.Click(x, y);
        Assert.IsType(expected, d.Host.Current);
    }

    // ---- Training --------------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Die alte Unterstreichung wird in Farbe 2 übermalt und bleibt (Datei 0x5A388–0x5A3A0); beim Öffnen steht sie schon unter der zweiten
    /// Art (DOSBox `pixel_training`, x 56 bis 84). Vorher nur die gelbe Linie.
    /// </summary>
    [GameDataFact]
    public void Training_AlteUnterstreichungBleibt()
    {
        var (d, _, _) = Open("Training");
        int[] Colours(int kind) => [.. Enumerable.Range(26 + 30 * kind, 29).Select(x => (int)Pixel(d, x, TrainingScreen.UnderlineY)).Distinct()];
        d.Move(5, 5);
        Assert.Equal(([24], [2]), (Colours(0), Colours(1)), new Comparer());
        var before = Colours(4);
        d.Click(26 + 30 * 3 + 5, 220);
        d.Move(5, 5);
        Assert.Equal(([2], [24]), (Colours(0), Colours(3)), new Comparer());
        d.Click(26 + 5, 220);
        d.Move(5, 5);
        Assert.Equal(([24], [2]), (Colours(0), Colours(3)), new Comparer());
        Assert.Equal([2], Colours(1));
        Assert.Equal(before, Colours(4));
    }

    private sealed class Comparer : IEqualityComparer<(int[], int[])>
    {
        public bool Equals((int[], int[]) x, (int[], int[]) y) => x.Item1.SequenceEqual(y.Item1) && x.Item2.SequenceEqual(y.Item2);

        public int GetHashCode((int[], int[]) obj) => 0;
    }

    /// <summary>
    /// [ORIGINAL] Ohne Torhüter im Kader stehen die Balken auf x 148–151, 157–160 und 166–169 (Nachbildung von 0x59DBF–0x5A1D9), mit allen Gruppen auf
    /// 148–153, 157–162, 166–171. Vorher blieb für die leere Gruppe eine Lücke.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Training_BalkenRueckenNach(bool goalkeepers)
    {
        var (d, _, club) = Open("Training");
        if (!goalkeepers)
            foreach (var p in club.Players.Where(p => p.Role == PlayerRole.Goalkeeper).ToList())
            {
                club.Lineup.Remove(p);
                club.WritablePlayers.Remove(p);
            }
        d.Move(5, 5);
        for (var value = 0; value < 3; value++)
        {
            var colours = TrainingScreen.BarColors[value];
            var x0 = TrainingScreen.BarX(value);
            var columns = Enumerable.Range(x0, 8).TakeWhile(x => Pixel(d, x, TrainingScreen.BarBottom) == colours[(x - x0) % 2]).Count();
            Assert.Equal(goalkeepers ? 6 : 4, columns);
        }
    }

    // ---- Aufstellung -----------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Zeile unter der Maus nach 0x41683: (y − 29) / 6 zur Null hin, y 24–34 ist die erste Zeile, x bis 0xE9. Vorher begann jede Zeile ein
    /// Pixel zu früh, y 34 traf die zweite.
    /// </summary>
    [Fact]
    public void Zeilenklick_RechnetWieDieHinweiszeile()
    {
        int[] Rows(int row) => [.. Enumerable.Range(0, 240).Where(y => LineupScreen.RowAt(100, y, 25) == row)];
        Assert.Equal((24, 34), (Rows(0)[0], Rows(0)[^1]));
        Assert.Equal((35, 40), (Rows(1)[0], Rows(1)[^1]));
        Assert.Equal((173, 178), (Rows(24)[0], Rows(24)[^1]));
        Assert.Equal((0, -1), (LineupScreen.RowAt(233, 30, 25), LineupScreen.RowAt(234, 30, 25)));
        Assert.Equal(0, LineupScreen.RowAt(0, 30, 25));
    }

    [GameDataTheory]
    [InlineData(34, 0)]
    [InlineData(35, 1)]
    public void Zeilenklick_TrifftDieZeileDerHinweiszeile(int y, int row)
    {
        var (d, _, club) = Open("Aufstellung");
        foreach (var slot in LineupSlot.ClearOrder)
            club.ClearLineupSlot(slot);
        var player = TeamUi.Rows(club)[row];
        club.Undress(player); // der zweite Torhüter ist Ersatz
        Assert.False(club.IsDressed(player));
        d.RightClick(150, y);
        Assert.True(club.IsDressed(player));
    }

    /// <summary>[ORIGINAL] Spalte ART eines Ausgeliehenen in 0x13 (Kaderplatz +0x0C ≠ 0, Datei 0x42054–0x4205E), der Rest in der Farbe der Zeile.</summary>
    [GameDataFact]
    public void Ausgeliehener_ArtInFarbe19()
    {
        var (d, game, club) = Open("Aufstellung");
        var row = TeamUi.Rows(club).ToList().FindIndex(p => p.Role == PlayerRole.Forward);
        var y = LineupScreen.FirstRowY + row * LineupScreen.RowPitch;
        int Count(int x0, int x1, byte c) => Enumerable.Range(x0, x1 - x0).Sum(x => Enumerable.Range(y, 5).Count(v => Pixel(d, x, v) == c));
        d.Move(300, 235);
        var normal = Count(18, 34, 9);
        Assert.True(normal > 5);
        TeamUi.Rows(club)[row].SetLoan(true, null);
        d.Move(300, 235);
        Assert.Equal((0, normal), (Count(18, 34, 9), Count(18, 34, 0x13)));
        Assert.Equal(0, Count(36, 90, 0x13));
        Assert.True(Count(36, 90, 9) > 5);
    }

    /// <summary>[ORIGINAL] Im Satz 5 trägt +0x0C immer den Verein: ART steht in jeder Zeile in 0x13 (DOSBox `file19_06`, `file19_07`).</summary>
    [GameDataFact]
    public void Nationalteam_ArtInFarbe19()
    {
        var (d, _, coach) = NationalCoachLiveInterventionScreenTests.StartWorldCup();
        d.Host.Show(new NationalLineupScreen(d.Host, d.Host.Current!));
        d.Move(300, 235);
        for (var row = 0; row < coach.Rows.Count; row++)
        {
            var y = LineupScreen.FirstRowY + row * LineupScreen.RowPitch;
            var art = Enumerable.Range(18, 14).SelectMany(x => Enumerable.Range(y, 5).Select(v => Pixel(d, x, v))).ToList();
            Assert.Contains((byte)0x13, art);
            Assert.DoesNotContain(TeamUi.RoleColor(coach.Rows[row].Role), art);
        }
    }
}
