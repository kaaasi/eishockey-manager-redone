namespace EishockeyManager.Core;

/// <summary>
/// Aufdecken der DEB-Pokal-Auslosung „live“ (A271, A274).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Erste Runde (Auslosung 0x341AB, Argument 0): mit DGROUP 0xE068 ≠ 0 („live“) je Platz <c>random(0, 31)</c>,
///   bis ein noch verdeckter Platz kommt, 32 Plätze (Datei 0x34521–0x345A3).</item>
/// <item>[ORIGINAL] Weitere Runden (0x3489D): nach den 20 Vertauschungen mit DGROUP 0xE068 ≠ 0 je Platz <c>random(0, n − 1)</c>,
///   bis ein noch verdeckter Platz kommt, n = Plätze der Runde (Tabelle DGROUP 0x3B1; Datei 0x349D9–0x34A9C).</item>
/// <item>[ORIGINAL] DGROUP 0xE068 schreibt nur die Anzeige 0x33B83: 0 im Modus „nur Weltkugel“ (DGROUP 0xD0B9 = 1) oder mit
///   ausgeschaltetem Anzeigeschalter DEB-Pokal (DGROUP 0x227 = 0, Datei 0x33BAB–0x33BBA), 1 ohne Frage bei weniger als vier
///   Plätzen (Endspiel, Datei 0x33BC3 → 0x33E54), sonst die Antwort auf „Sind Ihre Nerven stark genug …“ (0x33DB1, 0x33E54).
///   Ein Klick während des Aufdeckens (DGROUP 0x5A16) beschleunigt nur die Anzeige, gezogen wird jeder Platz.</item>
/// <item>[APPROX] Zeitpunkt: Im Original fallen die Züge direkt hinter der Ziehung der Paarungen an; das Remake zieht beim
///   Endspiel dort (<see cref="CupDrawStep.Reveal"/>), bei den übrigen Runden erst mit der Antwort im Bildschirm
///   (<see cref="CompetitionModule.OnDebCupDrawLive"/>), also nach den restlichen Zügen des Tages.</item>
/// </list>
/// </remarks>
public sealed partial class DebCup
{
    /// <summary>[ORIGINAL] Ab so vielen Plätzen fragt die Anzeige 0x33B83 (Datei 0x33BC3: <c>cmp n, 4; jnc</c>).</summary>
    public const int MinSlotsForQuestion = 4;

    /// <summary>
    /// Reihenfolge, in der die <paramref name="count"/> Plätze aufgedeckt werden: je Platz <c>random(0, n − 1)</c>, bis ein noch
    /// verdeckter Platz kommt (Datei 0x3452C–0x3454A bzw. 0x34A20–0x34A41).
    /// </summary>
    internal static int[] RevealOrder(RandomSource random, int count)
    {
        ArgumentNullException.ThrowIfNull(random);
        var shown = new bool[count];
        var order = new int[count];
        for (var i = 0; i < count; i++)
        {
            int slot;
            do
                slot = random.Next(0, count);
            while (shown[slot]);
            shown[slot] = true;
            order[i] = slot;
        }
        return order;
    }
}

public sealed partial class CompetitionModule
{
    /// <summary>
    /// Zeigt das Original die Auslosung des DEB-Pokals an? [ORIGINAL] Nicht im Modus „nur Weltkugel“ und nicht mit
    /// ausgeschaltetem Anzeigeschalter DEB-Pokal (Datei 0x33BAB–0x33BB8).
    /// </summary>
    public bool DebCupDrawShown => DebCup is not null && !_game.National.WorldOnly && _game.Options.ShowDebCup;

    /// <summary>
    /// Ereignis „Aber klar“ im Fragefenster der DEB-Pokal-Auslosung: zieht die Aufdeckreihenfolge der
    /// <paramref name="slotCount"/> Plätze aus dem gemeinsamen rand-Strom (<see cref="DebCup.RevealOrder"/>). Nur der Bildschirm
    /// der Auslosung ruft es auf, genau einmal je bejahter Frage; „Kein Gedanke“ zieht nicht.
    /// </summary>
    internal int[] OnDebCupDrawLive(int slotCount) => DebCup.RevealOrder(_game.OriginalRandom, slotCount);
}
