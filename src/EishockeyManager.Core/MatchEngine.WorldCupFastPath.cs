namespace EishockeyManager.Core;

public static partial class MatchEngine
{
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
