namespace EishockeyManager.Core;

/// <summary>
/// Eingriff in eine laufende Managerpaarung als Befehle des Spielkerns (Teil A3,;
/// <c>docs/archiv/analyse/re-livespiel.md</c> §10). Der Live-Bildschirm setzt Klicks in diese Befehle um;
/// sie wirken ab der nächsten Rechnung auf die <see cref="LiveTeam"/> der Paarung.
/// <list type="bullet">
/// <item>[ORIGINAL] Nur für den Verein der angeklickten Seite mit Manager (Vereinsfeld 0x16 ≠ 0, Datei 0x38E5F/0x38E7B):
///   sonst ändert kein Befehl etwas (<see cref="LiveTeam.Managed"/>).</item>
/// <item>[ORIGINAL] Einsatz: Vereinsfeld 0x26 = Treffer − 1 (Datei 0x38ECD–0x38EFE), über 26 Pixelspalten 0, 4 … 100.</item>
/// <item>[ORIGINAL] Angriff: Vereinsfeld 0x2C Bits 4–6 = Treffer − 1 (Datei 0x38F02–0x38F40), 0 … 7; Modus und Torhüterbit bleiben.</item>
/// <item>[ORIGINAL] Reihe auf dem Eis je Teil: Vereinsfeld 0x2E + 2t = j (Datei 0x38F44–0x38FBE); die vierte Reihe (j = 3) nur,
///   wenn 0x08E5F (<see cref="LiveSquad.HasFourthLine"/>) einen eingesetzten Spieler meldet.</item>
/// <item>[ORIGINAL] Nach Schieber und Lampen keine Neuzählung und kein Neuzeichnen; erst die Anzeigetafel am Minutenende zeigt
///   den Stand. Das Nachführen 0x939A überschreibt Einsatz und Angriff in der nächsten geraden Minute, außer bei „MANUELL“
///   (<see cref="OriginalMinutes.FollowTactics"/>, A176); die Reihe gilt bis zum nächsten Reihenwechsel 0x8EF2.</item>
/// <item>[ORIGINAL] Eingriff über Kopf/Logo (Datei 0x38FC0–0x38FED → 0x5434C): Aufstellung bzw. Taktik mit Kennzeichen „im
///   Spiel“ (DGROUP 0x2D6 + Manager, von der Spielabrechnung Datei 0x54821 auf 5 gesetzt; [ORIGINAL] kein Rücksetzen (einziger Schreiber Datei 0x54821, einziger Leser 0x54376, Startwert 5), es
///   gilt „≠ 0 = im Spiel“), danach Feldspieler neu zählen 0x38A36 (Datei 0x5438D–0x54419, <see cref="MatchEngine.RecountSkaters"/>).</item>
/// </list>
/// </summary>
public static class MatchIntervention
{
    /// <summary>[ORIGINAL] Größter Einsatz (Schieber 0x534BC mit n = 100).</summary>
    public const int MaxEffort = 100;

    /// <summary>[ORIGINAL] Größte Angriffsstufe (Schieber mit n = 7, Bits 4–6).</summary>
    public const int MaxAttack = 7;

    /// <summary>[ORIGINAL] Vier Reihen je Teil (Lampen k = 0 … 3, Datei 0x38FB1).</summary>
    public const int LineCount = 4;

    /// <summary>Einsatz setzen (0 … 100). Liefert false ohne Manager oder bei einem Wert außerhalb.</summary>
    internal static bool SetEffort(LiveTeam team, int effort)
    {
        if (!team.Managed || effort is < 0 or > MaxEffort)
            return false;
        team.Effort = effort;
        return true;
    }

    /// <summary>Angriffsstufe setzen (0 … 7). Liefert false ohne Manager oder bei einem Wert außerhalb.</summary>
    internal static bool SetAttack(LiveTeam team, int attack)
    {
        if (!team.Managed || attack is < 0 or > MaxAttack)
            return false;
        team.AttackLevel = attack;
        return true;
    }

    /// <summary>
    /// Reihe <paramref name="line"/> (0 … 3) des Teils <paramref name="part"/> (0 Abwehr, 1 Sturm) aufs Eis. Liefert false
    /// ohne Manager, bei ungültigen Werten und für die vierte Reihe ohne eingesetzten Spieler (Datei 0x38F80–0x38F99).
    /// </summary>
    internal static bool SetLine(LiveTeam team, int part, int line)
    {
        if (!team.Managed || part is < 0 or > 1 || line is < 0 or >= LineCount)
            return false;
        if (line == LineCount - 1 && !(team.Squad?.HasFourthLine(part) ?? false))
            return false;
        if (part == 0)
            team.DefenseLine = line;
        else
            team.AttackLine = line;
        return true;
    }

    /// <summary>[ORIGINAL] Datei 0x38FCF–0x38FED: linke Taste (Maustaste 1) Aufstellung, rechte (3) Taktik.</summary>
    public static InterventionMode ModeFor(bool rightButton) => rightButton ? InterventionMode.Tactics : InterventionMode.Lineup;

    /// <summary>Aufstellung des Vereins bzw. des Bundestrainers in den Spielkader übernehmen und die Feldspieler neu zählen.</summary>
    internal static void TakeOverLineup(GameState game, LiveTeam team, Club club)
    {
        if (MatchEngine.CoachOf(game, club) is { } coach)
            MatchEngine.ApplyNationalLineup(team, coach);
        else
            LiveLineup.Apply(team, club);
    }

    /// <summary>
    /// Bildschirm eines Eingriffs verlassen. Aufstellung: [ORIGINAL] Datei 0x41513–0x4151A ruft 0x952C; die Neuzählung und die Vereinsfelder
    /// 0x18–0x1D kommen aus den Kaderplätzen des laufenden Spiels, Bestrafte und Verletzte (+0x0A = 0) also ohne
    /// (<see cref="MatchEngine.OnLineupLeftInMatch"/>). Taktik: <see cref="OnTacticsLeft"/>.
    /// </summary>
    internal static void OnScreenLeft(GameState game, LiveTeam team, Club club, InterventionMode screen)
    {
        if (screen == InterventionMode.Tactics)
        {
            team.TacticsBlock = game.Squads.TacticsBlockOf(club);
            OnTacticsLeft(team, MatchEngine.CoachOf(game, club)?.Tactics ?? club.Tactics);
            return;
        }
        if (MatchEngine.CoachOf(game, club) is { } coach)
            coach.OrderFormation();
        else
            club.OrderLineupCells();
        TakeOverLineup(game, team, club);
        MatchEngine.OnLineupLeftInMatch(team);
    }

    /// <summary>
    /// Taktikbildschirm im Spiel verlassen. [ORIGINAL] 0x48E62 schreibt Vereinsfeld 0x26 = Grundwert + Zuschlag „Unentschieden“ des gezeigten Blocks ohne Bedingung, auch
    /// ohne Änderung und bei jedem Spielstand (Datei 0x4902B–0x4903E); dasselbe Feld liest die Minutenrechnung sofort. Mit Reihe überschreibt es das
    /// Nachführen 0x939A in der nächsten geraden Minute (außer „MANUELL“), ohne Reihe gilt es bis zum Spielende. Die Angriffsbits 0x2C schreibt der
    /// Bildschirm nicht: Ein geänderter Angriff wirkt erst mit 0x939A, ohne Reihe also nicht in diesem Spiel. Nachbildung
    /// <c>r36_aufstellung_reste.py</c>, Abschnitt 1.
    /// </summary>
    internal static void OnTacticsLeft(LiveTeam team, Tactics tactics)
    {
        if (!team.Managed)
            return;
        tactics.TrimEffort(team.TacticsBlock);
        team.Effort = Math.Clamp(tactics.EffortAfterScreen(team.TacticsBlock), 0, MaxEffort);
    }

    /// <summary>
    /// Nach Aufstellung/Taktik im Spiel (Datei 0x5438D–0x54419): Feldspieler des Managervereins neu zählen (0x38A36). Die
    /// geänderte Aufstellung selbst übernimmt der Aufrufer in <see cref="LiveTeam.Squad"/>.
    /// </summary>
    internal static void AfterLineup(LiveTeam team)
    {
        if (team.Managed)
            MatchEngine.RecountSkaters(team);
    }
}

/// <summary>
/// Übernahme einer im Spiel geänderten Aufstellung in die Minutenrechnung (Eingriff über Kopf/Logo B3;
/// <c>docs/archiv/analyse/re-livespiel.md</c> §15). Im Original schreiben Aufstellung und Minutenrechnung dieselben Kaderplätze
/// (DGROUP 0x5DC3 + 0x618 · Manager + 0x34 · Platz); das Remake führt sie getrennt (<see cref="Club.Lineup"/> und
/// <see cref="LiveSquad"/>) und gleicht nach dem Eingriff ab.
/// <list type="bullet">
/// <item>[ORIGINAL] Platz +0x15 aus der Aufstellung, auch für einen Spieler ohne Zelle im Gitter (<see cref="Club.MatchPosition"/>); Energie (+0x1B) und Tore des Spiels
///   bleiben.</item>
/// <item>[ORIGINAL] Eingesetzt +0x0A wie in der Aufstellung, außer für Spieler auf der Strafbank (dort +0x0A = 0 bis zum
///   Freiwerden 0x35691) und im Spiel Verletzte (Datei 0x5C50 → +0x0A = 0).</item>
/// <item>A443: [ORIGINAL] Das Aufstellen 0x41533 schreibt +0x0A = 1 ohne Blick auf die Strafbank (Datei 0x415AF–0x415B2), aber
///   der Klick der Aufstellung erreicht es für einen Bestraften nicht: Jede Strafe setzt Status +0x09 Bit 0 und +0x0D = Minuten
///   (Datei 0x35BFD–0x35C0C), und der Klick auf einen Spieler mit Status 1 oder 2 meldet nur und bricht ab (Datei
///   0x40DAF–0x40E2A). Ein Bestrafter bleibt also bis zum Freiwerden draußen – wie hier. A808: Die Aufstellung im Spiel sperrt
///   den Klick ebenso (<see cref="Club.ClickPlayerInMatch"/> über <see cref="MatchEngine.PenaltyBoxMinutes"/>); der Abgleich
///   hält ihn zusätzlich draußen, falls er vor der Strafe aufgestellt war und seinen Platz behält.</item>
/// <item>A677: [ORIGINAL] Ein im Spiel neu Aufgestellter ohne Kennzeichen „hat gespielt“ (+0x1A Bit 7) bekommt es und ein Spiel
///   (Datei 0x415B7–0x41622, <see cref="LivePlayer.Played"/>); wer herausgenommen wird, behält sein Spiel. [ORIGINAL] S07 (A898):
///   gezählt wird sofort beim Aufstellen (<see cref="Club.ClickPlayerInMatch"/>, <see cref="MatchEngine.CountPlacedInMatch"/>), auch
///   wenn der Spieler im selben Eingriff wieder herauskommt; die Aufgestellten beim Spielbeginn zählen vor den Minuten
///   (<c>MatchEngine.LiveCredit.cs</c>).</item>
/// <item>[ORIGINAL] Danach Feldspieler neu zählen 0x38A36 (Datei 0x5438D–0x54419, <see cref="MatchIntervention.AfterLineup"/>).</item>
/// <item>[ORIGINAL] Ein Managerverein ohne Reihe (Aufstellung nach einer Verletzung) liest dieselben Kaderplätze: Strafen und Verletzungen
///   0x378C5, Torschützen 0x386D1; hier <see cref="LiveTeam.PenaltyPlayers"/>. Seine Stärke kommt aus den Vereinsfeldern
///   (<see cref="MatchEngine.OnLineupLeftInMatch"/>).</item>
/// </list>
/// </summary>
public static class LiveLineup
{
    /// <summary>Aufstellung des Vereins in den Spielkader <paramref name="team"/> übernehmen und neu zählen.</summary>
    internal static void Apply(LiveTeam team, Club club)
    {
        if (!team.Managed || team.PenaltyPlayers is not { } squad)
            return;
        var boxed = team.Box.Occupants.Where(o => o is not null).ToHashSet();
        foreach (var p in squad.Players)
        {
            // [ORIGINAL] Ein Verletzter behält +0x15: Ihn stellt im Spiel niemand um (Datei 0x40E01–0x40E27).
            var position = p.Player.InjuredGames > 0 ? p.Position : club.MatchPosition(p.Player);
            var touched = position != p.Position;
            p.Position = position;
            if (!boxed.Contains(p))
                p.Dressed = p.Player.Available && club.IsDressed(p.Player);
            // A677; S07: mit Zählung beim Spielbeginn sofort gezählt (MatchEngine.LiveCredit.cs), sonst am Spielende.
            if (touched && position != 0 && p.Dressed && !p.Played && !MatchEngine.CountPlacedInMatch(club, p.Player))
                p.Played = p.PlayedFromBench = true;
        }
        MatchIntervention.AfterLineup(team);
    }
}
