namespace EishockeyManager.Core;

public sealed partial class CompetitionModule
{
    /// <summary>
    /// Ergebnis in die Begegnungstabellen der beteiligten Manager eintragen. [ORIGINAL] 0x50283 (Datei 0x50289–0x5030B):
    /// Heimverein mit Manager (Vereinsfeld +0x16) → dessen Tabelle, Gegner = Gast, Seite 0, Tore Heim:Gast; Gast mit Manager
    /// → Seite 1, Tore Gast:Heim. Das Nationalteam DGROUP 0x6AC schreibt immer in die Tabelle von Manager 0 (Datei
    /// 0x502B4–0x502C8, <c>mov cl, 1</c>) – dieselbe, die das Bundestrainermenü liest (<see cref="MeetingEntries"/>).
    /// [ORIGINAL] 0x6AC ist Deutschland (Startwert 56); einziger Schreiber ist die WM-Auslosung (Datei 0x35FAC), die den
    /// Index nach dem Tausch der Ländersätze nachführt. Im Remake behalten die Länder ihren Index – also immer
    /// <see cref="NationalTeams.Germany"/>, ob ein Bundestrainer ernannt ist oder nicht.
    /// <para>Aufrufer wie im Original (A111): Liga (<see cref="GameState.PlayNextMatchDay"/>, 0x50B45),
    /// DEB-Pokal (<see cref="DebCup.PlayDay"/>, Datei 0x34C5C), WM-Gruppe und -Endrunde, Freundschaftsspiel (über
    /// <see cref="NationalModule.EnterNationalResult"/>, Datei 0x30942, 0x3108B, 0x303BA), Play-offs (Datei 0x3165B) und Aufstiegsrunden
    /// (0x30852 mit Wettbewerb 1) über <see cref="RecordMeetings"/>. Europapokal nicht: 0x30852 ruft 0x50283 nur für
    /// Wettbewerb 0 und 1 (Datei 0x3091C–0x30942). Pokal- und Play-off-Ergebnisse ohne Marken (Endstand).</para>
    /// </summary>
    internal void RecordMeeting(int home, int away, int homeGoals, int awayGoals)
    {
        if (TableOwner(home) is { } h)
            MeetingHistory.Record(MeetingTable(h), away, home: true, homeGoals, awayGoals);
        if (TableOwner(away) is { } a)
            MeetingHistory.Record(MeetingTable(a), home, home: false, awayGoals, homeGoals);
    }

    /// <summary>Mehrere Spiele eintragen, je Spiel einmal <see cref="RecordMeeting"/> (Endstand ohne Marken).</summary>
    internal void RecordMeetings(IEnumerable<KnockoutMatch> games)
    {
        foreach (var g in games)
            RecordMeeting(g.Home, g.Away, g.HomeGoals, g.AwayGoals);
    }

    /// <summary>
    /// Begegnungstabelle eines Managers: 0x280 Bytes wie DGROUP 0xAB7B + 0x280 · Manager, im gemeinsamen Speicher der
    /// Kopf-an-Kopf-Liste.
    /// </summary>
    internal ArraySegment<int> MeetingTable(int manager) =>
        new(_game.National._headToHead, manager * MeetingHistory.TableSize, MeetingHistory.TableSize);

    /// <summary>Begegnungstabelle eines Managers (<see cref="MeetingTable(int)"/>).</summary>
    internal ArraySegment<int> MeetingTable(Manager manager) => MeetingTable(ManagerIndex(manager));

    private int ManagerIndex(Manager manager)
    {
        for (var i = 0; i < _game.Managers.Count; i++)
            if (ReferenceEquals(_game.Managers[i], manager))
                return i;
        throw new ArgumentException("Manager gehört nicht zu diesem Spiel.", nameof(manager));
    }

    private int? TableOwner(int club)
    {
        if (club == NationalTeams.Germany)
            return _game.Managers.Count > 0 ? 0 : null;
        for (var i = 0; i < _game.Managers.Count && i < NationalModule.HeadToHeadSlots; i++)
            if (_game.Managers[i].ClubIndex == club)
                return i;
        return null;
    }

    /// <summary>
    /// Bisherige Begegnungen des Managers am Zug mit einem Gegner (Infoleiste). [ORIGINAL] 0x43E21 (Datei 0x4417C–0x4418F):
    /// im Bundestrainermenü (DGROUP 0xA70E = 5) die Tabelle von Manager 0, sonst die des Managers am Zug.
    /// </summary>
    public IReadOnlyList<string> MeetingEntries(int opponent)
    {
        var manager = _game.National.NationalCoachMenu ? _game.Managers[0] : _game.ActiveManager;
        return MeetingHistory.Entries(MeetingTable(manager), opponent);
    }
}
