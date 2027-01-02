using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Training (Hauptmenü → Mannschaft → Training), Hintergrund kb\5. Aufbau und Bedienung nach em.exe
/// (Overlay-Funktion ab Datei 0x59DBF) und dem UI-Video (ca. 11:10–12:40):
/// oben „Kosten pro Woche:“, darunter der Kasten E K T mit den Balken je Gruppe (Torhüter, Abwehr, Sturm),
/// je Wochentag zwei Kästen mit je zwei Einheiten, unten die Leiste der neun Trainingsarten.
/// </summary>
/// <remarks>
/// Bedienung wie im Original: Art in der Leiste anklicken (gelb unterstrichen), dann Einheiten anklicken. Rechtsklick oder Esc = zurück.
/// Die Balken werden wie im Original nur beim Öffnen berechnet.
/// [ABWEICHUNG] Mit gedrückter Taste überstrichene Einheiten werden alle gesetzt (<see cref="Stroke"/>), damit sich ein Plan in einem Zug füllen
/// lässt. Im Original setzt nur das Drücken: Die Schleife verlangt Ereignis 1 (Datei 0x5A307–0x5A32E), und 0x0C068 löscht es beim nächsten
/// Abfragen (0x0FECF; gesetzt nur beim Drücken, 0x0FE98). In DOSBox bei jedem Tempo nur die erste Einheit.
/// </remarks>
public sealed class TrainingScreen : Screen
{
    public const int Background = 5;

    /// <summary>Bildchen einer Art in der Leiste (zugleich Quelle für die Einheiten). [ORIGINAL]</summary>
    public static Rect KindIcon(TrainingKind kind) => new(26 + 30 * (int)kind, 218, 29, 20);

    /// <summary>Klickfläche der Leiste: x 26–293, y 215–237. [ORIGINAL]</summary>
    public static readonly Rect KindBar = new(26, 215, 268, 23);

    /// <summary>Unterstreichung der gewählten Art. [ORIGINAL] y = 238, Farbe 24.</summary>
    public const int UnderlineY = 238;

    public const byte UnderlineColor = 24;

    /// <summary>
    /// Farbe über der alten Unterstreichung. [ORIGINAL] Beim Wechsel der Art übermalt das Original die alte Linie in Farbe 2 (Datei 0x5A388–0x5A3A0); sie
    /// bleibt bis zum Verlassen sichtbar. Beim Öffnen gilt die zweite Art als die vorige (Datei 0x59DD0), deshalb steht der Strich dort schon.
    /// </summary>
    public const byte OldUnderlineColor = 2;

    private static readonly int[] UnitY = [103, 125, 168, 190];

    /// <summary>Lage einer Einheit (Bildchen 29 × 20). [ORIGINAL] x = 14 + 44·Tag.</summary>
    public static Rect Unit(int day, int unit) => new(14 + 44 * day, UnitY[unit], 29, 20);

    /// <summary>Klickfläche einer Einheit (24 × 19). [ORIGINAL]</summary>
    public static Rect UnitHit(int day, int unit) => new(14 + 44 * day, UnitY[unit], 24, 19);

    /// <summary>
    /// Balken eines Werts: x der ersten Spalte, Unterkante y = 93, höchstens 36 px. [ORIGINAL] Die Balken der drei Gruppen folgen aufeinander; eine
    /// Gruppe ohne Balken (leer oder Höhe 0) lässt keine Lücke, die übrigen stehen dann 2 Pixel weiter links (Datei 0x59F95–0x5A06A,
    /// 0x5A06F–0x5A121, 0x5A124–0x5A1D6).
    /// </summary>
    public static int BarX(int value) => 148 + 9 * value;

    public const int BarBottom = 93;

    /// <summary>Farben der Balken je Wert (zwei Spalten). [ORIGINAL] DGROUP 0x5544: E rot, K blau, T grün.</summary>
    public static readonly byte[][] BarColors = [[17, 18], [22, 23], [12, 15]];

    /// <summary>Zeile „Kosten pro Woche:“ – mittig, weiß mit dunklem Schatten. [ORIGINAL] Text und Farben 7/6.</summary>
    public const int CostY = 37;

    /// <summary>Mitte der Kostenzeile (Original: zentriert zwischen x = 0 und 319; Video: x = 159).</summary>
    public const int CostCenterX = 159;

    private readonly Screen _back;
    private bool _pressed;
    private (int X, int Y) _last; // letzte Mausstelle dieses Zugs

    /// <summary>
    /// Weiter liegen zwei gemeldete Stellen eines Zugs nicht auseinander, wenn dazwischen alles als überstrichen gilt. Windows meldet meist nur eine
    /// Stelle je Bild; 80 Pixel je Bild sind eine ganze Woche in 55 ms. Ein Sprung darüber (Stift, Fernsteuerung, Stockung) ist kein Überstreichen.
    /// Zwei Spalten sind 88 Pixel: Ein Sprung auf den übernächsten Tag setzt den dazwischen nicht.
    /// </summary>
    private const int MaxStroke = 80;

    /// <summary>Arten mit übermaltem Strich (<see cref="OldUnderlineColor"/>).</summary>
    private readonly HashSet<TrainingKind> _oldUnderlines = [(TrainingKind)1];

    public TrainingScreen(ScreenHost host, Screen back) : base(host) => _back = back;

    /// <summary>Gewählte Art (zu Beginn wie im Original die erste).</summary>
    public TrainingKind Selected { get; private set; } = TrainingKind.Special;

    /// <summary>
    /// Trainingsplan des Managers am Zug, je Aufruf aus dem laufenden Spielstand gelesen (nach einem Rücksprung der Session ist das
    /// ein neues Objekt).
    /// </summary>
    public TrainingPlan Plan => PlanOf(Host.View);

    private static TrainingPlan PlanOf(GameView view) => view.Game.ActiveManager.Training;

    public override void Enter() => _pressed = false;

    public override void Update(InputState input, GameActions actions)
    {
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        // Nur Drücken auf diesem Bildschirm zählt (nicht die noch gehaltene Taste vom Menü).
        var at = (X: input.MouseX, Y: input.MouseY);
        var touched = new List<(int X, int Y)>();
        if (input.LeftClick)
        {
            _pressed = true;
            _last = at;
            ChooseKind(at);
            touched.Add(at);
        }
        if (!_pressed)
            return;
        foreach (var next in input.LeftPath)
            Stroke(next, touched);
        _pressed = input.LeftClick || input.LeftDown;
        if (_pressed && !input.LeftClick)
            Stroke(at, touched);

        var plan = PlanOf(actions.View);
        for (var day = 0; day < TrainingPlan.Days; day++)
        {
            for (var unit = 0; unit < TrainingPlan.UnitsPerDay; unit++)
            {
                // Beim Überstreichen nur geänderte Einheiten als Aktion (je Aktion ein Rückfallpunkt).
                var area = UnitHit(day, unit);
                if (plan[day, unit] != Selected && touched.Exists(p => area.Contains(p.X, p.Y)))
                    actions.Squads.SetTraining(day, unit, Selected);
            }
        }
        if (_pressed)
            ChooseKind(at); // erst danach: Ein Zug in die Leiste hat die Einheiten davor noch mit der alten Art überstrichen
    }

    /// <summary>
    /// Ergänzt <paramref name="touched"/> um die Stellen auf dem geraden Weg von der letzten nach <paramref name="next"/>; weiter als
    /// <see cref="MaxStroke"/> entfernt zählt nur <paramref name="next"/>.
    /// </summary>
    private void Stroke((int X, int Y) next, List<(int X, int Y)> touched)
    {
        var (from, dx, dy) = (_last, next.X - _last.X, next.Y - _last.Y);
        _last = next;
        var steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (steps <= MaxStroke)
            for (var i = 1; i < steps; i++)
                touched.Add((from.X + dx * i / steps, from.Y + dy * i / steps));
        touched.Add(next);
    }

    /// <summary>Wählt die Art unter der Maus, wenn sie auf der Leiste steht.</summary>
    private void ChooseKind((int X, int Y) at)
    {
        if (!KindBar.Contains(at.X, at.Y))
            return;
        var chosen = (TrainingKind)Math.Min((at.X - 26) / 30, TrainingPlan.Kinds - 1);
        if (chosen != Selected)
            _oldUnderlines.Add(Selected);
        Selected = chosen;
    }

    public override void Draw(Surface s, GameView view)
    {
        var plan = PlanOf(view);
        s.Palette = Assets.Palette;
        var image = Assets.Image(Background);
        s.Blit(image, 0, 0);

        Widgets.ShadowText(s, Assets.Mini, CostCenterX, CostY, "Kosten pro Woche:" + plan.WeeklyCost + " DM", Colors.White, 6);

        var players = TeamUi.OwnClub(view).Players;
        int[] left = [BarX(0), BarX(1), BarX(2)];
        for (var group = 0; group < 3; group++)
        {
            var (e, k, t) = TrainingRules.Bars(players, group);
            int[] heights = [e, k, t];
            for (var value = 0; value < 3; value++)
            {
                var h = heights[value];
                if (h <= 0)
                    continue;
                for (var column = 0; column < 2; column++)
                    s.VLine(left[value]++, BarBottom + 1 - h, h, BarColors[value][column]);
            }
        }

        for (var day = 0; day < TrainingPlan.Days; day++)
        {
            for (var unit = 0; unit < TrainingPlan.UnitsPerDay; unit++)
            {
                var r = Unit(day, unit);
                s.Blit(image, KindIcon(plan[day, unit]), r.X, r.Y);
            }
        }

        foreach (var kind in _oldUnderlines.Where(k => k != Selected))
            s.HLine(KindIcon(kind).X, UnderlineY, KindIcon(kind).W, OldUnderlineColor);
        var selected = KindIcon(Selected);
        s.HLine(selected.X, UnderlineY, selected.W, UnderlineColor);
    }
}

internal static class TrainingMenuEntries
{
    [MenuEntry("Training")]
    private static Screen Open(ScreenHost host, Screen back) => new TrainingScreen(host, back);
}
