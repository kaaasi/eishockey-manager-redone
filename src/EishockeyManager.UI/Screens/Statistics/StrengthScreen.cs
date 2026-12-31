using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Screens.Statistics;

/// <summary>
/// „STÄRKEN Oberliga - Gesamt“ usw. (Hauptmenü → Stärken): Stärken-Tabelle einer Liga oder der Länderteams.
/// Zeigt nur vorhandenen Zustand; die Knöpfe wechseln die Ansicht.
/// </summary>
/// <remarks>
/// Aufbau aus em.exe (Datei 0x51206), vermessen am Video „Die Oberfläche von EM“ (13:18–13:36):
/// <list type="bullet">
/// <item>[ORIGINAL] Fenster 10 × 12 Rahmenteile ab (30 | 5), Füllfläche (36 | 9) … (262 | 211) Farbe 4; Titel
///   „STÄRKEN “ + Liga + „ - “ + Ansicht (Flow), zentriert 61 … 248, Grundlinie 19, Farbe 10, Schatten 28;
///   Linie (43 … 261 | 25) Farbe 0. Die Kopfzeile „PL. VEREIN KONDITION …“ wird von der Füllfläche übermalt.</item>
/// <item>[ORIGINAL] Zeile n: Grundlinie 34 + 15 n; „n. Name“ x = 45, Werte ab x = 142 (je Zahl gefolgt von zwölf
///   Leerzeichen), Farbe 30, Vereine der Manager 24; Trennlinie (43 … 261 | 43 + 15 n) Farbe 0.</item>
/// <item>[ORIGINAL] Smiley bei (240 | 36 + 15 n); Trendbalken zwei Zeilen (37/38 + 15 n) von x = 250 bis 204 + Wert,
///   Farbe 12 (über 50), 24 (= 50), 18 (unter 50).</item>
/// <item>[ORIGINAL] Knöpfe „Gesamt“, „Abwehr“, „Sturm“ bei x = 43 + 80 i, y = 212.</item>
/// <item>[ORIGINAL] Je Zeile ruft 0x51206 die Funktion 0x51AAF des Gegnerfensters mit dem Teamsatz (Datei 0x518AB–0x518ED):
///   die acht Bilanzzeichen als Gesichter aus kb\33 bei (80 + 8 i | 36 + 15 n), leere Zeichen frei, und das Gesicht bei
///   (240 | 36 + 15 n) nach <see cref="SquadModule.FormMood"/> (Abweichung B29/A361, Nachbildung <c>b29_staerken.py</c>; Video
///   <c>folge08_01735</c> „STÄRKEN Oberliga - Gesamt“). Vorher: keine Zeichen, Gesicht immer gelb.</item>
/// </list>
/// </remarks>
public sealed class StrengthScreen : Screen
{
    public static readonly Rect Window = new(30, 5, 240, 228);
    public const int FirstBaseline = 34;
    public const int RowPitch = 15;
    public const int NameX = 45;
    public const int ValuesX = 142;
    public const int ButtonY = 212;
    public static Rect ButtonRect(int i) => Widgets.ButtonRect(43 + 80 * i, ButtonY);

    /// <summary>[ORIGINAL] x des ersten Bilanzzeichens (0x51AAF mit x 0x50, Datei 0x518AB–0x518ED).</summary>
    public const int MarksX = 0x50;

    /// <summary>Gesicht zu Zeichen bzw. Stimmung: 3 grün, 2 gelb, 1 rot (0x51AAF).</summary>
    public static Widgets.Mood Mood(int value) => value switch { 3 => Widgets.Mood.Up, 1 => Widgets.Mood.Down, _ => Widgets.Mood.Same };

    private readonly Screen _back;
    private readonly League? _league;

    public StrengthView View { get; private set; }

    /// <param name="league">Liga oder null für die Länderteams.</param>
    public StrengthScreen(ScreenHost host, Screen back, League? league, StrengthView view = StrengthView.Gesamt) : base(host)
    {
        _back = back;
        _league = league;
        View = view;
    }

    public string Title => "STÄRKEN " + (_league switch
    {
        League.Bundesliga => "Bundesliga",
        League.ZweiteLiga => "Zweite Liga",
        League.Oberliga => "Oberliga",
        _ => "Länderteams",
    }) + " - " + View;

    public IReadOnlyList<StrengthRow> Rows => RowsIn(Host.View.GameOrNull);

    private IReadOnlyList<StrengthRow> RowsIn(GameState? game)
    {
        if (game is null)
            return [];
        // [ORIGINAL] Ausgangsfolge = Satzfolge der Liga (DGROUP 0x7C0 + Liga ff.) bzw. der Länder (Sätze 52–63 in WM-Folge),
        // dann Tauschsortierung (Datei 0x51429–0x515A1).
        var clubs = _league is { } league
            ? game.Seasons.LeagueSlots(league).Select(i => game.Clubs[i])
            : (game.Cups.WorldCup?.Order is { Count: WorldCup.Teams } order ? order : Enumerable.Range(NationalTeams.First, WorldCup.Teams))
                .Where(i => i < game.Clubs.Count).Select(i => game.Clubs[i]);
        return StrengthTable.Compute(game, clubs, View, exchangeSort: true, currentCoachLineup: true);
    }

    /// <summary>
    /// [ORIGINAL] Klick auf eine Zeile öffnet das Vereins-/Länderfenster 0x128:0x2A (Datei 0x4D385, Seite 2 = Gesamt, ohne dritten
    /// Knopf; DOSBox 44): Datei 0x51A02–0x51A59, nur linke Taste, Maus-y (Feld +0 des Mausblocks) mit 27 &lt; y &lt; 213, Zeile =
    /// (y − 27) / 15 (Division zur 0 hin, also auch y 13 … 26 nicht, aber y 28 … 41 → Zeile 0), gültig unter der Zahl der Teams der
    /// Liste (DGROUP 0x7B1). Die Maus-x wird nicht geprüft.
    /// </summary>
    public static int? RowAt(int y, int rowCount)
    {
        if (y <= 27 || y >= 213)
            return null;
        var row = (y - 27) / RowPitch;
        return row < rowCount ? row : null;
    }

    /// <summary>Info-Fenster aus der Liste (Verein oder Land), ändert keinen Spielzustand.</summary>
    public InfoBarWindows InfoWindows { get; } = new();

    public override void Update(InputState input, GameActions actions)
    {
        if (InfoWindows.Nation.Update(input, actions) | InfoWindows.Club.Update(input, actions))
            return;
        if (input.LeftClick && RowAt(input.MouseY, Rows.Count) is { } clicked)
        {
            InfoWindows.Show(Rows[clicked].Club.Index);
            return;
        }
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        for (var i = 0; i < 3; i++)
            if (input.Clicked(ButtonRect(i)))
            {
                View = (StrengthView)i;
                return;
            }
        // [ORIGINAL] Nur der Rechtsklick verlässt den Bildschirm (Datei 0x51A69). [REMAKE] Escape als Komfort.
    }

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange);

        var mini = Assets.Mini;
        // Das Original schreibt die Kopfzeile (Farbe 1, Grundlinie 23) und übermalt sie gleich danach mit der
        // Füllfläche (36 | 9) … (262 | 211) in Farbe 4 (0x30:0x800) – im Video ist sie nicht zu sehen.
        s.Fill(new Rect(36, 9, 262 - 36 + 1, 211 - 9 + 1), 4);
        CompetitionWidgets.Centered(s, Assets.Flow, 61, 248, 19, Title, 10, 28);
        s.HLine(43, 25, 261 - 43 + 1, Colors.Black);

        // [ORIGINAL] H-D17, Datei 0x515CD–0x51607: gelb (0x18), wenn das Vereinsfeld eines Managersatzes oder des Satzes 5
        // (Bundestrainer; im Amt Deutschland, sonst 0xFD, Datei 0x5580E) das Team der Zeile ist; DOSBox-Beleg FILE80.
        var managers = view.GameOrNull?.Managers.Select(m => m.ClubIndex).ToHashSet() ?? [];
        if (view.GameOrNull?.National.NationalCoach is not null)
            managers.Add(NationalTeams.Germany);
        var rows = RowsIn(view.GameOrNull);
        const string gap = "            ";
        for (var n = 0; n < rows.Count; n++)
        {
            var row = rows[n];
            var y = FirstBaseline + RowPitch * n;
            var color = managers.Contains(row.Club.Index) ? Colors.Yellow : Colors.TileBackground;
            CompetitionWidgets.Left(s, mini, NameX, y, $"{CompetitionWidgets.Number(n + 1, 2)}. {row.Club.Name}", color);
            static string N(int v) => CompetitionWidgets.Number(v, 2);
            CompetitionWidgets.Left(s, mini, ValuesX, y, N(row.Condition) + gap + N(row.Technique) + gap + N(row.Form) + gap + N(row.Average), color);
            s.HLine(43, 43 + RowPitch * n, 261 - 43 + 1, Colors.Black);

            if (view.GameOrNull is { } g)
            {
                var form = g.Squads.TeamForm(row.Club.Index);
                for (var i = 0; i < form.Count; i++)
                    if (form[i] != 0)
                        Widgets.Smiley(s, Assets, Mood(form[i]), MarksX + 8 * i, 36 + RowPitch * n);
                Widgets.Smiley(s, Assets, Mood(SquadModule.FormMood(form)), 240, 36 + RowPitch * n);
            }
            var barColor = row.Trend > 50 ? (byte)12 : row.Trend == 50 ? Colors.Yellow : Colors.Red;
            var end = 204 + row.Trend;
            for (var k = 0; k < 2; k++)
                s.HLine(250, 37 + RowPitch * n + k, end - 250 + 1, barColor);
        }

        for (var i = 0; i < 3; i++)
            Widgets.Button(s, Assets, 43 + 80 * i, ButtonY, ((StrengthView)i).ToString()); // im Video alle ungedrückt
        if (view.GameOrNull is { } game)
            InfoWindows.Draw(s, Assets, game);
    }
}

/// <summary>Anmeldung im Hauptmenü: Stärken → 1. Liga, 2. Liga, Oberliga, Länderteams.</summary>
internal static class StrengthMenuEntries
{
    [MenuEntry("Stärken 1. Liga")]
    private static Screen First(ScreenHost host, Screen back) => new StrengthScreen(host, back, League.Bundesliga);

    [MenuEntry("Stärken 2. Liga")]
    private static Screen Second(ScreenHost host, Screen back) => new StrengthScreen(host, back, League.ZweiteLiga);

    [MenuEntry("Stärken Oberliga")]
    private static Screen Oberliga(ScreenHost host, Screen back) => new StrengthScreen(host, back, League.Oberliga);

    [MenuEntry("Stärken Länderteams")]
    private static Screen Nations(ScreenHost host, Screen back) => new StrengthScreen(host, back, null);
}
