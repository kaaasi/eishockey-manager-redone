using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Spielerstatistik aus dem Endstand für Vereine ohne Manager.
/// [ORIGINAL] Nach jedem Spieltag ruft 0x52CF für jede Paarung beider Vereine 0x5028(Verein, Tore, Gegentore) auf;
/// Vereine mit Manager (Vereinsfeld 0x16 ≠ 0) und Nationalteams (Index ≥ 0x40) überspringt es – deren Ereignisse
/// entstehen im Spiel (0x541D9 Torschütze/Vorlage, 0x35818 Strafen). Pokale werten das gespeicherte Ergebnis, eine
/// Penaltymarke (+30) vorher abgezogen (0x5422–0x545D). Aufruf aus <see cref="MatchEngine.CreditPlayers"/> nach jedem Spiel.
/// </summary>
public static class MatchStatistics
{
    /// <summary>[ORIGINAL] Höchstens 50 Kandidaten für Tore und Vorlagen (Datei 0x5146: Abbruch über 0x31).</summary>
    public const int MaxCandidates = 50;

    /// <summary>[ORIGINAL] Höchstens drei Torhüter je Verein (Datei 0x4E36).</summary>
    public const int MaxGoalies = 3;

    /// <summary>[ORIGINAL] Spieldauer in Minuten, auf die Torhüter verteilt (Datei 0x4FA6: 0x3C).</summary>
    public const int MatchMinutes = 60;

    /// <summary>
    /// [ORIGINAL] Grenze der Vorlagenzüge je Kandidatenzahl n (DGROUP 0x4831: 16, 2, 3 … 10; ab n = 10 gilt 10),
    /// minus 1; über 2 noch einmal minus 1 (Datei 0x5168–0x518A).
    /// </summary>
    private static readonly int[] PickTable = [16, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    /// <summary>
    /// Tore und Vorlagen der Feldspieler. [ORIGINAL] Datei 0x5077–0x52CB:
    /// <list type="number">
    /// <item>Ohne eigenes Tor passiert nichts – auch die Spiele zählen dann nicht (Datei 0x5077).</item>
    /// <item>Jeder Spieler des Vereins: Spiele + 1; Feldspieler werden Kandidat, wenn Rollenwert + random(5, 25) &gt;
    ///   random(10, 99) (Stürmer fast immer, Verteidiger etwa zur Hälfte). Rollenwert = Pool +0x18 des Spielers
    /// (<see cref="Player.RoleValue"/>).</item>
    /// <item>Unter zwei Kandidaten keine Tore und Vorlagen.</item>
    /// <item>Je Tor: mit 1/5 (random(0, 4) = 0) ohne Torschützen. Sonst Zug random(0, g) mit der Grenze g aus
    ///   <see cref="PickTable"/>: bei 0 neuer Versuch, wenn g ≠ 0 und n &gt; random(0, 1) + 2, sonst Ende. Bei ≠ 0 ein
    ///   Kandidat random(0, n − 1); der erste ist der Torschütze (Tore + 1), danach ein anderer Kandidat (höchstens 250
    ///   Versuche) mit Vorlage + 1. Höchstens eine Vorlage je Tor.</item>
    /// </list>
    /// [APPROX] Reihenfolge der Spieler: Kader des Remakes statt der Reihenfolge im Spielerpool des Originals (nur 200
    /// Spieler, Computervereine haben dort nur ihre Transferspieler). Tore ohne Obergrenze 255.
    /// </summary>
    /// <param name="countGames">Spiele + 1 für alle (Computervereine); Managervereine zählen die Spiele selbst.</param>
    internal static void CreditSkaters(IReadOnlyList<Player> players, int goals, RandomSource random, bool countGames = true)
    {
        if (goals <= 0)
            return;
        var candidates = new List<Player>();
        foreach (var p in players)
        {
            if (countGames)
                p.CountGame(CompetitionSlot.League);
            if (p.Role == PlayerRole.Goalkeeper)
                continue;
            if (p.RoleValue + OriginalMatch.Rnd(random, 5, 25) > OriginalMatch.Rnd(random, 10, 99))
            {
                candidates.Add(p);
                if (candidates.Count >= MaxCandidates)
                    break;
            }
        }
        var n = candidates.Count;
        if (n <= 1)
            return;
        for (var goal = 0; goal < goals; goal++)
        {
            var limit = n > 9 ? 10 : PickTable[n] - 1;
            if (limit > 2)
                limit--;
            if (OriginalMatch.Rnd(random, 0, 4) == 0)
                continue;
            var scorer = -1;
            while (true)
            {
                if (OriginalMatch.Rnd(random, 0, limit) == 0)
                {
                    if (limit != 0 && n > OriginalMatch.Rnd(random, 0, 1) + 2)
                        continue;
                    break;
                }
                int pick;
                var tries = 0;
                do
                    pick = OriginalMatch.Rnd(random, 0, n - 1);
                while (tries++ < 250 && scorer >= 0 && pick == scorer);
                var player = candidates[pick];
                if (scorer < 0)
                    player.CountGoal(CompetitionSlot.League);
                else
                    player.CountAssist();
                if (scorer < 0)
                {
                    scorer = pick;
                    continue;
                }
                break;
            }
        }
    }

    /// <summary>
    /// Gegentore und Minuten der Torhüter, nur in der Liga. [ORIGINAL] Datei 0x4DB6 (vor der Torprüfung aufgerufen,
    /// also auch bei 0 Gegentoren): die ersten höchstens drei Torhüter des Vereins; mit mehreren Torhütern mit 1/9
    /// (random(0, 8) = 0) ein Wechsel: der erste bekommt random(0, 100) % der Gegentore, der zweite den Rest; Minuten
    /// dann random(2, 100) · 60 / 100 und der Rest bis 60. Sonst alles für den ersten. Gegentore nur, solange das Byte
    /// nicht über 255 steigt (übernommen).
    /// Reihenfolge: <see cref="GameState"/> übergibt die Torhüter in Poolreihenfolge (A104).
    /// </summary>
    internal static void CreditGoalies(IReadOnlyList<Player> goalies, int goalsAgainst, RandomSource random)
    {
        var count = Math.Min(goalies.Count, MaxGoalies);
        if (count == 0)
            return;
        var percent = 100;
        if (count > 1 && OriginalMatch.Rnd(random, 0, 8) == 0)
            percent = OriginalMatch.Rnd(random, 0, 100);
        var first = goalsAgainst * percent / 100;
        if (goalies[0].GoalsAgainst + first <= 255)
            goalies[0].CountGoalie(first, minutes: 0);
        if (count > 1 && goalies[1].GoalsAgainst + goalsAgainst - first <= 255)
            goalies[1].CountGoalie(goalsAgainst - first, minutes: 0);
        var minutesPercent = percent == 100 ? 100 : OriginalMatch.Rnd(random, 2, 100);
        var minutes = minutesPercent * MatchMinutes / 100;
        goalies[0].CountGoalie(goalsAgainst: 0, minutes);
        if (count > 1)
            goalies[1].CountGoalie(goalsAgainst: 0, MatchMinutes - minutes);
    }
}

/// <summary>
/// Kaderplatz des zuletzt gewählten Torschützen, DGROUP 0xE2A7 (Torschütze 0x541D9).
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x541D9(Verein, Art, Schalter) sucht den ersten Managersatz m = 0 … 5, dessen Feld 965B + 0x1AF · m + 0x14 gleich dem
/// Verein ist (Datei 0x541E7–0x541FA, 0x54339–0x54342). Hat der Kader dieses Satzes mehr als drei eingesetzte Spieler
/// (0x120:0x66(m, 1), Datei 0x5420E–0x54217), wählt 0x386D1 den Schützen in [0xE2A7] (einziger Schreiber, Datei 0x5422C) und die
/// Vorlage in [0xE2A6]; sonst bleibt [0xE2A7] vom letzten Aufruf stehen. Bei einem Tor zählen danach Kaderplatz [0xE2A7] des
/// Satzes m (+0x22/+0x03 je Wettbewerb DGROUP 0xD0BF) und, nur in Wettbewerb 0, dessen Poolsatz +0x1B (Datei 0x5427E–0x54333).
/// Unbenutzte Managersätze 1–3 tragen Verein 0 (FILE52, <c>OriginalExport.Managers.cs</c>): Tore des Vereinssatzes 0 in einer
/// Managerpaarung zählen also auf dem Platz des zuletzt gewählten Schützen im ersten freien Satz und, da dieser Platz keinen Spieler
/// hat, auf Poolsatz 0 (Verlauf FILE52 Tag 3: EISBÄREN BERLIN gegen ES WEIßWASSER, Satz 1 Platz 18 und 24, Pool 0 +0x1B = 2;
/// <see cref="SquadModule.CountVacantGoal"/>). [0xE2A7] liegt im initialisierten DGROUP (Datei 0x25077 = 0) und nicht im
/// Spielstand: nach dem Programmstart 0. [APPROX] Das Remake beginnt auch nach dem Laden eines Stands mit 0 (das Original behält
/// den Wert, wenn im selben Programmlauf geladen wird).
/// </remarks>
public sealed class ScorerRegister
{
    /// <summary>DGROUP 0xE2A7: Kaderplatz des zuletzt gewählten Schützen.</summary>
    public int Slot { get; internal set; }
}

/// <summary>Tor eines Vereins ohne eigenen Managersatz, das 0x541D9 einem freien Managersatz gutschreibt (<see cref="ScorerRegister"/>).</summary>
/// <param name="Record">Managersatz (erster freier Satz 1–3).</param>
/// <param name="Slot">Kaderplatz [0xE2A7] beim Tor.</param>
public readonly record struct VacantGoal(int Record, int Slot);
