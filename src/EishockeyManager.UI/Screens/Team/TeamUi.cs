using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>Gemeinsame Bausteine der Mannschafts-Bildschirme (Aufstellung, Taktik, Verträge, Transfer, Training).</summary>
public static class TeamUi
{
    /// <summary>Textfarben der Spielerlisten je Art (Video: Torhüter hellblau, Abwehr gelb, Sturm orange).</summary>
    public static byte RoleColor(PlayerRole role) => role switch
    {
        PlayerRole.Goalkeeper => 30,
        PlayerRole.Defender => 24,
        _ => 9,
    };

    /// <summary>Kopfzeilen der Listen.</summary>
    public const byte HeaderColor = Colors.White;

    /// <summary>Linien unter der Kopfzeile und über der Statuszeile.</summary>
    public const byte LineColor = Colors.White;

    /// <summary>[ORIGINAL] Markierungslinien der Zeile unter der Maus (Datei 0x41C85, 0x41CBC).</summary>
    public const byte HoverColor = 0x10;

    /// <summary>Gedämpfte Beschriftung (Statuszeile, Preise der Transferliste).</summary>
    public const byte DimColor = 1;

    /// <summary>[ORIGINAL] Beschriftung „1.“ … „4.“ und „TW“ an den Blöcken der Aufstellung (Datei 0x40580–0x405AF).</summary>
    public const byte BlockLabelColor = 2;

    /// <summary>
    /// Beschriftung eines Blocks (0–3, 4 = Torhüter). [ORIGINAL] Ab x 251, Grundlinie 36 + 42 · Block (Datei 0x40580–0x405AF), gewählt in 0x10 (Datei
    /// 0x40907).
    /// </summary>
    public static void BlockLabel(Surface s, Assets a, int block, byte color) =>
        CompetitionWidgets.Left(s, a.Mini, 251, 36 + 42 * block, block < Lineup.Blocks ? $"{block + 1}." : "TW", color);

    public const int SmallButtonWidth = 17;
    public const int SmallButtonHeight = 11;

    /// <summary>
    /// Kleiner grauer Knopf der Aufstellung aus kb\2 (17 × 11) mit Rückennummer oder leer. [ORIGINAL] Zahl zweistellig (DGROUP 0x374 = 2: eine einzelne
    /// Ziffer steht rechts) ab x + 4 auf der Grundlinie y + 7, Farbe 7 (Datei 0x405C7–0x4065E, 0x406A2–0x4073E).
    /// </summary>
    public static void SmallButton(Surface s, Assets a, int x, int y, int? number)
    {
        s.Blit(a.Image(2), new Rect(0, 179, SmallButtonWidth, SmallButtonHeight), x, y);
        if (number is { } n)
            CompetitionWidgets.Left(s, a.Mini, x + 4, y + 7, CompetitionWidgets.Number(n, 2), Colors.White);
    }

    /// <summary>
    /// Umschalter unten rechts: in der Aufstellung zur Taktik, in der Taktik zurück. [ORIGINAL] kb\9 (72 · Ziel | 25), 72 × 15, nach (246 | 225) (Datei
    /// 0x40776–0x407A8, 0x48090–0x480C4).
    /// </summary>
    public static readonly Rect SwitchButton = new(246, 225, 72, 15);

    public static void DrawSwitch(Surface s, Assets a, bool toTactics) =>
        s.Blit(a.Image(9), new Rect(toTactics ? 72 : 0, 25, SwitchButton.W, SwitchButton.H), SwitchButton.X, SwitchButton.Y);

    /// <summary>Statuszeile unter einer Liste: Erklärung der Spalte bzw. Wert unter der Maus.</summary>
    public static void StatusLine(Surface s, Assets a, int centerX, int y, string? text)
    {
        if (!string.IsNullOrEmpty(text))
            s.TextCentered(a.Mini, centerX, y, text, DimColor); // Video: hellgraublau (Index 1)
    }

    /// <summary>
    /// Markierung der Zeile unter der Maus. [ORIGINAL] Hinweiszeile 0x41683 (Datei 0x41C85–0x41CEB): Linien von der ersten Spalte bis zum
    /// rechten Rand + 3, eine Zeile über der Schrift und eine darunter; x 7 bis 236 (Aufstellung), 258 (Verträge), 158 (Transferliste).
    /// Ein Klick in die Liste, links wie rechts, löscht sie, bevor ein Fenster aufgeht (Datei 0x4173B–0x417C3): Unter einem Fenster stehen keine.
    /// </summary>
    public static void HoverRow(Surface s, PlayerListLayout layout, int row)
    {
        var y = layout.OriginY + 6 * row;
        var width = layout.RightEdge + 3 - layout.OriginX + 1;
        s.HLine(layout.OriginX, y - 1, width, HoverColor);
        s.HLine(layout.OriginX, y + 5, width, HoverColor);
    }

    /// <summary>[ORIGINAL] Farbe einer Zeile, deren Spieler am Vertragsende aufhört (Kaderplatz +0x18 Bit 0x80, Datei 0x41FB8).</summary>
    public const byte RetiringColor = 0x10;

    /// <summary>[ORIGINAL] Farbe der Spalte ART bei einem ausgeliehenen Spieler (+0x0C ≠ 0, Datei 0x42057–0x4205E).</summary>
    public const byte LoanedColor = 0x13;

    /// <summary>
    /// Farbe einer Zeile in „Verträge“. [ORIGINAL] Spielerliste 0x41DCD mit der Spaltenmaske 0x3D146 nach Kaderplatz +0x18 (Datei
    /// 0x41FB1–0x41FF1): hört auf 0x10, Verhandlungssperre (1–99) 0x11, Angebot des Spielers zu verlängern (ab 100) 7, sonst die Farbe der Art.
    /// Das Angebot „1 Jahr“ der Verhandlung am Saisonende schreibt das Original erst nach dem Zeichnen der Liste (Datei 0x27D15), es färbt nicht.
    /// [APPROX] Ein Angebot, das am Saisonende noch offen war, kennt das Remake dort nicht mehr; die Zeile hat dann die Farbe der Art.
    /// </summary>
    public static byte ContractRowColor(Player p) =>
        p.Notice == ContractNotice.Retiring ? RetiringColor
        : p.Notice == ContractNotice.Offered && !TransferModule.IsRenewalPending(p) ? (byte)7
        : p.NegotiationLock > 0 ? (byte)0x11
        : RoleColor(p.Role);

    /// <summary>
    /// Farbe einer Zeile des Kaders neben der Transferliste. [ORIGINAL] Spielerliste 0x41DCD mit der Spaltenmaske 0x90C6: unaufgefordertes
    /// Angebot (+0x09 Bit 0x40) 0x16 (Datei 0x42002–0x4200C), hört auf 0x10, sonst die Farbe der Art.
    /// </summary>
    public static byte TransferRowColor(Player p) =>
        p.UnsolicitedOffer is not null ? (byte)0x16
        : p.Notice == ContractNotice.Retiring ? RetiringColor
        : RoleColor(p.Role);

    /// <summary>Farbe der Spalte ART: <see cref="LoanedColor"/> oder die der Zeile.</summary>
    public static byte KindColor(Player p, byte rowColor) => p.OnLoan ? LoanedColor : rowColor;

    /// <summary>Füllfarbe der Dialoge (Vertragsverhandlung).</summary>
    public const byte DialogFill = 4;

    /// <summary>
    /// Obere und linke Kante der Dialoge. [ORIGINAL] (36 | 44 | 48) = Index 1 (gleich 34), DOSBox `file40_08`, `file46_3`
    /// (nach dem Video geschätzt).
    /// </summary>
    public const byte DialogLight = 1;

    /// <summary>
    /// Untere und rechte Kante der Dialoge sowie Knopfschrift. [ORIGINAL] (8 | 12 | 20) = Index 29 (gleich 147), `file40_08`,
    /// `file46_3` (vorher Index 200 = (8 | 12 | 16), nach dem Video geschätzt).
    /// </summary>
    public const byte DialogDark = 29;

    /// <summary>Schlagschatten der Dialoge, 2 px nach rechts und unten.</summary>
    public const byte DialogShadow = 6;

    /// <summary>
    /// Dialogfenster wie die Vertragsverhandlung (ca. 10:25): Füllung 4, oben und links eine helle Linie (<see cref="DialogLight"/>),
    /// unten und rechts eine dunkle (<see cref="DialogDark"/>), dazu 2 px Schlagschatten. Nicht der kb\2-Rahmen der großen Fenster.
    /// [ORIGINAL] Die Ecken links oben, rechts oben und links unten haben die Füllfarbe, die Ecke rechts unten ist schwarz
    /// (Index 0); Kauffenster (2 | 29)–(166 | 71) in `file40_08`, Vertragsfenster in `file46_3`.
    /// [ORIGINAL] Der Schatten ist einfarbig Index 6 (bis auf die drei äußeren Ecken in Füllfarbe), auch über Listentext und Linien, kein Abdunkeln (DOSBox-Sitzung 2,
    /// `file40_12` gegen `file40_13`: 460 von 464 Pixeln Index 6; A374).
    /// </summary>
    public static void DialogFrame(Surface s, Rect r)
    {
        s.Fill(new Rect(r.X + 2, r.Y + r.H, r.W, 2), DialogShadow);
        s.Fill(new Rect(r.X + r.W, r.Y + 2, 2, r.H), DialogShadow);
        // [ORIGINAL] Die drei äußeren Schattenecken haben die Füllfarbe (20 | 28 | 32) = Index 4: Kauffenster (168 | 31), (4 | 73),
        // (168 | 73) in `file40_08`, `file40_09`, `file35_2`; Vertragsfenster (168 | 31), (4 | 97), (168 | 97) in `file46_3`,
        // `file40_12`, `file35_3`.
        s.Set(r.X + r.W + 1, r.Y + 2, DialogFill);
        s.Set(r.X + 2, r.Y + r.H + 1, DialogFill);
        s.Set(r.X + r.W + 1, r.Y + r.H + 1, DialogFill);
        s.Fill(r, DialogFill);
        s.HLine(r.X + 1, r.Y, r.W - 2, DialogLight);
        s.VLine(r.X, r.Y + 1, r.H - 2, DialogLight);
        s.HLine(r.X + 1, r.Y + r.H - 1, r.W - 2, DialogDark);
        s.VLine(r.X + r.W - 1, r.Y + 1, r.H - 2, DialogDark);
        s.Set(r.X + r.W - 1, r.Y + r.H - 1, 0);
    }

    /// <summary>
    /// Titel eines Dialogs. [ORIGINAL] Farbe 0x0A, Schatten 0x1C (Datei 0x491B5–0x491DA); (20 | 12 | 8) in `file40_08` (Kauffenster und
    /// „Transferliste“) und `file46_3` (Vertragsfenster).
    /// </summary>
    public static void DialogTitle(Surface s, Assets a, int centerX, int y, string text) =>
        Widgets.ShadowText(s, a.Flow, centerX, y, text, 0x0A, 0x1C);

    /// <summary>
    /// Knopf aus kb\2 in Dialogen: Ecken transparent, Beschriftung dunkel (200) mit hellem Schatten (1) – angepasst
    /// an das Video der Vertragsverhandlung. <see cref="Widgets.Button"/> bleibt unverändert.
    /// </summary>
    public static void DialogButton(Surface s, Assets a, int x, int y, string text)
    {
        Widgets.ButtonFace(s, a, Widgets.ButtonRect(x, y));
        var cx = x + Widgets.ButtonWidth / 2 + 1; // [ORIGINAL] 1 Pixel weiter links als zuvor (`file46_3`: „Mach' ich!“/„Abbruch“, `file43_5`: „Ja.“/„Nein.“)
        var tx = cx - a.Mini.Measure(text) / 2;
        s.Text(a.Mini, tx + 1, y + 4, text, 1);
        s.Text(a.Mini, tx, y + 3, text, DialogDark);
    }

    /// <summary>Trennlinie zwischen den Einträgen der Transferliste (Video: beige, Index 93).</summary>
    public const byte EntryLineColor = 93;

    public const int ArrowWidth = 10;
    public const int ArrowHeight = 17;
    public const int CompactArrowHeight = 15;

    /// <summary>Beschriftung „REIHE n“ der Taktik. [ORIGINAL] Farbe 7, Schatten 0 (Datei 0x4811D–0x48158).</summary>
    public const byte LabelColor = Colors.White;
    public const byte LabelShadow = Colors.Black;

    /// <summary>[ORIGINAL] Farbe der Zeilen „Grundwert“ … „hoher Rückstand“ der Taktik, Schatten 0 (Datei 0x48431–0x4847D).</summary>
    public const byte SituationLabelColor = 0x1E;

    /// <summary>Schrift auf den Modus-Knöpfen der Taktik (Video: weiß mit Schatten 5).</summary>
    public const byte ButtonTextColor = Colors.White;
    public const byte ButtonTextShadow = 5;

    /// <summary>Wert in einem aktiven Feld (Video: hellgraublau).</summary>
    public const byte ActiveValueColor = 1;

    /// <summary>Wert in einem abgeschalteten Feld (Video: „0“ kaum sichtbar).</summary>
    public const byte InactiveValueColor = 3;

    /// <summary>[ORIGINAL] Reiter der Taktik (pixel_taktik): Schrift 0x1D, der gewählte 0x1E, Schatten 2.</summary>
    public const byte TabTextColor = 0x1D;
    public const byte TabTextColorSelected = 0x1E;
    public const byte TabTextShadow = 2;

    /// <summary>Pfeilpaar ▲▼ aus kb\4 (10 × 17), z. B. neben den Modus-Knöpfen der Taktik.</summary>
    public static void Arrows(Surface s, Assets a, int x, int y) =>
        s.Blit(a.Image(4), new Rect(20, 0, ArrowWidth, ArrowHeight), x, y, transparent: 0);

    /// <summary>Kompaktes Pfeilpaar (10 × 15): obere Hälfte kb\4 Zeilen 0–7, untere Zeilen 10–16 (Video: Taktik-Zeilen).</summary>
    public static void CompactArrows(Surface s, Assets a, int x, int y)
    {
        s.Blit(a.Image(4), new Rect(20, 0, ArrowWidth, 8), x, y, transparent: 0);
        s.Blit(a.Image(4), new Rect(20, 10, ArrowWidth, 7), x, y + 8, transparent: 0);
    }

    /// <summary>Beschriftung mit Schatten (Taktik).</summary>
    public static void Label(Surface s, Assets a, int x, int y, string text, byte color = LabelColor, byte shadow = LabelShadow)
    {
        s.Text(a.Mini, x + 1, y + 1, text, shadow);
        s.Text(a.Mini, x, y, text, color);
    }

    public static void LabelCentered(Surface s, Assets a, int centerX, int y, string text, byte color = LabelColor,
        byte shadow = LabelShadow) =>
        Label(s, a, centerX - a.Mini.Measure(text) / 2, y, text, color, shadow);

    /// <summary>Kurzbezeichnung der Statusspalte.</summary>
    public static string StatusText(PlayerStatus status) => status switch
    {
        PlayerStatus.InTeam => "IM TEAM",
        PlayerStatus.Injured => "VERL.",
        PlayerStatus.Suspended => "GESP.",
        _ => "RESERVE",
    };

    /// <summary>
    /// Status eines Bestraften während des Spiels: „GESP.(2)“. [ORIGINAL] Status 1 mit den Strafminuten +0x0D in Klammern, Farbe 0x10 (Datei
    /// 0x422C6–0x4232F; DOSBox `file36_1`).
    /// </summary>
    public static string PenaltyText(int minutes) => $"{StatusText(PlayerStatus.Suspended)}({minutes})";

    /// <summary>[ORIGINAL] Farbe von <see cref="PenaltyText"/> (Datei 0x422E3).</summary>
    public const byte PenaltyColor = 0x10;

    /// <summary>
    /// Farbe des Status in den Spielerlisten. [ORIGINAL] „VERL.“ und „GESP.“ (Status +0x09 &amp; 3 ≠ 0) in 0x10 (Datei 0x422E3), „IM TEAM“ und
    /// „RESERVE“ in der Farbe der Zeile; die Spalte E dahinter behält ihre eigene Farbe (Datei 0x41F5A setzt sie je Spalte neu).
    /// </summary>
    public static byte StatusColor(PlayerStatus status, byte rowColor) =>
        status is PlayerStatus.Injured or PlayerStatus.Suspended ? PenaltyColor : rowColor;

    /// <summary>Verein des aktiven Managers.</summary>
    public static Club OwnClub(GameView view) => view.Game.Clubs[view.Game.ActiveManager.ClubIndex];

    /// <summary>Kader in Listenreihenfolge (Torhüter, Abwehr, Sturm; je nach Rückennummer).</summary>
    public static IReadOnlyList<Player> Rows(Club club) => club.SortedPlayers.ToList();
}

/// <summary>
/// Meldungsfenster über einem Bildschirm (z. B. „Der darf da nicht rein !“) als Baustein <see cref="OriginalDialog"/>
/// (A375).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] em.exe Datei 0x4C246 (<c>docs/archiv/analyse/re-meldungen.md</c> §C): Fenster ab (75 | 107), Überschrift = Name des
///   Managers am Zug, „!“-Felder, Knöpfe nur bei Zeile 3 oder 4, ein Linksklick schließt (<see cref="OriginalDialog.Update"/>).</item>
/// <item>[ORIGINAL] <see cref="ShowShort"/>: Kurzmeldung Datei 0x0C0B8 ohne Knopf und ohne Eingabe, schließt nach Takten von selbst
///   (<see cref="ShortMessage"/>); sie gilt für die Texte, die im Original über 0x0C0B8 laufen (Aufrufstellen in der Aufstellung
///   0x40AF3, 0x40B55, 0x40EB9, in der Transferliste 0x46A4D ff., bei den Freundschaftsspielen 0x3C2C5).</item>
/// <item>[ORIGINAL] Knopftext „Na gut.“: Die Meldungen der Aufrufer laufen im Original über die Hülle Datei 0x4BCCC (Stub 0x120:0x4D),
///   die 0x4C246 mit (Manager am Zug DGROUP 0xA70E, Zeile 1 … 4, Zeile 5 = DGROUP 0x12D5 „Na gut.“, Modus 0) ruft – z. B. Werbung
///   „Die Firma … nicht verlängern.“ Datei 0x2B873, Spielmodus „Neuer Spielmodus:“ 0x2D502, Vertragsmeldungen 0x401CB/0x4A6F9 ff.,
///   Spielstand 0x5A88A. Mit drei oder vier Zeilen zeigen beide Knöpfe daher „Na gut.“.</item>
/// <item>[ORIGINAL] Eingabe nur per Linksklick (0x4C246 wertet nur Mausereignis 1 aus); Taste, Texteingabe und rechte Maustaste
/// werden verbraucht, schließen aber nicht (abschaltbarer Komfort erst nach v1.0,
///   <c>docs/anforderungen/zusatzfunktionen.md</c> Abschnitt C).</item>
/// <item>[REMAKE] Mehr als vier Zeilen kennt 0x4C246 nicht; solche Meldungen gibt es nur im Remake (Spielstand-Fehler mit Dateiname
///   und Fehlertext). Sie erscheinen im Fenster des Originals in Seiten zu je vier Zeilen, jede Seite schließt für sich.</item>
/// <item>[REMAKE] <see cref="ShowOwn"/>: Meldungen, deren Wortlaut em.exe nicht kennt oder nirgends zeigt, schließen auch mit Enter und Escape. Die
///   Taste ist damit verbraucht, der Bildschirm darunter sieht sie nicht.</item>
/// </list>
/// </remarks>
public sealed class MessageBox
{
    /// <summary>[ORIGINAL] Beschriftung der Knöpfe: Zeile 5 der Hülle Datei 0x4BCCC (DGROUP 0x12D5 „Na gut.“).</summary>
    public const string ButtonText = "Na gut.";

    /// <summary>Höchstzahl der Textzeilen eines Fensters (0x4C246: Zeile 1 … 4).</summary>
    public const int MaxLines = 4;

    private readonly Func<string>? _title;
    private string[] _lines = [];
    private string[] _rest = [];
    private ShortMessage? _short;
    private bool _own;

    /// <param name="title">Name des Managers am Zug (Überschrift); ohne Angabe „An Alle:“.</param>
    public MessageBox(Func<string>? title = null) => _title = title;

    public bool Visible => _lines.Length > 0 || _short is { Closed: false };

    /// <summary>Angezeigte Zeilen (leer, wenn keine Meldung offen ist; bei mehr als vier Zeilen die aktuelle Seite).</summary>
    public IReadOnlyList<string> Lines => _short is { Closed: false } ? [_short.Line1, _short.Line2] : _lines;

    /// <summary>Offene Kurzmeldung (0x0C0B8), sonst null.</summary>
    public ShortMessage? Short => _short is { Closed: false } ? _short : null;

    public void Show(params string[] lines) => Show(lines, own: false);

    /// <summary>[REMAKE] Eigene Meldung des Remakes: schließt wie <see cref="Show(string[])"/> mit Linksklick, dazu mit Enter und Escape.</summary>
    public void ShowOwn(params string[] lines) => Show(lines, own: true);

    private void Show(string[] lines, bool own)
    {
        _own = own;
        _short = null;
        _lines = lines.Take(MaxLines).ToArray();
        _rest = lines.Skip(MaxLines).ToArray();
    }

    /// <summary>Kurzmeldung ohne Knopf, die nach der Zeit des Originals von selbst schließt (Datei 0x0C0B8, zwei Zeilen).</summary>
    public void ShowShort(string line1, string line2)
    {
        _lines = [];
        _rest = [];
        _short = new ShortMessage(_title?.Invoke() ?? "", line1, line2);
    }

    public void Close()
    {
        _lines = [];
        _rest = [];
        _short = null;
    }

    /// <summary>
    /// Verarbeitet Eingaben, solange die Meldung sichtbar ist. Liefert true, wenn sie die Eingabe verbraucht hat. Nur ein
    /// Linksklick schließt (bzw. blättert zur nächsten Seite), bei <see cref="ShowOwn"/> auch Enter und Escape; alle anderen Eingaben werden
    /// verbraucht und bleiben ohne Wirkung.
    /// </summary>
    public bool Update(InputState input)
    {
        if (_short is { } shortMessage)
        {
            if (shortMessage.Update(input))
                return true;
            _short = null; // abgelaufen; die Eingabe dieses Bildes gilt wieder dem Bildschirm
            return false;
        }
        if (_lines.Length == 0)
            return false;
        var dialog = Dialog("");
        dialog.Update(input);
        if (dialog.Closed || _own && (input.Pressed(Key.Enter) || input.Pressed(Key.Escape)))
        {
            if (_rest.Length > 0)
                Show(_rest, _own);
            else
                Close();
        }
        return true;
    }

    /// <summary>Zeichnet die offene Meldung an der festen Stelle des Originals (75 | 107).</summary>
    public void Draw(Surface s, Assets a)
    {
        if (_short is { Closed: false } shortMessage)
        {
            shortMessage.Draw(s, a);
            return;
        }
        if (_lines.Length > 0)
            Dialog(_title?.Invoke() ?? "").Draw(s, a);
    }

    private OriginalDialog Dialog(string title) => _lines.Length switch
    {
        1 => new OriginalDialog(OriginalDialogKind.Message, title, _lines[0]),
        2 => new OriginalDialog(OriginalDialogKind.Message, title, _lines[0], _lines[1]),
        3 => new OriginalDialog(OriginalDialogKind.Message, title, _lines[0], _lines[1], _lines[2], "", ButtonText),
        _ => new OriginalDialog(OriginalDialogKind.Message, title, _lines[0], _lines[1], _lines[2], _lines[3], ButtonText),
    };
}
