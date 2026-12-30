using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Verhandlungsfenster 0x4A1DB am Spielstand: unveränderter Vertrag, Verlängerungsangebot des Spielers und Kündigungssperre der Versicherung.
/// Die Felder allein prüft <see cref="ContractFieldsTests"/>.
/// </summary>
public class ContractWindowTests
{
    private static (GameState Game, Manager Manager, Club Club) Start(int seed = 3)
    {
        var game = TestGames.Create(seed);
        return (game, game.ActiveManager, game.Clubs[game.ActiveManager.ClubIndex]);
    }

    /// <summary>
    /// Ein unveränderter Vertrag steht immer, ohne einen Zufallszug: 500 Verhandlungen mit leerer Eingabe (auch mit Drittelrest) und 500 mit
    /// dem getippten gleichen Betrag (ohne Drittelrest).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Unchanged_500Negotiations_AllAccepted_NoDraw(bool typed)
    {
        var (game, manager, club) = Start();
        var players = club.Players.Where(p => Contracts.Availability(game, p) is null).ToArray();
        Assert.NotEmpty(players);
        var stream = game.OriginalRandom.Capture();
        for (var n = 0; n < 500; n++)
        {
            var p = players[n % players.Length];
            p.SetContractYears(1 + n % 4);
            p.SetMonthlySalaryThirds(3 * (1_000 + 7 * n) + (typed ? 0 : n % 3));
            var before = (p.ContractYears, p.MonthlySalaryThirds);
            var fields = Contracts.OpenFields(p).EnterSalary(typed ? p.MonthlySalary : null);

            Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, fields, insured: false));

            Assert.Equal(before, (p.ContractYears, p.MonthlySalaryThirds));
            Assert.Equal(0, p.NegotiationLock);
        }
        Assert.Equal(stream, game.OriginalRandom.Capture());
    }

    /// <summary>
    /// Mit Drittelrest ist der angezeigte Betrag weniger als bisher: Eingetippt lehnt der Spieler ab ([ORIGINAL] 0x49A3B, gleiche Laufzeit und
    /// weniger Gehalt → nein) und ist gesperrt.
    /// </summary>
    [Fact]
    public void ShownSalaryTyped_WithRemainder_IsRefused()
    {
        var (game, manager, club) = Start();
        var p = club.Players.First(x => Contracts.Availability(game, x) is null);
        p.With(contractYears: 2, monthlySalaryThirds: 9_001);

        var fields = Contracts.OpenFields(p).EnterSalary(3_000);

        Assert.Equal(NegotiationResult.NotInterested, Contracts.Negotiate(game, manager, p, fields, insured: false));
        Assert.Equal((2, 9_001), (p.ContractYears, p.MonthlySalaryThirds));
        Assert.InRange(p.NegotiationLock, 10, 18);
    }

    private static (GameState Game, Manager Manager, Player Player) Offered(int years = 2)
    {
        var (game, manager, club) = Start();
        var p = club.Players.First(x => x.Role == PlayerRole.Forward && !x.OnLoan);
        p.With(contractYears: 1, monthlySalaryThirds: 9_001, negotiationLock: 0);
        p.With(notice: ContractNotice.Offered, noticeYears: years);
        game.Finances.NotifyAbout(manager, p, SquadRules.OfferText(p, years));
        Assert.True(game.Finances.HasMessageAbout(p));
        return (game, manager, p);
    }

    /// <summary>[ORIGINAL] 0x4A704: Zu einem Angebot des Spielers sind Laufzeit und Gehalt gesperrt; „Mach' ich!“ ohne Eingabe nimmt es an.</summary>
    [Fact]
    public void Offer_CanOnlyBeAccepted_NotNegotiated()
    {
        var (game, manager, p) = Offered();
        var open = Contracts.OpenFields(p);
        Assert.Equal((2, 9_001), (open.Years, open.SalaryThirds));
        Assert.Equal(NegotiationResult.NotWilling, Contracts.Availability(game, p));
        var stream = game.OriginalRandom.Capture();

        Assert.Equal(NegotiationResult.NotWilling, Contracts.Negotiate(game, manager, p, Contracts.EnterYears(game, manager, p, open, 4), false));
        Assert.Equal((1, ContractNotice.Offered), (p.ContractYears, p.Notice));

        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, open, insured: false));
        Assert.Equal((2, 9_001, 0), (p.ContractYears, p.MonthlySalaryThirds, p.NegotiationLock));
        Assert.Equal(stream, game.OriginalRandom.Capture());
        AssertUsedUp(game, p);
    }

    /// <summary>[ORIGINAL] 0x4A3BE, 0x4AD81: „Abbruch“ schlägt das Angebot aus, die Meldung fällt weg; danach ist frei zu verhandeln.</summary>
    [Fact]
    public void Offer_Cancelled_IsUsedUp_ThenFreeToNegotiate()
    {
        var (game, manager, p) = Offered();

        Contracts.CancelNegotiation(game, p);

        Assert.Equal((1, 9_001, 0), (p.ContractYears, p.MonthlySalaryThirds, p.NegotiationLock));
        AssertUsedUp(game, p);
        Assert.Null(Contracts.Availability(game, p));
        Assert.Equal(1, Contracts.OpenFields(p).Years);
        var fields = Contracts.EnterYears(game, manager, p, Contracts.OpenFields(p), 3);
        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, fields, insured: false));
        Assert.Equal(3, p.ContractYears);
    }

    private static void AssertUsedUp(GameState game, Player p)
    {
        Assert.Equal((ContractNotice.None, 0), (p.Notice, p.NoticeYears));
        Assert.False(game.Finances.HasMessageAbout(p));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x3F048–0x3F098: Der Monatsletzte hebt die Kündigungssperre auf, die Versicherung läuft weiter und lässt sich danach
    /// ausschalten.
    /// </summary>
    [Fact]
    public void InsuranceLock_EndsWithTheMonth()
    {
        var (game, manager, club) = Start();
        var p = club.Players.First(x => x.InjuredGames == 0 && Contracts.Availability(game, x) is null);
        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, Contracts.OpenFields(p), insured: true));
        Assert.True(p.InsuranceLocked);
        Assert.False(Contracts.CanChangeInsurance(p));
        var premium = p.InsurancePremiumThirds;
        var month = SeasonCalendar.LayoutDate(game.CurrentDay).Month;
        for (var guard = 0; SeasonCalendar.LayoutDate(game.CurrentDay).Month == month; guard++)
        {
            Assert.True(guard < 60, "Monatswechsel nicht erreicht");
            manager.SetMoney(5_000_000);
            Assert.True(p.InsuranceLocked);
            game.Continue();
        }
        Assert.False(p.InsuranceLocked);
        Assert.Equal(premium, p.InsurancePremiumThirds);
        p.SetInjuredGames(0);
        Assert.Equal(NegotiationResult.Accepted, Contracts.Negotiate(game, manager, p, Contracts.OpenFields(p), insured: false));
        Assert.False(p.Insured);
    }
}
