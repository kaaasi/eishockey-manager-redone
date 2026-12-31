using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.ManagerArea;

/// <summary>
/// Bildschirm „Jugendteams“ (Manager → Jugend), vermessen am UI-Video (8:33–8:45): oben der Tabellenstand der
/// drei Jugendmannschaften als Fahnen in drei Ligen, unten die Förderung je Mannschaft als Balken.
/// Klick in einen Balken setzt die Förderung, links/rechts daneben ändert sie um einen Schritt.
/// </summary>
/// <remarks>
/// [ORIGINAL] em.exe Datei 0x3A24B (Bildschirm) und 0x39BBD (Förderbalken); Zuordnung in <c>docs/finanzen-rekonstruktion.md</c>.
/// </remarks>
/// <remarks>
/// [ORIGINAL] Keine Talentsuche: Die Texte des „Spions“ nutzt nur die Transferliste (Datei 0x465F1, DGROUP 0x1339; A328).
/// [ORIGINAL] Nur die rechte Taste kehrt zurück (Datei 0x3A85C); ein Linksklick neben den Förderzeilen bleibt ohne Wirkung.
/// [REMAKE] Escape verlässt den Bildschirm ebenfalls.
/// </remarks>
public sealed class YouthScreen : Screen
{
    /// <summary>[ORIGINAL] Fenster aus 10 × 6 Rahmenteilen (24 × 19) ab (31 | 21) (Datei 0x3A277–0x3A28B).</summary>
    public static readonly Rect ChartWindow = new(31, 21, 240, 114);

    /// <summary>Förderfenster. [ORIGINAL] Rahmen bei (104|156), Datei 0x3A293 (UI-Video 8:37: Oberkante 156).</summary>
    public static readonly Rect FundingWindow = new(104, 156, 96, 76);

    /// <summary>Förderbalken der Mannschaft i (70 Pixel = Deckel der Mannschaft).</summary>
    /// <remarks>[ORIGINAL] Umriss (0x78|0xA7 + 24 · Team)–(0xBE|+11) in Farbe 0x1D, innen Farbe 5 (Datei 0x39C51, 0x39C73).</remarks>
    public static Rect Bar(int i) => new(120, 167 + 24 * i, 71, 12);

    /// <summary>[ORIGINAL] Ligalinien x 56–242 (Datei 0x3A314), helle Linie darunter ab x 58 (Datei 0x3A33D–0x3A35F).</summary>
    private const int ChartLeft = 56;
    private const int HighlightLeft = 58;
    private const int ChartRight = 242;
    private const int FirstLineY = 53;
    private const int LeaguePitch = 24;
    private static int FlagX(int i) => 60 + 69 * i;

    /// <summary>Farben rot, grün, blau für Fahnenstange, Beschriftung und Balken. [ORIGINAL] DGROUP 0x4ED5.</summary>
    public static readonly byte[] TeamColors = [Colors.Red, 15, 23];

    /// <summary>
    /// Fahnen (16 × 10) in kb\33 ab x = 30 + 16 · Team. [ORIGINAL] Quelle und Lage Datei 0x3A3F6 (kb\33 = Grafik 0x21,
    /// Datei 0x3A25C). [APPROX] Durchsichtig ist die Hintergrundfarbe 4 der Grafik (im Video durchsichtig; den Blit-Parameter
    /// 0xC0 nicht entschlüsselt).
    /// </summary>
    private const int FlagImage = 33;
    private const byte FlagTransparent = 4;

    /// <summary>Unterkante der Fahnenstange (Datei 0x3A3D9, y = 0x7D).</summary>
    private const int PoleBottom = 125;
    private const byte LineColor = 18;

    /// <summary>[ORIGINAL] Achsen (Datei 0x3A561–0x3A5D0): Farbe 29, die mittlere Linie 5; Teilstriche ebenfalls 29 (Datei 0x3A5DA).</summary>
    private const byte AxisColor = 29;
    private const byte AxisCoreColor = 5;

    /// <summary>[ORIGINAL] Beschriftung der Förderung (Datei 0x39C98, 0x39CC5, 0x39D27).</summary>
    private const byte LabelColor = 1;
    private const byte BarColor = 5;
    private const byte BarOutline = 0x1D;

    /// <summary>Innenfläche beider Fenster. [ORIGINAL] UI-Video 8:37 (81, 113, 130) = Farbe 4, nicht <see cref="Colors.PanelFill"/>.</summary>
    private const byte WindowFill = 4;

    /// <summary>Kästchenfarben je Team: hell (oben/links), Mitte, dunkel (unten/rechts). [ORIGINAL] DGROUP 0x4EAE, Funktion Datei 0x39AD6.</summary>
    private static readonly byte[,] BevelColors = { { 18, 17, 16 }, { 15, 13, 12 }, { 23, 22, 8 } };
    private const byte LineHighlight = 9;

    private readonly Screen _back;

    public YouthScreen(ScreenHost host, Screen back) : base(host) => _back = back;

    public override void Update(InputState input, GameActions actions)
    {
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        if (!input.LeftClick)
            return;
        for (var i = 0; i < 3; i++)
        {
            // [ORIGINAL] Datei 0x3A67F: Zeile y 0xA8–0xB1 (168–177) + 24 · Team über die ganze Breite; x < 121 und x > 190 sind
            // die Pfeile (± Schritt), dazwischen setzt der Klick die Förderung.
            var bar = Bar(i);
            if (input.MouseY <= bar.Y || input.MouseY >= bar.Y + 11)
                continue;
            var kind = (YouthTeamKind)i;
            var x = input.MouseX;
            if (x > bar.X + YouthTeam.BarPixels)
                actions.Finances.StepYouthFunding(kind, up: true);
            else if (x < bar.X + 1)
                actions.Finances.StepYouthFunding(kind, up: false);
            else
                actions.Finances.SetYouthFunding(kind, YouthTeam.BarFunding(kind, x - bar.X));
            return;
        }
    }

    /// <summary>
    /// Höhe der Fahne: oberes Ende der Fahnenstange. [ORIGINAL] Datei 0x3A3B2: <c>y = 0x36 + 24 · Liga + 2 · Platz</c>
    /// (0-basiert); 12. Platz 3. Liga = 124 (Folge 4 0:28:25), 6. Platz 3. Liga = 112 (UI-Video 8:35).
    /// </summary>
    public static int FlagY(YouthTeam team) => FirstLineY + 1 + LeaguePitch * (team.League - 1) + 2 * (team.Rank - 1);

    /// <summary>
    /// Grundlinie der Beschriftung „n.Platz m.Liga“. [ORIGINAL] Datei 0x3A435: y − 5, bei y &lt; 0x70 außerhalb der Bereiche
    /// 0x43–0x47 und 0x5B–0x5F 16 Pixel tiefer (unter der Fahne).
    /// </summary>
    public static int LabelBaseline(YouthTeam team)
    {
        var y = FlagY(team);
        if (y < 0x70 && y is not (>= 0x43 and <= 0x47) && y is not (>= 0x5B and <= 0x5F))
            y += 16;
        return y - 5;
    }

    public override void Draw(Surface s, GameView view)
    {
        var mini = Assets.Mini;
        var game = view.Game;
        var teams = game.Finance(game.ActiveManager).Youth;
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);

        Widgets.Frame(s, Assets, ChartWindow, FrameStyle.Orange, WindowFill);
        // [ORIGINAL] Datei 0x3A2C9–0x3A2EB: zentriert in x 31–270, Grundlinie 40, Farbe 7, Schatten 1.
        CompetitionWidgets.Centered(s, Assets.Bold, 31, 270, 40, "Jugendteams", 7, 1);
        // [ORIGINAL] Datei 0x3A314–0x3A373: vier rote Linien, unter den ersten drei je eine helle.
        for (var l = 0; l <= 3; l++)
        {
            var y = FirstLineY + LeaguePitch * l;
            s.HLine(ChartLeft, y, ChartRight - ChartLeft + 1, LineColor);
            if (l < 3)
                s.HLine(HighlightLeft, y + 1, ChartRight - HighlightLeft + 1, LineHighlight);
        }

        for (var i = 0; i < teams.Count; i++)
        {
            var team = teams[i];
            var color = TeamColors[i];
            var x = FlagX(i);
            var y = FlagY(team);
            s.VLine(x, y, PoleBottom - y + 1, color);
            s.Blit(Assets.Image(FlagImage), new Rect(30 + 16 * i, 0, 16, 10), x, y - 3, FlagTransparent);
            // [ORIGINAL] Datei 0x3A483–0x3A541: eine Zeichenkette „n.Platz“ + Liga mit Mindestbreite 2 (DGROUP 0x374) + „.Liga“,
            // linksbündig, Schatten schwarz (Argument 0).
            CompetitionWidgets.Centered(s, mini, x + 2, x + 2, LabelBaseline(team),
                $"{team.Rank}.Platz" + CompetitionWidgets.Number(team.League, 2) + ".Liga", color, Colors.Black, left: true);
        }
        DrawAxes(s);

        Widgets.Frame(s, Assets, FundingWindow, FrameStyle.Orange, WindowFill);
        for (var i = 0; i < teams.Count; i++)
        {
            var bar = Bar(i);
            // [ORIGINAL] Datei 0x39C98–0x39D31: Name ab x 120, „:“ ab x 157, Betrag mit Mindestbreite 5 ohne Punkt ab x 165, Grundlinie Balken − 2.
            CompetitionWidgets.Left(s, mini, bar.X, bar.Y - 2, teams[i].Label, LabelColor);
            CompetitionWidgets.Left(s, mini, 0x9D, bar.Y - 2, ":", LabelColor);
            CompetitionWidgets.Left(s, mini, 0xA5, bar.Y - 2, CompetitionWidgets.Number((int)teams[i].Funding, 5), LabelColor);
            s.Fill(bar, BarColor);
            s.Outline(bar, BarOutline);
            if (teams[i].BarFill > 0) // [ORIGINAL] Datei 0x39DAA: Kästchen (121|y+1)–(119+w|y+10)
                Bevel(s, bar.X + 1, bar.Y + 1, bar.X + teams[i].BarFill, bar.Y + 10, i);
            Bevel(s, 110, bar.Y + 2, 117, bar.Y + 7, i); // [ORIGINAL] Datei 0x39D75
        }
    }

    /// <summary>
    /// [ORIGINAL] Achsen nach den Fahnen (Datei 0x3A561–0x3A5D0, DGROUP 0x4EBD/0x4EC9): senkrecht x 53–55, waagrecht y 126–128, die
    /// mittlere Linie je 1 Pixel länger; danach Teilstriche bei x 56 und 57 in jeder zweiten Zeile von 54 bis 124 (Datei 0x3A5D0–0x3A631).
    /// </summary>
    private static void DrawAxes(Surface s)
    {
        s.VLine(53, 53, 74, AxisColor);
        s.VLine(54, 52, 76, AxisCoreColor);
        s.VLine(55, 53, 74, AxisColor);
        s.HLine(54, 126, 189, AxisColor);
        s.HLine(53, 127, 191, AxisCoreColor);
        s.HLine(54, 128, 189, AxisColor);
        for (var y = 54; y < 125; y += 2)
            s.HLine(56, y, 2, AxisColor);
    }

    /// <summary>Kästchen mit hellem Rand oben/links und dunklem unten/rechts (Eckpunkte einschließlich). [ORIGINAL] Datei 0x39AD6.</summary>
    private static void Bevel(Surface s, int x1, int y1, int x2, int y2, int team)
    {
        s.HLine(x1, y1, x2 - x1, BevelColors[team, 0]);
        s.VLine(x1, y1, y2 - y1 + 1, BevelColors[team, 0]);
        s.VLine(x2, y1, y2 - y1 + 1, BevelColors[team, 2]);
        s.HLine(x1 + 1, y2, x2 - x1, BevelColors[team, 2]);
        if (x2 - x1 > 1 && y2 - y1 > 1)
            s.Fill(new Rect(x1 + 1, y1 + 1, x2 - x1 - 1, y2 - y1 - 1), BevelColors[team, 1]);
    }
}

/// <summary>Anmeldung im Hauptmenü (Manager → Jugend).</summary>
internal static class YouthMenuEntries
{
    [MenuEntry("Jugend")]
    private static Screen Open(ScreenHost host, Screen back) => new YouthScreen(host, back);
}
