using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zugfolge im Tagesabschluss und im Takt gegen den Mitschnitt des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file52/mitschnitt/tag01/zuege-original.tsv.gz</c>, ein Manager):
/// <list type="bullet">
/// <item>0x3ED01: 11 Züge random(0, 10) der Baufirmen (Datei 0x3ED20), danach der Börsentag 0x5784A (Datei 0x3ED4A, erster Zug
///   random(0, 400) an 0x579B2), danach die Werbebewertung 0x3F833 (Nr 27148–27178).</item>
/// <item>0x3F833 zieht random(32, 32), random(47, 47) und random(12, 12) (Datei 0x3F8F3, 0x3F909, 0x3F996) vor random(35, 55).</item>
/// <item>Verletzung außerhalb des Spiels: +0x32 nach dem Ereignisbyte des Vortags (Datei 0x0743E; Nr 27861 random(0, 312)).</item>
/// </list>
/// </summary>
public class TagesabschlussZuegeTests
{
    [Fact]
    public void Tagesabschluss_BoersentagNachDenBaufirmenVorDerWerbebewertung()
    {
        var game = TestGames.Create();
        Assert.Single(game.Managers);
        using var log = Draws.Record();
        TestSeason.PlayMatchDay(game);
        TestSeason.PlayMatchDay(game);

        var close = log.Entries.Where(e => e.Scope.StartsWith(DrawScopes.DayClose, StringComparison.Ordinal)).ToList();
        // Ein Durchlauf: 11 Baufirmen, Börsentag (Tendenz random(0, 2)/random(2, 8) an 0x57950/0x5798D möglich, dann
        // random(0, 400) der ersten Aktie), Werbebewertung ab random(32, 32).
        Assert.All(close.Take(11), e => Assert.Equal((0, 10), (e.Low, e.High)));
        var stock = close.FindIndex(e => e is { Low: 0, High: 400 });
        var rating = close.FindIndex(e => e is { Low: 32, High: 32 });
        Assert.InRange(stock, 11, 13);
        Assert.True(rating > stock, $"Werbebewertung an Zug {rating}, Börsentag an Zug {stock}");
    }

    [Fact]
    public void Werbebewertung_ZiehtDieFaktorenVorDerSternschleife()
    {
        var game = TestGames.Create();
        using var log = Draws.Record();
        SponsorRating.Compute(game, game.Managers[0]);

        var bounds = log.Entries.Select(e => (e.Low, e.High)).ToList();
        Assert.Equal([(32, 32), (47, 47), (12, 12)], bounds.Take(3));
        Assert.DoesNotContain((32, 32), bounds.Skip(3));
    }

    [Theory]
    [InlineData(3, 0x32)] // 13. September (Ligaspieltag), Vortag ohne Ereignis
    [InlineData(1, 0)] // 11. September, Vortag 10. September Ligaspieltag
    [InlineData(0, 0x32)] // Saisonstart: [0x828 + 0] = 0
    public void VerletzungAusserhalbDesSpiels_ZuschlagNachDemVortag(int day, int bonus)
    {
        Assert.Equal(30 * 2 + 0x140 - 2 * 50 + bonus + 100, GameState.InjuryOutsideMatchLimit(day, strain: 50, difficulty: 2));
    }
}
