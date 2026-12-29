using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Team;
using static EishockeyManager.UI.Tests.Architektur.TeamManagerSessionProbe;

namespace EishockeyManager.UI.Tests;

/// <summary>Maus und Eingabe der Transferliste (em.exe Datei 0x46A97–0x47B19), ohne Originaldaten.</summary>
public class TransferListKlicksTests
{
    private static (ScreenHost Host, TransferScreen Screen, Back Back) Open(GameState? game = null)
    {
        game ??= NewGame();
        game.ActiveManager.SetMoney(9_000_000);
        var (host, back) = Host(game);
        var screen = new TransferScreen(host, back);
        host.Show(screen);
        return (host, screen, back);
    }

    private static InputState Right(int x, int y) => new() { MouseX = x, MouseY = y, RightClick = true, RightDown = true };

    private static InputState Typed(string text) => new() { Text = text, Keys = { Key.Enter } };

    private static Club Own(ScreenHost host) => host.View.Game.Clubs[host.View.Game.ActiveManager.ClubIndex];

    private static int Computer(GameState game) =>
        game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => l.Seller is null && !l.IsFreeAgent);

    /// <summary>Spieler des zweiten Managers steht auf dem Markt.</summary>
    private static (GameState Game, int Index) WithManagerListing()
    {
        var game = NewGame();
        var seller = game.Managers[1];
        var player = game.Clubs[seller.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, seller, player));
        return (game, game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => l.Seller == seller));
    }

    /// <summary>Rechtsklick zeigt den Spieler unter der Maus, in Liste (0x46CFD) und Kader (0x46DA3), und ändert nichts.</summary>
    [Fact]
    public void Rechtsklick_ZeigtDenSpieler()
    {
        var (host, screen, _) = Open();
        var i = Computer(host.View.Game);
        foreach (var x in new[] { 176, 250, 251, 319 })
        {
            NoAction(host, Right(x, 36 + 16 * i + 8));
            Assert.Same(host.View.Game.Transfers.TransferMarket.Listings[i].Player, screen.Info.Player);
            NoAction(host, Click(PlayerInfoPopup.AhaButton));
            Assert.False(screen.Info.Visible);
        }
        foreach (var x in new[] { 1, 60, 155 })
        {
            NoAction(host, Right(x, 29 + 6 * 2));
            Assert.Same(TeamUi.Rows(Own(host))[2], screen.Info.Player);
            NoAction(host, Click(PlayerInfoPopup.AhaButton));
        }
        Assert.Same(screen, host.Current);
    }

    /// <summary>
    /// Das Spielerdaten-Fenster der Transferliste öffnet als Satz 4 (0x46CFD–0x46D06) ohne Verein (+0x14 = 0xFD, 0x54CC4): Das Gehalt bleibt
    /// auch beim selbst angebotenen Spieler verborgen (0x04982–0x049AD), im eigenen Kader steht es da.
    /// </summary>
    [Fact]
    public void Rechtsklick_EigenerMarktspieler_OhneGehalt()
    {
        var game = NewGame();
        var player = game.Clubs[game.ActiveManager.ClubIndex].Players.First(p => !p.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.ActiveManager, player));
        var (host, screen, _) = Open(game);
        var i = game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => ReferenceEquals(l.Player, player));
        NoAction(host, Right(200, 36 + 16 * i + 8));
        Assert.Same(player, screen.Info.Player);
        Assert.False(screen.Info.Context.ShowSalary);
        Assert.Equal(game.Transfers.TransferMarket.Listings[i].Price, screen.Info.Price);
        NoAction(host, Click(PlayerInfoPopup.AhaButton));
        NoAction(host, Right(60, 41));
        Assert.True(screen.Info.Context.ShowSalary);
    }

    /// <summary>
    /// Die Zeile unter dem Kader bleibt stehen, solange ein Fenster offen ist, gleich wo die Maus steht (<c>file40_08</c>: „von FRANKREICH“ unter
    /// dem Kauffenster); nur die Listenschleife zeichnet sie neu (0x46BB2–0x46CC8, Hinweiszeile 0x46A83).
    /// </summary>
    [Fact]
    public void Herkunftszeile_BleibtBeiOffenemFenster()
    {
        var (host, screen, _) = Open();
        var game = host.View.Game;
        var i = Computer(game);
        var origin = TransferScreen.OriginText(game.Transfers.TransferMarket, game.Transfers.TransferMarket.Listings[i]);
        NoAction(host, Click(TransferScreen.EntryBuy(i)));
        Assert.Equal(TransferDialog.DialogKind.Buy, screen.Dialog?.Kind);
        Assert.Equal(origin, screen.Status);
        NoAction(host, new InputState { MouseX = 60, MouseY = 41 });
        Assert.Equal(origin, screen.Status);
        NoAction(host, Press(Key.Escape));
        NoAction(host, new InputState { MouseX = 60, MouseY = 41 });
        var hint = screen.Status;
        Assert.NotNull(hint);
        Assert.NotEqual(origin, hint);

        NoAction(host, Right(60, 41));
        Assert.True(screen.Info.Visible);
        NoAction(host, new InputState { MouseX = 200, MouseY = 36 + 16 * i + 8 });
        Assert.Equal(hint, screen.Status);
        NoAction(host, Click(PlayerInfoPopup.AhaButton));
        NoAction(host, new InputState { MouseX = 200, MouseY = 36 + 16 * i + 8 });
        Assert.Equal(origin, screen.Status);
    }

    /// <summary>Auch unter Verhandlung und Meldung bleibt die Zeile stehen (0x46A83, 0x46BB2–0x46CC8).</summary>
    [Fact]
    public void Herkunftszeile_BleibtBeiVerhandlungUndMeldung()
    {
        var (host, screen, _) = Open();
        var game = host.View.Game;
        var i = Computer(game);
        var listing = game.Transfers.TransferMarket.Listings[i];
        var origin = TransferScreen.OriginText(game.Transfers.TransferMarket, listing);
        var elsewhere = new InputState { MouseX = 60, MouseY = 41 };
        host.Update(Click(TransferScreen.EntryBuy(i)));
        host.Update(Typed((listing.Price * 3).ToString()));
        Assert.NotNull(screen.Contract);
        Assert.False(screen.Message.Visible);
        host.Update(elsewhere);
        Assert.Equal(origin, screen.Status);
        host.Update(Press(Key.Escape));
        Assert.Null(screen.Contract);
        Assert.True(screen.Message.Visible);
        host.Update(elsewhere);
        Assert.True(screen.Message.Visible);
        Assert.Equal(origin, screen.Status);
        for (var n = 0; n < 200 && screen.Message.Visible; n++)
            host.Update(elsewhere);
        host.Update(elsewhere);
        Assert.NotNull(screen.Status);
        Assert.NotEqual(origin, screen.Status);
    }

    /// <summary>Beide Tasten im selben Bild: Der Rechtsklick zeigt nur die Daten, der Linksklick verkauft oder kauft nichts.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BeideTasten_ZeigenNurDieDaten(bool inList)
    {
        var (host, screen, _) = Open();
        var (x, y) = inList ? (200, 36 + 16 * Computer(host.View.Game) + 8) : (60, 41);
        var squad = Own(host).Players.Count;
        var both = Right(x, y);
        both.LeftClick = both.LeftDown = true;
        NoAction(host, both);
        Assert.True(screen.Info.Visible);
        Assert.Null(screen.Dialog);
        Assert.Equal(squad, Own(host).Players.Count);
    }

    /// <summary>Ohne Spieler unter der Maus verlässt der Rechtsklick den Bildschirm (0x46899).</summary>
    [Theory]
    [InlineData(156, 41)] // rechts vom Rand des Kaders
    [InlineData(175, 60)] // zwischen den Listen
    [InlineData(200, 20)]
    [InlineData(200, 215)] // unter dem letzten Eintrag
    public void Rechtsklick_Daneben_Verlaesst(int x, int y)
    {
        var (host, _, back) = Open();
        host.Update(Right(x, y));
        Assert.Same(back, host.Current);
    }

    /// <summary>Kauf bis x 250, Leihe ab x 251, im ganzen Eintrag (0x46CD7); y 21 gehört schon zum ersten Eintrag.</summary>
    [Theory]
    [InlineData(176, 0, false)]
    [InlineData(250, 0, false)]
    [InlineData(251, 0, true)]
    [InlineData(319, 15, true)]
    [InlineData(200, 15, false)]
    public void Linksklick_KaufOderLeihe(int x, int dy, bool loan)
    {
        var (host, screen, _) = Open();
        var i = Computer(host.View.Game);
        NoAction(host, Click(x, 36 + 16 * i + dy));
        Assert.Equal(loan ? TransferDialog.DialogKind.Loan : TransferDialog.DialogKind.Buy, screen.Dialog?.Kind);
        Assert.Same(host.View.Game.Transfers.TransferMarket.Listings[i], screen.Dialog!.Listing);
        Assert.Equal(0, TransferScreen.EntryAt(x, 21, 1));
        Assert.Equal(-1, TransferScreen.EntryAt(x, 20, 1));
    }

    /// <summary>Linksklick neben den Listen verlässt nur oberhalb von y 14 (0x46AAA–0x46AB0).</summary>
    [Theory]
    [InlineData(100, 13, true)]
    [InlineData(300, 0, true)]
    [InlineData(100, 14, false)]
    [InlineData(172, 100, false)]
    [InlineData(20, 235, false)]
    [InlineData(300, 215, false)]
    public void Linksklick_Daneben(int x, int y, bool leaves)
    {
        var (host, screen, back) = Open();
        host.Update(Click(x, y));
        Assert.Same(leaves ? back : screen, host.Current);
        Assert.Null(screen.Dialog);
    }

    /// <summary>„von“ und Verein, „aus“ bei Nationalspielern des Pools (Platz ab 180), bei einem Manager sein Name in Großbuchstaben (0x46BB2–0x46C70).</summary>
    [Fact]
    public void Herkunft()
    {
        var (game, i) = WithManagerListing();
        typeof(Manager).GetProperty(nameof(Manager.Name))!.SetValue(game.Managers[1], "Jörg");
        var market = game.Transfers.TransferMarket;
        Assert.Equal("von JÖRG", TransferScreen.OriginText(market, market.Listings[i]));
        var kinds = new HashSet<string>();
        for (var seed = 1; seed <= 100 && kinds.Count < 2; seed++)
        {
            var other = NewGame(seed).Transfers.TransferMarket;
            foreach (var l in other.Listings)
            {
                var index = other.Pool.Single(s => ReferenceEquals(s.Player, l.Player)).Index;
                var word = index >= 180 ? "aus " : "von ";
                kinds.Add(word);
                Assert.Equal(word + l.From.Name, TransferScreen.OriginText(other, l));
            }
        }
        Assert.Equal(2, kinds.Count);

        var (host, screen, _) = Open(game);
        host.Update(new InputState { MouseX = 250, MouseY = 36 + 16 * i + 3 });
        Assert.Equal("von JÖRG", screen.Status);
    }

    /// <summary>Leeres Gebot, 0 und Esc beenden den Vorgang ohne Meldung, Sperre und Aktion (0x472B3, 0x474EE, 0x47AED).</summary>
    [Theory]
    [InlineData("", false, false)]
    [InlineData("0", false, true)]
    [InlineData("000", true, false)]
    [InlineData("", true, true)]
    public void LeeresGebot_OhneMeldung(string text, bool fromManager, bool loan)
    {
        var (game, i) = WithManagerListing();
        if (!fromManager)
            i = Computer(game);
        var (host, screen, _) = Open(game);
        var listing = game.Transfers.TransferMarket.Listings[i];
        NoAction(host, Click(loan ? TransferScreen.EntryLoan(i) : TransferScreen.EntryBuy(i)));
        Assert.NotNull(screen.Dialog);
        Assert.Equal(0, screen.Dialog.Amount);
        NoAction(host, Typed(text));
        Assert.Null(screen.Dialog);
        Assert.False(screen.Message.Visible);
        Assert.False(TransferMarket.IsLocked(host.View.Game, host.View.Game.ActiveManager, listing));

        NoAction(host, Click(TransferScreen.EntryBuy(i)));
        NoAction(host, new InputState { Text = "5" });
        NoAction(host, Press(Key.Escape));
        Assert.Null(screen.Dialog);
        Assert.False(screen.Message.Visible);
    }

    /// <summary>[REMAKE] Vertragslose kosten nichts: Bei ihnen ist das leere Gebot ein Gebot über 0, kein Abbruch.</summary>
    [Fact]
    public void LeeresGebot_AufVertragslosen_Gilt()
    {
        var game = NewGame();
        var listing = game.Transfers.TransferMarket.Listings[Computer(game)];
        foreach (var free in new[] { true, false })
        {
            var dialog = TransferDialog.ForBuy(new TransferListing { Player = listing.Player, From = listing.From, Price = 0, IsFreeAgent = free }, loan: false);
            Assert.Equal(free ? TransferDialog.Outcome.Confirm : TransferDialog.Outcome.Cancel, dialog.Update(Press(Key.Enter), null!));
        }
    }

    /// <summary>Höchstens 7 Ziffern (0x47257), nur Ziffern, Rücktaste löscht.</summary>
    [Fact]
    public void Gebot_SiebenZiffern()
    {
        var (host, screen, _) = Open();
        NoAction(host, Click(TransferScreen.EntryBuy(Computer(host.View.Game))));
        NoAction(host, new InputState { Text = "12a34567890" });
        Assert.Equal(1_234_567, screen.Dialog!.Amount);
        NoAction(host, Press(Key.Backspace));
        Assert.Equal(123_456, screen.Dialog.Amount);
        NoAction(host, Click(100, 100)); // die Maus wirkt nicht
        Assert.Equal(123_456, screen.Dialog.Amount);
    }

    /// <summary>
    /// „nicht erlaubt (unfair) !“ ist ein Fragefenster mit dem Namen des Verkäufers, „Nie“ und „Nein“ (0x475DD–0x4764B). Beide Antworten
    /// führen zu „Ihr Angebot wurde abgelehnt.“ als Kurzmeldung, ohne Sperre (0x4764E–0x47AC6), und ändern nichts.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Unfair_FragtNieOderNein_DanachAbgelehnt_OhneSperre(bool right)
    {
        var (game, i) = WithManagerListing();
        var (host, screen, _) = Open(game);
        host.Update(Click(TransferScreen.EntryBuy(i)));
        host.Update(Typed("1"));
        Assert.False(screen.Message.Visible);
        Assert.Equal(TransferDialog.DialogKind.Unfair, screen.Dialog?.Kind);
        var question = screen.Dialog!.AsDialog();
        Assert.Equal(OriginalDialogKind.Question, question.Kind);
        Assert.Equal(game.Managers[1].Name, question.Title);
        Assert.Equal(["Dieser Betrag ist", "nicht erlaubt (unfair) !"], question.TextLines);
        Assert.Equal(("Nie", "Nein"), (question.LeftText, question.RightText));
        NoAction(host, Click(160, 120)); // nur die Knöpfe schließen
        Assert.NotNull(screen.Dialog);
        NoAction(host, Click(right ? OriginalDialog.RightButton : OriginalDialog.LeftButton));
        Assert.Null(screen.Dialog);
        Assert.Equal(TransferMarket.Message(TransferResult.Rejected), screen.Message.Lines);
        Assert.NotNull(screen.Message.Short);
        Assert.False(TransferMarket.IsLocked(host.View.Game, host.View.Game.ActiveManager, host.View.Game.Transfers.TransferMarket.Listings[i]));
    }

    /// <summary>Verkaufen ohne Rückfrage; nach drei eigenen Einträgen nennt die Kurzmeldung den Grund, auch vor „nur ausgeliehen“ (0x47027).</summary>
    [Fact]
    public void Verkaufen_OhneRueckfrage()
    {
        var (host, screen, _) = Open();
        void ClickPlayer(Player p, bool sold)
        {
            var row = TeamUi.Rows(Own(host)).ToList().IndexOf(p);
            OneAction(host, Click(60, 29 + 6 * row), changes: sold);
            Assert.Null(screen.Dialog);
        }
        Player Next() => TeamUi.Rows(Own(host)).First(p => !p.OnLoan && p.UnsolicitedOffer is null && !ShortMessageTexts.AnnouncedRetirement(p));

        var loaned = Next();
        loaned.SetLoan(true, loaned.Loan);
        ClickPlayer(loaned, sold: false);
        Assert.Equal(TransferMarket.Message(TransferResult.OnlyLoaned), screen.Message.Lines);
        Assert.NotNull(screen.Message.Short);
        for (var n = 0; n < 200 && screen.Message.Visible; n++)
            host.Update(Release);

        for (var k = 0; k < 3; k++)
        {
            var id = Next().Id;
            ClickPlayer(Next(), sold: true);
            Assert.Contains(host.View.Game.Transfers.TransferMarket.Listings, l => l.Player.Id == id);
            Assert.False(screen.Message.Visible);
        }
        ClickPlayer(TeamUi.Rows(Own(host)).First(p => p.OnLoan), sold: false);
        Assert.Equal(TransferMarket.Message(TransferResult.TooManyOwnListings), screen.Message.Lines);
    }

    /// <summary>
    /// Verhandlung: Die Zeilen nehmen den Klick samt Beschriftung an, x 3 bis 157; Laufzeit 11, Gehalt 8, Versicherung 6 Pixel hoch
    /// (0x4A63D–0x4A68A).
    /// </summary>
    [Theory]
    [InlineData(12, 0)]
    [InlineData(0, 80)]
    public void Verhandlung_KlickAufDieBeschriftung(int row, int argument)
    {
        var rect = ContractsScreen.DialogRect(row);
        var player = NewGame().Clubs[2].Players[0];
        for (var y = argument + 0x33; y <= argument + 0x50; y++)
            foreach (var x in new[] { 2, 3, 157, 158 })
            {
                var asked = 0;
                var dialog = new ContractDialog(player, rect, ContractFields.Open(2, 30_000), 0, () => 500, (f, _) => f,
                    () => { asked++; return NegotiationResult.Unfair; });
                dialog.Update(new InputState { MouseX = x, MouseY = y, LeftClick = true });
                var inside = x is 3 or 157;
                Assert.Equal(inside && y - argument is >= 0x35 and <= 0x47 ? 1 : 0, asked);
                Assert.Equal(inside && y - argument is >= 0x48 and <= 0x4D, dialog.Insured);
                Assert.Equal(inside && y - argument is >= 0x35 and <= 0x3F, dialog.YearsField.Contains(x, y));
            }
    }

    /// <summary>
    /// [ABWEICHUNG] Der versteckte Klick des Originals entfällt: Nach „nicht verhandlungsbereit“ bleibt die Eingabe gesperrt, auch mit der Maus
    /// auf (0 | 0).
    /// </summary>
    [Fact]
    public void Verhandlung_SperreGiltAuchBeiNullNull()
    {
        var dialog = new ContractDialog(NewGame().Clubs[2].Players[0], ContractDialog.Top, ContractFields.Open(2, 30_000), 0, () => 0,
            (f, years) => f with { Years = years ?? f.Years }, () => NegotiationResult.Unfair);
        dialog.Update(Click(dialog.YearsField));
        Assert.NotNull(dialog.Refusal);
        dialog.Update(Release);
        dialog.Update(new InputState { Text = "4", Keys = { Key.Enter } });
        Assert.Equal(2, dialog.Years);
    }

    /// <summary>Aufstellung: Linksklick oberhalb von y 14 verlässt den Bildschirm (0x40951–0x4095B), auch im Spiel.</summary>
    [Theory]
    [InlineData(13, true, false)]
    [InlineData(14, false, false)]
    [InlineData(13, true, true)]
    public void Aufstellung_LinksklickOben(int y, bool leaves, bool inMatch)
    {
        var (host, back) = Host();
        var screen = new LineupScreen(host, back) { InMatch = inMatch };
        host.Show(screen);
        host.Update(Click(160, y));
        Assert.Same(leaves ? back : screen, host.Current);
    }
}
