using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Reihenfolge der Banden nach „Annehmen“: Das Original sortiert alle sieben Felder aufsteigend nach Betrag (em.exe Datei 0x2BB84–0x2BC91),
/// freie Felder (Betrag 0) stehen links.
/// </summary>
public class BandenReihenfolgeTests
{
    private const int New = 9;

    /// <summary>
    /// Erwartet ist die Ausgabe der Originalroutine 0x2BAD4–0x2BCC1 (Bytes von em.exe im 16-Bit-Emulator). Je Feld „Vertrag:Betrag“ in
    /// Drittel-DM, „k“ = kündbar, „-“ = frei; der neue Vertrag hat die Nummer 9.
    /// </summary>
    [Theory]
    [InlineData("1:5000 - 2:300 - - - -", 1008, 2, "- - - 2 9 9 1")] // freie Felder nach links
    [InlineData("- - - - - - 1:34468", 30129, 2, "- - - - 9 9 1")] // FILE76
    [InlineData("- - - - - - -", 34468, 1, "- - - - - - 9")] // erster Vertrag
    [InlineData("1:900 2:900 3:500 - - - -", 900, 1, "- - - 3 2 1 9")] // gleicher Betrag: die Folge der Verträge dreht sich
    [InlineData("- - - - - 1:900 2:900", 900, 2, "- - - 9 9 1 2")]
    [InlineData("1:300k 1:300k 1:300k 2:800 2:800 - -", 500, 2, "- - 1 9 9 2 2")] // kündbarer Vertrag, Rest bleibt
    [InlineData("2:1357 - 1:6275 3:6275 1:6275 4:6674 1:6275", 6674, 1, "2 1 3 1 1 4 9")]
    [InlineData("2:5379 2:5379 1:5379k 2:5379 1:5379k 1:5379k 3:6552", 5379, 1, "2 2 9 2 1 1 3")]
    [InlineData("1:7098 - - - 2:2217 1:7098 -", 4934, 3, "- 2 9 9 9 1 1")]
    [InlineData("- - - 2:4809 2:4809 2:4809 1:7574", 2596, 2, "- 9 9 2 2 2 1")]
    [InlineData("- - - 1:1366 - - -", 7756, 3, "- - - 1 9 9 9")]
    [InlineData("- - 1:334 1:334 - - 1:334", 4558, 1, "- - - 1 1 1 9")]
    [InlineData("3:2823 3:2823 - 2:2823 2:2823 2:2823 1:3245", 3245, 1, "3 3 2 2 2 9 1")]
    [InlineData("- - - - 1:7879k 1:7879k 2:6721", 6721, 2, "- - 9 9 2 1 1")]
    [InlineData("- 2:2271 3:4163 1:2768k - 3:4163 2:2271", 2271, 3, "9 2 9 9 2 3 3")]
    [InlineData("2:6084k 2:6084k 1:6084 3:6084 1:6084 2:6084k 3:6084", 5566, 2, "9 9 1 3 1 2 3")]
    [InlineData("- - - - - - 1:900", 901, 1, "- - - - - 1 9")] // verglichen werden Drittel-DM: 900 und 901 sind beide 300 DM
    [InlineData("- - - - - 1:900 2:901", 902, 1, "- - - - 1 2 9")]
    [InlineData("1:902 2:901 - - - - -", 900, 1, "- - - - 9 2 1")]
    public void Annehmen_SortiertWieDasOriginal(string before, int amount, int boards, string expected)
    {
        var (game, me, ads) = Create();
        var fields = before.Split(' ');
        foreach (var group in Enumerable.Range(0, fields.Length).Where(i => fields[i] != "-").GroupBy(i => fields[i]))
        {
            var parts = group.Key.TrimEnd('k').Split(':');
            ads.WritableContracts.Add(new SponsorContract
            {
                Kind = AdSlotKind.Bande, Sponsor = int.Parse(parts[0]), Boards = [.. group], MonthlyAmountThirds = int.Parse(parts[1]), MonthsLeft = 12,
                Cancellable = group.Key.EndsWith('k'),
            });
        }
        Offer(ads, amount, boards);
        var contract = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 0), New);

        Assert.NotNull(contract);
        Assert.Equal(boards, contract.Boards.Count);
        Assert.Equal(expected, Fields(ads));
        Assert.All(ads.Contracts, c => Assert.Equal(c.Boards.Order(), c.Boards));
    }

    /// <summary>
    /// Nur „Annehmen“ einer Bande sortiert (0x2BACB springt für Trikot, Fernsehen und Eis vorbei): Ablauf (0x3EFBC), Verlängerung (0x2B825) und
    /// Absage (0x2B87E) lassen die Felder stehen, die Lücke füllt erst der nächste Vertrag.
    /// </summary>
    [Fact]
    public void AblaufVerlaengerungUndAndereFlaechen_SortierenNicht()
    {
        var (game, me, ads) = Create();
        ads.WritableContracts.Add(Board(1, 900, 1, months: 1, option: 0));
        ads.WritableContracts.Add(Board(2, 500, 3, months: 1, option: 12));
        ads.WritableContracts.Add(Board(3, 700, 5, months: 5, option: 0));
        game.Finances.CountDownSponsorContracts(me);
        Assert.Equal("- - - 2 - 3 -", Fields(ads));
        Assert.Equal(RenewalOutcome.Question, game.Finances.OpenRenewal(me, ads.ContractAt(new AdSlot(AdSlotKind.Bande, 3))!));
        Assert.True(game.Finances.AnswerRenewal(me, ads.ContractAt(new AdSlot(AdSlotKind.Bande, 3))!, yes: true));
        Assert.Equal("- - - 2 - 3 -", Fields(ads));

        ads.Offers[AdSlotKind.Trikot] = new() { [New] = new SponsorOffer(AdSlotKind.Trikot, New, 12, 1, 100) };
        Assert.NotNull(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Trikot), New));
        Assert.Equal("- - - 2 - 3 -", Fields(ads));

        var income = ads.MonthlyIncomeThirds;
        Offer(ads, 600, 1);
        Assert.NotNull(game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 0), New));
        Assert.Equal("- - - - 2 9 3", Fields(ads));
        Assert.Equal(income + 600, ads.MonthlyIncomeThirds);
    }

    /// <summary>
    /// Ein Stand mit Banden von links (so füllte sie das Remake bisher) lädt unverändert; erst der nächste Vertrag
    /// sortiert. Der sortierte Stand übersteht Sichern und Laden.
    /// </summary>
    [Fact]
    public void AeltererStand_BleibtBisZumNaechstenVertrag()
    {
        var (game, me, ads) = Create();
        ads.WritableContracts.Add(Board(1, 900, 0, 12, 0));
        ads.WritableContracts.Add(Board(2, 500, 1, 12, 0));
        Offer(ads, 600, 1);
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes);
        Assert.True(loaded.Success, loaded.Error);
        var again = loaded.Game!;
        var adsAgain = again.Finances.Ads(again.ActiveManager);
        Assert.Equal("1 2 - - - - -", Fields(adsAgain));
        Assert.Equal(ads.MonthlyIncomeThirds, adsAgain.MonthlyIncomeThirds);

        Assert.NotNull(again.Finances.AcceptOffer(again.ActiveManager, new AdSlot(AdSlotKind.Bande, 6), New));
        Assert.Equal("- - - - 2 9 1", Fields(adsAgain));
        var sorted = SaveGame.Load(SaveGame.Save(again));
        Assert.True(sorted.Success, sorted.Error);
        Assert.Equal("- - - - 2 9 1", Fields(sorted.Game!.Finances.Ads(sorted.Game.ActiveManager)));
    }

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager: Gleich nach jedem Vertragsabschluss stehen die Banden aufsteigend nach Betrag, die
    /// Annahme zieht keinen Zufall und ändert die Einnahme genau um den neuen Vertrag (abzüglich überschriebener kündbarer Felder).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VierSaisonwechsel_BandenNachJederAnnahmeSortiert(bool active)
    {
        var game = TestGames.Create(16);
        var me = game.ActiveManager;
        var (accepted, moved) = (0, 0);
        RngTwinProbeTests.Run(game, active, g =>
        {
            var ads = g.Finances.Ads(me);
            if (!active)
            {
                Assert.Empty(ads.Contracts);
                return;
            }
            foreach (var offer in ads.Offers.GetValueOrDefault(AdSlotKind.Bande)?.Values.ToList() ?? [])
            {
                var income = ads.MonthlyIncomeThirds;
                var overwritten = ads.FreeBoards().Take(offer.Boards).Sum(b => ads.ContractAt(new AdSlot(AdSlotKind.Bande, b))?.MonthlyAmountThirds ?? 0);
                using var draws = Draws.Record();
                if (g.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Bande, 0), offer.Sponsor) is not { } contract)
                    continue;
                accepted++;
                Assert.Empty(draws.Entries);
                Assert.Equal(offer.Boards, contract.Boards.Count);
                Assert.Equal(income + offer.Boards * offer.MonthlyAmountThirds - overwritten, ads.MonthlyIncomeThirds);
                var amounts = Enumerable.Range(0, Sponsoring.BoardCount).Select(b => ads.ContractAt(new AdSlot(AdSlotKind.Bande, b))?.MonthlyAmountThirds ?? 0).ToList();
                Assert.Equal(amounts.Order(), amounts);
                moved += amounts[0] == 0 ? 1 : 0;
            }
        });
        Assert.Equal(active, accepted > 4);
        Assert.Equal(active, moved > 0);
    }

    private static (GameState Game, Manager Me, Sponsoring Ads) Create()
    {
        var game = TestGames.Create(3);
        var ads = game.Finances.Ads(game.ActiveManager);
        ads.WritableContracts.Clear();
        return (game, game.ActiveManager, ads);
    }

    private static SponsorContract Board(int sponsor, long amount, int board, int months, int option) => new()
    {
        Kind = AdSlotKind.Bande, Sponsor = sponsor, Boards = [board], MonthlyAmountThirds = amount, MonthsLeft = months, OptionMonths = option,
    };

    private static void Offer(Sponsoring ads, long amount, int boards) =>
        ads.Offers[AdSlotKind.Bande] = new() { [New] = new SponsorOffer(AdSlotKind.Bande, New, 12, boards, 0) { MonthlyAmountThirds = amount } };

    private static string Fields(Sponsoring ads) =>
        string.Join(' ', Enumerable.Range(0, Sponsoring.BoardCount).Select(b => ads.ContractAt(new AdSlot(AdSlotKind.Bande, b))?.Sponsor.ToString() ?? "-"));
}
