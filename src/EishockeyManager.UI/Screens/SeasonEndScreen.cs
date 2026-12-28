using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Bildschirm „Saisonende“ (29. April): oben die Titelträger (Weltmeister, DEB-Pokal, Deutscher Meister, Europapokal),
/// unten je Liga die neuen Vereine der nächsten Saison – Absteiger rot mit Pfeil nach unten, Aufsteiger grün mit
/// Pfeil nach oben, der Deutsche Meister blau unter „Bundesliga“. Vermessen aus dem Video „MEISTER werden in
/// 75 Minuten“ (11:50, 18:36, 25:52). Klick oder Taste → Fenster mit dem eigenen Abschneiden.
/// </summary>
public sealed class SeasonEndScreen : Screen
{
    // [ORIGINAL] Fenster y 1–209, Linien x 11–307 auf y 27 und 129, Wappen ab y 34, vermessen an DOSBox
    // `pixel_saisonende_uebersicht`.
    public static readonly Rect Window = new(4, 1, 312, 209);
    public static readonly int[] TitleColumns = [42, 122, 202, 282];
    // [ORIGINAL] em.exe Datei 0x4CCB4 (R-K2): Zeichen bei x = 100 · Liga + 20, Vereinsname bei x = 100 · Liga + 28, Schatten Farbe 0.
    public static readonly int[] LeagueColumns = [20, 120, 220];
    // [ORIGINAL] Mitten der Ligaköpfe und Zeile 137 (Bildvergleich mit DOSBox-Bild file85_01, Farbe 30, 0 abweichende Pixel
    // außer dem Rahmen); die Mitten 53/159/265 folgen der Zentrierung des Originals bei ungerader Breite.
    public static readonly int[] LeagueHeaderCenters = [53, 159, 265];
    public const int TopRowY = 152;
    public const int BottomRowY = 172;
    public const int RowPitch = 8;

    // Farben: nächste Palettenfarbe zum Videobild (Fenster dunkler als die übrigen grau-blauen Fenster)
    public const byte WindowFill = 4;
    private const byte TextColor = 1;
    private const byte HeadingColor = 7;
    /// <summary>[ORIGINAL] Zwischenüberschriften (Wettbewerbsnamen, Ligaköpfe): Palettenfarbe 30 (<c>file85_01</c>).</summary>
    public const byte SubheadingColor = 30;
    private const byte Shadow = 0;
    private const byte LineColor = 1;
    // [ORIGINAL] Datei 0x4CCB4: Farben der Zeichen DGROUP 0x5358[Art] = 18 (Absteiger), 12 (Aufsteiger), 22 (Meister).
    // Die Paletteneinträge 238/13/151 waren nur die nächsten Farben zum Videobild (andere RGB-Werte).
    private const byte ArrowRed = 18;
    private const byte ArrowGreen = 12;
    private const byte ArrowBlue = 22;
    public const int NameOffset = 8;

    // Pfeile und Kreis aus dem Mini-Font: '&' = Pfeil nach unten, '@' = Pfeil nach oben, '*' = Kreis
    private const string ArrowDown = "&";
    private const string ArrowUp = "@";
    private const string Circle = "*";

    private static readonly Title[] TitleOrder = [Title.WorldChampion, Title.CupWinner, Title.GermanChampion, Title.EuropeanCupWinner];
    private static readonly (string, string)[] TitleLabels =
        [("Weltmeister", ""), ("DEB-", "Pokal"), ("Deutscher", "Meister"), ("Europa-", "Pokal")];

    /// <summary>
    /// [ORIGINAL] Titelträger (Datei 0x4C9D6–0x4CAB3): Name am ersten Leerzeichen geteilt, beide Zeilen von hinten gekürzt, bis sie in 70 Pixel
    /// passen, beim Europapokal in 60 (Video <c>folge13_01556</c>: „PREUSSEN BERLI“).
    /// </summary>
    public static int WinnerWidth(Title title) => title == Title.EuropeanCupWinner ? 60 : 70;

    /// <summary>
    /// [ORIGINAL] Kopf und Name eines Managers unter seinem Titel (Datei 0x4CB28–0x4CBC0): Kopf 38 × 38 nach (80 · Spalte + 21 | 84), Name
    /// zentriert auf der Grundlinie 126, Farbe 1, Schatten 0 (Video <c>folge23_02259</c>). Teilen sich mehrere Manager eine Spalte, liegt der spätere oben.
    /// </summary>
    public static (int X, int Y) HeadPosition(int column) => (80 * column + 0x15, 0x54);
    public const int HeadSize = 38;
    public const int ManagerNameBaseline = 0x7E;

    private readonly MainMenuScreen _menu;
    private readonly IReadOnlyList<SeasonEndMessageStep> _messages;

    /// <param name="host">Host.</param>
    /// <param name="menu">Hauptmenü.</param>
    /// <param name="messages">Meldungen für die Fenster „Ereignisse“ danach (Laufbahnende, Invalidität).</param>
    public SeasonEndScreen(ScreenHost host, MainMenuScreen menu, IReadOnlyList<SeasonEndMessageStep>? messages = null) : base(host)
    {
        _menu = menu;
        _messages = messages ?? [];
    }

    public override void Update(InputState input, GameActions actions)
    {
        if (!(input.LeftClick || input.RightClick || input.Keys.Count > 0))
            return;
        // [ORIGINAL] Datei 0x5641A–0x56444: in der letzten Saison endet das Programm nach Austausch und Highscore, vor dem
        // Fenster „Ereignisse“ (Datei 0x5645D → 0x26F20) – hier direkt zum Spielende (S-K5). [ORIGINAL] Das Fenster mit den
        // Titelträgern (dieser Bildschirm) erscheint davor noch (Datei 0x563AF → 0x5667A, dort 0x56682 Aufruf 0x4C747 ohne Bedingung, vor der Prüfung 0x5641A).
        if (actions.View.Game.Seasons.IsGameOver)
            Host.Show(new SeasonEndGameOverScreen(Host, null, null));
        else
            Host.Show(SeasonEndSummaryScreen.Open(Host, _menu, _messages));
    }

    public override void Draw(Surface s, GameView view)
    {
        var game = view.Game;
        var record = game.Seasons.History[^1];
        var mini = Assets.Mini;
        var flow = Assets.Flow;
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange, WindowFill);
        // [ORIGINAL] Titel bei (159 | 9), Wettbewerbsnamen bei x + 1, Zeilen 47/55: Bildvergleich mit file85_01, Farben 7/30 pixelgleich.
        Widgets.ShadowText(s, Assets.Bold, 159, 9, "Saisonende", HeadingColor, Shadow);
        Line(s, 27);
        Line(s, 129);

        var sheet = Assets.Image(MainMenuScreen.TileSheet);
        for (var i = 0; i < TitleOrder.Length; i++)
        {
            var x = TitleColumns[i];
            var icon = TitleOrder[i] switch
            {
                Title.WorldChampion => SeasonInfo.IconSource(Competition.WorldCup),
                Title.CupWinner => SeasonInfo.IconSource(Competition.DebCup),
                Title.GermanChampion => SeasonInfo.IconSource(Competition.League),
                _ => SeasonInfo.IconSource(Competition.EuropeanCup),
            };
            s.Blit(sheet, icon, x - 7, 34);
            var (l1, l2) = TitleLabels[i];
            Widgets.ShadowText(s, flow, x + 1, 47, l1, SubheadingColor, Shadow);
            if (l2.Length > 0)
                Widgets.ShadowText(s, flow, x + 1, 55, l2, SubheadingColor, Shadow);

            if (record.Titles.TryGetValue(TitleOrder[i], out var winner))
            {
                var (n1, n2) = SeasonInfo.SplitName(game.Clubs[winner].Name);
                n1 = Shorten(mini, n1, WinnerWidth(TitleOrder[i]));
                n2 = Shorten(mini, n2, WinnerWidth(TitleOrder[i]));
                Widgets.ShadowText(s, mini, x, 68, n1, TextColor, Shadow);
                Widgets.ShadowText(s, mini, x, 76, n2, TextColor, Shadow);
            }
            else
                Widgets.ShadowText(s, mini, x, 68, "Wer weiß...", TextColor, Shadow);

            foreach (var manager in ManagersAt(game, record, TitleOrder[i]))
            {
                var source = Widgets.HeadSource(manager.Head);
                var (headX, headY) = HeadPosition(i);
                s.Blit(Assets.Image(0), new Rect(source.X + 1, source.Y + 1, HeadSize, HeadSize), headX, headY);
                Widgets.ShadowText(s, mini, x, CompetitionWidgets.Top(mini, ManagerNameBaseline), manager.Name, TextColor, Shadow);
            }
        }

        foreach (var league in Enum.GetValues<League>())
        {
            var i = (int)league;
            Widgets.ShadowText(s, flow, LeagueHeaderCenters[i], 137, SeasonInfo.LeagueName(league), SubheadingColor, Shadow);
            var x = LeagueColumns[i];
            var top = new List<(string Mark, byte Color, int Club)>();
            if (league == League.Bundesliga && record.Titles.TryGetValue(Title.GermanChampion, out var champion))
                top.Add((Circle, ArrowBlue, champion));
            // [ORIGINAL] Doppelwechsel und doppelter Platz: Satz statt Verein (`file16_8`; A667, `file85_01`: ES WEIßWASSER zweimal grün, EC BAD NAUHEIM rot und grün).
            top.AddRange(SeasonModule.ShownRelegatedInto(record, league).Select(c => (ArrowDown, ArrowRed, c)));
            DrawRows(s, game, x, TopRowY, top);
            DrawRows(s, game, x, BottomRowY, SeasonModule.ShownPromotedInto(record, league).Select(c => (ArrowUp, ArrowGreen, c)).ToList());
        }
    }

    /// <summary>
    /// Manager, deren Kopf unter dem Titel steht: alle, deren Verein ihn gewonnen hat. [ORIGINAL] Datei 0x4CB2D–0x4CB3D vergleicht nur die
    /// Satznummer mit dem Titelträger. Ohne Weltmeisterschaft (Modus „nur Fahne“) steht dort nie geschrieben die 0 (DGROUP 0xD0F3, einziger
    /// Schreiber Datei 0x3136F): Der Manager auf Satz 0 erscheint unter „Weltmeister – Wer weiß...“ (Video <c>folge23_02259</c>, Berliner SC).
    /// </summary>
    public static IReadOnlyList<Manager> ManagersAt(GameState game, SeasonRecord record, Title title)
    {
        var winner = TitleClub(game, record, title);
        return [.. game.Managers.Where(m => !m.Dismissed && m.ClubIndex == winner)];
    }

    /// <summary>Verein, mit dem <see cref="ManagersAt"/> vergleicht, oder <c>null</c>.</summary>
    public static int? TitleClub(GameState game, SeasonRecord record, Title title) =>
        record.Titles.TryGetValue(title, out var club) ? club
        : title == Title.WorldChampion && game.National.Mode == GameMode.ClubOnly ? FirstRecordClub(game, record)
        : null;

    /// <summary>Verein auf Satz 0 nach dem Austausch (Datei 0x563AF ruft das Fenster danach): Steigt er ab, sitzt dort sein Tauschpartner.</summary>
    private static int FirstRecordClub(GameState game, SeasonRecord record)
    {
        var first = game.Seasons.ClubRecordOrder()[0];
        var down = SeasonModule.ShownRelegatedInto(record, League.ZweiteLiga).ToList().IndexOf(first);
        var up = SeasonModule.ShownPromotedInto(record, League.Bundesliga).ToList();
        return down >= 0 && down < up.Count ? up[down] : first;
    }

    private static string Shorten(Formats.BitmapFont font, string text, int width)
    {
        while (font.Measure(text) > width)
            text = text[..^1];
        return text;
    }

    private void DrawRows(Surface s, GameState game, int x, int y, List<(string Mark, byte Color, int Club)> rows)
    {
        foreach (var (mark, color, club) in rows.Take(2))
        {
            s.Text(Assets.Mini, x + 1, y + 1, mark, Shadow);
            s.Text(Assets.Mini, x, y, mark, color);
            s.Text(Assets.Mini, x + NameOffset + 1, y + 1, game.Clubs[club].Name, Shadow);
            s.Text(Assets.Mini, x + NameOffset, y, game.Clubs[club].Name, TextColor);
            y += RowPitch;
        }
    }

    private static void Line(Surface s, int y) => s.HLine(11, y, 297, LineColor);
}
