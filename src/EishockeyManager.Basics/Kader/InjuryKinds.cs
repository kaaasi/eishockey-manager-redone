namespace EishockeyManager.Core;

/// <summary>Verletzungsarten des Originals (Kaderplatz +0x17).</summary>
public static class InjuryKinds
{
    /// <summary>Art nicht bekannt (Spielstände vor Schema 23, noch nie verletzt). [REMAKE] Das Original hat kein solches Merkmal (0).</summary>
    public const int Unknown = -1;

    /// <summary>
    /// [ORIGINAL] Namen der 28 Arten, Zeigertabelle DGROUP 0xA00 (je 4 Byte; Zeichensatz des Spiels: „{“ = ä, „}“ = ü,
    /// „~“ = ß). Index wie die Tabellen 0x181/0x1B9 der Verletzung 0x05B1A.
    /// </summary>
    internal static readonly string[] Names =
    [
        "Schädelbruch", "Kahnbeinbruch", "Gehirnerschütterung", "Fingerbruch", "Kieferbruch", "Meniskuskorbhenkelriß",
        "Zehenbruch", "Kniescheibenbruch", "Oberschenkelzerrung", "Augenverletzung", "Wirbelsäulenverdrehung",
        "Achillessehnenriß", "Bänderdehnung", "Mittelfußknochenbruch", "Lungenriß", "Fersenbruch", "Handrückenbruch",
        "Handrückenverletzung", "Schultergelenkprellung", "Nierenriß", "Rippenprellung", "Rippenbruch",
        "Schilddrüsenerkrankung", "Blutvergiftung", "Lebererkrankung", "Blinddarmoperation", "Mandeloperation",
        "Darmerkrankung",
    ];

    /// <summary>Name der Art oder null außerhalb 0 … 27.</summary>
    public static string? Name(int kind) => kind >= 0 && kind < Names.Length ? Names[kind] : null;
}
