namespace EishockeyManager.Core;

/// <summary>Was die Spielerwert-Funktion 0x118:0x70 liefert (Bit 0 ihres zweiten Arguments).</summary>
public enum PlayerValueKind
{
    /// <summary>Wert/Kaufpreis (Bit 0 = 0): Kaderplatz +0x2C, Highscore, Werbebewertung, Angebote, Versicherung.</summary>
    Price = 0,

    /// <summary>Monatliches Gehalt (Bit 0 = 1): Kaderplatz +0x28, Vertragsverhandlung.</summary>
    Salary = 1,
}

/// <summary>
/// Eingänge der Spielerwert-Funktion in den Feldern des Originals: Kaderplatz (0x34 Byte, DGROUP 0x5DC3 + 0x618 · Satz +
/// 0x34 · Platz), Spielerpool (33 Byte, <c>far:8253</c>) und DGROUP 0xED8. Bytes werden als 0–255, Wörter als 0–65535
/// erwartet; größere Werte schneidet <c>PlayerValue.Compute</c> wie das Original ab.
/// </summary>
public readonly record struct PlayerValueInputs
{
    /// <summary>5-Minuten-Strafen, Kaderplatz +0x00 (Byte).</summary>
    public int Penalties5 { get; init; }

    /// <summary>2-Minuten-Strafen, Kaderplatz +0x01 (Byte).</summary>
    public int Penalties2 { get; init; }

    /// <summary>
    /// Tore im ersten Wettbewerb (Liga), Kaderplatz +0x03 (Byte), Gewicht 30. Beim Torhüter führt das Original dort die Gegentore; im Spiel
    /// steht hier 0 (<c>PlayerValueRule</c>).
    /// </summary>
    public int Goals0 { get; init; }

    /// <summary>Tore im zweiten Wettbewerb, Kaderplatz +0x04 (Byte), Gewicht 30.</summary>
    public int Goals1 { get; init; }

    /// <summary>Tore im dritten Wettbewerb, Kaderplatz +0x05 (Byte), Gewicht 40.</summary>
    public int Goals2 { get; init; }

    /// <summary>Tendenz 30–68 (Kaderplatz +0x0E; Anzeige (Wert − 30) / 13: Fallend, Konstant, Steigend).</summary>
    public int Trend { get; init; }

    /// <summary>Erste Stärke (Kondition), Kaderplatz +0x10 (Byte).</summary>
    public int Condition { get; init; }

    /// <summary>Zweite Stärke (Technik), Kaderplatz +0x11 (Byte). Die Form (+0x12) geht nicht ein.</summary>
    public int Technique { get; init; }

    /// <summary>
    /// Kaderplatz +0x1C (Wort), Gewicht 50: laut <c>docs/formate/spielstand-original.md</c> (FILE07) die Spiele für den
    /// jetzigen Verein (nach einem Kauf 0) – nicht „Spiele im ersten Wettbewerb“ (die stehen in +0x06–+0x08; SW-02).
    /// </summary>
    public int Games0 { get; init; }

    /// <summary>Kaderplatz +0x1E (Wort), Gewicht 20: Pokalspiele beim jetzigen Verein ([ORIGINAL] A135, FILE38 → FILE39).</summary>
    public int Games1 { get; init; }

    /// <summary>Kaderplatz +0x20 (Wort), Gewicht 30: Europapokalspiele beim jetzigen Verein ([ORIGINAL] A135, Feldfolge).</summary>
    public int Games2 { get; init; }

    /// <summary>
    /// Verein, der ein Angebot für den Spieler abgegeben hat (Kaderplatz +0x09 Bit 0x80 gesetzt, Verein in +0x16), oder null.
    /// </summary>
    public int? OfferClub { get; init; }

    /// <summary>Alter, Spielerpool +0x14 (Byte).</summary>
    public int Age { get; init; }

    /// <summary>Torhüter (Rollenwert Spielerpool +0x18 = 0).</summary>
    public bool Goalkeeper { get; init; }

    /// <summary>Spielklasse des Vereins (Spielerpool +0x1D über 0x34FD5, <c>CupClass.Of</c>): 1, 2 oder 4.</summary>
    public int ClubClass { get; init; }

    /// <summary>„5 − Level“ (DGROUP 0xED8); nur beim Gehalt von Belang.</summary>
    public int LevelValue { get; init; }
}
