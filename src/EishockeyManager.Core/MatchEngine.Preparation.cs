namespace EishockeyManager.Core;

/// <summary>Spielvorbereitung 0x8365: Einsatz und Angriff vor dem Spiel.</summary>
public static partial class MatchEngine
{
    /// <summary>
    /// [ORIGINAL] Spielvorbereitung 0x8365 je Paarung (Aufrufe Datei 0x36D12/0x36D49, vor der Minutenschleife):
    /// <list type="number">
    /// <item>Stärke 0x368B1(Verein, Gewichtung 1, Minute 0, Differenz 0, neu) beider Vereine, doppelt verglichen (Datei
    ///   0x839D–0x83D6, <c>shl ax,1</c>); 0x368B1 ruft 0x977F mit „im Spiel“ = 1, also mit Energie der Reihe und mit dem
    ///   Einsatz 0x26 des letzten Spiels (<see cref="Tactics.MatchEffort"/>, Datei 0x9C66). Eigene Stärke ≥ gegnerische →
    ///   Favorit (0x2C Bit 7, Zeile DGROUP 0x491C + 5). Je Aufruf nur der Satz des ersten Vereins; zuerst Heim, dann Gast –
    ///   der Gast vergleicht mit dem schon geschriebenen Grundwert des Heimvereins.</item>
    /// <item>|Differenz| &lt; 25 → Grundwert 60, sonst 40 (Datei 0x8400–0x841C). Ohne Manager (Vereinsfeld 0x16 = 0) oder
    ///   bei Einsatz „AUTOM.“ (DGROUP 0xA6FA + Manager = 0): Zuschläge 0x27–0x2B und 0x26 = 0x2D = Grundwert, ohne Zuschlag
    ///   „Unentschieden“ (Datei 0x8443–0x847D).</item>
    /// <item>Ohne Manager oder bei Angriff „AUTOM.“: nur die Zeile 0x35–0x3A; die Angriffsbits 0x2C (4–6) bleiben aus dem
    ///   letzten Spiel stehen (Datei 0x8481–0x84BD, <see cref="Tactics.MatchAttack"/>).</item>
    /// </list>
    /// Die Zeilen der Automatik nimmt 0x939A in den geraden Minuten der Managerpaarung (<see cref="OriginalMinutes.FollowTactics"/>
    /// mit <see cref="LiveTeam.TacticsStrength"/>); die Anzeige „AUTOM.“ hält <see cref="Tactics.RecordAutoLine"/> fest (A180).
    /// [ORIGINAL] Das Original ruft 0x368B1 mit den Reihen 0x2E/0x30 aus dem Vorspiel; das Remake mit den gespeicherten Reihen
    /// (<see cref="Tactics.MatchDefenseLine"/>; Computervereine wechseln Reihen nur in Managerpaarungen). 0x977F bildet den
    /// Managerverein dabei aus den Vereinsfeldern 0x18–0x1D, weil die Liste DGROUP 0x233 (0x52B91) erst die Live-Anzeige 0x5353C
    /// füllt; das Remake rechnet die Vorbereitung ebenso (<c>MatchEngine.PrepareFromClubFields</c>, A080).
    /// [ORIGINAL] Managervereine mit „SEMI“/„MANUELL“ beginnen mit 0x26/0x2C vom Ende des Vorspiels bzw. vom letzten Verlassen
    /// des Taktikbildschirms (A553, Datei 0x4902B–0x4903E, <see cref="SquadModule.OnTacticsLeft"/>; die Angriffsbits schreibt er
    /// nicht), bis 0x939A sie in der ersten geraden Minute nachführt (außer „MANUELL“). Länderspiele (WM und
    /// Freundschaftsspiel, Datei 0x36F27/0x36F5A) bereitet 0x8365 ebenso vor (A494, <see cref="PrepareNationalMatch"/>).
    /// </summary>
    public static void PrepareMatch(GameState game, Club home, Club away, LiveTeam homeTeam, LiveTeam awayTeam)
    {
        if (IsNation(home) || IsNation(away))
        {
            PrepareNationalMatch(game, home, away, homeTeam, awayTeam);
            return;
        }
        // [ORIGINAL] 0x8365 schreibt nur den Satz des ersten Arguments (Datei 0x83DA–0x847D über [bp-0x8]) und läuft je Paarung
        // zweimal: zuerst für den Heimverein (Datei 0x36D12, Paarungsbyte DGROUP 0x5D7B), dann für den Gast (Datei 0x36D49).
        // Der zweite Stärkevergleich liest 0x26 des Heimvereins schon mit dessen neuem Grundwert (Beleg FILE30→31).
        var awayStrength = PreparedStrength(away, awayTeam, homeTeam, away.Tactics.MatchEffort);
        var homeWritten = Prepare(game, home, homeTeam,
            PreparedStrength(home, homeTeam, awayTeam, home.Tactics.MatchEffort), awayStrength);
        var homeField = homeWritten ? homeTeam.Effort : home.Tactics.MatchEffort;
        Prepare(game, away, awayTeam, awayStrength, PreparedStrength(home, homeTeam, awayTeam, homeField));
    }

    /// <summary>Stärke 0x368B1 eines Vereins vor dem Spiel (Gewichtung 1, Minute 0) mit dem Einsatz im Vereinsfeld 0x26.</summary>
    internal static int PreparedStrength(Club club, LiveTeam team, LiveTeam opponent, int fieldEffort)
    {
        var effort = team.Effort;
        team.Effort = fieldEffort;
        var strength = OriginalMinutes.Strengths(team, opponent, 0).Normal;
        team.Effort = effort;
        return strength;
    }

    /// <summary>Vorbereitung eines Vereins; true, wenn 0x8365 den Grundwert in 0x26 schreibt (ohne Manager oder „AUTOM.“).</summary>
    private static bool Prepare(GameState game, Club club, LiveTeam team, int own, int opponent)
    {
        var tactics = club.Tactics;
        var unmanaged = !game.Seasons.IsClubActivelyManaged(club.Index);
        // A180: [ORIGINAL] Zeile der Automatik im Vereinssatz – für die Anzeige „AUTOM.“ festgehalten; ohne Manager ohne
        // Blick auf die Modi (Datei 0x842B).
        tactics.RecordAutoLine(own, opponent, unmanaged);
        team.TacticsStrength = own;
        team.TacticsOpponentStrength = opponent;
        var writesEffort = unmanaged || tactics.EffortMode == TacticMode.Auto;
        if (writesEffort)
            team.Effort = Tactics.PreparedEffort(own, opponent);
        if (unmanaged || tactics.AttackMode == TacticMode.Auto)
            team.AttackLevel = tactics.MatchAttack;
        return writesEffort;
    }

    /// <summary>
    /// [ORIGINAL] Vereinsfelder 0x26 und 0x2C (Bits 4–6) bleiben nach dem Spiel stehen (<see cref="Tactics.MatchEffort"/>), ebenso
    /// die Reihen auf dem Eis 0x2E/0x30 (<see cref="Tactics.MatchDefenseLine"/>). Länder: Einsatz und Angriff im Satz des
    /// Landes (A494, <see cref="NationalModule.NationFieldTactics"/>); [APPROX] die Reihen 0x2E/0x30 der Länder führt das Remake nicht.
    /// </summary>
    private static void KeepMatchFields(GameState game, Club club, LiveTeam team)
    {
        game.Clubs[club.Index].KeepLineEnergy(team); // Vereinsfelder 0x1E–0x25 (Club.LineEnergy.cs)
        // [ORIGINAL] Kaderplätze der Managervereine: „hat gespielt“ +0x1A Bit 7 und Energie +0x1B bleiben stehen (Player.MatchEnd.cs).
        if ((team.Squad ?? team.PenaltySquad) is { } squad)
            foreach (var p in squad.Players)
                p.Player.RecordMatchSlot(p.Played, p.Energy);
        if (IsNation(club))
        {
            game.National.NationFieldTactics(club.Index).RecordMatchFields(team.Effort, team.AttackLevel);
            return;
        }
        club.Tactics.RecordMatchFields(team.Effort, team.AttackLevel);
        club.Tactics.RecordMatchLines(team.DefenseLine, team.AttackLine);
        club.Tactics.RecordGoaliePulled(team.GoaliePulled); // A838: 0x2C Bit 3 bleibt stehen (Squad.Tactics.GoaliePulled.cs)
        // [ORIGINAL] 0x2C Bits 0–2 und 7, Minuten 0x2F/0x31, Feldspieler 0x32 und Strafbank 0x33 (Squad.Tactics.MatchEnd.cs); Favorit
        // wie 0x8365 aus den beiden Stärken der Vorbereitung (Datei 0x83D6).
        club.Tactics.RecordMatchEnd(team.LineMode, team.TacticsStrength >= team.TacticsOpponentStrength, team.OnIceMinutes[0],
            team.OnIceMinutes[1], team.Box.Skaters, team.Box.State);
    }
}
