namespace EishockeyManager.Core;

/// <summary>
/// Kategorien des Finanzbuchs (Klick auf Bank/Konto im Bildschirm Finanzen).
/// Reihenfolge wie in <c>docs/anforderungen/bildschirme.md</c>.
/// </summary>
public enum FinanceCategory
{
    Eintritt,
    // „Gastronomie“ entfällt: Das Original kennt keine Gastronomie-Einnahme, nur die Ausbaustufe.
    Sponsoren,
    Transfers,
    Gehaelter,
    Unterhalt,
    Zinsen,
    Training,
    Bau,
    Talentsuche,
    Strafen,
    Freundschaftsspiele,
    Versicherung,
    ManagerKredite,
    Jugend,
    Aktien,

    /// <summary>Saisonprämien für Platzierung und Titel (Bildschirm „Saisonende“).</summary>
    Praemien,
}
