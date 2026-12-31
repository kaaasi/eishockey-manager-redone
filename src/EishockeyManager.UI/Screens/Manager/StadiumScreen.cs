using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.ManagerArea;

/// <summary>
/// Bildschirm Stadion: oben das Stadion (kb\14, 320 × 168, eigene Palette) mit den gebauten Teilen aus kb\8,
/// unten die Ausbaustufen, Plätze, Eintritt und Konto. Vermessen am UI-Video (8:00–8:30):
/// Überfahren eines Bereichs (im Bild oder in der Liste) zeigt „… ausbauen“, Klick öffnet die Stufenwahl mit ▲▼
/// und den Kosten; Klick auf die Stufe fragt „Möchten Sie Ihr Stadion ausbauen ?“.
/// </summary>
public sealed class StadiumScreen : Screen
{
    public const int Background = 14;
    public const int Parts = 8;
    public const int ImageHeight = 168;

    // ---- Vermessung ------------------------------------------------------------------------

    /// <summary>
    /// Trefferfläche der Zeile i der Liste links (Überdachung … Bowlingbahn). [ORIGINAL] Datei 0x3DC5F–0x3DC74 und 0x3DCAC: 172 &lt; y &lt; 234,
    /// x &lt; 185, Zeile (y − 173) / 7; die letzte Zeile endet deshalb schon bei y 233.
    /// </summary>
    public static Rect FeatureRow(int i) => new(0, 173 + 7 * i, 185, i == Stadium.FeatureCount - 1 ? 5 : 7);

    /// <summary>[ORIGINAL] Grundlinie der Zeile i beider Tabellen (Datei 0x3D4B3: 0xB1 + 7 · i).</summary>
    private static int RowBaseline(int i) => 0xB1 + 7 * i;

    /// <summary>[ORIGINAL] Bezeichnung ab x 1, Wert samt „: “ ab x 55 (Datei 0x3D4C5, 0x3D618); er deckt den Punkt von „Verkehrsanb.“.</summary>
    private const int ListLabelX = 1;
    private const int ListValueX = 0x37;

    /// <summary>[ORIGINAL] Letzte Spalte, die vor dem Zeichnen der Tabelle gelöscht wird (Datei 0x3D471: 0xBC).</summary>
    private const int ListClearRight = 0xBC;

    /// <summary>[ORIGINAL] Maus-y, oberhalb derer die rechte Taste nicht umschaltet (Datei 0x3DB62: <c>cmp si, 0xA7</c>, „größer“).</summary>
    public const int BuildSwitchY = 167;

    /// <summary>[ORIGINAL] Grundlinie der Hinweiszeile „… ausbauen“ ab x 213 (Datei 0x3DD20); Oberkante 201 wie im DOSBox-Bild <c>file01_3_stadion</c>.</summary>
    private const int HintBaseline = 0xCD;

    /// <summary>Anzeige „Bau“ statt „Ist“ (nur lesen).</summary>
    public bool ShowsBuildTable => _showBuild;

    /// <summary>
    /// Wert einer Zeile der Teile-Tabelle ohne „: “. [ORIGINAL] Datei 0x3D4FE–0x3D5E9: Modus 1 ohne Zielstufe „(keine Bautätigkeiten)“
    /// (DGROUP 0xDD0), sonst Name der Zielstufe + „ (Noch “ + Restwochen + „ Wochen“ (bei genau 1 ohne das letzte Zeichen) + „)“. Die
    /// Restwochen haben die Mindestbreite 2 (Zahlenausgabe 0x0BAB2 in Datei 0x3D595, DGROUP 0x374 = 2 aus Datei 0x3DA0E).
    /// </summary>
    public static string FeatureValue(Stadium stadium, StadiumFeature feature, bool buildMode)
    {
        if (!buildMode)
            return stadium.LevelText(feature);
        var target = stadium.TargetLevel(feature);
        if (target == 0)
            return "(keine Bautätigkeiten)";
        var weeks = stadium.WeeksLeft(StadiumProject.Feature, feature);
        return Stadium.Features[(int)feature].Levels[target] + " (Noch " + CompetitionWidgets.Number(weeks, 2) + (weeks == 1 ? " Woche" : " Wochen") + ")";
    }

    /// <summary>
    /// Wert einer Platzzeile. [ORIGINAL] Datei 0x3D63D–0x3D76A: Modus 0 die Plätze, Modus 1 ohne Bau „(kein Bau...)“ (DGROUP 0xDD4),
    /// sonst Plätze nach dem Bau + „ (“ + Restwochen mit Mindestbreite 2 (Datei 0x3D70F) + „)“.
    /// </summary>
    public static string PlacesValue(Stadium stadium, StadiumProject project, bool buildMode)
    {
        var seats = project == StadiumProject.Sitzplaetze;
        if (!buildMode)
            return Number(seats ? stadium.Seats : stadium.Standing);
        var target = seats ? stadium.SeatsTarget : stadium.StandingTarget;
        return target == 0 ? "(kein Bau...)" : Number(target) + " (" + CompetitionWidgets.Number(stadium.WeeksLeft(project, StadiumFeature.Ueberdachung), 2) + ")";
    }

    /// <summary>[ORIGINAL] Trefferflächen der Platzzeilen: x &gt; 212, 171 &lt; y &lt; 186, Stehplätze ab y 179 (Datei 0x3DC72–0x3DCA8).</summary>
    public static readonly Rect SeatsRow = new(213, 172, 107, 7);
    public static readonly Rect StandingRow = new(213, 179, 107, 7);

    /// <summary>
    /// [ORIGINAL] Pfeilpaare über <see cref="UI.ArrowPair"/> (0x120:0x3E, Halten 0): Eintritt Datei 0x3DD89 (192 | 189, 202 | 189),
    /// Stufenwahl 0x3E0BC (192 | 210, 202 | 210), Flächen 8 × 9. Linker Pfeil liefert −1: Eintritt = Eintritt − (−1) (0x3DDB3),
    /// Ziel = Ziel − (−1) (0x3E0D7), also links „mehr“. Geändert wird nur im Frame des Klicks (Ereignis 1, 0x3DD93/0x3E0CD):
    /// gehaltene Taste wiederholt nichts.
    /// </summary>
    public static readonly Rect TicketUp = new(192, 189, ArrowPair.HitWidth, ArrowPair.HitHeight);
    public static readonly Rect TicketDown = new(202, 189, ArrowPair.HitWidth, ArrowPair.HitHeight);
    public static readonly Rect LevelUp = new(192, 210, ArrowPair.HitWidth, ArrowPair.HitHeight);
    public static readonly Rect LevelDown = new(202, 210, ArrowPair.HitWidth, ArrowPair.HitHeight);
    private readonly ArrowPair _ticketArrows = new(TicketUp.X, TicketUp.Y, TicketDown.X, TicketDown.Y);
    private readonly ArrowPair _levelArrows = new(LevelUp.X, LevelUp.Y, LevelDown.X, LevelDown.Y);
    /// <summary>[ORIGINAL] Feld der Stufe: Rahmen (213 | 208)–(315 | 218) (Datei 0x3DF84), Klick bei 212 &lt; x &lt; 316, 207 &lt; y &lt; 219 (Datei 0x3E08C–0x3E0A4).</summary>
    public static readonly Rect LevelBox = new(213, 208, 103, 11);

    // [ORIGINAL] Datei 0x3D641–0x3D7D0, 0x3DA46–0x3DAC3: Beschriftung ab x 213, Werte samt „: “ ab x 267, Eintritt auf Grundlinie 194;
    // Konto auf Grundlinie 236, „:“ ab x 238, Betrag rechtsbündig bis x 312 (Datei 0x2A5F5).
    private const int RightLabelX = 0xD5;
    private const int RightValueX = 0x10B;
    private const int TicketBaseline = 0xC2;
    private const int AccountBaseline = 0xEC;
    private const int AccountColonX = 0xEE;
    private const int AccountRight = 0x138;

    /// <summary>
    /// [ORIGINAL] Teile des Stadionbilds aus kb\8: Das Original zeichnet sie aus einer Tabelle (em.exe Datei 0x3D904–0x3D9EB, DGROUP:
    /// Ziel 0x4F3D, Größe 0x4F5B, Quelle 0x4F79, je Eintrag 2 Byte, Index 6 · Bereich + 2 · (Stufe − 1)). Stufe 0 zeichnet nichts;
    /// Pixelprobe der Bilder file43_2, file43_7, file44_7, file44a_10, file44b_6 (0 abweichende Pixel im Bildbereich, Sitzung 3/7).
    /// Verkehrsanbindung hat nur zwei Stufen (Straße, Autobahn).
    /// </summary>
    public readonly record struct PartEntry(Rect Source, int DestX, int DestY);

    private static PartEntry E(int sx, int sy, int w, int h, int dx, int dy) => new(new Rect(sx, sy, w, h), dx, dy);

    public static readonly Dictionary<StadiumFeature, PartEntry[]> PartTable = new()
    {
        [StadiumFeature.Verkehrsanbindung] = [E(0, 0, 66, 118, 244, 50), E(66, 0, 76, 118, 244, 50)],
        [StadiumFeature.Gastronomie] = [E(211, 109, 50, 30, 25, 112), E(211, 139, 56, 39, 21, 105), E(143, 115, 68, 58, 13, 91)],
        [StadiumFeature.Bowlingbahn] = [E(142, 60, 68, 55, 201, 94)],
        [StadiumFeature.Ueberdachung] = [E(142, 0, 144, 60, 79, 57), E(0, 118, 143, 57, 80, 57)],
        [StadiumFeature.Kino] = [E(144, 173, 52, 21, 29, 44), E(210, 86, 53, 23, 27, 42), E(210, 60, 58, 26, 24, 39)],
    };

    /// <summary>[ORIGINAL] Zeichenfolge der Bereiche (DGROUP 0x4F97 = 5, 6, 8, 0, 7): Kino zuletzt, Restaurant liegt vor der Halle.</summary>
    public static readonly StadiumFeature[] PartOrder =
        [StadiumFeature.Verkehrsanbindung, StadiumFeature.Gastronomie, StadiumFeature.Bowlingbahn, StadiumFeature.Ueberdachung, StadiumFeature.Kino];

    /// <summary>[ORIGINAL] Maskenindex der Teile (Datei 0x3D92D: <c>mov al, 0xC0</c>, letztes Argument der Kopie 0x50:0xA79).</summary>
    public const int PartMask = 0xC0;

    /// <summary>
    /// Bereiche im Stadionbild. [ORIGINAL] Trefferprüfung Datei 0x3DB83–0x3DC4B (nach dem Zeichnen, 0x3D7F8): Schleife i = 0 … 4 in der
    /// Folge <see cref="PartOrder"/> (DGROUP 0x4F97 = 5, 6, 8, 0, 7); es zählt immer der Eintrag der Stufe 1 (<c>[bp−9] = 0</c>,
    /// unabhängig vom gebauten Stand) mit Ziel x/y (DGROUP 0x4F3D) und Größe (0x4F5B): Ziel x ≤ Maus-x ≤ Ziel x + Breite und
    /// Ziel y ≤ Maus-y ≤ Ziel y + Höhe, also Grenzen einschließlich (hier Breite + 1, Höhe + 1 für <see cref="Rect.Contains"/>);
    /// der erste Treffer gewinnt. Erst danach folgen im Original die Zeilen der Tabellen (0x3DC59 ff.). Die übrigen Bereiche
    /// (Anzeigetafel, Kühlanlage, Sitzkomfort, Zustand) haben im Bild keine Fläche.
    /// </summary>
    public static readonly (StadiumFeature Feature, Rect Area)[] Hotspots =
    [
        .. PartOrder.Select(f =>
        {
            var e = PartTable[f][0];
            return (f, new Rect(e.DestX, e.DestY, e.Source.W + 1, e.Source.H + 1));
        }),
    ];

    // ---- Farben (Palette von kb\14) --------------------------------------------------------

    /// <summary>[ORIGINAL] Fläche Farbe 4 (Datei 0x3D46A, 0x3DA13), Linie y 168 Farbe 0 (Datei 0x3D8A2).</summary>
    private const byte PanelColor = 4;
    private const byte PanelLine = 0;

    /// <summary>[ORIGINAL] Beschriftungen Farbe 30 (Datei 0x3D4B3, 0x3D641, 0x3DA46), Werte 31.</summary>
    private const byte LabelColor = 30;
    private const byte ValueColor = 31;

    /// <summary>[ORIGINAL] „Konto“ samt Betrag Farbe 11 (Datei 0x3D79C, 0x3D7C5).</summary>
    private const byte AccountColor = 11;

    /// <summary>[ORIGINAL] Wertfarbe der Tabelle 0x3D45F: 31 − 30 · Modus (Datei 0x3D5FB–0x3D607, 0x3D737–0x3D743), im Bau-Modus 1.</summary>
    private const byte BuildValueColor = 1;
    private const byte LevelColor = 24;
    /// <summary>
    /// [ORIGINAL] Kostenzeile Datei 0x3E59A–0x3E5C7: Farbe 8, wenn das Konto reicht, sonst 17. [ABWEICHUNG] Mit negativem Konto 17: Das
    /// Original vergleicht ohne Vorzeichen (Datei 0x3E5B0–0x3E5B7) und zeigt Schulden als ausreichendes Konto, ein Fehler des Originals.
    /// </summary>
    private const byte CostColor = 17;
    private const byte AffordableColor = 8;
    /// <summary>[ORIGINAL] Rahmen der Stufe Farbe 2 (Datei 0x3DF84).</summary>
    private const byte BoxColor = 2;

    // ---- Zustand ---------------------------------------------------------------------------

    /// <summary>Gewählter oder überfahrener Ausbau: ein Bereich oder Plätze.</summary>
    public readonly record struct Choice(StadiumProject Project, StadiumFeature Feature);

    private readonly Screen _back;
    /// <summary>
    /// Tabelle im Modus 1 („Bau“, Datei 0x3D45F, Argument [bp+0xA]). [ORIGINAL] Umschalten mit der rechten Maustaste bei Maus-y &gt;
    /// 167 (Datei 0x3DB5B–0x3DB7D: <c>cmp [0x5A16], 3 / cmp si, 0xA7</c>, si = Maus-y); die rechte Taste verlässt den Bildschirm sonst
    /// (Datei 0x3E4D4). Aufbau des Bildschirms: Modus 0.
    /// </summary>
    private bool _showBuild;

    /// <summary>
    /// Werte der zuletzt gezeigten Tabelle „Bau“, null vor dem ersten Umschalten. [ORIGINAL] Vor jeder Tabelle löscht Datei 0x3D46A nur bis
    /// <see cref="ListClearRight"/>; was weiter rechts steht (die Klammer von „SITZE MIT KISSEN (Noch 8 Wochen)“), bleibt auch neben der
    /// Tabelle „Ist“ stehen (Bild <c>file43_7</c>).
    /// </summary>
    private string[]? _drawnBuildValues;
    /// <summary>Bereich unter der Maus ([bp−0x0D]); während der Stufenwahl unverändert.</summary>
    private Choice? _hover;

    /// <summary>
    /// Gezeigte Hinweiszeile. [ORIGINAL] Sie wechselt nur mit dem Bereich unter der Maus (Datei 0x3DCBA, [bp−0x0E]) und wird mit dem Ende
    /// der Stufenwahl gelöscht (Datei 0x3E490).
    /// </summary>
    private Choice? _hint;
    private Choice? _selected;
    private int _target;
    private StadiumQuote? _quote;
    private readonly Team.MessageBox _message;

    public StadiumScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _message = new Team.MessageBox(() => Host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    public Choice? Selected => _selected;

    /// <summary>Zielstufe (Bereich) bzw. Zahl der Ausbauschritte (Plätze).</summary>
    public int Target => _target;

    public bool AsksConfirmation => _quote is not null;

    /// <summary>Angebot der Baufirma, solange die Frage offen ist.</summary>
    public StadiumQuote? Quote => _quote;

    /// <summary>
    /// Kurzmeldung statt Auswahl („Die Baufirma“ / „ist noch beleidigt...“, <see cref="ShortMessageTexts.BuilderOffended"/>).
    /// [ORIGINAL] Datei 0x3DE9F über 0x0C0B8 (UM-4).
    /// </summary>
    public Team.MessageBox Message => _message;

    /// <summary>Spielstand für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private GameState Game => Host.View.Game;
    private Core.Manager Me => Game.ActiveManager;
    private Stadium Stadium => Game.Finance(Me).Stadium;

    /// <summary>[ORIGINAL] Knöpfe „Ja.“ / „Nein.“ des Fragefensters Datei 0x4C246 (<see cref="OriginalDialog"/>).</summary>
    public static readonly Rect YesButton = OriginalDialog.LeftButton;
    public static readonly Rect NoButton = OriginalDialog.RightButton;

    /// <summary>
    /// [ORIGINAL] Ausbau-Frage: Fragefenster Datei 0x4C246 (Aufruf Datei 0x3E37A), Titel = Managername, Zeilen „Möchten Sie Ihr Stadion
    /// ausbauen ?“, „Rabatt: r%“, „Bauzeit: ca. w Wochen“, Knöpfe „Ja.“/„Nein.“; Datei 0x3E2EF–0x3E37A; Bilder file43_5, file44_3, file44_5.
    /// Nur die linke Maustaste zählt (Baustein), kein Klick daneben.
    /// </summary>
    private OriginalDialog? _dialog;
    public OriginalDialog? Dialog => _dialog;

    public override void Update(InputState input, GameActions actions)
    {
        if (_message.Update(input))
            return; // [ORIGINAL] 0x0C0B8: ohne Knopf und ohne Eingabe, schließt nach 75 Takten von selbst
        if (_quote is { } quote && _dialog is { } dialog)
        {
            // [ORIGINAL] Datei 0x3E389 (Ja) / 0x3E482 (Nein): Nein lässt die Baufirma beleidigt; nur Klicks auf die Knöpfe antworten.
            dialog.Update(input);
            if (dialog.Result is { } answer)
            {
                actions.Finances.AnswerConstruction(quote, answer == 1);
                _quote = null;
                _dialog = null;
                RememberBuildValues();
                EndSelection();
            }
            return;
        }
        if (input.Pressed(Key.Escape)) // [REMAKE] Escape verlässt den Bildschirm auch aus der Stufenwahl
        {
            Host.Show(_back);
            return;
        }
        if (_selected is { } selected)
        {
            UpdateSelection(input, actions, selected);
            return;
        }
        if (input.RightClick && input.MouseY > BuildSwitchY)
        {
            _showBuild = !_showBuild;
            RememberBuildValues();
            return;
        }
        if (input.RightClick)
        {
            Host.Show(_back);
            return;
        }

        var hover = HitTest(input.MouseX, input.MouseY);
        if (hover != _hover)
            _hover = _hint = hover;
        var ticket = _ticketArrows.Update(input);
        if (!input.LeftClick)
            return;
        if (ticket != 0)
            actions.Finances.SetTicketPrice(Math.Clamp(Stadium.TicketPrice - ticket, Stadium.MinTicketPrice, Stadium.MaxTicketPrice));
        else if (hover is { } choice)
            Select(choice);
    }

    /// <summary>
    /// Stufenwahl. [ORIGINAL] Eigene Schleife (Datei 0x3E05B–0x3E1FB): Nur die Pfeile und das Feld der Stufe wirken. Die rechte Taste beendet
    /// allein die Auswahl (Datei 0x3E080 → 0x3E1FE → 0x3E490, das Ereignis ist danach gelöscht); auch ein Klick auf das Feld beendet sie,
    /// wenn das Konto nicht reicht (Datei 0x3E229 → 0x3E490).
    /// </summary>
    private void UpdateSelection(InputState input, GameActions actions, Choice selected)
    {
        if (input.RightClick)
        {
            EndSelection();
            return;
        }
        if (input.Clicked(LevelBox))
        {
            _quote = actions.Finances.QuoteConstruction(selected.Project, selected.Feature, _target);
            if (_quote is { } q)
                _dialog = new OriginalDialog(OriginalDialogKind.Question, Me.Name, "Möchten Sie Ihr Stadion ausbauen ?",
                    ConstructionDiscountLine(q.Discount), ConstructionWeeksLine(q.Weeks), "Ja.", "Nein.");
            else
                EndSelection();
            return;
        }
        var level = _levelArrows.Update(input);
        if (input.LeftClick && level != 0)
            Step(-level);
    }

    /// <summary>Hält die Werte fest, wenn die Tabelle „Bau“ neu gezeichnet wird (Datei 0x3DB77 beim Umschalten, 0x3E47A nach dem Auftrag).</summary>
    private void RememberBuildValues()
    {
        if (_showBuild)
            _drawnBuildValues = [.. Enumerable.Range(0, Stadium.FeatureCount).Select(i => FeatureValue(Stadium, (StadiumFeature)i, buildMode: true))];
    }

    private void EndSelection()
    {
        _selected = null;
        _hint = null;
    }

    /// <summary>
    /// Zeile 2 der Ausbau-Frage. [ORIGINAL] Datei 0x3E238–0x3E37A: DGROUP 0x43B7 „Rabatt:“ (ohne Leerzeichen), die Zahl mit
    /// Mindestbreite 2 (Zahlenausgabe 0x0B954, <see cref="EishockeyManager.UI.Screens.Statistics.ClubStatisticsScreen.Number"/>) und DGROUP 0x502F „#“,
    /// in der Schrift das Prozentzeichen.
    /// </summary>
    public static string ConstructionDiscountLine(int discount) => "Rabatt:" + EishockeyManager.UI.Screens.Statistics.ClubStatisticsScreen.Number(discount, 2, false) + "#";

    /// <summary>Zeile 3 der Ausbau-Frage. [ORIGINAL] Datei 0x3E238–0x3E37A: DGROUP 0x2F31 „Bauzeit: ca. “, Zahl Breite 2, DGROUP 0x2F1F „ Wochen“.</summary>
    public static string ConstructionWeeksLine(int weeks) => "Bauzeit: ca. " + EishockeyManager.UI.Screens.Statistics.ClubStatisticsScreen.Number(weeks, 2, false) + " Wochen";

    /// <summary>Baubereich unter der Maus im Stadionbild: der erste Treffer der <see cref="Hotspots"/> gewinnt.</summary>
    public static StadiumFeature? HotspotAt(int x, int y)
    {
        foreach (var (feature, area) in Hotspots)
            if (area.Contains(x, y))
                return feature;
        return null;
    }

    private Choice? HitTest(int x, int y)
    {
        if (x < 0)
            return null;
        if (HotspotAt(x, y) is { } f)
            return new Choice(StadiumProject.Feature, f);
        for (var i = 0; i < Stadium.FeatureCount; i++)
            if (FeatureRow(i).Contains(x, y))
                return new Choice(StadiumProject.Feature, (StadiumFeature)i);
        if (SeatsRow.Contains(x, y))
            return new Choice(StadiumProject.Sitzplaetze, default);
        if (StandingRow.Contains(x, y))
            return new Choice(StadiumProject.Stehplaetze, default);
        return null;
    }

    /// <summary>
    /// Wählt einen Ausbau; Zielstufe = nächste Stufe bzw. ein Ausbauschritt. Beleidigte Baufirma: Kurzmeldung, keine Auswahl;
    /// Projekt im Bau oder am Ende: keine Auswahl. [ORIGINAL] Datei 0x3DE71–0x3DF81.
    /// </summary>
    public void Select(Choice choice)
    {
        _selected = null;
        if (ShortMessageTexts.IsBuilderOffended(Stadium, choice.Project, choice.Feature))
        {
            var text = ShortMessageTexts.BuilderOffended; // [ORIGINAL] Datei 0x3DE9F, danach keine Auswahl
            _message.ShowShort(text.Line1, text.Line2);
            return;
        }
        if (!Stadium.CanSelect(choice.Project, choice.Feature))
            return;
        _selected = choice;
        _target = Stadium.FirstTarget(choice.Project, choice.Feature);
    }

    /// <summary>
    /// ▲▼: höchstens bis zum Höchstziel; ein höheres Ziel nur, wenn das Konto die Kosten deckt.
    /// [ORIGINAL] Datei 0x3E107–0x3E137. [ABWEICHUNG] Mit negativem Konto keine höhere Stufe: Das Original vergleicht ohne Vorzeichen
    /// (Datei 0x3E11F–0x3E12A) und gibt sie frei, ein Fehler des Originals (<see cref="FinanceModule.QuoteConstruction"/>).
    /// </summary>
    private void Step(int delta)
    {
        var c = _selected!.Value;
        var next = _target + delta;
        if (Stadium.Cost(c.Project, c.Feature, next) is not { } cost)
            return;
        if (delta > 0 && Me.Money < cost)
            return;
        _target = next;
    }

    /// <summary>Kosten der gewählten Stufe vor Rabatt.</summary>
    public long? CurrentCost() => CurrentCost(Stadium);

    private long? CurrentCost(Stadium stadium) => _selected is { } c ? stadium.Cost(c.Project, c.Feature, _target) : null;

    private static string Label(Choice c) => c.Project switch
    {
        StadiumProject.Sitzplaetze => "Sitzplätze",
        StadiumProject.Stehplaetze => "Stehplätze",
        _ => Stadium.Features[(int)c.Feature].Label,
    };

    private string TargetText(Stadium stadium, Choice c)
    {
        if (c.Project == StadiumProject.Feature)
            return Stadium.Features[(int)c.Feature].Levels[_target];
        // [ORIGINAL] Kostenzeile Datei 0x3E52B: Platzzahl nach dem Bau.
        return Number(stadium.PlacesAfter(c.Project, _target));
    }

    private static string Number(long n) => n.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

    // ---- Zeichnen --------------------------------------------------------------------------

    public override void Draw(Surface s, GameView view)
    {
        var me = view.Game.ActiveManager;
        var stadium = view.Game.Finance(me).Stadium;
        var background = Assets.Image(Background);
        s.Palette = background.Palette ?? Assets.Palette;
        s.Blit(background, 0, 0);
        DrawBuildings(s, stadium);
        s.Fill(new Rect(0, ImageHeight, Surface.Width, Surface.Height - ImageHeight), PanelColor);
        s.HLine(0, ImageHeight, Surface.Width, PanelLine);
        DrawList(s, stadium);
        DrawRight(s, stadium, me);
        if (_dialog is not null)
            DrawConfirm(s);
        _message.Draw(s, Assets);
    }

    private void DrawBuildings(Surface s, Stadium st)
    {
        foreach (var feature in PartOrder)
        {
            var level = st.Level(feature);
            if (level <= 0)
                continue;
            var e = PartTable[feature][level - 1];
            s.Blit(Assets.Image(Parts), e.Source, e.DestX, e.DestY, transparent: PartMask);
        }
    }

    private void DrawList(Surface s, Stadium stadium)
    {
        var mini = Assets.Mini;
        if (!_showBuild && _drawnBuildValues is { } drawn)
        {
            for (var i = 0; i < drawn.Length; i++)
                CompetitionWidgets.Left(s, mini, ListValueX, RowBaseline(i), ": " + drawn[i], BuildValueColor);
            s.Fill(new Rect(0, ImageHeight + 1, ListClearRight + 1, Surface.Height - ImageHeight - 1), PanelColor);
        }
        for (var i = 0; i < Stadium.FeatureCount; i++)
        {
            CompetitionWidgets.Left(s, mini, ListLabelX, RowBaseline(i), Stadium.Features[i].Label, LabelColor);
            CompetitionWidgets.Left(s, mini, ListValueX, RowBaseline(i), ": " + FeatureValue(stadium, (StadiumFeature)i, _showBuild),
                _showBuild ? BuildValueColor : ValueColor);
        }
    }

    private void DrawRight(Surface s, Stadium stadium, Core.Manager me)
    {
        var mini = Assets.Mini;
        void Row(int baseline, string label, string value, byte color = ValueColor)
        {
            CompetitionWidgets.Left(s, mini, RightLabelX, baseline, label, LabelColor);
            CompetitionWidgets.Left(s, mini, RightValueX, baseline, ": " + value, color);
        }
        var placesColor = _showBuild ? BuildValueColor : ValueColor;
        Row(RowBaseline(0), "Sitzplätze", PlacesValue(stadium, StadiumProject.Sitzplaetze, _showBuild), placesColor);
        Row(RowBaseline(1), "Stehplätze", PlacesValue(stadium, StadiumProject.Stehplaetze, _showBuild), placesColor);
        Arrows(s, _ticketArrows);
        Row(TicketBaseline, "Eintritt", $"{stadium.TicketPrice} DM");

        // [ORIGINAL] Bereich im Bau: wie sonst „<Bereich> ausbauen“, kein „(Noch n Wochen)“, keine Stufenwahl, keine Kostenzeile
        // (Maus über Gastronomie bei KNEIPEN im Bau, file44_6; Sitzung 3).
        if (_hint is { } hint)
            CompetitionWidgets.Left(s, mini, RightLabelX, HintBaseline, Label(hint) + " ausbauen", ValueColor);
        if (_selected is { } choice && CurrentCost(stadium) is { } cost)
        {
            Arrows(s, _levelArrows);
            s.Outline(LevelBox, BoxColor);
            // [ORIGINAL] Datei 0x3E5CC–0x3E64B: Kosten (DGROUP 0xDE4 „ Kosten: “) ab x 213 auf Grundlinie 225, Stufe zentriert in x 213–315 auf 215.
            CompetitionWidgets.Centered(s, mini, 0xD5, 0x13B, 0xD7, TargetText(stadium, choice), LevelColor, null);
            CompetitionWidgets.Left(s, mini, RightLabelX, 0xE1, " Kosten: " + GameState.FormatMoney(cost), me.Money >= cost ? AffordableColor : CostColor);
        }

        CompetitionWidgets.Left(s, mini, RightLabelX, AccountBaseline, "Konto", AccountColor);
        CompetitionWidgets.Left(s, mini, AccountColonX, AccountBaseline, ":", AccountColor);
        var account = GameState.FormatMoney(me.Money);
        CompetitionWidgets.Left(s, mini, AccountRight - mini.Measure(account), AccountBaseline, account, AccountColor);
    }

    /// <summary>
    /// ▲▼ aus kb\4 über <see cref="UI.ArrowPair"/>: [ORIGINAL] losgelassen Quelle (22 | 1 + 9 · j) 8 × 7 nach (x + 2 | y + 1),
    /// gedrückt (22 | 19 + 9 · j) (Datei 0x4BAD3–0x4BBFE); im Video orange mit dunkler Kante.
    /// [ORIGINAL] Davor je Pfeil die Grundgrafik kb\4 (20 | 9 · j) 10 × 8 nach (x + 10 · j | y) (Datei 0x3DAE0–0x3DB29 Eintritt,
    /// 0x3DFAB–0x3DFF4 Stufe); jeder Pfeil ist damit 10 Pixel breit.
    /// </summary>
    private void Arrows(Surface s, ArrowPair pair)
    {
        var image = Assets.Image(ArrowPair.Image);
        for (var j = 0; j < 2; j++)
            s.Blit(image, new Rect(20, 9 * j, 10, 8), pair.First.X + 10 * j, pair.First.Y);
        pair.DrawReleased(s, image, -1);
        pair.DrawReleased(s, image, +1);
        pair.Draw(s, image);
    }

    private void DrawConfirm(Surface s) => _dialog!.Draw(s, Assets);
}

/// <summary>Anmeldung im Hauptmenü (Manager → Stadion).</summary>
internal static class StadiumMenuEntries
{
    [MenuEntry("Stadion")]
    private static Screen Open(ScreenHost host, Screen back) => new StadiumScreen(host, back);
}
