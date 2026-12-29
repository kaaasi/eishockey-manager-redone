using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Kaderplatz eines Managervereins während der Minutenrechnung (Kaderplatz des Originals: DGROUP 0x5DC3 + 0x618 · Manager
/// + 0x34 · Platz). Fundstellen <c>docs/spielberechnung.md</c> §13.
/// </summary>
public sealed class LivePlayer
{
    public required Player Player { get; init; }

    /// <summary>
    /// Aufstellungsplatz (Kaderplatz +0x15): 0 Reserve, sonst Bit 7 Teil (0 Abwehr, 1 Sturm) und Bits 0–6 Reihe + 1;
    /// der Torhüter steht auf 1 (Abwehr, Reihe 0). Ändert sich im Spiel nur durch den Eingriff über Kopf/Logo
    /// (<see cref="LiveLineup.Apply"/>, Datei 0x41533).
    /// </summary>
    public int Position { get; internal set; }

    /// <summary>Eingesetzt (Kaderplatz +0x0A ≠ 0); auf der Strafbank 0.</summary>
    public bool Dressed { get; internal set; }

    /// <summary>Energie im Spiel (Kaderplatz +0x1B), 1 … 99.</summary>
    public int Energy { get; internal set; }

    /// <summary>Torhüter (Rollenwert, Spielerfeld 0x18 = 0).</summary>
    public bool Goalie => Player.Role == PlayerRole.Goalkeeper;

    /// <summary>Teil laut Aufstellungsplatz (Bit 7).</summary>
    public int Part => (Position & 0x80) != 0 ? 1 : 0;

    /// <summary>Reihe laut Aufstellungsplatz (−1 = Reserve).</summary>
    public int Line => (Position & 0x7F) - 1;

    /// <summary>Tore dieses Spiels (Gewicht der Schützenwahl 0x386D1, Kaderplatz +0x03 wächst im Original sofort).</summary>
    public int MatchGoals { get; internal set; }

    /// <summary>Minuten als Torhüter in diesem Ligaspiel (Spielerfeld 0x1F, <see cref="OriginalMinutes.CountGoalieMinute"/>).</summary>
    public int GoalieMinutes { get; internal set; }

    /// <summary>Gegentore als Torhüter in diesem Ligaspiel (Kaderplatz +0x03, <see cref="OriginalMinutes.CountGoalAgainst"/>).</summary>
    public int GoalsAgainst { get; internal set; }

    /// <summary>
    /// A677: Kennzeichen „hat gespielt“ (Spielerfeld +0x1A Bit 7): beim Anlegen für die Aufgestellten, im Spiel für jeden neu
    /// Aufgestellten (<see cref="LiveLineup.Apply"/>). Am Spielende zählt je Kennzeichen ein Spiel (<c>MatchEngine.CreditLineup</c>).
    /// </summary>
    public bool Played { get; internal set; }

    /// <summary>A677: erst im Spiel aufgestellt – das Spiel zählt im Wettbewerb nach DGROUP 0xD0C2 (Datei 0x415CD–0x41606).</summary>
    public bool PlayedFromBench { get; internal set; }

    /// <summary>
    /// A808: Minuten der Strafe, mit der der Spieler zuletzt auf die Strafbank ging (Kaderplatz +0x0D = Strafcode &amp; 7, Datei
    /// 0x35C07–0x35C0C); gilt nur, solange er auf einem Platz sitzt (<see cref="MatchEngine.PenaltyBoxMinutes"/>).
    /// </summary>
    public int PenaltyMinutes { get; internal set; }
}

/// <summary>Kader eines Managervereins in der Minutenrechnung.</summary>
public sealed class LiveSquad
{
    /// <summary>Kaderplätze in der Reihenfolge des Kaders.</summary>
    internal List<LivePlayer> Players { get; } = [];

    /// <summary>„5 − Level“ des Managers (DGROUP 0xED8).</summary>
    public int Difficulty { get; init; } = 2;

    /// <summary>Zähler des Wettbewerbs dieses Spiels (DGROUP 0xD0BF); die Tore im Spiel wachsen im Original dort.</summary>
    public CompetitionSlot Slot { get; internal set; }

    /// <summary>Taktik des Managers (Linienwechsel, Minuten-Vorgabe).</summary>
    public Tactics? Tactics { get; init; }

    /// <summary>
    /// Kader des Bundestrainers (Manager 5): [ORIGINAL] 0x98F8 zählt im Spiel Länderspiele / 8 auf die Technik
    /// (<see cref="MatchEngine.ManagedLineValues"/>, <see cref="MatchEngine.NationalSquad"/>).
    /// </summary>
    public bool NationalCoach { get; init; }

    /// <summary>
    /// Torhüter auf dem Eis (DGROUP 0xDE16 + Manager): gesetzt beim Bilden der Abwehrwerte (Datei 0x9920/0x999A). Ohne
    /// Torhüter ist jeder gegnerische Abschluss ein Tor (0xA83E) und die Abwehr bricht zusammen (0x9C01).
    /// </summary>
    public bool HasGoalie { get; internal set; } = true;

    /// <summary>Steht ein eingesetzter Torhüter auf +0x15 = 1? [ORIGINAL] Bedingung von DGROUP 0xDE16 (Datei 0x0995D–0x0999A).</summary>
    internal bool GoalieInLineup => Players.Any(p => p.Dressed && p.Goalie && p.Position == 1);

    /// <summary>
    /// Feldspieler je Teil (DGROUP 0xCC37 + 2 · Manager + Teil). [ORIGINAL] geschrieben von der Neuzählung 0x38A36
    /// (<see cref="MatchEngine.RecountSkaters"/>; je Minute zu Beginn von 0x38B8F und beim Freiwerden 0x35691).
    /// [APPROX] Startwert 2 und 3 (im Original der Stand der letzten Neuzählung, auch aus 0x952C außerhalb des Spiels).
    /// Sonderfall 4 Verteidiger (Datei 0x9B42–0x9B7B) siehe <see cref="MatchEngine.ManagedLineValues"/>: [ORIGINAL] A678 (<c>abgleich/a899_spiel.py</c>): erreichbar, wenn bei offenem sechstem Platz ein Verteidiger per Rechtsklick ins Tor kommt.
    /// </summary>
    internal int[] SkatersPerPart { get; } = [2, 3];

    /// <summary>
    /// Minutenzähler der Minuten-Vorgabe je Teil und Reihe (DGROUP 0x4926 + 8 · Manager + 4 · Teil + Reihe). Im Spiel der Satz
    /// des Managers (<see cref="MatchEngine.MinuteCountersOf"/>, A549: läuft ins nächste Spiel weiter); ohne Manager neu.
    /// </summary>
    internal int[,] MinuteCounters { get; init; } = new int[2, 4];

    /// <summary>
    /// Kader eines Managervereins für ein Spiel. [ORIGINAL] Reihenfolge der Kaderplätze (<see cref="Club.Players"/>, A091):
    /// beim Start Torhüter, Abwehr, Sturm; Kauf nach Spielerart einsortiert (Datei 0x42D55, Stürmer hinten FILE07), Verkauf rückt auf (Datei 0x425B6, FILE26),
    /// Saisonwechsel unverändert (A085, FILE22/FILE23 HOK 0x06A27 + 0x34 · Platz, +0x0F je Platz gleich). Eingesetzt
    /// (+0x0A) sind die im Verein eingesetzten spielfähigen Spieler (<see cref="Club.IsDressed"/>; A168); die Energie im
    /// Spiel setzt die Spielvorbereitung (<see cref="MatchEngine.PreparedPlayerEnergy"/>).
    /// </summary>
    internal static LiveSquad Create(Club club, int difficulty, Tactics? tactics, int[,]? minuteCounters = null)
    {
        var squad = new LiveSquad { Difficulty = difficulty, Tactics = tactics, MinuteCounters = minuteCounters ?? new int[2, 4] };
        foreach (var p in club.Players)
        {
            squad.Players.Add(new LivePlayer
            {
                Player = p,
                Position = club.IsFielded(p) ? club.SlotLine(p) : club.Lineup.PositionOf(p),
                Dressed = p.Available && club.IsDressed(p),
                Energy = MatchEngine.PreparedPlayerEnergy(p),
                // A677: wie bisher die Aufstellung (CreditLineup), jetzt zu Spielbeginn festgehalten. Der Feldspieler im Tor (A672) steht
                // auf dem sechsten Feldspielerplatz und zählt damit mit. [ORIGINAL] Datei 0x54918–0x54927: Die Spielabrechnung zählt jeden Platz mit +0x0A ≠ 0
                // (eingesetzt) und +0x15 ≠ 0 (auch den sechsten, +0x15 = 1; vgl. MatchGate.cs).
                Played = club.Lineup.Contains(p) || club.IsFielded(p),
            });
        }
        return squad;
    }

    /// <summary>Kaderplatz +0x15 für einen Platz der Aufstellung: Block b = Reihe b beider Teile.</summary>
    public static int PositionOf(LineupSlot slot) => slot.Role switch
    {
        PlayerRole.Goalkeeper => 1,
        PlayerRole.Defender => slot.Block + 1,
        _ => 0x80 | (slot.Block + 1),
    };

    /// <summary>Gibt es einen eingesetzten Spieler in der vierten Reihe dieses Teils? [ORIGINAL] Datei 0x8E5F.</summary>
    public bool HasFourthLine(int part) => Players.Any(p => p.Dressed && p.Position == (part << 7) + 4);
}
