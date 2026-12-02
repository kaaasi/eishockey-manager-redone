using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Sortierung der Feldspieler in „Die besten …“ (Knöpfe TORSCH., VORLEGER, SCORER; Texte DGROUP 0x6B1 ff.).</summary>
public enum SkaterRanking
{
    /// <summary>„TORSCH.“: nur Tore.</summary>
    Goals = 0,

    /// <summary>„VORLEGER“: nur Vorlagen.</summary>
    Assists = 1,

    /// <summary>„SCORER“: Tore + Vorlagen (Vorgabe, auch für die Einzelprämie).</summary>
    Scorer = 2,
}

/// <summary>Eine Zeile der Ranglisten „Die besten …“: Spieler, Verein und Platz innerhalb der eigenen Liste.</summary>
/// <param name="Rank">Platz in der Liste der Feldspieler bzw. Torhüter (ab 1), gezählt über alle Spieler der Liga.</param>
public sealed record PlayerRankingEntry(Player Player, Club Club, int Rank)
{
    public bool IsGoalie => Player.Role == PlayerRole.Goalkeeper;

    /// <summary>Tore der Rangliste (Pool +0x1B, <see cref="PlayerStatistics.RankingGoals"/>): im Managerkader nur Ligatore.</summary>
    public int Goals { get; init; } = Player.Goals;

    /// <summary>Spiele der Rangliste (Pool +0x1C, <see cref="PlayerStatistics.RankingGames"/>): im Managerkader nur Ligaspiele.</summary>
    public int Games { get; init; } = Player.Games;
}

/// <summary>
/// Ranglisten der Spieler (Statistiken → Spieler) und die Einzelprämien „Topscorer“ und „bester Torhüter“
/// (Spur statistiken, #135). [ORIGINAL] em.exe Ov 0xC8, Funktion Datei 0x25E30 (<c>0xC8:0x20</c>, Argument 0 =
/// Bildschirm, 1 = nur Kennungen für das Saisonende 0x5576E):
/// <list type="number">
/// <item>Schlüssel je Spieler des Pools (Datei 0x25F64–0x260B6): Torhüter (Spielerfeld 0x18 = 0) mit mehr als 399
///   Minuten (Feld 0x1F) −(Gegentore · 6000 / Minuten), sonst −99.999 (0xFFFE7961); Feldspieler Tore (Feld 0x1B), bei
///   SCORER zuzüglich Vorlagen (Feld 0x1F), bei VORLEGER nur Vorlagen.</item>
/// <item>Austauschsortierung (Datei 0x25F4E–0x26145): für i = 1 … 198, j = i + 1 … 199 tauschen, wenn Schlüssel j &gt;
///   Schlüssel i oder bei Gleichstand Spiele j (Feld 0x1C) &lt; Spiele i – weniger Spiele stehen also vorn.</item>
/// <item>Aufnahme (Datei 0x26365–0x26414): nur Spieler eines Vereins der Liga des Managers (DGROUP 0x7C6 + 2 · Liga …
///   0x7C7 + 2 · Liga); Feldspieler mit Tore + Vorlagen ≥ 2, Torhüter mit ≥ 399 Minuten (die Sortierung verlangt
///   400, ein Torhüter mit genau 399 Minuten steht mit −99.999 hinten in der Liste).</item>
/// <item>Prämienkennung (Datei 0x26482–0x264D7): ist der erste aufgenommene Feldspieler bzw. Torhüter einer aus dem
///   Verein des Managers am Zug, wird das Byte gesetzt; Rückgabe Feldspieler | Torhüter &lt;&lt; 8 (Datei 0x26D84).</item>
/// </list>
/// [ORIGINAL] #1100 (Spur saisonende, Teil 3; Entscheidung Nutzer E1 = C, A198 entfällt): sortiert werden nur die Plätze des
/// Spielerpools far:8253 (Index 1–199, Ausgangsfolge = Poolindex, Datei 0x25EF4–0x25F12) mit dem Verein Pool +0x1D – Kader
/// der Manager, Transfermarkt und die freien Plätze der Computervereine, nicht die Datenbankkader des Remakes. Vorher
/// kopiert 0x25E30 je Manager die Ligatore der Kaderplätze (+0x03) nach Pool +0x1B (Datei 0x25E6E–0x25EE2): Feldspieler
/// eines Managerkaders zählen nur ihre Ligatore (<see cref="RankingGoals"/>). FILE84 → FILE85: DIETZSCH (Pool 12,
/// ES WEIßWASSER) bester Torhüter der 2. Liga wie <c>file85_03</c>.
/// </summary>
public static class PlayerStatistics
{
    /// <summary>[ORIGINAL] Torhüter kommen ab 400 Minuten in die Sortierung (Datei 0x25FC7: Minuten &gt; 0x18F).</summary>
    public const int GoalieSortMinutes = 400;

    /// <summary>[ORIGINAL] Torhüter werden ab 399 Minuten aufgenommen (Datei 0x263FD: Minuten ≥ 0x18F).</summary>
    public const int GoalieListMinutes = 399;

    /// <summary>[ORIGINAL] Feldspieler werden ab zwei Scorerpunkten aufgenommen (Datei 0x263E4).</summary>
    public const int SkaterListPoints = 2;

    /// <summary>[ORIGINAL] Schlüssel eines Torhüters unter 400 Minuten (Datei 0x26002: 0xFFFE7961).</summary>
    public const long NoGoalieKey = -99_999;

    /// <summary>Sortierschlüssel nach Datei 0x25F64–0x26035 (größer = besser).</summary>
    public static long Key(Player p, SkaterRanking mode) => Key(p, mode, p.Goals);

    /// <summary>Sortierschlüssel mit den Toren <paramref name="goals"/> (Pool +0x1B, <see cref="RankingGoals"/>).</summary>
    public static long Key(Player p, SkaterRanking mode, int goals)
    {
        if (p.Role == PlayerRole.Goalkeeper)
            return p.GoalieMinutes >= GoalieSortMinutes ? -(p.GoalsAgainst * 6000L / p.GoalieMinutes) : NoGoalieKey;
        long key = mode == SkaterRanking.Assists ? 0 : goals;
        if (mode != SkaterRanking.Goals)
            key += p.Assists;
        return key;
    }

    /// <summary>
    /// Tore eines Feldspielers in der Rangliste (Pool +0x1B). [ORIGINAL] Datei 0x25E6E–0x25EE2: für die Spieler der Managerkader
    /// kopiert 0x25E30 Kaderplatz +0x03 (Ligatore) nach Pool +0x1B; Pokal- und Europapokaltore zählen dort nicht. Spieler ohne
    /// Kaderplatz eines Managers tragen alle Tore (0x5028 nach jedem Spieltag, auch im Pokal).
    /// </summary>
    public static int RankingGoals(Player p, bool managerSquad) =>
        managerSquad ? p.Goals - p.CupGoals - p.EuropeGoals : p.Goals;

    /// <summary>
    /// Spiele der Rangliste (Pool +0x1C; Leser Datei 0x26744/0x2674B, Gleichstand 0x260DB). [ORIGINAL] #1161: Im Managerkader steht
    /// dort die Zahl der Ligaspiele (Kaderplatz +0x06; alle FILE*.HOK mit Pokal- oder Europaspielen: 257× gleich +0x06, 0× gleich der
    /// Summe +0x06…+0x08), sonst die Spiele des Poolplatzes.
    /// </summary>
    public static int RankingGames(Player p, bool managerSquad) =>
        managerSquad ? p.SeasonGames(CompetitionSlot.League) : p.Games;

    /// <summary>Steht <paramref name="p"/> in der Rangliste (Datei 0x263D3–0x26405)?</summary>
    public static bool Listed(Player p) => Listed(p, p.Goals);

    private static bool Listed(Player p, int goals) => p.Role == PlayerRole.Goalkeeper
        ? p.GoalieMinutes >= GoalieListMinutes
        : goals + p.Assists >= SkaterListPoints;

    /// <summary>
    /// Alle aufgenommenen Spieler der Liga in der Reihenfolge des Originals, Feldspieler und Torhüter gemischt; der Platz
    /// zählt je Art (Datei 0x26482: Zähler je Art, auch für Zeilen, die die Ansicht „Manager“ ausblendet).
    /// </summary>
    public static IReadOnlyList<PlayerRankingEntry> Ranking(GameState game, League league, SkaterRanking mode)
    {
        var members = game.LeagueClubs(league).Select(c => c.Index).ToHashSet();
        var pool = new List<(Player Player, Club Club, int Goals, int Games)>();
        var withPool = game.TransferMarket.Pool.Count > 0;
        foreach (var (player, club, managerSquad) in Candidates(game))
            if (withPool || members.Contains(club.Index))
                pool.Add((player, club, RankingGoals(player, managerSquad), RankingGames(player, managerSquad)));
        var keys = pool.Select(e => Key(e.Player, mode, e.Goals)).ToArray();
        // [ORIGINAL] Austauschsortierung wie Datei 0x25F4E–0x26145 über alle Plätze (nicht stabil; bei Gleichstand von Schlüssel
        // und Spielen entscheidet die Ausgangsfolge, auch über Spieler anderer Ligen); die Liga prüft erst die Aufnahme.
        for (var i = 0; i < pool.Count; i++)
            for (var j = i + 1; j < pool.Count; j++)
            {
                var better = keys[j] > keys[i] || (keys[j] == keys[i] && pool[j].Games < pool[i].Games);
                if (!better)
                    continue;
                (pool[i], pool[j]) = (pool[j], pool[i]);
                (keys[i], keys[j]) = (keys[j], keys[i]);
            }
        var result = new List<PlayerRankingEntry>();
        int skaters = 0, goalies = 0;
        foreach (var (player, club, goals, games) in pool)
        {
            if (!members.Contains(club.Index) || !Listed(player, goals))
                continue;
            var rank = player.Role == PlayerRole.Goalkeeper ? ++goalies : ++skaters;
            result.Add(new PlayerRankingEntry(player, club, rank) { Goals = goals, Games = games });
        }
        return result;
    }

    /// <summary>
    /// Spieler der Rangliste in Poolreihenfolge mit Verein und der Angabe, ob sie in einem Managerkader stehen.
    /// [ORIGINAL] Pool far:8253, Index 1–199, Verein +0x1D (Datei 0x26365–0x26414). Ein Spieler im Kader eines Vereins zählt für
    /// diesen Verein (Remake: der Platz eines an einen Computerverein verkauften Spielers wird erst zum Saisonwechsel frei,
    /// <see cref="PoolOwner.Taken"/>), sonst der Verein des Platzes.
    /// [APPROX] Ohne Pool (Spielstände vor Spur transfer-vertraege-komplett Teil 5, synthetische Spiele) alle Spieler der Kader
    /// in Vereins- und Kaderreihenfolge (früheres Verhalten, A198).
    /// </summary>
    private static IEnumerable<(Player Player, Club Club, bool ManagerSquad)> Candidates(GameState game)
    {
        var squadOf = new Dictionary<Player, Club>(ReferenceEqualityComparer.Instance);
        foreach (var club in game.Clubs)
            foreach (var p in club.Players)
                squadOf.TryAdd(p, club);
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        if (game.TransferMarket.Pool.Count == 0)
        {
            foreach (var club in game.Clubs.OrderBy(c => c.Index))
                foreach (var p in club.Players)
                    yield return (p, club, managed.Contains(club.Index));
            yield break;
        }
        foreach (var slot in game.TransferMarket.Pool)
        {
            if (slot.Player.Name.Length == 0)
                continue; // Platzhalter ohne Spieler
            if (squadOf.TryGetValue(slot.Player, out var club))
                yield return (slot.Player, club, managed.Contains(club.Index));
            else if (slot.Club >= 0 && slot.Club < game.Clubs.Count)
                yield return (slot.Player, game.Clubs[slot.Club], false);
        }
    }

    /// <summary>
    /// Spieler eines Computervereins im Pool ohne Kaderplatz (frei oder auf dem Markt) in Poolreihenfolge – die Spieler, denen
    /// das Original nach dem Spieltag die Werte gutschreibt. [ORIGINAL] 0x5028 und 0x4DB6 laufen über Pool 1–199 mit Verein
    /// +0x1D = Verein (Datei 0x4DFC–0x4E53, 0x50A9–0x514F), ohne Besitzerprüfung. Vergebene Plätze (Managerkader, an einen
    /// Computerverein verkauft, verloren) zählen im Remake über ihren Kader (<see cref="MatchEngine.CreditPlayers"/>).
    /// </summary>
    internal static List<Player> FreePoolPlayers(GameState game, Club club) =>
        game.TransferMarket.Pool
            .Where(s => s.Owner != PoolOwner.Taken && s.Club == club.Index && s.Player.Name.Length > 0)
            .Select(s => s.Player).ToList();

    /// <summary>Topscorer (Tore + Vorlagen) der Liga oder null – Platz 1 der Feldspieler in <see cref="Ranking"/>.</summary>
    public static PlayerRankingEntry? TopScorer(GameState game, League league) =>
        Ranking(game, league, SkaterRanking.Scorer).FirstOrDefault(e => !e.IsGoalie);

    /// <summary>Bester Torhüter der Liga oder null – Platz 1 der Torhüter in <see cref="Ranking"/>.</summary>
    public static PlayerRankingEntry? BestGoalie(GameState game, League league) =>
        Ranking(game, league, SkaterRanking.Scorer).FirstOrDefault(e => e.IsGoalie);

    /// <summary>
    /// [ORIGINAL] Tore je Spiel in Hundertsteln (Datei 0x26723–0x26772): Tore · 100 / Spiele, ohne Spiele Tore · 100.
    /// </summary>
    public static long GoalsPerGameHundredths(Player p) => p.Games == 0 ? p.Goals * 100L : p.Goals * 100L / p.Games;

    /// <summary>
    /// Wie <see cref="GoalsPerGameHundredths(Player)"/> mit Toren und Spielen der Rangliste (Pool +0x1B/+0x1C, #1100, #1161).
    /// </summary>
    public static long GoalsPerGameHundredths(PlayerRankingEntry e) =>
        e.Games == 0 ? e.Goals * 100L : e.Goals * 100L / e.Games;

    /// <summary>
    /// [ORIGINAL] Gegentore je 60 Minuten in Hundertsteln (Datei 0x267F2–0x26813): Gegentore · 6000 / Minuten.
    /// [APPROX] Ohne Minuten (im Original nicht erreichbar, weil nur Torhüter ab 399 Minuten angezeigt werden) 0.
    /// </summary>
    public static long GoalsAgainstPerGameHundredths(Player p) =>
        p.GoalieMinutes == 0 ? 0 : p.GoalsAgainst * 6000L / p.GoalieMinutes;
}
