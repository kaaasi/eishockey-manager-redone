namespace EishockeyManager.Core;

/// <summary>
/// Eine neue Pokalrunde wurde ausgelost (Bildschirm „DEB-Pokal Auslosung“ im Spieltagsablauf).
/// <paramref name="Slots"/> = Plätze in Ziehungsreihenfolge (<see cref="DebCup.Draw"/>) zum Zeitpunkt der Auslosung: Ein
/// „und tschüß…“ kann nach dem dritten Termin weitere Tage spielen, die Anzeige darf dann nicht die spätere Runde zeigen.
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Anzeige gehört im Original zur Auslosung selbst: Erste Runde 0x341AB (Aufrufe beim Spielstart Datei
/// 0x43A8C und beim Saisonwechsel 0x56609), weitere Runden 0x3489D (Aufruf nach dem dritten Termin 0x34F64); beide rufen
/// die Anzeige 0x33B83 vor dem Ziehen auf.
/// </remarks>
public sealed record CupDrawStep(int Day, Competition Competition, int Round, IReadOnlyList<int> Slots) : SeasonStep(Day)
{
    /// <summary>
    /// Schon gezogene Aufdeckreihenfolge (Endspiel ohne Frage, <see cref="DebCup.RevealOrder"/>); null, wenn erst die Antwort im
    /// Fragefenster entscheidet oder die Auslosung nicht angezeigt wird.
    /// </summary>
    public IReadOnlyList<int>? Reveal { get; init; }
}
