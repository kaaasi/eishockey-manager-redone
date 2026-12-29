namespace EishockeyManager.Core;

/// <summary>
/// Was die Live-Anzeige in einer Minute tut (Teil A2): Augenzwinkern des Reporters und Pause.
/// </summary>
/// <param name="Wink">Zwinkern 0x130:0x39 vor der Pause.</param>
/// <param name="PauseUnits">Argument n der Pause <c>50h:19Eh</c> (0 = keine Pause).</param>
/// <param name="Ticks">BIOS-Ticks (18,2 Hz) der Pause: n / 3 – das Modell der Bilder je Minute (keine Wanduhr).</param>
public readonly record struct LiveMinute(bool Wink, int PauseUnits, int Ticks);

/// <summary>
/// Ablaufmodell der Live-Anzeige (Teil A2; <c>docs/archiv/analyse/re-livespiel.md</c> §1, §10, §13). Nur
/// Modell: Der Bildschirm fragt je Minute, wie lange er wartet und ob er zwinkert; Zeit vergeht im Spiel weiter nur über
/// <see cref="GameState.Continue"/>.
/// <list type="bullet">
/// <item>[ORIGINAL] Spieltagssicherung: Der Spieltagsablauf 0x36B5D setzt die Lampe DGROUP 0xE19A = 0 und sichert
///   Geschwindigkeit DGROUP 0x262 in 0xE19B und Darstellung DGROUP 0x226 in 0xE19C (Datei 0x36B65–0x36B77); am Ende
///   schreibt er beide zurück (Datei 0x37833–0x3783E) – <see cref="BeginMatchDay"/>, <see cref="EndMatchDay"/>.</item>
/// <item>[ORIGINAL] Lampe „Schnelldurchlauf“ (Eingriffsmenü Datei 0x38DBB–0x38E19): umschalten; an → Geschwindigkeit 70
///   und Darstellung 0 (Torszenen aus), aus → beide aus der Sicherung (<see cref="ToggleLamp"/>).</item>
/// <item>[ORIGINAL] Spielmodus-Optionen mit der Leertaste (Datei 0x37D29–0x37D5B): vorher Sicherung zurück, danach neue
///   Sicherung und Lampe aus (<see cref="BeforeOptions"/>, <see cref="AfterOptions"/>).</item>
/// <item>[ORIGINAL] Je Minute (Datei 0x37C6B–0x37CBD), nur mit Live-Anzeige und Geschwindigkeit &lt; 70: mit lrandom(0, 4) = 0
///   Zwinkern und Pause 30 − g/2, sonst Pause 45 − g/2 (g = Geschwindigkeit, <c>sar</c>). Ab 70 Schnelldurchlauf: kein
///   Zug, keine Pause (<see cref="Minute"/>). DGROUP 0x1DB („Durchlauf ohne Halt“) prüft das Original dort auch; es wird
///   mit einem Klick auf (318 | 239) im Hauptmenü geschrieben (Datei 0x45407–0x45436) und ist hier nicht geführt, weil das Remake den
///   Durchlauf weglässt.</item>
/// <item>[ORIGINAL] Pause <c>50h:19Eh(n)</c> = Datei 0x130EE: n / 3 (Langwort-Division 0x227C) BIOS-Ticks abwarten.</item>
/// <item>[ORIGINAL] Nach Minute 60 bzw. 70 (Drittelende, Datei 0x3855F–0x38587): mit Live-Anzeige und Geschwindigkeit
///   &lt; 70 auf einen Mausklick warten (<see cref="WaitsForClick"/>); nach Minute 20, 40 und 65 nicht.</item>
/// <item>Zwinkerzufall: [ORIGINAL] lrandom (Datei 0xBFD5): x = (16 · x + 0xA7) mod 4 000 000 (Langwort, Zustand DGROUP
///   0xE017/0xE019, Anfangswert 0), Ergebnis x · (b − a + 1) / 4 000 000 + a (<see cref="LRandom"/>). [ORIGINAL] Das Zwinkern
///   teilt sich den Zustand mit der Spielrechnung (lrandom auch in 0x87F7, 0x9F5C, 0xA484, 0x35818): Im Spiel ist
///   <see cref="WinkRandom"/> der lrandom-Strom aus <see cref="GameState.OriginalRandom"/> (<see cref="ForGame"/>); eine live
///   gezeigte Minute zieht also, eine ohne Anzeige nicht, und die Spielwerte danach unterscheiden sich wie im Original.</item>
/// <item>Messwert DOSBox `runde-19` (Sitzung 2, DOSBox 0.74-3, `cycles=fixed 3000`, FILE05, 
///   <c>docs/archiv/analyse/abgleich-dosbox.md</c> §5): Geschwindigkeit 70 (acht Pinguine bzw. Lampe) 15,9 bzw. 20 s für 60 Minuten –
///   reine Rechen- und Zeichenzeit, ≈ 1/3 s je Minute; Geschwindigkeit 0 (ein Pinguin) „eine Sekunde je Minute“ zwischen den
///   Reporter-Meldungen = Pause (Mittel (0,8 · 15 + 0,2 · 10) Ticks ≈ 0,77 s) + Rechenzeit. Das Modell hier enthält nur die
///   Pause; die Rechenzeit setzt der Bildschirm.</item>
/// </list>
/// Darstellungszustand, nicht im Spielstand.
/// </summary>
public sealed class LiveClock
{
    /// <summary>[ORIGINAL] Ab dieser Geschwindigkeit Schnelldurchlauf (Datei 0x37C7A <c>cmp [0x262], 0x46</c>); die Lampe setzt genau sie.</summary>
    public const int FastSpeed = 70;

    /// <summary>[ORIGINAL] Grundpause je Minute (Datei 0x37CAE, 0x2D) bzw. mit Zwinkern (Datei 0x37CA3, 0x1E).</summary>
    public const int PauseBase = 45;

    public const int WinkPauseBase = 30;

    /// <summary>[ORIGINAL] Pause: n / 3 BIOS-Ticks (Datei 0x130F3).</summary>
    public const int UnitsPerTick = 3;

    private readonly GameOptions options;

    public LiveClock(GameOptions options, LRandom? wink = null)
    {
        this.options = options;
        WinkRandom = wink ?? new LRandom();
    }

    /// <summary>
    /// Ablaufmodell der Live-Anzeige eines Spielstands: Zwinkern aus dem gemeinsamen lrandom-Strom (DGROUP 0xE017,
    /// <see cref="OriginalRandom.LRandom"/>). Gezogen wird nur in <see cref="Minute"/> bzw. <see cref="ReporterWinks"/>, also
    /// während eine Minute live gezeigt wird – nicht beim Anlegen.
    /// </summary>
    public static LiveClock ForGame(GameState game) => new(game.Options, game.OriginalRandom.LRandom);

    /// <summary>Lampe „Schnelldurchlauf“ (DGROUP 0xE19A).</summary>
    public bool Lamp { get; private set; }

    /// <summary>Gesicherte Geschwindigkeit (DGROUP 0xE19B).</summary>
    public int SavedSpeed { get; private set; }

    /// <summary>Gesicherte Darstellung (DGROUP 0xE19C).</summary>
    public int SavedLiveMode { get; private set; }

    /// <summary>Generator des Zwinkerns (siehe Klasse).</summary>
    public LRandom WinkRandom { get; }

    /// <summary>Schnelldurchlauf: Geschwindigkeit ≥ 70 (keine Pause, keine Reporter-Meldung, kein Klick am Ende).</summary>
    public bool Fast => options.MatchSpeed >= FastSpeed;

    /// <summary>[ORIGINAL] Datei 0x36B65–0x36B77: Lampe aus, Geschwindigkeit und Darstellung sichern.</summary>
    public void BeginMatchDay()
    {
        Lamp = false;
        Save();
    }

    /// <summary>[ORIGINAL] Datei 0x37833–0x3783E: Geschwindigkeit und Darstellung aus der Sicherung zurück.</summary>
    internal void EndMatchDay() => Restore();

    /// <summary>[ORIGINAL] Datei 0x38DBB–0x38E19: Lampe umschalten; an → 70 und Darstellung 0, aus → Sicherung.</summary>
    internal void ToggleLamp()
    {
        Lamp = !Lamp;
        if (Lamp)
        {
            options.MatchSpeed = FastSpeed;
            options.LiveMode = 0;
        }
        else
        {
            Restore();
        }
    }

    /// <summary>[ORIGINAL] Datei 0x37D29–0x37D34: vor den Spielmodus-Optionen die Sicherung zurückschreiben.</summary>
    internal void BeforeOptions() => Restore();

    /// <summary>[ORIGINAL] Datei 0x37D41–0x37D5B: nach den Optionen neu sichern, Lampe aus.</summary>
    public void AfterOptions()
    {
        Save();
        Lamp = false;
    }

    /// <summary>
    /// Anzeige einer Minute (vor der Rechnung der Minute, Datei 0x37C6B–0x37CBD). Ohne Live-Anzeige
    /// (<paramref name="display"/> = DGROUP 0x5A56 bzw. Argument der Drittelschleife) und im Schnelldurchlauf nichts und
    /// kein Zufallszug.
    /// </summary>
    public LiveMinute Minute(bool display)
    {
        if (!display || Fast)
            return new LiveMinute(false, 0, 0);
        var wink = WinkRandom.Next(0, 4) == 0;
        var units = (wink ? WinkPauseBase : PauseBase) - (options.MatchSpeed >> 1);
        return new LiveMinute(wink, units, units / UnitsPerTick);
    }

    /// <summary>
    /// [ORIGINAL] Zwinkern beim Sprechen einer Reporterzeile bzw. des Kopftexts: <c>lrandom(0, 1)</c> = 0 (0x52430, Datei
    /// 0x52567–0x526DB). [APPROX] Im Original fällt der Zug innerhalb der Minutenrechnung; das Remake zeigt die Meldungen der
    /// Minute nach ihrer Rechnung, der Zug kommt also nach den Zügen dieser Minute.
    /// </summary>
    internal bool ReporterWinks() => WinkRandom.Next(0, 1) == 0;

    /// <summary>[ORIGINAL] Datei 0x3855F–0x38587: nach dem Drittel bis 60 bzw. 70 mit Anzeige und unter 70 auf einen Klick warten.</summary>
    public bool WaitsForClick(int periodEnd, bool display) =>
        display && periodEnd is 60 or 70 && !Fast;

    private void Save()
    {
        SavedSpeed = options.MatchSpeed;
        SavedLiveMode = options.LiveMode;
    }

    private void Restore()
    {
        options.MatchSpeed = SavedSpeed;
        options.LiveMode = SavedLiveMode;
    }
}
