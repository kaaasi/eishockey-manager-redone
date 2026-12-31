namespace EishockeyManager.Core;

/// <summary>
/// Spielstärke der Nationalteams (Inventur P2 Nr. 2). Fundstellen:
/// <c>docs/spielberechnung.md</c> §7, §13 und §20.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Nationalteams sind Vereinsplätze 52–63 wie alle anderen: Die Spielberechnung liest ihre Vereinsfelder
///   0x17–0x1D über 0x368B1/0x977F (Datei 0x368B1, 0x977F), es gibt keine eigene Stärkeformel. Der Lader setzt Kondition
///   und Technik je Teil aus DGROUP 0x4C4E − 2 ohne Streuung (Datei 0x2F0CC–0x2F120), Form 0x1C/0x1D = random(45, 55) und
///   Tagesform 0x17 = random(47, 53) wie bei den Vereinen (Datei 0x2EFE0, 0x2F093).</item>
/// <item>[ORIGINAL] Das Land des Bundestrainers hat Vereinsfeld 0x16 = 6 (Manager 5 + 1, Datei 0x55494) und spielt wie ein
///   Managerverein: Reihenwerte aus den eingesetzten Spielern seines Kaders (0x98F8 mit Manager 5, Kaderplätze DGROUP
///   0x5DC3 + 5 · 0x618), Technik + Länderspiele / 8 (höchstens 99), Taktik 0x939A, Reihenwechsel 0x8EF2/0x91FF mit drei
///   bzw. mit vierter Reihe vier Reihen, Energie 0x87F7 (<see cref="MatchEngine.NationalLiveTeam"/>).</item>
/// <item>[ORIGINAL] 0x952C mit Manager 5 schreibt die Vereinsfelder 0x18–0x1D des Landes aus der Aufstellung des
///   Bundestrainers (Verlassen der Aufstellung 0x41506, Tageslauf 0x54F9C–0x54FBF, nach dem Menü an WM-Tagen 0x555D6; nicht
///   nach Freundschaftsspielen, A009); diese Werte zeigen „Stärke:“ und die Stärketabelle (<see cref="NationalTeamValues"/>,
///   <see cref="UpdateNationalTeamValues"/>).</item>
/// <item>[ORIGINAL] Die Taktik-Automatik (Spielvorbereitung 0x8365) vergleicht die doppelten Stärken 0x368B1(Verein, 1, 0,
///   0, 1) beider Länder (Datei 0x83AD/0x83CA, Grenze 0x19 Datei 0x840E; <see cref="NationalMatchStrength"/>).</item>
/// </list>
/// </remarks>
public sealed partial class NationalModule
{
    /// <summary>
    /// Teamwerte eines Nationalteams (Vereinsfelder 0x18–0x1D) und seine Tagesform 0x17.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Kondition und Technik aus <see cref="NationalRatings"/> (DGROUP 0x4C4E − 2 bzw. die ausgewürfelten
    ///   Werte Deutschlands), Form und Tagesform aus dem Vereinsplatz (<see cref="MatchEngine.TeamValuesOf"/>: Lader bzw.
    ///   Wanderung).</item>
    /// <item>[ORIGINAL] Land des Bundestrainers: dieselben Felder, die 0x952C mit Manager 5 aus dessen Aufstellung schreibt
    ///   (<see cref="UpdateNationalTeamValues"/>: Verlassen der Aufstellung, Tageslauf, nach dem Menü an WM-Tagen) – der Stand
    /// der letzten Rechnung, nicht die aktuelle Aufstellung (A009; bis dahin rechnete das Remake
    ///   bei jedem Lesen aus der Aufstellung).</item>
    /// <item>[ORIGINAL] Die Form, die 0x554CF für Deutschland ohne Bundestrainer mit auswürfelt (Datei 0x55557–0x55560), steht bis
    /// zur nächsten Wanderung 0x9D1B im Vereinsplatz (<see cref="RerollNationalRatings"/>, A493).</item>
    /// </list>
    /// </summary>
    public (PartValues Defense, PartValues Attack, int DayForm) NationalTeamValues(int nation) => NationalTeamValuesOf(_game.Clubs[nation]);

    /// <summary>
    /// Wie <see cref="NationalTeamValues"/> für den Platz <paramref name="team"/> – auch für die Stärketabelle
    /// (<see cref="StrengthTable"/>, Nationalteam-Zweig). Mit <paramref name="currentLineup"/> das Land des Bundestrainers aus seiner
    /// aktuellen Aufstellung, ohne die Felder zu schreiben (Bedingungen wie <see cref="UpdateNationalTeamValues"/>).
    /// </summary>
    internal (PartValues Defense, PartValues Attack, int DayForm) NationalTeamValuesOf(Club team, bool currentLineup = false)
    {
        var nation = team.Index;
        return currentLineup && nation == NationalTeams.Germany && NationalCoach is { Nation: NationalTeams.Germany, Squad.Count: > 0 } coach
            ? MatchEngine.ShownNationValues(team, coach.TeamValueFormation(), NationFieldTactics(nation))
            : MatchEngine.StoredNationValues(team, NationalRatings(nation));
    }

    /// <summary>
    /// Reihenwert der Mannschaftsfelder in „WM Vorbereitung“ (A024). [ORIGINAL] Datei 0x3B5F5–0x3B6C4
    /// (aus 0x3B4C6): 0x977F(Verein, Reihe, Teil, 0, 0) ohne Spiel, angezeigt (Kondition + Technik) / 2 (Byte 2 + Byte 1 der
    /// Rückgabe, Datei 0x3B664–0x3B691; Packung Datei 0x9CDE–0x9D13: Kondition, Technik, Form). Land des Bundestrainers
    /// (Vereinsfeld 0x16 = 6, Datei 0x97D6–0x97E2): Spielerweg 0x98F8 mit Manager 5 (<see cref="MatchEngine.ManagedLineValues"/>
    /// über <see cref="MatchEngine.NationalSquad"/>); sonst Teamwerte + 4 − 4 · Reihe (<see cref="OriginalMatch.LineValues"/>
    /// über <see cref="NationalTeamValues"/>). Reihe 0–2, Abwehr bzw. Sturm.
    /// </summary>
    public int NationalPanelLineValue(int nation, int line, bool attack)
    {
        var part = attack ? 1 : 0;
        PartValues v;
        if (NationalCoach is { } coach && coach.Nation == nation)
            v = MatchEngine.ManagedLineValues(MatchEngine.NationalSquad(_game, coach), line, part, 0, 0, 0, inMatch: false);
        else
        {
            var (defense, attackValues, _) = NationalTeamValues(nation);
            v = OriginalMatch.LineValues(attack ? attackValues : defense, line, attack, 0, 0, 0, inMatch: false);
        }
        return (v.Condition + v.Technique) / 2;
    }

    /// <summary>
    /// Spielstärke eines Nationalteams vor dem Spiel. [ORIGINAL] 0x368B1(Verein, 1, 0, 0, 1) wie in der Spielvorbereitung
    /// 0x8365 (Datei 0x83AD/0x83CA): Gewichtung 1, Minute 0, gleich viele Feldspieler, Reihe 0 auf dem Eis, Energie der
    /// Spielvorbereitung. [ORIGINAL] Auch beim Land des Bundestrainers aus den Vereinsfeldern 0x18–0x1D, die 0x952C mit Manager 5
    /// schreibt (<see cref="NationalTeamValues"/>): Der Spieltagsablauf leert die Liste DGROUP 0x233 vor der Vorbereitung (Datei
    /// 0x36B8E–0x36BBF), 0x977F nimmt die Spieler erst mit Eintrag dort (Datei 0x097DC–0x097F0; wie A080 bei den Vereinen). Beleg
    /// FILE18 → FILE19 (A494): nur mit den Vereinsfeldern ist SCHWEDEN gegen Deutschland mit Einsatz 40
    /// ausgeglichen (225 gegen 219; aus dem Kader wären es 16 Punkte Abstand). Vorher rechnete das Remake hier aus dem Kader
    /// (0x98F8 mit Manager 5, + Länderspiele / 8) – so bleibt es in der Minutenrechnung (<see cref="MatchEngine.NationalSquad"/>).
    /// [ORIGINAL] Einsatz 0x26 (wirkt über die Kondition, Datei 0x9C66): der stehende Wert aus dem letzten Spiel des Landes
    /// (A494; <see cref="NationFieldTactics"/>, Schreiber 0x8365 und 0x939A), beim Spielstart 0 (FILE02).
    /// Vorher nahm das Remake den Einsatz der Taktik beim Stand 0:0 gegen einen gleich starken Gegner.
    /// </summary>
    internal int NationalMatchStrength(int nation) => NationalMatchStrength(nation, NationFieldTactics(nation).MatchEffort);

    /// <summary>Stärke wie <see cref="NationalMatchStrength(int)"/> mit vorgegebenem Einsatz 0x26 (zweiter Vergleich in 0x8365).</summary>
    internal int NationalMatchStrength(int nation, int fieldEffort)
    {
        var team = MatchEngine.NationalLiveTeam(_game, nation, 0, 0, managerMatch: false);
        team.Effort = fieldEffort;
        return OriginalMinutes.Strengths(team, team, 0).Normal;
    }
}
