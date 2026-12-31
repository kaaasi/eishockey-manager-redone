namespace EishockeyManager.Core;

/// <summary>Spielklassen in der Reihenfolge des Originals (Index = Zeile in kb\1).</summary>
public enum League
{
    Bundesliga = 0,
    ZweiteLiga = 1,
    Oberliga = 2,
}

/// <summary>Start-Stärke: aus welchem Drittel der Liga ein zufälliger Verein gewählt wird.</summary>
public enum StartStrength
{
    OberesDrittel = 0,
    Mittelfeld = 1,
    Abstiegskampf = 2,
}

/// <summary>Spieldauer (Index = Lineal in kb\1).</summary>
public enum GameDuration
{
    EineSaison = 0,
    DreiSaisons = 1,
    FuenfSaisons = 2,
    Unbegrenzt = 3,
}

/// <summary>Einstellungen eines Managers in der Spielvorbereitung.</summary>
public sealed class ManagerSetup
{
    /// <summary>[ORIGINAL] Höchstens 19 Zeichen (Argument 0x13 der Namenseingabe, Datei 0x293AA); dazu die Breite, siehe <c>SetupScreen</c>.</summary>
    public const int MaxNameLength = 19;
    public const int HeadCount = 12;
    /// <summary>
    /// Spiel-Level 0–5. [ORIGINAL] Höchstwert DGROUP 0x11C = 5, sechs Level-Figuren in kb\1 (Streifen 0–5).
    /// </summary>
    public const int LevelCount = 6;

    public string Name { get; set; } = "";

    /// <summary>Managerkopf 0–11 (kb\0, 3 Spalten × 4 Reihen), −1 = noch nicht gewählt.</summary>
    public int Head { get; set; }

    /// <summary>Gewählter Verein (Datenbankindex 0–47) oder null = zufällig nach Liga und Stärke.</summary>
    public int? ClubIndex { get; set; }

    /// <summary>
    /// Spiel-Level 0–5, Vorgabe 3 ([ORIGINAL] DGROUP 0x118). Das Spiel rechnet mit „5 − Level“ (DGROUP 0xED8),
    /// Level 5 heißt z. B. Training immer frei. [ORIGINAL] Ein Wert für alle Manager (DGROUP 0x118, em.exe Datei
    /// 0x2890A <c>add [bx+0x118], al</c>, Datei 0x2988D–0x29893 <c>0xED8 = 5 − [0x118]</c>; A054): Die Spielvorbereitung setzt
    /// ihn über <see cref="GameSetup.Level"/> für alle gleich. Je Manager geführt bleibt er wie <see cref="StartLeague"/> für
    /// Spielstände und Tests, die Manager einzeln anlegen (dort gilt der eingetragene Wert).
    /// </summary>
    public int Level { get; set; } = 3;

    /// <summary>
    /// Start-Liga. [ORIGINAL] Ein Wert für alle Manager (DGROUP 0x11A); die Spielvorbereitung setzt ihn
    /// über <see cref="GameSetup.StartLeague"/> für alle gleich. Je Manager geführt bleibt er für ältere Spielstände
    /// und Tests, die Manager einzeln anlegen. Der Spielstart liest ihn je Manager (Tausch in die Start-Liga U15-a,
    /// <c>NewGame.PlaceInStartLeague</c>; Zufallsverein; Kadergröße) – bei gleichem Wert für alle wie im Original.
    /// </summary>
    public League StartLeague { get; set; } = League.Bundesliga;

    /// <summary>
    /// Start-Stärke. [ORIGINAL] Ein Wert für alle Manager (DGROUP 0x11B, A518); gesetzt über
    /// <see cref="GameSetup.StartStrength"/>, je Manager geführt wie <see cref="StartLeague"/>.
    /// </summary>
    public StartStrength StartStrength { get; set; } = StartStrength.Mittelfeld;
}

/// <summary>Die vier Regler rechts in der Spielvorbereitung, in der Reihenfolge der Setup-Werte DGROUP 0x118–0x11B.</summary>
public enum SetupSlider
{
    Level = 0,
    Duration = 1,
    StartLeague = 2,
    StartStrength = 3,
}

/// <summary>
/// Verhalten der Regler wie im Original. [ORIGINAL] Overlay „Spielstart“ ab Datei 0x2890A in em.exe:
/// Wert ± 1, unter 0 → 0, über dem Höchstwert (DGROUP 0x11C ff.: 5, 3, 2, 2) → Höchstwert. Kein Umlauf.
/// </summary>
public static class SetupSliders
{
    private static readonly int[] Maxima = [5, 3, 2, 2];
    private static readonly int[] FirstStrips = [0, 6, 10, 13];

    /// <summary>Höchstwert des Reglers. [ORIGINAL] DGROUP 0x11C.</summary>
    public static int Maximum(SetupSlider slider) => Maxima[(int)slider];

    /// <summary>
    /// Einen Schritt verstellen, an beiden Enden begrenzt. Die Sperre „eine Saison nur mit Bundesliga“ prüft
    /// <see cref="GameSetup.Step"/>.
    /// </summary>
    public static int Step(SetupSlider slider, int value, int delta) => Math.Clamp(value + delta, 0, Maximum(slider));

    /// <summary>
    /// Streifen (je 10 Pixel hoch) in kb\1 für den Wert. [ORIGINAL] Wert + Tabelle DGROUP 0x4B3E (0, 6, 10, 13),
    /// gezeichnet bei (195 | 81 + 28 · Zeile).
    /// </summary>
    public static int Strip(SetupSlider slider, int value) => FirstStrips[(int)slider] + value;
}

/// <summary>Alle Angaben der Spielvorbereitung (Bildschirm kb\150).</summary>
public sealed class GameSetup
{
    public const int MaxManagers = 4;

    public List<ManagerSetup> Managers { get; } = [];

    /// <summary>
    /// Spielmodus links, deutsche Fahne (Bit 0): Vereinssaison mit Liga, DEB-Pokal und Europapokal.
    /// [ORIGINAL] Datei 0x28717 ff., Vorgabe an (Datei 0x28191). Umschalten über <see cref="ToggleClubCompetitions"/>.
    /// </summary>
    public bool ClubCompetitions { get; private set; } = true;

    /// <summary>
    /// Spielmodus rechts, Weltkugel (Bit 1): WM (den Europapokal gibt es in jedem Modus mit Vereinssaison). [ORIGINAL] Datei 0x28741 ff., Vorgabe an.
    /// Umschalten in der Spielvorbereitung über <see cref="ToggleEuropeAndWorldCup"/>.
    /// </summary>
    public bool EuropeAndWorldCup { get; set; } = true;

    /// <summary>
    /// [REMAKE] Kein Schalter des Originals (das Remake deutete den linken Knopf früher so): DEB-Pokal in einem
    /// Modus mit Vereinssaison abschalten. Die Spielvorbereitung setzt ihn nicht; er dient Tests, die ohne Pokal rechnen.
    /// </summary>
    public bool DebCup { get; set; } = true;

    public GameDuration Duration { get; set; } = GameDuration.Unbegrenzt;

    /// <summary>
    /// Start-Liga, ein Wert für alle Manager. [ORIGINAL] DGROUP 0x11A (Regler 2 der Spielvorbereitung, Setup-Werte
    /// 0x118–0x11B; README FILE09 „Start-Liga gilt für alle Manager“). Das Remake führt
    /// den Wert weiter in <see cref="ManagerSetup.StartLeague"/> (Spielstände, Tests); gelesen wird der Wert von
    /// Manager 0, das Setzen gilt für alle. Ohne Manager gilt der in <see cref="GameSetup"/> selbst geführte Wert
    /// ([ORIGINAL] Vorgabe 0 = Bundesliga; einstellbar vor dem ersten Manager); <see cref="AddManager"/>
    /// übernimmt ihn.
    /// </summary>
    public League StartLeague
    {
        get => Managers.Count > 0 ? Managers[0].StartLeague : _startLeague;
        set
        {
            _startLeague = value;
            foreach (var m in Managers)
                m.StartLeague = value;
        }
    }

    private League _startLeague = League.Bundesliga;

    /// <summary>
    /// Spiel-Level, ein Wert für alle Manager. [ORIGINAL] DGROUP 0x118 (Regler 0, Vorgabe 3; em.exe Datei 0x2890A, A054/A518).
    /// Gelesen wird der Wert von Manager 0, das Setzen gilt für alle; ohne Manager gilt der hier geführte Wert, den
    /// <see cref="AddManager"/> übernimmt (wie <see cref="StartLeague"/>).
    /// </summary>
    public int Level
    {
        get => Managers.Count > 0 ? Managers[0].Level : _level;
        set
        {
            _level = value;
            foreach (var m in Managers)
                m.Level = value;
        }
    }

    private int _level = 3;

    /// <summary>
    /// Start-Stärke, ein Wert für alle Manager. [ORIGINAL] DGROUP 0x11B (Regler 3, Vorgabe 1 = Mittelfeld; A518). Lesen und
    /// Setzen wie <see cref="Level"/>.
    /// </summary>
    public StartStrength StartStrength
    {
        get => Managers.Count > 0 ? Managers[0].StartStrength : _startStrength;
        set
        {
            _startStrength = value;
            foreach (var m in Managers)
                m.StartStrength = value;
        }
    }

    private StartStrength _startStrength = StartStrength.Mittelfeld;

    /// <summary>
    /// Spielstand-Optionen des Originals (Optionsbildschirm 0x2CD1C). Gehören zum Spielstand; die
    /// Anfangswerte stammen aus em.exe (<see cref="GameOptions"/>).
    /// </summary>
    public GameOptions Options { get; init; } = new();

    /// <summary>Knopfbits wie im Original: Bit 0 Fahne, Bit 1 Weltkugel.</summary>
    public int ModeBits => (ClubCompetitions ? 1 : 0) | (EuropeAndWorldCup ? 2 : 0);

    /// <summary>Spielmodus (DGROUP 0xD0B9) oder null, wenn kein Knopf gedrückt ist.</summary>
    public GameMode? Mode => GameModes.FromBits(ModeBits);

    /// <summary>
    /// Zählen diese Einstellungen für die Bestenliste (auch ohne Manager)? [ORIGINAL] Bedingung der Spielvorbereitung Datei 0x2899D–0x289CC:
    /// „nur Weltkugel“ immer; mit Fahne ab Level 3 bei Start-Stärke Mittelfeld oder bei „eine Saison“ in der Bundesliga. Danach wählt sie das
    /// Bild unten links und den Schlüssel DGROUP 0x256 (<c>HighscoreRules.Key</c>).
    /// </summary>
    public bool CountsForHighscore =>
        Mode == GameMode.WorldOnly
        || ClubCompetitions && Level > 2
            && (StartStrength == StartStrength.Mittelfeld || Duration == GameDuration.EineSaison && StartLeague == League.Bundesliga);

    /// <summary>
    /// Linker Knopf (Fahne). [ORIGINAL] Datei 0x28717 ff.: Bei mehr als einem Manager mit Namen bleibt der Klick
    /// wirkungslos – nur ein einzelner Manager kann „nur Weltkugel“ wählen (Bundestrainer ist Manager 0).
    /// </summary>
    public bool ToggleClubCompetitions()
    {
        if (Managers.Count(m => m.Name.Length > 0) > 1)
            return false;
        ClubCompetitions = !ClubCompetitions;
        return true;
    }

    /// <summary>Rechter Knopf (Weltkugel). [ORIGINAL] Datei 0x28741 ff.: ohne Bedingung.</summary>
    public bool ToggleEuropeAndWorldCup()
    {
        EuropeAndWorldCup = !EuropeAndWorldCup;
        return true;
    }

    /// <summary>
    /// Managerzeile, auf die ein Klick in Zeile <paramref name="row"/> wirkt. [ORIGINAL] A056, em.exe Datei 0x28AA9–0x28ADB:
    /// Zeile = (y − 0x26) / 0x33, höchstens 3; bei Spielmodus „nur Weltkugel“ (Knopfbits <c>[bp−0x57]</c> = 2) immer 0.
    /// Bilder <c>file29_1</c>/<c>file29_2</c> (Aufnahme runde-13, <c>docs/archiv/analyse/re-runde-14.md</c>).
    /// </summary>
    public int ManagerRowFor(int row) => Mode == GameMode.WorldOnly ? 0 : Math.Clamp(row, 0, MaxManagers - 1);

    /// <summary>
    /// „Los jetzt!“ ist möglich: alle Manager benannt, ein Spielmodus gewählt ([ORIGINAL] Datei 0x295DF: ohne Knopf
    /// kein Start). „nur Weltkugel“ nur mit genau einem Manager: [ORIGINAL] A056, Datei 0x28ACF – bei „nur Weltkugel“
    /// führt jeder Klick in die Managerzeilen auf Zeile 0 (<see cref="ManagerRowFor"/>), ein zweiter Manager entsteht also
    /// nicht; umgekehrt sperrt ein zweiter benannter Manager die Fahne (Datei 0x28717). Die Bedingung hier ist nur
    /// Absicherung (z. B. zweiter, noch unbenannter Manager vor dem Abschalten der Fahne); [REMAKE] das Original prüft beim
    /// Start nicht und zeigt keine Meldung.
    /// </summary>
    public bool CanStart => Managers.Count > 0 && Managers.All(m => m.Name.Length > 0) && Mode is { } mode
        && (mode != GameMode.WorldOnly || Managers.Count == 1);

    /// <summary>
    /// Einen Regler der Spielvorbereitung um <paramref name="delta"/> verstellen (U15-b).
    /// [ORIGINAL] em.exe Datei 0x2890A <c>add [bx+0x118], al</c>, danach Datei 0x2890E–0x2891C: Ist die Dauer
    /// (DGROUP 0x119) „eine Saison“ und die Start-Liga (DGROUP 0x11A) nicht die Bundesliga, wird der Schritt
    /// zurückgenommen – ohne Meldung, ohne Ersatz-Umstellen (Sprung über das Neuzeichnen nach Datei 0x2899D). Die Prüfung
    /// läuft vor der Begrenzung (Datei 0x28925–0x28944, <see cref="SetupSliders.Step"/>) und nach jedem der vier Regler.
    /// Folge: Mit „eine Saison“ bleibt die Start-Liga auf Bundesliga stehen, mit 2. Liga oder Oberliga bleibt die Dauer
    /// auf „drei Saisons“. Belege <c>file28_3</c>–<c>file28_5</c> (<c>docs/archiv/analyse/re-runde-13.md</c>, U15-b).
    /// [ORIGINAL] Alle vier Regler sind ein Wert für alle Manager (DGROUP 0x118–0x11B, derselbe Befehl Datei 0x2890A für jeden
    /// Regler; A054, A518): Der Schritt gilt unabhängig vom gewählten Manager für alle, auch ohne Manager.
    /// <paramref name="manager"/> bleibt für die Aufrufer der Spielvorbereitung und wird nicht ausgewertet.
    /// </summary>
    /// <returns>true, wenn sich ein Wert geändert hat.</returns>
    public bool Step(SetupSlider slider, int delta, ManagerSetup? manager)
    {
        _ = manager;
        var value = slider switch
        {
            SetupSlider.Level => Level,
            SetupSlider.Duration => (int)Duration,
            SetupSlider.StartLeague => (int)StartLeague,
            _ => (int)StartStrength,
        };
        var duration = slider == SetupSlider.Duration ? value + delta : (int)Duration;
        var league = slider == SetupSlider.StartLeague ? value + delta : (int)StartLeague;
        if (duration == (int)GameDuration.EineSaison && league != (int)League.Bundesliga)
            return false;
        var next = SetupSliders.Step(slider, value, delta);
        if (next == value)
            return false;
        switch (slider)
        {
            case SetupSlider.Level: Level = next; break;
            case SetupSlider.Duration: Duration = (GameDuration)next; break;
            case SetupSlider.StartLeague: StartLeague = (League)next; break;
            default: StartStrength = (StartStrength)next; break;
        }
        return true;
    }

    /// <summary>
    /// Einen Manager anlegen; er übernimmt die eingestellten <see cref="Level"/>, <see cref="StartLeague"/> und
    /// <see cref="StartStrength"/> ([ORIGINAL] ein Wert für alle, DGROUP 0x118/0x11A/0x11B; A054/A518).
    /// Die Spielvorbereitung legt Manager nur hierüber an. Direktes <c>Managers.Add</c> (Tests, Aufbauten im Code) behält die
    /// Werte des <see cref="ManagerSetup"/>.
    /// </summary>
    public ManagerSetup AddManager(ManagerSetup m)
    {
        return InsertManager(Managers.Count, m);
    }

    /// <summary>
    /// Wie <see cref="AddManager"/>, an der Stelle <paramref name="index"/>: Der Manager steht vor denen der tieferen Zeilen der
    /// Spielvorbereitung ([ORIGINAL] „Los jetzt!“ zählt die Zeilen von oben und überspringt leere, Datei 0x2969B–0x297C7).
    /// </summary>
    public ManagerSetup InsertManager(int index, ManagerSetup m)
    {
        m.Level = Level;
        m.StartLeague = StartLeague;
        m.StartStrength = StartStrength;
        Managers.Insert(index, m);
        return m;
    }

    /// <summary>Kopf, den schon ein Manager gewählt hat? [ORIGINAL] Datei 0x2924E–0x2927B: auch der eigene zählt.</summary>
    public bool IsHeadTaken(int head) => Managers.Any(m => m.Head == head);

    /// <summary>Verein, der bereits von einem anderen Manager gewählt wurde?</summary>
    public bool IsClubTaken(int clubIndex, ManagerSetup? except = null) =>
        Managers.Any(m => m != except && m.ClubIndex == clubIndex);
}
