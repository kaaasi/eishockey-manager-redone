using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Verfall offener Verlängerungsoptionen am Zugende (em.exe Datei 0x45996–0x45A4F): Restlaufzeit 0 und Option ≠ 0 löscht den Vertrag, nur
/// beim Manager am Zug und erst, wenn er das Hauptmenü mit „weiter“ verlässt.
/// </summary>
public class OptionsverfallTests
{
    private static GameState Create(int managers)
    {
        var setup = new GameSetup();
        for (var i = 0; i < managers; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = 2 + 12 * i });
        return NewGame.Create(TestGames.CreateDatabase(), setup, 5);
    }

    private static SponsorContract Add(GameState game, Manager manager, AdSlotKind kind, int months, int option, int sponsor = 1, bool cancellable = false,
        int[]? boards = null)
    {
        var contract = new SponsorContract
        {
            Kind = kind, Sponsor = sponsor, Boards = boards ?? [], MonthlyAmount = 7_000, MonthsLeft = months, OptionMonths = option,
            Cancellable = cancellable,
        };
        game.Finances.Ads(manager).WritableContracts.Add(contract);
        return contract;
    }

    /// <summary>Alle elf Flächen (0x45A46): Was abgelaufen ist und eine Option hat, verfällt, auch „Kündbar.“; der Rest bleibt.</summary>
    [Fact]
    public void Zugende_LoeschtNurAbgelaufeneMitOption()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var expired = new[]
        {
            Add(game, me, AdSlotKind.Bande, 0, 12, boards: [2, 5]), Add(game, me, AdSlotKind.Trikot, 0, 24),
            Add(game, me, AdSlotKind.Eisflaeche2, 0, 12, cancellable: true),
        };
        var running = new[]
        {
            Add(game, me, AdSlotKind.Bande, 3, 12, 2, boards: [6]), Add(game, me, AdSlotKind.Fernsehen, 1, 0), Add(game, me, AdSlotKind.Eisflaeche, 5, 0),
        };
        Assert.Equal(expired, game.Finances.OptionsLapsingThisTurn());
        using (var draws = Draws.Record())
        {
            game.Finances.LapseOptions();
            Assert.Empty(draws.Entries);
        }
        Assert.Equal(running, game.Finances.Ads(me).Contracts);
        Assert.Empty(game.Finances.OptionsLapsingThisTurn());
    }

    /// <summary>Hot-Seat: Beim Abgeben des Zugs verfallen nur die Verträge des Managers am Zug (DGROUP 0xA70E, Datei 0x459B3).</summary>
    [Fact]
    public void MehrereManager_JederNurAmEndeSeinesZugs()
    {
        var game = Create(managers: 2);
        var (first, second) = (game.Managers[0], game.Managers[1]);
        Add(game, first, AdSlotKind.Trikot, 0, 12);
        var other = Add(game, second, AdSlotKind.Trikot, 0, 12);
        Assert.Same(first, game.ActiveManager);
        game.Continue();
        Assert.Same(second, game.ActiveManager);
        Assert.Empty(game.Finances.Ads(first).Contracts);
        Assert.Equal([other], game.Finances.OptionsLapsingThisTurn());
        Assert.Equal([other], game.Finances.Ads(second).Contracts);
        game.Continue();
        Assert.Empty(game.Finances.Ads(second).Contracts);
    }

    /// <summary>Aufbau des Menüs und Rückkehr aus einem Bildschirm (0x4596C → 0x44FBD) lassen den Vertrag stehen; wer verhandelt hat, behält ihn.</summary>
    [Fact]
    public void Rueckkehr_LaesstStehen_VerhandelterVertragBleibt()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var tv = Add(game, me, AdSlotKind.Fernsehen, 0, 12);
        Add(game, me, AdSlotKind.Trikot, 0, 12);
        game.OnMainMenu(me, isReturn: false);
        game.OnMainMenu(me, isReturn: true);
        Assert.Equal(2, game.Finances.Ads(me).Contracts.Count);
        Assert.Equal(RenewalOutcome.Question, game.Finances.OpenRenewal(me, tv));
        Assert.True(game.Finances.AnswerRenewal(me, tv, yes: true));
        game.Continue();
        Assert.Equal([tv], game.Finances.Ads(me).Contracts);
    }

    /// <summary>
    /// Reihenfolge über die Zeitleiste: Bis zum Monatsersten zahlt der Vertrag, dann meldet sich der Partner vor dem Menü, der Vertrag steht noch
    /// einen Zug und bringt danach keine Einnahme mehr.
    /// </summary>
    [Fact]
    public void Monatswechsel_EinZugZumVerhandeln_DanachKeineEinnahme()
    {
        var game = TestGames.Create(3);
        var me = game.ActiveManager;
        var tv = Add(game, me, AdSlotKind.Fernsehen, 1, 12);
        long Sponsors() => game.Finance(me).Book.CurrentThirds(FinanceCategory.Sponsoren);
        var start = Sponsors();
        Assert.True(TestSeason.RunUntil(game, () => tv.MonthsLeft == 0, 40));
        // Die Grundeinnahme wandert mit den Teamwerten um wenige DM, der Vertrag bringt 7.000 DM.
        long Contract(long since) => FinanceRules.ToMarks(Sponsors() - since - game.Finances.MonthlyBaseIncomeThirds(me));
        Assert.InRange(Contract(start), 6_000, 8_000); // 30. September
        Assert.Contains(game.Finances.Inbox(me), m => m.Lines.Contains("bittet Sie an den Verhandlungstisch."));
        Assert.Equal([tv], game.Finances.OptionsLapsingThisTurn());

        game.Continue();
        Assert.Empty(game.Finances.Ads(me).Contracts);
        var october = Sponsors();
        Assert.True(TestSeason.RunUntil(game, () => Sponsors() != october, 40));
        Assert.InRange(Contract(october), -1_000, 1_000);
    }

    /// <summary>Im Zug des Bundestrainers verfällt nichts (Manager am Zug 5, Datei 0x459A5).</summary>
    [Fact]
    public void ZugDesBundestrainers_LaesstVertraegeStehen()
    {
        var game = GameModeTests.Create(11, flag: false, globe: true, 5);
        var contract = Add(game, game.ActiveManager, AdSlotKind.Trikot, 0, 12);
        Assert.Empty(game.Finances.OptionsLapsingThisTurn());
        game.Finances.LapseOptions();
        Assert.Equal([contract], game.Finances.Ads(game.ActiveManager).Contracts);
    }

    /// <summary>
    /// Modus „beide Wettbewerbe“: An WM-Tagen folgt nach den Vereinsmanagern der Zug des Bundestrainers (Datei 0x55587–0x555D6, Manager am Zug
    /// 5). Dort bleibt ein abgelaufener Optionsvertrag des ernannten Managers stehen (0x459A5), erst am Ende seines Vereinszugs verfällt er.
    /// </summary>
    [Fact]
    public void ZugDesBundestrainers_BeideWettbewerbe_VerfallErstImVereinszug()
    {
        var game = GameModeTests.Create(1, flag: true, globe: true, 2, 1);
        var (first, coach) = (game.Managers[0], game.Managers[1]);
        game.National.AppointNationalCoach(coach); // unabhängig vom Tabellenplatz am 13. April
        for (var guard = 0; !game.National.NationalTurn; guard++)
        {
            Assert.True(guard < 1000, "Zug des Bundestrainers nicht erreicht");
            game.Continue();
        }
        Assert.False(game.National.WorldOnly);
        Assert.Same(coach, game.ActiveManager);
        game.National.AutoNominate();
        var others = Add(game, first, AdSlotKind.Trikot, 0, 12);
        var own = Add(game, coach, AdSlotKind.Trikot, 0, 12);

        Assert.Empty(game.Finances.OptionsLapsingThisTurn());
        game.Continue();
        Assert.Equal([others], game.Finances.Ads(first).Contracts);
        Assert.Equal([own], game.Finances.Ads(coach).Contracts);

        Assert.False(game.National.NationalTurn);
        Assert.Same(first, game.ActiveManager);
        game.Continue();
        Assert.Empty(game.Finances.Ads(first).Contracts);
        Assert.Same(coach, game.ActiveManager);
        Assert.Equal([own], game.Finances.OptionsLapsingThisTurn());
        game.Continue();
        Assert.Empty(game.Finances.Ads(coach).Contracts);
    }

    /// <summary>Ein Stand mit längst abgelaufenem Optionsvertrag lädt mit Vertrag; er verfällt am ersten Zugende.</summary>
    [Fact]
    public void AlterStand_VerfaelltAmErstenZugende()
    {
        var game = TestGames.Create(3);
        Add(game, game.ActiveManager, AdSlotKind.Bande, 0, 24, boards: [0, 3]);
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        var again = loaded.Game!;
        Assert.Equal([0, 3], Assert.Single(again.Finances.OptionsLapsingThisTurn()).Boards);
        again.Continue();
        Assert.Empty(again.Finances.Ads(again.ActiveManager).Contracts);
    }

    /// <summary>
    /// Vier Saisonwechsel: Der aktive Manager nimmt laufend Angebote mit Option an und verhandelt nie. Kein abgelaufener Vertrag übersteht einen
    /// Zug, laufende bleiben; der passive hat nie einen Vertrag.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_KeinVertragUeberstehtSeinenZug(bool active)
    {
        var game = TestGames.Create(16);
        var me = game.ActiveManager;
        var ads = game.Finances.Ads(me);
        var due = new List<SponsorContract>();
        var lapsed = 0;
        RngTwinProbeTests.Run(game, active, g =>
        {
            Assert.DoesNotContain(ads.Contracts, due.Contains);
            lapsed += due.Count;
            due = [.. g.Finances.OptionsLapsingThisTurn()];
            Assert.All(ads.Contracts, c => Assert.True(c.MonthsLeft > 0 || due.Contains(c)));
            if (!active || ads.ContractAt(new AdSlot(AdSlotKind.Trikot)) is not null)
                return;
            ads.Offers[AdSlotKind.Trikot] = new() { [4] = new SponsorOffer(AdSlotKind.Trikot, 4, 2, 1, 5_000, OptionMonths: 12, Rating: 50) };
            Assert.NotNull(g.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Trikot), 4));
        });
        Assert.Equal(active, lapsed >= 4);
        if (!active)
            Assert.Empty(ads.Contracts);
    }
}
