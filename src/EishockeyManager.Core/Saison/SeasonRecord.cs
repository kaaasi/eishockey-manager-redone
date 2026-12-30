namespace EishockeyManager.Core;

/// <summary>An diesem Tag wurden Spiele eines Wettbewerbs ausgetragen.</summary>
/// <param name="Day">Spieltag.</param>
/// <param name="Competition">Wettbewerb.</param>
/// <param name="ManagerInvolved">Spielt ein Verein eines Managers (bzw. das Nationalteam des Bundestrainers)?</param>
/// <param name="GroupTables">
/// Tabellen beider WM-Gruppen nach einem Gruppentermin (Stand dieses Tages), wenn der Schalter „WM-Spiele“ an ist. [ORIGINAL] Datei
/// 0x30FEE–0x3100D: bei DGROUP 0x229 nacheinander 0x2F5B6 für Gruppe 1 und 2, nach den Spielen und dem Eintrag der Ergebnisse.
/// </param>
public sealed record MatchesStep(int Day, Competition Competition, bool ManagerInvolved, IReadOnlyList<IReadOnlyList<TableRow>>? GroupTables = null)
    : SeasonStep(Day);

/// <summary>
/// Meldung zu Laufbahnende oder Invalidität, die das Fenster „Saisonende“ des Managers <paramref name="Manager"/> zeigt und dann vergisst
/// (<see cref="FinanceModule.ShowAtSeasonEnd"/>). Steht nicht im Posteingang und nicht im Spielstand.
/// </summary>
public sealed record SeasonEndMessageStep(int Day, int Manager, Message Message) : SeasonStep(Day);

/// <summary>
/// Schnittstelle für weitere Wettbewerbe (DEB-Pokal, Europapokal, WM – Paket <c>wettbewerbe</c>).
/// Registrierte Wettbewerbe (<see cref="SeasonModule.Competitions"/>) werden an ihren Kalendertagen aufgerufen.
/// </summary>
internal interface ISeasonCompetition
{
    Competition Kind { get; }

    /// <summary>Kalenderkennung der Spieltage, z. B. <see cref="DayEvents.DebCup"/>.</summary>
    DayEvents Days { get; }

    /// <summary>Titel, den der Sieger am Saisonende erhält, oder null.</summary>
    Title? Title { get; }

    /// <summary>Neue Saison: Auslosung, Teilnehmer …</summary>
    void StartSeason(GameState game);

    /// <summary>Spiel eines Vereins an diesem Tag (für Infoleiste und die Frage, ob „und tschüß…“ hier anhält).</summary>
    (int Opponent, bool Home)? MatchOn(GameState game, int day, int club);

    /// <summary>Spielt alle Spiele des Tages; darf Banner und Pokalfotos in <paramref name="steps"/> eintragen.</summary>
    void PlayDay(GameState game, int day, List<SeasonStep> steps);

    /// <summary>Sieger des Wettbewerbs dieser Saison oder null.</summary>
    int? Winner { get; }
}
