using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Tabelle nach dem Spieltag (Schalter „Tabelle“ der Meldungsmatrix). [ORIGINAL] em.exe Datei 0x37841–0x378A4, Tabelle
/// 0x4F78D mit Parameter 0; Seitenfolge im Original per DOSBox belegt (<c>docs/analyse/dosbox-belege-1194-1195.md</c>, Bilder
/// <c>file85_skript_et_1…7</c>): erst alle Ergebnisseiten, dann alle Tabellen, je 1. Liga → 2. Liga → Oberliga.
/// </summary>
public class TabelleNachSpieltagTests
{
    /// <summary>Eine Seite des Ablaufs nach „Tag weiter“: Art und Liga.</summary>
    private sealed record Page(string Kind, League League, string? Title = null);

    /// <summary>
    /// „Tag weiter“ bis zum Hauptmenü; jede neu erscheinende Ergebnis- oder Tabellenseite wird festgehalten. Das Live-Spiel läuft
    /// Bild für Bild (Enter würde es samt Seiten überspringen), Seiten und Halt nach Minute 60 schalten per Rechtsklick weiter.
    /// </summary>
    private static List<Page> PlayDayAndRecordPages(ScreenDriver d)
    {
        var pages = new List<Page>();
        Screen? last = null;
        d.NextDay();
        for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 200_000, $"kein Hauptmenü, Bildschirm {d.Host.Current?.GetType().Name}");
            var current = d.Host.Current;
            if (!ReferenceEquals(current, last))
            {
                switch (current)
                {
                    case LeaguePairingsScreen p:
                        pages.Add(new Page("Ergebnisse", p.League));
                        break;
                    case TableScreen t:
                        d.Frame();
                        pages.Add(new Page("Tabelle", t.League, t.AfterMatchDay ? "nach Spieltag" : "Menü"));
                        break;
                }
                last = current;
            }
            switch (current)
            {
                case TableScreen { AfterMatchDay: true } or LeaguePairingsScreen or LiveMatchScreen { WaitingForClick: true }:
                    d.RightClick(160, 120);
                    break;
                case LiveMatchScreen:
                    d.Frame();
                    break;
                default:
                    d.Press(Key.Enter);
                    break;
            }
        }
        return pages;
    }

    private static readonly League[] AllLeagues = [League.Bundesliga, League.ZweiteLiga, League.Oberliga];

    /// <summary>
    /// Regressionstest: Mit „Tabelle“ an zeigte das Remake nach dem Spieltag keine Tabelle (Schalter ohne Leser). Jetzt
    /// folgen den Ergebnisseiten aller Ligen die Tabellen aller Ligen, je Liga 0 → 2 (Lauf <c>spieltag-ergebnisse-tabelle</c>).
    /// </summary>
    [GameDataFact]
    public void ResultsAndTables_AllResultsFirst_ThenAllTables()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        foreach (var league in AllLeagues)
        {
            game.Options.ToggleReport(ReportKind.Results, league);
            game.Options.ToggleReport(ReportKind.Table, league);
        }

        var pages = PlayDayAndRecordPages(d);

        Assert.Equal(1, game.Cups.PlayedMatchDays);
        Assert.Equal(
            [.. AllLeagues.Select(l => new Page("Ergebnisse", l)), .. AllLeagues.Select(l => new Page("Tabelle", l, "nach Spieltag"))],
            pages);
    }

    /// <summary>Nur „Tabelle“ an: drei Tabellen (Lauf <c>spieltag-tabelle</c>); nur 2. Liga: eine (Lauf <c>spieltag-tabelle-2liga</c>).</summary>
    [GameDataFact]
    public void TablesOnly_PerLeagueSwitch()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        foreach (var league in AllLeagues)
            game.Options.ToggleReport(ReportKind.Table, league);
        Assert.Equal(AllLeagues.Select(l => new Page("Tabelle", l, "nach Spieltag")), PlayDayAndRecordPages(d));

        game.Options.ToggleReport(ReportKind.Table, League.Bundesliga);
        game.Options.ToggleReport(ReportKind.Table, League.Oberliga);
        Assert.Equal([new Page("Tabelle", League.ZweiteLiga, "nach Spieltag")], PlayDayAndRecordPages(d));

        game.Options.ToggleReport(ReportKind.Table, League.ZweiteLiga);
        Assert.Empty(PlayDayAndRecordPages(d));
    }

    /// <summary>
    /// Tabellenseite nach dem Spieltag: Titel „TABELLE Gesamt 1.Spieltag“ (Titelzahl = gespielter Spieltag, 0x4F986 mit Parameter
    /// 0); Linksklick lässt sie stehen, erst der Rechtsklick schaltet weiter (0x501B6, DOSBox: Linksklick an (294 | 53)).
    /// Öffnen und Zeichnen ändern keinen Zustand.
    /// </summary>
    [GameDataFact]
    public void TablePage_TitleAndRightClickOnly()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        game.Options.ToggleReport(ReportKind.Table, League.Bundesliga);
        d.NextDay();
        for (var guard = 0; d.Host.Current is not TableScreen; guard++)
        {
            Assert.True(guard < d.MatchDayFrameLimit);
            Assert.IsNotType<MainMenuScreen>(d.Host.Current);
            d.Press(Key.Enter);
        }
        var table = Assert.IsType<TableScreen>(d.Host.Current);
        Assert.True(table.AfterMatchDay);
        Assert.Equal(League.Bundesliga, table.League);
        Assert.Equal("   TABELLE Gesamt 1.Spieltag", TableScreen.Title(TableView.Gesamt, 1));
        Assert.Equal(1, game.Cups.PlayedMatchDays);

        var before = StateFingerprint.Of(game);
        d.Frame();
        d.Click(294, 53);
        d.Click(2, 2); // außerhalb des Fensters
        d.Press(Key.Enter);
        Assert.Same(table, d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(game));

        d.RightClick(160, 120);
        Assert.NotSame(table, d.Host.Current);
        for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < d.MatchDayFrameLimit);
            Assert.IsNotType<TableScreen>(d.Host.Current);
            d.Press(Key.Enter);
        }
    }

    /// <summary>Der Spieltag-Treiber der Tests schaltet die Tabelle per Rechtsklick weiter (<see cref="ScreenDriver.PlayMatchDay"/>).</summary>
    [GameDataFact]
    public void Driver_PlayMatchDay_PassesTables()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        foreach (var league in AllLeagues)
            game.Options.ToggleReport(ReportKind.Table, league);
        d.PlayMatchDay();
        d.PlayMatchDay();
        Assert.Equal(2, game.Cups.PlayedMatchDays);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>
    /// Laden und Sichern sind aus der Seitenfolge nach dem Spieltag nicht erreichbar: [ORIGINAL] Die Tabelle nach dem Spieltag
    /// schließt nur mit dem Rechtsklick (Datei 0x501B6, Mausereignis 3); Laden und Sichern gibt es nur als Kachel im Hauptmenü.
    /// Die Warteschlange der Seiten (<c>MatchDayScreen</c>) muss deshalb nicht in den Spielstand. Linksklicks auf ein Raster über
    /// den ganzen Bildschirm und Tasten lassen die Tabelle stehen; erst der Rechtsklick führt weiter bis ins Hauptmenü.
    /// </summary>
    [GameDataFact]
    public void TableAfterMatchDay_NoSaveOrLoadReachable()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        foreach (var league in AllLeagues)
            game.Options.ToggleReport(ReportKind.Table, league);

        d.NextDay();
        var tables = 0;
        for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 200_000, $"kein Hauptmenü, Bildschirm {d.Host.Current?.GetType().Name}");
            switch (d.Host.Current)
            {
                case TableScreen { AfterMatchDay: true } table:
                    tables++;
                    for (var y = 5; y < 240; y += 20)
                    {
                        for (var x = 5; x < 320; x += 20)
                        {
                            d.Click(x, y);
                            Assert.Same(table, d.Host.Current);
                        }
                    }
                    foreach (var key in new[] { Key.Enter, Key.Space, Key.Up, Key.Down, Key.PageUp, Key.PageDown })
                    {
                        d.Press(key);
                        Assert.Same(table, d.Host.Current);
                    }
                    d.Type("sl");
                    Assert.Same(table, d.Host.Current);
                    d.RightClick(160, 120);
                    break;
                case LiveMatchScreen { WaitingForClick: true } or LeaguePairingsScreen:
                    d.RightClick(160, 120);
                    break;
                case LiveMatchScreen:
                    d.Frame();
                    break;
                default:
                    Assert.IsNotType<Screens.SaveLoad.SaveLoadScreen>(d.Host.Current);
                    d.Press(Key.Enter);
                    break;
            }
        }
        Assert.Equal(AllLeagues.Length, tables);
        Assert.Equal(1, game.Cups.PlayedMatchDays);
    }

    /// <summary>
    /// „n. Platz“ der Ligaseiten im Spielablauf. [ORIGINAL] Vor den Seiten der Minute 60 rechnet und sortiert das Original die
    /// Tabellen mit den laufenden Ständen des Termins (0x369C7(2, 0), dann 0x50B45, 0x51049, 0x052CF; Datei 0x3855F–0x386CD,
    /// <c>docs/analyse/live-spieltag.md</c> §8); DOSBox <c>file85_skript_et_1</c>: SB ROSENHEIM „5. Platz“ = Platz der Tabelle
    /// nach dem Spieltag. Nach Minute 20 und 40 gilt der Platz vor dem Spieltag. Regressionstest (rot vorher: Minute 60 zeigte den
    /// Platz vor dem Spieltag, am ersten Spieltag den gespeicherten Platz der Vorsaison). Zwei Spieltage, alle drei Ligen.
    /// </summary>
    [GameDataFact]
    public void LivePairings_Minute60_RankAfterMatchDay_Intermission_RankBefore()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        foreach (var league in AllLeagues)
        {
            game.Options.ToggleReport(ReportKind.Intermission, league);
            game.Options.ToggleReport(ReportKind.Results, league);
        }
        for (var matchDay = 1; matchDay <= 2; matchDay++)
        {
            var before = AllLeagues.ToDictionary(l => l, l => new LeaguePairingsScreen(d.Host, d.Host.Current!, l).Page!.Rows
                .SelectMany(r => new[] { (r.Home, r.HomeRank), (r.Away, r.AwayRank) }).ToDictionary());
            var seen = new List<(League League, int Minute, IReadOnlyList<PairingRow> Rows)>();
            Screen? last = null;
            d.NextDay();
            for (var guard = 0; d.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 200_000, $"kein Hauptmenü, Bildschirm {d.Host.Current?.GetType().Name}");
                var current = d.Host.Current;
                if (current is LeaguePairingsScreen { LiveMinute: { } minute } p && !ReferenceEquals(current, last))
                    seen.Add((p.League, minute, p.Page!.Rows));
                last = current;
                switch (current)
                {
                    case LeaguePairingsScreen or LiveMatchScreen { WaitingForClick: true }:
                        d.RightClick(160, 120);
                        break;
                    case LiveMatchScreen:
                        d.Frame();
                        break;
                    default:
                        d.Press(Key.Enter);
                        break;
                }
            }
            Assert.Equal(matchDay, game.Cups.PlayedMatchDays);
            foreach (var league in AllLeagues)
            {
                var after = LeagueTable.Compute(game, league, TableView.Gesamt, matchDay).ToDictionary(r => r.Club.Index, r => r.Rank);
                var pages = seen.Where(x => x.League == league).ToList();
                Assert.Equal([20, 40, 60], pages.Select(x => x.Minute));
                foreach (var (_, minute, rows) in pages)
                {
                    var expected = minute == 60 ? after : before[league];
                    foreach (var r in rows)
                        Assert.True((r.HomeRank, r.AwayRank) == (expected[r.Home], expected[r.Away]),
                            $"{league} Tag {matchDay} Minute {minute}: {r.Home}/{r.Away} Platz {r.HomeRank}/{r.AwayRank}, " +
                            $"erwartet {expected[r.Home]}/{expected[r.Away]}");
                }
            }
        }
    }
}
