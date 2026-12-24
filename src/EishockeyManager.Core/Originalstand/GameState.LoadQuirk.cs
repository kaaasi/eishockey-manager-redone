namespace EishockeyManager.Core;

/// <summary>
/// Ladeeigenheit des Markierungstags wie im Original: Versatz des
/// Tageszählers DGROUP 0x3B7 gegen den Tag des Remakes bis zum Saisonwechsel.
/// </summary>
/// <remarks>
/// [ORIGINAL] Selbst nachgelesen (<c>disasm.py gamedata/em.exe 0x54C9F 0x55420</c>): Der Lader 0x437D5 ruft die Tagesfunktion
/// 0x54C9F mit dem Rückgabewert von 0x28165 (Datei 0x43A67/0x43B09). Ist <c>bp+6</c> ≠ 0, überspringt sie den Spielstart
/// (Datei 0x54CA6–0x54CC2) und liest über 0x54D3B bei Datei 0x54D41 die Markierung des Tagesindex DGROUP 0xA969. Markierung 0 oder
/// 255 führt über Datei 0x54D5F–0x54D65 nach 0x55073 und weiter zum Tageswechsel 0x55204 (<c>inc [0x3B7]</c>, Tagesabschluss
/// 0x3ED01/0x3F833 je Manager, Takt bei Zähler ≡ 0/4), dann über 0x552D5 (Markierung 255) zum Menü 0x55350; Datei 0x55332–0x5533E
/// stellt für genau diesen Wiedereinstieg den Manager am Zug wieder her. Ein im Menü des Markierungstags gesicherter Stand (FILE22,
/// FILE44: Zähler 217, Index 216; sonst gilt Zähler = Index) zählt nach dem Laden also ein zweites Mal weiter, auf 218 = 15. April
/// (DOSBox-Bild <c>file46_1</c>). Der Index bleibt; die WM-Schleife (Datei 0x55570–0x55740) spielt dieselben Einträge 217–231, aber
/// jeden mit einem Zähler mehr, und schließt zuletzt den 30. April ab – mit Monatsabschluss (<c>file46_2</c>). Erst das Saisonende
/// setzt den Zähler wieder fest (Datei 0x26F55: <c>mov word [0x3B7], 0xE9</c>, <see cref="SeasonEndCounter"/>).
/// <para>
/// Im Remake: Zähler zum Tag d = <see cref="DayCounter.Of"/>(d) + <see cref="LoadCounterOffset"/> (<see cref="Counter"/>), der
/// Finanztag (<see cref="FinanceModule.FinanceDay"/>, Datum und Zähler des Tagesabschlusses) läuft dem Tag um den Versatz voraus. Remake-Spielstände
/// und Importe anderer Stände haben den Versatz 0. Ein nach diesem Laden gesicherter Stand (FILE84,
/// FILE84B: 15.04., Zähler 218, Index 216) trägt am Index weiter die Markierung; sein Laden zählt erneut weiter, Versatz 2 (Saisonende
/// „1. Mai“, Bild <c>file85_02</c>).
/// </para>
/// </remarks>
public sealed partial class GameState
{
    /// <summary>
    /// Versatz des Tageszählers 0x3B7 gegen <see cref="DayCounter.Of"/>: 1 nach dem HOK-Import eines im Menü des Markierungstags
    /// gesicherten Stands, 2 nach dem Import eines danach gesicherten Stands (FILE84), bis zum Saisonwechsel (siehe
    /// Klassenkommentar und <see cref="OriginalImport.MarkerDayLoadOffset"/>).
    /// </summary>
    public int LoadCounterOffset { get; private set; }

    /// <summary>Zählerstand DGROUP 0x3B7 im Menü und bei den Spielen des Tages <paramref name="day"/> (mit Ladeversatz).</summary>
    public int Counter(int day) => DayCounter.Of(day) + LoadCounterOffset;

    /// <summary>
    /// Tag des Tagesabschlusses zum Tag <paramref name="day"/>: <see cref="FinanceModule.FinanceDay"/> läuft um den Ladeversatz voraus (Datum
    /// <see cref="SeasonCalendar.LayoutDate"/>(Finanztag) = Datum des Zählers <see cref="Counter"/>(day)).
    /// </summary>
    internal int FinanceTarget(int day) => day + LoadCounterOffset;

    /// <summary>
    /// Zweiter Tageswechsel nach dem Laden eines am Markierungstag gesicherten Stands (Datei 0x54D41 → 0x55073 → 0x55204): Zähler
    /// + 1, Tagesabschluss des neuen Zählers wie im Hauptweg (<see cref="AdvanceFinance"/> mit <c>clubDay: true</c>; Jugendteams und
    /// Talentsuche haben an den Zählern 218/219 nichts zu tun), Takt 0x07169, Wanderung und Stadionbau nur bei Zähler ≡ 0/4 bzw. ≡ 0.
    /// <paramref name="offset"/> ist der Versatz nach dem Laden (<see cref="OriginalImport.MarkerDayLoadOffset"/>): 1 für FILE44
    /// (217/216), 2 für einen nach dem Laden gesicherten Stand (FILE84: 218/216 → 219). Die Tagesabschlüsse bis zum gesicherten
    /// Zähler stecken schon im HOK; der Finanztag springt ohne Abschluss dorthin, gerechnet wird nur der des Ladens.
    /// Danach wie im Original je Manager die Neuaufstellung 0x426BC (nur mit „automatisch aufstellen“) und 0x952C(m, 0) (Datei
    /// 0x552E3–0x55329, Markierung 255): – FILE84A (gepatcht <c>tausch=2:3</c>) trägt auf Satz 3 noch die
    /// Vereinsfelder 0x18–0x1B des getauschten Vereins, FILE84B (FILE84A im Original geladen und gesichert) die aus der Aufstellung
    /// von KÖLNER EC; die Grundeinnahme des April-Abschlusses (0x3E657) liest sie (Pflichtprobe EXPORT84, <c>export84_2</c>).
    /// [APPROX] Die Rücksetzungen Datei 0x550A0–0x55202 stecken schon im HOK und werden nicht wiederholt.
    /// </summary>
    internal void ReopenMarkerDayAfterLoad(int offset)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(offset, 1);
        var day = CurrentDay;
        KeepSavedLoadOffset(offset);
        LoadCounterOffset = offset;
        AdvanceFinance(day, clubDay: true); // Finanztag + 1: Zähler 218 (15. April) bzw. 219 (16. April)
        if (MatchEngine.IsDriftDay(Counter(day)))
        {
            // Wie im Hauptweg (Datei 0x5525A–0x552D3). mit Versatz 1 nicht erreichbar (Zähler 218, 218 mod 7 = 1),
            // mit Versatz 2 ebenso wenig (219 mod 7 = 2); erst ein Stand nach mehrmaligem Laden erreicht Zähler 221/224.
            MatchEngine.DriftTeamValues(this, TeamValueDrift.Weekly);
            foreach (var manager in Managers.ToList())
                ManagerDailyRun(day, manager);
        }
        // [ORIGINAL] Datei 0x552E3–0x55329: je Satz m < [0x386] 0x375 = 0x376, Neuaufstellung 0x426BC, dann 0x952C(m, 0).
        Squads.ApplyAutoLineups();
        UpdateManagerTeamValues();
    }

    /// <summary>
    /// Nach den Menüs des wieder geöffneten Markierungstags: [ORIGINAL] Datei 0x55332–0x553A0 ruft das Menü 0x55350 für jeden Manager
    /// ab dem gesicherten am Zug, danach zählt Datei 0x553A2 den Index weiter und geht über die Ernennung (Datei 0x55374–0x554CA, nur
    /// ohne Bundestrainer) zu den Würfen Deutschlands 0x554D9–0x5556D (ohne Bundestrainer, <see cref="NationalModule.RerollNationalRatings"/>), erst
    /// dann in die WM-Schleife 0x55570 mit deren Spielen. Derselbe Weg wie vor dem Sichern: Das Laden eines Stands vom Markierungstag
    /// würfelt also vor den WM-Spielen des ersten „Tag weiter“ erneut (Mitschnitt FILE84 Tag 1, Referenz-Repo
    /// <c>original/spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>: Nr 750 Faktor des Menüs von Manager 1,
    /// Nr 751–756 an 0x554FD/0x5552A/0x55557, ab Nr 757 die WM-Spiele). Im Remake ist der Tag nach dem Laden
    /// <see cref="SeasonCalendar.ClubSeasonEnd"/> + 1 mit <see cref="LoadCounterOffset"/> &gt; 0; der Hauptweg ohne Laden ernennt und
    /// würfelt schon an <see cref="SeasonCalendar.ClubSeasonEnd"/> (<c>OnDayManager</c>).
    /// </summary>
    private void OnReopenedMarkerDayManager(int day)
    {
        if (LoadCounterOffset > 0 && National.IsWorldCupEntryDay(day))
            National.OnNationalMarkerDay();
    }

    /// <summary>
    /// Im Menü des Markierungstags (14. April, Halt nach der Vereinssaison): [ORIGINAL] Der Tageswechsel 0x55204 hat den Zähler auf
    /// 217 gezählt, der Tagesindex DGROUP 0xA969 zählt erst nach dem Menü 0x55350 (Datei 0x553A2) und steht beim Sichern auf 216
    /// (FILE22, FILE44, FILE77). Nur in den Spielarten mit Vereinssaison; im Modus „nur Weltkugel“ sind Zähler und Index gleich
    /// (FILE11, FILE18: 217/217).
    /// </summary>
    internal bool InMarkerDayMenu => !National.WorldOnly && CurrentDay == SeasonCalendar.ClubSeasonEnd + 1;

    /// <summary>
    /// Stand des HOK: Zähler und Finanztag so, wie sie gesichert sind (Versatz − 1, kein eigener Abschluss). Ein nach dem Laden eines
    /// Markierungstag-Stands gesicherter Stand (FILE84, FILE84B: Versatz 2) trägt Zähler 218 und Datum 15.04. auch ohne erneutes Laden.
    /// </summary>
    internal void KeepSavedLoadOffset(int offset)
    {
        LoadCounterOffset = Math.Max(0, offset - 1);
        KeepSavedFinanceDay(FinanceTarget(CurrentDay));
    }

    /// <summary>Finanztag ohne eigenen Abschluss auf den gesicherten Tag <paramref name="day"/> stellen, nie zurück.</summary>
    private void KeepSavedFinanceDay(int day) => Finances.FinanceDay = Math.Max(Finances.FinanceDay, day);

    /// <summary>[ORIGINAL] Saisonende 0x26F20 setzt den Zähler fest (Datei 0x26F55, 233): Der Ladeversatz endet.</summary>
    private void EndLoadCounterOffset() => LoadCounterOffset = 0;
}
