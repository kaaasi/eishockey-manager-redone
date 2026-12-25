using EishockeyManager.Core;
using EishockeyManager.UI.Screens.ManagerArea;
using static EishockeyManager.UI.Tests.Architektur.TeamManagerSessionProbe;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Werbung, Stadion und Posteingang: jede Änderung am Spielstand aus der Eingabe ist genau eine Aktion der Session (Zähler
/// <see cref="GameSession.Commits"/>), mit Wirkung auf den Spielstand; Auswahl und Blättern sind keine (ohne Originaldaten).
/// </summary>
public sealed class ManagerAktionenSessionTests
{
    private static Sponsoring Ads(ScreenHost host) => host.View.Game.Finances.Ads(host.View.Game.ActiveManager);

    private static (ScreenHost Host, AdvertisingScreen Screen) Advertising()
    {
        var (host, back) = Host();
        var screen = new AdvertisingScreen(host, back);
        host.Show(screen);
        return (host, screen);
    }

    /// <summary>Werbung: Fläche wählen und blättern ist keine Aktion, „Annehmen“ eine (neuer Vertrag).</summary>
    [Fact]
    public void Werbung_AnnehmenUeberSession()
    {
        var (host, screen) = Advertising();
        var tv = new AdSlot(AdSlotKind.Fernsehen);
        Ads(host).WritableContracts.RemoveAll(c => c.Kind == AdSlotKind.Fernsehen);
        Ads(host).Offers[AdSlotKind.Fernsehen].Clear();
        Ads(host).Offers[AdSlotKind.Fernsehen][0] = new SponsorOffer(AdSlotKind.Fernsehen, 0, 12, 1, 12_000);

        NoAction(host, Click(AdvertisingScreen.TvPanel));
        NoAction(host, Click(AdvertisingScreen.ArrowDown));
        Settle(host);
        NoAction(host, Click(AdvertisingScreen.ArrowUp));
        Settle(host);
        Assert.NotNull(screen.CurrentOffer());
        OneAction(host, Click(AdvertisingScreen.AcceptButton));

        Assert.NotNull(Ads(host).ContractAt(tv));
    }

    /// <summary>
    /// Werbung: Klick auf einen abgelaufenen Vertrag mit Option öffnet die Verlängerung (eine Aktion: Wurf und Bewertung), die
    /// Antwort ist eine weitere; bei Absage der Firma bleibt es bei der einen Aktion.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Werbung_VerlaengerungUeberSession(bool yes)
    {
        var (host, screen) = Advertising();
        var tv = new SponsorContract { Kind = AdSlotKind.Fernsehen, Sponsor = 1, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = 0 };
        Ads(host).WritableContracts.RemoveAll(c => c.Kind == AdSlotKind.Fernsehen);
        Ads(host).WritableContracts.Add(tv);

        OneAction(host, Click(AdvertisingScreen.TvPanel));
        Assert.Same(tv, screen.RenewalQuestion);
        OneAction(host, Click(yes ? AdvertisingScreen.YesButton : AdvertisingScreen.NoButton));

        Assert.Null(screen.RenewalQuestion);
        Assert.Equal(yes, Ads(host).Contracts.Contains(tv));
        Assert.Equal(0, tv.OptionMonths);
    }

    /// <summary>Werbung: Absage der Firma beim Öffnen der Verlängerung (Vertrag gelöscht) ist eine Aktion.</summary>
    [Fact]
    public void Werbung_VerlaengerungAbgesagtUeberSession()
    {
        var (host, screen) = Advertising();
        var shirt = new SponsorContract { Kind = AdSlotKind.Trikot, Sponsor = 2, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = 100 };
        Ads(host).WritableContracts.RemoveAll(c => c.Kind == AdSlotKind.Trikot);
        Ads(host).WritableContracts.Add(shirt);

        OneAction(host, Click(AdvertisingScreen.JerseyPanel));

        Assert.Null(screen.RenewalQuestion);
        Assert.DoesNotContain(shirt, Ads(host).Contracts);
        Assert.NotEmpty(screen.MessageLines);
    }

    /// <summary>Stadion: Projekt wählen ist keine Aktion, das Angebot der Baufirma eine (Rabattwurf), die Antwort eine weitere.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stadion_AusbauUeberSession(bool yes)
    {
        var (host, back) = Host();
        host.View.Game.ActiveManager.SetMoney(5_000_000);
        var screen = new StadiumScreen(host, back);
        host.Show(screen);

        NoAction(host, Click(StadiumScreen.FeatureRow((int)StadiumFeature.Kuehlanlage)));
        Assert.Equal(StadiumFeature.Kuehlanlage, screen.Selected?.Feature);
        OneAction(host, Click(StadiumScreen.LevelBox));
        Assert.True(screen.AsksConfirmation);
        // „Nein.“ ändert nichts mehr: das Angebot hat die Baufirma schon beleidigt (Kurzmeldung statt Auswahl), „Ja.“ hebt das auf.
        OneAction(host, Click(yes ? StadiumScreen.YesButton : StadiumScreen.NoButton), changes: yes);

        Assert.False(screen.AsksConfirmation);
        var stadium = host.View.Game.Finance(host.View.Game.ActiveManager).Stadium;
        Assert.Equal(yes, stadium.IsUnderConstruction(StadiumProject.Feature, StadiumFeature.Kuehlanlage));
        if (!yes)
        {
            NoAction(host, Click(StadiumScreen.FeatureRow((int)StadiumFeature.Kuehlanlage)));
            Assert.Null(screen.Selected);
        }
    }

    /// <summary>Posteingang: „Ja“ bzw. „Nein“ auf eine Frage ist eine Aktion (Frage erledigt, bei „Ja“ das Darlehen).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Posteingang_AntwortUeberSession(bool yes)
    {
        var (host, back) = Host();
        var game = host.View.Game;
        var question = game.Finances.RequestLoan(1, 0, 10_000)!;
        var money = game.Managers[0].Money;
        var screen = new InboxScreen(host, back);
        host.Show(screen);
        Assert.Same(question, Assert.Single(screen.Page));

        OneAction(host, Click(yes ? InboxScreen.YesButton(0) : InboxScreen.NoButton(0)));

        Assert.True(question.Done);
        Assert.Equal(yes, host.View.Game.Managers[0].Money < money);
    }
}
