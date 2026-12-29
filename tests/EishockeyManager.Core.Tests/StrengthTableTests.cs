using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Paket „wettbewerbe“: Stärken-Tabelle (em.exe 0x51206).</summary>
public class StrengthTableTests
{
    private static GameState Create() => TestGames.Create(seed: 4);

    private static Club Nation(GameState game, int index, int form, string? name = null)
    {
        // A201: Form aus den Vereinsfeldern 0x1C/0x1D statt der Spielerform (0x514E3).
        var club = new Club { Index = index, Name = name ?? $"LAND {index}", Strength = 80, TeamValues = new ClubTeamValues(0, 0, 0, 0, form, form, 50) };
        club.WritablePlayers.Add(new Player { Name = "A", Role = PlayerRole.Defender }.With(form: form));
        club.WritablePlayers.Add(new Player { Name = "B", Role = PlayerRole.Forward }.With(form: form));
        return club;
    }

    /// <summary>[ORIGINAL] Gesamt = Mittel aus Abwehr und Sturm, auf 99 begrenzt, Mittel aus ungerundeten Summen (Video 13:18).</summary>
    [Fact]
    public void NationalTeams_Gesamt_AsInVideo()
    {
        var game = Create();
        var rows = StrengthTable.Compute(game, [Nation(game, 52, 51), Nation(game, 54, 53), Nation(game, 56, 55)], StrengthView.Gesamt);
        Assert.Equal(
            [("LAND 52", 99, 99, 51, 85), ("LAND 54", 98, 93, 53, 81), ("LAND 56", 88, 91, 55, 78)],
            rows.Select(r => (r.Club.Name, r.Condition, r.Technique, r.Form, r.Average)));
    }

    /// <summary>
    /// [ORIGINAL] Die Tauschsortierung (Datei 0x51429–0x515A1) ist bei Gleichstand nicht stabil: Folge A, B (gleiche Summe), C (größer)
    /// wird C, B, A, eine stabile Sortierung ergäbe C, A, B. Ohne den Schalter bleibt die Folge stabil.
    /// </summary>
    [Fact]
    public void ExchangeSort_TiesAreNotStable_StableOtherwise()
    {
        var game = Create();
        var a = Nation(game, 56, 50, "A");
        var b = Nation(game, 56, 50, "B");
        var c = Nation(game, 52, 50, "C");
        var rows = StrengthTable.Compute(game, [a, b, c], StrengthView.Gesamt).ToList();
        Assert.Equal(rows[1].Sum, rows[2].Sum);
        Assert.True(rows[0].Sum > rows[1].Sum);
        Assert.Equal(["C", "A", "B"], rows.Select(r => r.Club.Name));
        Assert.Equal(["C", "B", "A"], StrengthTable.Compute(game, [a, b, c], StrengthView.Gesamt, exchangeSort: true).Select(r => r.Club.Name));
    }

    /// <summary>
    /// [ORIGINAL] Ewige Tabelle: dieselbe Tauschsortierung (Datei 0x2E36B–0x2E428); bei gleichen Punkten steht der spätere Satzplatz vorn,
    /// wenn ein dritter Verein mit mehr Punkten dahinter folgt (Folge a, b, c mit 50, 50, 90 → c, b, a).
    /// </summary>
    [Fact]
    public void EternalTable_TiesAreNotStable()
    {
        var game = Create();
        var order = game.Seasons.ClubRecordOrder().Where(c => game.Statistics.EternalTable.Any(e => e.Club == c)).Take(3).ToList();
        game.Statistics.EternalEntryFor(order[0]).Points = 50;
        game.Statistics.EternalEntryFor(order[1]).Points = 50;
        game.Statistics.EternalEntryFor(order[2]).Points = 90;
        Assert.Equal([order[2], order[1], order[0]], game.Statistics.EternalTable.Take(3).Select(e => e.Club));
    }

    /// <summary>[ORIGINAL] „Abwehr“/„Sturm“ zeigen nur die Werte der Abwehr bzw. des Sturms (Teiler 1).</summary>
    [Fact]
    public void NationalTeams_AbwehrUndSturm()
    {
        var game = Create();
        var russia = Nation(game, 52, 50);
        var (cd, td, ca, ta) = NationalTeamRatings.Of(52);
        var defense = StrengthTable.Compute(game, [russia], StrengthView.Abwehr).Single();
        var attack = StrengthTable.Compute(game, [russia], StrengthView.Sturm).Single();
        Assert.Equal((Math.Min(99, cd), Math.Min(99, td), 50, (cd + td + 50) / 3), (defense.Condition, defense.Technique, defense.Form, defense.Average));
        Assert.Equal((Math.Min(99, ca), Math.Min(99, ta), 50, (ca + ta + 50) / 3), (attack.Condition, attack.Technique, attack.Form, attack.Average));
    }

    [Fact]
    public void LeagueClubs_SortedBySum_TwelveRows_ValuesInRange()
    {
        var game = Create();
        foreach (var league in Enum.GetValues<League>())
            foreach (var view in Enum.GetValues<StrengthView>())
            {
                var rows = StrengthTable.Compute(game, game.LeagueClubs(league), view);
                Assert.Equal(12, rows.Count);
                Assert.Equal(rows.Select(r => r.Sum).OrderDescending(), rows.Select(r => r.Sum));
                Assert.All(rows, r =>
                {
                    Assert.InRange(r.Condition, 0, 99);
                    Assert.InRange(r.Technique, 0, 99);
                    Assert.InRange(r.Trend, 47, 53);
                });
            }
    }

    /// <summary>Die Tabelle liest nur: Spielstand vorher und nachher gleich (auch der Zufall).</summary>
    [Fact]
    public void Compute_DoesNotChangeState()
    {
        var game = Create();
        var random = game.OriginalRandom.Next();
        var again = TestGames.Create(seed: 4);
        foreach (var league in Enum.GetValues<League>())
            StrengthTable.Compute(game, game.LeagueClubs(league), StrengthView.Gesamt);
        _ = again.OriginalRandom.Next();
        Assert.Equal(again.OriginalRandom.Next(), game.OriginalRandom.Next());
    }
}
