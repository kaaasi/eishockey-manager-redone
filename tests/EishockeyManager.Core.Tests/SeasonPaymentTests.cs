using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regressionstests: Jede Zahlung genau einmal im Finanzbuch –
/// Saisonprämien über <see cref="GameState.Book"/>, Heimspiele auch in Play-Offs und Aufstiegsrunde abgerechnet.
/// </summary>
public class SeasonPaymentTests
{
    /// <summary>Zwei Manager: der stärkste Bundesligist (Play-Offs) und der schwächste (Aufstiegsrunde).</summary>
    private static GameState TwoBundesligaManagers(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Oben", Head = 0, ClubIndex = 0 });
        setup.Managers.Add(new ManagerSetup { Name = "Unten", Head = 1, ClubIndex = 11 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung oben/unten (0x98F8)
        return game;
    }

    private static int HomeGames(GameState game, int club) =>
        game.Results.Count(r => r.Home == club)
        + game.PlayoffResults.Count(r => r.Home == club)
        + game.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club))
        + game.CupMatches.Count(r => r.Home == club); // DEB-Pokal (Paket „wettbewerbe“)

    [Fact]
    public void EveryHomeGame_IncludingPlayoffsAndRelegation_IsSettledExactlyOnce()
    {
        var playoffs = 0;
        var relegation = 0;
        var cup = 0;
        // Saaten 4–6: bei Saat 3 zerstören die Stadionschäden (0x3CFA0) die kleinen Teststadien (Kapazität 0); die Probe hängt an der Saat.
        // Saaten 2, 5, 6 statt 4–6 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 4 zerstört ein Stadionschaden
        // das Teststadion. Unter 1–6 erfüllen 2, 5, 6 die Vorbedingung.
        // Saat 3 statt 5 – kein Verletzungswurf in der Verlängerung der Play-offs (Datei 0x32AB6–0x32AC9), anderer Verlauf; bei 5
        // zerstört ein Stadionschaden das Teststadion (Kapazität 0 an Tag 163). Unter 1–10 scheitern 1 und 5.
        foreach (var seed in new[] { 2, 3, 6 })
        {
            var game = TwoBundesligaManagers(seed);
            // Nachfrage liegt sicher über diesen kleinen Kapazitäten: jede Begegnung hat einen bekannten
            // Betrag, unabhängig vom Zuschauer-Zufall. Verschiedene Stadien decken auch falsche Zuordnungen auf.
            for (var i = 0; i < game.Managers.Count; i++)
            {
                var manager = game.Managers[i];
                manager.Money = 10_000_000; // Keine Entlassung durch die absichtlich kleinen Teststadien.
                var stadium = game.Finance(manager).Stadium;
                stadium.Seats = 11 + 6 * i;
                stadium.Standing = 0;
                stadium.TicketPrice = 7 + 6 * i;
            }
            while (game.Phase == SeasonPhase.Running)
            {
                game.Continue();
                for (var i = 0; i < game.Managers.Count; i++)
                {
                    var manager = game.Managers[i];
                    var finance = game.Finance(manager);
                    var stadium = finance.Stadium;
                    var matches = HomeGames(game, manager.ClubIndex);
                    // Exakter Betrag für jede bislang ausgetragene Begegnung statt „positiver Continue-Schritt“.
                    // Eine zweite SettleHomeMatch-Buchung desselben Spiels verletzt schon diese Gleichheit.
                    Assert.Equal((long)matches * stadium.Capacity * stadium.TicketPrice,
                        finance.Book.Current(FinanceCategory.Eintritt));
                }
            }

            for (var i = 0; i < game.Managers.Count; i++)
            {
                var club = game.Managers[i].ClubIndex;
                playoffs += game.PlayoffResults.Count(r => r.Home == club);
                relegation += game.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club));
                cup += game.CupMatches.Count(r => r.Home == club);
            }
        }
        Assert.True(playoffs > 0, "Kein Heimspiel in Play-Offs – Test prüft nichts");
        Assert.True(relegation > 0, "Kein Heimspiel in Aufstiegsrunde – Test prüft nichts");
        Assert.True(cup > 0, "Kein Heimspiel im DEB-Pokal – Test prüft nichts");
    }

    [Fact]
    public void SeasonPremium_IsBookedOnce_InOwnCategory()
    {
        // Es gibt Prämien nur noch für Titel und Aufstieg, nicht für
        // Tabellenplätze. Welche Seeds einen Titel für einen Manager-Verein ergeben, hängt von allen
        // Wettbewerben ab; deshalb mindestens drei Seeds und weiter, bis eine Prämie geprüft wurde.
        var premiums = 0L;
        // bis 40 Seeds – die Rechnung des Originals folgt der Stärke enger, Titel der beiden
        // Managervereine (stärkster und schwächster der Liga) sind seltener.
        for (var seed = 1; seed <= 3 || (premiums == 0 && seed <= 40); seed++)
        {
            var game = TwoBundesligaManagers(seed);
            while (game.Phase == SeasonPhase.Running || game.Phase == SeasonPhase.ClubSeasonOver)
                game.Continue();

            var record = game.History[^1];
            foreach (var result in record.Managers)
            {
                var manager = game.Managers[result.Manager];
                var book = game.Finance(manager).Book;
                Assert.Equal(result.Premium, book.Current(FinanceCategory.Praemien));
                // passiver Manager: keine neutralen Umbuchungen, also Kontostand = Start + Finanzbuch
                Assert.Equal(FinanceRules.StartMoneyThirds(manager.Level) + book.CurrentTotalThirds, manager.MoneyThirds);
                premiums += result.Premium;
            }

            game.StartNextSeason();
            foreach (var result in record.Managers)
            {
                var book = game.Finance(game.Managers[result.Manager]).Book;
                Assert.Equal(result.Premium, book.Previous(FinanceCategory.Praemien)); // Vorsaison im Finanzbuch
                Assert.Equal(0, book.Current(FinanceCategory.Praemien));
            }
        }
        Assert.True(premiums > 0, "Keine Prämie gezahlt – Test prüft nichts");
    }
}
