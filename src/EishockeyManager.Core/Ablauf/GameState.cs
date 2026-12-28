using System.Globalization;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class Player
{
    public required string Name { get; init; }
    public required PlayerRole Role { get; init; }
}

public sealed partial class Club
{
    public required int Index { get; init; }
    public required string Name { get; init; }
    public required int Strength { get; init; }

    /// <summary>Nummer der Logografik (kb\80–143) oder null.</summary>
    public int? LogoGraphic { get; init; }

    /// <summary>Liga, in der der Verein spielt, oder null (Nationalteam, Europapokal, ohne Liga).</summary>
    public League? League
    {
        get => _league;
        internal init => _league = value;
    }

    [StateName(nameof(League))]
    private League? _league;

    internal void SetLeague(League? league) => _league = league;

    internal static void SwapLeagues(Club a, Club b) => (a._league, b._league) = (b._league, a._league);

    public IReadOnlyList<Player> Players => WritablePlayers;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Players"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Players))]
    internal List<Player> WritablePlayers { get; } = [];
}

public sealed partial class Manager
{
    public required string Name { get; init; }
    public required int Head { get; init; }
    public required int ClubIndex
    {
        get => _clubIndex;
        init => _clubIndex = value;
    }

    [StateName(nameof(ClubIndex))]
    private int _clubIndex;

    internal void SetClubIndex(int club) => _clubIndex = club;

    public required int Level { get; init; }

    /// <summary>
    /// Kontostand in Drittel-DM. [ORIGINAL] Managerfeld 965B+0x18F, 32 Bit, Einheit ein Drittel DM (Ausgabe 0x99F:0x02D8
    /// teilt durch 3). Ein neues Spiel setzt das Startkonto je Level (<see cref="FinanceRules.StartMoneyThirds"/>); der
    /// Vorgabewert gilt nur für von Hand angelegte Manager.
    /// </summary>
    public long MoneyThirds
    {
        get => _moneyThirds;
        internal init => _moneyThirds = value;
    }

    [StateName(nameof(MoneyThirds))]
    private long _moneyThirds = GameState.StartMoney * FinanceRules.ThirdsPerMark;

    internal void SetMoneyThirds(long thirds) => _moneyThirds = thirds;

    /// <summary>Ändert den Kontostand ohne Buchung; Einnahmen und Ausgaben laufen über <see cref="GameState.Book"/>.</summary>
    internal void AddMoneyThirds(long thirds) => _moneyThirds += thirds;

    /// <summary>Kontostand in DM wie die Anzeige des Originals (<see cref="MoneyThirds"/> / 3, gegen null abgeschnitten).</summary>
    public long Money => FinanceRules.ToMarks(MoneyThirds);

    /// <summary>
    /// Setzt den Kontostand auf ganze DM. Rechnungen im Spielkern ändern <see cref="MoneyThirds"/>, damit kein Drittel-Rest verloren geht.
    /// </summary>
    internal void SetMoney(long marks) => _moneyThirds = marks * FinanceRules.ThirdsPerMark;
}

/// <summary>Ein Spieltag: Paarungen (Heim, Gast) als Vereinsindizes.</summary>
public sealed record MatchDay(int Number, IReadOnlyList<(int Home, int Away)> Matches);

/// <summary>Gesamter Spielstand.</summary>
public sealed partial class GameState
{
    /// <summary>Startkonto bei Level 5 und Vorgabe für von Hand angelegte Manager; neue Spiele: <see cref="FinanceRules.StartMoney"/>.</summary>
    public const long StartMoney = 400_000;
    public const int FirstSeason = 1993;
    public const int ClubsPerLeague = 12;

    public required GameSetup Setup { get; init; }
    public required IReadOnlyList<Club> Clubs { get; init; }
    public required IReadOnlyList<Manager> Managers { get; init; }

    public int Season { get; internal set; } = FirstSeason;

    /// <summary>Tag seit Saisonbeginn, den das Hauptmenü zeigt (Tag des nächsten eigenen Spiels).</summary>
    public int CurrentDay { get; internal set; }

    /// <summary>Tage (seit Saisonbeginn) der Ligaspieltage.</summary>
    public IReadOnlyList<int> MatchDayDates => SeasonCalendar.LeagueMatchDays(LeagueMatchDays);

    /// <summary>Anzahl der Ligaspieltage: vier Runden à 11 Spieltage (im Original belegt: 37. Spieltag im Januar).</summary>
    public int LeagueMatchDays => Cups.Schedules.Values.Max(s => s.Count);

    /// <summary>Aktueller Tag seit Saisonbeginn (siehe <see cref="CurrentDay"/>, Saisonablauf).</summary>
    public int Day => CurrentDay;

    public bool RegularSeasonOver => Cups.PlayedMatchDays >= LeagueMatchDays;

    /// <summary>Welcher Manager gerade am Zug ist.</summary>
    public int CurrentManager { get; internal set; }

    public Manager ActiveManager => Managers[CurrentManager];

    public IEnumerable<Club> LeagueClubs(League league) => Clubs.Where(c => c.League == league);

    /// <summary>
    /// Datumszeile der Infoleiste, z. B. „Sonntag, 10. Sept.  1993“. [ORIGINAL] Datum aus dem Tageszähler (0x367B1), also mit dem
    /// Ladeversatz des Markierungstags (GameState.LoadQuirk.cs; <c>file46_1</c>: FILE44 nach dem Laden „Sonntag, 15. April“).
    /// </summary>
    public string DateText => SeasonCalendar.Format(Day + LoadCounterOffset, Season);

    /// <summary>Spielt den nächsten Ligaspieltag in allen Ligen. Liefert false, wenn die Hauptrunde vorbei ist.</summary>
    internal bool PlayNextMatchDay()
    {
        if (RegularSeasonOver)
            return false;
        // Stabil nach Liga sortiert: Die Aufzählungsreihenfolge eines Wörterbuchs hängt von früheren Entnahmen ab und
        // wäre nach Sichern und Laden eine andere, hier bestimmt sie aber den Zufallsverbrauch.
        // [ORIGINAL] alle Paarungen aller Ligen in einer Minutenschleife (0x37A62, Ligen 0 → 2).
        var fixtures = new List<(League League, int Number, int Home, int Away)>();
        foreach (var (league, days) in Cups.Schedules.OrderBy(s => s.Key))
        {
            if (Cups.PlayedMatchDays < days.Count)
                fixtures.AddRange(days[Cups.PlayedMatchDays].Matches.Select(m => (league, days[Cups.PlayedMatchDays].Number, m.Home, m.Away)));
        }
        var reports = MatchEngine.PlayMatchDay(this, [.. fixtures.Select(f =>
            new LiveFixture(Clubs[f.Home], Clubs[f.Away], MatchCompetition.League, false, OriginalRandom))]);
        for (var i = 0; i < fixtures.Count; i++)
        {
            var (league, number, home, away) = fixtures[i];
            {
                var report = reports[i];
                StatisticsModule.CountLeaguePenalties(Clubs[home], Clubs[away], report); // Fair-Play (StatisticsClub.cs)
                var (hg, ag) = (report.HomeGoals, report.AwayGoals);
                // [ABWEICHUNG] Das Original überspringt ein Ligaspiel mit genau 30 Heimtoren in Tabelle, Serien und Rekorden, weil 30 auch
                // „nicht gespielt“ heißt (Datei 0x50BDC). Ein Fehler des Originals, praktisch nie erreichbar; hier zählt jedes Spiel.
                Cups.WritableResults.Add(new MatchResult(league, number, home, away, hg, ag));
                StatisticsModule.CountSeries(Clubs[home], Clubs[away], hg, ag); // Serien (StatisticsClub.cs, 0x50283)
                Cups.RecordMeeting(home, away, hg, ag); // Begegnungen der Infoleiste (MeetingHistory.cs, 0x50283)
                National.EnterLeagueRecords(home, away, hg, ag); // Rekorde 0x50283 Code 7 (CupsNational.TeamInfo.cs)
            }
        }
        Statistics.UpdateSeriesRecords(); // Rekordserien der Manager (StatisticsClub.cs, 0x50CDB)
        Cups.PlayedMatchDays++;
        SettleFinances(Cups.Results.Where(r => r.MatchDay == Cups.PlayedMatchDays)); // (GameState.Manager.cs)
        return true;
    }

    /// <summary>Bisherige Begegnungen zweier Vereine in dieser Saison, älteste zuerst.</summary>
    public IEnumerable<MatchResult> Meetings(int club, int opponent) =>
        Cups.Results.Where(r => r.Involves(club) && r.Involves(opponent));

    /// <summary>Platz eines Vereins nach jedem gespielten Spieltag (für die Tabellenkurve).</summary>
    public IReadOnlyList<int> RankHistory(int club)
    {
        var history = new List<int>();
        if (Clubs[club].League is not { } league)
            return history;
        for (var md = 1; md <= Cups.PlayedMatchDays; md++)
        {
            var table = LeagueTable.Compute(this, league, TableView.Gesamt, md);
            history.Add(table.First(r => r.Club.Index == club).Rank);
        }
        return history;
    }

    /// <summary>Nächster Gegner des Vereins in der Liga oder null.</summary>
    public (Club Opponent, bool Home)? NextLeagueMatch(int clubIndex)
    {
        var club = Clubs[clubIndex];
        if (club.League is not { } league || !Cups.Schedules.TryGetValue(league, out var days))
            return null;
        if (Cups.PlayedMatchDays >= days.Count)
            return null;
        foreach (var (home, away) in days[Cups.PlayedMatchDays].Matches)
        {
            if (home == clubIndex)
                return (Clubs[away], true);
            if (away == clubIndex)
                return (Clubs[home], false);
        }
        return null;
    }

    /// <summary>Geldbetrag im Stil des Originals: „400.000 DM“, „-239.321 DM“.</summary>
    public static string FormatMoney(long amount) =>
        amount.ToString("#,0", CultureInfo.GetCultureInfo("de-DE")) + " DM";
}

/// <summary>
/// Datenbanksatz der Kennung eines Vereins (Name, Logo, Farbcode). [ORIGINAL] Der Platztausch 0x36169 mit Schalter 0x80
/// tauscht im Vereinssatz Name, Manager, Logo +0x34 und Farbcode +0x3B (Datei 0x3628F–0x363F6); im Remake wandert dafür das
/// <see cref="Club"/>-Objekt mit Name und Logografik, der Index bleibt am Platz (<c>SeasonModule.SwapClubPlaces</c>). Die Kennung ist
/// deshalb der Datenbanksatz mit dem Namen des Vereins – Vereinsnamen sind in <c>kb\23</c> eindeutig und ändern sich nicht
/// (der Import ordnet die Sätze ebenso über den Namen zu, <c>OriginalImport</c>).
/// </summary>
public static class ClubIdentity
{
    /// <summary>Index des Datenbanksatzes, dessen Kennung der Verein trägt; ohne Treffer der eigene Index.</summary>
    public static int Of(ClubDatabase database, Club club)
    {
        if (club.Index < database.Clubs.Count && database[club.Index].Name == club.Name)
            return club.Index;
        foreach (var record in database.Clubs)
            if (record.Name == club.Name)
                return record.Index;
        return club.Index;
    }
}
