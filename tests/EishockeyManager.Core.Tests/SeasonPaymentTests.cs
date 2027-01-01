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
        game.Cups.Results.Count(r => r.Home == club)
        + game.Seasons.PlayoffResults.Count(r => r.Home == club)
        + game.Seasons.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club))
        + game.Cups.CupMatches.Count(r => r.Home == club); // DEB-Pokal (Paket „wettbewerbe“)

    [Fact]
    public void EveryHomeGame_IncludingPlayoffsAndRelegation_IsSettledExactlyOnce()
    {
        var playoffs = 0;
        var relegation = 0;
        var cup = 0;
        // Die Probe hängt an der Saat: Ein Stadionschaden (0x3CFA0) kann ein kleines Teststadion zerstören (Kapazität 0 bei gebuchtem
        // Eintritt), und über alle Saaten muss ein Manager ein Heimspiel in der Aufstiegsrunde haben.
        // Bei Saat 2 zerstört ein Stadionschaden das Teststadion (einzige Saat unter 1–12); den Verlauf bestimmen u. a. der Bieter
        // beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81) und der Torhüterwert ohne Gegentore ([ABWEICHUNG], PlayerValueRule).
        foreach (var seed in new[] { 5, 6, 8 })
        {
            var game = TwoBundesligaManagers(seed);
            // Nachfrage liegt sicher über diesen kleinen Kapazitäten: jede Begegnung hat einen bekannten
            // Betrag, unabhängig vom Zuschauer-Zufall. Verschiedene Stadien decken auch falsche Zuordnungen auf.
            for (var i = 0; i < game.Managers.Count; i++)
            {
                var manager = game.Managers[i];
                manager.SetMoney(10_000_000); // Keine Entlassung durch die absichtlich kleinen Teststadien.
                var stadium = game.Finance(manager).Stadium;
                stadium.Seats = 11 + 6 * i;
                stadium.Standing = 0;
                stadium.TicketPrice = 7 + 6 * i;
            }
            while (game.Seasons.Phase == SeasonPhase.Running)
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
                playoffs += game.Seasons.PlayoffResults.Count(r => r.Home == club);
                relegation += game.Seasons.RelegationGroups.Sum(g => g.Results.Count(r => r.Home == club));
                cup += game.Cups.CupMatches.Count(r => r.Home == club);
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
            while (game.Seasons.Phase == SeasonPhase.Running || game.Seasons.Phase == SeasonPhase.ClubSeasonOver)
                game.Continue();

            var record = game.Seasons.History[^1];
            foreach (var result in record.Managers)
            {
                var manager = game.Managers[result.Manager];
                var book = game.Finance(manager).Book;
                Assert.Equal(result.Premium, book.Current(FinanceCategory.Praemien));
                // passiver Manager: keine neutralen Umbuchungen, also Kontostand = Start + Finanzbuch
                Assert.Equal(FinanceRules.StartMoneyThirds(manager.Level) + book.CurrentTotalThirds, manager.MoneyThirds);
                premiums += result.Premium;
            }

            game.Seasons.StartNextSeason();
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
