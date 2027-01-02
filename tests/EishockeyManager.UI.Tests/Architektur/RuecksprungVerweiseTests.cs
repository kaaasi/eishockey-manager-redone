using System.Reflection;
using System.Runtime.CompilerServices;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Screens.Team;
using static EishockeyManager.UI.Tests.Architektur.TeamManagerSessionProbe;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Weiterarbeiten im offenen Bildschirm nach einem Rücksprung der Session (Ausnahme aus einer Aktion): Der Spielstand ist ein neues
/// Objekt mit denselben Werten. Jeder Fall läuft zweimal mit gleichem Startwert, einmal mit Rücksprung zwischen Öffnen und
/// Bestätigen; der gespeicherte Stand danach muss gleich sein (ohne Originaldaten).
/// </summary>
public sealed class RuecksprungVerweiseTests
{
    /// <summary>Eine gescheiterte Aktion: der Spielstand wird durch den Rückfallpunkt ersetzt.</summary>
    private static void Rollback(ScreenHost host)
    {
        var (game, before) = (host.View.Game, SaveGame.Save(host.View.Game));
        Assert.Throws<InvalidOperationException>(() => host.Session!.Do(_ => throw new InvalidOperationException("Probe")));
        Assert.NotSame(game, host.View.Game);
        Assert.Equal(before, SaveGame.Save(host.View.Game));
    }

    private static (ScreenHost Host, TransferScreen Screen) Open(GameState game)
    {
        game.ActiveManager.SetMoney(50_000_000);
        var (host, back) = Host(game);
        var screen = new TransferScreen(host, back);
        host.Show(screen);
        return (host, screen);
    }

    /// <summary>
    /// Spielt <paramref name="open"/> und <paramref name="answer"/> ohne und mit Rücksprung dazwischen; die Antwort muss den Stand
    /// ändern und in beiden Läufen denselben ergeben.
    /// </summary>
    private static void SameResult(Func<GameState> create, TransferDialog.DialogKind kind, Action<ScreenHost, TransferScreen> open,
        Action<ScreenHost, TransferScreen> answer)
    {
        byte[] Run(bool rollback)
        {
            var (host, screen) = Open(create());
            open(host, screen);
            Assert.Equal(kind, screen.Dialog?.Kind);
            if (rollback)
                Rollback(host);
            var before = SaveGame.Save(host.View.Game);
            answer(host, screen);
            var after = SaveGame.Save(host.View.Game);
            Assert.NotEqual(before, after);
            Assert.Empty(host.View.Game.Squads.ValidatePlayerIdentity());
            return after;
        }
        Assert.Equal(Run(false), Run(true));
    }

    private static void Confirm(ScreenHost host, TransferScreen screen) =>
        host.Update(screen.Dialog!.ConfirmButton.W > 0 ? Click(screen.Dialog.ConfirmButton) : Press(Key.Enter));

    private static void Cancel(ScreenHost host, TransferScreen screen) =>
        host.Update(screen.Dialog!.CancelButton.W > 0 ? Click(screen.Dialog.CancelButton) : Press(Key.Escape));

    private static Player Sellable(ScreenHost host) =>
        TeamUi.Rows(OwnClub(host)).First(p => p.Role == PlayerRole.Forward && !p.OnLoan && p.UnsolicitedOffer is null
            && !ShortMessageTexts.AnnouncedRetirement(p));

    private static void ClickSquad(ScreenHost host, Player p) =>
        host.Update(Click(50, TransferScreen.FirstRowY + TeamUi.Rows(OwnClub(host)).ToList().IndexOf(p) * TransferScreen.RowPitch + 2));

    private static int IndexOf(GameState game, Func<TransferListing, bool> match) =>
        game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => match(l));

    private static int ComputerListing(GameState game) =>
        IndexOf(game, l => l.Seller is null && !l.IsFreeAgent && !TransferMarket.IsLocked(game, game.ActiveManager, l));

    /// <summary>Gebot in Höhe des geforderten Betrags eintippen und abschicken (die Eingabe beginnt leer).</summary>
    private static InputState BidAsked(TransferScreen screen) =>
        new() { Text = screen.Dialog!.Price.ToString(System.Globalization.CultureInfo.InvariantCulture), Keys = { Key.Enter } };

    /// <summary>Verkauf ohne Rückfrage: Der Klick auf den Kader setzt den Spieler auch nach einem Rücksprung auf den Markt.</summary>
    [Fact]
    public void Verkauf()
    {
        static byte[] Run(bool rollback)
        {
            var (host, screen) = Open(NewGame());
            if (rollback)
                Rollback(host);
            var id = Sellable(host).Id;
            ClickSquad(host, Sellable(host));
            Assert.Null(screen.Dialog);
            Assert.Contains(host.View.Game.Transfers.TransferMarket.Listings, l => l.Player.Id == id);
            return SaveGame.Save(host.View.Game);
        }
        Assert.Equal(Run(false), Run(true));
    }

    /// <summary>Altstand vor A380 (Spieler steht auf dem Markt und im Kader): „Behalten“ holt ihn zurück.</summary>
    [Fact]
    public void Behalten() => SameResult(() =>
        {
            var game = NewGame();
            var club = game.Clubs[game.ActiveManager.ClubIndex];
            var player = club.Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.ActiveManager, player));
            club.WritablePlayers.Add(player);
            return game;
        }, TransferDialog.DialogKind.Sale,
        (host, _) => ClickSquad(host, host.View.Game.Transfers.TransferMarket.Listings.First(l => l.Seller is not null).Player), Cancel);

    /// <summary>
    /// Kauf: Rücksprung bei offenem Gebot, dann bei offener Verhandlung mit eingegebener Laufzeit; die Eingabe bleibt stehen, der
    /// Spieler kommt in den Kader.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Kauf(bool atBid, bool atContract)
    {
        byte[] Run(bool first, bool second)
        {
            var (host, screen) = Open(NewGame(2)); // Saat 2: Der Verkäufer nimmt die Forderung an (unter 1–11 auch 1, 5, 6, 9 und 11)
            var i = ComputerListing(host.View.Game);
            Assert.True(i >= 0);
            var id = host.View.Game.Transfers.TransferMarket.Listings[i].Player.Id;
            host.Update(Click(TransferScreen.EntryBuy(i)));
            if (first)
                Rollback(host);
            host.Update(BidAsked(screen));
            Assert.NotNull(screen.Contract);
            host.Update(Click(screen.Contract.YearsField));
            host.Update(new InputState { Text = "2", Keys = { Key.Enter } });
            Assert.Equal(2, screen.Contract.Years);
            if (second)
                Rollback(host);
            host.Update(Press(Key.Enter));
            Assert.Null(screen.Contract);
            Assert.Contains(OwnClub(host).Players, p => p.Id == id);
            Assert.Empty(host.View.Game.Squads.ValidatePlayerIdentity());
            return SaveGame.Save(host.View.Game);
        }
        Assert.Equal(Run(false, false), Run(atBid, atContract));
    }

    /// <summary>
    /// Rücksprung bei offener Verhandlung: Der Dialog fragt Versicherung und Forderung zum neu aufgelösten Kauf, nicht zum Kauf des alten
    /// Stands. Der Spieler des neuen Stands wird danach stärker; nur er bestimmt den Preis.
    /// </summary>
    [Fact]
    public void Kauf_AbfragenDesDialogsAmNeuenStand()
    {
        var (host, screen) = Open(NewGame(2)); // Saat 2: Der Verkäufer nimmt die Forderung an (unter 1–11 auch 1, 5, 6, 9 und 11)
        var i = ComputerListing(host.View.Game);
        var old = host.View.Game.Transfers.TransferMarket.Listings[i].Player;
        host.Update(Click(TransferScreen.EntryBuy(i)));
        host.Update(BidAsked(screen));
        var dialog = screen.Contract;
        Assert.NotNull(dialog);
        host.Update(Click(dialog.InsuranceField));
        var before = dialog.Insurance;
        Assert.True(before > 0);
        host.Update(Click(dialog.InsuranceField));
        Assert.Equal(0, dialog.Insurance);

        Rollback(host);
        var player = host.View.Game.Squads.FindPlayer(old.Id)!;
        Assert.NotSame(old, player);
        player.With(condition: player.Condition + 20, technique: player.Technique + 20);
        host.Update(Click(dialog.InsuranceField));
        Assert.Same(dialog, screen.Contract);
        Assert.True(dialog.Insurance > before, $"Versicherung {dialog.Insurance}, vor dem Rücksprung {before}");
    }

    /// <summary>
    /// Sponsorzuschuss nach einer Leihe (gewürfelt 1 zu 7): „Aber immer!“ bucht nach dem Rücksprung auf das Konto des neuen Stands.
    /// Der Aufbau sucht den Zuschuss über Startwerte, mit Abbruch nach 200 Versuchen.
    /// </summary>
    [Fact]
    public void Zuschuss()
    {
        static bool Loan(ScreenHost host, TransferScreen screen)
        {
            var i = ComputerListing(host.View.Game);
            if (i < 0)
                return false;
            host.Update(Click(TransferScreen.EntryLoan(i)));
            host.Update(BidAsked(screen));
            return screen.Dialog?.Kind == TransferDialog.DialogKind.Subsidy;
        }
        for (var seed = 1; seed <= 200; seed++)
        {
            var (probe, probeScreen) = Open(NewGame(seed));
            if (!Loan(probe, probeScreen))
                continue;
            SameResult(() => NewGame(seed), TransferDialog.DialogKind.Subsidy, (host, screen) => Loan(host, screen), Confirm);
            return;
        }
        Assert.Fail("Kein Zuschuss in 200 Startwerten");
    }

    /// <summary>
    /// Gebot auf den eigenen Markt-Platz (Zeitleiste, Abbruch nach 500 Tagen): Annehmen und Ablehnen wirken nach dem Rücksprung.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Gebot(bool accept)
    {
        var game = NewGame(managers: 1);
        var player = game.Clubs[game.ActiveManager.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, game.ActiveManager, player));
        for (var day = 0; game.Transfers.TransferMarket.Bids.All(b => b.Listing.Player != player) && day < 500 && game.Seasons.Phase == SeasonPhase.Running; day++)
            game.Continue();
        Assert.Contains(game.Transfers.TransferMarket.Bids, b => b.Listing.Player == player);
        var saved = SaveGame.Save(game);
        SameResult(() => SaveGame.Load(saved).Game!, TransferDialog.DialogKind.Bid,
            (host, _) => host.Update(Click(TransferScreen.EntryBuy(IndexOf(host.View.Game, l => l.Player.Id == player.Id)))),
            accept ? Confirm : Cancel);
    }

    /// <summary>Unaufgefordertes Angebot: „Verkaufen“ wirkt nach dem Rücksprung.</summary>
    [Fact]
    public void Angebot() => SameResult(() =>
        {
            var game = NewGame();
            var player = game.Clubs[game.ActiveManager.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
            player.SetUnsolicitedOffer(game.Clubs.First(c => c.Index != game.ActiveManager.ClubIndex && !game.Seasons.IsClubManaged(c.Index)));
            return game;
        }, TransferDialog.DialogKind.Offer,
        (host, _) => ClickSquad(host, OwnClub(host).Players.First(p => p.UnsolicitedOffer is not null)), Confirm);

    /// <summary>Frage an den verkaufenden Manager: „Na gut.“ schließt die Leihe ab, „Nein !“ sperrt das Gebot.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Verkaeuferfrage(bool accept) => SameResult(() =>
        {
            var game = NewGame();
            var seller = game.Managers[1];
            var player = game.Clubs[seller.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan);
            Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, seller, player));
            return game;
        }, TransferDialog.DialogKind.Seller,
        (host, screen) =>
        {
            host.Update(Click(TransferScreen.EntryLoan(IndexOf(host.View.Game, l => l.Seller is not null))));
            host.Update(BidAsked(screen));
        }, accept ? Confirm : Cancel);

    /// <summary>
    /// Zu einem anderen Spielstand gibt es den Spieler des offenen Fensters nicht: Das Fenster schließt, die Eingabe ändert nichts.
    /// </summary>
    [Fact]
    public void Verkauf_SpielerFehlt_SchliesstDasFenster()
    {
        var (host, screen) = Open(NewGame());
        var player = Sellable(host);
        player.SetUnsolicitedOffer(host.View.Game.Clubs.First(c => c.Index != host.View.Game.ActiveManager.ClubIndex
            && !host.View.Game.Seasons.IsClubManaged(c.Index)));
        ClickSquad(host, player);
        Assert.Equal(TransferDialog.DialogKind.Offer, screen.Dialog?.Kind);
        var other = SaveGame.Load(SaveGame.Save(host.View.Game)).Game!;
        var club = other.Clubs[other.ActiveManager.ClubIndex];
        club.WritablePlayers.Remove(club.Players.Single(p => p.Id == player.Id));
        host.Session!.Replace(other);
        NoAction(host, Press(Key.Enter));
        Assert.Null(screen.Dialog);
    }

    /// <summary>
    /// Verhandlungen am Saisonende: Rücksprung während der ersten; danach folgt die des zweiten Managers mit dem Spieler des neuen
    /// Stands (vorher fiel sie aus, weil die Liste neue, die Warteschlange alte Spieler hielt).
    /// </summary>
    [Fact]
    public void VertraegeAmSaisonende()
    {
        byte[] Run(bool rollback)
        {
            var (host, back) = Host();
            var game = host.View.Game;
            var players = game.Managers
                .Select(m => game.Clubs[m.ClubIndex].Players.First(p => p.Role == PlayerRole.Forward && !p.OnLoan)).ToList();
            foreach (var p in players)
                p.With(contractYears: 0, notice: ContractNotice.Offered, noticeYears: 1);
            var screen = Assert.IsType<ContractsScreen>(ContractsScreen.ForSeasonEnd(host, () => back));
            host.Show(screen);
            if (rollback)
                Rollback(host);
            host.Update(Press(Key.Enter)); // „Mach' ich!“
            for (var guard = 0; screen.Dialog is null && guard < 10; guard++)
                host.Update(Click(160, 120)); // Meldungen schließen
            Assert.Equal(players[1].Id, screen.Negotiating?.Id);
            Assert.Contains(screen.Negotiating!, host.View.Game.Clubs[host.View.Game.Managers[1].ClubIndex].Players);
            host.Update(Press(Key.Escape)); // „Abbruch“: der Spieler geht
            return SaveGame.Save(host.View.Game);
        }
        Assert.Equal(Run(false), Run(true));
    }

    /// <summary>
    /// Automatisches Speichern: Nach einem Rücksprung ist die Rückkehr ins Hauptmenü derselbe Zug und zählt nicht; ein ersetzter Stand
    /// (Laden) ist ein neuer Zug. Zähler vor dem Rücksprung 10: der nächste gezählte Zug schreibt.
    /// </summary>
    [Fact]
    public void AutomatischesSpeichern_ZaehltDenZugNichtNeu()
    {
        var folder = Directory.CreateTempSubdirectory("em-ruecksprung-");
        try
        {
            var (host, _) = Host();
            var context = SaveContext.For(host);
            (context.Directory, context.AutoSaveOverride) = (folder.FullName, true);
            for (var i = AutoSave.InitialCounter; i < AutoSave.Interval; i++)
            {
                if (i > AutoSave.InitialCounter)
                    host.Session!.Replace(SaveGame.Load(SaveGame.Save(host.View.Game)).Game!);
                AutoSave.OnMainMenu(host);
            }
            Assert.Equal(0, context.AutoSaveWrites);

            Rollback(host);
            Assert.False(AutoSave.OnMainMenu(host));
            Assert.Equal(0, context.AutoSaveWrites);

            host.Session!.Replace(SaveGame.Load(SaveGame.Save(host.View.Game)).Game!);
            Assert.True(AutoSave.OnMainMenu(host));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Zug des Bundestrainers („nur Weltkugel“): Schaltet er „automatisch aufstellen“ ab, bleibt es nach einem Rücksprung beim
    /// nächsten Aufbau des Hauptmenüs aus. [ORIGINAL] Nur der Zuganfang holt die gesicherte Einstellung (Datei 0x55599), die Rückkehr
    /// ins Menü nicht (Datei 0x45961 → 0x44FBD).
    /// </summary>
    [Fact]
    public void Hauptmenue_RuecksprungBeginntDenZugNichtNeu()
    {
        var game = NewGame(managers: 1, worldOnly: true);
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        game.Continue(); // Sprung zur WM, Ernennung
        game.National.AutoNominate();
        var (host, back) = Host(game);
        var menu = new MainMenuScreen(host);
        host.Show(menu);
        Assert.True(game.National.NationalCoachMenu);
        Assert.True(game.National.NationalCoach!.AutoLineupEnabled);
        host.Show(back);
        host.Actions.Do(g => g.National.NationalCoach!.SwitchOffAutoLineup());
        var before = SaveGame.Save(game);

        Rollback(host);
        host.Show(menu);

        Assert.False(host.View.Game.National.NationalCoach!.AutoLineupEnabled);
        Assert.Equal(before, SaveGame.Save(host.View.Game));
    }

    // ---------- Vollständigkeit: alle Felder der Oberfläche mit Verweisen in den Spielkern ----------

    /// <summary>
    /// Jedes Feld der Oberfläche, dessen Typ auf eine Klasse oder Struktur des Spielkerns zeigt, mit der Begründung, warum es einen
    /// Rücksprung verträgt. Ein neues Feld braucht einen Eintrag.
    /// </summary>
    private static readonly Dictionary<string, string> KnownFields = new()
    {
        // Neu aufgelöst, sobald GameView.Version wechselt bzw. über die ID beim Zugriff
        ["Team.TransferDialog.Listing"] = Resolved,
        ["Team.TransferDialog.Bid"] = Resolved,
        ["Team.TransferDialog.Player"] = Resolved,
        ["Team.TransferDialog.Offer"] = Resolved,
        ["Team.TransferDialog.Subsidy"] = Resolved,
        ["Team.TransferDialog.Question"] = Resolved,
        ["Team.TransferScreen._purchase"] = Resolved,
        ["Team.ContractsScreen._renewals"] = Resolved,
        ["Team.ContractsScreen._renewal"] = Resolved,
        // Nur Anzeige: kein Verweis geht in eine Aktion
        ["Team.ContractDialog.Player"] = DisplayOnly, // Name und Prüfung des Alters; Aktionen lösen über die ID auf
        ["Team.ContractDialog.Fields"] = DisplayOnly, // unveränderliche Zahlen des Fensters, kein Verweis in den Spielstand
        ["Team.ContractsScreen._picture"] = DisplayOnly,
        ["Team.PlayerInfoPopup._player"] = DisplayOnly,
        ["Team.TransferScreen._drawnListings"] = DisplayOnly,
        ["Competitions.EuropeanCupScreen._fixed"] = DisplayOnly,
        ["Competitions.WorldCupScreen._fixed"] = DisplayOnly,
        ["Competitions.WorldCupScreen._dayRows"] = DisplayOnly,
        ["Competitions.PromotionRoundPage.Table"] = DisplayOnly,
        ["MatchDayScreen._steps"] = DisplayOnly,
        ["SeasonEndScreen._messages"] = DisplayOnly,
        ["SeasonEndSummaryScreen._messages"] = DisplayOnly,
        ["SeasonEndTrophyScreen._trophy"] = DisplayOnly,
        ["Statistics.PlayerStatisticsScreen+Row.Entry"] = DisplayOnly,
        ["ManagerArea.NewsBar+StrongBox.Newest"] = DisplayOnly,
        ["ManagerArea.NewsBar+StrongBox.Oldest"] = DisplayOnly,
        // Werte ohne Verweis in den Spielstand oder Folge der Session
        ["ManagerArea.AdvertisingScreen._slot"] = ValueOnly,
        ["ManagerArea.AdvertisingScreen._renewal"] = ValueOnly,
        ["ManagerArea.StadiumScreen._quote"] = ValueOnly,
        ["SetupScreen._setup"] = ValueOnly,
        ["SetupScreen._rows"] = ValueOnly,
        ["Statistics.HighscoreScreen.Table"] = ValueOnly,
        ["Statistics.HighscoreStore._tables"] = ValueOnly,
        ["Live.LiveMatchScreen._view"] = ValueOnly,
        ["Live.LiveSession._view"] = ValueOnly,
        // Live-Tag: ein Rücksprung bricht den Tag ab (LiveRun.Abort), danach rechnet der Bildschirm nicht mehr
        // Gitter wie beim Aufbau: geht in Aktionen; einen Spieler hält es nur nach Rechtsklick im Live-Spiel (fremder in der Torzelle)
        ["Team.LineupScreen._grid"] = LiveDay,
        ["Live.LiveBoards._drawn"] = LiveDay,
        ["Live.LiveBoards._computed"] = LiveDay,
        ["Live.LiveBoards._reached"] = LiveDay,
        ["Live.LiveGoalNotice.Current"] = LiveDay,
        ["Live.LiveMatchScreen._clock"] = LiveDay,
        ["Live.LiveMatchScreen._shootoutMatch"] = LiveDay,
        ["Live.LivePenaltyScreen._home"] = LiveDay,
        ["Live.LivePenaltyScreen._away"] = LiveDay,
        ["Live.LiveReporter._options"] = LiveDay,
        ["Live.LiveReporter._shared"] = LiveDay,
        ["Live.LiveReporter._wink"] = LiveDay,
        ["Live.LiveSession._run"] = LiveDay,
        ["Live.LiveSession._shown"] = LiveDay,
        ["Live.LiveSession._noticeBoard"] = LiveDay,
    };

    private const string Resolved = "neu aufgelöst";
    private const string DisplayOnly = "nur Anzeige";
    private const string ValueOnly = "Wert";
    private const string LiveDay = "Live-Tag";

    /// <summary>
    /// Die Liste oben ist vollständig (Reflexion über alle Typen der Oberfläche; die Session selbst halten nur Host und
    /// Vergleichsschlüssel). Verweise in Lambdas (<c>Func</c>- und <c>Action</c>-Felder) sieht die Reflexion nicht.
    /// </summary>
    [Fact]
    public void AlleFelderMitVerweisenSindEingeordnet()
    {
        IEnumerable<Type> Leaves(Type t) => t.IsArray ? Leaves(t.GetElementType()!)
            : t.IsGenericType ? t.GetGenericArguments().SelectMany(Leaves) : [t];
        var fields = typeof(Screen).Assembly.GetTypes()
            .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute)) && !t.Name.Contains('<'))
            .SelectMany(t => t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(f => !typeof(Delegate).IsAssignableFrom(f.FieldType))
            .Where(f => Leaves(f.FieldType).Any(t => CoreAssemblies.All.Contains(t.Assembly) && !t.IsEnum && t != typeof(GameSession)))
            .Select(f => f.DeclaringType!.FullName!.Replace("EishockeyManager.UI.Screens.", "", StringComparison.Ordinal) + "."
                + (f.Name.StartsWith('<') ? f.Name[1..f.Name.IndexOf('>')] : f.Name))
            .Order(StringComparer.Ordinal).ToList();
        Assert.Equal(KnownFields.Keys.Order(StringComparer.Ordinal), fields);
    }
}
