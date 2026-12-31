using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Competitions;

/// <summary>
/// Gegner-Fenster „Info über“ für ein Land (Klick auf eine Flagge in WM-Tabelle, WM-Paarungen und WM-Statistik): Name,
/// Flagge, Stärke, Bilanz, letzte Spiele, Tore je Spiel, Serien, Rekorde und die Ergebnisse gegen Deutschland. Zeigt nur
/// vorhandenen Zustand; „Reicht mir“, Rechtsklick und Esc schließen.
/// </summary>
/// <remarks>
/// [ORIGINAL] em.exe <c>0x128:0x2A</c> = Datei 0x4D385 (Argumente Verein, Seite 0/1/2 = Heim/Auswärts/Gesamt, zwei Werte für den
/// Spielplan). Die WM-Bildschirme rufen es mit Seite 2 (Datei 0x2FAB8, 0x302AA, 0x3B4AE). Belegt an DOSBox
/// <c>nur-weltkugel/14–16</c> und Video <c>bundestrainer_00417</c>, <c>_00610</c>, <c>_00658</c>, <c>eisbaeren_f24_00046</c>.
/// Lage relativ zu (93 | 44) (si = 0x5D, [bp−6] = 0x2C):
/// <list type="bullet">
/// <item>[ORIGINAL] Fenster 9 × 10 Teile ab (93 | 44) (0x30:0x335 mit 0, 3). Umriss der Flagge (258 | 52) … (297 | 91) Farbe 4,
///   Flagge 38 × 38 (Logo, kb\(80 + n)) bei (259 | 53). Graue Fläche (122 | 58) … (228 | 87) Farbe 1, Umriss Farbe 3.</item>
/// <item>[ORIGINAL] Bilanzzeichen als Gesichter aus kb\33 (6 × 5, Datei 0x51AAF): Zeichen i (0 … 7, das jüngste zuletzt) bei
///   (118 + 8 i | 89), Sieg grün, Unentschieden gelb, Niederlage rot; leere Zeichen bleiben frei.</item>
/// <item>[ORIGINAL] Fläche (96 | 96) … (301 | 229) Farbe 4; Name in Schrift 2 (Flow) zentriert 124 … 235, Grundlinie 55, Farbe
///   30, Schatten 0; Linie (98 … 305 | 95) Farbe 29; Knopf „Reicht mir“ bei (103 | 215).</item>
/// <item>[ORIGINAL] Schrift 3 (Mini), Farbe 30: „Stärke:“ + Wert zentriert 93 … 309, Grundlinie 102. Ab Grundlinie 109 je
///   Zeile + 6: „Bilanz:“ (x 98) mit „S Siege, U Unent., N Nied.“ (x 195), „Aus d. letzten Spielen:“ mit „P:M Punkte“ (P = 2 je
///   Sieg, 1 je Unentschieden aus den Bilanzzeichen, M = 2 · Spiele − P), „Tore / Spiel (Gesamt):“ mit dem Schnitt, „Serien
///   (Gesamt):“ und höchstens vier Serien &gt; 1 (Mindestbreite 2) „n Spiele in Folge “ + Art (x 98), sonst „Keine
///   bemerkenswerte Serie vorhanden.“ (x 103, Farbe 6). Danach + 2 und die vier Rekorde (Text x 98, Wert x 183), + 2 und
///   „Historische Ergebnisse gegen DEUTSCHLAND“ mit der Liste darunter.</item>
/// <item>[ORIGINAL] Rekordwert (Datei 0x4E5D5): Heim- und Auswärtsrekord der Art; beide Rückgaben (unteres Byte) 0 → Heimtext,
///   sonst bei Sieg/Niederlage der Text mit dem größeren |oberes − unteres Halbbyte| des unteren Bytes (Gleichstand →
///   Auswärts), bei den Toren der mit dem größeren unteren Byte. Ohne Eintrag „Noch keine Eintragung.“.</item>
/// <item>[ORIGINAL] Die Ergebnisse stehen nur, wenn das Land nicht Deutschland und nicht der Verein des Managers ist; Platz der
///   Liste: Bundestrainer am Zug → 0, sonst die Managernummer. Reihenfolge: ungerade Plätze, dann gerade, je bis zum ersten
///   leeren; „hi:lo“, durch „,“ getrennt.</item>
/// <item>[ORIGINAL] Dritter Knopf (Markierung zum Zusehen; Datei 0x4D78A–0x4D7D8): Knopfbild bei (243 | 215), statt
///   Text das Zeichen Modus + 1, das 0x4BFF2 als Symbol 12 × 10 aus kb\4 (19 | 36 + 11 · Modus) nach (x + 23 | y + 1) setzt
///   (Datei 0x4C10A–0x4C14A; Bild DGROUP 0xC12F = kb\4, geladen Datei 0x438B5). Klick schaltet 0 → 1 → 2 → 0 über 0x0AE2B
///   (<see cref="GameState.ToggleWatch"/>, Datei 0x4E440–0x4E46F). Belegt an <c>eisbaeren_f24_00046</c> (Modus 0) und
///   <c>_00122</c> (Deutschland mit Bundestrainer, Modus 2).</item>
/// <item>[ORIGINAL] Zeile „Historische Ergebnisse“ mit Liste und dritter Knopf nur bei Wettbewerbscode DGROUP 0xD0C2 = 0 (Datei
///   0x4D7AA, 0x4E07A; nach einem Freundschaftsspiel bis zum nächsten Aufbau des Hauptmenüs nicht, DOSBox 44 und
///   <c>bundestrainer_00417</c>): <see cref="CompetitionCode"/> (B15/B16, A286; Beleg re-abweichungen B15/B16 Punkt 4). Die
///   Liste der Knopfplätze DGROUP 0xE1B6 (Zeichen 1–3 nach dem Klick) ist Darstellung und entfällt.</item>
/// <item>[ORIGINAL] Gesicht neben der Flagge (A287): 0x51AAF zeichnet es mit den Bilanzzeichen bei (0xF9 | 0x59) (Datei
///   0x4D59E–0x4D5C6, <see cref="FormMood"/>); „0x110:0x5C“ (Datei 0x4D588) ist die Tabellenkurve 0x445E0, für Länder ohne
///   Wirkung. Beleg <c>b15_gegnerfenster.py</c>.</item>
/// <item>[ORIGINAL] „Tore / Spiel“ (A288) aus 0xE0:0x70 = Datei 0x2ECA0 (Teamsatz +0x19/+0x1A Tore, +0x1D/+0x1E Gegentore,
///   +0x21/+0x22 Spiele, Seite 2 = Summe), Format wie <see cref="Average"/> (205 von 205 gleich, <c>b15_gegnerfenster.py</c>).</item>
/// </list>
/// </remarks>
public sealed class TeamInfoWindow
{
    public const int Left = 93;
    public const int Top = 44;
    public static readonly Rect Box = new(Left, Top, 9 * 24, 10 * 19);
    public static readonly Rect CloseButton = Widgets.ButtonRect(Left + 0x0A, Top + 0xAB);

    /// <summary>[ORIGINAL] Dritter Knopf (x + 150 | y + 171), Datei 0x4D7C6–0x4D7D3.</summary>
    public static readonly Rect WatchButton = Widgets.ButtonRect(Left + 0x96, Top + 0xAB);
    public const int LabelX = Left + 5;
    public const int ValueX = Left + 0x66;
    public const int RecordValueX = Left + 0x5A;
    public const int FirstBaseline = Top + 0x41;
    public const int LineStep = 6;
    public const byte TextColor = 30;
    public const byte NoSeriesColor = 6;

    /// <summary>
    /// [ORIGINAL] Gesicht neben der Flagge: Ziel (0xF9 | 0x59) der Bildausgabe 0x139C9 in 0x51AAF (Datei 0x4D5B8–0x4D5C6), dieselbe
    /// Ausgabe wie die Bilanzzeichen bei (0x76 + 8 i | 0x59). Vorher 250, vermessen an DOSBox 14 und <c>bundestrainer_00610</c>.
    /// </summary>
    public const int MoodX = 249;
    public const int MoodY = 89;

    /// <summary>[ORIGINAL] Texte der Serien (DGROUP 0xF41 ff.).</summary>
    public static readonly string[] SeriesTexts =
        ["gewonnen", "verloren", "unentschieden", "nicht gewonnen", "nicht verloren", "ohne Gegentor", "ohne Torerfolg"];

    /// <summary>[ORIGINAL] Rekordtexte der Seite „Gesamt“ (DGROUP 0xF69 ff.).</summary>
    public static readonly string[] RecordTexts = ["Höchster Sieg", "Höchste Niederl.", "Erzielte Tore", "Kassierte Tore"];

    public const string NoEntry = "Noch keine Eintragung.";
    public const string NoSeries = "Keine bemerkenswerte Serie vorhanden.";

    private int? _club;

    public bool Visible => _club is not null;
    public int? Club => _club;

    public void Show(int club) => _club = club;

    public void Close() => _club = null;

    /// <summary>
    /// Liefert true, solange das Fenster offen ist (Eingaben verbraucht). Mit <paramref name="actions"/> schaltet ein Klick auf den
    /// dritten Knopf die Markierung zum Zusehen um (<see cref="WatchClick"/>, als Aktion der Session).
    /// </summary>
    public bool Update(InputState input, GameActions actions)
    {
        if (_club is not { } club)
            return false;
        if (input.Clicked(CloseButton) || input.RightClick || input.Pressed(Key.Escape) || input.Pressed(Key.Enter))
            Close();
        else
            WatchClick(input, actions, club);
        return true;
    }

    /// <summary>[ORIGINAL] Klick auf den dritten Knopf (nur linke Taste, Datei 0x4E42A–0x4E46A): Markierung umschalten.</summary>
    internal static void WatchClick(InputState input, GameActions actions, int club)
    {
        if (actions.View.GameOrNull is { } game && club < game.Clubs.Count && CompetitionCode.IsMainMenu(game)
            && input.Clicked(WatchButton))
            actions.Options.ToggleWatch(club);
    }

    /// <summary>[ORIGINAL] Dritter Knopf mit dem Symbol der Markierung (Datei 0x4BFF2, Zweig Datei 0x4C10A–0x4C14A).</summary>
    internal static void DrawWatchButton(Surface s, Assets a, int mode)
    {
        s.Blit(a.Image(2), new Rect(17, 179, Widgets.ButtonWidth, Widgets.ButtonHeight), WatchButton.X, WatchButton.Y, transparent: 0);
        s.Blit(a.Image(WatchSymbolImage), WatchSymbol(mode), WatchButton.X + 23, WatchButton.Y + 1);
    }

    /// <summary>[ORIGINAL] Bild der Symbole: kb\4 (DGROUP 0xC12F, Datei 0x438B5).</summary>
    public const int WatchSymbolImage = 4;

    /// <summary>[ORIGINAL] Symbol des Modus: (19 | 36 + 11 · Modus), 12 × 10 (Datei 0x4C110–0x4C13A).</summary>
    public static Rect WatchSymbol(int mode) => new(19, 36 + 11 * mode, 12, 10);

    /// <summary>Ein gezeichneter Text des Zeilenlaufs (Mini).</summary>
    public sealed record Line(string Text, int X, int Baseline, byte Color);

    /// <summary>Zeilen ab „Bilanz:“ in der Reihenfolge des Originals (Datei 0x4D8EC–0x4E3C5) für ein Land.</summary>
    public static IReadOnlyList<Line> Lines(GameState game, int nation)
    {
        var lines = new List<Line>();
        var y = FirstBaseline;
        void Add(string text, int x, byte color = TextColor) => lines.Add(new Line(text, x, y, color));

        var (games, wins, losses, goalsFor, goalsAgainst) = game.National.NationalGroupRecord(nation);
        Add("Bilanz:", LabelX);
        Add($"{wins} Siege, {games - wins - losses} Unent., {losses} Nied.", ValueX);
        y += LineStep;

        var (points, played) = FormPoints(game.National.NationalForm(nation));
        Add("Aus d. letzten Spielen:", LabelX);
        Add($"{points}:{2 * played - points} Punkte", ValueX);
        y += LineStep;

        Add("Tore / Spiel (Gesamt):  ", LabelX);
        Add(Average(goalsFor, games) + ":" + Average(goalsAgainst, games), ValueX);
        y += LineStep;

        Add("Serien (Gesamt):  ", LabelX);
        y += LineStep;
        var series = game.Clubs[nation].SeriesCurrent;
        var count = 0;
        for (var kind = 0; kind < SeriesTexts.Length && count < 4; kind++)
        {
            var value = series[Series.Index((SeriesKind)kind, SeriesColumn.Total)];
            if (value <= 1)
                continue;
            Add(CompetitionWidgets.Number(value, 2) + " Spiele in Folge " + SeriesTexts[kind], LabelX);
            y += LineStep;
            count++;
        }
        if (count == 0)
        {
            Add(NoSeries, Left + 0x0A, NoSeriesColor);
            y += LineStep;
        }
        y += 2;

        for (var r = 0; r < 4; r++)
        {
            Add(RecordTexts[r], LabelX);
            Add(RecordValue(game, nation, r), RecordValueX);
            y += LineStep;
        }
        y += 2;

        if (CompetitionCode.IsMainMenu(game) && HeadToHeadSlot(game, nation) is { } slot)
        {
            Add("Historische Ergebnisse gegen " + game.Clubs[NationalTeams.Germany].Name, LabelX);
            y += LineStep;
            Add(HeadToHeadText(game.National.HeadToHead(slot, nation)), LabelX);
        }
        return lines;
    }

    /// <summary>
    /// [ORIGINAL] Gesicht neben der Flagge (A287, Datei 0x51AAF): Stimmung 2 + Siege − Niederlagen über die acht Bilanzzeichen,
    /// erst danach auf 1 … 3 begrenzt; 1 rot, 2 gelb, 3 grün. Beleg <c>b15_gegnerfenster.py</c> („s-------“ grün,
    /// „nnnnnsss“ rot, „ssssnnnn“ gelb). Vorher immer gelb.
    /// </summary>
    public static Widgets.Mood FormMood(IReadOnlyList<int> form)
    {
        var mood = 2 + form.Count(f => f == 3) - form.Count(f => f == 1);
        return mood >= 3 ? Widgets.Mood.Up : mood <= 1 ? Widgets.Mood.Down : Widgets.Mood.Same;
    }

    /// <summary>[ORIGINAL] Punkte und Spiele aus den Bilanzzeichen (Datei 0x51AAF: Sieg 2, Unentschieden 1).</summary>
    public static (int Points, int Games) FormPoints(IReadOnlyList<int> form)
    {
        int points = 0, games = 0;
        foreach (var f in form)
        {
            if (f == 0)
                continue;
            games++;
            points += f == 3 ? 2 : f == 2 ? 1 : 0;
        }
        return (points, games);
    }

    /// <summary>
    /// [ORIGINAL] Schnitt mit einer Nachkommastelle, abgeschnitten (ohne Spiel 0.0) wie 0x2ECA0 (A290; 205 von 205 gleich,
    /// <c>b15_gegnerfenster.py</c>).
    /// </summary>
    public static string Average(int goals, int games)
    {
        var tenths = games == 0 ? 0 : goals * 10 / games;
        return tenths / 10 + "." + tenths % 10;
    }

    /// <summary>[ORIGINAL] Text und Rückgabe eines Rekords (Datei 0x4E5D5).</summary>
    public static (string Text, int Low) RecordText(GameState game, int club, TeamRecordKind kind)
    {
        var (word, opponent) = game.National.TeamRecord(club, kind);
        if (word == 0)
            return (NoEntry, 0);
        var k = (int)kind;
        var high = word >> 8 & 0xFF;
        var low = word & 0xFF;
        string value;
        if (k is 0 or 1 or 4 or 5)
        {
            var (first, second) = k <= 3 ? (high, low) : (low, high);
            value = CompetitionWidgets.Number(first, 2) + ":" + CompetitionWidgets.Number(second, 2);
        }
        else
            value = CompetitionWidgets.Number(high != 0 ? high : low, 2);
        var name = game.Clubs.ElementAtOrDefault(opponent)?.Name ?? "";
        return (value + " (" + name + ")", low);
    }

    /// <summary>[ORIGINAL] Zusatz hinter dem Rekord eines Vereins: aus einem Heim- oder Auswärtsspiel (DGROUP 0xFC5, 0xFC9).</summary>
    public const string HomeRecordSuffix = " (H)", AwayRecordSuffix = " (A)";

    /// <summary>
    /// [ORIGINAL] Wert der Rekordzeile <paramref name="row"/> 0 … 3 auf der Seite „Gesamt“ (Datei 0x4DF76–0x4E03C): der größere
    /// Rekord aus Heim und Auswärts, bei Gleichstand der auswärtige. Bei Vereinen nennt ein Zusatz den Ort, bei Ländern
    /// ([bp−0x14] ≠ 0, Datei 0x4E003 und 0x4E028) und bei zwei leeren Rekorden nicht.
    /// </summary>
    public static string RecordValue(GameState game, int club, int row)
    {
        var (homeText, home) = RecordText(game, club, (TeamRecordKind)row);
        var (awayText, away) = RecordText(game, club, (TeamRecordKind)(row + 4));
        if (home == 0 && away == 0)
            return homeText;
        if (row < 2)
        {
            home = Math.Abs((home >> 4) - (home & 0xF));
            away = Math.Abs((away >> 4) - (away & 0xF));
        }
        var isNation = club is >= NationalTeams.First and <= NationalTeams.Last;
        return home > away
            ? homeText + (isNation ? "" : HomeRecordSuffix)
            : awayText + (isNation ? "" : AwayRecordSuffix);
    }

    /// <summary>
    /// [ORIGINAL] Platz der Kopf-an-Kopf-Liste oder null, wenn die Zeile fehlt (Datei 0x4E072–0x4E0D4): nicht für Deutschland
    /// und nicht für den Verein des Managers am Zug; Bundestrainer am Zug → Platz 0, sonst die Managernummer.
    /// </summary>
    public static int? HeadToHeadSlot(GameState game, int club)
    {
        if (club == NationalTeams.Germany)
            return null;
        if (game.National.NationalCoachMenu)
            return 0;
        if (game.ActiveManager.ClubIndex == club)
            return null;
        return game.CurrentManager;
    }

    /// <summary>[ORIGINAL] Liste der Ergebnisse (Datei 0x4E0EB–0x4E2D4): erst Plätze 1, 3 … 9, dann 0, 2 … 8, je bis zum ersten leeren.</summary>
    public static string HeadToHeadText(IReadOnlyList<int> list)
    {
        var text = "";
        for (var side = 1; side >= 0; side--)
            for (var i = 0; i < 5; i++)
            {
                var v = list[2 * i + side];
                if (v == NationalModule.HeadToHeadEmpty)
                    break;
                if (text.Length > 0)
                    text += ",";
                text += (v >> 4) + ":" + (v & 0xF);
            }
        return text;
    }

    public void Draw(Surface s, Assets a, GameState game)
    {
        if (_club is not { } club)
            return;
        Widgets.Frame(s, a, Box, FrameStyle.Orange);
        s.Outline(new Rect(258, 52, 40, 40), 4);
        Widgets.Logo(s, a, game.Clubs[club].LogoGraphic, 259, 53);
        NationalWidgets.FillInclusive(s, 122, 58, 228, 87, 1);
        s.Outline(new Rect(122, 58, 107, 30), 3);
        var form = game.National.NationalForm(club);
        Widgets.Smiley(s, a, FormMood(form), MoodX, MoodY);
        for (var i = 0; i < form.Count; i++)
            if (form[i] != 0)
                Widgets.Smiley(s, a, form[i] == 3 ? Widgets.Mood.Up : form[i] == 1 ? Widgets.Mood.Down : Widgets.Mood.Same, 118 + 8 * i, 89);
        NationalWidgets.FillInclusive(s, 96, 96, 301, 229, 4);
        CompetitionWidgets.Centered(s, a.Flow, 124, 235, 55, game.Clubs[club].Name, TextColor, 0);
        s.HLine(98, 95, 305 - 98 + 1, 29);
        var mini = a.Mini;
        // [ORIGINAL] Knopf 0x120:0x75 wie in PlayerStatisticsScreen: kb\2 (17 | 179), Text zentriert x … x + 59, Grundlinie y + 7.
        s.Blit(a.Image(2), new Rect(17, 179, Widgets.ButtonWidth, Widgets.ButtonHeight), CloseButton.X, CloseButton.Y,
            transparent: 0);
        CompetitionWidgets.Centered(s, mini, CloseButton.X, CloseButton.X + 59, CloseButton.Y + 7, "Reicht mir", 29, 1);
        if (CompetitionCode.IsMainMenu(game))
            DrawWatchButton(s, a, game.Clubs[club].WatchMode);
        CompetitionWidgets.Centered(s, mini, Left, Left + 0xD8, Top + 0x3A, "Stärke:" + game.National.NationalInfoStrength(club), TextColor, null);
        foreach (var line in Lines(game, club))
            CompetitionWidgets.Left(s, mini, line.X, line.Baseline, line.Text, line.Color);
    }
}
