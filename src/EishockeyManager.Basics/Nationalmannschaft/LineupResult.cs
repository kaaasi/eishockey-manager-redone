namespace EishockeyManager.Core;

/// <summary>Ergebnis einer Änderung an der Aufstellung eines Vereins oder des Nationalteams (Meldungstexte aus em.exe).</summary>
public enum LineupResult
{
    /// <summary>Spieler steht auf dem Platz.</summary>
    Assigned,

    /// <summary>„eingesetzt“ umgeschaltet (Kaderliste).</summary>
    Dressed,

    /// <summary>nicht mehr „eingesetzt“ (Kaderliste).</summary>
    Undressed,

    /// <summary>Nichts geändert (z. B. Klick auf einen aufgestellten Spieler in der Liste).</summary>
    Unchanged,

    /// <summary>Spieler ist nicht im WM-Kader.</summary>
    NotInSquad,

    /// <summary>„… ist verletzt.“</summary>
    Injured,

    /// <summary>„… noch gesperrt !“</summary>
    Suspended,

    /// <summary>„Der darf da / nicht rein !“ – falsche Art für den Platz.</summary>
    WrongRole,

    /// <summary>„Schon 22 Mann / im Team !“ – <see cref="NationalCoach.MaxDressed"/> bzw. <see cref="Club.MaxDressed"/> erreicht.</summary>
    RosterFull,

    /// <summary>„Kein / Platz mehr !“ – in der gewählten Reihe ist kein Platz der Art mehr frei (Datei 0x414BC–0x414C6).</summary>
    NoRoom,

    /// <summary>„Keine Reihe / ausgewählt !“ – Spieler angeklickt, ohne vorher eine Reihe zu wählen (Datei 0x40E77, DGROUP 0x1221).</summary>
    NoLineSelected,

    /// <summary>Spieler aus seinem Platz genommen (Klick auf einen Aufgestellten in der Kaderliste, Datei 0x40F7C–0x4116F).</summary>
    TakenOut,

    /// <summary>
    /// „Schon 6 Feldspieler / auf dem Eis !“ – Torhüter in die Torhüterreihe, während der sechste Feldspielerplatz offen ist (Datei
    /// 0x40EF7, <see cref="Lineup.SixthSkaterOpen"/>).
    /// </summary>
    SixSkaters,
}
