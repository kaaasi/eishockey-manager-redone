using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Screens.Statistics;

/// <summary>
/// „Ewige Tabelle“ (Statistiken → Früher): Punkte und Titel aller Vereine über alle Saisons, darunter die Ewige
/// Bilanz des Managers am Zug. Zeigt nur vorhandenen Zustand; die Pfeile verschieben die Liste.
/// </summary>
/// <remarks>
/// Aufbau aus em.exe (Datei 0x2E356), vermessen am Video „Die Oberfläche von EM“ (16:38–16:44):
/// <list type="bullet">
/// <item>[ORIGINAL] Fenster 9 × 6 Teile ab (50 | 23) und 9 × 4 Teile ab (50 | 154); Titel Flow zentriert um x = 100,
///   Grundlinie 41, Farbe 10, Schatten 28; Linien (57 … 259 | 51) und (57 … 259 | 173) Farbe 1.</item>
/// <item>[ORIGINAL] Pokale kb\36 (0 | 22 k, 22 × 22) bei (189 + 24 k | 29): Meister, DEB-Pokal, Europapokal;
///   Bildlauf-Pfeile kb\4 (20 | 0, 9 × 17) bei (165 | 30).</item>
/// <item>[ORIGINAL] Liste in einem Zwischenbild (Farbe 4): Zeile n Grundlinie 6 + 6 n, „n. Name“ (Mini) bei x = 9,
///   Punkte x = 105 (Mindestbreite 5), Titel x = 137 + 24 k (Mindestbreite 2); Farbe 30, Vereine der Manager 24.
///   Sichtbar: Ausschnitt (0 | 2 + 6 · Bildlauf), 200 × 72, bei (57 | 58) – zwölf Zeilen (Datei 0x2EAC4–0x2EAF0;
///   Probe FILE85 `pixel_frueher`).</item>
/// <item>[ORIGINAL] Unten: „Name (Platz.),“ + Punkte (Mindestbreite 5) + „ P.“ (Flow, zentriert 67 … 252, Grundlinie 167);
///   Kopf „GESAMT … HEIM … AUSWÄRTS“ (118 | 183), Zeilen PUNKTE, TORE, SIEGE, NIEDERLAGEN, UNENTSCH. bei
///   (62 | 192 + 7 k) in Farbe 24, Werte (Mindestbreite 4) in Farbe 24: Paare „a:b“ (PUNKTE, TORE) bei x = 110 + 52 Spalte, Einzelwerte
///   bei x = 120 + 52 Spalte (Datei 0x2E950–0x2E98A; Probe FILE85 `pixel_frueher`).</item>
/// <item>[ORIGINAL] Bedienung (Datei 0x2EB0B–0x2EC83): Pfeilpaar 0x4BA58 (165, 30, 165, 39, 0) oder gedrückte linke Taste bei
///   57 &lt; y &lt; 68 (vorwärts) bzw. 117 &lt; y &lt; 129 (zurück), jeweils bei jedem x; solange gedrückt ist, rollt die Liste weiter, je Zeile
///   in drei Schritten zu 2 Pixeln. Nur die rechte Taste schließt. [APPROX] Ein Schritt je Bild (das Original wartet je Schritt auf den
///   Strahlrücklauf, 70 Hz). [REMAKE] Pfeiltasten und Mausrad rollen, Escape schließt.</item>
/// </list>
/// </remarks>
public sealed class EternalTableScreen : Screen
{
    public static readonly Rect TopWindow = new(50, 23, 216, 114);
    public static readonly Rect BottomWindow = new(50, 154, 216, 76);
    public const int VisibleRows = 12;
    private const int RowHeight = 6, StepHeight = 2;
    public const string Header = "GESAMT             HEIM              AUSWÄRTS";
    public static readonly string[] RowLabels = ["PUNKTE", "TORE", "SIEGE", "NIEDERLAGEN", "UNENTSCH."];

    private readonly Screen _back;
    private readonly ArrowPair _arrows = new(165, 30, 165, 39);
    private int _scroll;
    private int _offset; // gezeichnete Lage in Pixeln, läuft _scroll nach
    private bool _held;  // [bp−0x18]: linke Taste auf diesem Bildschirm gedrückt

    public EternalTableScreen(ScreenHost host, Screen back) : base(host) => _back = back;

    /// <summary>Erste sichtbare Zeile, auf die die Liste rollt.</summary>
    public int Scroll => _scroll;

    /// <summary>Gezeichnete Verschiebung der Liste in Pixeln.</summary>
    public int Offset => _offset;

    private int MaxScroll => Math.Max(0, (Host.View.GameOrNull?.Statistics.EternalTable.Count ?? 0) - VisibleRows);

    public override void Update(InputState input, GameActions actions)
    {
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        _held = input.LeftClick || (_held && input.LeftDown);
        var arrow = _arrows.Update(input);
        var key = input.Pressed(Key.Down) || input.Wheel < 0 ? 1 : input.Pressed(Key.Up) || input.Wheel > 0 ? -1 : 0;
        // Ein neuer Klick oder Tastendruck während des Rollens beendet die laufende Zeile, damit er nicht verloren geht.
        if (input.LeftClick || key != 0)
            _offset = RowHeight * _scroll;
        if (_offset == RowHeight * _scroll)
        {
            var y = input.MouseY;
            if (key > 0 || arrow == 1 || (_held && y is > 57 and < 68))
                _scroll = Math.Min(MaxScroll, _scroll + 1);
            if (key < 0 || arrow == -1 || (_held && y is > 117 and < 129))
                _scroll = Math.Max(0, _scroll - 1);
        }
        _offset += StepHeight * Math.Sign(RowHeight * _scroll - _offset);
    }

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        Widgets.Frame(s, Assets, TopWindow, FrameStyle.Orange);
        Widgets.Frame(s, Assets, BottomWindow, FrameStyle.Orange);
        CompetitionWidgets.Centered(s, Assets.Flow, 100, 100, 41, "Ewige Tabelle", 10, 28);
        s.HLine(57, 51, 259 - 57 + 1, 1);
        s.HLine(57, 173, 259 - 57 + 1, 1);
        var trophies = Assets.Image(EuropeanCupScreen.TrophyGraphic);
        for (var k = 0; k < 3; k++)
            s.Blit(trophies, new Rect(0, 22 * k, 22, 22), 189 + 24 * k, 29);
        s.Blit(Assets.Image(ArrowPair.Image), new Rect(20, 0, 9, 17), 165, 30);
        _arrows.Draw(s, Assets.Image(ArrowPair.Image));

        if (view.GameOrNull is not { } game)
            return;
        DrawList(s, game);
        DrawBalance(s, game);
    }

    private void DrawList(Surface s, GameState game)
    {
        var buffer = new Surface { Palette = s.Palette };
        buffer.Clear(4);
        var mini = Assets.Mini;
        var managers = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var table = game.Statistics.EternalTable;
        // Nur die sichtbaren Zeilen (das Original zeichnet alle und blendet ab Pixelzeile 2 + Verschiebung ein); der Rand nimmt die oben
        // angeschnittene Zeile auf.
        const int margin = 12;
        var first = _offset / RowHeight;
        for (var n = first; n < table.Count && n < first + VisibleRows + 2; n++)
        {
            var e = table[n];
            var color = managers.Contains(e.Club) ? Colors.Yellow : Colors.TileBackground;
            var y = margin + 6 + RowHeight * n - _offset;
            CompetitionWidgets.Left(buffer, mini, 9, y, CompetitionWidgets.Number(n + 1, 2) + ". " + game.Clubs[e.Club].Name, color);
            CompetitionWidgets.Left(buffer, mini, 105, y, CompetitionWidgets.Number((int)(e.Points % 100000), 5), color);
            int[] titles = [e.Championships, e.CupWins, e.EuropeanCupWins];
            for (var k = 0; k < 3; k++)
                CompetitionWidgets.Left(buffer, mini, 137 + 24 * k, y, CompetitionWidgets.Number(titles[k], 2), color);
        }
        s.Blit(buffer.Pixels, Surface.Width, new Rect(0, margin + 2, 200, 72), 57, 58);
    }

    private void DrawBalance(Surface s, GameState game)
    {
        var managerIndex = game.CurrentManager;
        var club = game.Managers[managerIndex].ClubIndex;
        var rank = game.Statistics.EternalTable.Select((e, i) => (e, i)).First(x => x.e.Club == club).i + 1;
        var title = $"{game.Clubs[club].Name} ({rank}.)," + CompetitionWidgets.Number((int)(game.Statistics.Eternal(club).Points % 100000), 5) + " P.";
        CompetitionWidgets.Centered(s, Assets.Flow, 67, 252, 167, title, 10, 28);

        var mini = Assets.Mini;
        CompetitionWidgets.Left(s, mini, 118, 183, Header, Colors.Yellow);
        var (home, away) = game.Statistics.ManagerBalance(managerIndex);
        MatchBalance[] columns = [home.Plus(away), home, away];
        for (var k = 0; k < RowLabels.Length; k++)
        {
            var y = 192 + 7 * k;
            CompetitionWidgets.Left(s, mini, 62, y, RowLabels[k], Colors.Yellow);
            for (var c = 0; c < 3; c++)
            {
                var b = columns[c];
                static string N(int v) => CompetitionWidgets.Number(v, 4);
                var text = k switch
                {
                    0 => N(b.PointsPlus) + ":" + N(b.PointsMinus),
                    1 => N(b.GoalsFor) + ":" + N(b.GoalsAgainst),
                    2 => N(b.Wins),
                    3 => N(b.Losses),
                    _ => N(b.Draws),
                };
                CompetitionWidgets.Left(s, mini, (k < 2 ? 110 : 120) + 52 * c, y, text, Colors.Yellow);
            }
        }
    }
}

/// <summary>
/// Anmeldung im Hauptmenü: Statistiken → Früher (Ewige Tabelle). [ORIGINAL] Menüsprung Datei 0x457E1, Index 1 → 0x2E356;
/// Handbuch S. 32–33.
/// </summary>
internal static class EternalTableMenuEntries
{
    [MenuEntry("Früher")]
    private static Screen Open(ScreenHost host, Screen back) => new EternalTableScreen(host, back);
}

/// <summary>
/// Anmeldung im Hauptmenü: Statistiken → Verein (Verlauf). [ORIGINAL] Menüsprung Datei 0x457E1, Index 2 → 0x2C1EE;
/// Handbuch S. 32–33.
/// </summary>
internal static class HistoryMenuEntries
{
    [MenuEntry("Verein")]
    private static Screen Open(ScreenHost host, Screen back) => new HistoryScreen(host, back);
}
