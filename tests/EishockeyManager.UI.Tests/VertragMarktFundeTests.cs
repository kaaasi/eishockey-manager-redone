using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „Verträge“, Transferliste, Spielerdaten und Verhandlung gegen em.exe. Erwartete Werte aus der Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_vertrag_markt.py</c> (Abschnitt je Test genannt).
/// </summary>
public class VertragMarktFundeTests
{
    private static (ScreenDriver Driver, Club Club) Start()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        foreach (var p in club.Players)
        {
            p.SetNotice(ContractNotice.None, 0);
            p.SetNegotiationLock(0);
            p.SetStrain(50);
        }
        return (d, club);
    }

    private static T Open<T>(ScreenDriver d, string tile) where T : Screen
    {
        d.OpenTile(tile);
        d.Move(300, 5);
        return Assert.IsType<T>(d.Host.Current);
    }

    private static int Row(Club club, Player p) => TeamUi.Rows(club).ToList().IndexOf(p);

    /// <summary>Farben der Schrift in einem Bereich (ohne die Fensterfüllung 4).</summary>
    private static byte[] Inks(ScreenDriver d, int x1, int x2, int y) =>
        [.. from yy in Enumerable.Range(y, 5) from x in Enumerable.Range(x1, x2 - x1 + 1)
            let c = d.Surface.Pixels[yy * Surface.Width + x] where c != 4 group c by c into g orderby g.Key select g.Key];

    /// <summary>[ORIGINAL] Abschnitt 1, Aufruf Datei 0x4A9FA: Das Gehalt nimmt höchstens sechs Ziffern.</summary>
    [Fact]
    public void Gehalt_HoechstensSechsZiffern()
    {
        var p = new Player { Name = "TEST", Role = PlayerRole.Forward };
        var dialog = new ContractDialog(p, ContractsScreen.DialogRect(24), ContractFields.Open(2, 30_000), 0, () => 0, (f, _) => f, () => null);
        dialog.Update(new InputState { MouseX = dialog.SalaryField.X + 2, MouseY = dialog.SalaryField.Y + 2, LeftClick = true });
        dialog.Update(new InputState { Text = "987654321" });
        dialog.Update(new InputState { Keys = { Key.Enter } });
        Assert.Equal(987_654, dialog.Salary);
    }

    /// <summary>[ORIGINAL] Abschnitt 2, Datei 0x04B85–0x04BDD: (+0x0E − 30) · 100 / 38 sind schon Pixel, im Balken auf 1 … 94 begrenzt.</summary>
    [Theory]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(40, 26)]
    [InlineData(49, 50)]
    [InlineData(60, 78)]
    [InlineData(68, 94)]
    public void Tendenzbalken_WertIstPixel(int score, int pixels)
    {
        var p = new Player { Name = "TEST", Role = PlayerRole.Forward };
        p.SetTrendScore(score, 0);
        Assert.Equal(pixels, PlayerInfoPopup.BarPixelLengths(p)[2]);
    }

    /// <summary>[ORIGINAL] Abschnitt 2, Datei 0x047F2–0x047FB: „Spiele“ hat auch beim Torhüter drei Spalten, „GTore“ eine.</summary>
    [GameDataFact]
    public void Spielerdaten_Torhueter_SpieleInDreiSpalten()
    {
        var (d, club) = Start();
        var popup = new PlayerInfoPopup();
        popup.Show(club.Players.First(p => p.Role == PlayerRole.Goalkeeper), 0);
        popup.Draw(d.Surface, d.Host.Assets);
        const int goals = 55 + 60, games = 55 + 67;
        foreach (var (center, inGoals) in new[] { (58, true), (117, false), (177, false) })
        {
            Assert.Equal(inGoals, Inks(d, 89 + center, 89 + center + 23, goals).Contains(TeamUi.DimColor));
            Assert.Contains(TeamUi.DimColor, Inks(d, 89 + center, 89 + center + 23, games));
        }
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 5, Datei 0x400E9–0x40118: Rechtsklick auf den Namen (34 &lt; x &lt; 96) eines Spielers zeigt die Spielerdaten, sonst
    /// verlässt er; danach steht die Liste wieder da.
    /// </summary>
    [GameDataTheory]
    [InlineData(35, 40, 1)]
    [InlineData(95, 40, 1)]
    [InlineData(60, 34, 0)]
    [InlineData(34, 40, null)]
    [InlineData(96, 40, null)]
    [InlineData(60, 215, null)]
    [InlineData(300, 100, null)]
    public void Vertraege_RechtsklickAufDenNamen(int x, int y, int? row)
    {
        var (d, club) = Start();
        var screen = Open<ContractsScreen>(d, "Verträge");
        d.RightClick(x, y);
        if (row is not { } r)
        {
            Assert.NotSame(screen, d.Host.Current);
            return;
        }
        Assert.Same(screen, d.Host.Current);
        var p = TeamUi.Rows(club)[r];
        Assert.Same(p, screen.Info.Player);
        Assert.Equal(PlayerDataWindow.PurchasePrice(p), screen.Info.Price);
        Assert.True(screen.Info.Context.ShowSalary);
        d.Click(PlayerInfoPopup.AhaButton.X + 3, PlayerInfoPopup.AhaButton.Y + 3);
        Assert.False(screen.Info.Visible);
        Assert.Same(screen, d.Host.Current);
        Assert.Null(screen.Negotiating);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 5, Datei 0x400AD–0x400BA und 0x400E0–0x40134: Der Linksklick verlässt nur oberhalb von y 14, dort überall; er verhandelt
    /// bis x 255 mit der Zeile (y − 29) / 6, zur Null hin gerundet (y 24 bis 34 ist Zeile 0).
    /// </summary>
    [GameDataTheory]
    [InlineData(100, 13, true, null)]
    [InlineData(300, 13, true, null)]
    [InlineData(100, 14, false, null)]
    [InlineData(300, 60, false, null)]
    [InlineData(256, 60, false, null)]
    [InlineData(100, 230, false, null)]
    [InlineData(200, 23, false, null)]
    [InlineData(200, 24, false, 0)]
    [InlineData(34, 34, false, 0)]
    [InlineData(34, 35, false, 1)]
    [InlineData(255, 60, false, 5)]
    public void Vertraege_Linksklick(int x, int y, bool leaves, int? row)
    {
        var (d, club) = Start();
        var screen = Open<ContractsScreen>(d, "Verträge");
        d.Click(x, y);
        Assert.Equal(leaves, !ReferenceEquals(screen, d.Host.Current));
        Assert.Same(row is { } r ? TeamUi.Rows(club)[r] : null, screen.Negotiating);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 3, Datei 0x41FB1–0x41FF1: Zeile in 0x10 (hört auf), 0x11 (Sperre 1 bis 99) oder 7 (bietet Verlängerung an), sonst in
    /// der Farbe der Art; ART eines Geliehenen in 0x13 (Datei 0x42057), „VERL.“ in 0x10 (Datei 0x422E3).
    /// </summary>
    [GameDataTheory]
    [InlineData("nichts", 9, 9, 9)]
    [InlineData("hört auf", 0x10, 0x10, 0x10)]
    [InlineData("Sperre 1", 0x11, 0x11, 0x11)]
    [InlineData("Sperre 99", 0x11, 0x11, 0x11)]
    [InlineData("Angebot", 7, 7, 7)]
    [InlineData("verletzt", 9, 9, 0x10)]
    [InlineData("verletzt, Sperre", 0x11, 0x11, 0x10)]
    [InlineData("geliehen", 0x13, 9, 9)]
    [InlineData("fremdes Gebot", 9, 9, 9)]
    public void Vertraege_ZeilenFarben(string state, int kind, int row, int status)
    {
        var (d, club) = Start();
        var p = club.Players.Last(q => q.Role == PlayerRole.Forward);
        Apply(d, p, state);
        Open<ContractsScreen>(d, "Verträge");
        var y = 29 + 6 * Row(club, p);
        Assert.Equal([(byte)kind], Inks(d, 7, 20, y));
        foreach (var (x1, x2) in new[] { (25, 78), (82, 92), (98, 106), (113, 118), (160, 170), (177, 210), (222, 260) })
            Assert.Equal([(byte)row], Inks(d, x1, x2, y));
        Assert.Equal([(byte)status], Inks(d, 123, 158, y));
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 3, Transferliste: Zeile in 0x10 (hört auf) oder 0x16 (unaufgefordertes Angebot, geht vor; Datei 0x4200C), eine Sperre
    /// zählt nicht; ART eines Geliehenen in 0x13; senkrechter Strich in 0x10 bei x 5 neben Verletzten (Datei 0x41F7B–0x41F9E).
    /// </summary>
    [GameDataTheory]
    [InlineData("nichts", 9, 9, false)]
    [InlineData("hört auf", 0x10, 0x10, false)]
    [InlineData("Sperre 1", 9, 9, false)]
    [InlineData("Angebot", 9, 9, false)]
    [InlineData("verletzt", 9, 9, true)]
    [InlineData("geliehen", 0x13, 9, false)]
    [InlineData("fremdes Gebot", 0x16, 0x16, false)]
    [InlineData("fremdes Gebot, hört auf", 0x16, 0x16, false)]
    [InlineData("fremdes Gebot, verletzt", 0x16, 0x16, true)]
    public void Transferliste_KaderFarben(string state, int kind, int row, bool injured)
    {
        var (d, club) = Start();
        var p = club.Players.Last(q => q.Role == PlayerRole.Forward);
        Apply(d, p, state);
        Open<TransferScreen>(d, "Transfer");
        var y = 29 + 6 * Row(club, p);
        Assert.Equal([(byte)kind], Inks(d, 7, 20, y));
        foreach (var (x1, x2) in new[] { (25, 78), (82, 92), (98, 130), (137, 142), (145, 154) })
            Assert.Equal([(byte)row], Inks(d, x1, x2, y));
        Assert.All(Enumerable.Range(y, 5), yy => Assert.Equal(injured ? 0x10 : 4, d.Surface.Pixels[yy * Surface.Width + 5]));
        Assert.Equal(4, d.Surface.Pixels[(y - 1) * Surface.Width + 5]);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 3, Datei 0x42281–0x422C3: STATUS ist „RESERVE“ (eingesetzt ohne Reihe), „IM TEAM“ (in einer Reihe) oder leer (gesund und
    /// nicht eingesetzt, +0x0A = 0).
    /// </summary>
    [GameDataTheory]
    [InlineData("in einer Reihe", "IM TEAM")]
    [InlineData("ohne Reihe", "RESERVE")]
    [InlineData("nicht eingesetzt", "")]
    public void Vertraege_Status(string state, string text)
    {
        var (d, club) = Start();
        var p = club.Players.First(q => state == "in einer Reihe" ? club.Lineup.Contains(q) : club.IsDressed(q) && !club.Lineup.Contains(q));
        if (state == "nicht eingesetzt")
            Assert.Equal(LineupResult.Undressed, club.Undress(p));
        Open<ContractsScreen>(d, "Verträge");
        var y = 29 + 6 * Row(club, p);
        var expected = new Surface();
        expected.Text(d.Host.Assets.Mini, 123, y, text, 1);
        for (var yy = y; yy < y + 5; yy++)
            for (var x = 120; x < 160; x++)
                Assert.Equal(expected.Pixels[yy * Surface.Width + x] != 0, d.Surface.Pixels[yy * Surface.Width + x] != 4);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 6, Datei 0x46064–0x4610B: Buchstabe der Art in 0x10 (Satz eines Landes) oder 0x16 (Spieler eines Managers); Name, Stärken
    /// und Alter des eigenen Spielers mit offenem Gebot in 0.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Transferliste_MarktFarben(bool bid)
    {
        var (d, _) = Start();
        var game = d.Host.View.Game;
        var market = game.Transfers.TransferMarket;
        var own = OfferForward(game, game.ActiveManager);
        for (var day = 0; bid && market.Bids.Count == 0; day++)
        {
            Assert.True(day < 500, "kein Gebot");
            game.Continue();
        }
        if (!bid)
            Assert.Empty(market.Bids);
        AssertMarketColours(d, blackPlayer: bid ? own : null);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 6, „anderer Manager mit Gebot“ (Zweig Datei 0x4608D): Farbe 0 gilt nur dem eigenen Spieler. Der eines anderen Managers
    /// behält auch mit offenem Gebot die Farbe der Art, nur der Buchstabe steht in 0x16.
    /// </summary>
    [GameDataFact]
    public void Transferliste_MarktFarben_GebotFuerAnderenManager()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup { DebCup = false };
        setup.Managers.Add(new ManagerSetup { Name = "EINS", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "ZWEI", Head = 1, ClubIndex = 5 });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        var market = game.Transfers.TransferMarket;
        var (first, second) = (game.Managers[0], game.Managers[1]);
        var foreign = OfferForward(game, second);
        for (var turn = 0; game.ActiveManager != first || market.Bids.All(b => b.Listing.Player != foreign); turn++)
        {
            Assert.True(turn < 1000, "kein Gebot");
            game.Continue();
        }
        d.Host.Show(new TransferScreen(d.Host, new MainMenuScreen(d.Host)));
        AssertMarketColours(d, blackPlayer: null);
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 6, „Nationalspieler“ (Datei 0x460C5–0x460E6): Der Buchstabe hängt am Satz des Landes. Poolplatz 179 trägt ihn, obwohl
    /// sein Index noch zur Liga zählt.
    /// </summary>
    [GameDataFact]
    public void Transferliste_MarktFarben_Poolplatz179()
    {
        var (d, _) = Start();
        var game = d.Host.View.Game;
        var market = game.Transfers.TransferMarket;
        var slot = market.Pool.Single(s => s.Index == 179);
        market.SetPoolClub(slot.Player, game.Clubs[NationalTeams.First]);
        var listing = new TransferListing { Player = slot.Player, From = game.Clubs[NationalTeams.First], Price = 30_000, FromPool = true };
        var listings = (List<TransferListing>)typeof(TransferMarket).GetField("_listings", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(market)!;
        listings.RemoveAll(l => l.Player == slot.Player);
        listings[^1] = listing;
        Assert.True(market.HasNationRecord(listing));
        Assert.False(market.IsNationalPlayer(listing));
        AssertMarketColours(d, blackPlayer: null);
        Assert.Equal([(byte)0x10], Inks(d, 181, 186, 40 + 16 * (listings.Count - 1)));
    }

    private static Player OfferForward(GameState game, Manager manager)
    {
        var club = game.Clubs[manager.ClubIndex];
        var p = club.Players.Last(q => q.Role == PlayerRole.Forward && TransferMarket.CanLeave(club, q));
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, p));
        return p;
    }

    /// <summary>
    /// Öffnet die Transferliste und prüft die Farben aller Einträge; nur <paramref name="blackPlayer"/> (eigener Spieler mit Gebot) steht in 0.
    /// </summary>
    private static void AssertMarketColours(ScreenDriver d, Player? blackPlayer)
    {
        if (d.Host.Current is not TransferScreen)
            Open<TransferScreen>(d, "Transfer");
        d.Move(300, 5);
        var market = d.Host.View.Game.Transfers.TransferMarket;
        for (var i = 0; i < market.Listings.Count; i++)
        {
            var l = market.Listings[i];
            var y = 40 + 16 * i;
            var c = TeamUi.RoleColor(l.Player.Role);
            var nation = market.Pool.Any(s => ReferenceEquals(s.Player, l.Player) && s.Club is >= NationalTeams.First and <= NationalTeams.Last);
            Assert.Equal([l.Seller is not null ? (byte)0x16 : nation ? (byte)0x10 : c], Inks(d, 181, 186, y));
            foreach (var (x1, x2) in new[] { (189, 246), (252, 286), (296, 313) })
                Assert.Equal([l.Player == blackPlayer ? (byte)0 : c], Inks(d, x1, x2, y));
            Assert.Equal([TeamUi.DimColor], Inks(d, 181, 230, y + 6));
        }
        Assert.Equal(blackPlayer is null ? 0 : 1, market.Listings.Count(l => l.Player == blackPlayer));
    }

    /// <summary>
    /// [ORIGINAL] Abschnitt 4, Datei 0x41C85–0x41CEB: Markierungslinien in 0x10 von x 7 bis zum rechten Rand der Hinweiszeile + 3, eine Zeile über
    /// der Schrift und eine darunter.
    /// </summary>
    [GameDataTheory]
    [InlineData("Aufstellung", 236)]
    [InlineData("Verträge", 258)]
    [InlineData("Transfer", 158)]
    public void Markierungslinien(string tile, int right)
    {
        var (d, _) = Start();
        d.OpenTile(tile);
        d.Move(60, 29 + 6 * 3 + 2);
        foreach (var y in new[] { 46, 52 })
        {
            var line = Enumerable.Range(0, Surface.Width).Where(x => d.Surface.Pixels[y * Surface.Width + x] == 0x10 && x is > 5 and < 262).ToArray();
            Assert.Equal(Enumerable.Range(7, right - 6), line);
        }
    }

    private static void Apply(ScreenDriver d, Player p, string state)
    {
        foreach (var part in state.Split(", "))
            switch (part)
            {
                case "hört auf": p.SetNotice(ContractNotice.Retiring); break;
                case "Sperre 1" or "Sperre": p.SetNegotiationLock(1); break;
                case "Sperre 99": p.SetNegotiationLock(99); break;
                case "Angebot": p.SetNotice(ContractNotice.Offered, 2); break;
                case "verletzt": p.SetInjuredGames(3); break;
                case "geliehen": p.SetLoan(true, null); break;
                case "fremdes Gebot": p.SetUnsolicitedOffer(d.Host.View.Game.Clubs[7]); break;
                default: Assert.Equal("nichts", part); break;
            }
    }
}
