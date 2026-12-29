using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Kaderlebenslauf: Vertragsende ohne Vorwarnung und Kader-KI der Computervereine.
/// </summary>
public class SquadLifecycleTests
{
    private static Club OwnClub(GameState game) => game.Clubs[game.Managers[0].ClubIndex];

    /// <summary>Spielt bis zum Saisonende; <paramref name="eachStep"/> läuft nach jedem Weiter-Schritt.</summary>
    internal static void PlaySeason(GameState game, Action? eachStep = null)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 1000, "Saisonende nicht erreicht");
            foreach (var manager in game.Managers)
                manager.SetMoney(10_000_000); // keine Entlassung im Testlauf
            game.Continue();
            eachStep?.Invoke();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    /// <summary>
    /// Vertragsmeldungen der Saison. Ohne „… ist Sportinvalide. Er verläßt Ihre Mannschaft endgültig.“: Die Meldung kommt aus der
    /// Poolschleife am 29. April (Datei 0x278AB–0x279D6), hat mit dem Vertrag nichts zu tun und steht am Bildschirm „Saisonende“ schon da.
    /// </summary>
    private static Message[] ContractMessages(GameState game, Player p) => game.Finances.Inbox(game.Managers[0])
        .Where(m => m.Season == game.Season && m.Lines.Count > 0 && m.Lines[0].StartsWith(p.Name + " ", StringComparison.Ordinal)
                    && !m.Lines[0].StartsWith(p.Name + " ist Sportinvalide", StringComparison.Ordinal))
        .ToArray();

    // ---- -------------------------------------------------------------------------------------

    /// <summary>
    /// Vorher verlor ein passiver Manager zu Beginn der dritten Saison alle Spieler, ohne dass irgendeine
    /// Nachricht im Posteingang stand. (Tagesablauf 0x07169): Ein Teil der Spieler im letzten
    /// Vertragsjahr meldet sich mit einem Angebot oder der Ruhestandsmeldung (höchstens einmal, ohne Frist); wer sich nicht
    /// meldet, kommt in die Verhandlung am Saisonende (0x27D05) – gewarnt wird also jeder.
    /// </summary>
    [Fact]
    public void R211_PassiveManager_IsWarnedOnceForEveryExpiringPlayer_BeforeTheDeadline()
    {
        var game = TestGames.Create();
        PlaySeason(game);
        game.Seasons.StartNextSeason();
        var expiring = OwnClub(game).Players.Where(p => p.ContractYears == 1 && !p.OnLoan).ToArray();
        Assert.Equal(OwnClub(game).Players.Count, expiring.Length); // alle Startverträge laufen jetzt aus

        // Gezählt wird jeder Spieler, der in der Saison eine Meldung hatte.
        // Am Saisonende allein zu zählen hing am Zufall: Offene Angebote verfallen je Tag mit random(0, 5) = 0 (Datei 0x0767A),
        // und mit dem Tageslauf des Hauptwegs am 14. April waren in dieser Saat beide letzten Angebote bis zum Saisonende verfallen.
        var everAnnounced = new HashSet<Player>();
        PlaySeason(game, () => everAnnounced.UnionWith(expiring.Where(p => ContractMessages(game, p).Length > 0)));

        foreach (var p in expiring)
        {
            var messages = ContractMessages(game, p);
            Assert.InRange(messages.Length, 0, 6); // Angebote verfallen und kommen neu
            if (messages.Length == 0)
            {
                Assert.Equal(ContractNotice.None, p.Notice);
                continue;
            }
            Assert.Contains(p, everAnnounced);
            var text = string.Join(" ", messages[0].Lines);
            Assert.True(text.Contains("bietet Ihnen an, von 1 auf") && text.EndsWith("Jahre zu verlängern.")
                || text.EndsWith("kündigt an, daß er seinen Vertrag nicht mehr verlängern wird."), text);
            // Ein Angebot kann inzwischen verfallen sein: dann steht keine Ankündigung mehr am Spieler.
            if (!text.Contains("bietet Ihnen an"))
                Assert.NotEqual(ContractNotice.None, p.Notice);
        }
        Assert.InRange(everAnnounced.Count, 1, expiring.Length - 1);
        game.Seasons.StartNextSeasonWithRenewals();
        Assert.All(expiring.Where(p => p.Notice == ContractNotice.None && OwnClub(game).Players.Contains(p)),
            p => Assert.True(TransferModule.IsRenewalPending(p), p.Name));
    }

    /// <summary>Nach dem Angebot lässt sich der Vertrag verlängern; der Spieler bleibt über den Saisonwechsel.</summary>
    [Fact]
    public void R211_OfferedPlayer_CanBeExtended_AndStaysAfterSeasonChange()
    {
        var game = TestGames.Create(1); // Saat 1: ein Verlängerungsangebot liegt vor; die Probe hängt an der Saat
        PlaySeason(game);
        game.Seasons.StartNextSeason();
        var extended = new Dictionary<Player, int>();
        PlaySeason(game, () =>
        {
            foreach (var p in OwnClub(game).Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1))
            {
                var years = p.NoticeYears; // „Mach' ich!“ ohne Eingaben nimmt das Angebot an und verbraucht es
                Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, game.Managers[0], p, 0, 0, false, demandFilled: false));
                Assert.Equal(years, p.ContractYears);
                extended[p] = years;
            }
        });
        Assert.NotEmpty(extended);
        var leaving = OwnClub(game).Players.Where(p => p.ContractYears == 0).ToArray(); // am 29. April heruntergezählt (Datei 0x27500)

        game.Seasons.StartNextSeason();

        foreach (var (p, years) in extended)
        {
            Assert.Contains(p, OwnClub(game).Players);
            Assert.Equal(years - 1, p.ContractYears);
        }
        foreach (var p in leaving)
            Assert.DoesNotContain(p, OwnClub(game).Players);
        Assert.All(OwnClub(game).Players, p => Assert.Equal(ContractNotice.None, p.Notice));
    }

    /// <summary>Wer abgesagt hat oder aufhört, ist nicht verhandlungsbereit (Meldungen aus em.exe).</summary>
    [Fact]
    public void R211_RefusingOrRetiringPlayer_CannotBeExtended()
    {
        var game = TestGames.Create();
        var p = new Player { Name = "HUBER", Role = PlayerRole.Forward }
            .With(condition: 40, technique: 40, form: 40, contractYears: 1, monthlySalary: 900);
        game.Clubs[game.ActiveManager.ClubIndex].WritablePlayers.Add(p);
        p.SetNotice(ContractNotice.Refused);
        Assert.Equal(NegotiationResult.NotWilling, Contracts.Negotiate(game, game.ActiveManager, p, 3, 99_999, false, false));
        Assert.Equal(["HUBER", "ist im Moment", "nicht verhandlungs-", "bereit."], Contracts.Message(NegotiationResult.NotWilling, p));
        p.SetNotice(ContractNotice.Retiring);
        Assert.Equal(NegotiationResult.Retiring, Contracts.Negotiate(game, game.ActiveManager, p, 3, 99_999, false, false));
        Assert.Equal(["HUBER", "wird sich mit", "Ablauf des Vertrages", "zur Ruhe setzen."], Contracts.Message(NegotiationResult.Retiring, p));
        Assert.Equal(1, p.ContractYears);
        Assert.Equal(900, p.MonthlySalary);
    }

    // ---- und Mehrsaisonprobe ----------------------------------------------------------------

    /// <summary>Mindestbesetzung eines Computerkaders (wie beim Spielstart): Torhüter, Verteidiger, Stürmer.</summary>
    private static readonly (PlayerRole Role, int Minimum)[] Minimum =
        [(PlayerRole.Goalkeeper, 2), (PlayerRole.Defender, 8), (PlayerRole.Forward, 10)];

    /// <summary>
    /// Mehrsaisonprobe (Pflicht): sechs Saisonwechsel, passiver und aktiver Manager.
    /// Vorher: Computerkader blieben mit denselben Spielern bestehen und alterten unbegrenzt (keine Talente, kein
    /// Ruhestand, Verlängerung immer – [APPROX]-Überbrückung aus Welle B).
    /// </summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 3)]
    [InlineData(false, 11)]
    [InlineData(true, 11)]
    public void MultiSeason_SixChanges_ComputerSquadsStayPlayable(bool active, int seed) =>
        RunProbe(TestGames.Create(seed), active, changes: 6);

    /// <summary>Dieselbe Probe mit der Originaldatenbank (Verein 42).</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_SixChanges_OriginalDatabase(bool active)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 42 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 3);
        RunProbe(game, active, changes: 6);
    }

    internal static void RunProbe(GameState game, bool active, int changes)
    {
        var managed = game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var computer = game.Clubs.Where(c => c.Players.Count > 0 && !managed.Contains(c.Index)).ToArray();
        var known = new HashSet<Player>(AllPlayers(game));
        var startPlayers = known.ToArray();
        var managerPlayers = OwnClub(game).Players.ToArray();

        for (var change = 1; change <= changes; change++)
        {
            PlaySeason(game, active ? () => ExtendOffers(game) : null);
            var expiring = OwnClub(game).Players.Where(p => p.ContractYears == 0 && !p.OnLoan).ToArray(); // am 29. April heruntergezählt
            // (0x07169): höchstens eine Ankündigung, ohne Frist; die übrigen gehen in die Verhandlung
            // am Saisonende (0x27D05).
            // U4 (0x0767A): Ein Angebot verfällt und kann neu kommen – mehrere Angebote sind möglich, die Ruhestandsmeldung
            // aber höchstens einmal.
            foreach (var p in expiring)
                Assert.True(ContractMessages(game, p).Count(m => !string.Join(" ", m.Lines).Contains("bietet Ihnen an", StringComparison.Ordinal)) <= 1,
                    $"Saison {game.Season}: mehrere Ankündigungen für {p.Name}");

            var expiringManaged = game.Managers.SelectMany(m => game.Clubs[m.ClubIndex].Players)
                .Where(p => p.ContractYears <= 0 && p.Loan is null).ToHashSet();
            // Jeder freie Platz bekommt einen neuen Namen (Datei 0x5ACA0): Der bisherige Spieler entfällt, wenn ihn kein Computerkader
            // übernimmt; ein Kaderspieler, dessen Name in den Pool gezogen wird, steht dort als neuer Spieler (TransferMarket.SettleNames).
            var renamable = game.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).Select(s => s.Player).ToHashSet();
            var poolBefore = game.Transfers.TransferMarket.PoolPlayers.ToHashSet();
            var bearers = computer.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents).ToHashSet();
            var sizes = computer.Select(c => c.Players.Count).ToArray();
            game.Seasons.StartNextSeason();
            Assert.Equal(sizes, computer.Select(c => c.Players.Count)); // Umbenennen und Tausch lassen die Kadergrößen gleich

            // Kein Spieler verloren oder doppelt: Kader, Pool und Laufbahnende zusammen. geändert – wer einen
            // Managerkader bei Vertragsende verlässt, ist wie im Original ganz verloren (Datei 0x27DE3–0x27E9D); vorher vertragslos.
            var all = AllPlayers(game).ToArray();
            Assert.Equal(all.Length, all.Distinct().Count());
            var lost = known.Except(all).ToArray();
            // Ein Computerspieler oder Vertragsloser entfällt nur, wenn ein in diesem Wechsel neu benannter Platz seinen Namen trägt.
            var newPoolNames = game.Transfers.TransferMarket.PoolPlayers.Except(poolBefore).Select(p => p.Name).ToHashSet();
            Assert.All(lost, p => Assert.True(
                expiringManaged.Contains(p) || renamable.Contains(p) || bearers.Contains(p) && newPoolNames.Contains(p.Name),
                $"{p.Name} verloren"));
            known.ExceptWith(lost);
            known.UnionWith(all);

            foreach (var club in computer)
            {
                foreach (var (role, minimum) in Minimum)
                    Assert.True(club.Players.Count(p => p.Role == role) >= minimum,
                        $"Wechsel {change}: {club.Name} hat zu wenige {role}");
                Assert.InRange(club.Players.Count, 20, TransferMarket.MaxSquad + 3);
                foreach (var p in club.Players)
                    Assert.Empty(PlayerFactory.Validate(club, p));
            }
            // U5 (Datei 0x2787A): Laufbahnende bei Alter > random(37, 42) – bis 42 möglich, älter nie.
            Assert.All(computer.SelectMany(c => c.Players), p => Assert.InRange(p.Age, PlayerFactory.TalentMinAge, 42));
            // (0x0754D): Im Managerkader kündigen Feldspieler ab 36, Torhüter ab 42 (Technik über
            // Kondition später) den Ruhestand an und hören erst bei Vertragsende auf – ältere Spieler sind dort möglich.
            Assert.All(OwnClub(game).Players, p => Assert.InRange(p.Age, PlayerFactory.TalentMinAge, 45));
            Assert.InRange(game.Transfers.TransferMarket.FreeAgents.Count(), 0, TransferMarket.MaxFreeAgents);
            Assert.All(game.Transfers.TransferMarket.FreeAgents, p => Assert.Equal(0, p.ContractYears));
            Assert.All(game.Transfers.RetiredPlayers, p => Assert.DoesNotContain(p, game.Clubs.SelectMany(c => c.Players)));

            if (active)
                SignFreeAgents(game);
            else if (change >= 2)
                // passiv: alle Startverträge enden nach zwei Jahren (angekündigt); danach nur Junioren vom Saisonende (0x26F20).
                Assert.DoesNotContain(OwnClub(game).Players, managerPlayers.Contains);
        }

        // Plausible Altersverteilung nach sechs Wechseln.
        var ages = computer.SelectMany(c => c.Players).Select(p => p.Age).ToArray();
        Assert.InRange(ages.Average(), 23.0, 29.0);
        Assert.True(ages.Count(a => a <= 23) >= ages.Length / 10, "kaum junge Spieler");
        Assert.True(ages.Count(a => a >= 38) <= ages.Length / 10, "zu viele alte Spieler");
        foreach (var club in computer)
            Assert.InRange(club.Players.Average(p => p.Age), 21.0, 33.0); // Spieler bleiben bis 42
        Assert.NotEmpty(game.Transfers.RetiredPlayers);
        Assert.True(known.Count > startPlayers.Length, "keine Neuzugänge aus Talenten");
        Assert.Contains(startPlayers, p => p.Age >= 32 && game.Transfers.RetiredPlayers.Contains(p));
        if (active)
        {
            // Der Markt ist zum Saisonstart oft leer – U4 verwirft Angebote, U5 lässt
            // Spieler länger spielen, und der Listenwechsel kommt erst im Tagesablauf (0x54E65, je Tag mit Wahrscheinlichkeit
            // 1/(Managerzahl + 2)). Ein echter Spieler kauft in den ersten Tagen nach; die Probe tut es über die Zeitleiste.
            // Das Original verbietet einen kleinen Kader nicht (nur „Weniger als neun Spieler!“, 0x5447D), die Grenze 18 bleibt.
            for (var guard = 0; guard < 60 && OwnClub(game).Players.Count < 18 && game.Seasons.Phase == SeasonPhase.Running; guard++)
            {
                game.Managers[0].SetMoney(10_000_000);
                game.Continue();
                SignFreeAgents(game);
            }
            Assert.True(OwnClub(game).Players.Count >= 18, $"aktiver Manager hat nur {OwnClub(game).Players.Count} Spieler");
        }
        _ = managerPlayers;
    }

    // Auch der Spielerpool gehört dazu – beim Saisonwechsel tauscht er Spieler mit den Computerkadern.
    private static IEnumerable<Player> AllPlayers(GameState game) =>
        game.Clubs.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents).Concat(game.Transfers.RetiredPlayers)
            .Concat(game.Transfers.TransferMarket.PoolPlayers);

    /// <summary>Aktiver Manager: nimmt jedes Verlängerungsangebot zum bisherigen Gehalt an (anders als über „Mach' ich!“ ohne Eingaben
    /// geht es vor dem Saisonende nicht, Datei 0x4A704).</summary>
    internal static void ExtendOffers(GameState game)
    {
        foreach (var p in OwnClub(game).Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1))
            Assert.Equal(NegotiationResult.Accepted,
                Contracts.Negotiate(game, game.Managers[0], p, 0, 0, false, demandFilled: false));
    }

    /// <summary>Aktiver Manager: füllt den Kader zu Saisonbeginn mit ablösefreien Spielern auf 20 auf.</summary>
    internal static void SignFreeAgents(GameState game)
    {
        var manager = game.Managers[0];
        while (OwnClub(game).Players.Count < 20
               && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.IsFreeAgent) is { } listing)
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, 0, loan: false));
        // Vertragslose anderer Vereine stehen nicht mehr auf der Liste (0x494EF); der aktive Manager kauft dann
        // Poolspieler bis 30 Jahre (Poolspieler altern im Original ohne Laufbahnende, 0x274A7) über 130 % des Listenpreises
        // (immer angenommen, 0x4991D).
        while (OwnClub(game).Players.Count < 20
               && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.FromPool && l.Player.Age <= 30) is { } pool)
        {
            manager.SetMoney(Math.Max(manager.Money, pool.Price * 2));
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, pool, pool.Price * 135 / 100, loan: false));
            pool.Player.SetContractYears(2); // wie die Startverträge; die Ankündigungsprobe bleibt bei den übrigen Spielern
        }
        // Ob genug Poolspieler bis 30 auf der Liste stehen, hängt am Zufall des Listenwechsels; mit dem
        // geänderten Verlauf (Play-offs ohne Manager über den schnellen Weg) fehlten nach sechs Wechseln (Seed 3) Spieler.
        // Dann auch Poolspieler bis 32 kaufen (Altersgrenze 36 der Probe) – Vorbedingung ist ein voller Kader des aktiven Managers.
        while (OwnClub(game).Players.Count < 20
               && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.FromPool && l.Player.Age <= 32) is { } older)
        {
            manager.SetMoney(Math.Max(manager.Money, older.Price * 2));
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, older, older.Price * 135 / 100, loan: false));
            older.Player.SetContractYears(2);
        }
        // Poolspieler enden nun bei Alter > random(37, 42); fehlt auch dann ein Spieler bis 32, kommen ältere in Frage.
        while (OwnClub(game).Players.Count < 20
               && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.FromPool && l.Player.Age <= 42) is { } oldest)
        {
            manager.SetMoney(Math.Max(manager.Money, oldest.Price * 2));
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, oldest, oldest.Price * 135 / 100, loan: false));
            oldest.Player.SetContractYears(2);
        }
    }
}
