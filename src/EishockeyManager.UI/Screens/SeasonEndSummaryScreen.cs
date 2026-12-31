using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Fenster „Saisonende“ je Manager: Hauptmenü mit Infoleiste (29. April), statt der Titelleiste „Saisonende“
/// in großer Schrift, darunter das Fenster „Ereignisse“ (Symbole aus kb\13 oder „Keine besonderen Ereignisse...“),
/// Platzierung und Prämie (Video 11:53 und 18:38). Danach beginnt die neue Saison – oder das Spiel endet.
/// </summary>
public sealed class SeasonEndSummaryScreen : Screen
{
    /// <summary>
    /// [ORIGINAL] Fenster 0x0B155 bei (4 | 80) mit 13 × 6 Teilen (Datei 0x26DE6–0x26E04 in 0x26D9A); vorher (3 | 80), 314 × 113.
    /// </summary>
    public static readonly Rect Window = new(4, 80, 13 * 24, 6 * 19);
    public const int IconWidth = 24;
    public const int IconHeight = 21;

    private readonly MainMenuScreen _menu;
    private readonly IReadOnlyList<SeasonEndMessageStep> _messages;
    private int _index;

    /// <summary>
    /// Zahl der Meldungen dieses Managers, die schon offen waren; die letzte steht noch unten, solange <see cref="_messageOpen"/> gilt.
    /// [ORIGINAL] Nach dem Klick auf das Fenster (Datei 0x273FC) läuft die Poolschleife des Managers und zeigt je Laufbahnende und Sportinvaliden
    /// die Nachrichtenleiste (Datei 0x27906–0x2790E); jede wartet auf ihren eigenen Klick, dann folgt das Fenster des nächsten Managers.
    /// </summary>
    private int _messagesShown;
    private bool _messageOpen;

    /// <summary>
    /// Gezeigte Nachricht: 0 = die Meldung selbst, danach der Posteingang des Managers. [ORIGINAL] Die Leiste 0x4B5F4 beginnt beim Satz der
    /// Meldung (Datei 0x4B5CD) und blättert wie im Hauptmenü durch alle Sätze des Managers; die Meldung liegt im ersten freien Satz (Datei
    /// 0x4B53D), im Remake also hinter allen anderen (Stelle 0 der umgekehrten Folge).
    /// </summary>
    private int _shown;
    private readonly ManagerArea.NewsBarArrows _arrows = new();

    /// <summary>
    /// Steht Symbol 11 (Laufbahnende, Sportinvalide) schon im Fenster? [ORIGINAL] Es kommt erst nach dem Klick auf das Fenster dazu (Warten Datei
    /// 0x27404, Zeichnen 0x2768E) und steht schon, während die Meldungen laufen.
    /// </summary>
    private bool _careerEndShown;

    /// <summary>
    /// Wartet das Fenster mit Symbol 11 auf den letzten Klick? [ORIGINAL] Nur beim letzten Manager (Datei 0x27B43–0x27B53), nach seinen Meldungen;
    /// bei den Managern davor malt das Fenster des nächsten sofort darüber.
    /// </summary>
    private bool _lastWait;

    public SeasonEndSummaryScreen(ScreenHost host, MainMenuScreen menu, IReadOnlyList<SeasonEndMessageStep>? messages = null) : base(host)
    {
        _menu = menu;
        _messages = messages ?? [];
    }

    /// <summary>Gerade gezeigte Meldung oder null (für Tests).</summary>
    public Message? OpenMessage => _messageOpen ? Browsable(Host.View.Game)[_shown] : null;

    /// <summary>Meldung und Posteingang, durch die die offene Leiste blättert (<see cref="_shown"/>).</summary>
    private List<Message> Browsable(GameState game)
    {
        var step = MessagesOf(game)[_messagesShown - 1];
        return [step.Message, .. game.Finances.Inbox(game.Managers[step.Manager])];
    }

    private List<SeasonEndMessageStep> MessagesOf(GameState game)
    {
        var managers = game.Seasons.History[^1].Managers;
        return _index < managers.Count ? [.. _messages.Where(m => m.Manager == managers[_index].Manager)] : [];
    }

    /// <summary>
    /// Öffnet das Fenster für den ersten Manager. Der Aufruf gehört in die Eingabe des Bildschirms davor: Der Managerwechsel steht
    /// im Spielkern und läuft als Aktion der Session des Hosts; <see cref="Screen.Enter"/> und <see cref="Draw(Surface, GameView)"/>
    /// ändern nichts.
    /// </summary>
    public static SeasonEndSummaryScreen Open(ScreenHost host, MainMenuScreen menu, IReadOnlyList<SeasonEndMessageStep>? messages = null)
    {
        host.Actions.Seasons.ShowSeasonEndManager(0);
        return new SeasonEndSummaryScreen(host, menu, messages);
    }

    /// <summary>
    /// Ereignissymbol in kb\13 (Zellen 24 × 21 im Raster 24 × 21).
    /// [ORIGINAL] Symbolnummer → Zelle (Datei 0x6CA6 + 0x39: <c>while (n &gt; 5) { n -= 6; y += 21; }</c>, x = n · 24): sechs Zellen je
    /// Zeile, <see cref="Symbol"/> = Spalte <c>n % 6</c>, Zeile <c>n / 6</c>. Statusbits 0–6 zeigen die Symbole 2, 1, 0, 5, 4, 6, 8
    /// (Tabelle DGROUP 0x4B2E, Datei 0x2714F): Bit 0 Aufstieg = 2 (Pfeil hoch), Bit 1 Abstieg = 1 (Pfeil runter), Bit 2 Zwangsabstieg = 0,
    /// Bit 4 (DEB-Pokal) = 4 (Fahne), Bit 5 (Europapokal) = 6 (Landkarte mit Pokal), Bit 6 (unter den ersten fünf der 1. Liga) = 8 (Weltkugel).
    /// [ORIGINAL] Meister: Bit 3 → Symbol 5 (Krone mit Spieler; Tabelle DGROUP 0x4B2E, Datei 0x2714F; Abweichung B25, A342). Vorher zeigte das
    /// Remake den Puck (Symbol 3, das Symbol des Topscorers).
    /// [ORIGINAL] Einzelprämien nach den Statusbits (Datei 0x2718A, 0x271D0, 0x2721D): bester Torhüter
    /// Symbol 12, Topscorer Symbol 3, Fair-Play Symbol 13.
    /// </summary>
    public static Rect EventIcon(SeasonEvent e) => e switch
    {
        SeasonEvent.Promotion => Symbol(2),
        SeasonEvent.Relegation => Symbol(1),
        // [ORIGINAL] Statusbit 0x04 (Zwangsabstieg) → Symbol 0, Tabelle DGROUP 0x4B2E (Datei 0x2714F); DOSBox-Beleg
        // `file16_9_ereignisse_29april`. Vorher fiel es auf Symbol 6.
        SeasonEvent.ForcedRelegation => Symbol(0),
        SeasonEvent.GermanChampion => Symbol(5),
        SeasonEvent.CupWinner => Symbol(4),
        SeasonEvent.BestGoalie => Symbol(12),
        SeasonEvent.TopScorer => Symbol(3),
        SeasonEvent.FairPlay => Symbol(13),
        _ => Symbol(6),
    };

    /// <summary>Einzelprämie (Symbol nach den Statusbits, also nach <see cref="TopFiveIcon"/>)?</summary>
    public static bool IsSinglePremium(SeasonEvent e) => e is SeasonEvent.BestGoalie or SeasonEvent.TopScorer or SeasonEvent.FairPlay;

    /// <summary>
    /// Symbol 8 (Weltkugel) für Statusbit 0x40 „unter den ersten fünf der 1. Liga“ ([ORIGINAL] Datei 0x2714F, Tabelle DGROUP 0x4B2E).
    /// Das Bit ist abgeleitet, nicht gespeichert (<see cref="SeasonModule.HasTopFiveStatus"/>) und kommt als letztes Symbol (Bit 6).
    /// </summary>
    public static Rect TopFiveIcon => Symbol(8);

    /// <summary>Zelle der Symbolnummer <paramref name="n"/> im Raster mit sechs Zellen je Zeile.</summary>
    public static Rect Symbol(int n) => Cell(n % 6, n / 6);

    /// <summary>
    /// Symbole des Fensters in der Folge des Originals: Statusbits 0–6 (Datei 0x2714F–0x2717D), Einzelprämien Torhüter, Topscorer,
    /// Fair-Play (Datei 0x2717F–0x2725D), Symbol 7 für einen Europapokal-Teilnehmer der nächsten Saison (Datei 0x2725D–0x27289), dann je
    /// Jugendspieler, der in den Kader rückt, Symbol 9 (Datei 0x272D8–0x27320).
    /// </summary>
    public static List<Rect> Icons(GameState game, SeasonRecord record, ManagerSeasonResult result)
    {
        // Symbol 9 kommt nicht aus den Statusbits, sondern zählt je Neuzugang am Ende (sonst fiele es auf Symbol 6).
        var icons = result.Events.Where(e => !IsSinglePremium(e) && e is not (SeasonEvent.YouthJoined or SeasonEvent.CareerEnded)).Select(EventIcon).ToList();
        if (game.Seasons.HasTopFiveStatus(record, result))
            icons.Add(TopFiveIcon);
        // [ORIGINAL] Datei 0x2717F–0x2725D: nach den Statusbits 0–6 die Einzelprämien in der Folge Torhüter, Topscorer, Fair-Play.
        icons.AddRange(result.Events.Where(IsSinglePremium).Select(EventIcon));
        // [ORIGINAL] Datei 0x2725D–0x27289: Steht der Verein in der Liste der deutschen Europapokal-Teilnehmer (0x34872), folgt Symbol 7 –
        // ohne Prämie, auch neben den Symbolen für Meister und Europacupsieger.
        if (EuropeanCup.Entrants(game).Contains(result.Club))
            icons.Add(Symbol(EventSymbols.EuropeanCupEntrant));
        // [ORIGINAL] Datei 0x27302–0x2730F: je erfolgreichem Aufruf 0x20:0x89F (Jugend in den Kader) Symbol 9 an der nächsten Stelle.
        for (var i = 0; i < YouthJoined(result); i++)
            icons.Add(Symbol(EventSymbols.Youth));
        return icons;
    }

    /// <summary>
    /// Zahl der Jugendspieler, die im Fenster dieses Managers in den Kader rücken (Symbol 9): je Neuzugang ein
    /// <see cref="SeasonEvent.YouthJoined"/>, das der Spielkern vor dem Fenster vermerkt ([ORIGINAL] Jugend in der Managerschleife
    /// von 0x26F20, Datei 0x2728C–0x27320; <c>SeasonModule.SeasonEndYouthEvents</c>).
    /// </summary>
    public static int YouthJoined(ManagerSeasonResult result) => result.Events.Count(e => e == SeasonEvent.YouthJoined);

    /// <summary>Mindestbreite der Platzzahl (DGROUP 0x374) in der Zeile „n. Platz der …“.</summary>
    public const int PlaceWidth = 5;

    /// <summary>
    /// Zeile „n. Platz der …“: Die Platzzahl kommt aus der Zahlenausgabe 0x38:0x2C2 (Datei 0x2C10B in 0x2C099) mit der Mindestbreite
    /// DGROUP 0x374; fehlende Stellen zählen beim Zentrieren mit der Breite der Ziffer 0 (<see cref="CompetitionWidgets.Number"/>).
    /// [APPROX] 0x26F20 setzt 0x374 nicht selbst; die Breite 5 ist der Wert, mit dem alle vier DOSBox-Bilder übereinstimmen
    /// (<c>file46_2</c> „10.“ pixelgleich, <c>file16_9</c>, <c>file13_15</c>, <c>file23_1</c>: Mitte der Zeile 11,5–15,5 Pixel rechts von 160).
    /// [ORIGINAL] Der Text kommt aus dem Verlauf des Managers (Datei 0x2C0E0–0x2C1E4): Der Meister liest „Deutscher Meister“, wer in den Play-offs
    /// ausschied „Play-Off“ mit der Runde (Video <c>folge23_02319</c> „Play-Off HALBFINALE“).
    /// </summary>
    public static string PlaceText(ManagerSeasonResult result, LeagueOutcome outcome = LeagueOutcome.Rank) =>
        Statistics.HistoryScreen.PlayoffText(outcome)
        ?? $"{CompetitionWidgets.Number(result.Rank, PlaceWidth)}. Platz der {SeasonInfo.LeagueName(result.League)}";

    private static LeagueOutcome OutcomeOf(GameState game, SeasonRecord record, ManagerSeasonResult result) =>
        game.Statistics.ManagerHistory(result.Manager).LastOrDefault(h => h.Season == record.Season)?.LeagueOutcome ?? LeagueOutcome.Rank;

    private static Rect Cell(int column, int row) => new(column * IconWidth, row * IconHeight, IconWidth, IconHeight);

    public override void Update(InputState input, GameActions actions)
    {
        if (_messageOpen)
        {
            _shown = Math.Clamp(_shown + _arrows.Update(input), 0, Browsable(actions.View.Game).Count - 1);
            if (_arrows.Pressed != 0)
                return;
        }
        if (!(input.LeftClick || input.RightClick || input.Keys.Count > 0) || (_messageOpen && !ManagerArea.NewsBar.Closes(input)))
            return;
        var game = actions.View.Game;
        var managers = game.Seasons.History[^1].Managers;
        _careerEndShown = managers[_index].Events.Contains(SeasonEvent.CareerEnded);
        _messageOpen = _messagesShown < MessagesOf(game).Count;
        if (_messageOpen)
        {
            _messagesShown++;
            _shown = 0;
            _arrows.Release();
            return;
        }
        if (_careerEndShown && !_lastWait && _index == managers.Count - 1)
        {
            _lastWait = true;
            return;
        }
        (_messagesShown, _careerEndShown) = (0, false);
        _index++;
        if (_index < managers.Count)
        {
            actions.Seasons.ShowSeasonEndManager(_index); // Eingabe löst den Managerwechsel aus, nicht Enter/Draw
            return;
        }
        if (game.Seasons.IsGameOver)
        {
            Host.Show(new SeasonEndGameOverScreen(Host, null, null));
            return;
        }
        StartNextSeason(Host, _menu);
    }

    /// <summary>
    /// Verlässt das Saisonende: Saisonwechsel, Verhandlungen und erste Auslosung. Ändert den Spielstand und
    /// gehört deshalb in die Eingabe bzw. den Ablauf von „Tag weiter“, nicht in <see cref="Screen.Enter"/>.
    /// </summary>
    public static void StartNextSeason(ScreenHost host, MainMenuScreen menu)
    {
        // ausgelaufene Verträge bleiben zur Verhandlung im Kader (0x27D05) und werden vor
        // dem ersten Tag der neuen Saison verhandelt.
        host.Actions.Seasons.StartNextSeasonWithRenewals();
        host.Show(Team.ContractsScreen.ForSeasonEnd(host, AfterRenewals));

        // Nach den Vertragsverhandlungen: Rest des Saisonwechsels, Rückkehr zum ersten Manager und – bei „nur Weltkugel“ – der erste
        // Tageswechsel, beides über die Session. Der Aufruf kommt aus der Eingabe des Vertragsbildschirms; die Aktionen werden hier geholt,
        // nicht gehalten.
        Screen AfterRenewals()
        {
            var actions = host.Actions;
            actions.Seasons.ReturnToFirstActiveManager();
            var game = actions.View.Game;
            // [ORIGINAL] Saisonwechsel Datei 0x56647: Die Einträge rechnet der Spielkern (GameState.SeasonChangeHighscoreEntries); hier
            // werden sie nur in die Liste eingefügt und gespeichert.
            Statistics.HighscoreStore.For(host).RecordSeasonChange(game.SeasonChangeHighscoreEntries);
            // [ORIGINAL] (Vorschlag): Im Modus „nur Weltkugel“ läuft auch nach dem
            // Saisonwechsel zuerst die Tagesfunktion Datei 0x54C9F (Sprung zum WM-Termin); das Menü kommt erst am Tagesende.
            if (game.National.WorldOnly)
                actions.Continue();
            // [ORIGINAL] Datei 0x56609: Auslosung der ersten DEB-Pokal-Runde beim Saisonwechsel
            return Competitions.DebCupDrawFlow.AtSeasonStart(host, menu);
        }
    }

    public override void Draw(Surface s, GameView view)
    {
        var game = view.Game;
        var record = game.Seasons.History[^1];
        var result = record.Managers.Count == 0 ? null : record.Managers[Math.Min(_index, record.Managers.Count - 1)];
        _menu.SelectedBigTile = -1;
        // [ORIGINAL] 0x26F20 zeigt je Manager zuerst das Fenster 0x26D9A (Aufruf Datei 0x2700A) und bucht danach die Prämien
        // (Datei 0x270DB–0x27258); die Infoleiste zeigt also das Konto vor der Prämie (`file46_2`: FILE44 − April-Abschluss
        // 503.307 DM = 17.523.876 DM bei 100.000 DM Prämie). Das Remake bucht im Spielkern vorher und zieht sie hier für die
        // Anzeige ab.
        _menu.InfoMoney = result is not null && !game.National.NationalCoachMenu && game.CurrentManager == result.Manager
            ? game.ActiveManager.Money - result.Premium + SeasonModule.EarlyPremium(result.Events) // Pokalprämie steht schon vorher auf dem Konto (Datei 0x55CC4)
            : null;
        _menu.SeasonEndInfoBar = true;
        try
        {
            _menu.Draw(s, view);
        }
        finally
        {
            _menu.InfoMoney = null;
            _menu.SeasonEndInfoBar = false;
        }

        // Titelleiste durch „Saisonende“ ersetzen, Kacheln ausblenden (nur Sternenhintergrund). [ORIGINAL] Mit Heim-Wert 0xFE
        // lässt 0x43E21 die Titelleiste kb\20 (320 × 22) weg (Datei 0x43E83): auch Zeile 21 ist Hintergrund.
        var background = Assets.Image(MainMenuScreen.Background);
        s.Blit(background, new Rect(0, 0, Surface.Width, 22), 0, 0);
        s.Blit(background, new Rect(0, 77, Surface.Width, Surface.Height - 77), 0, 77);
        // [ORIGINAL] Datei 0x26DAA–0x26DDE: Schrift 1, „Saisonende“ zentriert x 0–319 auf der Grundlinie 19, Farbe 0x1E, Schatten 0.
        CompetitionWidgets.Centered(s, Assets.Bold, 0, 319, 19, "Saisonende", 0x1E, 0);

        // [ORIGINAL] 0x26D9A (Datei 0x26DE6–0x26E66): Fenster, Schrift 2, „Ereignisse“ zentriert x 0–321 auf der Grundlinie 89,
        // Farbe 0x0A, Schatten 0x1C; Linie (13 | 91)–(306 | 91) Farbe 7 (0x0B7B5).
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange, SeasonEndScreen.WindowFill);
        var flow = Assets.Flow;
        CompetitionWidgets.Centered(s, flow, 0, 321, 89, "Ereignisse", 0x0A, 0x1C);
        s.HLine(13, 91, 294, Colors.White);

        if (result is null)
            return;
        var icons = Icons(game, record, result);
        if (icons.Count == 0)
            // [ORIGINAL] Datei 0x27326–0x27348: zentriert x 10–305, Grundlinie 100, Farbe 7, Schatten 0.
            CompetitionWidgets.Centered(s, flow, 10, 305, 100, "Keine besonderen Ereignisse...", Colors.White, 0);
        for (var i = 0; i < icons.Count; i++)
        {
            var (x, y) = EventSymbols.Position(i);
            EventSymbols.Draw(s, Assets, icons[i], x, y);
        }

        // [ORIGINAL] Datei 0x2705F–0x2707D bzw. 0x273D1–0x273EF: zentriert x 0–320, Grundlinie 170 bzw. 180, Farbe 7, Schatten 0.
        CompetitionWidgets.Centered(s, flow, 0, 320, 170, PlaceText(result, OutcomeOf(game, record, result)), Colors.White, 0);
        var premium = result.Premium > 0 ? GameState.FormatMoney(result.Premium) : "keine";
        CompetitionWidgets.Centered(s, flow, 0, 320, 180, $"Erhaltene Prämien: {premium}", Colors.White, 0);
        // [ORIGINAL] Datei 0x27677–0x2768E: Symbol 11 an fester Stelle, über Text und Symbolen, die dort schon stehen.
        if (_careerEndShown)
            EventSymbols.Draw(s, Assets, Symbol(EventSymbols.CareerEnd), EventSymbols.CareerEndX, EventSymbols.CareerEndY);
        if (OpenMessage is { } message)
            ManagerArea.NewsBar.Draw(s, Assets, message, _shown > 0, _arrows.Pressed);
    }
}
