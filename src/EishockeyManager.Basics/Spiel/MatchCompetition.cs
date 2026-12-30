namespace EishockeyManager.Core;

/// <summary>Wettbewerb eines Spiels für die Spielberechnung (Regeln und Zähler hängen davon ab).</summary>
public enum MatchCompetition
{
    League,
    Playoff,
    Relegation,
    DebCup,
    EuropeanCup,
    WorldCup,

    /// <summary>
    /// Länder-Freundschaftsspiel des Bundestrainers. [ORIGINAL] Datei 0x30365: Wettbewerbscode DGROUP 0xD0C2 = 0xD (0x30390),
    /// Spieltagsablauf 0x36B5D mit denselben Argumenten wie das WM-Gruppenspiel (Liste 3, Gruppenmaske 8, kein K.-o.;
    /// 0x30395–0x303A2 gegen 0x30F58–0x30F65), aber ohne WM-Merker DGROUP 0x12B (den setzen nur 0x30F4E/0x31012, Anfangswert 0).
    /// Es gelten also die Regeln ohne WM (Torbudget 0x9F5C, Abschluss 0xA484, schneller Weg 0x374EF). Code 0xD prüft keinen
    /// Anzeigeschalter (0x3702E–0x37085 → 0x3731F); weil der Bundestrainer (Manager 5, Verein DGROUP 0x9EDA) mitspielt, setzt
    /// 0x544C0 (aus 0x36F9C) seinen Satz aktiv (DGROUP 0xA729 + 5, Datei 0x545A6) und das Spiel läuft über den Merker
    /// 0x36FEA/0x37028 durch die Minutenschleife 0x37088.
    /// </summary>
    Friendly,
}
