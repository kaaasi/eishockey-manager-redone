using System.Globalization;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class Player
{
    public required string Name { get; init; }
    public required PlayerRole Role { get; init; }
    public bool IsForeigner { get; init; }
}

public sealed partial class Club
{
    public required int Index { get; init; }
    public required string Name { get; init; }
    public required int Strength { get; init; }

    /// <summary>Nummer der Logografik (kb\80–143) oder null.</summary>
    public int? LogoGraphic { get; init; }

    /// <summary>Liga, in der der Verein spielt, oder null (Nationalteam, Europapokal, ohne Liga).</summary>
    public League? League { get; set; }

    public List<Player> Players { get; } = [];
}

public sealed partial class Manager
{
    public required string Name { get; init; }
    public required int Head { get; init; }
    public required int ClubIndex { get; set; }
    public required int Level { get; init; }

    /// <summary>
    /// Kontostand in Drittel-DM. [ORIGINAL] Managerfeld 965B+0x18F, 32 Bit, Einheit ein Drittel DM (Ausgabe 0x99F:0x02D8
    /// teilt durch 3). Ein neues Spiel setzt das Startkonto je Level (<see cref="FinanceRules.StartMoneyThirds"/>); der
    /// Vorgabewert gilt nur für von Hand angelegte Manager.
    /// </summary>
    public long MoneyThirds { get; set; } = GameState.StartMoney * FinanceRules.ThirdsPerMark;

    /// <summary>
    /// Kontostand in DM wie die Anzeige des Originals (<see cref="MoneyThirds"/> / 3, gegen null abgeschnitten). Setzen
    /// schreibt ganze DM; Rechnungen im Spielkern ändern <see cref="MoneyThirds"/>, damit kein Drittel-Rest verloren geht.
    /// </summary>
    public long Money
    {
        get => FinanceRules.ToMarks(MoneyThirds);
        set => MoneyThirds = value * FinanceRules.ThirdsPerMark;
    }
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
    public required Dictionary<League, IReadOnlyList<MatchDay>> Schedules { get; init; }

    public int Season { get; set; } = FirstSeason;

    /// <summary>Gespielte Ligaspieltage (0 = vor dem ersten Spieltag).</summary>
    public int PlayedMatchDays { get; set; }

    /// <summary>Alle Ergebnisse der laufenden Saison.</summary>
    public List<MatchResult> Results { get; } = [];

    /// <summary>Tage (seit Saisonbeginn) der Ligaspieltage.</summary>
    public IReadOnlyList<int> MatchDayDates => SeasonCalendar.LeagueMatchDays(LeagueMatchDays);

    /// <summary>Anzahl der Ligaspieltage: vier Runden à 11 Spieltage (im Original belegt: 37. Spieltag im Januar).</summary>
    public int LeagueMatchDays => Schedules.Values.Max(s => s.Count);

    /// <summary>Aktueller Tag seit Saisonbeginn (siehe <see cref="CurrentDay"/>, Saisonablauf).</summary>
    public int Day => CurrentDay;

    public bool RegularSeasonOver => PlayedMatchDays >= LeagueMatchDays;

    /// <summary>
    /// Übergangsschnittstelle für Regeln, die noch einen <see cref="System.Random"/> erwarten: zieht aus dem rand-Strom des
    /// Originals (<see cref="OriginalRandom"/>, <see cref="OriginalStreamRandom"/>); kein eigener Zustand im Spielstand.
    /// </summary>
    public OriginalStreamRandom Random => OriginalRandom.AsRandom();

    /// <summary>Welcher Manager gerade am Zug ist.</summary>
    public int CurrentManager { get; set; }

    public Manager ActiveManager => Managers[CurrentManager];

    public IEnumerable<Club> LeagueClubs(League league) => Clubs.Where(c => c.League == league);

    /// <summary>
    /// Datumszeile der Infoleiste, z. B. „Sonntag, 10. Sept.  1993“. [ORIGINAL] Datum aus dem Tageszähler (0x367B1), also mit dem
    /// Ladeversatz des Markierungstags (GameState.LoadQuirk.cs; <c>file46_1</c>: FILE44 nach dem Laden „Sonntag, 15. April“).
    /// </summary>
    public string DateText => SeasonCalendar.Format(Day + LoadCounterOffset, Season);

    /// <summary>Spielt den nächsten Ligaspieltag in allen Ligen. Liefert false, wenn die Hauptrunde vorbei ist.</summary>
    public bool PlayNextMatchDay()
    {
        if (RegularSeasonOver)
            return false;
        // Stabil nach Liga sortiert: Die Aufzählungsreihenfolge eines Wörterbuchs hängt von früheren Entnahmen ab und
        // wäre nach Sichern und Laden eine andere, hier bestimmt sie aber den Zufallsverbrauch.
        // [ORIGINAL] alle Paarungen aller Ligen in einer Minutenschleife (0x37A62, Ligen 0 → 2).
        var fixtures = new List<(League League, int Number, int Home, int Away)>();
        foreach (var (league, days) in Schedules.OrderBy(s => s.Key))
        {
            if (PlayedMatchDays < days.Count)
                fixtures.AddRange(days[PlayedMatchDays].Matches.Select(m => (league, days[PlayedMatchDays].Number, m.Home, m.Away)));
        }
        var reports = MatchEngine.PlayMatchDay(this, [.. fixtures.Select(f =>
            new LiveFixture(Clubs[f.Home], Clubs[f.Away], MatchCompetition.League, false, Random))]);
        for (var i = 0; i < fixtures.Count; i++)
        {
            var (league, number, home, away) = fixtures[i];
            {
                var report = reports[i];
                CountLeaguePenalties(Clubs[home], Clubs[away], report); // Fair-Play (StatisticsClub.cs)
                var (hg, ag) = (report.HomeGoals, report.AwayGoals);
                Results.Add(new MatchResult(league, number, home, away, hg, ag));
                CountSeries(Clubs[home], Clubs[away], hg, ag); // Serien (StatisticsClub.cs, 0x50283)
                RecordMeeting(home, away, hg, ag); // Begegnungen der Infoleiste (MeetingHistory.cs, 0x50283)
                EnterLeagueRecords(home, away, hg, ag); // Rekorde 0x50283 Code 7 (CupsNational.TeamInfo.cs)
            }
        }
        UpdateSeriesRecords(); // Rekordserien der Manager (StatisticsClub.cs, 0x50CDB)
        PlayedMatchDays++;
        SettleFinances(Results.Where(r => r.MatchDay == PlayedMatchDays)); // (GameState.Manager.cs)
        return true;
    }

    /// <summary>Bisherige Begegnungen zweier Vereine in dieser Saison, älteste zuerst.</summary>
    public IEnumerable<MatchResult> Meetings(int club, int opponent) =>
        Results.Where(r => r.Involves(club) && r.Involves(opponent));

    /// <summary>Platz eines Vereins nach jedem gespielten Spieltag (für die Tabellenkurve).</summary>
    public IReadOnlyList<int> RankHistory(int club)
    {
        var history = new List<int>();
        if (Clubs[club].League is not { } league)
            return history;
        for (var md = 1; md <= PlayedMatchDays; md++)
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
        if (club.League is not { } league || !Schedules.TryGetValue(league, out var days))
            return null;
        if (PlayedMatchDays >= days.Count)
            return null;
        foreach (var (home, away) in days[PlayedMatchDays].Matches)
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
