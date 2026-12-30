namespace EishockeyManager.Core;

/// <summary>Ausbaubereiche des Stadions in der Reihenfolge des Bildschirms Stadion (Texte aus em.exe).</summary>
public enum StadiumFeature
{
    Ueberdachung,
    Anzeigetafel,
    Kuehlanlage,
    Sitzkomfort,
    Zustand,
    Verkehrsanbindung,
    Gastronomie,
    Kino,
    Bowlingbahn,
}

/// <summary>Was gerade gebaut wird: ein Ausbaubereich oder Plätze.</summary>
public enum StadiumProject
{
    Feature,
    Sitzplaetze,
    Stehplaetze,
}

/// <summary>
/// Angebot der Baufirma nach Klick auf „ausbauen“ (Frage „Möchten Sie Ihr Stadion ausbauen ?“). <see cref="Target"/> =
/// Zielstufe bzw. Zahl der 500er-Schritte, <see cref="Cost"/> vor Rabatt, <see cref="Weeks"/> = angezeigte Bauzeit („ca.“).
/// </summary>
public sealed record StadiumQuote(StadiumProject Project, StadiumFeature Feature, int Target, long Cost, int Weeks, int Discount)
{
    /// <summary>[ORIGINAL] Datei 0x3E389 ff.: Kosten −= Kosten · r / 100 (ganzzahlig).</summary>
    public long DiscountedCost => Cost - Cost * Discount / 100;
}
