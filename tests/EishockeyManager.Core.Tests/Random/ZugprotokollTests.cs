using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Protokolltest der Zugfolge gegen die Zugkarte (<c>docs/analyse/zufall-zugkarte.csv</c>, Abschnitt „Reihenfolge der Züge eines
/// Tages“): Über Spieltage und einen Saisonwechsel fällt jeder Zug des gemeinsamen Stroms in einen Schritt der Tagesfunktion
/// 0x54C9F (<see cref="DrawScopes"/>), die Schritte folgen innerhalb eines Tages der Reihenfolge des Originals, und jeder Zug hat
/// Strom und Grenzen einer Zugstelle aus em.exe. Ausgenommen sind die Würfe der Computerkader (eigene Ströme ohne Gegenstück im
/// Original, <see cref="TransferModule.ComputerSquadScope"/>).
/// </summary>
public class ZugprotokollTests
{
    /// <summary>Schritte eines Tages in der Reihenfolge des Originals; ein Tag beginnt mit dem Tagesabschluss (Schritt 10).</summary>
    private static readonly string[] DayOrder =
    [
        DrawScopes.DayClose, DrawScopes.Drift, DrawScopes.Tick, DrawScopes.Lineups, DrawScopes.ListChange, DrawScopes.MainMenu,
        DrawScopes.Youth, DrawScopes.MatchDay,
    ];

    [Fact]
    public void Spieltage_ZuegeInDenSchrittenDerTagesfunktion_InDerReihenfolgeDesOriginals()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        for (var i = 0; i < 6; i++)
            TestSeason.PlayMatchDay(game);

        var draws = WithoutComputerSquads(log.Entries);
        Assert.NotEmpty(draws);
        Assert.Empty(draws.Where(d => !DayOrder.Contains(Top(d))).Select(Describe).Distinct());
        Assert.Contains(draws, d => Top(d) == DrawScopes.MatchDay);
        Assert.Contains(draws, d => Top(d) == DrawScopes.DayClose);

        var sequence = Collapse(draws.Select(Top));
        for (var i = 1; i < sequence.Count; i++)
        {
            var before = Array.IndexOf(DayOrder, sequence[i - 1]);
            var now = Array.IndexOf(DayOrder, sequence[i]);
            Assert.True(now > before || sequence[i] == DrawScopes.DayClose,
                $"{sequence[i]} nach {sequence[i - 1]} (Folge: {string.Join(" → ", sequence)})");
        }
        AssertAllInMap(draws);
    }

    [Fact]
    public void Saisonwechsel_ZuegeHabenZugstellenDesOriginals()
    {
        var game = TestGames.Create();
        for (var i = 0; i < 4000 && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; i++)
        {
            TestSeason.KeepSquad(game, game.ActiveManager, extendExpired: true);
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);

        using var log = Draws.Record();
        game.Seasons.StartNextSeason();

        var draws = WithoutComputerSquads(log.Entries);
        Assert.NotEmpty(draws);
        // Der Tageslauf von Tag 0 (Datei 0x55204) folgt auf den Saisonwechsel und schließt StartNextSeason ab.
        var change = draws.TakeWhile(d => Top(d) == DrawScopes.SeasonChange).ToList();
        Assert.NotEmpty(change);
        Assert.All(draws.Skip(change.Count), d => Assert.NotEqual(DrawScopes.SeasonChange, Top(d)));
        AssertAllInMap(draws);
    }

    /// <summary>
    /// Reihenfolge innerhalb des Saisonwechsels am 29. April (Zugkarte Schritt 15): Zufallsverein und Tausch der Oberliga
    /// (0x56275), Wanderung 0x9D1B(10), Mischung 0x35EDD (Länder vor den Ligen). Vertauschen zweier Teilschritte ändert die
    /// Bereichsfolge und bricht den Test; die Zugzahlen sichern, dass die Bereiche den richtigen Teil enthalten.
    /// </summary>
    [Fact]
    public void Saisonwechsel_TeilschritteInDerReihenfolgeDesOriginals()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        for (var i = 0; i < 4000 && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; i++)
        {
            TestSeason.KeepSquad(game, game.ActiveManager, extendExpired: true);
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);

        var sub = WithoutComputerSquads(log.Entries)
            .Where(d => Top(d) == DrawScopes.SeasonChange && d.Scope.Contains('/'))
            .Select(d => d.Scope.Split('/')[1]);
        Assert.Equal([DrawScopes.SeasonChangeExchange, DrawScopes.Drift, DrawScopes.CountryMix, DrawScopes.LeagueMix],
            Collapse(sub));

        List<DrawRecord> Of(string part) =>
            WithoutComputerSquads(log.Entries).Where(d => d.Scope == $"{DrawScopes.SeasonChange}/{part}").ToList();
        var (countries, leagues) = (Of(DrawScopes.CountryMix), Of(DrawScopes.LeagueMix));
        Assert.All(countries.Concat(leagues), d => Assert.Equal(DrawSource.LRandom, d.Source)); // 0x35EDD zieht nur aus lrandom
        Assert.Equal(40, countries.Count); // 0x35EE3–0x35FC9: 40 Würfe
        Assert.Equal(3 * 55 * 2, leagues.Count); // 3 Ligen · 55 · 2 Würfe
        Assert.All(WithoutComputerSquads(log.Entries).Where(d => d.Scope == $"{DrawScopes.SeasonChange}/{DrawScopes.Drift}"),
            d => Assert.Equal(DrawSource.LRandom, d.Source)); // 0x9D1B(10): 608 lrandom-Züge
    }

    /// <summary>
    /// Ende des Saisonwechsels (Zugkarte Schritt 15): em.exe schließt zuerst die Sommerpause ab (Tagesabschluss je Kalendertag,
    /// Aufruf Datei 0x56512), lost dann den Europapokal (0x565FF) und den DEB-Pokal (0x56609) aus und trägt zuletzt je Manager die
    /// Bestenliste ein und würfelt die Werbeangebote (0x56647, 0x56650). Belegt mit
    /// <c>tools/reverse-engineering/abweichungen/f08_sommerpause.py</c> (Aufrufprotokoll bis 0x56669). Die Sommerpause zieht selbst
    /// aus dem gemeinsamen Strom; früher ausgeloste Pokale bekämen andere Paarungen.
    /// </summary>
    [Fact]
    public void Saisonwechsel_PokaleNachDerSommerpause_VorBestenlisteUndWerbung()
    {
        var game = TestGames.Create();
        for (var i = 0; i < 4000 && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; i++)
        {
            TestSeason.KeepSquad(game, game.ActiveManager, extendExpired: true);
            game.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        Assert.NotNull(game.Cups.EuropeanCup);
        Assert.NotNull(game.Cups.DebCup);

        using var log = Draws.Record();
        game.Seasons.StartNextSeason();

        string[] order = [DrawScopes.SummerBreak, DrawScopes.EuropeanCupDraw, DrawScopes.DebCupDraw, DrawScopes.HighscoreSponsors];
        var sub = WithoutComputerSquads(log.Entries)
            .Where(d => Top(d) == DrawScopes.SeasonChange && d.Scope.Contains('/'))
            .Select(d => d.Scope.Split('/')[1])
            .Where(order.Contains);
        Assert.Equal(order, Collapse(sub));
    }

    private static List<DrawRecord> WithoutComputerSquads(IEnumerable<DrawRecord> entries) =>
        entries.Where(e => !e.Scope.Split('/').Contains(TransferModule.ComputerSquadScope)).ToList();

    private static string Top(DrawRecord d) => d.Scope.Split('/')[0];

    private static string Describe(DrawRecord d) => $"{d.Source}({d.Low}, {d.High}) in „{d.Scope}“";

    private static List<string> Collapse(IEnumerable<string> scopes)
    {
        var list = new List<string>();
        foreach (var s in scopes)
            if (list.Count == 0 || list[^1] != s)
                list.Add(s);
        return list;
    }

    /// <summary>Jeder Zug passt zu einer Zugstelle der Karte (Strom, konstante Grenzen; „?“ = zur Laufzeit berechnet).</summary>
    private static void AssertAllInMap(IEnumerable<DrawRecord> draws)
    {
        var map = MapRows();
        var missing = draws
            .Where(d => !map.Any(r => r.Source == d.Source && (r.Low is null || r.Low == d.Low) && (r.High is null || r.High == d.High)))
            .Select(Describe)
            .Distinct()
            .ToList();
        Assert.Empty(missing);
    }

    private static List<(DrawSource Source, int? Low, int? High)> MapRows()
    {
        var path = Path.Combine(RepositoryRoot(), "docs", "analyse", "zufall-zugkarte.csv");
        var lines = File.ReadAllLines(path);
        var header = SplitCsv(lines[0]);
        int Col(string name) => Array.IndexOf(header, name);
        var (generator, low, high) = (Col("generator"), Col("lo"), Col("hi"));
        var rows = new List<(DrawSource, int?, int?)>();
        foreach (var line in lines.Skip(1).Where(l => l.Length > 0))
        {
            var cells = SplitCsv(line);
            static int? Bound(string text) => int.TryParse(text, out var v) ? v : null;
            switch (cells[generator])
            {
                case "random":
                    rows.Add((DrawSource.Rand, Bound(cells[low]), Bound(cells[high])));
                    break;
                case "rand":
                    rows.Add((DrawSource.Rand, 0, 0x7FFF));
                    break;
                case "lrandom":
                    rows.Add((DrawSource.LRandom, Bound(cells[low]), Bound(cells[high])));
                    break;
                case "lrandom-aufwaermen": // 0x25AF9: random(100, 300), dann lrandom(0, 1) je Zähler
                    rows.Add((DrawSource.Rand, OriginalRandom.WarmUpMin, OriginalRandom.WarmUpMax));
                    rows.Add((DrawSource.LRandom, 0, 1));
                    break;
            }
        }
        return rows;
    }

    private static string[] SplitCsv(string line)
    {
        var cells = new List<string>();
        var cell = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (c == ',' && !quoted)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(c);
            }
        }
        cells.Add(cell.ToString());
        return [.. cells];
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory.FullName;
    }
}
