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
