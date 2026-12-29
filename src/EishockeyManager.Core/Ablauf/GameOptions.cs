namespace EishockeyManager.Core;

/// <summary>Zeilen der Meldungsmatrix im Optionsbildschirm 0x2CD1C (Index = Liga · 3 + Zeile).</summary>
public enum ReportKind
{
    /// <summary>Drittelpause (Zeile 0; Index 0, 3, 6).</summary>
    Intermission = 0,

    /// <summary>Ergebnisse (Zeile 1; Index 1, 4, 7 – DGROUP 0x21E/0x221/0x224, vom Spieltagsablauf 0x3702E gelesen).</summary>
    Results = 1,

    /// <summary>Tabelle (Zeile 2; Index 2, 5, 8).</summary>
    Table = 2,
}

/// <summary>
/// Spielstand-Optionen des Originals. [ORIGINAL] Optionsbildschirm Datei 0x2CD1C, Zustand
/// DGROUP 0x21D…0x229 (Index 0–12) und 0x262 (Spielgeschwindigkeit), Anfangswerte aus der Datei (DGROUP 0x21D = Datei
/// 0x16FED): alle 0 außer Index 10 (DEB-Pokal) = 1, Spielgeschwindigkeit 70. Belege und Leser:
/// <c>docs/reverse-engineering.md</c>, „Spielmodus-Optionen 0x2CD1C“ und „Wirkung der Spielstand-Optionen“.
/// <para>
/// Alle Optionen sind <b>Anzeigeschalter</b>: Keine meldet einen Wettbewerb an oder ab, keine ändert den Spielmodus
/// (<see cref="GameSetup.Mode"/>, DGROUP 0xD0B9 wird nur in der Spielvorbereitung geschrieben). Spielwirkung haben nur
/// <see cref="ShowDebCup"/>, <see cref="ShowEuropeanCup"/> und <see cref="ShowWorldCup"/> sowie die Felder „Ergebnisse“
/// der Meldungsmatrix (Index 1/4/7, <see cref="ReportKind.Results"/>) – mittelbar über den Weg der Spiele ohne Managerverein
/// (Pokale, Play-offs und Aufstiegsrunde; <see cref="CupMatchUsesMinuteLoop"/>): Minutenschleife oder schneller Weg, damit
/// auch anderer Zufallsverbrauch.
/// </para>
/// <para>
/// Index 14 (Scrolling) gilt je Manager: <see cref="Manager.Scrolling"/>. [APPROX] Nicht geführt: Index 13 (Hintergrundgrafik, DGROUP 0x22A)
/// – reine Darstellung.
/// </para>
/// </summary>
public sealed class GameOptions
{
    /// <summary>Anzahl der Ligen (Spalten der Meldungsmatrix).</summary>
    public const int LeagueCount = 3;

    /// <summary>Stufen der Live-Darstellung (Index 9: 0, 1, 2).</summary>
    public const int LiveModeCount = 3;

    /// <summary>Live-Darstellung, bei der das Eisfeld das ganze Spiel über an bleibt („Neuer Spielmodus“).</summary>
    public const int PermanentRinkLiveMode = 2;

    /// <summary>[ORIGINAL] Anfangswert der Spielgeschwindigkeit (DGROUP 0x262 = 70).</summary>
    public const int DefaultMatchSpeed = 70;

    /// <summary>[ORIGINAL] Regler 0–80 in Zehnerschritten (<c>(x − 0xBE) / 12 · 10</c>, Datei 0x2CD1C).</summary>
    public const int MaxMatchSpeed = 80;

    /// <summary>
    /// Meldungsmatrix Index 0–8 (DGROUP 0x21D…0x225): Liga · 3 + Zeile <see cref="ReportKind"/>. [ORIGINAL] Schaltertabellen
    /// DGROUP 0x4C06 (x: 222, 222, 222, 252, …) und 0x4BE8 (y: 130, 144, 158, …): Index 0–2 bilden die Spalte „1.Liga“.
    /// </summary>
    public IReadOnlyList<bool> Reports => WritableReports;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Reports"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Reports))]
    internal bool[] WritableReports { get; init; } = new bool[3 * LeagueCount];

    /// <summary>
    /// Index 9 (DGROUP 0x226): Darstellung des Live-Spiels, 0–2; im Optionsbildschirm beschriftet mit „Torszenen“ (Loch,
    /// Pinguin, Pinguin mit rotem Punkt; DOSBox-Bilder 48–51). [ORIGINAL] Bei 2 bleibt das Eisfeld während des ganzen
    /// Spiels an, Eingriffe sind dann nicht möglich (Meldung „Neuer Spielmodus:“, Datei 0x2D4EE). [ORIGINAL] Die Bedeutung
    /// von 0 und 1: 0 = Torszenen aus, ungleich 0 = an (re-livespiel.md §1); die Auswertung gehört zum Live-Ablauf (Folgepaket <c>livespiel</c>).
    /// </summary>
    public int LiveMode { get; internal set; }

    /// <summary>Index 10 (DGROUP 0x227): DEB-Pokal anzeigen. [ORIGINAL] Anfangswert an.</summary>
    public bool ShowDebCup { get; internal set; } = true;

    /// <summary>Index 11 (DGROUP 0x228): Europapokal anzeigen.</summary>
    public bool ShowEuropeanCup { get; internal set; }

    /// <summary>Index 12 (DGROUP 0x229): WM-Spiele anzeigen.</summary>
    public bool ShowWorldCup { get; internal set; }

    /// <summary>
    /// Zusatzeinstellung „Ganzer Tag“: Spielt an einem Tag ein Managerverein,
    /// rechnet der Spieltag <b>alle</b> Paarungen von Pokal, Play-offs und Aufstiegsrunde in der Minutenschleife.
    /// [ORIGINAL] Merker „Managerverein spielt“ je Spieltag (Datei 0x36FEA–0x3700B: DGROUP 0xA729 + m für m = 0…5, dann
    /// <c>cmp [bp-5],0 / jnz 0x37088</c> bei 0x37028, vor den Wettbewerbsprüfungen 0x3702E–0x37085), auch
    /// in der WM-Endrunde (Mitschnitte <c>file80-weltkugel/mitschnitt/tag05</c> und <c>tag06</c>). Vorgabe aus: Das Remake
    /// entscheidet je Paarung (<see cref="CupMatchUsesMinuteLoop"/>); eingeschaltet ändern sich Ergebnisse und Zufallsverbrauch
    /// der Spiele ohne Manager. Kein Schalter des Originals (nicht in der Optionsmatrix 0x2CD1C).
    /// </summary>
    public bool ManagerDayMinuteLoop { get; internal set; }

    /// <summary>Spielgeschwindigkeit (DGROUP 0x262), 0–80 in Zehnerschritten.</summary>
    public int MatchSpeed { get; internal set; } = DefaultMatchSpeed;

    /// <summary>Meldung der Art <paramref name="kind"/> für die Liga <paramref name="league"/> eingeschaltet?</summary>
    public bool ShowsReport(ReportKind kind, League league) => Reports[ReportIndex(kind, league)];

    /// <summary>[ORIGINAL] Index des Matrixfelds: Liga · 3 + Zeile (siehe <see cref="Reports"/>).</summary>
    public static int ReportIndex(ReportKind kind, League league) => (int)league * 3 + (int)kind;

    /// <summary>[ORIGINAL] Klick auf ein Feld der Matrix: <c>xor 1</c> (Datei 0x2D32A ff.).</summary>
    internal void ToggleReport(ReportKind kind, League league) =>
        WritableReports[ReportIndex(kind, league)] ^= true;

    /// <summary>
    /// Meldungsmatrix am Saisonende an die neuen Ligen der Manager anpassen. [ORIGINAL] Fenster „Saisonende“ 0x26F20, Datei 0x27AAD–0x27B41,
    /// nach der Managerschleife: Ein Feld einer Liga ohne Manager geht aus; ein ausgeschaltetes Feld einer Liga mit Manager geht an,
    /// wenn dieselbe Zeile vorher in irgendeiner Liga an war. Die Managerschleife zählt die Manager je Liga (Datei 0x26FD5–0x26FE6); im
    /// Modus „nur Weltkugel“ läuft sie nicht, dann gehen alle Felder aus.
    /// </summary>
    /// <param name="managerLeagues">Liga jedes Managers in der neuen Saison.</param>
    internal void FollowLeagues(IEnumerable<League> managerLeagues)
    {
        var managed = managerLeagues.ToHashSet();
        foreach (var kind in Enum.GetValues<ReportKind>())
        {
            var shown = Enum.GetValues<League>().Any(league => ShowsReport(kind, league));
            foreach (var league in Enum.GetValues<League>())
                WritableReports[ReportIndex(kind, league)] = shown && managed.Contains(league);
        }
    }

    /// <summary>
    /// [ORIGINAL] Klick auf Index 9: <c>inc</c>, bei 3 → 0 (Datei 0x2D32A ff.). Das Original setzt 2 außerdem sofort auf 0
    /// zurück, wenn DGROUP 0x5A56 ≠ 0 – dafür steht <paramref name="permanentRinkBlocked"/> ([ORIGINAL] Bedeutung von 0x5A56
    /// siehe re-livespiel.md §13 A1, Datei 0x54BF7–0x54C23, 0x54C63–0x54C94; 0x36B5D löscht).
    /// </summary>
    internal void NextLiveMode(bool permanentRinkBlocked = false)
    {
        LiveMode = (LiveMode + 1) % LiveModeCount;
        if (LiveMode == PermanentRinkLiveMode && permanentRinkBlocked)
            LiveMode = 0;
    }

    /// <summary>Anzeigeschalter des Pokals; für Liga, Play-offs und Aufstiegsrunde <c>null</c> (kein Schalter).</summary>
    public bool? ShowsCup(MatchCompetition competition) => competition switch
    {
        MatchCompetition.DebCup => ShowDebCup,
        MatchCompetition.EuropeanCup => ShowEuropeanCup,
        MatchCompetition.WorldCup => ShowWorldCup,
        _ => null,
    };

    /// <summary>
    /// Weg eines Spiels <b>ohne</b> Managerverein im Spieltagsablauf: [ORIGINAL] Datei 0x3702E–0x37085 – Pokale bei
    /// eingeschaltetem Anzeigeschalter (Wettbewerbscode DGROUP 0xD0C2 6 → 0x227, 3/5 → 0x228, 8 → 0x229), Play-offs und
    /// Aufstiegsrunde (Code 1, 0x37058) bei eingeschaltetem Feld „Ergebnisse“ einer Liga der Meldungsmatrix (0x21E/0x221/0x224)
    /// die Minutenschleife mit Anzeige (0x37088), sonst der schnelle Weg 0x3731F. Die WM-Endrunde (Code 10) prüft keinen
    /// Schalter (immer schnell, Aufrufer). Liga: ohne Bedeutung (<c>false</c>; die Liga rechnet immer Minute für Minute).
    /// <para>
    /// Aufrufer: <c>MatchEngine.PlayWithEvents</c> (<c>MatchEngine.Live.cs</c>); der Schalter wirkt auch in den
    /// Play-offs.
    /// </para>
    /// </summary>
    public bool CupMatchUsesMinuteLoop(MatchCompetition competition) => competition switch
    {
        MatchCompetition.Playoff or MatchCompetition.Relegation =>
            Enum.GetValues<League>().Any(league => ShowsReport(ReportKind.Results, league)),
        _ => ShowsCup(competition) ?? false,
    };

    /// <summary>Spielgeschwindigkeit setzen, auf 0–80 in Zehnerschritten gerundet.</summary>
    internal void SetMatchSpeed(int speed) => MatchSpeed = Math.Clamp(speed / 10 * 10, 0, MaxMatchSpeed);
}

/// <summary>Spielstand – Zugriff auf die Spielstand-Optionen.</summary>
public sealed partial class GameState
{
    /// <summary>Spielstand-Optionen (Optionsbildschirm 0x2CD1C), gespeichert mit der Spielvorbereitung.</summary>
    public GameOptions Options => Setup.Options;
}

public sealed partial class Manager
{
    /// <summary>
    /// Option „Scrolling“ (Optionsbildschirm Index 14): Werte in Taktik und Bandenwerbung rollen; aus stehen sie sofort da.
    /// [ORIGINAL] DGROUP 0x120 + Manager, Anfangswert 1 (Datei 0x16EF0). Leser sind nur der Optionsbildschirm (0x2D014, 0x2D42C), die
    /// Bandenwerbung (0x2AA0F, 0x2AE6F) und die Taktik (0x48C30); die Regler der Spielvorbereitung rollen immer (0x2894A).
    /// </summary>
    public bool Scrolling { get; private set; } = true;

    /// <summary>[ORIGINAL] Klick auf Index 14: <c>xor 1</c> beim Manager am Zug (Datei 0x2D3D0).</summary>
    internal void ToggleScrolling() => Scrolling = !Scrolling;

    internal void SetScrolling(bool value) => Scrolling = value;
}
