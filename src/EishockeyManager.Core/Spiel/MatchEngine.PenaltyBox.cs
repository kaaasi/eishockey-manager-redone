using System.Runtime.CompilerServices;

namespace EishockeyManager.Core;

/// <summary>
/// A808 (Teil-V): Strafbank-Stand eines Spielers in der laufenden
/// Paarung als Abfrage für die Aufstellung im Spiel.
/// <list type="bullet">
/// <item>[ORIGINAL] Jede Strafe eines Feldspielers setzt Kaderplatz +0x0A = 0, Status +0x09 Bit 0 und +0x0D = Strafcode &amp; 7,
///   also 2 bzw. 5 Minuten (Datei 0x35BFD–0x35C0C). Das Freiwerden 0x35691 setzt +0x0A zurück, löscht Bit 0 und +0x0D (Datei
///   0x35791–0x3579A). Status 1 gilt also genau, solange der Spieler auf einem Platz der Strafbank sitzt
///   (<see cref="PenaltyBox.Occupants"/>).</item>
/// <item>[ORIGINAL] Im Spiel zählt +0x0D nicht herunter: die beiden Abzüge stehen in der Spielabrechnung nach dem Spiel (Datei
///   0x5487C–0x5488C und 0x548EB–0x5490C, nur Liga). Die Hinweiszeile zeigt also die volle Strafe (2 bzw. 5), nicht die
///   Restzeit der Strafbank.</item>
/// <item>[ORIGINAL] Auch die Nationalaufstellung des Bundestrainers fragt ab (Aufräumkonzept K2, Datei 0x40DAF–0x40E27 ohne
///   Sonderfall für Manager 5; <see cref="NationalCoach.ClickPlayerInMatch"/>). [APPROX] Was nach dem Spiel mit +0x0D/Bit 0 eines bei Spielende noch Bestraften geschieht (Abzug 0x5490C, Löschen 0x551D4–0x551E0), bildet
///   das Remake nicht ab: nach dem Spiel ist niemand mehr auf der Strafbank.</item>
/// </list>
/// Darstellungszustand der laufenden Paarung, nicht im Spielstand (wie <see cref="LiveTeam"/>).
/// </summary>
public static partial class MatchEngine
{
    private static readonly ConditionalWeakTable<Club, LiveTeam> PenaltyBoxTeams = new();

    /// <summary>Anschluss in <see cref="BeginMatch"/>: Mannschaft der neuen Paarung des Vereins merken bzw. vergessen.</summary>
    private static void TrackPenaltyBox(Club club, LiveTeam? team)
    {
        if (team is null)
            PenaltyBoxTeams.Remove(club);
        else
            PenaltyBoxTeams.AddOrUpdate(club, team);
    }

    /// <summary>
    /// Strafminuten (+0x0D: 2 oder 5) eines Spielers des Vereins, der in der laufenden bzw. letzten Paarung des Vereins auf der
    /// Strafbank sitzt (Status +0x09 Bit 0), sonst 0. Nur im Spiel sinnvoll (Aufstellung mit Kennwert „im Spiel“).
    /// </summary>
    public static int PenaltyBoxMinutes(Club club, Player player)
    {
        ArgumentNullException.ThrowIfNull(club);
        if (!PenaltyBoxTeams.TryGetValue(club, out var team))
            return 0;
        foreach (var occupant in team.Box.Occupants)
            if (occupant is not null && ReferenceEquals(occupant.Player, player))
                return occupant.PenaltyMinutes;
        return 0;
    }

    // Strafbank der Managervereine nach den Spielen des Tages leeren.
    // [ORIGINAL] Die Tagesfunktion 0x54C9F ruft nach allen Spielen des Tages (Liga 0x35EA4, DEB-Pokal 0x35E4C, Europapokal 0x3139F,
    // WM 0x31934; Datei 0x55039–0x5506D) für jeden Manager m = 0 … [0x386] − 1 bis zu 250-mal 0x35540(Verein des Managers, 1), bis
    // keine Strafe mehr läuft (Datei 0x550A0–0x550DC). Jede ablaufende Strafe gibt den Spieler frei (0x35691) und zählt die
    // Feldspieler neu (0x38A36: Vereinsfeld 0x32, 0x2C Bit 3). Danach setzt die Schleife Datei 0x550DE–0x55194 die noch
    // eingetragenen Spieler der beiden Plätze wieder ein (+0x0A aus dem Satz, +0x09 Bit 0 und +0x0D gelöscht). Computervereine behalten
    // ihre Strafbank bis zur nächsten Vorbereitung (Squad.Tactics.MatchCarryOver.cs). Beleg: Verlauf FILE52 Tag 5, ES WEIßWASSER nach der
    // in 60 Minuten entschiedenen Pokalpaarung 0x32/0x33 = 4/9 → 5/0 (Mitschnitt tag05-schreiber: 0x32 04 → 05 in 0x38A36,
    // Kette über 0x35691, vor der Pokalwertung 0x34B76).
    // Schon am Ende jedes Spieltagsablaufs 0x36B5D läuft dieselbe Leerung für die Vereine der Managersätze 0 … 5 (Datei 0x377F7–0x37831,
    // je Satz, bis keine Strafe mehr läuft): Satz 5 trägt das Land des Bundestrainers (0xFD ohne Amt, 0x35540 kehrt dann zurück), ein
    // Managersatz ohne Manager den Vereinssatz 0 (+0x14 = 0, FILE01, FILE52, FILE84; Verlauf FILE84 TAG02, Startuhr 12:00:00: SB ROSENHEIM
    // steht nach einer 5-Minuten-Strafe in Minute 59 auf 5/0). Der Zähler [bp−0xA] mit der Grenze 0x7D0 zählt nur
    // Sätze, nicht Aufrufe (Datei 0x3782A), begrenzt also nichts. Ein Land ohne Bundestrainer und die übrigen
    // Computervereine behalten ihre Strafbank.
    // [APPROX] Das Remake leert sie am Ende der Paarung (nach Tabelle und Statistik des Termins) statt nach allen Wettbewerben des
    // Tages; dazwischen liest nichts die Felder (ein Managerverein spielt einmal am Tag).

    /// <summary>[ORIGINAL] Höchstens 250 Aufrufe je Manager (Datei 0x550BA: <c>cmp [bp-1], 0xFA</c>).</summary>
    private const int MaxPenaltyBoxTicks = 250;

    /// <summary>Strafbank eines Vereins der sechs Managersätze leeren und die Felder vom Spielende neu festhalten (siehe oben).</summary>
    private static void EmptyManagerPenaltyBox(GameState game, Club club, LiveTeam team)
    {
        if (!game.Squads.InManagerRecord(club))
            return;
        for (var i = 0; i < MaxPenaltyBoxTicks && team.Box.Tick() != 0; i++)
        {
        }
        team.Box.Record?.EndDay();
        var tactics = FieldTactics(game, club);
        tactics.RecordMatchEnd(tactics.MatchLineMode, tactics.MatchFavorite, tactics.MatchLineMinutes(0), tactics.MatchLineMinutes(1),
            team.Box.Skaters, team.Box.State, team.GoaliePulled);
    }
}
