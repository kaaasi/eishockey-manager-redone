namespace EishockeyManager.Core;

/// <summary>
/// Europapokal: zwei Gruppen à vier Vereine (Hin- und Rückrunde), danach die Endrunde der Gruppenersten und
/// -zweiten. Zwölf Termine im November (4.11. … 30.11.).
/// </summary>
/// <remarks>
/// Belege aus em.exe (Dateioffsets):
/// <list type="bullet">
/// <item>[ORIGINAL] Auslosung 0x341AB (Wettbewerb 1): acht Plätze mit zufälligen Europapokal-Gegnern (Datenbank
///   64–149) ohne Doppelte; ein Gegner mit Stärke unter 70 wird nur zu einem Viertel angenommen (sonst neu
///   gezogen). Danach ersetzt jeder deutsche Teilnehmer einen zufälligen der acht Plätze, der noch einen
///   Europapokal-Gegner hält.</item>
/// <item>[ORIGINAL] Deutsche Teilnehmer 0x346D5: der Deutsche Meister (DGROUP 0xD0E6, zu Spielbeginn Verein 2 –
///   0x43A12) und der Titelverteidiger (DGROUP 0x388, zu Spielbeginn Verein 64), wenn er ein deutscher Verein
///   (Index &lt; 64) und nicht schon dabei ist.</item>
/// <item>[ORIGINAL] Gruppen 0x30427: Plätze 0–3 = Gruppe 1, 4–7 = Gruppe 2; Endrunde = Erster und Zweiter von
///   Gruppe 1, dann Erster und Zweiter von Gruppe 2. Spielplan siehe <see cref="CupGroup"/>.</item>
/// <item>[ORIGINAL] Termine 0x3139F: Termin 0–5 Gruppen, 6–11 Endrunde; nach Termin 11 ist der Erste der Endrunde
///   Europacupsieger (DGROUP 0x388), das Meisterfoto erscheint nur für einen deutschen Sieger (Index &lt; 64).
///   Video (Karriere 29:41): „Europacupsieger SC Preussen Berlin“ zwischen dem 20. und 22. Spieltag.</item>
/// </list>
/// A004: [ORIGINAL] „Stärke“ der Auslosung ist 0x4D316 (Datei 0x34401–0x3440A, Vergleich
/// mit 0x46): Mittel der sechs Vereinsfelder 0x18–0x1D (Kondition, Technik, Form von Abwehr und Sturm,
/// <see cref="SpectatorRules.Strength"/>) – mit der Form der Europapokal-Gegner random(45, 55) − 5 (Lader, Index &gt; 64), nicht
/// der Datenbankwert allein. [ORIGINAL] Auch die erste Auslosung beim Spielstart liest die gewürfelten Werte:
/// Lader Datei 0x439BB vor der Spielvorbereitung, Tabelle 0x341AB erst Datei 0x43A8C (A418; bis dahin
/// Datenbankstärke ohne Streuung und Form 45). Der zweite Datenbankwert (Sturm) wird nicht geführt (A078).
/// </remarks>
public sealed partial class EuropeanCup : ISeasonCompetition
{
    public const int Teams = 8;
    public const int GroupSize = 4;
    public const int FirstOpponent = 64;
    public const int LastOpponent = 149;

    /// <summary>[ORIGINAL] Gegner unter dieser Stärke (0x4D316, Datei 0x34407) werden nur mit Wahrscheinlichkeit 1/4 angenommen.</summary>
    public const int WeakOpponent = 70;

    /// <summary>
    /// [ORIGINAL] Deutscher Meister zu Spielbeginn (DGROUP 0xD0E6 = 2, Düsseldorfer EG). [ABWEICHUNG] Titel und Europapokalplatz gehören dem
    /// Verein: Wählt ein Manager die Düsseldorfer EG, behält sie beides. Im Original hängen sie am Vereinsplatz und gehen mit dem
    /// Platztausch beim Spielstart (0x36169 mit Schalter 0x80 lässt 0xD0E6, 0x387 und die Auslosung stehen, Datei 0x3624D–0x36251) an den verdrängten Verein.
    /// </summary>
    public const int InitialChampion = 2;

    /// <summary>[ORIGINAL] Europacupsieger vor der ersten Saison (DGROUP 0x388 = 64, kein deutscher Verein).</summary>
    public const int InitialWinner = 64;

    public const int GroupDates = 6;

    /// <summary>Stufe eines Managers ohne Europapokalspiel. [ORIGINAL] Jede Auslosung setzt sie auf 30 (Datei 0x3428C).</summary>
    public const int NoStage = 30;

    /// <summary>Stufen nach einem Gruppen- bzw. Endrundenspiel. [ORIGINAL] 2 · (Wettbewerb − 1) mit Wettbewerb 2 und 3 (Datei 0x3097E–0x30998).</summary>
    public const int GroupStage = 2, FinalRoundStage = 4;

    /// <summary>
    /// Europapokalstufe eines Managervereins (Managersatz +0xE7, DGROUP 0x9742). [ORIGINAL] Die Gruppenauswertung 0x30852 schreibt sie nach
    /// jedem Termin bei beiden Vereinen jeder Paarung (Datei 0x3094A–0x309A2). Leser: Bestenliste (Datei 0x5D33E, Werte 1–6) und
    /// Saisonverlauf (Datei 0x55D31–0x55D6D).
    /// </summary>
    public int StageOf(int club) =>
        FinalRound is { Results.Count: > 0 } final && final.Contains(club) ? FinalRoundStage
        : _groups.Any(g => g.Results.Count > 0 && g.Contains(club)) ? GroupStage
        : NoStage;

    private readonly List<int> _draw = [];
    private readonly List<CupGroup> _groups = [];

    public Competition Kind => Competition.EuropeanCup;
    public DayEvents Days => DayEvents.EuropeanCup;
    public Title? Title => Core.Title.EuropeanCupWinner;

    /// <summary>Acht Plätze der Auslosung (Gruppe 1 = 0–3, Gruppe 2 = 4–7).</summary>
    public IReadOnlyList<int> Draw => _draw;

    /// <summary>Deutsche Teilnehmer dieser Saison.</summary>
    public IReadOnlyList<int> GermanEntrants { get; private set; } = [];

    /// <summary>Gruppe 1 und 2.</summary>
    public IReadOnlyList<CupGroup> Groups => _groups;

    /// <summary>Endrunde (ab dem siebten Termin) oder null.</summary>
    public CupGroup? FinalRound { get; private set; }

    public int? Winner { get; private set; }

    /// <summary>Alle Spiele dieser Saison in Terminreihenfolge.</summary>
    public IEnumerable<KnockoutMatch> Matches =>
        _groups.Concat(FinalRound is null ? [] : [FinalRound]).SelectMany(g => g.Results).OrderBy(m => m.Day);

    /// <summary>Termin (0–11) eines Tages oder −1.</summary>
    public static int DateIndex(int day) => SeasonCalendar.DaysOf(DayEvents.EuropeanCup).ToList().IndexOf(day);

    /// <summary>Gruppen, die an Termin <paramref name="date"/> spielen.</summary>
    private IReadOnlyList<CupGroup> GroupsOn(int date) =>
        date < GroupDates ? _groups : FinalRound is { } final ? [final] : [];

    /// <summary>
    /// Deutsche Teilnehmer nach der zuletzt abgeschlossenen Saison: ab dem 29. April (Phase <see cref="SeasonPhase.SeasonOver"/>) die der
    /// nächsten Saison, davor die der laufenden. [ORIGINAL] Ebenso die Liste DGROUP 0xA776 (Länge 0xA775): 0x346D5 bildet sie am 29. April
    /// (Aufruf Datei 0x56453) direkt vor dem Fenster „Saisonende“ 0x26F20 (Aufruf Datei 0x5645D), das sie über 0x34872 für Symbol 7
    /// abfragt. Beide prüfen den Spielmodus nicht: Der Meister steht auch ohne Europapokal darin.
    /// Grundlage: Meister und Europacupsieger dieser Saison (vor der ersten die Werte des Originals, nach einem HOK-Import vor der
    /// Auslosung dessen Titelbytes 0xD0E6/0x388; <see cref="CompetitionModule.PreviousTitleHolder"/>).
    /// </summary>
    public static IReadOnlyList<int> Entrants(GameState game)
    {
        var champion = game.Cups.PreviousTitleHolder(Core.Title.GermanChampion, InitialChampion);
        var holder = game.Cups.PreviousTitleHolder(Core.Title.EuropeanCupWinner, InitialWinner);
        var list = new List<int> { champion };
        if (holder < FirstOpponent && holder != champion)
            list.Add(holder);
        return list;
    }

    /// <summary>Genug Gegner für eine Auslosung (synthetische Spielstände ohne Europapokal-Gegner losen nicht).</summary>
    internal static bool CanDraw(GameState game) => game.Clubs.Count >= FirstOpponent + Teams;

    internal void StartSeason(GameState game)
    {
        _draw.Clear();
        _groups.Clear();
        FinalRound = null;
        Winner = null;
        GermanEntrants = Entrants(game);

        // Aus dem gemeinsamen Strom (vorher CupRandom).
        var random = game.OriginalRandom;
        for (var slot = 0; slot < Teams; slot++)
        {
            int club;
            while (true)
            {
                club = random.Next(FirstOpponent, Math.Min(LastOpponent, game.Clubs.Count - 1) + 1); // random(64, 149), Datei 0x343C9
                // [ORIGINAL] 0x4D316 < 0x46 und random(0, 3) ≠ 0 → neu ziehen (Datei 0x34401–0x3441C) – vor der Prüfung auf
                // Doppelte (Datei 0x3441E–0x344D0): auch ein schwacher, schon gezogener Verein würfelt.
                if (SpectatorRules.Strength(game, game.Clubs[club]) < WeakOpponent && random.Next(0, 4) != 0)
                    continue;
                if (_draw.Contains(club))
                    continue;
                break;
            }
            _draw.Add(club);
        }
        foreach (var german in GermanEntrants)
        {
            int slot;
            do slot = random.Next(0, Teams); // random(0, 7)
            while (_draw[slot] < FirstOpponent);
            _draw[slot] = german;
        }
        _groups.Add(new CupGroup(1, _draw.Take(GroupSize).ToList()));
        _groups.Add(new CupGroup(2, _draw.Skip(GroupSize).Take(GroupSize).ToList()));
    }

    void ISeasonCompetition.StartSeason(GameState game) => StartSeason(game);

    public (int Opponent, bool Home)? MatchOn(GameState game, int day, int club)
    {
        var date = DateIndex(day);
        if (date < 0 || Winner is not null)
            return null;
        foreach (var group in GroupsOn(date))
            foreach (var (home, away) in group.Pairings(date % GroupDates))
                if (home == club || away == club)
                    return (home == club ? away : home, home == club);
        return null;
    }

    internal void PlayDay(GameState game, int day, List<SeasonStep> steps)
    {
        var date = DateIndex(day);
        if (date < 0 || Winner is not null)
            return;
        var round = date % GroupDates;
        IReadOnlyList<(int Home, int Away)> pairings = [.. GroupsOn(date).SelectMany(g => g.Pairings(round))];
        game.Cups.KeepGroupDate(pairings);
        // [ORIGINAL] 0x3139F schreibt die Paarungen beider Gruppen hintereinander in die Pokalzeile 3 (Gruppe 1 ab Platz 0, Gruppe 2 ab Platz 4,
        // Datei 0x31404–0x3148D) und ruft 0x36B5D einmal (Datei 0x314B1): ein Termin, eine Minutenschleife.
        var (clubs, random) = (game.Clubs, game.OriginalRandom);
        var reports = MatchEngine.PlayDate(game, [.. pairings.Select(p =>
            new LiveFixture(clubs[p.Home], clubs[p.Away], MatchCompetition.EuropeanCup, false, random))]);
        var played = GroupsOn(date).SelectMany((g, i) => g.Record(round, day, reports.Skip(i * GroupSize / 2).Take(GroupSize / 2))).ToList();
        game.Cups.SettleCupMatches(played, importance: SpectatorRules.EuropeanCupImportance(date)); //

        var managerClubs = game.Seasons.ActiveManagers.Select(m => m.ClubIndex).ToHashSet();
        if (played.Count > 0)
            steps.Add(new MatchesStep(day, Competition.EuropeanCup, played.Any(m => managerClubs.Contains(m.Home) || managerClubs.Contains(m.Away))));

        if (date == GroupDates - 1)
        {
            var tables = _groups.Select(g => g.Table(game.Clubs)).ToList();
            FinalRound = new CupGroup(0, [tables[0][0].Club.Index, tables[0][1].Club.Index, tables[1][0].Club.Index, tables[1][1].Club.Index]);
            game.Cups.KeepGroupDraw(competition: 3, groups: 1);
        }
        else if (date == 2 * GroupDates - 1 && FinalRound is { } final)
        {
            Winner = final.Table(game.Clubs)[0].Club.Index;
            if (Winner < FirstOpponent)
                steps.Add(new TrophyStep(day, Core.Title.EuropeanCupWinner, Winner.Value));
        }
    }

    void ISeasonCompetition.PlayDay(GameState game, int day, List<SeasonStep> steps) => PlayDay(game, day, steps);
}
