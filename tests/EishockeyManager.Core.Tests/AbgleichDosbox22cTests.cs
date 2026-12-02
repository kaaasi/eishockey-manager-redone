using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur abgleich-dosbox-22c, Teil 1 (Runde 29, R29-E3 = C): DOSBox-Aufnahme `runde-22` Sitzung 2, FILE77 → FILE78 (Referenz-Repo
/// PR #47). FILE77 (14.04.1994, Markierungstag) importieren, bis zum Saisonende spielen, Saisonwechsel mit allen angebotenen
/// Verlängerungen (wie der Nutzer) – Vergleich mit FILE78 (10.09.1994) über <c>tools/reverse-engineering/abgleich/r22s2_kader.py</c>
/// und <c>r22s2_pool.py</c>, Bilder <c>file78_09…18</c>. Bericht <c>docs/analyse/abgleich-dosbox-22c.md</c>.
/// Hier stehen die Punkte, in denen das Remake schon wie das Original rechnet (A629 = X); die Abweichungen (Pooltalent beim
/// Umbenennen, Kaderplatz 30 im Import) bekommen ihre roten Tests in Teil 2.
/// </summary>
public class AbgleichDosbox22cTests
{
    private static byte[] File77() => File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE77.HOK"));

    /// <summary>FILE77 importieren und über die Zeitleiste bis zum Saisonende spielen (Abbruchzähler: der Stand liegt am 14. April).</summary>
    private static GameState PlayToSeasonOver()
    {
        var game = OriginalImport.TryImport(File77(), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        for (var i = 0; i < 3000 && game.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
        return game;
    }

    /// <summary>Saisonwechsel wie in der Aufnahme: alle Verhandlungen am Saisonende mit „Mach' ich!“ zum angebotenen Gehalt.</summary>
    private static GameState SeasonChangeAcceptingAll()
    {
        var game = PlayToSeasonOver();
        game.StartNextSeasonWithRenewals();
        foreach (var manager in game.Managers)
            foreach (var p in game.PendingRenewals(manager).ToArray())
                Assert.True(game.NegotiateRenewal(manager, p, 1, p.MonthlySalary, false, true)?.Outcome.Stays);
        return game;
    }

    private static Club ClubOf(GameState game, int manager) => game.Clubs[game.Managers[manager].ClubIndex];

    private static Player Named(Club club, string name) => club.Players.Single(p => p.Name == name);

    /// <summary>
    /// Hinweis des Plans: FILE77 liegt wie FILE44 auf dem Markierungstag (Zähler 217, Tagesindex 216). [ORIGINAL] Der Import nimmt
    /// den Stand an (<see cref="OriginalImport.SavedOnMarkerDay"/>), Tag 216 = 14. April.
    /// </summary>
    [GameDataFact]
    public void File77_SavedOnMarkerDay_LikeFile44()
    {
        var save = OriginalSaveGame.Read(File77());
        Assert.True(OriginalImport.SavedOnMarkerDay(save));
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, OriginalImport.Day(save));
        var game = OriginalImport.TryImport(File77(), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
        Assert.Equal(OriginalImport.Day(save), game.Day);
        // Ausgangslage wie im Dump: LOTH von EV LANDSHUT an AUGSBURGER EV geliehen, BURKHARD von Augsburg auf der Liste.
        var loth = Named(ClubOf(game, 1), "LOTH");
        Assert.True(loth.OnLoan);
        Assert.Same(ClubOf(game, 0), loth.Loan!.Origin);
        Assert.Contains(game.TransferMarket.Listings, l => l.Player.Name == "BURKHARD" && l.From == ClubOf(game, 1));
        Assert.Equal(28, ClubOf(game, 1).Players.Count);
    }

    /// <summary>
    /// A629 (Leihende zwischen Managern): [ORIGINAL] FILE78 Satz 0 Platz 21 = Pool 100 (LOTH), hinter dem letzten Stürmer, Besitzer 0,
    /// +0x0C = 0, Laufzeit der Leihe heruntergezählt und verhandelt: „LOTH, 25 Jahre alt, 1 Jahr, 8.174 DM“ (<c>file78_09/10</c>).
    /// Das Remake rechnet schon so (Datei 0x27547–0x27665 über <c>Player.Contract.cs</c>).
    /// </summary>
    [GameDataFact]
    public void A629_LoanBetweenManagers_ReturnsToLender_LikeFile78()
    {
        var game = SeasonChangeAcceptingAll();
        var lender = ClubOf(game, 0);
        var loth = Named(lender, "LOTH");
        Assert.DoesNotContain(loth, ClubOf(game, 1).Players);
        Assert.False(loth.OnLoan);
        Assert.Null(loth.Loan);
        // Letzter Platz hinter ABSTREITER; den genauen Platz 21 verschiebt bis Teil 2 der leere Kaderplatz 30 des Imports (Befund N2).
        Assert.Same(loth, lender.Players[^1]);
        Assert.True(lender.Players.IndexOf(Named(lender, "ABSTREITER")) < lender.Players.IndexOf(loth));
        Assert.Equal((25, 1, 8174), (loth.Age, loth.ContractYears, loth.MonthlySalary));
        var slot = game.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, loth));
        Assert.Equal((100, PoolOwner.Taken), (slot.Index, slot.Owner));
    }

    /// <summary>
    /// Rückkehr des gelisteten Spielers (A091/A380) und Verhandlungen bei Manager 1: [ORIGINAL] FILE78 Satz 1 Platz 14 = Pool 35
    /// (BURKHARD) zwischen dem letzten Verteidiger und dem ersten Stürmer, Laufzeit 2 → 1, Liste danach 5 Plätze; Gehälter nach der
    /// Verhandlung R.KRUEGER 2.599, CURTH 11.040, A.SCHNEIDER 5.828, ZEMLICKA 2.898 DM (Dump FILE78, <c>file78_11…18</c>).
    /// </summary>
    [GameDataFact]
    public void ListedPlayerReturns_AndRenewalSalaries_LikeFile78()
    {
        var game = SeasonChangeAcceptingAll();
        var club = ClubOf(game, 1);
        var burkhard = Named(club, "BURKHARD");
        Assert.Equal(14, club.Players.IndexOf(burkhard));
        Assert.Equal(PlayerRole.Defender, club.Players[13].Role);
        Assert.Equal(PlayerRole.Forward, club.Players[15].Role);
        Assert.Equal(1, burkhard.ContractYears);
        Assert.Equal(28, club.Players.Count);
        Assert.Equal(5, game.TransferMarket.Listings.Count);
        Assert.DoesNotContain(game.TransferMarket.Listings, l => l.Player == burkhard);
        Assert.Equal([2599, 11040, 5828, 2898], new[] { "R.KRUEGER", "CURTH", "A.SCHNEIDER", "ZEMLICKA" }.Select(n => Named(club, n).MonthlySalary));
        // Pool wie FILE78: 22 + 28 vergeben, 5 Markt, 144 frei.
        var owners = game.TransferMarket.Pool.GroupBy(s => s.Owner).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal((50, 5, 144), (owners[PoolOwner.Taken], owners[PoolOwner.Market], owners[PoolOwner.Free]));
    }
}
