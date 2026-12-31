namespace EishockeyManager.Core;

/// <summary>
/// Neuzählung der Feldspieler außerhalb des Spiels. [ORIGINAL] 0x952C ruft als Erstes 0x38A36 (Datei 0x9567), also an jedem Tag mit Ereignis vor
/// den Menüs und vor den Spielen (Datei 0x54DAA, 0x54FBF), beim Verlassen der Aufstellung (Datei 0x4151A) und beim Spielstart (Datei 0x2A073). Die
/// Neuzählung schreibt Vereinsfeld 0x32, bei fehlendem Torhüter die Abwehrreihe 0x2E = 0 und 0x2C Bit 3 genau bei sechs Feldspielern; die Reihen
/// auf dem Eis 0x2E/0x30 und die Strafbank 0x33 liest sie aus dem Vereinssatz. Bit 3 vom Ende des letzten Spiels ist bei einem Managerverein
/// deshalb vor dem nächsten Spiel schon wieder gelöscht und stellt dessen Abwehrreihe nicht um (<see cref="Tactics.BeginMatchDay"/>). Danach
/// rechnet 0x952C die Teamwerte mit den gezählten Verteidigern (vier: Sonderfall Datei 0x9B42). Beleg: Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_aufstellung_reste.py</c>, Abschnitt 6; an 215 von 223 Managersätzen der Originalstände (FILE01–FILE92,
/// Verläufe) stehen die drei Felder auf dieser Rechnung, bei den acht übrigen lief 0x952C seit der letzten Änderung nicht (Nationalteam ohne Kader oder
/// vor dem ersten Lauf, FILE84A mit getauschten Sätzen).
/// </summary>
public static partial class MatchEngine
{
    /// <summary>Kader eines Managervereins wie für 0x952C, die Feldspieler schon neu gezählt; schreibt nichts.</summary>
    private static LiveSquad ClubLineupSquad(Club club)
    {
        var squad = LiveSquad.Create(club, 0, null);
        CountOutsideMatch(squad, club.Tactics);
        return squad;
    }

    /// <summary>0x38A36 mit den Vereinsfeldern <paramref name="fields"/>; das Ergebnis steht im Kader und in der gelieferten Mannschaft.</summary>
    private static LiveTeam CountOutsideMatch(LiveSquad squad, Tactics fields)
    {
        var (defenseLine, attackLine, penaltyBox) = fields.RecountFields;
        var team = new LiveTeam { Managed = true, InjuryManager = 0, PenaltySquad = squad, DefenseLine = defenseLine, AttackLine = attackLine };
        team.Box.State = penaltyBox;
        RecountSkaters(team);
        return team;
    }

    /// <summary>0x952C: Neuzählung in die Vereinsfelder <paramref name="fields"/> schreiben, Teamwerte als Ergebnis.</summary>
    private static (PartValues Defense, PartValues Attack) WriteRecount(LiveSquad squad, Tactics fields)
    {
        var count = CountOutsideMatch(squad, fields);
        fields.RecordRecount(count.DefenseLine, count.Box.Skaters, count.GoaliePulled);
        var (defense, attack, _) = ManagedTeamValues(squad);
        return (defense, attack);
    }

    /// <summary>Managerwert eines Managervereins aus der Aufstellung (0x952C mit Schalter 1; bei weniger als neun Spielern 100).</summary>
    internal static int ClubManagerValue(Club club, bool nineOrMore) => ManagedTeamValues(ClubLineupSquad(club), nineOrMore).ManagerValue;

    /// <summary>
    /// 0x952C für einen Managerverein: Neuzählung und Teamwerte in den Vereinssatz schreiben. Davor rückt nach, wer in seiner Reihe keine Zelle
    /// hatte, und die Zellen stehen lückenlos in Kaderfolge (<see cref="Club.OrderLineupCells"/>); an der Rechnung ändert das nichts.
    /// </summary>
    internal static void WriteClubLineupValues(Club club)
    {
        club.OrderLineupCells();
        var (defense, attack) = WriteRecount(LiveSquad.Create(club, 0, null), club.Tactics);
        StoreTeamValues(club, defense, attack);
    }

    /// <summary>
    /// 0x952C für das Land des Bundestrainers (Manager 5): Neuzählung in den Satz des Landes (<paramref name="fields"/>), Teamwerte aus der
    /// Aufstellung als Ergebnis.
    /// </summary>
    internal static (PartValues Defense, PartValues Attack) NationLineupValues(Lineup lineup, Tactics fields) =>
        WriteRecount(LineupSquad(lineup), fields);
}
