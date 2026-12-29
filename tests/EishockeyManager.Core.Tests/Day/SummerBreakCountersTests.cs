using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regressionstests zur Sommerpause ab dem 1. Mai, zur Leihe aus dem HOK-Import und zum Zwangsabstieg ohne Entlassung wegen
/// Schulden.
/// </summary>
/// <remarks>
/// [ORIGINAL] Selbst nachgelesen (<c>tools/reverse-engineering/disasm.py gamedata/em.exe …</c>): WM-Schleife Datei 0x55570–0x55740
/// (Tagesabschluss zum Zähler 232 = 29. April, dann Markierung 255 → Saisonwechsel 0x55743), Saisonende 0x26F20 setzt den Zähler
/// 0x3B7 auf 233 (Datei 0x26F55), Sommerschleife Datei 0x564BC–0x56593 ab Zähler 234 = 1. Mai; Leihe Kaderplatz +0x0C = Verein + 0x80
/// (Datei 0x47920–0x47925); alle Leser des Kontos (DGROUP 0x97EA + 0x1AF · Manager): Vergleiche nur in „Totale“ (0x2E20C), Stadionaufbau
/// (0x3E11A), Stadionauftrag (0x3EADB), Sollzinsen (0x3EE05), Kauf (0x42A8F), Zwangsabstieg (0x55F22–0x55F34), Börse
/// (0x596F2/0x597A6/0x598EA) und Kontogrenze ±500.000.000 Drittel im Monatsabschluss (0x3F10E–0x3F165) – keine
/// Entlassung wegen Schulden.
/// </remarks>
public class SummerBreakCountersTests
{
    private static GameState Import(string file) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Load(TestGameData.Load()), 4711);

    private static void PlayToSeasonOver(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    // ---- Sommerpause ab dem 1. Mai, kein Tagesabschluss für den 30. April ----------------------------------

    /// <summary>
    /// Regressionstest (vorher rot: Zähler 233 = 30. April als erster Tag der Sommerpause, fünf Monatsabschlüsse).
    /// [ORIGINAL] Datei 0x26F55 setzt 0x3B7 = 233, Datei 0x564BC zählt auf 234 (1. Mai), die Schleife endet nach dem 9. September
    /// (Datei 0x5657A–0x56593): 132 Tage, vier Monatsabschlüsse (Ende Mai bis August), 19 Bauwochen (Zähler ≡ 0 mod 7).
    /// </summary>
    [Fact]
    public void SummerBreakCounters_FirstOfMayToNinthOfSeptember_FourMonthEnds()
    {
        var counters = GameState.SummerBreakCounters().ToList();
        Assert.Equal(233, GameState.SeasonEndCounter);
        Assert.Equal(234, counters[0]);
        Assert.Equal(365, counters[^1]);
        Assert.Equal(132, counters.Count);
        var dates = counters.Select(c => SeasonCalendar.LayoutDate(c - 1)).ToList();
        Assert.Equal((5, 1), (dates[0].Month, dates[0].Day));
        Assert.Equal((9, 9), (dates[^1].Month, dates[^1].Day));
        Assert.Equal(4, dates.Count(d => d.Day == DateTime.DaysInMonth(d.Year, d.Month)));
        Assert.Equal(19, counters.Count(c => c % 7 == 0));
    }

    /// <summary>
    /// Sommerpause und Ladeeigenheit des Markierungstags am Original-Stand: FILE44
    /// (14.04.1994, 18.027.183 DM) ist im Menü des Markierungstags gesichert (Datei 0x55350, nach dem Tageswechsel 0x55204). Nach dem
    /// Laden läuft dieser Tageswechsel erneut (Zähler 218 = „Sonntag, 15. April“, Bild <c>file46_1</c>, Konto unverändert), die
    /// WM-Schleife steht einen Zähler höher und schließt zuletzt den 30. April ab – mit dem April-Abschluss des 25er-Kaders, vor dem
    /// Kaderwechsel. Regressionstest (vorher rot: kein Gehaltsabschluss zwischen 14. und 29. April, Konto 18.127.183 DM).
    /// DOSBox-Bild <c>file46_2</c> zeigt 17.523.876 DM = FILE44 − 503.307 DM, also das Konto
    /// **vor** der Prämie. [ORIGINAL] 0x26F20 zeichnet je Manager zuerst das Fenster „Ereignisse“ mit Infoleiste (Aufruf 0x26D9A,
    /// Datei 0x2700A) und bucht danach die Prämien aufs Konto (Datei 0x270DB–0x27258, je Einzelprämie 0x493E0 Drittel = 100.000 DM).
    /// Der April-Abschluss des Remakes (Gehälter −319.899, Unterhalt −192.866, Grundeinnahmen/Werbung +9.458 DM, jede Saat) trifft
    /// damit das Original auf die Mark; die frühere „Restabweichung 115.000 DM“ war die Prämie plus 15.000 DM
    /// Grundeinnahmen/Werbung, die seither nicht mehr abweichen. Die Bücher der neuen Saison zeigen danach genau vier
    /// Gehaltsabschlüsse des Sommerkaders.
    /// </summary>
    [GameDataFact]
    public void File44_SeasonEndScreen_LoadQuirkBooksAprilMonthEnd_LikeFile46_2()
    {
        var game = Import("FILE44.HOK");
        var me = game.Managers[0];
        var club = game.Clubs[me.ClubIndex];
        Assert.Equal(18_027_183, me.Money);
        Assert.Equal(1, game.LoadCounterOffset);
        Assert.StartsWith("Sonntag, 15.", game.DateText);
        var aprilWages = FinanceRules.MonthlyWages(game, club); // 25 Spieler, mit KJELLBERG und VALLIERE
        var oldBook = game.Finance(me).Book;
        var wagesBefore = oldBook.Current(FinanceCategory.Gehaelter);

        PlayToSeasonOver(game);

        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        Assert.Equal(100_000, oldBook.Current(FinanceCategory.Praemien));
        Assert.Equal(wagesBefore - aprilWages, oldBook.Current(FinanceCategory.Gehaelter)); // ein Abschluss, am 30. April
        Assert.StartsWith("Montag, 30.", game.DateText);
        const long File46_2 = 17_523_876; // Infoleiste vor der Prämienbuchung (Datei 0x2700A vor 0x270DB)
        Assert.Equal(File46_2, me.Money - oldBook.Current(FinanceCategory.Praemien));

        game.Seasons.StartNextSeason();

        Assert.Equal(0, game.LoadCounterOffset);
        var summerWages = FinanceRules.MonthlyWages(game, club); // 24 Spieler, ohne KJELLBERG und VALLIERE
        Assert.True(summerWages < aprilWages);
        Assert.Equal(-4 * summerWages, game.Finance(me).Book.Current(FinanceCategory.Gehaelter));
    }

    // ---- Leihe aus dem HOK-Import ------------------------------------------------------------------------------

    /// <summary>
    /// Leihe (A115) am Original-Stand: FILE44 VALLIERE ist geliehen (Kaderplatz +0x0C = 0xB9: Vereinssatz 57 des Spielstands, ein
    /// Land; Pool +0x1A = 4).
    /// Regressionstest (vorher rot: <c>OnLoan</c> false, VALLIERE ging am Saisonende über <c>Leave</c> gegen 130.500 DM Ablöse).
    /// [ORIGINAL] FILE46: VALLIERE weder im Kader noch im Markt (Pool +0x1A = 6, Datei 0x275FF), nur die Ablöse für KJELLBERG
    /// (<c>file46_5</c>: 155.500 DM).
    /// </summary>
    [GameDataFact]
    public void File44_Valliere_ImportedAsLoan_EndsFreeWithoutCompensation()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE44.HOK")));
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = GameState.ImportOriginal(save, database, 4711);
        var me = game.Managers[0];
        var club = game.Clubs[me.ClubIndex];
        var valliere = Assert.Single(club.Players, p => p.Name == "VALLIERE");
        Assert.True(valliere.OnLoan);
        Assert.NotNull(valliere.Loan);
        var lender = game.Clubs[OriginalImport.ClubIndices(save, database)[0xB9 & 0x7F]];
        Assert.Same(lender, valliere.Loan!.Origin);
        Assert.True(valliere.Loan.FromMarket); // Pool +0x1A = 4
        Assert.Equal(OriginalImport.ClubName(save.Block("far:9657"), 57), lender.Name);
        Assert.True(lender.Index >= NewGame.SelectableClubs, $"Verleiher {lender.Name} ist kein Land"); // Pool +0x1A = 4: vom Markt
        Assert.Equal(1, valliere.ContractYears);
        Assert.Single(club.Players, p => p.OnLoan); // nur VALLIERE
        Assert.All(game.Managers.Select(m => game.Clubs[m.ClubIndex]).SelectMany(c => c.Players), p => Assert.Equal(p.OnLoan, p.Loan is not null));

        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();

        Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(valliere));
        Assert.Contains(valliere, game.Transfers.TransferMarket.FreeAgents);
        Assert.False(valliere.OnLoan);
        Assert.Null(valliere.Loan);
        // Ablöse nur für KJELLBERG (Wert(Preis) / 2, Datei 0x27DE3; Original 155.500 DM, Remake mit eigenem Zufall ≈ 158.000 DM).
        Assert.InRange(game.Finance(me).Book.Current(FinanceCategory.Transfers), 120_000, 200_000);
        Assert.DoesNotContain(club.Players, p => p.Name == "KJELLBERG");
    }

    // ---- keine Entlassung wegen Schulden, Zwangsabstieg wie im Original ----------------------------------------

    /// <summary>
    /// Regressionstest (vorher rot: Entlassung nach acht Wochen unter −1,5 Mio. DM). [ORIGINAL] em.exe kennt keine
    /// Entlassung wegen Schulden (siehe Klassenkommentar); das Konto ist im Monatsabschluss auf ±500.000.000 Drittel begrenzt
    /// (Datei 0x3F10E–0x3F165, <see cref="FinanceRules.BalanceLimit"/>), die Folge von Schulden ist der Zwangsabstieg am 29. April
    /// (Konto &lt; −2.000.000 Drittel, Datei 0x55F22–0x55F87). Mehrsaisonprobe: passiver Bundesliga-Manager ohne Werbung und ohne
    /// Pflege über vier Saisonwechsel – nie entlassen, Spiel läuft weiter, Zwangsabstieg tritt ein.
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData(41)]
    public void PassiveBundesligaManager_NeverDismissed_ForcedRelegationInstead(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Ganz passiv", ClubIndex = 4 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed);
        var manager = game.ActiveManager;
        long lowest = manager.Money;
        for (var year = 0; year < 4; year++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                game.Continue();
                Assert.False(manager.Dismissed, $"Saison {year + 1}, Tag {game.CurrentDay}: entlassen mit {manager.Money} DM");
                lowest = Math.Min(lowest, manager.Money);
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
            game.Seasons.StartNextSeason();
        }
        Assert.Equal(4, game.Seasons.History.Count);
        Assert.False(manager.Dismissed);
        Assert.True(lowest < -1_500_000, $"Probe ohne Schulden: tiefster Stand {lowest} DM");
        Assert.True(lowest >= -FinanceRules.BalanceLimit, $"Konto unter der Grenze des Originals: {lowest}");
        Assert.Contains(game.Seasons.History, r => r.Managers.Any(m => m.Manager == 0 && m.Events.Contains(SeasonEvent.ForcedRelegation)));
    }

    /// <summary>
    /// Konto tief im Minus über acht Wochen hinaus – keine Entlassung, kein Spielende (vorher rot nach 56 Tagen).
    /// Einnahmen eines Heimspiels dürfen die Schulden nicht abbauen, deshalb wird das Konto je Halt festgehalten.
    /// </summary>
    [Fact]
    public void DeepDebts_NoDismissal_GameContinues()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running && game.CurrentDay < 120; guard++)
        {
            Assert.True(guard < 500);
            me.SetMoney(-2_000_000);
            var steps = game.Continue();
            Assert.Empty(steps.OfType<DismissalStep>());
        }
        Assert.True(game.CurrentDay >= 120);
        Assert.False(me.Dismissed);
        Assert.False(game.Seasons.IsGameOver);
        Assert.Equal(SeasonPhase.Running, game.Seasons.Phase);
    }
}
