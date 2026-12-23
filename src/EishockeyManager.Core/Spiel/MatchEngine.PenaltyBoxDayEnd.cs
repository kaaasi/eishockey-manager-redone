namespace EishockeyManager.Core;

/// <summary>
/// Strafbank der Managervereine nach den Spielen des Tages leeren.
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Tagesfunktion 0x54C9F ruft nach allen Spielen des Tages (Liga 0x35EA4, DEB-Pokal 0x35E4C, Europapokal 0x3139F,
/// WM 0x31934; Datei 0x55039–0x5506D) für jeden Manager m = 0 … [0x386] − 1 bis zu 250-mal 0x35540(Verein des Managers, 1), bis
/// keine Strafe mehr läuft (Datei 0x550A0–0x550DC). Jede ablaufende Strafe gibt den Spieler frei (0x35691) und zählt die
/// Feldspieler neu (0x38A36: Vereinsfeld 0x32, 0x2C Bit 3). Danach setzt die Schleife Datei 0x550DE–0x55194 die noch
/// eingetragenen Spieler der beiden Plätze wieder ein (+0x0A aus dem Satz, +0x09 Bit 0 und +0x0D gelöscht). Computervereine behalten
/// ihre Strafbank bis zur nächsten Vorbereitung (Squad.Tactics.MatchEnd.cs). Beleg: Verlauf FILE52 Tag 5, ES WEIßWASSER nach der
/// in 60 Minuten entschiedenen Pokalpaarung 0x32/0x33 = 4/9 → 5/0 (Mitschnitt <c>tag05-schreiber</c>: 0x32 04 → 05 in 0x38A36,
/// Kette über 0x35691, vor der Pokalwertung 0x34B76).
/// [APPROX] Das Remake leert sie am Ende der Paarung (nach Tabelle und Statistik des Termins) statt nach allen Wettbewerben des
/// Tages; dazwischen liest nichts die Felder (ein Managerverein spielt einmal am Tag).
/// </remarks>
public static partial class MatchEngine
{
    /// <summary>[ORIGINAL] Höchstens 250 Aufrufe je Manager (Datei 0x550BA: <c>cmp [bp-1], 0xFA</c>).</summary>
    private const int MaxPenaltyBoxTicks = 250;

    /// <summary>Strafbank des Managervereins <paramref name="club"/> leeren und die Felder vom Spielende neu festhalten.</summary>
    private static void EmptyManagerPenaltyBox(GameState game, Club club, LiveTeam team)
    {
        if (IsNation(club) || !game.Managers.Any(m => m.ClubIndex == club.Index))
            return;
        for (var i = 0; i < MaxPenaltyBoxTicks && team.Box.Tick() != 0; i++)
        {
        }
        team.Box.Record?.EndDay();
        club.Tactics.RecordGoaliePulled(team.GoaliePulled);
        club.Tactics.RecordMatchEnd(club.Tactics.MatchLineMode, club.Tactics.MatchFavorite, club.Tactics.MatchLineMinutes(0),
            club.Tactics.MatchLineMinutes(1), team.Box.Skaters, team.Box.State);
    }
}
