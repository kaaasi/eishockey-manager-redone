namespace EishockeyManager.Core;

public static partial class MatchEngine
{
    /// <summary>
    /// [ORIGINAL] Höchstens so viele schon gerechnete Paarungen eines DEB-Pokaltermins lassen die Markierung 0x32AA3 eine noch
    /// offene Paarung (0:0) weiter als „Gleichstand“ melden: Der erste Durchlauf hebt sie auf 30:0 (Heim = Gast, 0x32B23), der
    /// zweite auf 60:0 (Heim − 30 = Gast, 0x32B3F–0x32B5A), danach greift keiner der beiden Vergleiche mehr.
    /// </summary>
    internal const int DebCupExtraRollPairings = 2;

    /// <summary>
    /// True, wenn die DEB-Pokalpaarung im schnellen Weg 0x3731F auch bei ungleichem
    /// Ergebnis den Zusatzwurf bekommt. [ORIGINAL] Nach dem Eintragen jeder Paarung ruft 0x376E1 die Markierung 0x32AA3 über alle
    /// Plätze der Zeile 0; noch nicht gerechnete Paarungen des Termins stehen auf 0:0 (0x34C94–0x34CAA setzt DGROUP 0x5C4B/0x5C4C
    /// nach jedem gewerteten Spiel zurück, 0x34F7D zu Rundenbeginn), ihr D014-Byte ist ≤ 0x63 (offen, 0x32B71/0x32B88). Jede
    /// Rückgabe ≠ 0 würfelt für die eben gerechnete Paarung (0x376E9 <c>or al,al; jnz 0x376F0</c>) bis Heim + x ≠ Gast + y
    /// (0x37724–0x37748) und setzt eine Marke (0x3775D–0x37774); der Sieger folgt der Summe (0x34C76). Die Markierung erkennt eine
    /// offene Paarung nur zweimal (<see cref="DebCupExtraRollPairings"/>): 0:0 → 30:0 (Heim = Gast) → 60:0 (Heim − 30 = Gast); bei
    /// 60:0 greift keiner der beiden Vergleiche – deshalb würfeln nur die ersten beiden gerechneten Paarungen eines Termins mit, die
    /// hinter sich noch eine offene Paarung haben (Beleg strittig: möglicherweise würfelt jede Paarung mit). Die Paarungen
    /// laufen in Platzfolge (<see cref="DebCup.PlayDay"/>), auch eine Paarung der Minutenschleife zählt als gerechnet (Markierung
    /// 0x37211). Eigener Gleichstand wird davon unabhängig markiert (<see cref="OriginalMinutes.FastCupResultWithTie"/>).
    /// </summary>
    internal static bool DebCupExtraRoll(GameState game, Club home, Club away)
    {
        if (game.Cups.DebCup is not { CurrentRound: >= 0 } cup)
            return false;
        var round = cup.Rounds[cup.CurrentRound];
        var tie = round.FirstOrDefault(t => !t.IsDecided && t.Involves(home.Index) && t.Involves(away.Index));
        if (tie is null)
            return false;
        return OpenPairingStillTied(round, tie, DebCupExtraRollPairings, t => t.IsDecided, t => t.Games.Count);
    }

    /// <summary>
    /// Gemeinsame Prüfung der Markierung 0x32AA3 für DEB-Pokal (<see cref="DebCupExtraRoll"/>) und Play-offs
    /// (<see cref="FirstPlayoffPairingOfDate"/>): true, wenn an diesem Termin weniger als <paramref name="limit"/> Paarungen der
    /// Runde schon gerechnet sind (mehr Spiele als <paramref name="pairing"/>) und noch eine andere offene Paarung mit gleich vielen
    /// Spielen aussteht.
    /// </summary>
    private static bool OpenPairingStillTied<T>(IReadOnlyList<T> round, T pairing, int limit, Func<T, bool> isDecided,
        Func<T, int> games) where T : class
    {
        var number = games(pairing);
        var computed = round.Count(t => games(t) > number); // an diesem Termin schon gerechnet
        if (computed >= limit)
            return false;
        return round.Any(t => t != pairing && !isDecided(t) && games(t) == number);
    }

    /// <summary>
    /// A873: true, wenn die Play-off-Paarung die erste gerechnete ihres Termins ist und noch eine andere offene Paarung der
    /// Runde aussteht. [ORIGINAL] Die Zeile 2 (DGROUP 0x5C4B + 64) steht zu Beginn eines Termins auf 0:0 (0x317B2); 0x32AA3
    /// findet nach der ersten gerechneten Paarung die noch nicht gerechneten als Gleichstand und markiert sie (+ 30, danach kein
    /// Gleichstand mehr) – ebenso nach einer Paarung der Minutenschleife (Datei 0x37211). Offen = Serie nicht entschieden
    /// (Ergebnisbyte DGROUP 0xCCB2 + 14 · Spiel + Platz ≤ 0x63, Datei 0x32CD9–0x32D0E). Die Paarungen laufen in Platzfolge
    /// (<see cref="Playoffs.PlayDate"/>), alle offenen Serien einer Runde spielen an jedem Termin.
    /// </summary>
    internal static bool FirstPlayoffPairingOfDate(GameState game, Club home, Club away)
    {
        if (game.Seasons.Playoffs is not { } playoffs)
            return false;
        foreach (var round in playoffs.Rounds)
        {
            var series = round.FirstOrDefault(s => !s.IsDecided && s.Involves(home.Index) && s.Involves(away.Index));
            if (series is null)
                continue;
            // Grenze 1: ist eine Paarung dieses Termins schon gerechnet, meldet 0x32AA3 keinen Gleichstand mehr.
            return OpenPairingStillTied(round, series, 1, s => s.IsDecided, s => s.Games.Count);
        }
        return false;
    }

    /// <summary>
    /// True, wenn die Paarung der WM-Endrunde im schnellen Weg 0x3731F auch bei ungleichem Ergebnis den Zusatzwurf bekommt.
    /// [ORIGINAL] Mitschnitt FILE84 Tag 1 (<c>verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>): An jedem der drei
    /// K.-o.-Termine würfelt 0x376F0 nach der ersten gerechneten Paarung random(0, 2) je Seite (Datei 0x376F7/0x37708, Nr
    /// 3128/3129, 3531/3532, 4660/4661; Ergebnisse vorher ungleich), nach den übrigen drei Paarungen nicht – wie die erste
    /// Paarung eines Play-off-Termins (<see cref="FirstPlayoffPairingOfDate"/>).
    /// [APPROX] Dass 0x32AA3 in Zeile 3 genau eine offene Paarung als Gleichstand meldet, ist aus dem Mitschnitt geschlossen,
    /// nicht aus dem Code gelesen; ebenso, dass eine Paarung der Minutenschleife als gerechnet zählt (hier: nur die erste
    /// Paarung der Runde in Platzfolge würfelt).
    /// </summary>
    internal static bool WorldCupExtraRoll(GameState game, Club home, Club away)
    {
        if (game.Cups.WorldCup is not { Winner: null } cup || cup.Knockout.Count > 2)
            return false;
        var pairings = cup.KnockoutPairings(cup.Knockout.Count);
        return pairings.Count > 1 && pairings[0].Home == home.Index && pairings[0].Away == away.Index;
    }
}
