using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Team;
using static EishockeyManager.UI.Tests.Architektur.TeamManagerSessionProbe;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Transferliste: jede Änderung am Spielstand aus der Eingabe (Gebot, Vertrag, Zuschuss, Verkauf, Rückzug, Gebot würfeln, Annehmen,
/// Ablehnen, Talentsuche, unaufgefordertes Angebot, Frage an den Verkäufer) ist genau eine Aktion der Session (Zähler
/// <see cref="GameSession.Commits"/>); Fenster öffnen ist keine (ohne Originaldaten).
/// </summary>
public sealed class TransferAktionenSessionTests
{
    private static (ScreenHost Host, TransferScreen Screen) Open(GameState game)
    {
        game.ActiveManager.SetMoney(50_000_000);
        var (host, back) = Host(game);
        var screen = new TransferScreen(host, back);
        host.Show(screen);
        return (host, screen);
    }

    private static InputState Confirm(TransferDialog d) => d.ConfirmButton.W > 0 ? Click(d.ConfirmButton) : Press(Key.Enter);

    private static InputState Cancel(TransferDialog d) => d.CancelButton.W > 0 ? Click(d.CancelButton) : Press(Key.Escape);

    private static int IndexOf(GameState game, Func<TransferListing, bool> match) =>
        game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => match(l));

    private static int ComputerListing(GameState game) =>
        IndexOf(game, l => l.Seller is null && !l.IsFreeAgent && !TransferMarket.IsLocked(game, game.ActiveManager, l));

    private static InputState SquadRow(ScreenHost host, Player p) =>
        Click(50, TransferScreen.FirstRowY + TeamUi.Rows(OwnClub(host)).ToList().IndexOf(p) * TransferScreen.RowPitch + 2);

    private static Player Sellable(ScreenHost host) =>
        TeamUi.Rows(OwnClub(host)).First(p => p.Role == PlayerRole.Forward && !p.OnLoan && p.UnsolicitedOffer is null
            && !ShortMessageTexts.AnnouncedRetirement(p));

    /// <summary>Kauf vom Computermarkt: Fenster öffnen keine Aktion, Gebot eine, Abschluss der Verhandlung eine.</summary>
    [Fact]
    public void Kauf_GebotUndVertragUeberSession()
    {
        var (host, screen) = Open(NewGame(2)); // Saat 2: Der Verkäufer nimmt die Forderung an (unter 1–11 auch 1, 5, 6, 9 und 11)
        var i = ComputerListing(host.View.Game);
        Assert.True(i >= 0);
        var player = host.View.Game.Transfers.TransferMarket.Listings[i].Player;

        NoAction(host, Click(TransferScreen.EntryBuy(i)));
        Assert.Equal(TransferDialog.DialogKind.Buy, screen.Dialog?.Kind);
        OneAction(host, Press(Key.Enter)); // „Mach' ich!“ mit dem geforderten Betrag
        Assert.NotNull(screen.Contract); // angenommen: Verhandlung des neuen Kaderplatzes

        OneAction(host, Press(Key.Enter));
        Assert.Null(screen.Contract);
        Assert.Contains(OwnClub(host).Players, p => p.Id == player.Id);
    }

    /// <summary>
    /// Leihe vom Computermarkt mit Frage nach dem Sponsorzuschuss: „Aber immer!“ bucht ihn als eigene Aktion, „Lieber nicht.“ ist
    /// keine. Der Zuschuss wird gewürfelt (1 zu 7); der Aufbau sucht ihn über Startwerte, mit Abbruch nach 200 Versuchen.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Leihe_ZuschussUeberSession(bool accept)
    {
        for (var seed = 1; seed <= 200; seed++)
        {
            var (host, screen) = Open(NewGame(seed));
            var i = ComputerListing(host.View.Game);
            if (i < 0)
                continue;
            NoAction(host, Click(TransferScreen.EntryLoan(i)));
            Assert.Equal(TransferDialog.DialogKind.Loan, screen.Dialog?.Kind);
            OneAction(host, Press(Key.Enter));
            if (screen.Dialog?.Kind != TransferDialog.DialogKind.Subsidy)
                continue;

            var money = host.View.Game.ActiveManager.Money;
            if (accept)
            {
                OneAction(host, Confirm(screen.Dialog));
                Assert.True(host.View.Game.ActiveManager.Money > money);
            }
            else
            {
                NoAction(host, Cancel(screen.Dialog));
                Assert.Equal(money, host.View.Game.ActiveManager.Money);
            }
            Assert.Null(screen.Dialog);
            return;
        }
        Assert.Fail("Kein Zuschuss in 200 Startwerten");
    }

    /// <summary>Verkauf: Klick auf den Kader (Prüfung auf Angebot) und „Verkaufen“ je eine Aktion; Klick auf den eigenen Markt-Platz holt zurück (eine Aktion).</summary>
    [Fact]
    public void Verkauf_UndRueckzugUeberSession()
    {
        var (host, screen) = Open(NewGame());
        var player = Sellable(host);

        OneAction(host, SquadRow(host, player), changes: false); // Anklicken prüft das unaufgeforderte Angebot (0x46E04)
        Assert.Equal(TransferDialog.DialogKind.Sale, screen.Dialog?.Kind);
        OneAction(host, Press(Key.Enter));
        var i = IndexOf(host.View.Game, l => l.Player.Id == player.Id);
        Assert.True(i >= 0);
        Assert.DoesNotContain(OwnClub(host).Players, p => p.Id == player.Id);

        OneAction(host, Click(TransferScreen.EntryBuy(i))); // ohne Gebot: zurück in den Kader
        Assert.Contains(OwnClub(host).Players, p => p.Id == player.Id);
        Assert.True(IndexOf(host.View.Game, l => l.Player.Id == player.Id) < 0);
    }

    /// <summary>
    /// Altstand vor A380 (Spieler auf dem Markt steht noch im Kader): Klick auf ihn öffnet „Verkaufen“ mit dem Markt-Platz,
    /// „Behalten“ holt ihn vom Markt (eine Aktion).
    /// </summary>
    [Fact]
    public void Behalten_AltstandUeberSession()
    {
        var (host, screen) = Open(NewGame());
        var game = host.View.Game;
        var player = Sellable(host);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.ActiveManager, player));
        OwnClub(host).WritablePlayers.Add(player); // Altstand: weiter im Kader
        var listing = game.Transfers.TransferMarket.ListingOf(player);
        Assert.NotNull(listing);

        OneAction(host, SquadRow(host, player), changes: false);
        Assert.Same(listing, screen.Dialog?.Listing);
        OneAction(host, Cancel(screen.Dialog!));

        Assert.Null(host.View.Game.Transfers.TransferMarket.ListingOf(player));
        Assert.Contains(OwnClub(host).Players, p => p.Id == player.Id);
    }

    /// <summary>
    /// Gebot eines Vereins auf den eigenen Markt-Platz: Anklicken würfelt die Höhe (eine Aktion), Annehmen bzw. Ablehnen ist eine
    /// weitere. Das Gebot entsteht im Tagesablauf (Zeitleiste, Abbruch nach 500 Tagen).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Gebot_AnnehmenOderAblehnenUeberSession(bool accept)
    {
        var game = NewGame(managers: 1);
        var manager = game.ActiveManager;
        var player = game.Clubs[manager.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, player));
        for (var day = 0; !game.Transfers.TransferMarket.Bids.Any(b => b.Listing.Player == player) && day < 500 && game.Seasons.Phase == SeasonPhase.Running; day++)
            game.Continue();
        var bid = Assert.Single(game.Transfers.TransferMarket.Bids, b => b.Listing.Player == player);
        var (host, screen) = Open(game);
        var i = IndexOf(game, l => l.Player == player);

        OneAction(host, Click(TransferScreen.EntryBuy(i))); // Höhe würfeln (0x47347)
        Assert.True(bid.IsRolled);
        Assert.Same(bid, screen.Dialog?.Bid);

        OneAction(host, accept ? Confirm(screen.Dialog!) : Cancel(screen.Dialog!));
        Assert.DoesNotContain(bid, host.View.Game.Transfers.TransferMarket.Bids);
        Assert.Equal(!accept, host.View.Game.Transfers.TransferMarket.Listings.Any(l => l.Player == player));
    }

    /// <summary>Talentsuche: der Knopf öffnet das Fenster (keine Aktion), die Bestätigung startet die Suche (eine Aktion).</summary>
    [Fact]
    public void Talentsuche_UeberSession()
    {
        var (host, screen) = Open(NewGame());
        Assert.Null(host.View.Game.Finance(host.View.Game.ActiveManager).TalentSearch);

        NoAction(host, Click(TransferScreen.TalentButton));
        Assert.Equal(TransferDialog.DialogKind.Talent, screen.Dialog?.Kind);
        OneAction(host, Confirm(screen.Dialog!));

        Assert.NotNull(host.View.Game.Finance(host.View.Game.ActiveManager).TalentSearch);
    }

    /// <summary>Unaufgefordertes Angebot: Anklicken (Höhe würfeln, Kennzeichen löschen) und „Verkaufen“ je eine Aktion.</summary>
    [Fact]
    public void Angebot_UeberSession()
    {
        var (host, screen) = Open(NewGame());
        var game = host.View.Game;
        var player = Sellable(host);
        player.UnsolicitedOffer = game.Clubs.First(c => c.Index != game.ActiveManager.ClubIndex && !game.Seasons.IsClubManaged(c.Index));
        var money = game.ActiveManager.Money;

        OneAction(host, SquadRow(host, player));
        Assert.Equal(TransferDialog.DialogKind.Offer, screen.Dialog?.Kind);
        Assert.Null(player.UnsolicitedOffer);
        OneAction(host, Confirm(screen.Dialog!));

        Assert.DoesNotContain(OwnClub(host).Players, p => p.Id == player.Id);
        Assert.True(host.View.Game.ActiveManager.Money > money);
    }

    /// <summary>Gebot auf den Markt-Platz eines anderen Managers: Gebot (Frage an den Verkäufer) und Antwort je eine Aktion.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Verkaeuferfrage_UeberSession(bool accept)
    {
        var game = NewGame();
        var seller = game.Managers[1];
        var player = game.Clubs[seller.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, seller, player));
        var (host, screen) = Open(game);
        var i = IndexOf(game, l => l.Seller == seller);
        var listing = game.Transfers.TransferMarket.Listings[i];

        NoAction(host, Click(TransferScreen.EntryLoan(i)));
        OneAction(host, Press(Key.Enter), changes: false); // Gebot: Frage an den Verkäufer, Spielstand unverändert bis zur Antwort
        Assert.Equal(TransferDialog.DialogKind.Seller, screen.Dialog?.Kind);

        OneAction(host, accept ? Confirm(screen.Dialog!) : Cancel(screen.Dialog!));
        if (accept)
            Assert.Contains(OwnClub(host).Players, p => p.Id == player.Id); // Leihe
        else
            Assert.True(TransferMarket.IsLocked(host.View.Game, host.View.Game.ActiveManager, listing));
    }
}
