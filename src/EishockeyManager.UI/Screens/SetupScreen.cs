using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Spielvorbereitung (Hintergrund kb\150). Koordinaten aus Videoaufnahmen des Originals vermessen.
///
/// Links bis zu vier Manager: Kopf → Kopfauswahl, Namensfeld → Name tippen, Logo → Vereinsauswahl.
/// Rechts Spielmodus (Fahne = Liga und DEB-Pokal, Weltkugel = Europapokal und WM), Spiel-Level, Spiel-Dauer, Start-Liga, Start-Stärke,
/// unten Notizblock (nur Bild, <see cref="NotebookArea"/>) und „Los jetzt!“; Laden über die Kopfzeile (<see cref="HeaderLoadHit"/>).
/// <para>
/// Hinzufügen-Modus (Kachel „Neuer“ im laufenden Spiel; Kern <see cref="SeasonModule.AddManager"/>): oben die Manager des
/// Spiels (ohne Wirkung beim Klick), darunter die neuen. [ORIGINAL] em.exe 0x28165 mit DGROUP 0x386 &gt; 0, Aufruf aus dem
/// Hauptmenü Datei 0x45755: Klicks auf die vorhandenen Manager führen nach Datei 0x297D0 zurück in die Schleife
/// (Datei 0x286AD–0x286D7), die rechte Seite nimmt keinen Klick an (Datei 0x286DA–0x286E0), „Los jetzt!“ richtet nur die neuen
/// Manager ein (Datei 0x29B57: Schleife ab dem alten Zähler). Die Regler zeigen die gemeinsamen Werte des Spiels.
/// </para>
/// </summary>
public sealed class SetupScreen : Screen
{
    public const int Background = 150;
    public const int Elements = 1;   // kb\1: Level-Figuren, Lineale, Schriftzüge, Knöpfe
    public const int PickerPanel = 7; // kb\7: beiges Auswahlfenster
    public const int SlotPitch = 51;

    // Manager-Zeilen
    public static Rect HeadArea(int i) => new(3, 38 + i * SlotPitch, 44, 44);
    public static Rect NameArea(int i) => new(47, 38 + i * SlotPitch, 87, 44);
    public static Rect LogoArea(int i) => new(134, 38 + i * SlotPitch, 44, 44);
    public static Rect NameInput(int i) => new(47, 42 + i * SlotPitch, 86, 7);

    // Rechte Seite
    /// <summary>Knopf „Fahne“ (Bit 0) und „Weltkugel“ (Bit 1), gezeichnet aus kb\1 (Quelle x = 113).</summary>
    public static readonly Rect ModeFlag = new(193, 47, 57, 13);
    public static readonly Rect ModeGlobe = new(259, 47, 57, 13);

    /// <summary>
    /// Klickflächen der Modusknöpfe. [ORIGINAL] Datei 0x286F6 ff.: x &gt; 190, 45 &lt; y &lt; 61; links davon bis x &lt; 254
    /// die Fahne, ab 254 die Weltkugel.
    /// </summary>
    public static readonly Rect ModeFlagHit = new(191, 46, 63, 15);
    public static readonly Rect ModeGlobeHit = new(254, 46, 66, 15);
    public static Rect Field(int row) => new(195, 81 + row * 28, 110, 10);
    public static Rect ArrowUp(int row) => new(310, 78 + row * 28, 10, 8);
    public static Rect ArrowDown(int row) => new(310, 87 + row * 28, 10, 8);

    /// <summary>
    /// Klickfläche beider Pfeile eines Reglers. [ORIGINAL] Datei 0x287EA–0x28806: x &gt; 308, 77 &lt; y &lt; 95; darin ab y 87 der untere, bis
    /// 85 der obere, die Zeile 86 dazwischen verstellt nichts, zeigt aber den oberen gedrückt (0x2880B–0x28843).
    /// </summary>
    private static Rect ArrowHit(int row) => new(309, 78 + row * 28, 11, 17);

    /// <summary>
    /// Bild unten links (ohne Klickfläche; siehe <see cref="HeaderLoadHit"/>). [ORIGINAL] Datei 0x284AD–0x284E3, 0x289CF–0x28A23: Quelle kb\1 (113 | 38)
    /// mit Notizblock, wenn die Einstellungen für die Bestenliste zählen (<see cref="GameSetup.CountsForHighscore"/>), sonst (113 | 0), der leere Haken.
    /// </summary>
    public static readonly Rect NotebookArea = new(194, 194, 54, 38);

    /// <summary>
    /// Kopfzeile mit dem Schriftzug: Linksklick lädt einen Spielstand. [ORIGINAL] em.exe Datei 0x28EB7–0x28F54: Ereignis 1 mit
    /// y &lt; 33, jedes x, ruft den Laden-Dialog (0x140:0x61, Datei 0x5C3E3); vorher wird ein offenes Auswahlfenster geschlossen
    /// (Datei 0x28ED2). Nur beim neuen Spiel (Argument der Spielvorbereitung: Spielstart Datei 0x43A61 übergibt 1, Kachel
    /// „Neuer“ Datei 0x45755 übergibt 0). Für das Notizbuch fragt die Klickschleife (Datei 0x286AD–0x297D0) keine Fläche ab.
    /// </summary>
    public static readonly Rect HeaderLoadHit = new(0, 0, 320, 33);
    public static readonly Rect StartButton = new(258, 194, 57, 38);

    // Auswahlfenster
    public const int PickerX = 184;
    public const int PickerY = 32;
    public static Rect HeadCell(int head) => new(193 + head % 3 * 41, 39 + head / 3 * 41, 40, 40);
    public static Rect ClubCell(int k) => new(190 + k % 3 * 40, 41 + k / 3 * 40, 38, 38);
    public static readonly Rect ScrollBar = new(310, 39, 10, 163);
    public const int PickerTextCenter = 252;

    /// <summary>Textbereich der Hinweise unter der Kopfwahl. [ORIGINAL] em.exe Datei 0x28D02/0x28D06.</summary>
    private const int HintX1 = 188, HintX2 = 319;
    public const int ClubsPerPage = 12;
    public static int ClubPages => NewGame.SelectableClubs / ClubsPerPage;

    private enum Mode { Normal, HeadPicker, NameEntry, ClubPicker }

    private readonly GameSetup _setup = new();

    /// <summary>Hinzufügen-Modus: Manager für das laufende Spiel der Session (sonst neues Spiel).</summary>
    private readonly bool _adds;
    private readonly Screen? _back;
    private Mode _mode = Mode.Normal;

    /// <summary>
    /// Zeilen der neuen Manager (0 = erste unter den vorhandenen), null = leer. [ORIGINAL] Jede Zeile steht für sich (Kopf [bp−0x38], Verein
    /// [bp−0x34], Datei 0x28B7F–0x28B90): Eine geleerte Zeile bleibt leer, die übrigen behalten ihren Platz. <see cref="GameSetup.Managers"/>
    /// führt die besetzten von oben nach unten.
    /// </summary>
    private readonly ManagerSetup?[] _rows = new ManagerSetup?[GameSetup.MaxManagers];

    /// <summary>Gewählte Zeile in <see cref="_rows"/>, −1 ohne.</summary>
    private int _selected = -1;

    /// <summary>Name vor der laufenden Eingabe.</summary>
    private string _nameBefore = "";
    private int _clubPage;
    private int _mouseX = -1, _mouseY = -1;
    private int _frame;
    private string? _message;

    /// <summary>Hinweis am unteren Rand oder <c>null</c> (für Tests).</summary>
    public string? Message => _message;

    private (int Row, int Delta)? _pressed;
    private SetupRoll? _roll;
    private string _textAfterRoll = "";

    /// <summary>
    /// Spielstart-Seed, fest ab dem Aufbau des Bildschirms: Er bestimmt die Startmischung der Vereinsauswahl (R-K5,
    /// <see cref="NewGame.StartOrder"/>) und den Spielstart. Die Mischung leitet sich nur daraus ab (kein Zufallszug beim Öffnen).
    /// </summary>
    private readonly int _seed;
    private readonly int[] _places;

    public SetupScreen(ScreenHost host) : base(host)
    {
        _seed = host.Seed ?? OriginalClock.Now(); // time(0) beim Programmstart (Startpfad, OriginalRandom.StartProgram)
        _places = NewGame.StartOrder(_seed);
    }

    /// <summary>
    /// Hinzufügen-Modus: weitere Manager für das laufende Spiel der Session des Hosts (gelesen wird je Aufruf über die Lesesicht);
    /// „Los jetzt!“ kehrt nach
    /// <paramref name="back"/> zurück (Hauptmenü, das sich neu aufbaut; [ORIGINAL] Sprung Datei 0x4576D nach 0x44E6D).
    /// Das Öffnen ändert nichts am Spielstand (AGENTS.md §4).
    /// </summary>
    public SetupScreen(ScreenHost host, Screen back) : base(host)
    {
        _adds = true;
        _back = back;
        _places = host.View.Game.Seasons.ClubRecordOrder().ToArray();
    }

    public GameSetup Setup => _setup;

    /// <summary>Hinzufügen-Modus (Kachel „Neuer“)?</summary>
    public bool AddsToRunningGame => _adds;

    /// <summary>
    /// Laufendes Spiel im Hinzufügen-Modus, sonst null. Je Aufruf aus der Lesesicht aufgelöst (folgt Ersetzen und Rücksprung der
    /// Session), kein über Frames gehaltener Verweis.
    /// </summary>
    private GameState? RunningGame => _adds ? Host.View.Game : null;

    /// <summary>Zahl der Manager, die schon im Spiel sind (Zeilen oben, ohne Wirkung beim Klick).</summary>
    private int Existing => RunningGame?.Managers.Count ?? 0;

    private bool IsClubTaken(int clubIndex, ManagerSetup? except) =>
        _setup.IsClubTaken(clubIndex, except) || RunningGame?.Seasons.IsClubManaged(clubIndex) == true;

    private bool IsHeadTaken(int head) => _setup.IsHeadTaken(head) || RunningGame?.Managers.Any(m => m.Head == head) == true;

    /// <summary>
    /// Modus „nur Weltkugel“ gewählt? Der Spieler trainiert dann nur die Nationalmannschaft und wählt keinen Verein: Das Wappenfeld nimmt keinen
    /// Linksklick an und bleibt leer, „Los jetzt!“ verlangt keinen. [ABWEICHUNG] Das Original verlangt ihn in jedem Modus (Datei 0x29617–0x29693, ohne
    /// Abfrage des Modus). Den Verein, den der Managersatz intern braucht, vergibt der Spielstart (<see cref="NewGame.AssignClubs"/>); der Spieler
    /// sieht ihn nirgends als seinen. Ein vorher gewählter Verein erscheint wieder, sobald die Fahne an ist.
    /// </summary>
    private bool WithoutClub => !_adds && _setup.Mode == GameMode.WorldOnly;

    /// <summary>
    /// Steht in der Zeile ein Manager? Bei „nur Weltkugel“ sieht eine Zeile, in der nur ein Verein steht, leer aus und zählt nicht: Ihr Namensfeld
    /// öffnet keine Eingabe, „Los jetzt!“ übergeht sie. Mit der Fahne ist sie wieder da.
    /// </summary>
    private bool IsManager(ManagerSetup? row) => row is not null && (!WithoutClub || row.Head >= 0 || row.Name.Length > 0);

    private ManagerSetup? Selected => _selected >= 0 ? _rows[_selected] : null;

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        _frame++;
        var text = _textAfterRoll + input.Text;
        _textAfterRoll = "";
        if (_roll is { } roll)
        {
            if (roll.Advance(input))
                return;
            _roll = null;
            input = roll.Release(input);
            _textAfterRoll = roll.TextAfterClick;
        }
        if (_pressed is { } arrow)
        {
            // [ORIGINAL] Datei 0x28892–0x288A6: wartet auf das Loslassen der linken Taste, gleich wo die Maus steht; alles andere verfällt.
            if (input.LeftDown && !input.LeftClick)
                return;
            _pressed = null;
            Step(arrow.Row, arrow.Delta);
            if (_roll is not null)
            {
                _roll.Remember(input);
                return;
            }
        }
        if (input.LeftClick || input.Keys.Count > 0)
            _message = null;

        // [APPROX] Während der Namenseingabe bleibt die Kopfzeile ohne Wirkung (der Klick beendet die Eingabe); die
        // Namenseingabe des Originals ist nicht auf diesen Fall geprüft.
        if (!_adds && _mode != Mode.NameEntry && input.Clicked(HeaderLoadHit))
        {
            LeavePicker();
            Host.Show(new SaveLoad.SaveLoadScreen(Host, this, SaveLoad.SaveLoadMode.Load));
            return;
        }

        switch (_mode)
        {
            case Mode.HeadPicker: UpdateHeadPicker(input); break;
            case Mode.NameEntry: UpdateNameEntry(input, text); break;
            case Mode.ClubPicker: UpdateClubPicker(input); break;
            default: UpdateNormal(input, actions); break;
        }
    }

    private void UpdateNormal(InputState input, GameActions actions)
    {
        // [ABWEICHUNG] Der versteckte Schnellstart entfällt: Im Original beginnt ein Rechtsklick genau auf (318 | 239) sofort ein Spiel mit festem
        // Managernamen, Kopf 0 und dem Verein auf Platz 0 (Datei 0x285ED–0x2869F).
        if (input.Pressed(Key.Escape))
        {
            // [APPROX] Im Hinzufügen-Modus verlässt das Original die Vorbereitung nur über „Los jetzt!“ (ohne neue Manager ohne
            // Wirkung, Datei 0x297CA); Escape führt hier ohne Änderung ins Hauptmenü zurück
            // (Komfort, bleibt).
            Host.Show(_back ?? new TitleScreen(Host));
            return;
        }

        for (var row = Existing; row < GameSetup.MaxManagers; row++)
        {
            // [ORIGINAL] A056, Datei 0x28ACF: bei „nur Weltkugel“ wirkt jeder Klick in die Managerzeilen auf Zeile 0, im Remake nur der Linksklick (ClearRow).
            var i = !_adds ? _setup.ManagerRowFor(row) : row - Existing;
            // [ABWEICHUNG] Ein Klick auf das Namensfeld ändert den Namen, solange der Manager nicht im Spiel ist, auch bei „nur Weltkugel“ in jeder
            // gefüllten Zeile. Im Original öffnet das Feld keine Eingabe (Datei 0x28A8F–0x28A9C, 0x28F5E–0x28FD2): Dort lässt sich ein Tippfehler nur
            // über eine neue Kopfwahl beheben.
            var named = IsManager(_rows[row - Existing]) ? row - Existing : i;
            if (_rows[named] is { } renamed && IsManager(renamed) && input.Clicked(NameArea(row)))
            {
                _selected = named;
                BeginNameEntry(renamed);
                return;
            }
        }
        // [ORIGINAL] Datei 0x28A7E–0x28B95: Kopf- und Wappenfeld reichen bis in die Lücke zur nächsten Zeile (FieldAt). Links öffnet die Auswahl, rechts
        // (Ereignis 3, DGROUP 0x5A16) leert die Zeile, das Namensfeld nicht (DOSBox-Beleg, Handbuch S. 12).
        if (FieldAt(input.MouseX, input.MouseY) is var (fieldRow, crest) && fieldRow >= Existing)
        {
            if (input.RightClick)
            {
                ClearRow(fieldRow - Existing);
                return;
            }
            if (input.LeftClick && !(crest && WithoutClub))
            {
                OpenPicker(_adds ? fieldRow - Existing : _setup.ManagerRowFor(fieldRow), crest ? Mode.ClubPicker : Mode.HeadPicker);
                return;
            }
        }

        if (_adds)
        {
            // [ORIGINAL] Datei 0x286DA–0x286E0: im laufenden Spiel keine Auswertung von Spielmodus, Reglern und Laden.
            if (input.Clicked(StartButton) || input.Pressed(Key.Enter))
                TryAdd(actions);
            return;
        }

        // Spielmodus: Die Fahne bleibt bei mehreren Managern gesperrt (GameSetup).
        if (input.Clicked(ModeFlagHit))
            _setup.ToggleClubCompetitions();
        else if (input.Clicked(ModeGlobeHit))
            _setup.ToggleEuropeAndWorldCup();

        for (var row = 0; row < 4; row++)
        {
            if (input.Clicked(ArrowHit(row)))
                _pressed = (row, Math.Sign(input.MouseY - (86 + row * 28)));
        }

        if (input.Clicked(StartButton) || input.Pressed(Key.Enter))
            TryStart();
    }

    /// <summary>
    /// Regler verstellen: begrenzt, kein Umlauf, „eine Saison“ nur mit Start-Liga Bundesliga (U15-b, siehe
    /// <see cref="GameSetup.Step"/>; [ORIGINAL] Datei 0x2890E–0x2891C).
    /// </summary>
    private void Step(int row, int delta)
    {
        var slider = (SetupSlider)row;
        var before = SetupSliders.Strip(slider, Values(_setup)[row]);
        if (_setup.Step(slider, delta, Selected))
            _roll = new SetupRoll(slider, before, delta);
    }

    private static int[] Values(GameSetup setup) => [setup.Level, (int)setup.Duration, (int)setup.StartLeague, (int)setup.StartStrength];

    /// <summary>
    /// Meldung zur ersten unvollständigen Zeile oder <c>null</c>. [ORIGINAL] Datei 0x29617–0x29693, beim neuen Spiel und bei der Kachel „Neuer“:
    /// Jede Zeile braucht Kopf und Verein oder keins von beiden, eine Zeile ohne Namen keins von beiden; sonst nimmt „Los jetzt!“ den Klick
    /// nicht an (ohne Verein bei „nur Weltkugel“: <see cref="WithoutClub"/>). [REMAKE] Das Remake nennt den Grund, das Original schweigt.
    /// [APPROX] Eine Zeile mit Namen braucht hier sonst immer Kopf und Verein (im Original legte ein Name ohne beides einen Manager ohne Verein an;
    /// der Name folgt aber auf die Kopfwahl).
    /// </summary>
    private string? IncompleteRow()
    {
        for (var i = 0; i < _rows.Length; i++)
        {
            if (_rows[i] is not { } m || !IsManager(m))
                continue;
            var missing = new List<string>();
            if (m.Head < 0)
                missing.Add("Kopf");
            else if (m.Name.Length == 0)
                missing.Add("Name");
            if (m.ClubIndex is null && !WithoutClub)
                missing.Add("Verein");
            if (missing.Count > 0)
                return $"Manager {Existing + i + 1}: {string.Join(" und ", missing)} {(missing.Count == 1 ? "fehlt" : "fehlen")} noch.";
        }
        return null;
    }

    /// <summary>
    /// „Los jetzt!“ im Hinzufügen-Modus. [ORIGINAL] Sind alle Zeilen vollständig (<see cref="IncompleteRow"/>), richtet 0x28165 nur die neuen
    /// Manager ein (Datei 0x29B57) und kehrt ins Hauptmenü zurück, auch ohne neue Manager.
    /// </summary>
    private void TryAdd(GameActions actions)
    {
        if (IncompleteRow() is { } reason)
        {
            _message = reason;
            return;
        }
        var setups = _setup.Managers.Select(m => new ManagerSetup { Name = m.Name, Head = m.Head, ClubIndex = m.ClubIndex }).ToList();
        // [REMAKE] Lehnt der Kern ab, bleibt das Spiel unverändert.
        if (!actions.Seasons.TryAddManagers(setups))
        {
            _message = "Kein weiterer Manager möglich.";
            return;
        }
        Host.Show(_back!);
    }

    private void TryStart()
    {
        var managers = _setup.Managers.Count(IsManager);
        if (managers == 0)
        {
            _message = "Bitte zuerst einen Manager anlegen.";
            return;
        }
        // [ORIGINAL] Datei 0x295DF: Ohne Spielmodus nimmt „Los jetzt!“ keinen Klick an. [REMAKE] Das Remake nennt den Grund, das Original schweigt.
        if (_setup.Mode is not { } mode)
        {
            _message = "Bitte einen Spielmodus wählen.";
            return;
        }
        // [ORIGINAL] A056: Bei „nur Weltkugel“ wirkt jeder Klick auf Zeile 1 (ManagerRowFor, Datei 0x28ACF). Steht der einzige Manager in einer
        // tieferen Zeile, entsteht dort trotzdem ein zweiter. [APPROX] Das Original prüft das beim Start nicht; das Remake startet nicht
        // (GameSetup.CanStart) und nennt den Grund.
        if (mode == GameMode.WorldOnly && managers > 1)
        {
            _message = "Nur ein Manager kann Bundestrainer sein.";
            return;
        }
        if (IncompleteRow() is { } reason)
        {
            _message = reason;
            return;
        }

        if (WithoutClub)
        {
            _setup.Managers.RemoveAll(m => !IsManager(m));
            foreach (var manager in _setup.Managers)
                manager.ClubIndex = null; // vor dem Wechsel des Modus gewählt
        }
        var game = NewGame.Create(Assets.Database, _setup, _seed);
        var session = SessionReplace.Start(Host, game);
        // [ORIGINAL] Im Modus „nur Weltkugel“ läuft nach „Los jetzt!“ zuerst die Tagesfunktion Datei 0x54C9F (Sprung
        // 0x54CEE zum WM-Termin, Ernennung), das Hauptmenü 0x44E22 kommt erst am Tagesende (0x555A3) – DOSBox 06.
        if (game.National.WorldOnly)
            session.Continue();
        // [ORIGINAL] Datei 0x43A8C: die Auslosung der ersten DEB-Pokal-Runde läuft mit Anzeige vor dem Hauptmenü
        Host.Show(Competitions.DebCupDrawFlow.AtSeasonStart(Host, new MainMenuScreen(Host)));
    }

    /// <summary>
    /// Leert eine Zeile. [ABWEICHUNG] Auch bei „nur Weltkugel“ die angeklickte: Das Original leert dort in jeder Zeile die erste (Datei 0x28ACF,
    /// Nachbildung tools/reverse-engineering/abgleich/r36_regeln.py), der Spieler verlöre einen Manager, auf den er nicht geklickt hat.
    /// </summary>
    private void ClearRow(int row)
    {
        if (_rows[row] is not { } manager)
            return;
        _setup.Managers.Remove(manager);
        _rows[row] = null;
    }

    /// <summary>
    /// Öffnet die Kopf- oder Vereinswahl einer Zeile. [ORIGINAL] Datei 0x28A8F–0x28AC4: Das Feld bestimmt das Fenster, auch in einer leeren Zeile:
    /// Wappenfeld Vereinswahl, Kopffeld Kopfwahl; das Namensfeld (x 45 … 136) öffnet keines. Das Kopffeld bleibt bis zur Auswahl leer.
    /// </summary>
    private void OpenPicker(int row, Mode picker)
    {
        _rows[row] ??= _setup.InsertManager(_rows.Take(row).Count(m => m is not null), new ManagerSetup { Head = -1 });
        _selected = row;
        if (picker == Mode.ClubPicker)
            OpenClubPicker();
        else
            _mode = Mode.HeadPicker;
    }

    /// <summary>
    /// Kopf- oder Wappenfeld an einer Stelle oder <c>null</c>, mit und ohne offene Auswahl. [ORIGINAL] Datei 0x28A7E–0x28ACC: 38 &lt; y &lt; 235, x &lt; 45
    /// Kopf, 136 &lt; x &lt; 178 Wappen, Zeile (y − 38) / 51, höchstens 3.
    /// </summary>
    private static (int Row, bool Crest)? FieldAt(int x, int y) =>
        x < 0 || y is <= 38 or >= 235 || x is >= 45 and <= 136 or >= 178 ? null : (Math.Min((y - 38) / SlotPitch, GameSetup.MaxManagers - 1), x > 136);

    /// <summary>
    /// Klicks neben dem offenen Auswahlfenster; <c>true</c>, wenn die Eingabe damit verbraucht ist. [ORIGINAL] Datei 0x28A6D–0x28BC8 und
    /// 0x28F57–0x28FCF: Kopf- und Wappenfelder aller Zeilen bleiben bedienbar, links wechselt direkt zu diesem Feld, rechts leert die Zeile und
    /// schließt das Fenster. Außerdem schließt es jeder andere Rechtsklick und der Linksklick bei 45 &lt; x &lt; 136 ab y 45, gleich in welcher Zeile. Auf den
    /// Zeilen der vorhandenen Manager (Hinzufügen-Modus, y ≤ 37 + 51 · Zahl, x &lt; 191) bleibt der Linksklick ohne Wirkung (0x286AD–0x286D7).
    /// </summary>
    private bool UpdateBesidePicker(InputState input)
    {
        var (x, y) = (input.MouseX, input.MouseY);
        var field = FieldAt(x, y);
        if (input.RightClick)
        {
            LeavePicker();
            if (field is { } cleared && cleared.Row >= Existing)
                ClearRow(cleared.Row - Existing);
            return true;
        }
        if (!input.LeftClick || (Existing > 0 && x < 191 && y < 38 + Existing * SlotPitch))
            return false;
        if (field is var (row, crest))
        {
            if (crest && WithoutClub)
                return true;
            var target = _adds ? row - Existing : _setup.ManagerRowFor(row);
            var picker = crest ? Mode.ClubPicker : Mode.HeadPicker;
            // [ORIGINAL] Datei 0x28B9E → 0x28D59: Dasselbe Feld einer anderen Zeile lässt das Fenster stehen, auch die Seite der Vereinswahl.
            var (same, page) = (_mode == picker, _clubPage);
            LeavePicker();
            OpenPicker(target, picker);
            if (same)
                _clubPage = page;
            return true;
        }
        if (x is <= 45 or >= 136 || y <= 44)
            return false;
        LeavePicker();
        return true;
    }

    private void UpdateHeadPicker(InputState input)
    {
        if (UpdateBesidePicker(input))
            return;
        if (input.Pressed(Key.Escape))
        {
            LeavePicker();
            return;
        }
        for (var h = 0; h < ManagerSetup.HeadCount; h++)
        {
            // [ORIGINAL] Datei 0x2924E–0x2927B: Ein vergebener Kopf nimmt keinen Klick an, auch der eigene nicht.
            if (input.Clicked(HeadCell(h)) && Selected is { } m && !IsHeadTaken(h))
            {
                m.Head = h;
                // [ORIGINAL] Nach jeder Kopfwahl fragt das Spiel den Namen neu (Datei 0x2931A–0x29455); die Eingabe 0x0BAFB beginnt leer.
                BeginNameEntry(m);
                m.Name = "";
                return;
            }
        }
    }

    /// <summary>
    /// Auswahlfenster ohne Wahl schließen. [ORIGINAL] „Los jetzt!“ überspringt Zeilen ohne Namen (Datei 0x296AA–0x296B1): Eine neue Zeile bleibt
    /// ohne Kopf und Verein leer.
    /// </summary>
    private void LeavePicker()
    {
        if (Selected is { Head: < 0, Name.Length: 0, ClubIndex: null } unfinished)
        {
            _setup.Managers.Remove(unfinished);
            _rows[_selected] = null;
        }
        _mode = Mode.Normal;
    }

    private void BeginNameEntry(ManagerSetup m)
    {
        _mode = Mode.NameEntry;
        _nameBefore = m.Name;
    }

    /// <summary>
    /// Namenseingabe. [ORIGINAL] Datei 0x2931A–0x29455: Ein Name braucht mindestens zwei Zeichen. Bei weniger gilt der vorige Name; ist auch
    /// er zu kurz, beginnt die Eingabe neu. Esc verwirft das Getippte (Datei 0x0BBEF–0x0BBFD), danach gilt dieselbe Regel.
    /// </summary>
    private void UpdateNameEntry(InputState input, string text)
    {
        if (Selected is not { } m)
        {
            _mode = Mode.Normal;
            return;
        }
        foreach (var ch in text)
        {
            if (IsAllowed(ch) && Fits(m.Name + Shown(ch)))
                m.Name += Shown(ch);
        }
        if (input.Pressed(Key.Backspace) && m.Name.Length > 0)
            m.Name = m.Name[..^1];
        if (input.Pressed(Key.Escape))
            m.Name = "";
        if (input.Pressed(Key.Enter) || input.Pressed(Key.Escape) || (input.LeftClick && !input.Hover(NameInput(Existing + _selected))))
        {
            if (m.Name.Length < MinNameLength)
                m.Name = _nameBefore;
            if (m.Name.Length >= MinNameLength)
                _mode = Mode.Normal;
        }
    }

    private const int MinNameLength = 2;

    /// <summary>[ORIGINAL] Datei 0x0BE71–0x0BECC: Buchstaben, Ziffern und die Zeichen der Tabelle DGROUP 0x4A45.</summary>
    private static bool IsAllowed(char ch) => char.IsAsciiLetterOrDigit(ch) || " ÄÖÜäöüß.,':_\\".Contains(ch);

    /// <summary>[ORIGINAL] Im Zeichensatz des Spiels steht an der Stelle von „\“ das „Ö“; ein getippter Schrägstrich erscheint so.</summary>
    private static char Shown(char ch) => ch == '\\' ? 'Ö' : ch;

    /// <summary>
    /// Passt der Name ins Feld? [ORIGINAL] Datei 0x0BCAD–0x0BCFC, Aufruf 0x2939D–0x293D1: höchstens 19 Zeichen und zusammen unter 80 Pixel. Gemessen wird
    /// ein Zeichen mehr als getippt; im leeren Feld ist es das Nullbyte, so breit wie ein Leerzeichen (0x0FC04).
    /// </summary>
    private bool Fits(string name) =>
        name.Length <= ManagerSetup.MaxNameLength && Assets.Mini.Measure(name + " ") < MaxNameWidth;

    private const int MaxNameWidth = 80;

    private void OpenClubPicker()
    {
        _mode = Mode.ClubPicker;
        var club = Selected?.ClubIndex;
        _clubPage = club is { } c ? CellOf(c).Page : 0;
    }

    private void UpdateClubPicker(InputState input)
    {
        if (UpdateBesidePicker(input))
            return;
        if (input.Pressed(Key.Escape))
        {
            LeavePicker();
            return;
        }

        var pageDelta = 0;
        if (input.Clicked(ScrollBar))
            pageDelta = input.MouseY < ScrollBar.Y + ScrollBar.H / 2 ? -1 : 1;
        if (input.Wheel != 0)
            pageDelta = input.Wheel > 0 ? -1 : 1;
        if (input.Pressed(Key.PageUp) || input.Pressed(Key.Up))
            pageDelta = -1;
        if (input.Pressed(Key.PageDown) || input.Pressed(Key.Down))
            pageDelta = 1;
        // [ORIGINAL] em.exe Datei 0x28E4B–0x28E64 (R-K5): die Seite blättert zyklisch (−1 von 0 → 3, +1 von 3 → 0).
        _clubPage = (_clubPage + pageDelta + ClubPages) % ClubPages;

        for (var k = 0; k < ClubsPerPage; k++)
        {
            if (!input.Clicked(ClubCell(k)) || Selected is not { } m)
                continue;
            var index = ClubAt(k);
            if (IsClubTaken(index, m))
                return;
            m.ClubIndex = index;
            _mode = Mode.Normal;
            return;
        }
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x28030: Seite p zeigt die Vereinssätze 12 · p … 12 · p + 11 in Satzfolge; der Aufrufer
    /// blättert zyklisch (Datei 0x28E4B). Die Sätze sind beim Öffnen schon gemischt (Ligamischung Datei 0x43A17 vor der
    /// Spielvorbereitung Datei 0x43A61): Seiten 0–2 = Vereine der Liga in der Startmischung, Seite 3 (ohne Liga) in
    /// Datenbankfolge. Belege `oberflaeche_0128`/`_0133` (Seite 0/1 permutiert), `_0136` (Seite 3, Zelle 8 = HEC Bonn = DB 44),
    /// <c>docs/archiv/analyse/re-runde-13.md</c>, R-K5. Zufallsquelle (Näherung) siehe <see cref="NewGame.StartOrder"/>.
    /// </summary>
    private int ClubAt(int cell) => _places[_clubPage * ClubsPerPage + cell];

    /// <summary>Seite und Zelle, in der die Vereinsauswahl den Verein zeigt (für Bildschirmabläufe und Tests).</summary>
    public (int Page, int Cell) CellOf(int clubIndex)
    {
        var place = Array.IndexOf(_places, clubIndex);
        return (place / ClubsPerPage, place % ClubsPerPage);
    }

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(Background), 0, 0);
        DrawManagers(s);

        switch (_mode)
        {
            case Mode.HeadPicker: DrawHeadPicker(s); break;
            case Mode.ClubPicker: DrawClubPicker(s); break;
            default: DrawSettings(s); break;
        }

        if (_mode == Mode.NameEntry)
            DrawNameInput(s);

        if (_message is not null)
        {
            var w = Assets.Mini.Measure(_message) + 12;
            var box = new Rect(Surface.Width / 2 - w / 2, 220, w, 13);
            s.Fill(box, Colors.Black);
            s.Outline(box, Colors.Yellow);
            s.TextCentered(Assets.Mini, Surface.Width / 2, 224, _message, Colors.White);
        }
    }

    private void DrawManagers(Surface s)
    {
        var db = Assets.Database;
        // Hinzufügen-Modus: die Manager des Spiels mit ihrem heutigen Verein (Name und Logo aus dem Spielstand).
        for (var row = 0; row < Existing; row++)
        {
            var game = RunningGame!;
            var m = game.Managers[row];
            var club = game.Clubs[m.ClubIndex];
            var y = 40 + row * SlotPitch;
            Widgets.Head(s, Assets, m.Head, 5, y);
            s.TextCentered(Assets.Mini, 90, y + 4, m.Name, Colors.White);
            s.TextCentered(Assets.Mini, 90, y + 12, club.Name, Colors.White);
            Widgets.Logo(s, Assets, club.LogoGraphic, 138, y + 1);
        }
        for (var i = 0; i < _rows.Length - Existing; i++)
        {
            if (_rows[i] is not { } m)
                continue;
            var y = 40 + (Existing + i) * SlotPitch;
            if (m.Head >= 0)
                Widgets.Head(s, Assets, m.Head, 5, y);
            if (_mode != Mode.NameEntry || i != _selected)
                s.TextCentered(Assets.Mini, 90, y + 4, m.Name, Colors.White);
            if (m.ClubIndex is { } c && !WithoutClub)
            {
                s.TextCentered(Assets.Mini, 90, y + 12, db[c].Name, Colors.White);
                Widgets.Logo(s, Assets, db[c].LogoGraphic, 138, y + 1);
            }
            if (i == _selected && _mode != Mode.Normal)
                DrawRim(s, _mode == Mode.ClubPicker ? 137 : 5, y);
        }
    }

    /// <summary>
    /// Rand um das gewählte Feld auf dessen schwarzem Rahmen (40 × 40 ab <paramref name="x"/> | <paramref name="y"/>): bei der Vereinsauswahl
    /// das Wappen, sonst das Porträt. [ORIGINAL] Datei 0x28111, Aufruf 0x28AEE–0x28B0B: zwei waagerechte Linien x 7–42 (Porträt) bzw. 139–174
    /// (Wappen) bei y 40 und 79 + 51 · Zeile, Farbe 24 (Video <c>speedrun_t1_00057</c>). [ABWEICHUNG] Rundum: Das Original zeichnet links und
    /// rechts nichts; auf Wunsch schließen Seiten und Ecken den Rand.
    /// </summary>
    private static void DrawRim(Surface s, int x, int y)
    {
        const int Last = 39, Inset = 2, Length = 36;
        s.HLine(x + Inset, y, Length, Colors.Yellow);
        s.HLine(x + Inset, y + Last, Length, Colors.Yellow);
        s.VLine(x, y + Inset, Length, Colors.Yellow);
        s.VLine(x + Last, y + Inset, Length, Colors.Yellow);
        foreach (var cornerX in new[] { x + 1, x + Last - 1 })
            foreach (var cornerY in new[] { y + 1, y + Last - 1 })
                s.HLine(cornerX, cornerY, 1, Colors.Yellow);
    }

    private void DrawSettings(Surface s)
    {
        var elements = Assets.Image(Elements);
        // [ORIGINAL] Datei 0x28506/0x28543: Quelle y = 76 + 13 · Bit 0 bzw. 102 + 13 · Bit 1.
        var running = RunningGame;
        var mode = running?.Setup ?? _setup;
        s.Blit(elements, new Rect(113, mode.ClubCompetitions ? 89 : 76, 57, 13), ModeFlag.X, ModeFlag.Y);
        s.Blit(elements, new Rect(113, mode.EuropeAndWorldCup ? 115 : 102, 57, 13), ModeGlobe.X, ModeGlobe.Y);

        // [ORIGINAL] Alle vier Regler sind ein Wert für das ganze Spiel (DGROUP 0x118–0x11B, A054/A518), auch im Hinzufügen-Modus.
        var setup = running?.Setup ?? _setup;
        var values = Values(setup);
        for (var row = 0; row < values.Length; row++)
        {
            var slider = (SetupSlider)row;
            var y = _roll is { } roll && roll.Slider == slider ? roll.SourceY : SetupSliders.Strip(slider, values[row]) * SetupRoll.StripHeight;
            s.Blit(elements, new Rect(0, y, SetupRoll.StripWidth, SetupRoll.StripHeight), Field(row).X, Field(row).Y);
        }

        // [ORIGINAL] Datei 0x28834–0x28888: gedrückter Pfeil aus kb\4 (20 | 87 + 9 · unten), solange die linke Taste unten ist.
        if (_pressed is { } arrow)
        {
            var at = arrow.Delta > 0 ? ArrowDown(arrow.Row) : ArrowUp(arrow.Row);
            s.Blit(Assets.Image(ArrowPair.Image), new Rect(20, arrow.Delta > 0 ? 96 : 87, at.W, at.H), at.X, at.Y);
        }

        s.Blit(elements, new Rect(113, setup.CountsForHighscore ? 38 : 0, 54, 38), NotebookArea.X, NotebookArea.Y);
    }

    private void DrawNameInput(Surface s)
    {
        if (Selected is not { } m)
            return;
        var r = NameInput(Existing + _selected);
        s.Fill(r, 6);
        s.HLine(r.X, r.Y, r.W, 241);
        s.VLine(r.X, r.Y, r.H, 241);
        var x = s.Text(Assets.Mini, r.X + 2, r.Y + 1, m.Name, Colors.White);
        if (_frame / 15 % 2 == 0)
            s.Fill(new Rect(x + 1, r.Y + 1, 2, 5), Colors.White);
    }

    private void DrawHeadPicker(Surface s)
    {
        s.Blit(Assets.Image(PickerPanel), PickerX, PickerY);
        s.Blit(Assets.Image(0), PickerX + 9, PickerY + 7);
        for (var h = 0; h < ManagerSetup.HeadCount; h++)
        {
            if (HeadCell(h).Contains(_mouseX, _mouseY))
                s.Outline(HeadCell(h), Colors.Red);
        }
        // [ORIGINAL] em.exe Datei 0x28CF8–0x28D43: 0x30:0x885 mit x 188 … 319, Grundlinie 214 und 222, Farbe 0, ohne
        // Schatten (Vorlage speedrun_t1_00056).
        CompetitionWidgets.Centered(s, Assets.Mini, HintX1, HintX2, 214, "Suchen Sie sich einen", Colors.Black, null);
        CompetitionWidgets.Centered(s, Assets.Mini, HintX1, HintX2, 222, "passenden Kopf aus.", Colors.Black, null);
    }

    private void DrawClubPicker(Surface s)
    {
        var db = Assets.Database;
        s.Blit(Assets.Image(PickerPanel), PickerX, PickerY);
        string? hover = null;
        for (var k = 0; k < ClubsPerPage; k++)
        {
            var club = db[ClubAt(k)];
            var cell = ClubCell(k);
            Widgets.Logo(s, Assets, club.LogoGraphic, cell.X, cell.Y);
            if (Selected is { } m && IsClubTaken(club.Index, m))
                s.Outline(cell, Colors.Black);
            if (cell.Contains(_mouseX, _mouseY))
            {
                s.Outline(cell, Colors.Red);
                hover = club.Name;
            }
        }
        s.Blit(Assets.Image(4), new Rect(0, 0, 10, 163), ScrollBar.X, ScrollBar.Y);
        hover ??= Selected?.ClubIndex is { } sel ? db[sel].Name : null;
        if (hover is not null)
            s.TextCentered(Assets.Mini, PickerTextCenter, 220, hover, Colors.Black);
    }
}

/// <summary>
/// Anmeldung im Hauptmenü (Manager → Neuer): Spielvorbereitung im Hinzufügen-Modus. [ORIGINAL] Datei 0x4574B–0x4576D
/// (Aufruf 0x28165 mit Argument 0); vorher öffnete die Kachel den Posteingang (A319), der jetzt über die
/// Nachrichtenleiste erreichbar ist.
/// </summary>
internal static class SetupMenuEntries
{
    [MenuEntry("Neuer")]
    private static Screen Open(ScreenHost host, Screen back) => new SetupScreen(host, back);
}
