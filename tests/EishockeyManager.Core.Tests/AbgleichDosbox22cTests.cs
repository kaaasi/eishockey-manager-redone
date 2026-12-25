using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// DOSBox-Aufnahme `runde-22` Sitzung 2, FILE77 → FILE78 (Referenz-Repo): FILE77 (14.04.1994, Markierungstag) importieren, bis zum
/// Saisonende spielen, Saisonwechsel mit allen angebotenen
/// Verlängerungen (wie der Nutzer) – Vergleich mit FILE78 (10.09.1994) über <c>tools/reverse-engineering/abgleich/r22s2_kader.py</c>
/// und <c>r22s2_pool.py</c>, Bilder <c>file78_09…18</c>. Bericht <c>docs/analyse/abgleich-dosbox-22c.md</c>.
/// Erster Block: Punkte, in denen das Remake schon wie das Original rechnet (A629). Zweiter Block: die Abweichungen N1 (Pooltalent
/// beim Umbenennen) und N2 (Kaderplatz 30 im Import).
/// </summary>
public class AbgleichDosbox22cTests
{
    private static byte[] File77() => File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE77.HOK"));

    /// <summary>FILE77 importieren und über die Zeitleiste bis zum Saisonende spielen (Abbruchzähler: der Stand liegt am 14. April).</summary>
    private static GameState PlayToSeasonOver()
    {
        var game = OriginalImport.TryImport(File77(), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        for (var i = 0; i < 3000 && game.Seasons.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        return game;
    }

    /// <summary>Saisonwechsel wie in der Aufnahme: alle Verhandlungen am Saisonende mit „Mach' ich!“ zum angebotenen Gehalt.</summary>
    private static GameState SeasonChangeAcceptingAll()
    {
        var game = PlayToSeasonOver();
        game.Seasons.StartNextSeasonWithRenewals();
        foreach (var manager in game.Managers)
            foreach (var p in game.Transfers.PendingRenewals(manager).ToArray())
                Assert.True(game.Transfers.NegotiateRenewal(manager, p, 1, p.MonthlySalary, false, true)?.Outcome.Stays);
        game.Seasons.ReturnToFirstActiveManager(); // neue Namen im Pool nach den Verhandlungen (Datei 0x56470)
        return game;
    }

    private static Club ClubOf(GameState game, int manager) => game.Clubs[game.Managers[manager].ClubIndex];

    /// <summary>
    /// Spieler, die nach dem Import als Sportinvalide aus einem Managerkader gegangen sind. [ORIGINAL] Verletzung außerhalb des
    /// Spiels (Tagesablauf 0x07169, Datei 0x07462–0x07548) ist ein Zufallsereignis; in der Aufnahme kam keins vor. Das Remake zieht
    /// mit der festen Uhr des Imports einen anderen Strom als die Aufnahme (deren Uhr ist unbekannt) und kann eins treffen; der
    /// Platz des Abgangs wird dann frei (Neuanlage im selben Poolplatz, Datei 0x27947).
    /// </summary>
    private static int SportInvalids(GameState game, int manager) => SportInvalidSlots(game, manager).Count;

    /// <summary>Poolplätze der Sportinvaliden aus <see cref="SportInvalids"/> (Platz aus dem Import von FILE77).</summary>
    private static List<int> SportInvalidSlots(GameState game, int manager)
    {
        var imported = OriginalImport.TryImport(File77(), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
        var slots = ClubOf(imported, manager).Players
            .ToDictionary(p => p.Id, p => imported.Transfers.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, p)).Index);
        return game.Transfers.RetiredPlayers.Where(p => p.InjuredGames == PlayerInjuries.Permanent && slots.ContainsKey(p.Id))
            .Select(p => slots[p.Id]).ToList();
    }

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
        Assert.Contains(game.Transfers.TransferMarket.Listings, l => l.Player.Name == "BURKHARD" && l.From == ClubOf(game, 1));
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
        // Letzter Platz hinter ABSTREITER; seit N2 wie FILE78 Platz 21.
        Assert.Same(loth, lender.Players[^1]);
        Assert.Equal(21 - SportInvalids(game, 0), lender.Players.IndexOf(loth));
        Assert.True(lender.Players.IndexOf(Named(lender, "ABSTREITER")) < lender.Players.IndexOf(loth));
        Assert.Equal((25, 1, 8174), (loth.Age, loth.ContractYears, loth.MonthlySalary));
        var slot = game.Transfers.TransferMarket.Pool.Single(s => ReferenceEquals(s.Player, loth));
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
        Assert.Equal(5, game.Transfers.TransferMarket.Listings.Count);
        Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => l.Player == burkhard);
        Assert.Equal([2599, 11040, 5828, 2898], new[] { "R.KRUEGER", "CURTH", "A.SCHNEIDER", "ZEMLICKA" }.Select(n => Named(club, n).MonthlySalary));
        // Pool wie FILE78: 22 + 28 vergeben, 5 Markt, 144 frei.
        var owners = game.Transfers.TransferMarket.Pool.GroupBy(s => s.Owner).ToDictionary(g => g.Key, g => g.Count());
        var invalids = SportInvalids(game, 0) + SportInvalids(game, 1);
        Assert.Equal((50 - invalids, 5, 144 + invalids),
            (owners[PoolOwner.Taken], owners[PoolOwner.Market], owners[PoolOwner.Free]));
    }

    /// <summary>
    /// N2: [ORIGINAL] Ein Kadersatz hat 30 × 0x34 Byte, belegt und gelesen werden nur 29 Plätze (Grenze 0x1D von 0x42CB1; Suche über
    /// <c>+0x0F</c> ≠ 0, Datei 0x42D6E–0x42DA1). FILE77 Satz 0 hat auf Platz 29 nur <c>+0x0A</c> = 1 (Poolindex 0): kein Spieler.
    /// Dump FILE77: EV LANDSHUT 21 Poolspieler (LOTH an Augsburg geliehen); FILE78 nach dem Wechsel 22 Zeilen (<c>file78_21</c>).
    /// </summary>
    [GameDataFact]
    public void N2_Import_ReadsOnly29SquadSlots_LikeFile77()
    {
        var game = OriginalImport.TryImport(File77(), ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
        var club = ClubOf(game, 0);
        Assert.DoesNotContain(game.Squads.AllPlayers, p => p.Name.Length == 0);
        Assert.Equal(21, club.Players.Count);
        Assert.Equal(22, game.Finances.OwnedPlayers(game.Managers[0]));

        var changed = SeasonChangeAcceptingAll();
        Assert.Equal(22 - SportInvalids(changed, 0), ClubOf(changed, 0).Players.Count);
        Assert.DoesNotContain(changed.Squads.AllPlayers, p => p.Name.Length == 0);
    }

    /// <summary>
    /// N1: [ORIGINAL] Das Umbenennen 0x5ACA0 kopiert 0x14 Byte des Datenbanksatzes (19 Name, 1 Ausländerkennung) an den Poolplatz
    /// (Datei 0x5AE29–0x5AE40, 0x5AED6–0x5AEFC); Byte 18 ist bei allen Datenbankspielern 0, also Talent <c>+0x12</c> = 0. FILE78: alle
    /// 144 freien Plätze Talent 0 (Dump <c>r22s2_pool.py</c>).
    /// </summary>
    [GameDataFact]
    public void N1_SeasonChange_FreeSlotsHaveTalentZero_LikeFile78()
    {
        var before = PlayToSeasonOver();
        Assert.Contains(before.Transfers.TransferMarket.Pool, s => s.Owner == PoolOwner.Free && s.Player.Talent != 0);
        var game = SeasonChangeAcceptingAll();
        var free = game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).ToList();
        var invalidSlots = SportInvalidSlots(game, 0).Concat(SportInvalidSlots(game, 1)).ToHashSet();
        Assert.Equal(144 + invalidSlots.Count, free.Count);
        // Der Platz eines Sportinvaliden ist in der Aufnahme nicht vorgekommen (Neuanlage am Managerverein, nicht umbenannt).
        Assert.All(free.Where(s => !invalidSlots.Contains(s.Index)), s => Assert.Equal(0, s.Player.Talent));
        // Marktplätze (Besitzer 4) werden nicht umbenannt und behalten ihr Talent: FILE78 Platz 86 Talent 9 wie in FILE77.
        Assert.Equal((PoolOwner.Market, 9), (game.Transfers.TransferMarket.Pool[85].Owner, game.Transfers.TransferMarket.Pool[85].Player.Talent));
    }

    /// <summary>
    /// Talent 0 auch an Plätzen, die das Remake nicht umbenennt. [ORIGINAL]
    /// 0x5ACA0 bearbeitet jeden freien Platz ohne Manager (Datei 0x5AD22–0x5AD6E) und kopiert den Datenbanksatz immer ganz
    /// (Datei 0x5AED6–0x5AEFC), also Talent 0 – auch wenn das Remake den Spieler behält ([APPROX], A217/A861: Spieler mit Laufbahn,
    /// Alter ab <see cref="SquadRules.CareerEndMin"/> nie im Tausch). Probe: alle freien Ligaplätze bekommen Alter 36 (nach dem
    /// Altern 37, ohne Neuanlage) und Talent 5; nach dem Saisonwechsel müssen die Plätze, an denen noch derselbe Spieler steht
    /// (kein neuer Name, im Lauf mit FILE77 6 Plätze), Talent 0 haben. Die Spiele werden mit der neuen Saison zurückgesetzt und
    /// taugen nicht als Sperre gegen das Umbenennen. Mutation „Talent = 0 nur nach Rename/Exchange“ macht den Test rot.
    /// </summary>
    [GameDataFact]
    public void N1_SeasonChange_FreeSlotsWithoutNewName_HaveTalentZero()
    {
        var game = PlayToSeasonOver();
        var layout = game.Transfers.TransferMarket.PoolLayout;
        var kept = game.Transfers.TransferMarket.Pool
            .Where(s => s.Index < layout.NationalNaming.Start && s.Owner == PoolOwner.Free && !game.Managers.Any(m => m.ClubIndex == s.Club))
            .ToList();
        Assert.True(kept.Count > 100, $"zu wenige freie Ligaplätze: {kept.Count}");
        var players = kept.ToDictionary(s => s.Index, s => s.Player);
        foreach (var s in kept)
            (s.Player.Age, s.Player.Talent) = (SquadRules.CareerEndMin - 1, 5);

        game.Seasons.StartNextSeasonWithRenewals();
        foreach (var manager in game.Managers)
            foreach (var p in game.Transfers.PendingRenewals(manager).ToArray())
                Assert.True(game.Transfers.NegotiateRenewal(manager, p, 1, p.MonthlySalary, false, true)?.Outcome.Stays);
        game.Seasons.ReturnToFirstActiveManager();

        var stayed = game.Transfers.TransferMarket.Pool.Where(s => players.TryGetValue(s.Index, out var p) && ReferenceEquals(p, s.Player)).ToList();
        Assert.True(stayed.Count > 0, "kein Platz ohne neuen Spieler");
        Assert.All(stayed, s => Assert.Equal(0, s.Player.Talent));
    }

    /// <summary>
    /// N1 beim Spielstart: [ORIGINAL] 0x2A0B5 ruft 0x5ACA0 nur mit Art 0 (Nationalspieler, Datei 0x2A0B5); FILE01, FILE09, FILE12,
    /// FILE75: Plätze 179–199 Talent 0, die Ligaplätze random(0, 9) aus dem Poolaufbau (Datei 0x5B2E8).
    /// </summary>
    [GameDataFact]
    public void N1_NewGame_NationalSlotsHaveTalentZero()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5);
        var layout = game.Transfers.TransferMarket.PoolLayout;
        var nationals = game.Transfers.TransferMarket.Pool.Where(s => s.Index >= layout.NationalNaming.Start).ToList();
        Assert.Equal(21, nationals.Count);
        Assert.All(nationals, s => Assert.Equal(0, s.Player.Talent));
        Assert.Contains(game.Transfers.TransferMarket.Pool, s => s.Index < layout.NationalNaming.Start && s.Player.Talent != 0);
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel ab FILE77, passiv und aktiv): Nach jedem Wechsel haben alle freien Poolplätze
    /// Talent 0 (N1), kein Spieler ist namenlos und kein Managerkader hat mehr als 29 Spieler (N2); der Export ins Original und
    /// der Reimport behalten Kadergröße und Namen. Aktiv kauft Manager 0 ab der zweiten Saison je
    /// Saison einen Poolspieler aus einem umbenannten Platz vom Markt; er hat Talent 0 (Marktplätze bleiben über den Wechsel stehen und behalten ihr
    /// Talent: FILE77 → FILE78 Plätze 70, 73, 80, 86, 143 Besitzer 4 → 4, Talent unverändert).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_PoolTalentAndSquadSlots(bool active)
    {
        var game = PlayToSeasonOver();
        var manager = game.Managers[0];
        var bought = new List<(int Change, Player Player)>();
        var freeAfterChange = new HashSet<int>();
        for (var change = 0; change < 4; change++)
        {
            if (change > 0)
            {
                for (var day = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; day++)
                {
                    Assert.True(day < 3000, "Saisonende nicht erreicht");
                    SquadKeeper.KeepSquads(game);
                    if (active && game.Seasons.Phase == SeasonPhase.Running && bought.All(b => b.Change != change)
                        && ClubOf(game, 0).Players.Count < TransferMarket.MaxSquad
                        && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.FromPool && !l.IsFreeAgent
                            && freeAfterChange.Contains(game.Transfers.TransferMarket.Pool.Single(x => x.Player == l.Player).Index)) is { } listing)
                    {
                        // Nur ein Spieler aus einem beim letzten Wechsel umbenannten Platz (der Listenwechsel zieht aus den freien).
                        manager.SetMoney(Math.Max(manager.Money, 10_000_000));
                        if (game.Transfers.TransferMarket.Buy(game, manager, listing, listing.Price * 2, loan: false) == TransferResult.Accepted)
                            bought.Add((change, listing.Player));
                    }
                    game.Continue();
                    game.OnMainMenu(game.ActiveManager, isReturn: false);
                }
            }
            game.Seasons.StartNextSeasonWithRenewals();
            foreach (var m in game.Managers)
                foreach (var p in game.Transfers.PendingRenewals(m).ToArray())
                    game.Transfers.NegotiateRenewal(m, p, 1, p.MonthlySalary, false, true);
            game.Seasons.ReturnToFirstActiveManager();

            // A1050: Ein Platz, dessen Spieler im Managerkader die Laufbahn beendet (Ruhestand bei
            // Vertragsende, Sportinvalide), wird mit Besitzer 6 neu angelegt und behält Talent und Verein (Datei 0x27942–0x279D6, A631);
            // 0x5ACA0 benennt nur Plätze um, deren Verein (+0x1D) kein Managerverein ist (TransferMarket.Rename). Rückschaltprobe:
            // der alte Code ist mit diesem Test grün; neuer Code ohne den Filter → rot (Platz 100, Verein 12).
            Assert.All(game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free && !game.Seasons.IsClubManaged(s.Club)),
                s => Assert.Equal(0, s.Player.Talent));
            freeAfterChange = game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).Select(s => s.Index).ToHashSet();
            Assert.DoesNotContain(game.Squads.AllPlayers, p => p.Name.Length == 0);
            Assert.All(game.Managers, m => Assert.InRange(game.Clubs[m.ClubIndex].Players.Count, 1, TransferMarket.MaxSquad));
            Assert.Empty(game.Squads.ValidatePlayerIdentity());

            var reimported = OriginalImport.TryImport(OriginalExport.Export(game, OriginalExportTests.RawDatabase()),
                ClubDatabase.Load(TestGameData.Load()), 1993).Game!;
            foreach (var m in game.Managers)
                Assert.Equal(game.Clubs[m.ClubIndex].Players.Select(p => p.Name),
                    reimported.Clubs[m.ClubIndex].Players.Select(p => p.Name));
        }
        if (active)
        {
            Assert.True(bought.Count >= 2, $"nur {bought.Count} Käufe");
            Assert.All(bought, b => Assert.Equal(0, b.Player.Talent));
        }
    }
}
