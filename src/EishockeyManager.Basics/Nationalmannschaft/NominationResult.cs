namespace EishockeyManager.Core;

/// <summary>Ein Freundschaftsspiel der „WM Vorbereitung“ (Heim, Gast, Ergebnis) und der Wertebonus für den Kader.</summary>
public sealed record FriendlyMatch(int Home, int Away, int HomeGoals, int AwayGoals, int Bonus);

/// <summary>Ergebnis eines Klicks in „Spieler in WM-Kader“.</summary>
public enum NominationResult
{
    Added,
    Removed,

    /// <summary>[ORIGINAL] Schon 29 Spieler im Kader (Datei 0x3CAD5: Zähler &gt; 28 → abgelehnt, ohne Meldung).</summary>
    SquadFull,

    /// <summary>[ORIGINAL] Ausländer (Pool +0x13 ≠ 0): der Klick bewirkt nichts, ohne Meldung (Datei 0x3C952–0x3C95A).</summary>
    Foreigner,
}

/// <summary>Ergebnis einer Vereinbarung in „WM Vorbereitung“.</summary>
public enum FriendlyResult
{
    Played,

    /// <summary>„Nicht mehr als / 8 Freundschaftsspiele“.</summary>
    TooMany,

    /// <summary>„Sie haben nicht / genug Geld !“</summary>
    NotEnoughMoney,

    /// <summary>Das eigene Land ist gesperrt (kein Spiel, keine Meldung).</summary>
    OwnNation,
}
