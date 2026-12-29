namespace EishockeyManager.Core;

/// <summary>
/// Spielmodus aus der Spielvorbereitung. [ORIGINAL] DGROUP 0xD0B9, Werte wie im Original (Datei 0x29838 ff.).
/// </summary>
public enum GameMode : byte
{
    /// <summary>Nur Weltkugel: keine Vereinssaison, Manager 0 ist Bundestrainer und betreut Deutschland bei der WM.</summary>
    WorldOnly = 1,

    /// <summary>Nur Fahne: Liga und DEB-Pokal, kein Europapokal und keine WM.</summary>
    ClubOnly = 2,

    /// <summary>Beide Knöpfe: Liga, DEB-Pokal, Europapokal und WM.</summary>
    Full = 4,
}

public static class GameModes
{
    /// <summary>
    /// [ORIGINAL] Datei 0x29838–0x29862: <c>mode = (bits == 2) + 2·(bits == 1)</c>, bei <c>bits == 3</c> → 4.
    /// Bit 0 = Fahne, Bit 1 = Weltkugel. Ohne Knopf (0) gibt es keinen Modus; „Los jetzt!“ ist dann gesperrt.
    /// </summary>
    public static GameMode? FromBits(int bits) => (bits & 3) switch
    {
        1 => GameMode.ClubOnly,
        2 => GameMode.WorldOnly,
        3 => GameMode.Full,
        _ => null,
    };
}

/// <summary>Art einer Buchung auf dem Konto des Bundestrainers (<see cref="NationalModule.NationalBookings"/>).</summary>
public enum NationalBookingKind
{
    /// <summary>Etat beim Amtsantritt (Datei 0x554A6).</summary>
    Budget,

    /// <summary>Kosten eines Freundschaftsspiels (Datei 0x3BFC4).</summary>
    Friendly,

    /// <summary>Übernommener Kontostand ohne Buchungsliste (Import eines Originalspielstands; früher auch Migration Schema 2 → 3).</summary>
    Carryover,
}

/// <summary>Eine Buchung auf dem Nationalkonto (DM, Einnahme positiv).</summary>
public sealed record NationalBooking(int Season, NationalBookingKind Kind, long Amount);

/// <summary>Spielstand – Spielmodus „nur Weltkugel“ (Bundestrainer-Ablauf).</summary>
public sealed partial class NationalModule
{
    /// <summary>Spielmodus der Spielvorbereitung (DGROUP 0xD0B9).</summary>
    public GameMode Mode => _game.Setup.Mode ?? GameMode.Full;

    /// <summary>Modus „nur Weltkugel“: keine Vereinssaison, der einzige Manager ist Bundestrainer.</summary>
    public bool WorldOnly => Mode == GameMode.WorldOnly;

    /// <summary>Erster Tag mit Ereignis 0x10 (WM) im Kalender.</summary>
    public static int FirstWorldCupDay => SeasonCalendar.DaysOf(DayEvents.WorldCup)[0];

    /// <summary>
    /// Hauptmenü des Bundestrainers: im Modus „nur Weltkugel“ führt Manager 0 das Nationalteam (im Original der Zug
    /// „Manager 5“, DGROUP 0xA70E = 5). [ORIGINAL] Im Modus 1 springt die Tagesfunktion am ersten Tag (0x54CEE) und ruft
    /// das Hauptmenü erst am Tagesende (0x555A3), so dass das Menü des Vereins nie erscheint (dosbox-befunde.md). Im Modus 4 nur während des Zugs des Bundestrainers (<see cref="NationalTurn"/>).
    /// </summary>
    public bool NationalCoachMenu => WorldOnly || _nationalTurn;

    /// <summary>Zug „Manager 5“ im Modus 4, siehe <see cref="PassNationalTurn"/>.</summary>
    private bool _nationalTurn;

    /// <summary>
    /// Modus 4: Ist gerade der Bundestrainer am Zug? [ORIGINAL] Datei 0x55587–0x555D6: Hat das Nationalteam einen
    /// menschlichen Bundestrainer, kommt an WM-Tagen (Ereignis 0x10) ein eigener Zug „Manager 5“
    /// (DGROUP 0xA70D = 0xA70E = 5) mit dem Menü des Bundestrainers (Hauptmenü 0x28:0x146C): am ersten nach den
    /// Vereinsmanagern (Datei 0x55399–0x553A0), an den übrigen nur er (Datei 0x55731 → 0x55570).
    /// Manager 5 trägt den Namen des ernannten Managers (Datei 0x55475, strcpy nach DGROUP 0x9EC6);
    /// <see cref="GameState.CurrentManager"/> zeigt deshalb auf ihn.
    /// </summary>
    public bool NationalTurn => _nationalTurn;

    /// <summary>
    /// Modus „nur Weltkugel“, erster Tag der Saison: [ORIGINAL] Datei 0x54CEE–0x54D38 – der Tageszähler springt ohne
    /// Tagesverarbeitung (keine Liga, keine Finanzen, kein Training, kein Markt) bis zum ersten WM-Termin; danach wird
    /// Manager 0 Bundestrainer (DGROUP 0xD0BA = 1, Ernennung samt Etat 0x55436 ff.).
    /// [ORIGINAL] Danach hält das Spiel vor dem ersten WM-Spiel mit leerem Kader an (A027): Das
    /// Original setzt nur die Ernennung (Datei 0x54D19, DGROUP 0xD0BA = 1) und zeigt das Menü des Bundestrainers am ersten
    /// WM-Tag; „auto“ (0x3CA06) und Satz 5 nur im Durchlauf (DGROUP 0x1DB ≠ 0, Datei 0x54D1E–0x54D2D), den das Remake nicht
    /// kennt. DOSBox FILE11: 14.04.1994, Satz 5 leer, DGROUP 0xA70E = 5; `file11_12` „Eingesetzt: 0“.
    /// </summary>
    /// <returns>true, wenn gesprungen wurde.</returns>
    internal bool SkipToWorldCup()
    {
        if (!WorldOnly || _game.CurrentDay >= FirstWorldCupDay)
            return false;
        _game.CurrentDay = FirstWorldCupDay;
        AppointNationalCoach(_game.Managers[0]);
        return true;
    }

    /// <summary>
    /// Ist der Bundestrainer an diesem Tag am Zug? Hält die Zeitleiste an – im Modus „nur Weltkugel“ und im Modus 4 (Zug
    /// des Bundestrainers). [ORIGINAL] An jedem WM-Tag (Ereignis 0x10), solange es einen Bundestrainer gibt – auch wenn
    /// Deutschland ausgeschieden ist oder an dem Tag nicht spielt; das Menü zeigt dann „Spielfrei“ (A028): Datei 0x5557F–0x555A3 ruft das Hauptmenü 0x44E22 bei DGROUP 0x9EDA ≠ 0xFD und Tagesereignis ≠ 0 und fragt
    /// das Spiel der eigenen Mannschaft nicht ab; DOSBox `file19_28` (24.04.1994 „Spielfrei“), `file20_02`, `file20_04`
    /// (Deutschland Gruppe 1 Platz 6). Nach dem letzten WM-Tag
    /// folgt der Saisonwechsel ohne Halt (`file21_02` → `file21_03`).
    /// </summary>
    internal bool NationalCoachPlaysOn(int day) =>
        NationalCoach is not null && SeasonCalendar.Events(day).HasFlag(DayEvents.WorldCup);

    /// <summary>Vereine (außer im Modus „nur Weltkugel“) und das Nationalteam des Bundestrainers: „eigene“ Spiele.</summary>
    internal HashSet<int> ManagerTeams()
    {
        var teams = _game.Seasons.ActiveManagers.Where(_ => !WorldOnly).Select(m => m.ClubIndex).ToHashSet();
        if (NationalCoach is { } coach)
            teams.Add(coach.Nation);
        return teams;
    }

    /// <summary>
    /// Markierungstag des Hauptwegs (13. April; die Markierung 255 am Ende der WM-Schleife führt bei Datei 0x55743 in den
    /// Saisonwechsel): erst Ernennung im Modus 4, dann – ohne Bundestrainer – die Werte Deutschlands neu auswürfeln
    /// (<see cref="RerollNationalRatings"/>).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x553A2–0x554D9: Nach dem Tag ruft das Original 0xE8:0x93(0x7F) (Datei 0x34769): Die ersten fünf
    /// Plätze der 1. Liga (DGROUP 0x5CCB, Liga · 12 + Platz) werden von oben durchsucht; der erste Verein mit Manager
    /// (Vereinsfeld 0x16 = Manager + 1) setzt DGROUP 0xD0BA[Manager] = 1. Die Ernennungsschleife 0x55436 ernennt dann jeden
    /// Manager mit gesetztem Wert – außer im Modus 2 – samt Etat (siehe <see cref="AppointNationalCoach"/>). Die Suche
    /// läuft nur, solange Deutschland keinen Bundestrainer hat (0x55374); im Modus 1 ist er seit dem Sprung ernannt.
    /// Ausgewürfelt wird danach nur, wenn es weiter keinen Bundestrainer gibt (0x554CF).
    /// [ORIGINAL] Platzierung aus der Gesamttabelle: Die Platzliste DGROUP 0x5CCB sortiert 0x50B45 (Datei 0x50D6D–0x51011);
    /// nach einer angesehenen Heim- oder Auswärtstabelle stellt 0x50256 (Liga, 1, Gesamt) die Gesamtordnung wieder her
    /// (`docs/reverse-engineering.md`, Abschnitt Tabellen). Abweichen kann nur die Reihenfolge vollständig gleicher
    /// Vereine (Sortierung nicht stabil); <see cref="SeasonModule.FinalTables"/> nutzt dieselbe Sortierung (`LeagueTable.Compute`, Gesamt), den
    /// Einfluss angesehener Heim-/Auswärtstabellen auf Gleichstände führt `Season.cs` gesondert (dort markiert).
    /// </remarks>
    internal void OnNationalMarkerDay()
    {
        if (Mode == GameMode.Full && NationalCoach is null && TopFiveManager() is { } manager)
            AppointNationalCoach(manager);
        RerollNationalRatings();
    }

    /// <summary>Manager des am höchsten platzierten Vereins unter den ersten fünf der 1. Liga oder null.</summary>
    private Manager? TopFiveManager()
    {
        foreach (var club in _game.Seasons.FinalTables()[League.Bundesliga].Take(5))
            if (_game.Seasons.ActiveManagers.FirstOrDefault(m => m.ClubIndex == club) is { } manager)
                return manager;
        return null;
    }

    /// <summary>
    /// Modus 4: Zug des Bundestrainers, am ersten WM-Tag aus <see cref="GameState.Continue"/>, nachdem der letzte Vereinsmanager
    /// bestätigt hat, an den übrigen gleich zu Beginn des Tages (<see cref="GameState.StartTurns"/>). Liefert true, wenn
    /// der Zug an den Bundestrainer geht (Tag noch nicht spielen), false, wenn der Tag gespielt werden soll – auch nach dem Zug
    /// des Bundestrainers.
    /// </summary>
    internal bool PassNationalTurn()
    {
        if (_nationalTurn)
        {
            EndNationalCoachTurn(); // A009: Datei 0x555BF–0x555CA
            _nationalTurn = false;
            return false;
        }
        if (WorldOnly)
        {
            EndNationalCoachTurn(); // „nur Weltkugel“: Manager 0 führt nur den Zug des Bundestrainers (A009)
            return false;
        }
        if (NationalCoach is not { } coach || _game.Managers[coach.Manager].Dismissed || !NationalCoachPlaysOn(_game.CurrentDay))
            return false;
        _game._readyManagers.Add(_game.ActiveManager);
        _nationalTurn = true;
        _game.CurrentManager = coach.Manager;
        BeginNationalCoachTurn(); // A009: Datei 0x55599/0x5559C
        // [ORIGINAL] Datei 0x555A3: Menü des Bundestrainers über Stub 0x110:0x66 (0x44E22); sein Funktionsanfang zieht den Faktor der
        // Gehaltsforderung ohne Bedingung (Datei 0x44E3F → DGROUP 0xE1A4).
        using (Draws.Scope(DrawScopes.MainMenu))
            _game.DrawContractTurnFactor();
        return true;
    }
}
