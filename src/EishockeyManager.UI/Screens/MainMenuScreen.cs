using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Hauptmenü / Wochenübersicht: Titelleiste kb\20, Infoleiste, acht große Kacheln (kb\3) und
/// – nach Auswahl einer großen Kachel – sechs kleine Kacheln am unteren Rand.
/// </summary>
public sealed class MainMenuScreen : Screen
{
    public const int Background = 22;
    public const int TitleBar = 20;
    public const int TileSheet = 3;

    public static string[] BigTiles => MenuTiles.Big;

    /// <summary>„und tschüß…“: Sicherheitsfrage und Programmende (<see cref="Screens.QuitQuestion"/>).</summary>
    public const int QuitTile = 7;

    /// <summary>
    /// Klickfeld „Tag weiter“ auf dem Vereinslogo der Infoleiste. [ORIGINAL] em.exe Datei 0x45483–0x4551E
    /// (Hauptmenüschleife): bei Maustaste DGROUP 0x5A16 = 1 oder 3 und 33 &lt; y &lt; 72, 274 &lt; x &lt; 313 endet die
    /// Schleife mit „weiter“ (0x4551B). Vorher prüft sie den Bundestrainer (<see cref="CoachWarning"/>, 0x454C2) und
    /// „Sie können nicht mehr weiterspielen.“ (DGROUP 0x176, 0x454F5) – letzteres gehört zur Sicher-/Ladesperre
    /// des Originals, die nach Entscheidung des Nutzers nicht übernommen wird (<c>docs/formate/spielstand-original.md</c>).
    /// [ORIGINAL] Linke und rechte Maustaste (DGROUP 0x5A16 = 1 oder 3) wirken gleich (B12, Datei 0x45483–0x4551E;
    /// docs/archiv/analyse/re-abweichungen.md B12).
    /// </summary>
    public static readonly Rect ContinueLogo = new(275, 34, 38, 38);

    /// <summary>
    /// Klickfeld des Managerkopfs in der Infoleiste. [ORIGINAL] em.exe Datei 0x4549D–0x454B3: im selben y-Bereich wie
    /// das Logo (33 &lt; y &lt; 72) ruft 232 &lt; x &lt; 272 die Leistenfunktion 0x120:0x48 (Datei 0x4B5F4) mit 0xFF
    /// („Manager am Zug“, Datei 0x4B68C) auf – dieselbe Nachrichtenleiste wie beim Kennzeichen „neue Nachricht“
    /// (0x4527C), danach geht die Schleife mit der Logo-Prüfung weiter.
    /// [ORIGINAL] Die gewählte Kachel bleibt: Die Leiste liegt über den kleinen Kacheln, bis sie geschlossen ist; linke und rechte Taste
    /// gleich.
    /// </summary>
    public static readonly Rect ManagerHead = new(233, 34, 39, 38);

    /// <summary>[ORIGINAL] Lage und Größe des Managerkopfs in der Infoleiste (Datei 0x44431–0x4445F).</summary>
    public static readonly (int X, int Y) HeadPosition = (233, 34);
    /// <inheritdoc cref="HeadPosition"/>
    public const int HeadSize = 38;

    /// <summary>
    /// Warnung des Bundestrainers beim Klick aufs Logo. [ORIGINAL] Datei 0x454C2–0x454F2: Ist der Manager am Zug der
    /// Bundestrainer (DGROUP 0xA70E = 5) und zählt 0x120:0x66 (Modus 0, Datei 0x4BE17: Kaderplätze mit Feld 0x0F ≠ 0)
    /// weniger als 10 Spieler, erscheint die Meldung „Wollen Sie die WM wirklich / mit SO wenigen Spielern bestreiten ?“
    /// (DGROUP 0x403B/0x4056, über 0x38:0x8C8 = Datei 0xC0B8) und die Schleife beginnt von vorn – der Tag läuft nicht weiter.
    /// [ORIGINAL] Die Meldung ist eine Kurzmeldung ohne Knopf und ohne Eingabe, die nach 25 Takten zu 18,2 Hz (≈ 1,4 s) von selbst
    /// schließt (<see cref="ShortMessage"/>, Datei 0x0C0B8, M-K2, A298); das Original wertet keine Antwort aus (Rücksprung 0x535B).
    /// Beobachtet ist sie am leeren Kader der ersten Saison (DOSBox `file11_11`, 14.04.1994). Ab der zweiten Saison im Modus „nur
    /// Weltkugel“ ist sie nur aus dem Code abgeleitet; beobachtet ist dort, dass der Tag nicht läuft und kein Feld sich ändert.
    /// </summary>
    public static readonly string[] CoachWarning = ["Wollen Sie die WM wirklich", "mit SO wenigen Spielern bestreiten ?"];

    /// <summary>[ORIGINAL] Mindestzahl Kaderspieler, ab der die Warnung entfällt (Datei 0x454D6: <c>cmp al,0xA</c>).</summary>
    public const int CoachMinPlayers = NationalCoach.MinSquad;

    /// <summary>Kurzmeldung über dem Hauptmenü (Bundestrainer-Warnung); schließt von selbst, ohne Knopf (M-K2).</summary>
    public ShortMessage? CoachMessage { get; private set; }

    public static MenuTile[][] SmallTiles => MenuTiles.Small;

    public static Rect BigTile(int i) => new(8 + i % 4 * 77, 80 + i / 4 * 60, 72, 57);
    public static Rect BigIconSource(int i) => new(1 + i % 4 * 59, 1 + i / 4 * 43, 58, 42);
    public static Rect SmallTile(int i) => new(3 + i * 53, 201, 48, 38);

    public static readonly Rect InfoBar = new(0, 21, 320, 56);

    private int _selectedBig = -1;

    private int _mouseX = -1, _mouseY = -1;

    /// <summary>
    /// Nachrichtenleiste sichtbar (PV-08). [ORIGINAL] em.exe Datei 0x4527C–0x45291 (Hauptmenüschleife): Die Leiste
    /// wird nur gezeichnet, wenn für den aktiven Manager das Kennzeichen „neue Nachricht“ (DGROUP 0x5A50 + Manager) gesetzt
    /// ist; es wird dabei gelöscht (Leistenfunktion Datei 0x4B5F4, Aufruf mit 0xFF). Ohne Nachricht bleibt der Hintergrund.
    /// Das Kennzeichen hält der Spielkern (<see cref="Manager.HasNewMessage"/>), gelöscht wird es im Ereignis
    /// <see cref="GameSession.OnMainMenu"/>. Solange die Leiste offen ist, geht nichts anderes
    /// (<see cref="ManagerArea.NewsBar"/>). Klick auf den Managerkopf als zweiter Auslöser: <see cref="ManagerHead"/>.
    /// </summary>
    private bool _newsBar;

    /// <summary>
    /// Die Leiste gehört zum Aufbau des Menüs. [ORIGINAL] Sie wartet dort vor der Kachelreihe und dem Umriss der gewählten Kachel (Datei 0x45291 vor
    /// 0x45297–0x45340); beides erscheint erst, wenn sie geschlossen ist.
    /// </summary>
    private bool _newsBarOfBuild;

    private void OpenNewsBar(bool build)
    {
        _newsBar = true;
        _newsBarOfBuild = build;
        ManagerArea.NewsBar.Open(Game);
    }

    /// <summary>Nachrichtenleiste gerade sichtbar (für Tests).</summary>
    public bool NewsBarVisible => _newsBar;

    public MainMenuScreen(ScreenHost host) : base(host) { }

    /// <summary>
    /// Zug, für den das Menü zuletzt aufgebaut wurde (unterscheidet ersten Aufbau und Rückkehr); nach einem Rücksprung der Session
    /// derselbe (<see cref="ScreenHost.GameKey"/>).
    /// </summary>
    private ((GameSession? Session, int Replacements) Game, int Season, int Day, int Manager)? _builtTurn;

    /// <summary>
    /// Das Hauptmenü wird aufgebaut (erster Aufbau eines Zugs oder Rückkehr aus einem Unterbildschirm): Ereignis
    /// <see cref="GameSession.OnMainMenu"/> im Spielkern (Neuaufstellung, Kennzeichen „neue Nachricht“, Datei 0x44FBD ff.)
    /// und Zähler des automatischen Speicherns (<see cref="SaveLoad.AutoSave"/>, schreibt nur eine Datei).
    /// </summary>
    public override void Enter()
    {
        BuildMenu();
        SaveLoad.AutoSave.OnMainMenu(Host);
    }

    /// <summary>Ein Aufbau des Menüs: genau ein Aufruf des Ereignisses; die Leiste zeigt, was es meldet.</summary>
    private void BuildMenu()
    {
        _newsBar = false;
        if (Host.View.GameOrNull is not { } game)
            return;
        var turn = (Host.GameKey, game.Season, game.Day, game.CurrentManager);
        var isReturn = _builtTurn == turn;
        _builtTurn = turn;
        if (Host.Session!.OnMainMenu(isReturn))
            OpenNewsBar(build: true);
    }

    /// <summary>Info-Fenster der Infoleiste (<see cref="InfoBarWindows"/>).</summary>
    public InfoBarWindows InfoWindows { get; } = new();

    /// <summary>Offene Sicherheitsfrage von „und tschüß…“ oder null.</summary>
    public QuitQuestion? QuitQuestion { get; private set; }

    /// <summary>Offener Hinweis auf Werbeverträge, die mit „Tag weiter“ verfallen, oder null.</summary>
    public OptionLapseQuestion? LapseQuestion { get; private set; }

    /// <summary>Der laufende Spielstand, gelesen über die Lesesicht des Hosts (<see cref="ScreenHost.View"/>).</summary>
    private GameState Game => Host.View.Game;

    /// <summary>
    /// Kontostand der Infoleiste anstelle des Kontos (<c>null</c>: Konto bzw. Nationalkonto). Nur das Fenster „Saisonende –
    /// Ereignisse“ setzt ihn für die Dauer eines Zeichnens (<see cref="SeasonEndSummaryScreen"/>).
    /// </summary>
    public long? InfoMoney { get; set; }

    /// <summary>
    /// Infoleiste des Fensters „Saisonende – Ereignisse“ (0x26D9A ruft 0x43E21 mit Wettbewerb, Gegner und Heim 0xFE): nur die
    /// Achsen der Tabellenkurve, keine Warnlampen (die zeichnet die Hauptmenüschleife, nicht 0x43E21). Gesetzt nur für die Dauer
    /// eines Zeichnens (<see cref="SeasonEndSummaryScreen"/>).
    /// </summary>
    public bool SeasonEndInfoBar { get; set; }

    public int SelectedBigTile
    {
        get => _selectedBig;
        set => _selectedBig = value;
    }

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        if (QuitQuestion is not null)
        {
            switch (QuitQuestion.Evaluate(input))
            {
                case QuitQuestion.Outcome.Quit:
                    QuitQuestion = null;
                    Host.Exit();
                    break;
                case QuitQuestion.Outcome.Cancel:
                    QuitQuestion = null;
                    break;
            }
            return;
        }
        if (LapseQuestion is not null)
        {
            var outcome = OptionLapseQuestion.Evaluate(input);
            if (outcome != OptionLapseQuestion.Outcome.None)
                LapseQuestion = null;
            if (outcome == OptionLapseQuestion.Outcome.Continue)
                Continue_(actions);
            return;
        }
        if (CoachMessage is { } coachMessage)
        {
            // [ORIGINAL] Keine Eingabe, solange die Kurzmeldung steht (0x0C0B8, Modus ≥ 2).
            if (coachMessage.Update(input))
                return;
            CoachMessage = null;
        }
        if (_newsBar)
        {
            if (ManagerArea.NewsBar.Closes(input))
                _newsBar = false; // der Klick ist damit verbraucht
            else
                ManagerArea.NewsBar.Update(Host, this, input);
            return;
        }
        // Gegner-/Vereinsfenster: Klick auf Gegner- oder Vereinsnamen, vor dem Infofile (0x45375, UM-2)
        if (InfoWindows.Update(input, actions))
            return;

        // [ABWEICHUNG] Der versteckte Dauerlauf entfällt: Im Original schaltet ein Klick genau auf (318 | 239) DGROUP 0x1DB ein (links 1, rechts 2,
        // Datei 0x45407–0x45436); Tage und Saisons laufen dann ohne Menüs und Fragen, bis die Maus an den oberen Rand kommt (Datei 0x453FE).
        // Infofile: verstecktes Feld (319 | 0), vor allen übrigen Klicks (0x453E5)
        if (InfoFileScreen.IsTrigger(input))
        {
            Host.Show(new InfoFileScreen(Host, this));
            return;
        }

        // Credits: linker oder rechter Klick in die Titelleiste, vor dem Abwählen per Rechtsklick (0x45483).
        if ((input.LeftClick || input.RightClick) && CreditsScreen.TitleArea.Contains(input.MouseX, input.MouseY))
        {
            Host.Show(new CreditsScreen(Host, this));
            return;
        }

        // [ORIGINAL] B12 (A296): Die rechte Taste wirkt im Hauptmenü wie die linke und wählt nicht ab (Datei 0x45483–0x4551E;
        // Rechtsklick auf eine leere Fläche lässt die Auswahl stehen). Nur Gegner-/Vereinsname und Infofile (oben) sind links.
        // [REMAKE] Escape wählt als Komfort des Remakes ab.
        if (input.Pressed(Key.Escape))
        {
            _selectedBig = -1;
            return;
        }

        // Managerkopf: zeigt die Nachrichtenleiste des Managers am Zug, auch ohne neue Nachricht (0x4549D); die Auswahl
        // bleibt (B18/A297).
        if (MouseClicked(input, ManagerHead))
        {
            OpenNewsBar(build: false);
            return;
        }

        // Tag weiter: Klick aufs Vereinslogo, linke oder rechte Taste (B12); die Leertaste hat diese Funktion im Original nicht.
        if (MouseClicked(input, ContinueLogo))
        {
            // Bundestrainer mit zu kleinem Kader: Warnung statt Tagesablauf (0x454C2); die Prüfung steht in der Session.
            // [ORIGINAL] Der Wächter „ernannt“ ist gleichwertig (A300): Das Original prüft nur DGROUP
            // 0xA70E = 5 (Datei 0x454C2–0x454F2); ein Menü mit Zug 5 gibt es erst nach der Ernennung (Datei 0x54D19,
            // 0x5557F–0x55587). DOSBox `file11_11`: Kader leer nach der Ernennung → Warnung, der Tag läuft nicht weiter.
            if (actions.RequestDay() == DayRequest.WorldCupSquadTooSmall)
            {
                CoachMessage = new ShortMessage(Game.ActiveManager.Name, CoachWarning[0], CoachWarning[1]);
                return;
            }
            // [ABWEICHUNG] Vor dem Verfall offener Werbeoptionen (0x45996–0x45A4F) fragt das Remake nach.
            if (Game.Finances.OptionsLapsingThisTurn() is { Count: > 0 } lapsing)
            {
                LapseQuestion = new OptionLapseQuestion(Game.ActiveManager.Name, lapsing);
                return;
            }
            Continue_(actions);
            return;
        }

        for (var i = 0; i < BigTiles.Length; i++)
        {
            if (!MouseClicked(input, BigTile(i)))
                continue;
            // [ORIGINAL] Datei 0x45551–0x4555C: nur die Frage, danach zurück in die Menüschleife; die gewählte Kachel und ihre Reihe
            // bleiben stehen. Ebenso bleibt alles, wie es ist, wenn die gewählte Kachel noch einmal angeklickt wird (Datei 0x45568 → 0x4569B → 0x45927).
            if (i == QuitTile)
            {
                QuitQuestion = new QuitQuestion(Game.ActiveManager.Name);
                return;
            }
            _selectedBig = i;
            return;
        }

        if (_selectedBig >= 0)
        {
            var tiles = SmallTiles[_selectedBig];
            for (var i = 0; i < tiles.Length; i++)
            {
                if (MouseClicked(input, SmallTile(i)) && !tiles[i].IsEmpty && !NationalMenu.IsLocked(Game, tiles[i]))
                {
                    Host.Show(OpenTile(tiles[i]));
                    return;
                }
            }
        }
    }

    /// <summary>[ORIGINAL] Klick mit linker oder rechter Taste (DGROUP 0x5A16 = 1 oder 3, B12, Datei 0x45483–0x4551E).</summary>
    private static bool MouseClicked(InputState input, Rect r) => input.Clicked(r) || input.RightClicked(r);

    /// <summary>
    /// Tag weiter (Klick aufs Vereinslogo): Im Hot-Seat gibt der Manager am Zug nur an den nächsten noch nicht bereiten Manager ab
    /// (Hauptmenü bleibt, Infoleiste zeigt den neuen Manager). Erst der letzte bestätigt den Tag, dann läuft er
    /// bis zum nächsten eigenen Spiel bzw. zum Saisonende (Paket saison).
    /// </summary>
    private void Continue_(GameActions actions)
    {
        _selectedBig = -1; // neuer Tag bzw. nächster Manager: Menü wird neu aufgebaut
        if (!Game.IsLastTurnOfDay)
        {
            actions.Continue(); // über die Session mit Rückfallpunkt
            BuildMenu(); // nächster Manager am Zug: erster Aufbau seines Menüs
            // Der nächste Manager ist am Zug, das Hauptmenü bleibt stehen: auch das ist ein neuer Hauptmenü-Aufruf
            // für das automatische Speichern (em.exe 0x44E49–0x44E69).
            SaveLoad.AutoSave.OnMainMenu(Host);
            return;
        }
        // Die Zeit vergeht hier, in der Eingabe – nicht beim Öffnen des Spieltag-Bildschirms (AGENTS.md §4).
        // Mit Live-Spiel: Tag der Session des Hosts (Rückfallpunkt vor dem Tag, Rücksprung bei Abbruch oder Fehler).
        Host.Show(new MatchDayScreen(Host, this, Live.LiveSession.Start(actions)));
    }

    /// <summary>Bildschirm zu einer kleinen Kachel – angemeldet per <see cref="MenuEntryAttribute"/>, sonst Platzhalter.</summary>
    private Screen OpenTile(MenuTile tile) =>
        NationalMenu.Open(Game, tile.Name, Host, this) // Menü des Bundestrainers
        ?? (MenuEntries.TryCreate(tile.Name, Host, this, out var screen) ? screen! : new PlaceholderScreen(Host, tile.Name, this));

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(Background), 0, 0);
        s.Blit(Assets.Image(TitleBar), 0, 0);
        DrawInfoBar(s);

        var sheet = Assets.Image(TileSheet);
        for (var i = 0; i < BigTiles.Length; i++)
        {
            var r = BigTile(i);
            Widgets.Frame(s, Assets, r, FrameStyle.Orange, Colors.TileBackground);
            s.Blit(sheet, BigIconSource(i), r.X + 7, r.Y + 7);
            // [ORIGINAL] B18/A301: Umriss 0x0B5A7 (vier Seiten, Ecken eingeschlossen) von (X + 4 | Y + 4) bis (X + 67 | Y + 52) in
            // Farbe 24; die abgewählte Kachel bekommt ihn in Farbe 30 = Kachelgrund (Datei 0x45579–0x45659).
            if (i == _selectedBig && !(_newsBar && _newsBarOfBuild))
                s.Outline(new Rect(r.X + 4, r.Y + 4, 64, 49), Colors.Yellow);
        }

        if (_newsBar)
            ManagerArea.NewsBar.Draw(s, Assets, Game);
        else if (_selectedBig >= 0)
        {
            var tiles = SmallTiles[_selectedBig];
            for (var i = 0; i < tiles.Length; i++)
            {
                var r = SmallTile(i);
                Widgets.Frame(s, Assets, r, FrameStyle.Orange, Colors.TileBackground);
                var locked = NationalMenu.IsLocked(Game, tiles[i]); // Kachelsperren
                s.Blit(sheet, locked ? NationalMenu.LockedIcon : tiles[i].Source, r.X + 5, r.Y + 5);
                if (!tiles[i].IsEmpty && !locked && r.Contains(_mouseX, _mouseY))
                    s.HLine(r.X + 4, r.Bottom - 5, r.W - 8, Colors.Yellow);
            }
        }

        InfoWindows.Draw(s, Assets, Game);
        QuitQuestion?.Draw(s, Assets);
        LapseQuestion?.Draw(s, Assets);
        CoachMessage?.Draw(s, Assets);
    }

    private void DrawInfoBar(Surface s)
    {
        var game = Game;
        var manager = game.ActiveManager;
        var team = NationalMenu.Team(game); // Bundestrainer: Nationalteam statt Verein
        var club = game.Clubs[team];
        var mini = Assets.Mini;
        var sheet = Assets.Image(TileSheet);

        // [ORIGINAL] Rahmen aus Linien, kein kb\2-Rahmen (Datei 0x43EB5–0x43F9B): Füllung (2 | 22)–(317 | 74) Farbe 2, oben und
        // links (x 1) Farbe 7, unten (y 75) und rechts (x 318) Farbe 3, Schatten (y 76, x 319) Farbe 0x1D. Zeile 21, Spalte 0
        // und die Ecken bleiben Hintergrund.
        s.Fill(new Rect(2, 22, 316, 53), Colors.PanelFill);
        s.HLine(2, 22, 316, 7);
        s.VLine(1, 23, 52, 7);
        s.HLine(2, 75, 316, 3);
        s.VLine(318, 23, 52, 3);
        s.HLine(3, 76, 317, 0x1D);
        s.VLine(319, 24, 52, 0x1D);

        // [ORIGINAL] Kopfzeile Datei 0x444D9–0x4456B, Text 0x902:0x885 auf Grundlinie 29 in Farbe 0x18 mit Schatten 0: Datum ab
        // x 6, Manager zwischen 108 und 229, Verein zwischen 232 und 313.
        CompetitionWidgets.Centered(s, mini, 6, 0, 29, InfoBarDate(game.DateText), Colors.Yellow, 0, left: true);
        CompetitionWidgets.Centered(s, mini, 108, 229, 29, manager.Name, Colors.Yellow, 0);
        CompetitionWidgets.Centered(s, mini, 232, 313, 29, club.Name, Colors.Yellow, 0);

        // Nachrichtenfeld
        RaisedBox.Draw(s, 6, 35, 107, 74, 1, Colors.PanelFill);
        // Datum und „n.Spieltag“ beziehen sich auf den nächsten Termin (siehe docs/saison.md)
        var next = game.Seasons.UpcomingMatch(team);
        if (SeasonEndInfoBar)
        {
            // [ORIGINAL] Bild pixel_saisonende_ereignisse_spieler1/2: Achsen ohne Kurve und ohne „Vor dem ersten Spieltag.“ –
            // 0x445E0 zeichnet die Achsen immer (Datei 0x4460D–0x44663), die Kurve erst ab zwei Einträgen (DGROUP 0x7A9, Datei
            // 0x4466D), den Text nicht bei Gegner 0xFE (Datei 0x44A0F).
            RankCurve.DrawAxes(s);
        }
        else if (game.National.NationalCoachMenu)
        {
            // [ORIGINAL] B18/A302: Die Tabellenkurve 0x445E0 zeichnet nichts, sobald einer der beiden ein Land ist (Index ≥ DGROUP
            // 0x6AD); die Infoleiste übergibt beim Bundestrainer das Land 52 → leeres Feld, auch ohne Achsen
            // (docs/archiv/analyse/re-abweichungen.md B18, b18_hauptmenue_aufbau.py).
        }
        else if (game.Cups.PlayedMatchDays == 0)
        {
            RankCurve.DrawAxes(s);
            s.Text(mini, 5, 35, "Vor dem ersten Spieltag.", Colors.White);
        }
        else if (game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
        {
            if (game.Seasons.UpcomingLeagueMatchDay is { } md)
                s.TextCentered(mini, 55, 35, $"{md}.Spieltag", Colors.White);
            // Tabellenkurve: (UI/Screens/RankCurve.cs, em.exe 0x445E0)
            RankCurve.Draw(s, Assets, game.RankHistory(team), next?.Opponent.Index is { } o ? game.RankHistory(o) : null);
        }

        // Symbole: Wettbewerb, Heim/Auswärts, bisherige Begegnungen, Kontostand
        // WM-Spiel des Bundestrainers: Weltkugel auch nach der Vereinssaison (Modus 4) und kein Heim-/Auswärtssymbol
        // (Videos bundestrainer_00030, eisbaeren_f24_00039).
        var worldCup = next?.Competition == Competition.WorldCup;
        s.Blit(sheet, worldCup ? SeasonInfo.IconSource(Competition.WorldCup) : SeasonInfo.CompetitionIcon(game, next?.Competition), 111, 35);
        if (next is { } n && !worldCup)
            s.Blit(sheet, n.Home ? new Rect(54, 231, 12, 11) : new Rect(66, 231, 12, 11), 126, 35);
        s.Blit(sheet, new Rect(0, 231, 27, 11), 111, 48);
        s.Blit(sheet, new Rect(27, 231, 27, 11), 111, 61);

        // Gegner und bisherige Begegnungen: (InfoBarTexts.cs, em.exe 0x43E21).
        // [ORIGINAL] Text 0x902:0x885 zwischen x 138 und 230 auf den Grundlinien 42, 55 und 68, Farbe 7 mit Schatten 0
        // (Datei 0x44138–0x44157, 0x4436B–0x4438B, 0x443D6–0x443F5).
        CompetitionWidgets.Centered(s, mini, 138, 230, 42, next?.Opponent.Name ?? InfoBarTexts.NoMatchText(game), Colors.White, 0);
        CompetitionWidgets.Centered(s, mini, 138, 230, 55, InfoBarTexts.MeetingsText(game, next?.Opponent.Index, mini), Colors.White, 0);
        CompetitionWidgets.Centered(s, mini, 138, 230, 68, GameState.FormatMoney(InfoMoney ?? NationalMenu.Money(game)), Colors.White, 0);

        // Warnlampen des Managers am Zug (PV-03; Regeln und Belege in MenuLamps).
        if (!SeasonEndInfoBar)
        {
            var lamps = MenuLamps.Red(game);
            for (var i = 0; i < MenuLamps.Count; i++)
                Widgets.Lamp(s, Assets, MenuLamps.X, MenuLamps.Y(i), red: lamps[i]);
        }

        RaisedBox.Draw(s, 234, 35, 274, 75, 0xFF, 0);
        // [ORIGINAL] Datei 0x44431–0x4445F: Kopf 38 × 38 nach (233 | 34), ohne den dunklen Zellrand aus kb\0.
        var head = Widgets.HeadSource(manager.Head);
        s.Blit(Assets.Image(0), new Rect(head.X + 1, head.Y + 1, HeadSize, HeadSize), HeadPosition.X, HeadPosition.Y);
        RaisedBox.Draw(s, 276, 35, 316, 75, 0xFF, 0);
        Widgets.Logo(s, Assets, club.LogoGraphic, 275, 34);
    }

    /// <summary>
    /// [ORIGINAL] Datum der Infoleiste: 0x43B1F hängt das Jahr ohne Leerzeichen an den Monat, die Zahlenausgabe füllt es auf fünf
    /// Stellen auf (DGROUP 0x374 = 5, Datei 0x43BC1; Füllzeichen unsichtbar, so breit wie „0“). Der Kern trennt mit zwei
    /// Leerzeichen.
    /// </summary>
    internal static string InfoBarDate(string dateText)
    {
        var split = dateText.LastIndexOf("  ", StringComparison.Ordinal);
        return split < 0 ? dateText : dateText[..split] + CompetitionWidgets.FigureSpace + dateText[(split + 2)..];
    }
}
