namespace EishockeyManager.Core;

/// <summary>Zeilen der Serien im Bildschirm „Totale“ (Texte DGROUP 0xADC, Einträge 1–7).</summary>
public enum SeriesKind
{
    Won = 0,
    Lost = 1,
    Drawn = 2,
    NotWon = 3,
    NotLost = 4,
    CleanSheet = 5,
    NoGoal = 6,
}

/// <summary>Spalten der Serien und der Torquoten: G(esamt), H(eim), A(uswärts).</summary>
public enum SeriesColumn
{
    Total = 0,
    Home = 1,
    Away = 2,
}

/// <summary>
/// Serien eines Vereins und Rekordserien eines Managers. [ORIGINAL] je 21 Byte, Zeile
/// <see cref="SeriesKind"/> · 3 + Spalte <see cref="SeriesColumn"/>: laufende Serien des Vereins DGROUP 0xB57B + 0x15 ·
/// Verein, Rekorde des Managers DGROUP 0xBABB + 0x15 · Manager (Anzeige Datei 0x2D8A3 bzw. 0x2D95A mit Basis − 3).
/// </summary>
public static class Series
{
    /// <summary>Werte je Satz (7 Zeilen × 3 Spalten).</summary>
    public const int Count = 21;

    public static int Index(SeriesKind kind, SeriesColumn column) => 3 * (int)kind + (int)column;

    /// <summary>
    /// Ein Ligaergebnis in die laufenden Serien eines Vereins eintragen. [ORIGINAL] Datei 0x50443–0x50AB4 (Teil der
    /// Tabelleneintragung 0x50283, nur bei Wettbewerbscode DGROUP 0xD0C2 = 7 bzw. 8): je Verein Spalte Gesamt und die
    /// eigene Spalte (Heim bzw. Auswärts); Sieg → GEWONNEN und NICHT VERLOREN + 1, VERLOREN, UNENTSCHIEDEN und NICHT
    /// GEWONNEN 0; Niederlage → VERLOREN und NICHT GEWONNEN + 1, die übrigen 0; Unentschieden → UNENTSCHIEDEN, NICHT
    /// GEWONNEN und NICHT VERLOREN + 1, GEWONNEN und VERLOREN 0; kein Gegentor → OHNE GEGENTOR + 1 sonst 0; kein eigenes
    /// Tor → OHNE TORERFOLG + 1 sonst 0. Bytes: + 1 läuft wie im Original bei 255 auf 0.
    /// </summary>
    internal static void Enter(int[] series, int goalsFor, int goalsAgainst, bool home)
    {
        var side = home ? SeriesColumn.Home : SeriesColumn.Away;
        foreach (var column in new[] { SeriesColumn.Total, side })
        {
            Set(series, SeriesKind.Won, column, goalsFor > goalsAgainst);
            Set(series, SeriesKind.Lost, column, goalsFor < goalsAgainst);
            Set(series, SeriesKind.Drawn, column, goalsFor == goalsAgainst);
            Set(series, SeriesKind.NotWon, column, goalsFor <= goalsAgainst);
            Set(series, SeriesKind.NotLost, column, goalsFor >= goalsAgainst);
            Set(series, SeriesKind.CleanSheet, column, goalsAgainst == 0);
            Set(series, SeriesKind.NoGoal, column, goalsFor == 0);
        }
    }

    private static void Set(int[] series, SeriesKind kind, SeriesColumn column, bool continues)
    {
        var i = Index(kind, column);
        series[i] = continues ? (series[i] + 1) & 0xFF : 0;
    }

    /// <summary>
    /// Rekorde fortschreiben: je Wert das Maximum aus Rekord und laufender Serie. [ORIGINAL] Datei 0x50CDB–0x50D65
    /// (Ende von 0x50B45, nach den Paarungen eines Ligaspieltags): für alle Manager 0 … [0x386] − 1 mit dem Verein aus
    /// Managerfeld 0x966F; übernommen wird nur ein echt größerer Wert.
    /// </summary>
    internal static void UpdateRecords(int[] records, int[] current)
    {
        for (var i = 0; i < Count; i++)
            if (records[i] < current[i])
                records[i] = current[i];
    }
}

/// <summary>Zähler der Über-/Unterzahl je Manager (Reihenfolge der Managerfelder 0x97D2 ff.).</summary>
public enum PowerPlayCounter
{
    /// <summary>TORE IN ÜBERZAHL (0x97D2).</summary>
    GoalsInPowerPlay = 0,

    /// <summary>GEGENTORE IN ÜBERZAHL (0x97D4).</summary>
    GoalsAgainstInPowerPlay = 1,

    /// <summary>TORE IN UNTERZAHL (0x97D6).</summary>
    GoalsShortHanded = 2,

    /// <summary>GEGENTORE IN UNTERZAHL (0x97D8).</summary>
    GoalsAgainstShortHanded = 3,

    /// <summary>Zahl der Überzahlspiele (0x97DA), Teiler von „ÜBERZAHL ERFOLG“.</summary>
    PowerPlays = 4,

    /// <summary>Zahl der Unterzahlspiele (0x97DC), Teiler von „UNTERZAHL ERFOLG“.</summary>
    ShortHanded = 5,
}

/// <summary>
/// Über- und Unterzahl der Managervereine. Gezählt wird in der Minutenrechnung
/// (<see cref="OriginalMinutes.GoalScored"/>, <see cref="OriginalMinutes.Penalty"/>);
/// hier stehen die Regeln, der Zustand, der Saisonwechsel und die Anzeige.
/// <list type="bullet">
/// <item>[ORIGINAL] Tore (Datei 0xAA2C–0xAAEF in der Abschlussfunktion 0xA484, nach einem Treffer): Feldspieler Heim
///   [bp−0x11] gegen Gast [bp−0x12]; für den Heimmanager bei Heim &gt; Gast Zähler k = Seite des Schützen (0 Heim,
///   1 Gast), bei Heim &lt; Gast k = 2 + Seite; für den Gastmanager bei Heim &lt; Gast k = 1 − Seite, bei Heim &gt; Gast
///   k = 3 − Seite (<see cref="Goal"/>).</item>
/// <item>[ORIGINAL] Beginn einer Überzahl (Strafwurf 0x35818, Datei 0x35A84–0x35B18): Ist nach der Strafe der Abstand
///   der Feldspieler |eigene − gegnerische| = 1 (0x120:0x61), zählt der Gegnermanager k = 4 und der eigene Manager k = 5;
///   fällt die Strafe im 1/4-Folgewurf für den Gegner nicht an, wird der zuletzt gezählte Wert zurückgenommen
///   (0x35C7B–0x35CB2). Beendet ein Tor bei gleicher Zahl Feldspieler eine Strafe der verteidigenden Mannschaft und steht
///   diese danach in Überzahl (0xA8F9–0xA9A2), zählt ihr Manager k = 4 und der des Schützen k = 5.</item>
/// <item>[ORIGINAL] Saisonwechsel 0x5588E–0x558B2: alle sechs Zähler je Manager auf 0.</item>
/// <item>[ORIGINAL] Anzeige 0x2D9D9–0x2DB22: Werte k = 0 … 3; „ÜBERZAHL ERFOLG“ = k0 · 100 / k4 (ohne Überzahl 0 %),
///   „UNTERZAHL ERFOLG“ = 100 − k3 · 100 / k5 (ohne Unterzahl 100 %), beide auf 0 … 100 begrenzt.</item>
/// </list>
/// </summary>
public static class PowerPlay
{
    /// <summary>Zähler je Manager.</summary>
    public const int Count = 6;

    /// <summary>
    /// Zähler zu einem Tor aus Sicht eines Managers. <paramref name="managerHome"/>: der Manager spielt Heim;
    /// <paramref name="homeSkaters"/>/<paramref name="awaySkaters"/> Feldspieler beim Tor; <paramref name="homeScored"/>:
    /// das Tor fiel für die Heimmannschaft. Null bei gleicher Zahl Feldspieler. [ORIGINAL] Datei 0xAA2C–0xAAEF.
    /// </summary>
    public static PowerPlayCounter? Goal(bool managerHome, int homeSkaters, int awaySkaters, bool homeScored)
    {
        if (homeSkaters == awaySkaters)
            return null;
        var side = homeScored ? 0 : 1;
        var managerAhead = managerHome ? homeSkaters > awaySkaters : awaySkaters > homeSkaters;
        var own = managerHome ? side : 1 - side; // 0: eigenes Tor, 1: Gegentor
        return (PowerPlayCounter)(managerAhead ? own : 2 + own);
    }

    /// <summary>Wert in Prozent der Anzeige „ÜBERZAHL ERFOLG“. [ORIGINAL] Datei 0x2DA06–0x2DAD2.</summary>
    public static int PowerPlaySuccess(IReadOnlyList<int> counts)
    {
        var plays = counts[(int)PowerPlayCounter.PowerPlays];
        var value = plays == 0 ? 0 : counts[(int)PowerPlayCounter.GoalsInPowerPlay] * 100 / plays;
        return Math.Clamp(value, 0, 100);
    }

    /// <summary>Wert in Prozent der Anzeige „UNTERZAHL ERFOLG“. [ORIGINAL] Datei 0x2DA4A–0x2DAD2.</summary>
    public static int ShortHandedSuccess(IReadOnlyList<int> counts)
    {
        var plays = counts[(int)PowerPlayCounter.ShortHanded];
        var value = plays == 0 ? 100 : 100 - counts[(int)PowerPlayCounter.GoalsAgainstShortHanded] * 100 / plays;
        return Math.Clamp(value, 0, 100);
    }
}
