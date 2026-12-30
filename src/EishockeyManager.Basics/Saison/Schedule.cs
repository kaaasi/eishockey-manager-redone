namespace EishockeyManager.Core;

public static class Schedule
{
    /// <summary>
    /// [ORIGINAL] Liga-Spielplan em.exe Datei 0x4E7C7 (A113, A282): Zeile d = 1…11 der Tabelle aus DGROUP 0x2DC,
    /// Buchstabe 'a'…'l' = Platz des Vereins innerhalb der Liga (Vereinsindex aufsteigend, Basis 0/12/24). Ab Spieltag 12
    /// wiederholt sich die Tabelle mit getauschtem Heimrecht (Runde 2 und 4), Runde 3 wie Runde 1.
    /// </summary>
    private static readonly string[] OriginalTable =
    [
        "abcdefghijkl",
        "dafchejglibk",
        "ahgbcjidkefl",
        "eabilcdfkghj",
        "aljbcegdfhik",
        "aclbdjeifgkh",
        "jabekcglhdif",
        "akfbcgldejhi",
        "fabcdelhgijk",
        "aghbkdicjfel",
        "iabdchfkeglj",
    ];

    /// <summary>
    /// Mehrere Runden: Hin- und Rückrunde werden wiederholt (4 Runden = 44 Spieltage bei 12 Vereinen).
    /// Bei genau 12 Vereinen gilt die feste Tabelle des Originals ([ORIGINAL]); die Reihenfolge von <paramref name="teams"/>
    /// spielt dann keine Rolle (Platz = Rang des Vereinsindex).
    /// </summary>
    public static IReadOnlyList<MatchDay> Rounds(IReadOnlyList<int> teams, int rounds)
    {
        if (teams.Count == 12 && rounds % 2 == 0)
            return OriginalRounds(teams.Order().ToList(), rounds);
        var two = DoubleRoundRobin(teams);
        var all = new List<MatchDay>();
        for (var r = 0; r < rounds / 2; r++)
            all.AddRange(two.Select(d => new MatchDay(all.Count + 1, d.Matches)));
        if (rounds % 2 == 1)
            all.AddRange(two.Take(two.Count / 2).Select(d => new MatchDay(all.Count + 1, d.Matches)));
        return all;
    }

    /// <summary>
    /// Liga-Spielplan über die Satzfolge (A113). [ORIGINAL] em.exe Datei 0x4E7C7 schreibt die Paarungen als Satzplatz
    /// <c>Buchstabe − 'a' + Basis</c> (DGROUP 0x5D7B/0x5D7C); Buchstabe a … l ist also der Platz des Vereins in der Satzfolge
    /// der Liga (<see cref="SeasonModule.LeagueSlots"/>: Startmischung Datei 0x43A17, Mischung im Saisonwechsel Datei 0x5644E,
    /// Tausch 0x36169), nicht der Rang seines Vereinsindex. Aufrufer mit der Liga-Tabelle DGROUP 0x2DC: Datei 0x05CA0,
    /// 0x36B5D, 0x44E22, 0x4E8A3, 0x50B45 (je Spieltag neu berechnet; die Satzfolge ändert sich nur beim Spielstart und im
    /// Saisonwechsel, das Remake legt den Plan deshalb dann an). Andere Ligagrößen gibt es im Original nicht (DGROUP 0x7B1
    /// + Liga = 12); für sie gilt wie bisher <see cref="Rounds"/>.
    /// </summary>
    /// <param name="slots">Vereine der Liga in Satzfolge (Platz 0 = Buchstabe a).</param>
    public static IReadOnlyList<MatchDay> ForSlots(IReadOnlyList<int> slots, int rounds)
    {
        if (slots.Count != 12 || rounds % 2 != 0)
            return Rounds(slots, rounds);
        return OriginalRounds(slots, rounds);
    }

    private static IReadOnlyList<MatchDay> OriginalRounds(IReadOnlyList<int> sorted, int rounds)
    {
        var days = new List<MatchDay>();
        for (var day = 1; day <= rounds * 11; day++)
        {
            var d = day;
            var swap = false;
            while (d >= 12)
            {
                d -= 11;
                swap = !swap;
            }

            // Wiederholte Runden teilen die Paarungsliste (der Spielstand speichert sie als Verweis).
            if (day > 22)
            {
                days.Add(new MatchDay(day, days[day - 23].Matches));
                continue;
            }

            var row = OriginalTable[d - 1];
            var matches = new List<(int, int)>();
            for (var k = 0; k < 6; k++)
            {
                var home = sorted[row[2 * k] - 'a'];
                var away = sorted[row[2 * k + 1] - 'a'];
                matches.Add(swap ? (away, home) : (home, away));
            }
            days.Add(new MatchDay(day, matches));
        }
        return days;
    }

    /// <summary>
    /// Hin- und Rückrunde nach dem Kreisverfahren (Rückfall für Ligen mit ungleich 12 Vereinen und die Play-off-Runden).
    /// [APPROX] Nur der Liga-Spielplan mit 12 Vereinen ist aus dem Original belegt (<see cref="Rounds"/>).
    /// </summary>
    public static IReadOnlyList<MatchDay> DoubleRoundRobin(IReadOnlyList<int> teams)
    {
        var list = teams.ToList();
        if (list.Count % 2 == 1)
            list.Add(-1);
        var n = list.Count;
        var rounds = new List<MatchDay>();

        for (var round = 0; round < n - 1; round++)
        {
            var matches = new List<(int, int)>();
            for (var i = 0; i < n / 2; i++)
            {
                var a = list[i];
                var b = list[n - 1 - i];
                if (a < 0 || b < 0)
                    continue;
                matches.Add(round % 2 == 0 ? (a, b) : (b, a));
            }
            rounds.Add(new MatchDay(round + 1, matches));

            // Kreisverfahren: erstes Element fest, Rest rotieren
            var last = list[n - 1];
            list.RemoveAt(n - 1);
            list.Insert(1, last);
        }

        var second = rounds.Select((d, i) => new MatchDay(rounds.Count + i + 1,
            d.Matches.Select(m => (m.Item2, m.Item1)).ToList())).ToList();
        return [.. rounds, .. second];
    }
}
