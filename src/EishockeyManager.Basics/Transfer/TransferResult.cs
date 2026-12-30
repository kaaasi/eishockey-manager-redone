namespace EishockeyManager.Core;

/// <summary>Ergebnis von Kauf, Leihe oder Verkauf (Meldungstexte aus em.exe).</summary>
public enum TransferResult
{
    /// <summary>„Ihr Angebot wurde angenommen !“</summary>
    Accepted,

    /// <summary>„Ihr Angebot wurde abgelehnt.“</summary>
    Rejected,

    /// <summary>„Sie haben nicht genug Geld !“</summary>
    NotEnoughMoney,

    /// <summary>„Schon 29 Mann / im Team.“ (DGROUP 0x127D)</summary>
    SquadFull,

    /// <summary>„Schon 3 Spieler auf dem Transfermarkt.“</summary>
    TooManyOwnListings,

    /// <summary>„Schon 11 Mann auf dem Transfermarkt.“</summary>
    MarketFull,

    /// <summary>„Dieser Betrag ist nicht erlaubt (unfair) !“</summary>
    Unfair,

    /// <summary>„Der Transfer findet nicht statt.“ – z. B. zu wenige Spieler einer Art im Kader.</summary>
    Impossible,

    /// <summary>„Angebot wurde bereits abgelehnt.“ – Sperre nach abgelehntem Gebot (DGROUP 0x1219/0x121D, Datei 0x47B01).</summary>
    AlreadyRejected,

    /// <summary>
    /// Der verkaufende Manager wird gefragt („Nehmen Sie das Angebot (…) für … an ?“, Datei 0x47655–0x47743); Antwort mit
    /// <see cref="TransferMarket.AnswerSeller"/>. (A258).
    /// </summary>
    SellerAsked,

    /// <summary>
    /// „Dieser Spieler hört / am Saisonende auf.“ (DGROUP 0x12BD, Kurzmeldung 0x0C0B8). [ORIGINAL] Datei 0x46DD8: „Verkaufen“ eines
    /// Spielers mit Kaderplatz +0x18 Bit 0x80 (<see cref="ContractNotice.Retiring"/>). (A253).
    /// </summary>
    Retiring,

    /// <summary>
    /// „Dieser Spieler ist / nur ausgeliehen.“ (DGROUP 0x11F1, Kurzmeldung 0x0C0B8). [ORIGINAL] Datei 0x47040–0x470E4: Pool +0x1A
    /// ist nicht der Manager (geliehener Spieler). (A253).
    /// </summary>
    OnlyLoaned,
}
