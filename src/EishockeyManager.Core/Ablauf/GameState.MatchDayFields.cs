namespace EishockeyManager.Core;

/// <summary>
/// Felder, die der Spieltagsablauf 0x36B5D zu Beginn zurücksetzt und die bis zum nächsten Spieltag im Spielstand stehen bleiben.
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x36B5D (Datei 0x36B8E–0x36BBD) setzt je Anzeigereihe p = 0 … 3 DGROUP 0x233 + 2p = 0xFF und 0xA88D + p = 0xFF;
/// danach (Datei 0x36C4F) 0x84D7(0) für alle Vereinsplätze (<see cref="Club.PrepareLineEnergy(GameState)"/>). Der Aufbau der
/// Live-Anzeige 0x5353C trägt je gezeichneter Reihe den Heimverein in 0xA88D + p ein (Datei 0x53718–0x53722, 0x53830 über
/// <c>[di − 0x5774]</c> mit di = p + 1) – nur mit Live-Anzeige (DGROUP 0x5A56 ≠ 0, Datei 0x53C95; mit Dauer-Eisfeld in den
/// Minuten 0). Beim Spielstart stehen alle vier Bytes auf 0 (FILE01, FILE09), danach 0xFF oder ein Vereinsplatz (FILE03: Satz 2,
/// FILE76: Sätze 12 und 17 für zwei Reihen). Leser: die Torszene 0x53C57 sucht dort die Reihe eines Vereins (Datei 0x53CA3).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Eintrag in <see cref="_shownRowHome"/>: Byte 0 seit dem Spielstart (noch kein Spieltagsablauf).</summary>
    internal const int ShownRowNeverSet = -2;

    /// <summary>Eintrag in <see cref="_shownRowHome"/>: 0xFF (zurückgesetzt, keine Reihe gezeichnet).</summary>
    internal const int ShownRowEmpty = -1;

    /// <summary>DGROUP 0xA88D + p: Heimverein (Vereinsindex) der gezeichneten Anzeigereihe p bzw. eine der Marken oben.</summary>
    private readonly int[] _shownRowHome = [ShownRowNeverSet, ShownRowNeverSet, ShownRowNeverSet, ShownRowNeverSet];

    /// <summary>Eintrag p (0–3) von DGROUP 0xA88D (Vereinsindex, <see cref="ShownRowEmpty"/> oder <see cref="ShownRowNeverSet"/>).</summary>
    internal int ShownRowHome(int row) => _shownRowHome[row];

    internal void SetShownRowHome(int row, int value) => _shownRowHome[row] = value;

    /// <summary>[ORIGINAL] Beginn des Spieltagsablaufs 0x36B5D (siehe Klasse).</summary>
    internal void BeginMatchDayFields()
    {
        Array.Fill(_shownRowHome, ShownRowEmpty);
        Club.PrepareLineEnergy(this);
    }

    /// <summary>
    /// [ORIGINAL] 0x5353C zeichnet die Reihe <paramref name="row"/> mit dem Heimverein <paramref name="home"/> (siehe Klasse); mit
    /// Dauer-Eisfeld bleibt die Live-Anzeige in den Minuten aus und nichts wird eingetragen.
    /// </summary>
    internal void RecordShownRow(int row, int home)
    {
        if (row < _shownRowHome.Length && !OriginalMinutes.PermanentRink(Options))
            _shownRowHome[row] = home;
    }
}

/// <summary>
/// Gewählter Block im Taktikbildschirm je Zug (DGROUP 0xCAE3 + Zug, 6 Byte: Manager 0–4, Bundestrainer 5).
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Taktikbildschirm 0x47F2B liest beim Aufbau den Block des Zugs DGROUP 0xA70E (Datei 0x48324–0x4832E) und schreibt
/// ihn beim Klick auf einen Reiter zurück (Datei 0x48560–0x48570); sonst schreibt ihn niemand, er steht im Spielstand (FILE33–FILE39:
/// Manager 0 Block 1). Spielstart: 0.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Zugindex des Bundestrainers in DGROUP 0xA70E.</summary>
    private const int NationalCoachTurn = 5;

    private readonly int[] _tacticsBlock = new int[NationalCoachTurn + 1];

    /// <summary>Block, den der Taktikbildschirm des Managers am Zug bzw. des Bundestrainers zeigt (0–3).</summary>
    public int TacticsBlock(bool national) => _tacticsBlock[national ? NationalCoachTurn : CurrentManager];

    /// <summary>Klick auf einen Reiter des Taktikbildschirms (siehe Klasse).</summary>
    public void SetTacticsBlock(bool national, int block) => _tacticsBlock[national ? NationalCoachTurn : CurrentManager] = block;

    internal int TacticsBlockOfTurn(int turn) => _tacticsBlock[turn];

    internal void SetTacticsBlockOfTurn(int turn, int block) => _tacticsBlock[turn] = block;
}

/// <summary>Byte DGROUP 0x22C (Sicherung des Schalters „WM-Spiele“) über das Amt hinaus.</summary>
/// <remarks>
/// [ORIGINAL] Datei 0x5541F schreibt 0x229 nach 0x22C, Datei 0x55757 liest es zurück; gelöscht wird es nie, es steht also nach der
/// WM weiter im Spielstand (FILE18–FILE21, FILE47, FILE48: 1). Die offene Sicherung führt <c>GameState.Watch.cs</c>
/// (<see cref="WorldCupOptionBackup"/>); hier steht nur das Byte. Spielstart: 0.
/// </remarks>
public sealed partial class GameState
{
    private bool _worldCupOptionSaved;

    internal bool WorldCupOptionSaved
    {
        get => _worldCupOptionSaved;
        set => _worldCupOptionSaved = value;
    }
}

/// <summary>Unterlegener des letzten DEB-Pokal-Endspiels (DGROUP 0x38B).</summary>
/// <remarks>
/// [ORIGINAL] Die Pokalrunde 0x34B76 schreibt nach dem Endspiel den Sieger nach DGROUP 0x387 und den anderen Verein der Paarung nach
/// 0x38B (Datei 0x34ED9/0x34EDF; Paarung aus 0x5CFB/0x5CFC). Sonst schreibt niemand 0x38B: vor dem ersten
/// Endspiel 0, danach der Verein bis zum nächsten Endspiel (FILE44A, FILE44B, FILE46: Satz 1).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Kein Endspiel seit dem Spielstart (Byte 0).</summary>
    internal const int NoDebCupFinal = -1;

    private int _debCupRunnerUp = NoDebCupFinal;

    /// <summary>Vereinsindex des Unterlegenen im letzten DEB-Pokal-Endspiel oder <see cref="NoDebCupFinal"/>.</summary>
    internal int DebCupRunnerUp
    {
        get => _debCupRunnerUp;
        set => _debCupRunnerUp = value;
    }

    internal void RecordDebCupFinal(CupTie final)
    {
        if (final.Winner is { } winner)
            _debCupRunnerUp = winner == final.First ? final.Second : final.First;
    }
}

/// <summary>Monat des letzten Tageslaufs (DGROUP 0xA8A0).</summary>
/// <remarks>
/// [ORIGINAL] Der Tageslauf 0x54C9F kopiert den Monat DGROUP 0x5A1C (0-basiert) nach 0xA8A0: im Hauptweg zu Beginn (Datei 0x54D3E),
/// in der WM-Schleife (Datei 0x55573) und nach dem Weiterzählen des Tageszählers (Datei 0x564D5); sonst schreibt niemand das Byte.
/// In den Ständen aus dem Spiel ist es darum der Monat des Spieltags (FILE16A 1, FILE36 10, FILE44 3). Die mit
/// <c>emtool hok patch</c> verschobenen Stände FILE13 und FILE16 tragen noch den Monat vor dem Verschieben (8, Datum Januar);
/// der Import übernimmt das Byte, der nächste Tageswechsel setzt es wie das Original neu.
/// </remarks>
public sealed partial class GameState
{
    private int _dayRunMonth;

    /// <summary>Byte DGROUP 0xA8A0: Monat (0–11) beim letzten Tageslauf.</summary>
    internal int DayRunMonth
    {
        get => _dayRunMonth;
        set => _dayRunMonth = value;
    }

    /// <summary>[ORIGINAL] Tageslauf zum Tag <paramref name="day"/>: 0xA8A0 = Monat des Tags (siehe Klasse).</summary>
    internal void RecordDayRunMonth(int day) => _dayRunMonth = SeasonCalendar.LayoutDate(FinanceTarget(day)).Month - 1;
}
