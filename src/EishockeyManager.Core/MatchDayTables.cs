namespace EishockeyManager.Core;

/// <summary>
/// Nach einem Ligaspieltag: Tabellenseiten der Ligen, deren Schalter „Tabelle“ gesetzt ist (<see cref="ReportKind.Table"/>).
/// <see cref="MatchDay"/> ist die Zahl der gespielten Spieltage nach diesem Tag (Titel und Stand der Tabelle),
/// <see cref="Leagues"/> die Ligen in der Reihenfolge der Seiten.
/// </summary>
public sealed record LeagueTablesStep(int Day, int MatchDay, IReadOnlyList<League> Leagues) : SeasonStep(Day);

/// <summary>
/// Automatische Tabelle nach dem Ligaspieltag. [ORIGINAL] em.exe Datei 0x37841–0x378A4 (nach der Minutenschleife 0x37A62 mit
/// den Ergebnisseiten der Minute 60): nur am Ligaspieltag (Wettbewerb [bp+8] = 0) mit Ligamaske [bp+6] ≠ 0; für Liga 0 → 2,
/// sofern die Liga gespielt hat (Bit der Maske), bei Schalter DGROUP 0x21F + 3 · Liga die Tabelle 0x4F78D(Liga, 0) – sie
/// schließt erst mit dem Rechtsklick (Datei 0x501B6: Mausereignis DGROUP 0x5A16 = 3) –, danach <c>inc 0x7A9[Liga]</c>
/// (0x37897). Belegt im Original per DOSBox (<c>docs/analyse/dosbox-belege-1194-1195.md</c>, Bilder
/// <c>file85_skript_et_*</c>): erst alle Ergebnisseiten, dann alle Tabellenseiten in der Ligafolge 1. Liga → 2. Liga →
/// Oberliga; der Schalter wirkt je Liga, auch ohne Manager in der Liga.
/// </summary>
public static class MatchDayTables
{
    /// <summary>Ligen mit Tabellenseite nach dem Spieltag: gespielte Ligen mit gesetztem Schalter, Liga 0 → 2.</summary>
    public static IReadOnlyList<League> After(GameOptions options, IEnumerable<League> playedLeagues)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(playedLeagues);
        return [.. playedLeagues.Distinct().Order().Where(league => options.ShowsReport(ReportKind.Table, league))];
    }
}

public sealed partial class CompetitionModule
{
    /// <summary>
    /// Schritt mit den Tabellenseiten nach dem eben gespielten Ligaspieltag (<see cref="GameState.PlayNextMatchDay"/>), sonst null.
    /// Gespielt hat eine Liga, wenn sie Ergebnisse dieses Spieltags hat (Ligamaske des Originals). Liest nur.
    /// </summary>
    public LeagueTablesStep? LeagueTablesAfterMatchDay(int day)
    {
        var played = _game.Results.Where(r => r.MatchDay == _game.PlayedMatchDays).Select(r => r.League);
        var leagues = MatchDayTables.After(_game.Options, played);
        return leagues.Count == 0 ? null : new LeagueTablesStep(day, _game.PlayedMatchDays, leagues);
    }
}
