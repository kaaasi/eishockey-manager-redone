namespace EishockeyManager.Core;

/// <summary>
/// Rekorde eines Teams im Gegner-Fenster (em.exe 0x128:0x2A, Datei 0x4D385): je Team acht Wörter in DGROUP 0xBD0F +
/// 0x10 · Verein + 2 · Art und der Gegner dazu in DGROUP 0xBB0F + 8 · Verein + Art.
/// </summary>
public enum TeamRecordKind
{
    /// <summary>„Höchster H-Sieg“: größte Differenz Heimtore − Gasttore als Heimteam (Wort = Heim · 256 + Gast).</summary>
    HomeWin = 0,

    /// <summary>„Höchste H-Niederl.“ – das Original trägt sie nie ein (siehe <see cref="TeamRecords.Update"/>).</summary>
    HomeLoss = 1,

    /// <summary>„Erzielte H-Tore“: meiste eigene Tore als Heimteam (Wort = Tore · 256).</summary>
    HomeGoalsFor = 2,

    /// <summary>„Kassierte H-Tore“: meiste Gegentore als Heimteam (Wort = Tore).</summary>
    HomeGoalsAgainst = 3,

    /// <summary>„Höchster A-Sieg“ – das Original trägt ihn nie ein (siehe <see cref="TeamRecords.Update"/>).</summary>
    AwayWin = 4,

    /// <summary>„Höchste A-Niederl.“: größte Differenz Heimtore − Gasttore als Gastteam (Wort = Heim · 256 + Gast).</summary>
    AwayLoss = 5,

    /// <summary>„Erzielte A-Tore“: meiste eigene Tore als Gastteam (Wort = Tore).</summary>
    AwayGoalsFor = 6,

    /// <summary>„Kassierte A-Tore“: meiste Gegentore als Gastteam (Wort = Tore · 256).</summary>
    AwayGoalsAgainst = 7,
}

/// <summary>Arten der Spiele, die im Original über die Ergebniseintragung 0x50283 laufen (Wettbewerbscode DGROUP 0xD0C2).</summary>
public enum NationalMatchKind
{
    /// <summary>WM-Gruppenspiel (Code 8): Kopf-an-Kopf-Liste, Rekorde, Serien und Bilanz.</summary>
    WorldCupGroup,

    /// <summary>WM-Endrunde (Code 10, Datei 0x31017 → 0x128:0x5C): nur die Kopf-an-Kopf-Liste.</summary>
    WorldCupKnockout,

    /// <summary>Freundschaftsspiel des Bundestrainers (Code 0xD, Datei 0x30390 → 0x128:0x5C): nur die Kopf-an-Kopf-Liste.</summary>
    Friendly,
}

/// <summary>Rechenregeln der Rekorde.</summary>
public static class TeamRecords
{
    /// <summary>[ORIGINAL] Tabellengröße 64 Teams (Vereine 0–51, Länder 52–63).</summary>
    public const int Teams = 64;

    public const int Kinds = 8;

    public static int Index(int club, TeamRecordKind kind) => Kinds * club + (int)kind;

    /// <summary>
    /// [ORIGINAL] Datei 0x51133 (Argumente Verein, Art, a, b, Modus, s, t, Gegner): alter Wert H = Wort / 256, L = Wort mod 256;
    /// verglichen werden a · s − b · t und H · s − L · t als <b>vorzeichenlose</b> 16-Bit-Zahlen (<c>jna</c>/<c>jnc</c>); Modus 0
    /// übernimmt einen echt größeren, Modus ≠ 0 einen echt kleineren Wert. Dann Wort = (a · s) · 256 + b · t' mit t' = 1 bei
    /// t &lt; 0, sonst t, und Gegner = <paramref name="opponent"/>. Weil ein leerer Eintrag 0 ist und jede Niederlagen-Differenz
    /// vorzeichenlos größer, bleiben die Arten mit Modus ≠ 0 (H-Niederlage, A-Sieg) im Original immer leer.
    /// </summary>
    internal static void Update(int[] words, int[] opponents, int club, TeamRecordKind kind, int a, int b, bool lowest, int s, int t, int opponent)
    {
        var i = Index(club, kind);
        var old = words[i];
        var high = old >> 8 & 0xFF;
        var low = old & 0xFF;
        var candidate = (ushort)(a * s - b * t);
        var current = (ushort)(high * s - low * t);
        if (lowest ? candidate >= current : candidate <= current)
            return;
        var factor = t < 0 ? 1 : t;
        words[i] = (ushort)((a * s << 8) + b * factor);
        opponents[i] = opponent;
    }

    /// <summary>
    /// [ORIGINAL] Ergebnis eines Spiels in die Rekorde beider Teams (Aufrufe in 0x50283 bei Code 7 und 8, Datei 0x503A4–0x50438,
    /// 0x50680–0x506BA, 0x50AD0–0x50B07): Tore (H 2, A 7, H 3, A 6) immer; bei Heimsieg H-Sieg des Heimteams und
    /// A-Niederlage des Gastes (Modus 0, s = t = 1); bei Auswärtssieg H-Niederlage des Heimteams und A-Sieg des Gastes
    /// (Modus 1). Unentschieden zählt nur bei den Toren.
    /// </summary>
    internal static void Enter(int[] words, int[] opponents, int home, int away, int hg, int ag)
    {
        Update(words, opponents, home, TeamRecordKind.HomeGoalsFor, hg, ag, false, 1, 0, away);
        Update(words, opponents, away, TeamRecordKind.AwayGoalsAgainst, hg, ag, false, 1, 0, home);
        Update(words, opponents, home, TeamRecordKind.HomeGoalsAgainst, hg, ag, false, 0, -1, away);
        Update(words, opponents, away, TeamRecordKind.AwayGoalsFor, hg, ag, false, 0, -1, home);
        if (hg > ag)
        {
            Update(words, opponents, home, TeamRecordKind.HomeWin, hg, ag, false, 1, 1, away);
            Update(words, opponents, away, TeamRecordKind.AwayLoss, hg, ag, false, 1, 1, home);
        }
        else if (hg < ag)
        {
            Update(words, opponents, home, TeamRecordKind.HomeLoss, hg, ag, true, 1, 1, away);
            Update(words, opponents, away, TeamRecordKind.AwayWin, hg, ag, true, 1, 1, home);
        }
    }
}
