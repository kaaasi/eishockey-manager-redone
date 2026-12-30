namespace EishockeyManager.Core;

/// <summary>
/// Bewertung eines Vereins für die Werbepartner, 0–100.
/// [ORIGINAL] em.exe Datei 0x3F833–0x3FB46 (Einsprung 0x100:0x57, Manager-Feld 0x97CE):
/// <code>
/// S  = (2 − StartLiga) · (80 · M + 170)
///    + 32 · (P · (n + 1) − 2), nur wenn n ≠ 0 (n = DEB-Pokal-Runde [0x5CF3])
///    + 47 · E · ([0x7AF] + 1)
///    + 12 · (11 − Ø-Platz der letzten fünf Platzfelder der laufenden Saison, Summe 0 → 6; siehe AverageRank)
///    + Ø(Spielerwert / 5500) + random(20, 50) · min(4, #Spieler mit Wert / 7000 > Ø(Wert / 5500) · random(35, 55) / 10)
///    + 3 · Stadionwert
/// R  = min(100, ((S mod 2^16) / 12 + 10 · (2 − StartLiga)) · 85 / 100), in 16 Bit ohne Vorzeichen
/// </code>
/// M, P, E sind 0/1 für „Verein ist gerade im Wettbewerb“ (Funktion 0x110:0x61, Masken 0x40 Meisterrunde, 0x08
/// DEB-Pokal, 0x20 Europapokal, Datei 0x44A48): kein Titelzähler. Belege: docs/finanzen-rekonstruktion.md.
/// Spielerwerte: <see cref="PlayerValue"/> (0x118:0x70, Preis, Drittel-DM). [ORIGINAL] Die Funktion wird in beiden
/// Schleifen je Spieler neu gerufen (0x3F9E7, 0x3FA56); ein Spieler mit offenem Angebot zieht dabei jedes Mal random(95, 100).
/// </summary>
public static class SponsorRating
{
    /// <summary>Stadionwert ([ORIGINAL] 0x3EBEA, Tabelle DGROUP 0x4F9C), geteilt durch 700.</summary>
    private static readonly int[] FeatureWorth = [4333, 2333, 1166, 2833, 2000, 3333, 2333, 3166, 2250];

    /// <summary>
    /// Stadionwert: min(50.000, (1,5 × Sitzplätze + Stehplätze) / 2) + Σ adj_i × Wert_i, davon 1/700. Die Anpassung
    /// adj: Überdachung − 1 (nur wenn > 0), Kühlanlage mindestens 1, Sitzkomfort fest 2, Zustand fest 3, sonst Stufe.
    /// </summary>
    public static int StadiumWorth(Stadium stadium)
    {
        // [ABWEICHUNG] Das Original rechnet 3 · Sitzplätze in 16 Bit ohne Vorzeichen (Datei 0x3EC05–0x3EC0E): Ab 21.846 Sitzplätzen läuft
        // das Produkt über, ein größeres Stadion zählt dann fast nichts. Ein Fehler des Originals; hier läuft nichts über.
        long worth = Math.Min(50_000, (3 * stadium.Seats / 2 + stadium.Standing) / 2);
        for (var i = 0; i < Stadium.FeatureCount; i++)
        {
            long level = stadium.Level((StadiumFeature)i);
            level = i switch
            {
                0 when level > 0 => level - 1,
                2 => Math.Max(1, level),
                3 => 2,
                4 => 3,
                _ => level,
            };
            worth += level * FeatureWorth[i];
        }
        return (int)(worth / 700);
    }

    /// <summary>
    /// Wettbewerbsanteil von S. [ORIGINAL] 0x3F83B–0x3F913: Meisterterm (2 − Liga) · (80 · M + 170); Pokal-Hilfswert
    /// startet mit 2 und wird nur bei Runde n ≠ 0 zu P · (n + 1), addiert 32 · (Hilfswert − 2) (random(32, 32));
    /// Europaterm 47 · E · (Runde + 1) (random(47, 47)).
    /// </summary>
    public static long CompetitionScore(int tier, bool inChampionship, bool inCup, int cupRound, bool inEurope, int europeRound)
    {
        long s = (2 - tier) * (80L * (inChampionship ? 1 : 0) + 170);
        var cup = cupRound != 0 ? (inCup ? 1 : 0) * (cupRound + 1) : 2;
        s += 32L * (cup - 2);
        s += 47L * (inEurope ? 1 : 0) * (europeRound + 1);
        return s;
    }

    /// <summary>
    /// Anzahl der Star-Spieler, höchstens 4. [ORIGINAL] 0x3F9B8–0x3FAA9: Ø = Σ(Wert / 5500) / Spielerzahl; je Spieler
    /// (mit eigenem Zug random(35, 55)) Star, wenn Wert / 7000 > Ø · random(35, 55) / 10 (32 Bit ohne Vorzeichen).
    /// </summary>
    internal static int StarCount(IReadOnlyList<long> valuesThirds, RandomSource random) =>
        StarCount(valuesThirds, i => valuesThirds[i], random);

    /// <summary>
    /// Wie <see cref="StarCount(IReadOnlyList{long}, RandomSource)"/>, der Wert der zweiten Schleife wird aber je Spieler neu bestimmt
    /// (<paramref name="secondPass"/>, vor random(35, 55) – Reihenfolge wie 0x3FA56/0x3FA76).
    /// </summary>
    internal static int StarCount(IReadOnlyList<long> firstPass, Func<int, long> secondPass, RandomSource random)
    {
        if (firstPass.Count == 0)
            return 0;
        var average = firstPass.Sum(v => v / 5500) / firstPass.Count;
        var stars = 0;
        for (var i = 0; i < firstPass.Count; i++)
        {
            var value = secondPass(i);
            var threshold = average * SquadSetup.Between(random, 35, 55) / 10;
            if ((ulong)(value / 7000) > (ulong)threshold && stars < 4)
                stars++;
        }
        return stars;
    }

    /// <summary>Durchschnitt der Spielerwerte / 5500 (0x3F9C2–0x3FA21).</summary>
    public static long AverageValueScore(IReadOnlyList<long> valuesThirds) =>
        valuesThirds.Count == 0 ? 0 : valuesThirds.Sum(v => v / 5500) / valuesThirds.Count;

    /// <summary>
    /// Ø-Platz für die Bewertung. [ORIGINAL] em.exe Datei 0x3F915–0x3F98E: N = Spieltagszähler der Liga
    /// (DGROUP 0x7A9 + Liga, 1 vor dem ersten Spieltag, nach Spieltag m also m + 1); für i = N − 5 … N − 1 und nur i &gt; 0
    /// Summe += Platzfeld(i) + 1 (0x110:0x4D = Datei 0x43BED, Halbbyte i des Platzverlaufs DGROUP 0x828B, 0 = Platz 1);
    /// Teiler N − max(0, N − 5) zählt die übersprungenen i ≤ 0 mit (`div bx`, ganzzahlig); Summe 0 → 6 (0x3F98E).
    /// Das Platzfeld i schreibt die Minutenschleife beim Spieltag i + 1 (Datei 0x51049: Index 0x7A9 − 1, vor dem
    /// `inc 0x7A9` in 0x37897). Das Fenster umfasst damit Platzfeld 0 nie und als letztes das Feld des noch nicht
    /// gespielten Spieltags N: es trägt den Wert der Vorsaison (der Verlauf wird nur beim Spielstart geleert,
    /// 0x54CE9 → 0x436DD), in der ersten Saison 0 (Platz 1).
    /// </summary>
    /// <param name="nextMatchDay">N = gespielte Ligaspieltage + 1.</param>
    /// <param name="place">Platzfeld i (0 = Platz 1).</param>
    public static int AverageRank(int nextMatchDay, Func<int, int> place)
    {
        var first = nextMatchDay - 5;
        var sum = 0;
        for (var i = first; i < nextMatchDay; i++)
            if (i > 0)
                sum += place(i) + 1;
        if (sum == 0)
            return 6;
        return sum / (nextMatchDay - Math.Max(0, first));
    }

    /// <summary>
    /// Ende der Rechnung in 16 Bit ohne Vorzeichen. [ORIGINAL] 0x3FAC5–0x3FB2E: S wird als Wort ohne Vorzeichen durch 12
    /// geteilt, + 10 · (2 − Liga), · 85 (nur das untere Wort) / 100; nur nach oben auf 100 gekappt. Ein negatives S
    /// ergibt damit einen hohen Wert (S = −12, Oberliga: 53).
    /// </summary>
    public static int Finish(long score, int tier)
    {
        var s = (ushort)score;
        var t = (ushort)(s / 12 + 10 * (2 - tier));
        var r = (ushort)(t * 85) / 100;
        return Math.Min(r, 100);
    }

    /// <param name="randomSource">Zufallsstrom; ohne Angabe der des Spielstands. Anzeigen (Highscore) übergeben einen eigenen Strom,
    /// damit das Öffnen eines Bildschirms den Spielzustand nicht verändert.</param>
    internal static int Compute(GameState game, Manager manager, RandomSource? randomSource = null)
    {
        var club = game.Clubs[manager.ClubIndex];
        var finance = game.Finance(manager);
        var tier = (int)finance.CostLeague;
        var random = randomSource ?? game.OriginalRandom;

        var p = game.Finances.CurrentParticipation(club.Index);
        var s = CompetitionScore(tier, p.Championship, p.Cup, p.CupRound, p.Europe, p.EuropeRound);
        // [ORIGINAL] Die Faktoren 32, 47 und 12 holt das Original mit random(32, 32) (Datei 0x3F8F3), random(47, 47) (0x3F909) und
        // random(12, 12) (0x3F996); jeder zieht einen Zug, auch ohne Pokalrunde (Mitschnitt FILE52 Tag 1–8: je Aufruf alle drei).
        SquadSetup.Between(random, 32, 32);
        SquadSetup.Between(random, 47, 47);

        // [ORIGINAL] 0x3F928–0x3F98E: Ø-Platz aus dem Platzverlauf der laufenden Saison (A036).
        s += 12L * (11 - game.Finances.SponsorAverageRank(club));
        SquadSetup.Between(random, 12, 12);

        var players = club.Players.ToList();
        long Value(Player pl) => game.Squads.PlayerValueOf(pl, club, PlayerValueKind.Price, random, manager.Level);
        var values = players.Select(Value).ToList();
        if (values.Count > 0)
        {
            s += AverageValueScore(values);
            var stars = StarCount(values, i => Value(players[i]), random);
            s += (long)SquadSetup.Between(random, 20, 50) * stars;
        }

        s += 3L * StadiumWorth(finance.Stadium);
        return Finish(s, tier);
    }
}

/// <summary>Teilnahme eines Vereins an den laufenden Wettbewerben, wie sie die Werbebewertung abfragt.</summary>
public readonly record struct CompetitionParticipation(bool Championship, bool Cup, int CupRound, bool Europe, int EuropeRound);

public sealed partial class FinanceModule
{
    /// <summary>
    /// „Verein ist gerade im Wettbewerb“ für die Werbebewertung. [ORIGINAL] 0x110:0x61 (Datei 0x44A48) mit Flag 1:
    /// 1, sobald der Verein in den Paarungen der laufenden Runde steht (Meisterrunde Maske 0x40, DEB-Pokal 0x08 mit
    /// Runde [0x5CF3], Europapokal 0x20 mit Termin [0x7AF]).
    /// [ORIGINAL] Abbildung auf das Remake (Datei 0x44A48 sucht in den Paarungslisten, DEB-Pokal 0x44D75–0x44E17, Play-offs 0x5D3B): Meisterrunde = Paarungen der laufenden Playoff-Runde oder eine Relegationsrunde
    /// des Vereins (Liste 0x5D3B); Pokal = Paarungen der zuletzt ausgelosten Runde; Europapokal = Gruppe bzw. Endrunde,
    /// Termin = Zahl der schon gespielten Europapokaltermine.
    /// A037: [ORIGINAL] Es gibt keine Teilnahmebits, die nach dem Ausscheiden zurückgesetzt würden –
    /// 0x44A48 sucht den Managerverein (Vereinsfeld 0x16 = DGROUP 0xA70E + 1) jedes Mal in den Paarungslisten: DEB-Pokal (Maske
    /// 0x08, Datei 0x44D75–0x44E17) in DGROUP 0x5CFB, Plätze 0 … 2 · [0x3B1 + Runde 0x5CF3] − 1, mit Flag 1 auch bei
    /// entschiedener Paarung (Ergebnis DGROUP 0xD054 = 100, Datei 0x44DC9) – also bis zur nächsten Auslosung wie im Remake;
    /// Meisterrunde (0x40, Datei 0x44B9A–0x44CDF) zuerst die Aufstiegsgruppen über 0x31CD5 zur Runde 2 · [0x7B0] + ([0xCCA3] &gt; 0)
    /// + ([0xCCA3] &gt; 2), sonst die Play-off-Liste DGROUP 0x5D3B (mit Flag 1 auch bei entschiedener Serie 0xCCDC/0xCCEA = 100);
    /// Europapokal (0x20, Datei 0x44CEB–0x44D63) über 0x31CD5 zum Termin [0x7AF] (Gruppen 2/3, ab Termin 6 die Endrunde).
    /// [ORIGINAL] A421: Nach dem letzten Europapokal-Termin findet 0x31CD5 keinen Treffer mehr (Suchschleife Datei 0x32650–0x3266B,
    /// Aufruf 0x44CEB–0x44D63; <c>re-vor-dosbox</c>): Der Europapokal zählt nur, solange Termine ausstehen.
    /// [ORIGINAL] Ebenso die Aufstiegsrunde: Nach ihrem letzten Termin findet 0x31CD5 zur Runde 2 · [0x7B0] + … keinen Treffer mehr
    /// (Mitschnitt FILE84 Tag 1, 16.04.1994: Werbeangebot Nr 4169 an Datei 0x3FC4A mit random(13200, 17160), Bewertung ohne
    /// Meisterterm aus der beendeten Aufstiegsrunde; die rand-Folge bleibt danach bis Nr 5965 gleich).
    /// [ABWEICHUNG] Nach dem Saisonwechsel steht [0xCFFA] = 0xFF; die Suche in der Play-off-Liste DGROUP 0x5D3B läuft dann über
    /// einen 8-Bit-Umlauf (Zähler DGROUP 0x5E3A = 0x16) ab Platz 0 durch die Reste der Vorsaison und meldet deren Vereine als
    /// „in der Meisterrunde“ (FILE84 Tag 1: Platz 7 = Satz 8). Das ist ein Fehler des Originals; das Remake zählt nur Paarungen
    /// der laufenden Saison. Werbebewertung und Werbeangebote nach dem Saisonwechsel weichen dadurch für diese Vereine ab.
    /// </summary>
    public CompetitionParticipation CurrentParticipation(int club)
    {
        var championship = _game.Seasons.Playoffs is { Rounds.Count: > 0 } playoffs && playoffs.Rounds[^1].Any(s => s.Involves(club))
            || _game.Seasons.RelegationGroups.Any(g => !g.IsFinished && g.Clubs.Contains(club))
            || IsChampionshipRemnant(club); // Vergleichsschalter, im Spiel aus

        var cupRound = _game.Cups.DebCup?.Rounds.Count ?? 0;
        var inCup = cupRound > 0 && _game.Cups.DebCup!.Rounds[^1].Any(t => t.Involves(club));

        var europe = _game.Cups.EuropeanCup;
        var europeDates = SeasonCalendar.DaysOf(DayEvents.EuropeanCup).ToList();
        var europeRound = europe is null ? 0 : europeDates.Count(d => d < _game.Day);
        var inEurope = europe is not null && europeRound < europeDates.Count // [ORIGINAL] A421: nach dem letzten Termin kein Treffer
            && (europe.FinalRound is { } final ? final.Contains(club) : europe.Groups.Any(g => g.Contains(club)));

        return new CompetitionParticipation(championship, inCup, cupRound, inEurope, europeRound);
    }

    // [REMAKE] Vergleichsschalter „Meisterrunde aus Resten der Vorsaison“ für Verlaufsvergleiche mit dem Original
    // (docs/analyse/dosbox-verlauf.md); im Spiel aus.
    // Nach dem Saisonwechsel wertet das Original Vereine aus der Play-off-Liste der Vorsaison in der Werbebewertung als „in der
    // Meisterrunde“; das Remake korrigiert das (CurrentParticipation). Der Vergleich liefe dadurch bei einem betroffenen
    // Manager ab den Werbeangeboten des Saisonwechsels auseinander. Der Schalter nennt die betroffenen Manager und rechnet für sie bis zu
    // den Play-offs der neuen Saison wie das Original, damit die übrige Zugfolge prüfbar bleibt. Er gilt nur innerhalb von
    // ChampionshipRemnant für den laufenden Ablauf (AsyncLocal{T}), ist kein Spielstandsfeld und hat keine
    // Einstellung im Spiel.

    private static readonly AsyncLocal<IReadOnlyList<int>?> s_championshipRemnant = new();

    /// <summary>Schaltet den Vergleich bis zum Ende des Bereichs für die Manager <paramref name="managers"/> (Index) ein.</summary>
    public static ChampionshipRemnantScope ChampionshipRemnant(params int[] managers)
    {
        var previous = s_championshipRemnant.Value;
        s_championshipRemnant.Value = [.. managers];
        return new ChampionshipRemnantScope(previous);
    }

    private bool IsChampionshipRemnant(int club) =>
        s_championshipRemnant.Value is { } managers && _game.Seasons.Phase == SeasonPhase.Running && _game.Seasons.Playoffs is null && _game.Season > GameState.FirstSeason
        && managers.Any(m => m < _game.Managers.Count && _game.Managers[m].ClubIndex == club);

    /// <summary>Ende des Bereichs aus <see cref="ChampionshipRemnant"/>.</summary>
    public readonly struct ChampionshipRemnantScope : IDisposable
    {
        private readonly IReadOnlyList<int>? _previous;

        internal ChampionshipRemnantScope(IReadOnlyList<int>? previous) => _previous = previous;

        /// <summary>Stellt den Zustand vor dem Bereich wieder her.</summary>
        public void Dispose() => s_championshipRemnant.Value = _previous;
    }
}

public sealed partial class Club
{
    /// <summary>
    /// Platzverlauf der Liga ([ORIGINAL] DGROUP 0x828B + 0x50 · Verein, 22 Byte = 44 Halbbytes, 0 = Platz 1; Feld i =
    /// Platz nach Spieltag i + 1). Geschrieben nach jedem Ligaspieltag (<see cref="FinanceModule.RecordRankSlots"/>), geleert
    /// nur beim Spielstart; die Werte der Vorsaison bleiben stehen, bis der Spieltag sie überschreibt.
    /// </summary>
    private readonly int[] _rankSlots = new int[FinanceModule.RankSlotCount];

    /// <summary>Gespeichertes Platzfeld (0 = Platz 1).</summary>
    public int StoredRankSlot(int slot) => _rankSlots[slot];

    internal void StoreRankSlot(int slot, int place) => _rankSlots[slot] = place;

    /// <summary>
    /// Tabellenfeld der Zuschauerformel (A046, 0 = Platz 1). [ORIGINAL] DGROUP 0x8288 + 0x50 · Verein, geschrieben mit
    /// dem Platzverlauf nach jedem Ligaspieltag (Datei 0x51115 in 0x51049), gelesen von der Zuschauerformel 0x3F185 (Datei
    /// 0x54608–0x5464A). Beim Spielstart 0 für alle Vereine, beim Saisonwechsel unverändert (Endstand der Vorsaison; HOK
    /// 0x03C5F + 0x31 + 0x50 · i: FILE29/30/01/12 alle 0, FILE14/17/23 vor dem 1. Spieltag der zweiten Saison die Plätze der
    /// Vorsaison). Bleibt beim Verein, auch nach Auf- oder Abstieg (Doppelte innerhalb einer Liga in FILE14/17/23).
    /// </summary>
    private int _tableRank;

    /// <summary>Gespeichertes Tabellenfeld (0 = Platz 1; siehe Feld).</summary>
    public int StoredTableRank => _tableRank;

    internal void StoreTableRank(int place) => _tableRank = place;

    private static void SwapTableRanks(Club a, Club b) => (a._tableRank, b._tableRank) = (b._tableRank, a._tableRank);
}

public sealed partial class FinanceModule
{
    /// <summary>[ORIGINAL] Platzfelder je Verein: 22 Byte ab DGROUP 0x828B (Datei 0x436DD leert 0x16 Byte je Satz).</summary>
    public const int RankSlotCount = 44;

    /// <summary>
    /// Zahl der Ligaspieltage, deren Platzfelder schon in <see cref="Club"/> stehen. Kleiner als
    /// <see cref="CompetitionModule.PlayedMatchDays"/> nur bis zum nächsten Tagesabschluss; größer nach dem Saisonwechsel (dann von vorn).
    /// </summary>
    public int RankSlotsRecorded { get; private set; }

    /// <summary>
    /// Spieltagszähler einer Liga wie DGROUP 0x7A9 + Liga: gespielte Ligaspieltage + 1 (Ligen mit kürzerem Spielplan
    /// zählen nur ihre eigenen Spieltage).
    /// </summary>
    public int LeagueMatchDayCounter(League league) =>
        Math.Min(_game.Cups.PlayedMatchDays, _game.Cups.Schedules.TryGetValue(league, out var days) ? days.Count : 0) + 1;

    /// <summary>
    /// Platzfeld i eines Vereins ([ORIGINAL] 0x43BED; 0 = Platz 1). Felder gespielter Spieltage der laufenden Saison
    /// aus dem gespeicherten Verlauf, soweit festgehalten (<see cref="RankSlotsRecorded"/>), sonst aus der Tabelle; übrige aus dem gespeicherten
    /// Verlauf (Vorsaison bzw. 0). [ORIGINAL] Gelesen wird immer das gespeicherte Halbbyte: Bei vollem Gleichstand hängt der Platz von der Platzliste
    /// jenes Spieltags ab (FILE73 TAG03: Spieltag 2 gespeichert Platz 10, aus den Ergebnissen neu gerechnet 11).
    /// Feld 44 und 45 liegen im Original hinter dem Verlauf im unteren Byte der Strafminuten (DGROUP 0x82A1, Halbbyte
    /// unten bzw. oben; <see cref="Club.LeaguePenaltyMinutes"/>); gelesen wird Feld 44 nach dem 44. Spieltag (N = 45).
    /// [APPROX] Felder ab 46 kommen im Remake nicht vor (höchstens 44 Ligaspieltage) und zählen als 0.
    /// </summary>
    public int RankSlot(Club club, int slot)
    {
        if (club.League is { } league && slot >= RankSlotsRecorded && slot < LeagueMatchDayCounter(league) - 1 && slot < RankSlotCount)
            return LeagueTable.Compute(_game, league, TableView.Gesamt, slot + 1).First(r => r.Club.Index == club.Index).Rank - 1;
        return slot switch
        {
            < RankSlotCount => club.StoredRankSlot(slot),
            RankSlotCount => club.LeaguePenaltyMinutes & 0x0F,
            RankSlotCount + 1 => (club.LeaguePenaltyMinutes >> 4) & 0x0F,
            _ => 0,
        };
    }

    /// <summary>
    /// Ø-Platz der Werbebewertung ([ORIGINAL] 0x3F915–0x3F98E, <see cref="SponsorRating.AverageRank"/>).
    /// [APPROX] Ohne Liga (Original: Liga des Managers, DGROUP 0x9746) zählt N = 1, also Ø 6.
    /// </summary>
    public int SponsorAverageRank(Club club)
    {
        var counter = club.League is { } league ? LeagueMatchDayCounter(league) : 1;
        return SponsorRating.AverageRank(counter, i => RankSlot(club, i));
    }

    /// <summary>
    /// Import: Platzfelder (DGROUP 0x828B) und Tabellenfeld (0x8288) des Stands gelten für alle gespielten Spieltage; [ORIGINAL] 0x51049
    /// schreibt sie nur am Spieltag selbst.
    /// </summary>
    internal void KeepRankSlots() => RankSlotsRecorded = _game.Cups.PlayedMatchDays;

    /// <summary>
    /// Platzfelder der gespielten Ligaspieltage speichern ([ORIGINAL] Datei 0x51049 aus der Minutenschleife, je
    /// Ligaspieltag für alle Vereine der Liga). [APPROX] Das Remake schreibt sie im nächsten Tagesabschluss nach. <see cref="RankSlot"/>
    /// liest die festgehaltenen Felder (<see cref="RankSlotsRecorded"/>) und rechnet nur noch nicht festgehaltene aus der Tabelle; für die
    /// nächste Saison bleiben sie stehen.
    /// </summary>
    internal void RecordRankSlots()
    {
        if (RankSlotsRecorded > _game.Cups.PlayedMatchDays)
            RankSlotsRecorded = 0;
        foreach (var (league, days) in _game.Cups.Schedules.OrderBy(s => s.Key))
        {
            var last = Math.Min(Math.Min(_game.Cups.PlayedMatchDays, days.Count), RankSlotCount);
            for (var md = RankSlotsRecorded + 1; md <= last; md++)
                foreach (var row in LeagueTable.Compute(_game, league, TableView.Gesamt, md))
                {
                    row.Club.StoreRankSlot(md - 1, row.Rank - 1);
                    row.Club.StoreTableRank(row.Rank - 1); // A046: DGROUP 0x8288, derselbe Schreiber (Datei 0x51115)
                }
        }
        RankSlotsRecorded = _game.Cups.PlayedMatchDays;
    }
}
