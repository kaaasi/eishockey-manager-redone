namespace EishockeyManager.Core;

/// <summary>Was an einem Tag der Saison stattfindet (Bitmaske wie in der Kalendertabelle von em.exe).</summary>
[Flags]
public enum DayEvents : byte
{
    None = 0,

    /// <summary>Ligaspieltag. Das Original setzt drei Bits (vermutlich je Liga eins); alle Ligen spielen gemeinsam.</summary>
    League = 7,
    DebCup = 8,
    WorldCup = 16,
    EuropeanCup = 32,

    /// <summary>Play-Off und Aufstiegsrunden.</summary>
    Playoffs = 64,

    /// <summary>Markierung 255: Ende der Vereinssaison (13. April) bzw. Saisonende (29. April).</summary>
    SeasonEnd = 255,
}

public sealed record MatchResult(League League, int MatchDay, int Home, int Away, int HomeGoals, int AwayGoals)
{
    public bool Involves(int club) => Home == club || Away == club;

    /// <summary>Ergebnis aus Sicht eines Vereins: (eigene Tore, Gegentore, Heimspiel).</summary>
    public (int For, int Against, bool Home) For(int club) =>
        club == Home ? (HomeGoals, AwayGoals, true) : (AwayGoals, HomeGoals, false);
}

public enum TableView
{
    Heim,
    Gesamt,
    Auswaerts,
}
