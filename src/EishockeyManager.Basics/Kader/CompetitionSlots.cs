namespace EishockeyManager.Core;

/// <summary>
/// Wettbewerb der Spielerzähler (A135, <c>docs/archiv/analyse/re-runde-14.md</c>). [ORIGINAL] Index DGROUP 0xD0BF: 0 setzen
/// die Liga-Spieltage (Datei 0x35EBA), die Play-offs und Aufstiegsrunden (Datei 0x30EA6, 0x31A1E), 1 der DEB-Pokal (Datei
/// 0x35E72), 2 der Europapokal (Datei 0x313C5). Die Spielabrechnung 0x544C0 wählt das Feld nach ihrem Argument (1 = Pokal,
/// 8 = Europapokal, sonst Liga; Datei 0x5494C–0x5499E).
/// </summary>
public enum CompetitionSlot
{
    League = 0,
    Cup = 1,
    Europe = 2,
}

/// <summary>Zuordnung der Wettbewerbe der Spielberechnung zu den Zählern.</summary>
public static class CompetitionSlots
{
    /// <summary>Anzahl der Zähler je Spieler (Liga, DEB-Pokal, Europapokal).</summary>
    public const int Count = 3;

    /// <summary>
    /// Zähler eines Wettbewerbs (siehe <see cref="CompetitionSlot"/>). Die WM des Bundestrainers bucht das Original am Satz 5
    /// (Spiele Europapokal, Tore Liga; A628, <see cref="MatchEngine.CreditNationalSquad"/>), nicht über diese Zuordnung; ebenso die
    /// Freundschaftsspiele (Tore: <see cref="MatchEngine.GoalSlotOf"/>).
    /// </summary>
    public static CompetitionSlot Of(MatchCompetition competition) => competition switch
    {
        MatchCompetition.DebCup => CompetitionSlot.Cup,
        MatchCompetition.EuropeanCup => CompetitionSlot.Europe,
        _ => CompetitionSlot.League,
    };
}
