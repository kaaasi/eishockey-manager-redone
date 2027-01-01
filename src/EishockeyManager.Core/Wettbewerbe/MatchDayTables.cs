using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class CompetitionModule
{
    /// <summary>
    /// Schritt mit den Tabellenseiten nach dem eben gespielten Ligaspieltag (<see cref="GameState.PlayNextMatchDay"/>), sonst null.
    /// Gespielt hat eine Liga, wenn sie Ergebnisse dieses Spieltags hat (Ligamaske des Originals). Liest nur.
    /// </summary>
    public LeagueTablesStep? LeagueTablesAfterMatchDay(int day)
    {
        var played = Results.Where(r => r.MatchDay == PlayedMatchDays).Select(r => r.League);
        var leagues = MatchDayTables.After(_game.Options, played);
        return leagues.Count == 0 ? null : new LeagueTablesStep(day, PlayedMatchDays, leagues);
    }

    // Sicherung der Tabellenfelder nach dem letzten Spieltag, wenn ein Manager hinzugekommen ist.
    // [ORIGINAL] Nach dem letzten Spieltag hält die Sicherung den Stand davor (0x50B45 kehrt ab DGROUP 0x7A9 = 45 zurück,
    // OriginalExport.League.cs). Kommt dann über „Neuer“ ein Manager hinzu, steht die Sicherung aller Sätze der Bundesliga und der
    // 2. Liga danach auf dem aktuellen Stand (FILE84A → FILE84B: Sätze 0–23, Punkte, Bilanz, Tore, Gegentore, Siege, Niederlagen;
    // FILE84 daraus gepatcht); die Sätze der Oberliga (24–35) behalten den Stand vor dem letzten Spieltag. [APPROX] Welcher Aufruf auf dem Weg 0x28165 → Hauptmenü (Datei 0x4574B–0x4576D, 0x44E6D) die
    // Sicherung schreibt, ist nicht gelesen; das Remake setzt sie beim Hinzufügen bis zum Ende der Saison.

    /// <summary>Saison, in der die Sicherung nach dem letzten Spieltag den aktuellen Stand hält; −1 = keine.</summary>
    private int _tableBackupCurrentSeason = -1;

    /// <summary>Hält die Sicherung der Tabellenfelder den aktuellen Stand?</summary>
    internal bool TableBackupCurrent => _tableBackupCurrentSeason == _game.Season;

    /// <summary>Hinzugekommener Manager nach dem letzten Spieltag: Sicherung = aktueller Stand.</summary>
    internal void MarkTableBackupCurrent()
    {
        if (Schedules.GetValueOrDefault(League.Bundesliga) is { Count: > 0 } plan && PlayedMatchDays >= plan.Count)
            _tableBackupCurrentSeason = _game.Season;
    }

    /// <summary>Import: nach dem letzten Spieltag alle Sätze der Bundesliga und 2. Liga mit Sicherung = aktuellem Stand.</summary>
    internal void KeepTableBackupCurrent(OriginalSaveGame save)
    {
        _tableBackupCurrentSeason = -1;
        if (Schedules.GetValueOrDefault(League.Bundesliga) is not { Count: > 0 } plan || PlayedMatchDays < plan.Count)
            return;
        var table = save.Block("8257");
        // Punkte +0x00/+0x02, Tore +0x16/+0x18, Gegentore +0x1A/+0x1C, je Heim und Auswärts.
        int[] current = [0x00, 0x01, 0x16, 0x17, 0x1A, 0x1B];
        for (var slot = 0; slot < 2 * StartLeaguePlace.LeagueSize; slot++)
            foreach (var field in current)
                if (table[OriginalImport.TableField(0x825A + field, slot)] != table[OriginalImport.TableField(0x825A + field + 2, slot)])
                    return;
        _tableBackupCurrentSeason = _game.Season;
    }

    /// <summary>Eintrag von <see cref="ShownRowHome"/>: Byte 0 seit dem Spielstart (noch kein Spieltagsablauf).</summary>
    internal const int ShownRowNeverSet = -2;

    /// <summary>Eintrag von <see cref="ShownRowHome"/>: 0xFF (zurückgesetzt, keine Reihe gezeichnet).</summary>
    internal const int ShownRowEmpty = -1;

    /// <summary>DGROUP 0xA88D + p: Heimverein (Vereinsindex) der gezeichneten Anzeigereihe p bzw. eine der Marken oben.</summary>
    /// <remarks>
    /// [ORIGINAL] Der Spieltagsablauf 0x36B5D setzt die vier Bytes zu Beginn auf 0xFF (Datei 0x36B8E–0x36BBD). Der Aufbau der
    /// Live-Anzeige 0x5353C trägt je gezeichneter Reihe den Heimverein in 0xA88D + p ein (Datei 0x53718–0x53722, 0x53830 über
    /// <c>[di − 0x5774]</c> mit di = p + 1) – nur mit Live-Anzeige (DGROUP 0x5A56 ≠ 0, Datei 0x53C95; mit Dauer-Eisfeld in den
    /// Minuten 0). Beim Spielstart stehen alle vier Bytes auf 0 (FILE01, FILE09), danach 0xFF oder ein Vereinsplatz (FILE03: Satz 2,
    /// FILE76: Sätze 12 und 17 für zwei Reihen). Leser: die Torszene 0x53C57 sucht dort die Reihe eines Vereins (Datei 0x53CA3).
    /// </remarks>
    private readonly int[] _shownRowHome = [ShownRowNeverSet, ShownRowNeverSet, ShownRowNeverSet, ShownRowNeverSet];

    /// <summary>Eintrag p (0–3) von DGROUP 0xA88D (Vereinsindex, <see cref="ShownRowEmpty"/> oder <see cref="ShownRowNeverSet"/>).</summary>
    internal int ShownRowHome(int row) => _shownRowHome[row];

    internal void SetShownRowHome(int row, int value) => _shownRowHome[row] = value;

    /// <summary>Saisonwechsel: Die Bytes behalten die Satznummer (<see cref="GameState.MoveSlotNumbers"/>).</summary>
    internal void MoveShownRows(int[] successor)
    {
        for (var row = 0; row < _shownRowHome.Length; row++)
            if (_shownRowHome[row] >= 0)
                _shownRowHome[row] = successor[_shownRowHome[row]];
    }

    /// <summary>Beginn des Spieltagsablaufs (<see cref="GameState.BeginMatchDayFields"/>).</summary>
    internal void ResetShownRows() => Array.Fill(_shownRowHome, ShownRowEmpty);

    /// <summary>
    /// [ORIGINAL] 0x5353C zeichnet die Reihe <paramref name="row"/> mit dem Heimverein <paramref name="home"/> (siehe Feld); mit
    /// Dauer-Eisfeld bleibt die Live-Anzeige in den Minuten aus und nichts wird eingetragen.
    /// </summary>
    internal void RecordShownRow(int row, int home)
    {
        if (row < _shownRowHome.Length && !OriginalMinutes.PermanentRink(_game.Options))
            _shownRowHome[row] = home;
    }

    /// <summary>
    /// [ORIGINAL] Das angezeigte Penaltyschießen 0x3901B leert die Reihen (Datei 0x392A7–0x392D6) und legt seine Paarung als einzige an
    /// (Datei 0x39345); 0x5353C zeichnet sie nur mit Darstellung 0 (Datei 0x39375, 0x39421), sonst bleiben alle leer (Verlauf FILE94 TAG56).
    /// </summary>
    internal void RecordShootoutRow(int home)
    {
        ResetShownRows();
        if (_game.Options.LiveMode == 0)
            _shownRowHome[0] = home;
    }
}
