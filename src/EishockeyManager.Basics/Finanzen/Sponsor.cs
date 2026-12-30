namespace EishockeyManager.Core;

/// <summary>
/// Werbeflächen im Bildschirm Werbung (kb\151). [ORIGINAL] Das Original führt elf Flächen je Manager (Verträge DGROUP
/// 0xC15B + 0x6E · Manager, 10 Byte je Fläche): 0–6 Banden, 7 Trikot, 8 Fernsehen, 9 und 10 die beiden Tafeln auf
/// dem Eis; Angebote je Art k (0xC313 + 0x1F4 · Manager + 0x64 · k): 0 Bande, 1 Trikot, 2 Fernsehen, 3 und 4 Eis
/// (Lesen der Art 4: <see cref="Sponsoring.OfferFrom"/>).
/// </summary>
public enum AdSlotKind
{
    /// <summary>Sieben Bandenfelder oben.</summary>
    Bande,

    /// <summary>Erste Tafel auf dem Eis (Fläche 9): nur mit Überdachung HALLE (0x2B56A).</summary>
    Eisflaeche,

    /// <summary>Trikotwerbung (Spieler links).</summary>
    Trikot,

    /// <summary>Fernsehvertrag (Fernseher links unten), fünf Sender.</summary>
    Fernsehen,

    /// <summary>Zweite Tafel auf dem Eis (Fläche 10): nur mit Kühlanlage 'MEGAFROST' (0x2B579).</summary>
    Eisflaeche2,
}

/// <summary>Werbefläche: Art und – bei Banden – Feld 0–6.</summary>
public readonly record struct AdSlot(AdSlotKind Kind, int Index = 0)
{
    public override string ToString() => Kind == AdSlotKind.Bande ? $"Bande {Index + 1}" : Kind.ToString();
}

/// <summary>Werbepartner: zehn Firmen (Bande, Eis, Trikot) und fünf Fernsehsender. Texte aus em.exe.</summary>
public sealed record Sponsor(string Name, bool IsTelevision, string InfoTitle, IReadOnlyList<string> Info)
{
    public static readonly IReadOnlyList<Sponsor> Companies =
    [
        new("JWE Service GmbH", false, "J.W.E. Service GmbH",
            ["Telekommunikation vom Fachbetrieb.", "Telefone, Anrufbeantworter, Telefax", "Beratung - Verkauf - Installation", "Telefon/Fax: 0511/602094"]),
        // [ORIGINAL] Aufteilung Titel/Zeilen bei CCH und KRON wie bei JWE und Herrenhäuser: Zeigertabelle DGROUP 0x10A1, je Firma 5 Zeiger, Zeile 0 = Titel (Datei 0x2BD79).
        new("CCH", false, "Computer Center Holstein",
            ["Ihr Lieferant fuer PCs und PC Zubehoer", "Max-Planck-Str. 9", "2420 Eutin", "Tel.: 04521-74300"]),
        new("Korona Soft", false, "", ["Der Computerspiele Blitzversand", "Tel.: 05241-1828"]),
        new("PC Games", false, "",
            ["Jeden Monat neu! Spieletests, Insiderberichte und alles", "rund um MS-DOS kompatible Rachnersysteme!", "Jeden Monat neu mit randvoller Coverdisk an Ihrem Kiosk!"]),
        new("Amiga Games", false, "",
            ["Jeden Monat neu! Spieletests, Insiderberichte und alles", "rund um den Amiga! Jeden Monat neu mit randvoller", "Coverdisk an Ihrem Kiosk!"]),
        new("Rushware", false, "", ["Deutschlands Top Computer- und Videospiel Vertrieb", "Rushware - Online with the trend"]),
        new("Herrenhäuser", false, "Herrenhäuser Brauerei Hannover",
            ["Gegr. 1868. Bedeutendste Privatbrauerei Norddeutschlands.", "Seit vielen Generationen in Privatbesitz.", "Produkte: Pils und Diplomat.", "Das Pils, das noch 90 Tage reift."]),
        new("Play Time", false, "", ["Monatlich erscheinende Fachzeitschrift für alle", "Computer- und Videospielsysteme"]),
        new("Software 2000", false, "", ["Publisher für anspruchsvolle Software", "Hotline : 04521-800444", "Mailbox : 04521-800447"]),
        new("KRON Soft", false, "KrOn Software",
            ["Gegr. 1988. Bescheidendstes Programmierteam Deutschlands.", "Besteht aus: Werner Krahe und Jens Onnen.", "Würden uns freuen, wenn Sie dieses", "Spielchen ORIGINAL (legal) erworben haben..."]),
    ];

    internal static readonly IReadOnlyList<Sponsor> Stations =
    [
        new("ARB", true, "", []),
        new("4 SAT", true, "", []),
        new("SET 1", true, "", []),
        new("LTR minus", true, "", []),
        new("premium", true, "", []),
    ];

    /// <summary>Mögliche Partner einer Werbefläche (Fernsehen: Sender, sonst Firmen).</summary>
    public static IReadOnlyList<Sponsor> For(AdSlotKind kind) => kind == AdSlotKind.Fernsehen ? Stations : Companies;
}

/// <summary>Ergebnis eines Klicks auf einen abgelaufenen Vertrag mit Option.</summary>
public enum RenewalOutcome
{
    /// <summary>Kein Vertrag, der auf Verhandlung wartet.</summary>
    None,

    /// <summary>„Möchten Sie den Vertrag mit … verlängern ?“ – Antwort mit <see cref="FinanceModule.AnswerRenewal"/>.</summary>
    Question,

    /// <summary>„Die Firma … wird den Vertrag nicht verlängern.“ – Vertrag gelöscht.</summary>
    Declined,
}
