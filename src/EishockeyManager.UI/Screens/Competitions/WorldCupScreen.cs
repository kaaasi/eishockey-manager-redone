using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Competitions;

/// <summary>
/// WM „Gruppe 1/2“ (Tabellen → Tabelle WM): Tabelle einer Gruppe mit Flaggen. Zeigt nur vorhandenen Zustand.
/// </summary>
/// <remarks>
/// Aufbau aus em.exe (Datei 0x2F5B6), vermessen am Video „Die Oberfläche von EM“ (13:13):
/// <list type="bullet">
/// <item>[ORIGINAL] Fenster 12 × 12 Rahmenteile ab (16 | 2); Titel Bold „Gruppe“ + Nummer (Mindestbreite 2) zentriert
///   0 … 319, Grundlinie 21, Farbe 7, Schatten 1; Linie (27 … 292 | 24) Farbe 7.</item>
/// <item>[ORIGINAL] Platz n (0–5): Grundlinie y = 57 + 28 n, Farbe 7 bzw. 30 im Wechsel; „n.“ Bold bei x = 25;
///   44 × „-“ (Flow) bei x = 25, Grundlinie y + 7; unter Platz 4 rote Doppellinie (Farbe 18, x 27 … 289, y + 8 / y + 9).</item>
/// <item>Flagge = Logo des Nationalteams (kb\(80 + Logo), 38 × 38). [ORIGINAL] Aufruf mit x = 46 bzw. 102 (Farbe 30), y − 20;
///   die Zeichenfunktion 0xF8:0x43 setzt das Bild um (2 | 2) versetzt (vermessen) → (48 | y − 18) bzw. (104 | y − 18).</item>
/// <item>[ORIGINAL] „Plus:Minus Tore:Gegentore“ Bold bei x = 170, Zahlen mit Mindestbreite 2.</item>
/// <item>[ORIGINAL] Knopf „Gruppe 2“/„Gruppe 1“ bei (237 | 211), 57 × 12 (A293): Datei
///   0x2F625–0x2F690 zeichnet ihn mit 0x4C196 bei (0xED | 0xD3), Text DGROUP 0x65C „Gruppe“ + Nummer der anderen Gruppe;
///   Klickfläche x 237–293, y 211–222 (Datei 0x2FA4A–0x2FA6C) → Rückgabe 12 − Gruppe an den Verteiler 0x3A88A, der die
///   andere Gruppe zeigt (Datei 0x3AC84–0x3AC8E). Gezeichnet nur beim Aufruf aus dem Menü (Argument 2 = 0); im Tagesablauf
///   (Datei 0x30FF2–0x3100D, <see cref="AfterMatchDay"/>) fehlt er; ein Klick auf seine Fläche schließt dort die Seite trotzdem (Datei
///   0x2FA64 prüft das Argument nicht).</item>
/// <item>[ORIGINAL] Keinen Knopf „Endrunde“ (A293, L6): 0x2F5B6 kennt nur den Gruppenknopf. Die Endrundenspiele erreicht das
///   Original über „Paarungen → WM“ (0x2FC2F, Verteilerfälle 8/9, Datei 0x3AC10–0x3AC3C), deren Rückgabe 10 der Verteiler
///   0x3A88A in „WM-Endrundenspiele“ (0x32E23 mit Wettbewerb 3, Datei 0x3AC67–0x3AC75; Sprungtabelle Datei 0x3ACCB) umsetzt –
///   im Remake <see cref="CupPairingsScreen"/> → <see cref="WorldCupKnockoutScreen"/>.</item>
/// <item>[ORIGINAL] Klick auf eine Zeile öffnet das Gegner-Fenster 0x128:0x2A (<see cref="RowAt"/>, <see cref="TeamInfoWindow"/>).
///   [ORIGINAL] Ein Linksklick außerhalb der Zeilen und des Knopfs bewirkt nichts; zurück nur mit Rechtsklick (Ereignis 3)
/// (A294: Datei 0x2FA2D–0x2FADC, Ausgang bei DGROUP 0x5A16 = 3, sonst Sprung nach
///   Datei 0x2FA1E). Ebenso verlässt der Durchlauf ohne Halt (DGROUP 0x1DB ≠ 0, Datei 0x2FAD3–0x2FADA) die Seite; den gibt es im
///   Remake nicht. [REMAKE] Escape führt als Komfort des Remakes ebenfalls zurück (Tasten prüft das Original nicht;
/// bleibt).</item>
/// </list>
/// </remarks>
public sealed class WorldCupScreen : Screen
{
    public static readonly Rect Window = new(16, 2, 288, 228);
    public const int FirstBaseline = 57;
    public const int RowPitch = 28;
    public const int RankX = 25;
    public const int ScoreX = 170;
    public static readonly int[] FlagX = [48, 104];
    public const int ButtonX = 237;
    public const int ButtonY = 211;
    public static readonly Rect GroupButton = Widgets.ButtonRect(ButtonX, ButtonY);

    private readonly Screen _back;
    private readonly CupGroup? _fixed;
    private readonly IReadOnlyList<TableRow>? _dayRows;
    private readonly TeamInfoWindow _info = new();

    /// <summary>Gegner-Fenster (Klick auf eine Zeile).</summary>
    public TeamInfoWindow Info => _info;

    /// <summary>
    /// [ORIGINAL] Zeile unter dem Mauszeiger (Datei 0x2FA37–0x2FAD5): y &gt; 42, Zeile n bis y &lt; 70 + 28 n (n &lt; 6); x wird nicht
    /// geprüft. Klick öffnet das Gegner-Fenster 0x128:0x2A (Seite 2) für das Land dieser Tabellenzeile.
    /// </summary>
    public static int? RowAt(int y) => y > 42 && y < 42 + RowPitch * WorldCup.GroupSize ? (y - 42) / RowPitch : null;

    /// <summary>0 = Gruppe 1, 1 = Gruppe 2.</summary>
    public int View { get; private set; }

    /// <param name="group">Nur für Bildschirmfotos: feste Gruppe statt der laufenden Saison.</param>
    public WorldCupScreen(ScreenHost host, Screen back, int view = 0, CupGroup? group = null) : base(host)
    {
        _back = back;
        View = view;
        _fixed = group;
    }

    /// <summary>Seite im Tagesablauf nach einem Gruppentermin: <paramref name="rows"/> ist der Stand dieses Tages.</summary>
    public WorldCupScreen(ScreenHost host, Screen back, int view, IReadOnlyList<TableRow> rows) : this(host, back, view) => _dayRows = rows;

    /// <summary>Zeigt der Bildschirm die Tabelle im Tagesablauf (kein Gruppenknopf, <see cref="MatchesStep.GroupTables"/>)?</summary>
    public bool AfterMatchDay => _dayRows is not null;

    /// <summary>Gezeigte Tabellenzeilen.</summary>
    public IReadOnlyList<TableRow> Rows(GameState game) => _dayRows ?? Group?.Table(game.Clubs) ?? [];

    public CupGroup? Group => _fixed ?? Host.View.GameOrNull?.Cups.WorldCup?.Groups.ElementAtOrDefault(View);

    public override void Update(InputState input, GameActions actions)
    {
        if (_info.Update(input, actions))
            return;
        if (input.LeftClick && RowAt(input.MouseY) is { } row && actions.View.GameOrNull is { } game && Rows(game).ElementAtOrDefault(row) is { } clicked)
        {
            _info.Show(clicked.Club.Index);
            return;
        }
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        if (input.Clicked(GroupButton) && AfterMatchDay)
            Host.Show(_back);
        else if (input.Clicked(GroupButton))
            View = View == 0 ? 1 : 0;
    }

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange);

        var title = "Gruppe" + CompetitionWidgets.Number(View + 1, 2);
        CompetitionWidgets.Centered(s, Assets.Bold, 0, 319, 21, title, Colors.White, DebCupDrawScreen.TitleShadow);
        s.HLine(27, 24, 292 - 27 + 1, Colors.White);

        if (!AfterMatchDay)
            // [ORIGINAL] Angemeldet und gleich wieder herausgenommen (0x2F690, 0x2F6AC): Der Klick wird beim Drücken geprüft (0x2FA2D–0x2FA6C).
            Widgets.Button(s, Assets, ButtonX, ButtonY, View == 0 ? "Gruppe 2" : "Gruppe 1", onPress: true);

        if (view.GameOrNull is not { } game)
            return;

        var bold = Assets.Bold;
        var dashes = new string('-', 44);
        var rows = Rows(game);
        for (var n = 0; n < rows.Count; n++)
        {
            var y = FirstBaseline + RowPitch * n;
            var color = (byte)(Colors.White + 23 * (n & 1));
            CompetitionWidgets.Left(s, bold, RankX, y, $"{n + 1}.", color);
            CompetitionWidgets.Left(s, Assets.Flow, RankX, y + 7, dashes, color);
            if (n == 3)
            {
                s.HLine(RankX + 2, y + 8, 264 - 2 + 1, Colors.Red);
                s.HLine(RankX + 2, y + 9, 264 - 2 + 1, Colors.Red);
            }
            Widgets.Logo(s, Assets, rows[n].Club.LogoGraphic, FlagX[n & 1], y - 18);
            static string N(int v) => CompetitionWidgets.Number(v, 2);
            var row = rows[n];
            CompetitionWidgets.Left(s, bold, ScoreX, y, $"{N(row.PointsPlus)}:{N(row.PointsMinus)} {N(row.GoalsFor)}:{N(row.GoalsAgainst)}", color);
        }
        _info.Draw(s, Assets, game);
    }
}

/// <summary>
/// Anmeldung im Hauptmenü: Paarungen → WM (Paarungsansicht 0x2FC2F, Seite 8) und Tabellen → Tabelle WM
/// (Gruppentabelle 0x2F5B6).
/// </summary>
internal static class WorldCupMenuEntries
{
    /// <summary>
    /// „Paarungen → WM“. [ORIGINAL] A293 (Sitzung 5RD2-02): Im Zug des Bundestrainers setzt die Gegnersuche des
    /// Hauptmenüs (Datei 0x44F9E/0x44FB7 → 0x44A48, nur für das Nationalteam, Argument 0x10) die gemerkte Seite DGROUP 0x5127 bei
    /// WM-Stufe DGROUP 0x7AE = 5 auf 10 (Datei 0x44B15–0x44B1C) – die Kachel öffnet dann „WM-Endrundenspiele“ (DOSBox `file49_7`,
    /// 24.04.1994), „Gruppe“ führt zu „Gruppe 1   5.Spieltag“ (`file49_8`). Nur beim ersten Aufbau eines Zugs (Rückkehr Datei
    /// 0x45961 → 0x44FBD umgeht 0x44A48); sonst die gemerkte Seite (Datei 0x458A2–0x458BB). NT-05, L11: gemerkte
    /// Seite als Zustand der Oberfläche (<see cref="WorldCupPairingsPages"/>).
    /// </summary>
    [MenuEntry("WM")]
    private static Screen Pairings(ScreenHost host, Screen back) => WorldCupPairingsPages.FromTile(host, back);

    [MenuEntry("Tabelle WM")]
    private static Screen Table(ScreenHost host, Screen back) => new WorldCupScreen(host, back);
}
