using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regressionstests zum Tagestakt des Hauptwegs: Verträge je Manager, Sommerpause, Takt vor dem Halt, Liste über den
/// Saisonwechsel, entlassener Manager 0 und Tendenz je Takt.
/// </summary>
/// <remarks>
/// [ORIGINAL] Selbst nachgelesen (<c>tools/reverse-engineering/disasm.py gamedata/em.exe …</c>): Hauptweg Datei 0x55204–0x552D3
/// (Tagesabschluss, Takt) vor den Zügen Datei 0x54D68–0x54EF4 und dem Menü 0x44E22; 0x07169 Datei 0x0718F–0x07C07 für jeden Platz
/// 0 … [0x386] − 1; Sommerpause Datei 0x56476–0x56598; Tendenz Datei 0x07B64–0x07BFC.
/// </remarks>
public class MainPathDayTests
{
    private static GameState TwoManagers(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 5 });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void TopUp(GameState game)
    {
        foreach (var m in game.Managers)
            m.SetMoney(Math.Max(m.Money, 100_000_000));
    }

    /// <summary>Alle Manager bestätigen, bis die Zeitleiste am nächsten Halt steht.</summary>
    private static void NextHalt(GameState game)
    {
        var day = game.CurrentDay;
        for (var guard = 0; guard < 10 && game.CurrentDay == day && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            game.Continue();
    }

    /// <summary>Takttage, deren Tageswechsel zwischen den Halten <paramref name="from"/> und <paramref name="to"/> lag.</summary>
    private static int Ticks(int from, int to) => Enumerable.Range(from + 1, Math.Max(0, to - from)).Count(GameState.IsDailyRunDay);

    private static void PlayToSeasonOver(GameState game, Action<GameState>? arrange = null)
    {
        using var before = arrange is null ? null : SeasonEndArrange.Before(arrange);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            TopUp(game);
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    private static GameState Import(string file, int seed = 4711) =>
        GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))),
            ClubDatabase.Load(TestGameData.Load()), seed);

    /// <summary>Gastronomie + 1 beauftragen, Bauzeit des Angebots fest (gewürfelt wären es weniger; das Projekt soll nicht fertig werden).</summary>
    private static void Order(GameState game, Manager me, int weeks)
    {
        var level = game.Finance(me).Stadium.Level(StadiumFeature.Gastronomie);
        var quote = game.Finances.QuoteConstruction(me, StadiumProject.Feature, StadiumFeature.Gastronomie, level + 1);
        Assert.NotNull(quote);
        Assert.True(game.Finances.AnswerConstruction(me, quote with { Weeks = weeks }, accept: true));
    }

    // ---- Verträge je Manager im Hauptweg --------------------------------------------------------------

    /// <summary>
    /// Die Verhandlungssperre +0x18 (Datei 0x076E5–0x076F6) zählt in 0x07169 nur für die Kaderplätze des
    /// Managers am Zug (Datei 0x07402), also je Takt genau um 1 – bei zwei Managern nicht doppelt. Regressionstest für die Mutation
    /// „<c>AnnounceContractEnds(day)</c> ohne Manager“ (diese Mutation färbt nur den Abdruck <c>Mode4Reference</c> rot).
    /// </summary>
    [Fact]
    public void MainPath_TwoManagers_NegotiationLockCountsOncePerTick()
    {
        var game = TwoManagers(5);
        var players = game.Managers.SelectMany(m => game.Clubs[m.ClubIndex].Players).ToList();
        foreach (var p in players)
            p.SetNegotiationLock(50);
        var excluded = new HashSet<Player>();
        while (game.CurrentDay < 45)
        {
            TopUp(game);
            NextHalt(game);
            excluded.UnionWith(players.Where(p => p.Notice != ContractNotice.None));
        }
        var ticks = Ticks(0, game.CurrentDay);
        Assert.InRange(ticks, 10, 14);
        var counted = players.Where(p => !excluded.Contains(p)).ToList();
        Assert.True(counted.Count > 30, $"nur {counted.Count} Spieler ohne Meldung");
        Assert.All(counted, p => Assert.Equal(50 - ticks, p.NegotiationLock));
    }

    // ---- Sommerpause ----------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Zähler der Sommerpause (Datei 0x26F55 setzt 233, Datei 0x564BC zählt auf 234, Schleife 0x564D2–0x56593 bis
    /// zum 9. September): 234 … 365 für den 1. Mai bis 9. September, davon 19 mit Zähler ≡ 0 (mod 7); es gibt keinen Zähler 233
    /// für den 30. April (<c>SummerBreakCountersTests</c>).
    /// </summary>
    [Fact]
    public void SummerBreak_CountersFromSeasonEndToNinthOfSeptember()
    {
        var counters = GameState.SummerBreakCounters().ToList();
        Assert.Equal(234, counters[0]);
        Assert.Equal(365, counters[^1]);
        Assert.Equal(132, counters.Count);
        Assert.Equal(19, counters.Count(c => c % 7 == 0));
        Assert.Equal((4, 29), (SeasonCalendar.LayoutDate(SeasonCalendar.SeasonEnd).Month, SeasonCalendar.LayoutDate(SeasonCalendar.SeasonEnd).Day));
    }

    /// <summary>
    /// Regressionstest (vorher rot: kein Stadionbau und keine Heilung zwischen Saisonende und neuer Saison). [ORIGINAL] Je
    /// Tag der Sommerpause mit Zähler ≡ 0 der Stadionbau 0x3D316 (Datei 0x5650D) und die Heilung 0x07C12 der Kaderplätze (Datei
    /// 0x5653C): 19 Wochen.
    /// </summary>
    [Fact]
    public void SummerBreak_AdvancesConstructionAndHealsSquad()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        PlayToSeasonOver(game);
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        TopUp(game);
        var stadium = game.Finance(me).Stadium;
        Order(game, me, 30);
        var weeks = stadium.WeeksLeft(StadiumProject.Feature, StadiumFeature.Gastronomie);
        Assert.True(weeks > 19, $"Bauzeit {weeks} Wochen");
        var injured = game.Clubs[me.ClubIndex].Players[^1];
        injured.SetInjuredGames(25);

        game.Seasons.StartNextSeason();

        Assert.Equal(weeks - 19, stadium.WeeksLeft(StadiumProject.Feature, StadiumFeature.Gastronomie));
        Assert.Equal(6, injured.InjuredGames);
    }

    /// <summary>
    /// Regressionstest (vorher rot: keine Buchung zwischen Saisonende und
    /// neuer Saison). [ORIGINAL] Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512), am Monatsletzten der Monatsabschluss
    /// 0x3F02C: 31. Mai, 30. Juni, 31. Juli, 31. August – viermal Gehälter, Unterhalt und Grundeinnahmen, gebucht in der neuen
    /// Saison (Datei 0x56476 zählt die Saison vor der Schleife weiter). Es gibt keinen 30. April – die Schleife beginnt mit
    /// Zähler 234 = 1. Mai (<see cref="GameState.SummerBreakCounters"/>).
    /// </summary>
    [Fact]
    public void SummerBreak_DayClose_FourMonthEndsBooked()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        PlayToSeasonOver(game);
        TopUp(game);

        game.Seasons.StartNextSeason();

        var club = game.Clubs[me.ClubIndex];
        var book = game.Finance(me).Book;
        Assert.Equal(-4 * FinanceRules.MonthlyWages(game, club), book.Current(FinanceCategory.Gehaelter));
        Assert.True(book.Current(FinanceCategory.Unterhalt) < 0);
        Assert.True(book.Current(FinanceCategory.Sponsoren) > 0);
        Assert.Equal(4, GameState.SummerBreakCounters().Select(c => SeasonCalendar.LayoutDate(c - 1))
            .Count(d => d.Day == DateTime.DaysInMonth(d.Year, d.Month)));
    }

    /// <summary>
    /// Am Original-Stand: FILE44 (14.04.1994, 18.027.183 DM) → FILE46 (10.09.1994, 15.887.669 DM), also −2.139.514 DM über
    /// Restsaison und Sommerpause. Der Import spielt die
    /// Ladeeigenheit des Markierungstags nach (GameState.LoadQuirk.cs), der Original-Lauf bucht deshalb auch im Remake den
    /// April-Abschluss des 25er-Kaders (<c>file46_2</c>, Test <c>File44_SeasonEndScreen_LoadQuirkBooksAprilMonthEnd_LikeFile46_2</c>).
    /// Abweichung vom Original: Saat 4711 −2.144.691 DM, 5.177 DM unter dem Original (Saat 1993: 2.997 DM); der April-Abschluss trifft das Original
    /// genau (<c>file46_2</c> zeigt das Konto vor der Prämie, siehe <c>SummerBreakCountersTests</c>), der Rest liegt in den
    /// Sommermonaten und der Ablöse KJELLBERG (Zufall). Kategoriesummen fehlen im HOK. Spanne: ±100.000 DM um den Originalwert.
    /// </summary>
    [GameDataFact]
    public void File44_ToNewSeason_AccountFollowsFile46()
    {
        var game = Import("FILE44.HOK");
        var me = game.Managers[0];
        var start = me.Money;
        Assert.Equal(18_027_183, start);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
        game.Seasons.StartNextSeason();
        var original = Import("FILE46.HOK").Managers[0].Money;
        Assert.Equal(15_887_669, original);
        Assert.Equal(-2_139_514, original - start);
        Assert.InRange(me.Money - start, original - start - 100_000, original - start + 100_000);
    }

    /// <summary>
    /// Am Original-Stand: FILE44 (14.04.1994, Zähler 217) → FILE44A (10.09.1994). Im Original vergehen bis zum ersten Tag
    /// der neuen Saison 21 Bauwochen: Takte 224 und 231 der Saison (der Takt 217 liegt vor dem Menü, in dem FILE44 gesichert ist)
    /// und 19 der Sommerpause; das Restaurant „ca. 23 Wochen“ steht dort bei 1 Woche. Regressionstest (vorher rot: 20 → 17, also
    /// drei Wochen).
    /// </summary>
    [GameDataFact]
    public void File44_GastronomyOrderedOnFourteenthOfApril_Loses21WeeksUntilNewSeason()
    {
        var game = Import("FILE44.HOK");
        Assert.Equal(216, game.CurrentDay);
        Assert.True(game.Seasons.DayOpened);
        var me = game.Managers[0];
        TopUp(game);
        var stadium = game.Finance(me).Stadium;
        Order(game, me, 30);
        var weeks = stadium.WeeksLeft(StadiumProject.Feature, StadiumFeature.Gastronomie);
        Assert.True(weeks > 21, $"Bauzeit {weeks} Wochen");

        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();

        Assert.Equal(weeks - 21, stadium.WeeksLeft(StadiumProject.Feature, StadiumFeature.Gastronomie));
    }

    // ---- Takt vor dem Halt ----------------------------------------------------------------------------

    /// <summary>
    /// Regressionstest (vorher rot: Takt und Tagesabschluss des Halttags erst nach dessen Menü). [ORIGINAL] Datei
    /// 0x55204–0x552D3 nach den Spielen des Vortags, vor dem Menü 0x44E22: Am Halt ist der Tageswechsel gerechnet (Training,
    /// Markt-Verfall, Tagesabschluss); geprüft auch an Halttagen, die selbst Takttage sind.
    /// </summary>
    [Fact]
    public void MainPath_TickOfHaltDay_RunsBeforeHalt()
    {
        var game = TestGames.Create(3);
        var tickHalts = 0;
        for (var guard = 0; game.CurrentDay < 100; guard++)
        {
            Assert.True(guard < 200, "Tag 100 nicht erreicht");
            TopUp(game);
            var listings = game.Transfers.TransferMarket.Listings.Where(l => l.Seller is null).ToList();
            foreach (var l in listings)
                l.Player.SetStrain(120);
            var players = game.Transfers.TransferMarket.Listings.Select(l => l.Player).ToList();
            var from = game.CurrentDay;
            NextHalt(game);
            var halt = game.CurrentDay;
            Assert.True(game.Seasons.DayOpened);
            Assert.Equal((game.Season, halt), game.Squads.TrainedUntil);
            Assert.Equal(halt, game.Finances.FinanceDay);
            if (!players.SequenceEqual(game.Transfers.TransferMarket.Listings.Select(l => l.Player)))
                continue;
            Assert.All(listings, l => Assert.Equal(Math.Max(120 - 10 * Ticks(from, halt), 50), l.Player.Strain));
            if (GameState.IsDailyRunDay(halt))
                tickHalts++;
        }
        Assert.True(tickHalts >= 3, $"nur {tickHalts} Halte an Takttagen");
    }

    /// <summary>
    /// Am Original-Stand: FILE24 (Tag 14, Zähler 15) → FILE25 (Tag 17, Zähler 18). Im Menü von FILE25 ist der Markt schon
    /// einmal verfallen (Takt 18 vor dem Menü): je Marktspieler Belastung − 10, Liste gleich. Regressionstest (vorher rot: kein
    /// Verfall zwischen den beiden Menüs).
    /// </summary>
    [GameDataFact]
    public void File24_ToMenuOfDay17_MarketDecayedOnceLikeFile25()
    {
        // A512: Saat 1 – mit 11 Würfen der Baufirmen je Manager und
        // Tag (Datei 0x3ED19–0x3ED48) trifft bei 4711 der Listenwechsel random(0, n + 2) = 0 (Datei 0x54E65) vor Tag 17 und ersetzt die
        // Markt-Plätze; das Original wechselte die Liste nicht (Saaten 1–6 ohne Wechsel). Die Probe hängt an der Saat.
        var game = Import("FILE24.HOK", 1);
        Assert.Equal(14, game.CurrentDay);
        var expected = Import("FILE25.HOK").Transfers.TransferMarket.Listings.Where(l => l.Seller is null)
            .ToDictionary(l => l.Player.Name, l => l.Player.Strain);
        var before = game.Transfers.TransferMarket.Listings.Where(l => l.Seller is null).ToDictionary(l => l.Player.Name, l => l.Player.Strain);
        Assert.Equal(expected.Keys.Order(), before.Keys.Order());
        Assert.All(before, e => Assert.Equal(e.Value > NationalModule.MarketDecayAbove ? e.Value - 10 : e.Value, expected[e.Key]));
        while (game.CurrentDay < 17)
        {
            TopUp(game);
            NextHalt(game);
        }
        Assert.Equal(17, game.CurrentDay);
        var now = game.Transfers.TransferMarket.Listings.Where(l => l.Seller is null).ToDictionary(l => l.Player.Name, l => l.Player.Strain);
        foreach (var (name, strain) in now.Where(e => before.ContainsKey(e.Key)))
            Assert.Equal(expected[name], strain);
        Assert.Contains(now.Keys, before.ContainsKey);
    }

    // ---- Liste über den Saisonwechsel -----------------------------------------------------------------

    /// <summary>
    /// Regressionstest (vorher rot: der Saisonwechsel würfelte eine neue Liste). [ORIGINAL] Der Saisonwechsel ruft 0x494EF
    /// nicht (Aufrufer nur Datei 0x43A9F und 0x54E7C): Die Markt-Plätze bleiben, ihre Spieler altern um ein Jahr.
    /// </summary>
    /// <remarks>
    /// Saatunabhängig wie <see cref="File44_SeasonChange_KeepsListLikeFile46"/> – geprüft
    /// wird der Saisonwechsel ohne Tag 0 (<see cref="SeasonModule.StartNextSeasonWithRenewals"/>); der Wurf des Listenwechsels an Tag 0
    /// (Datei 0x54E65) träfe bei Saat 5 (ebenso 6, 7, 10, 12) und gehört nicht zur Prüfung.
    /// </remarks>
    [Fact]
    public void SeasonChange_KeepsMarketList_PlayersAgeOneYear()
    {
        var game = TestGames.Create(5);
        List<(Player Player, int Age, long Price)> market = [];
        PlayToSeasonOver(game, g =>
            market = g.Transfers.TransferMarket.Listings.Where(l => l.FromPool).Select(l => (l.Player, l.Player.Age, l.Price)).ToList());
        Assert.NotEmpty(market);

        game.Seasons.StartNextSeasonWithRenewals();

        var listed = game.Transfers.TransferMarket.Listings.Where(l => l.FromPool).ToList();
        Assert.Equal(market.Select(m => m.Player), listed.Select(l => l.Player));
        Assert.Equal(market.Select(m => m.Age + 1), listed.Select(l => l.Player.Age));
        Assert.Equal(market.Select(m => m.Price), listed.Select(l => l.Price));
    }

    /// <summary>
    /// Am Original-Stand: FILE44 (14.04.1994) → FILE46 (10.09.1994). Liste gleich bis auf den eigenen HOHENADL, der in den
    /// Kader zurückkehrt; die WM-Schleife wechselt die Liste ebenfalls nicht.
    /// </summary>
    /// <remarks>
    /// Saatunabhängig: Geprüft wird der Saisonwechsel ohne Tag 0
    /// (<see cref="SeasonModule.StartNextSeasonWithRenewals"/>). Tag 0 würfelt im Zug jedes Managers den Listenwechsel
    /// ([ORIGINAL] Datei 0x54E65, random(0, Manager + 2) = 0); ob der Wurf trifft, hängt am Spielverlauf und an der Saat
    /// (FILE44, Saaten 4705–4720: getroffen bei 4705, 4711, 4718) und gehört nicht zur Prüfung. Die Saaten der Theorie
    /// decken beide Fälle des Wurfs ab.
    /// </remarks>
    [GameDataTheory]
    [InlineData(4705)]
    [InlineData(4706)]
    [InlineData(4711)]
    public void File44_SeasonChange_KeepsListLikeFile46(int seed)
    {
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE44.HOK"))),
            ClubDatabase.Load(TestGameData.Load()), seed);
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeasonWithRenewals();
        // Vertragslose stehen wie im Original nicht mehr auf der Liste, verglichen wird die ganze Liste.
        var expected = Import("FILE46.HOK").Transfers.TransferMarket.Listings.Select(l => l.Player.Name).Order().ToList();
        Assert.Equal(0, game.CurrentDay);
        Assert.Equal(expected, game.Transfers.TransferMarket.Listings.Select(l => l.Player.Name).Order());
        Assert.DoesNotContain("HOHENADL", expected);
        Assert.Contains(game.Clubs[game.Managers[0].ClubIndex].Players, p => p.Name == "HOHENADL");
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiv und aktiv, zwei Manager): An jedem Halt ist der
    /// Tageswechsel gerechnet; jeder Saisonwechsel behält die Markt-Plätze aus dem Pool (Alter + 1) und rechnet 19 Bauwochen der
    /// Sommerpause; Speichern/Laden bytegleich, Spieler eindeutig. Aktiv: Kader gehalten, je Saison ein eigener Spieler auf dem Markt.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_TwoManagers_MarketKeptAndSummerBreak(bool active)
    {
        var game = TwoManagers(7);
        for (var change = 0; change < 4; change++)
        {
            if (active)
            {
                var club = game.Clubs[game.Managers[0].ClubIndex];
                Assert.True(club.ApplyAutoLineup());
                var p = club.Players.Where(x => !x.OnLoan && x.Role != PlayerRole.Goalkeeper && TransferMarket.CanLeave(club, x))
                    .OrderByDescending(x => x.Strength).First();
                Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.Managers[0], p));
            }
            // Markt-Plätze unmittelbar vor der ersten Poolschleife (Altern im Zug von Manager 0 am 29. April)
            List<(int Id, int Age)> market = [];
            using var arrange = SeasonEndArrange.Before(g =>
                market = g.Transfers.TransferMarket.Listings.Where(l => l.FromPool).Select(l => (l.Player.Id, l.Player.Age)).ToList());
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 2000, "Saisonende nicht erreicht");
                TopUp(game);
                if (active)
                    foreach (var m in game.Managers)
                        TestSeason.KeepSquad(game, m, extendExpired: true);
                game.Continue();
                if (game.CurrentDay > 0 && game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
                    Assert.True(game.Seasons.DayOpened); // Tag 0 einer Saison holt den Tageswechsel vor seinen Spielen nach
            }
            var saved = SaveGame.Save(game);
            var loaded = SaveGame.Load(saved);
            Assert.True(loaded.Success, loaded.Error);
            Assert.Equal(saved, SaveGame.Save(loaded.Game!));
            game = loaded.Game!;
            Assert.Empty(game.Squads.ValidatePlayerIdentity());

            var me = game.Managers[1];
            TopUp(game);
            var feature = new[] { StadiumFeature.Gastronomie, StadiumFeature.Kino, StadiumFeature.Bowlingbahn, StadiumFeature.Anzeigetafel }[change];
            Assert.True(game.Finances.QuoteConstruction(me, StadiumProject.Feature, feature, game.Finance(me).Stadium.Level(feature) + 1) is { } quote
                && game.Finances.AnswerConstruction(me, quote with { Weeks = 30 }, accept: true), $"kein Ausbau {feature}");
            var weeks = game.Finance(me).Stadium.WeeksLeft(StadiumProject.Feature, feature);
            var beforeChange = SaveGame.Save(game);
            game.Seasons.StartNextSeason();
            // StartNextSeason öffnet Tag 0, dessen Listenwechsel-Wurf (Datei
            // 0x54E65, Tag mit Ereignis) die Liste vor dem ersten Menü wechseln kann. Dass der Saisonwechsel selbst die Markt-Plätze
            // behält, prüft deshalb eine Kopie desselben Stands über den Weg der Oberfläche, der Tag 0 erst nach den
            // Verhandlungen öffnet (StartNextSeasonWithRenewals, dann ReturnToFirstActiveManager).
            var copy = SaveGame.Load(beforeChange).Game!;
            copy.Seasons.StartNextSeasonWithRenewals();
            Assert.False(copy.Seasons.DayOpened);
            Assert.Equal(market.Select(m => m.Id), copy.Transfers.TransferMarket.Listings.Where(l => l.FromPool).Select(l => l.Player.Id));
            Assert.Equal(market.Select(m => m.Age + 1), copy.Transfers.TransferMarket.Listings.Where(l => l.FromPool).Select(l => l.Player.Age));
            Assert.Equal(weeks - 19, game.Finance(me).Stadium.WeeksLeft(StadiumProject.Feature, feature));
            // Der Saisonwechsel öffnet Tag 0 vor dem ersten Menü (Datei 0x565A7 →
            // 0x54D5C → 0x55073 → 0x55204: Zähler 1, Tagesabschluss).
            Assert.True(game.Seasons.DayOpened);
            Assert.Equal(0, game.Finances.FinanceDay);
        }
    }

    // ---- entlassener Manager 0 ------------------------------------------------------------------------

    /// <summary>
    /// Regressionstest (vorher rot: kein Markt-Verfall, wenn Manager 0 entlassen ist). [ORIGINAL] 0x07169 läuft für jeden
    /// Platz 0 … [0x386] − 1 (Datei 0x55298–0x552D3); der Markt-Teil hängt nur an DGROUP 0xA70E = 0 (Datei 0x0718F–0x07197).
    /// </summary>
    [Fact]
    public void MainPath_ManagerZeroDismissed_MarketStillDecaysPerTick()
    {
        var game = TwoManagers(3);
        game.Managers[0].SetDismissed(true);
        game.StartTurns();
        var checkedSteps = 0;
        for (var guard = 0; game.CurrentDay < 80 && game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 200, "Tag 80 nicht erreicht");
            TopUp(game);
            var listings = game.Transfers.TransferMarket.Listings.Where(l => l.Seller is null).ToList();
            foreach (var l in listings)
                l.Player.SetStrain(120);
            var players = game.Transfers.TransferMarket.Listings.Select(l => l.Player).ToList();
            var from = game.CurrentDay;
            NextHalt(game);
            if (!players.SequenceEqual(game.Transfers.TransferMarket.Listings.Select(l => l.Player)) || Ticks(from, game.CurrentDay) == 0)
                continue;
            Assert.All(listings, l => Assert.Equal(Math.Max(120 - 10 * Ticks(from, game.CurrentDay), 50), l.Player.Strain));
            checkedSteps++;
        }
        Assert.True(checkedSteps >= 3, $"nur {checkedSteps} Schritte mit Takt ohne Listenwechsel");
    }

    // ---- Tendenz je Takt ------------------------------------------------------------------------------

    /// <summary>
    /// Inventur A134, Regressionstest (vorher rot: Tendenz ohne Änderung). [ORIGINAL] Datei 0x07BB1–0x07BC8: Das untere
    /// Halbbyte des Steuerbytes +0x14 zählt je Lauf von 0x07169 um eins herunter, unabhängig vom Wurf; der Wert bleibt in 30 … 68.
    /// Hier mit 13 Läufen Vorrat: nach n Takten 13 − n, Schritt und Richtung unverändert.
    /// </summary>
    [Fact]
    public void MainPath_TrendControlCountsDownPerTick()
    {
        var game = TestGames.Create(3);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        const int control = 0x80 | (1 << 4) | 13;
        foreach (var p in club.Players)
            p.SetTrendScore(50, control);
        while (Ticks(0, game.CurrentDay) < 8)
        {
            TopUp(game);
            NextHalt(game);
        }
        var ticks = Ticks(0, game.CurrentDay);
        Assert.InRange(ticks, 8, 12);
        Assert.All(club.Players, p =>
        {
            Assert.Equal(0x90 | (13 - ticks), p.TrendControl);
            Assert.InRange(p.TrendScore, 50, 50 + ticks);
        });
        Assert.Contains(club.Players, p => p.TrendScore > 50);
    }

    /// <summary>
    /// Ablauf des Zählers. [ORIGINAL] Datei 0x07BCC–0x07BD4: Erreicht das Halbbyte 0, zieht 0x4907A Wert und Steuerbyte neu
    /// (35 … 65, 1 … 13); sonst Begrenzung 30 … 68 (0x4BD35). Plätze ohne Wert (0) bleiben [APPROX] unverändert.
    /// </summary>
    [Fact]
    public void AdvanceTrend_ClampsAndRerollsAtZero()
    {
        var random = OriginalRandom.FromSeed(7);
        var p = new Player { Name = "T", Role = PlayerRole.Forward };
        for (var i = 0; i < 200; i++)
        {
            p.SetTrendScore(68, 0x80 | (3 << 4) | 5);
            GameState.AdvanceTrend(p, random);
            Assert.Equal(68, p.TrendScore);
            Assert.Equal(0xB4, p.TrendControl);
            p.SetTrendScore(31, (3 << 4) | 5);
            GameState.AdvanceTrend(p, random);
            Assert.InRange(p.TrendScore, 30, 31);
            p.SetTrendScore(40, (3 << 4) | 1);
            GameState.AdvanceTrend(p, random);
            Assert.InRange(p.TrendScore, 35, 65);
            Assert.InRange(p.TrendControl & 0x0F, 1, 13);
        }
        var unknown = new Player { Name = "U", Role = PlayerRole.Forward };
        GameState.AdvanceTrend(unknown, random);
        Assert.Equal((0, 0), (unknown.TrendScore, unknown.TrendControl));
    }
}
