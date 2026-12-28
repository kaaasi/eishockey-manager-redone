using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Symbol 7 (Europakarte) im Fenster „Saisonende“: Der Verein des Managers steht in der Liste der deutschen Europapokal-Teilnehmer der
/// nächsten Saison ([ORIGINAL] Datei 0x2725D–0x27289, Abfrage 0x34872), nach den Einzelprämien und vor den Jugendsymbolen.
/// </summary>
public class SeasonEndEuropeanEntrantTests
{
    private static Rect Entrant => EventSymbols.Source(7);

    private static (ScreenDriver Driver, GameState Game, SeasonRecord Record) AtSummary()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        for (var guard = 0; d.Host.Current is not SeasonEndSummaryScreen && guard++ < 20000;)
            d.Advance();
        Assert.IsType<SeasonEndSummaryScreen>(d.Host.Current);
        return (d, d.Host.View.Game, d.Host.View.Game.Seasons.History[^1]);
    }

    private static int Differing(ScreenDriver d, Rect source, int index)
    {
        var sheet = d.Host.Assets.Image(EventSymbols.Sheet);
        var (x, y) = EventSymbols.Position(index);
        var differing = 0;
        for (var yy = 0; yy < source.H; yy++)
            for (var xx = 0; xx < source.W; xx++)
                if (d.Surface.Pixels[(y + EventSymbols.Inset + yy) * Surface.Width + x + EventSymbols.Inset + xx]
                    != sheet.Pixels[(source.Y + yy) * sheet.Width + source.X + xx])
                    differing++;
        return differing;
    }

    /// <summary>
    /// Folge Statusbits, Einzelprämien, Symbol 7, Symbol 9: gezeichnet an der dritten Stelle. Teilnehmer ist der Verein als Meister, als
    /// deutscher Europacupsieger und als beides zugleich (dann nur ein Symbol).
    /// </summary>
    [GameDataTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Entrant_DrawsSymbol7_BetweenPremiumsAndYouth(bool champion, bool europeanCupWinner)
    {
        var (d, game, record) = AtSummary();
        var managers = (IList<ManagerSeasonResult>)record.WritableManagers;
        var club = managers[0].Club;
        var tables = (IDictionary<League, IReadOnlyList<int>>)record.FinalTables;
        tables[League.Bundesliga] = [.. tables[League.Bundesliga].Where(c => c != club), .. tables[League.Bundesliga].Where(c => c == club)];
        managers[0] = managers[0] with { Events = [SeasonEvent.YouthJoined, SeasonEvent.FairPlay, SeasonEvent.CupWinner] };
        var other = Enumerable.Range(0, 12).First(c => c != club);
        record.WritableTitles[Title.GermanChampion] = champion ? club : other;
        record.WritableTitles[Title.EuropeanCupWinner] = europeanCupWinner ? club : 70;

        Assert.Equal([EventSymbols.Source(4), EventSymbols.Source(13), Entrant, EventSymbols.Source(9)],
            SeasonEndSummaryScreen.Icons(game, record, managers[0]));
        d.Frame();
        Assert.Equal(0, Differing(d, Entrant, 2));
        Assert.Equal(0, Differing(d, EventSymbols.Source(9), 3));
    }

    /// <summary>Gegenprobe: Ist der Verein kein Teilnehmer, fehlt Symbol 7, und die Jugend rückt an die dritte Stelle.</summary>
    [GameDataFact]
    public void NoEntrant_NoSymbol7()
    {
        var (d, game, record) = AtSummary();
        var managers = (IList<ManagerSeasonResult>)record.WritableManagers;
        var club = managers[0].Club;
        var tables = (IDictionary<League, IReadOnlyList<int>>)record.FinalTables;
        tables[League.Bundesliga] = [.. tables[League.Bundesliga].Where(c => c != club), .. tables[League.Bundesliga].Where(c => c == club)];
        managers[0] = managers[0] with { Events = [SeasonEvent.YouthJoined, SeasonEvent.FairPlay, SeasonEvent.CupWinner] };
        record.WritableTitles[Title.GermanChampion] = Enumerable.Range(0, 12).First(c => c != club);
        record.WritableTitles[Title.EuropeanCupWinner] = 70;

        Assert.Equal([EventSymbols.Source(4), EventSymbols.Source(13), EventSymbols.Source(9)],
            SeasonEndSummaryScreen.Icons(game, record, managers[0]));
        d.Frame();
        Assert.Equal(0, Differing(d, EventSymbols.Source(9), 2));
        Assert.All(Enumerable.Range(0, 5), i => Assert.NotEqual(0, Differing(d, Entrant, i)));
    }
}
