namespace EishockeyManager.Core;

/// <summary>Wettbewerbe einer Saison (Texte im Original: „Liga“, „DEB-Pokal“, „Europapokal“, „Play-Off“ …).</summary>
public enum Competition
{
    League,
    DebCup,
    EuropeanCup,
    WorldCup,

    /// <summary>Play-Offs um die Deutsche Meisterschaft.</summary>
    Playoffs,

    /// <summary>Aufstiegsrunden zwischen den Ligen.</summary>
    Relegation,
}

/// <summary>Titel, die am Saisonende angezeigt werden.</summary>
public enum Title
{
    WorldChampion,
    CupWinner,
    GermanChampion,
    EuropeanCupWinner,
}

/// <summary>Ereignisse eines Managers in der Saison (Symbole aus kb\13 im Fenster „Saisonende“).</summary>
public enum SeasonEvent
{
    Promotion,
    Relegation,
    GermanChampion,
    CupWinner,
    EuropeanCupWinner,

    // Einzelprämien des Saisonendes (Datei 0x27184–0x2725D), siehe StatisticsModule.SinglePremiumEvents.
    /// <summary>Bester Torhüter der eigenen Liga im Kader (Symbol 12).</summary>
    BestGoalie,

    /// <summary>Topscorer der eigenen Liga im Kader (Symbol 3).</summary>
    TopScorer,

    /// <summary>Erster der Fair-Play-Tabelle der eigenen Liga (Symbol 13).</summary>
    FairPlay,

    /// <summary>
    /// Zwangsabstieg wegen Schulden, Statusbit 0x04 (Symbol 0, Tabelle DGROUP 0x4B2E, S-K3,
    /// <see cref="SeasonModule.InsertForcedRelegation"/>). Steht anstelle der Pfeile.
    /// </summary>
    ForcedRelegation,

    /// <summary>
    /// Ein Junior rückt am Saisonende in den Kader (Symbol 9, je Neuzugang einmal). [ORIGINAL] Fenster
    /// „Saisonende“ 0x26F20, Datei 0x27302–0x2730F, nach den Einzelprämien; <see cref="FinanceModule.JoinSeasonEndYouth(Manager, int)"/>.
    /// Ohne Prämie.
    /// </summary>
    YouthJoined,

    /// <summary>
    /// Ein Spieler des Kaders beendet seine Laufbahn oder ist Sportinvalide (Symbol 11, einmal je Manager an fester Stelle;
    /// Datei 0x27677–0x2768E). Ohne Prämie.
    /// </summary>
    CareerEnded,
}

/// <summary>
/// Platz, den der Tausch einer Aufstiegsrunde einem Verein der unteren Liga zuweist (A665): Der Verein <paramref name="Club"/> nimmt den
/// Listenplatz von <paramref name="Slot"/> in der Liga <paramref name="Lower"/> ein. Nur gespeichert, wenn der Tausch einen Verein
/// <b>innerhalb</b> der unteren Liga verschiebt (Zwangsabsteiger schon unter den Plätzen 3/4 der Gruppentabelle).
/// </summary>
public sealed record InnerMove(League Lower, int Slot, int Club);

/// <summary>Abschneiden eines Managers in einer Saison (Fenster „Saisonende“).</summary>
public sealed record ManagerSeasonResult(int Manager, int Club, League League, int Rank, long Premium, IReadOnlyList<SeasonEvent> Events);

/// <summary>Ergebnis einer abgeschlossenen Saison – Grundlage für „Saisonende“ und den Verlauf (Statistiken → Verein).</summary>
public sealed class SeasonRecord
{
    public required int Season { get; init; }

    /// <summary>Abschlusstabellen der Hauptrunde (Vereinsindizes, Platz 1 zuerst).</summary>
    public required IReadOnlyDictionary<League, IReadOnlyList<int>> FinalTables { get; init; }

    /// <summary>Titelträger; fehlt ein Titel (Wettbewerb nicht ausgetragen), zeigt das Original „Wer weiß...“ (nur beim Weltmeister im Modus „nur Fahne“, Datei 0x4C994–0x4C9B2).</summary>
    public IReadOnlyDictionary<Title, int> Titles => WritableTitles;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Titles"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Titles))]
    internal Dictionary<Title, int> WritableTitles { get; } = [];

    /// <summary>Vereine, die in der nächsten Saison neu in dieser Liga spielen, weil sie aufgestiegen sind
    /// (für die Oberliga: neu aus der Regionalliga). Im Original grün mit Pfeil nach oben.</summary>
    internal Dictionary<League, List<int>> PromotedInto { get; } = Enum.GetValues<League>().ToDictionary(l => l, _ => new List<int>());

    /// <summary>Vereine, die in der nächsten Saison neu in dieser Liga spielen, weil sie abgestiegen sind (rot, Pfeil nach unten).</summary>
    internal Dictionary<League, List<int>> RelegatedInto { get; } = Enum.GetValues<League>().ToDictionary(l => l, _ => new List<int>());

    /// <summary>
    /// Platzverschiebungen innerhalb der unteren Liga einer Aufstiegsrunde (A665, [ORIGINAL] Platztausch 0x36169, Datei 0x5636D);
    /// bestimmen die Startordnung und Satzfolge der Folgesaison (<c>LeagueTable.SuccessorOrder</c>). Meist leer.
    /// </summary>
    internal List<InnerMove> InnerMoves { get; } = [];

    /// <summary>Vereine, die die Oberliga verlassen (ohne Liga in der nächsten Saison).</summary>
    internal List<int> LeftOberliga { get; } = [];

    public IReadOnlyList<ManagerSeasonResult> Managers => WritableManagers;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Managers"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Managers))]
    internal List<ManagerSeasonResult> WritableManagers { get; } = [];

    /// <summary>
    /// Stand der Abschlusstabelle für Statusbit 0x40: Steht der Verein unter den ersten fünf der 1. Liga (Plätze 1–5 der Bundesliga)?
    /// Abgeleitet, nicht gespeichert – die Abschlusstabelle liegt schon im Spielstand (siehe <see cref="SeasonModule.HasTopFiveStatus"/>).
    /// </summary>
    public bool IsTopFive(int club) => FinalTables[League.Bundesliga].Take(5).Contains(club);

    /// <summary>Liga eines Vereins in der nächsten Saison nach Auf- und Abstieg.</summary>
    public League? NextLeague(int club, League? current)
    {
        foreach (var league in Enum.GetValues<League>())
            if (PromotedInto[league].Contains(club) || RelegatedInto[league].Contains(club))
                return league;
        return LeftOberliga.Contains(club) ? null : current;
    }
}

/// <summary>Ein Schritt, den die Oberfläche nach „und tschüß…“ anzeigt.</summary>
public abstract record SeasonStep(int Day);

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

/// <summary>Banner wie „Play-Off / Aufstiegsrunden“ oder „Europacup“.</summary>
public sealed record BannerStep(int Day, string Text) : SeasonStep(Day);

/// <summary>Meisterfoto (kb\16) mit Titel und Sieger.</summary>
public sealed record TrophyStep(int Day, Title Title, int Club) : SeasonStep(Day);

/// <summary>
/// Ein Manager ist ausgeschieden. erzeugt die Zeitleiste diesen Schritt nicht mehr: Das Original kennt keine
/// Entlassung wegen Schulden (<c>SeasonFlow.Zwangsabstieg.cs</c>); der Typ bleibt für die Oberfläche (<c>MatchDayScreen</c>).
/// </summary>
public sealed record DismissalStep(int Day, int Manager) : SeasonStep(Day);

/// <summary>Saisonende erreicht: Bildschirm „Saisonende“, danach Fenster mit dem eigenen Abschneiden.</summary>
public sealed record SeasonEndStep(int Day) : SeasonStep(Day);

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
