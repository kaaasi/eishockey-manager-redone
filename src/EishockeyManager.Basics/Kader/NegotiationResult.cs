namespace EishockeyManager.Core;

/// <summary>Ergebnis einer Vertragsverhandlung (Meldungen aus em.exe, Dialog 0x4A1DB).</summary>
public enum NegotiationResult
{
    /// <summary>Vertrag geändert; der Dialog schließt ohne Meldung.</summary>
    Accepted,

    /// <summary>„… ist nicht an Ihrem Angebot interessiert.“ (DGROUP 0x148D–0x1497, Datei 0x4ACFE).</summary>
    NotInterested,

    /// <summary>„… ist im Moment nicht verhandlungsbereit.“ – Sperre nach einer gescheiterten Verhandlung (0x4A704).</summary>
    NotWilling,

    /// <summary>„… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ (Kaderplatz +0x18 Bit 0x80, 0x4A6C7).</summary>
    Retiring,

    /// <summary>„… ist leider von … nur ausgeliehen.“ (Kaderplatz +0x0C, 0x4A692).</summary>
    Loaned,

    /// <summary>„SOOOO lange verpflichtet sich kein Eishockey-Spieler !“ – mehr als 4 Jahre (0x4AB93).</summary>
    TooLong,

    /// <summary>„So dumm ist … leider nicht...“ – kürzer als der laufende Vertrag (0x4AC75).</summary>
    TooShort,

    /// <summary>„Dieser Betrag ist nicht erlaubt (unfair) !“ – [REMAKE] negative Eingabe eines Aufrufers ohne Fenster; das Fenster nimmt „0“ an.</summary>
    Unfair,
}
