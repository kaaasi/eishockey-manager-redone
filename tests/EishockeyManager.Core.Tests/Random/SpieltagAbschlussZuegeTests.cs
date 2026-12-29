using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zugfolge nach der Minutenschleife eines Ligaspieltags. [ORIGINAL] 0x36B5D rechnet je Liga (Ligen 0 → 2) erst die Tabelle aller
/// Paarungen der Liga (Tagesform 0x4F527, zwei Züge je Paarung an Datei 0x4F564), danach die Statistik der Poolspieler (0x4DB6,
/// 0x5028); die Datenbankkader des Remakes ziehen nicht aus dem gemeinsamen Strom. Beleg: Mitschnitt FILE52 Tag 1 im
/// Referenz-Repo (<c>original/spielstaende/verlauf/file52/mitschnitt/tag01/zuege-original.tsv.gz</c>, Nr 26605–26616 an 0x4F564,
/// ab Nr 26617 an 0x04E6E/0x05112; dreimal je Liga).
/// </summary>
public class SpieltagAbschlussZuegeTests
{
    [Fact]
    public void Ligaspieltag_JeLigaErstTabelleDannStatistik()
    {
        var game = TestGames.Create();
        TestSeason.PlayMatchDay(game);
        var matchesBefore = game.Cups.Results.Count;
        using var log = Draws.Record();
        TestSeason.PlayMatchDay(game);
        var played = game.Cups.Results.Skip(matchesBefore).ToList();
        Assert.NotEmpty(played);

        var afterLoop = log.Entries.Where(e => e.Scope.StartsWith(DrawScopes.MatchDay + "/Tabelle", StringComparison.Ordinal)
                                               || e.Scope.StartsWith(DrawScopes.MatchDay + "/Statistik", StringComparison.Ordinal))
            .ToList();
        var blocks = new List<(string Scope, int Count)>();
        foreach (var e in afterLoop)
        {
            var name = e.Scope.Split('/')[1];
            if (blocks.Count > 0 && blocks[^1].Scope == name)
                blocks[^1] = (name, blocks[^1].Count + 1);
            else
                blocks.Add((name, 1));
        }

        // Zwei Züge je Paarung (random(0, 2 · |Tordifferenz|), auch bei 0). Der erste Block ist die Tabelle der ersten Liga allein,
        // danach ihre Statistik; eine Liga ohne Statistikzüge (keine Poolspieler mit Zug) verschmilzt mit der Tabelle der nächsten.
        var perLeague = played.GroupBy(r => r.League).OrderBy(g => g.Key).Select(g => 2 * g.Count()).ToList();
        Assert.True(perLeague.Count > 1);
        Assert.Equal(("Tabelle", perLeague[0]), blocks[0]);
        Assert.Equal("Statistik", blocks[1].Scope);
        Assert.Equal(perLeague.Sum(), blocks.Where(b => b.Scope == "Tabelle").Sum(b => b.Count));
    }

    /// <summary>
    /// [ORIGINAL] Zuschauerformel 0x3F185: der Wurf an Datei 0x3F408 fällt für alle neun Ausbaubereiche, auch auf Stufe 0
    /// (Mitschnitt FILE52 Tag 2, Nr 675–683 bei den Stufen 2 1 1 0 2 1 1 0 0).
    /// </summary>
    [Fact]
    public void Zuschauer_WurfJeAusbaubereichAuchAufStufeNull()
    {
        var stadium = Stadium.ForLeague(League.Oberliga);
        Assert.Contains(Enumerable.Range(0, Stadium.FeatureCount), i => stadium.Level((StadiumFeature)i) == 0);
        var random = OriginalRandom.FromSeed(5);
        using var log = Draws.Record();
        SpectatorRules.Compute(stadium, 30, 30, 5, 5, 2, 2, 0, 2, random);

        var g = 110 - 2 * 5;
        int[] low = [350, 100, 60, 30, 30, 80, 50, 50, 50];
        int[] high = [450, 150, 100, 55, 80, 190, 80, 90, 90];
        Assert.Equal(Enumerable.Range(0, 9).Select(i => (g * low[i] / 60, g * high[i] / 60)),
            log.Entries.Take(9).Select(e => (e.Low, e.High)));
    }

    /// <summary>Feste Züge für die Schützenwahl: Platz 1, random(120, 170) = 130, random(0, 3000) = <paramref name="pick"/>.</summary>
    private sealed class ScorerRandom(int pick) : RandomSource
    {
        public int Draws { get; private set; }

        internal override int Next(int minValue, int maxValue)
        {
            Draws++;
            return (minValue, maxValue - 1) switch
            {
                (120, 170) => 130,
                (0, 3000) => pick,
                _ => maxValue - 1,
            };
        }
    }

    /// <summary>
    /// [ORIGINAL] Schützenwahl 0x386D1, Datei 0x3886C: das Gewicht zählt 46 je Ligator der Saison (Kaderplatz +0x03), Pokaltore
    /// nicht; Tore im Spiel nur im Ligaspiel (Mitschnitt FILE52 Tag 8, Nr 25062).
    /// </summary>
    [Theory]
    [InlineData(CompetitionSlot.League, 2)]
    [InlineData(CompetitionSlot.Cup, 0)]
    public void Schuetzenwahl_GewichtNurMitLigatoren(CompetitionSlot slot, int matchGoalsCounted)
    {
        var forward = new Player { Name = "S", Role = PlayerRole.Forward }.With(condition: 60, technique: 50, form: 50, goals: 7, cupGoals: 4);
        var keeper = new Player { Name = "T", Role = PlayerRole.Goalkeeper };
        var squad = new LiveSquad { Slot = slot };
        squad.Players.Add(new LivePlayer { Player = keeper, Position = 1, Dressed = true, Energy = 90 });
        squad.Players.Add(new LivePlayer { Player = forward, Position = 0x81, Dressed = true, Energy = 90, MatchGoals = 2 });
        var team = new LiveTeam { Squad = squad };
        var weight = 130 + TrainingRules.Group(PlayerRole.Forward) * 72 + (3 + matchGoalsCounted) * 46 + 700;

        var hit = new ScorerRandom(weight - 1);
        Assert.Equal(1, OriginalMinutes.ScorerIndex(team, squad, assist: false, formula: false, hit));
        Assert.Equal(3, hit.Draws);
        var miss = new ScorerRandom(weight);
        OriginalMinutes.ScorerIndex(team, squad, assist: false, formula: false, miss);
        Assert.True(miss.Draws > 3, $"{miss.Draws} Züge");
    }

    [Fact]
    public void Statistik_DatenbankkaderZiehtNichtAusDemGemeinsamenStrom()
    {
        var withSquad = TestGames.Create();
        var withoutSquad = TestGames.Create();
        var club = withSquad.Clubs.First(c => c.League is not null && !MatchEngine.IsManaged(withSquad, c) && c.Players.Count > 0);
        var opponent = withSquad.Clubs.First(c => c.League == club.League && c != club && !MatchEngine.IsManaged(withSquad, c));
        withoutSquad.Clubs[club.Index].WritablePlayers.Clear();
        withoutSquad.Clubs[opponent.Index].WritablePlayers.Clear();

        var report = new MatchReport { HomeGoals = 6, AwayGoals = 4 };
        MatchEngine.CreditPlayers(withSquad, club, opponent, MatchCompetition.League, report, withSquad.OriginalRandom);
        MatchEngine.CreditPlayers(withoutSquad, withoutSquad.Clubs[club.Index], withoutSquad.Clubs[opponent.Index],
            MatchCompetition.League, report, withoutSquad.OriginalRandom);

        Assert.Equal(withoutSquad.OriginalRandom.Capture(), withSquad.OriginalRandom.Capture());
        Assert.Contains(club.Players, p => p.Games > 0); // die Datenbankkader zählen weiter
    }
}
