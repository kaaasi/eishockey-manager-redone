using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Transfer (Hauptmenü → Mannschaft → Transfer). Vermessen aus dem UI-Video (ca. 10:57–11:20):
/// links der eigene Kader (ART NAME SP STÄRKEN TO E), rechts die Transferliste mit Kaufpreis (K) und Leihgebühr (L),
/// unten Kontostand, Schulden, Anlagen, Saldo und der Knopf „Talent“.
/// </summary>
/// <remarks>
/// Bedienung [ORIGINAL] (Datei 0x46A97–0x4710E): Linksklick auf einen Eintrag der Transferliste = kaufen (bis x 250) oder leihen (rechts davon),
/// auf den eigenen Eintrag = zurückholen bzw. Angebot ansehen, auf einen Spieler des Kaders = ohne Rückfrage auf den Markt, oberhalb von y 14 =
/// verlassen; Rechtsklick auf einen Spieler (Kader oder Liste) = Spielerdaten, sonst = verlassen.
/// </remarks>
public sealed class TransferScreen : Screen
{
    public static readonly Rect SquadWindow = new(1, 14, 168, 209);
    public static readonly Rect ListWindow = new(175, 14, 144, 209);
    public const int HeaderY = 19; // [ORIGINAL] vermessen an DOSBox `pixel_transfer`
    public const int FirstRowY = 29;
    public const int RowPitch = 6;

    /// <summary>Grundlinie der Zeile unter dem Kader. [ORIGINAL] Datei 0x46A6C und 0x46CB2.</summary>
    public const int StatusBaseline = 0xD8;

    public const int ListHeaderY = 30;
    public const int FirstEntryY = 40;
    public const int EntryPitch = 16;
    public const int ListLeft = 181;
    public const int ListRight = 313;

    public static readonly Rect TalentButton = new(261, 226, Widgets.ButtonWidth, Widgets.ButtonHeight);

    // [ORIGINAL] Datei 0x46AB5–0x46AEA: Eintrag = (y − 0x24) / 16, nur x > 0xAF.
    private const int EntriesX = 176, EntriesY = 36;

    /// <summary>Letzte Spalte, in der ein Klick auf einen Eintrag kauft; rechts davon leiht er. [ORIGINAL] Datei 0x46CD7.</summary>
    private const int LastBuyX = 250;

    /// <summary>Linksklicks mit kleinerem y verlassen den Bildschirm. [ORIGINAL] Datei 0x46AA5–0x46AB2.</summary>
    public const int LeaveBelowY = 14;

    /// <summary>Teil eines Eintrags, in dem ein Linksklick kauft (Name, Stärken und Kaufpreis).</summary>
    public static Rect EntryBuy(int i) => new(EntriesX, EntriesY + EntryPitch * i, LastBuyX - EntriesX + 1, EntryPitch);

    /// <summary>Teil eines Eintrags, in dem ein Linksklick leiht (Alter und Leihgebühr).</summary>
    public static Rect EntryLoan(int i) => new(LastBuyX + 1, EntriesY + EntryPitch * i, Surface.Width - LastBuyX - 1, EntryPitch);

    /// <summary>
    /// Eintrag der Transferliste an der Stelle oder −1. [ORIGINAL] Die Teilung läuft zur Null hin (idiv, Datei 0x46ABF): y 21 bis 51 gehört
    /// zum ersten Eintrag.
    /// </summary>
    public static int EntryAt(int x, int y, int count)
    {
        if (x < EntriesX || y <= EntriesY - EntryPitch)
            return -1;
        var entry = (y - EntriesY) / EntryPitch;
        return entry < count ? entry : -1;
    }

    /// <summary>Zeile des Kaders an der Stelle oder −1 (Rechnung der Hinweiszeile 0x41683, Aufruf Datei 0x46A83: bis x 155).</summary>
    public static int SquadRowAt(int x, int y, int count)
    {
        var layout = PlayerListLayout.TransferList(count);
        return PlayerHintLine.Column(layout, x) < 0 ? -1 : PlayerHintLine.Row(layout, y);
    }

    private readonly Screen _back;
    private readonly MessageBox _message;
    private readonly PlayerInfoPopup _info = new();
    private TransferDialog? _dialog;
    private readonly Queue<string[]> _messages = new();
    // Kauf nach der Annahme: Vertragsverhandlung 0x4A1DB (Aufruf 0x4786A), dann Abschluss oder „findet nicht statt“.
    private TransferPurchase? _purchase;
    private ContractDialog? _contract;
    private int _mouseX = -1, _mouseY = -1;
    private StatusLine? _statusBehindWindow;
    private int _version; // Stand der Session, zu dem Fenster und Kauf gehören

    public TransferScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _version = host.View.Version;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    /// <summary>Spielstand für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private GameState Game => Host.View.Game;
    private Manager Manager => Game.ActiveManager;
    private Club Club => TeamUi.OwnClub(Host.View);
    private TransferMarket Market => Game.Transfers.TransferMarket;

    /// <summary>Offener Dialog (Kauf, Leihe, Verkauf, Gebot, Talentsuche) oder null.</summary>
    public TransferDialog? Dialog => _dialog;

    public PlayerInfoPopup Info => _info;

    /// <summary>Verhandlungsfenster nach einem angenommenen Kauf (oder null).</summary>
    public ContractDialog? Contract => _contract;

    /// <summary>Text der Statuszeile unter der Maus (Herkunft eines Markt-Spielers bzw. Hinweiszeile 0x41683 des Kaders).</summary>
    public string? Status => (WindowOpen ? _statusBehindWindow : StatusUnderMouse(Club, TeamUi.Rows(Club), Market.Listings))?.Text;

    /// <summary>
    /// Steht ein Fenster über der Liste? [ORIGINAL] Die Fenster haben eigene Warteschleifen; Herkunfts- und Hinweiszeile zeichnet nur die Schleife
    /// der Liste (Datei 0x46A83, 0x46BB2–0x46CC8). Darunter bleibt deshalb die Zeile vom Augenblick des Klicks stehen (<c>file40_08</c>).
    /// </summary>
    private bool WindowOpen => _dialog is not null || _contract is not null || _info.Visible || _message.Visible;

    /// <summary>Offene Meldung (z. B. „Der Transfer findet nicht statt.“).</summary>
    public MessageBox Message => _message;

    /// <summary>
    /// [REMAKE] Offenes Fenster und laufenden Kauf nach einem Wechsel des Spielstandobjekts (Rücksprung der Session) neu auflösen; was
    /// es im neuen Stand nicht gibt, schließt. Vor jeder Eingabe und jedem Bild; ändert nur den Bildschirm.
    /// </summary>
    private void Reattach(GameView view)
    {
        if (view.Version == _version)
            return;
        _version = view.Version;
        if (_dialog is { } dialog && (view.GameOrNull is not { } game || !dialog.Reattach(game)))
            _dialog = null;
        if (_purchase is { } purchase && (_purchase = view.GameOrNull?.Find(purchase)) is null)
            _contract = null;
    }

    // A731: Öffnen ändert keinen Zustand; das Angebotsfenster erscheint erst beim Anklicken (OpenBid, Datei 0x47347).
    private void OpenBid(GameActions actions, TransferBid bid)
    {
        actions.Transfers.RollBid(bid); // [ORIGINAL] Wurf der Höhe beim Anklicken (Datei 0x47347–0x47379)
        _dialog = TransferDialog.ForBid(bid);
    }

    /// <summary>
    /// Texte der Transferliste, die das Original über die Kurzmeldung 0x0C0B8 zeigt (ohne Knopf, schließt von selbst):
    /// [ORIGINAL] Datei 0x46A4D „genug Geld“, 0x47106 „Schon 3 Spieler auf“, 0x472EC und 0x47AAE „wurde abgelehnt“, 0x47A80 „findet nicht
    /// statt“, 0x47B11 „bereits abgelehnt“ (die sieben Aufrufe im Bereich 0x465F1), 0x47106 auch „nur ausgeliehen“ (Sprung aus 0x470F4) und
    /// 0x42CE3 „Schon 11 Mann auf“.
    /// [APPROX] Alle übrigen Meldungen (angenommen, Kader voll, Vertrag) gehen im Original
    /// nicht über 0x0C0B8; sie bleiben Meldungsfenster mit Klick. Die Kurzmeldung „Dieser Spieler hört am Saisonende auf.“ (Datei 0x46DEF)
    /// hängt nicht am Ergebnis, sie kommt schon beim Klick auf den Spieler (<see cref="ClickSquad"/>).
    /// </summary>
    private static readonly TransferResult[] ShortResults =
    [
        TransferResult.NotEnoughMoney, TransferResult.TooManyOwnListings, TransferResult.MarketFull, TransferResult.Rejected,
        TransferResult.AlreadyRejected, TransferResult.Impossible, TransferResult.OnlyLoaned,
    ];

    private static readonly string[][] ShortTexts = ShortResults.Select(TransferMarket.Message).ToArray();

    /// <summary>Meldet die Transferliste dieses Ergebnis als Kurzmeldung (0x0C0B8)?</summary>
    public static bool IsShortMessage(TransferResult result) =>
        ShortTexts.Any(t => t.AsSpan().SequenceEqual(TransferMarket.Message(result)));

    private void Say(params string[] lines)
    {
        if (ShortTexts.Any(t => t.AsSpan().SequenceEqual(lines)))
            _message.ShowShort(lines[0], lines[1]);
        else
            _message.Show(lines);
    }

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        Reattach(actions.View);
        TrackHoverEntry();
        if (!WindowOpen)
            _statusBehindWindow = StatusUnderMouse(Club, TeamUi.Rows(Club), Market.Listings);
        if (_message.Update(input))
        {
            if (!_message.Visible && _messages.TryDequeue(out var lines))
                Say(lines);
            return;
        }
        if (_info.Update(input))
            return;
        if (_contract is not null)
        {
            UpdateContract(input, actions);
            return;
        }
        if (_dialog is not null)
        {
            switch (_dialog.Update(input, Assets))
            {
                case TransferDialog.Outcome.Confirm:
                    Confirm(actions, _dialog);
                    break;
                case TransferDialog.Outcome.Cancel:
                    Cancel(actions, _dialog);
                    break;
            }
            return;
        }

        var x = input.MouseX;
        var y = input.MouseY;
        var listings = Market.Listings;
        var rows = TeamUi.Rows(Club);
        // Der Rechtsklick geht vor: Kommen beide Tasten im selben Bild, zeigt er nur die Daten, der Linksklick verkauft oder kauft nichts.
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            if (input.Pressed(Key.Escape) || !ShowPlayerData(rows, listings, x, y))
                Leave(actions);
            return;
        }
        if (!input.LeftClick)
            return;

        // [ORIGINAL] em.exe Datei 0x468C1: Der Knopf „Talent“ wertet nur aus, solange keine Suche läuft (Zähler 0);
        // sonst fällt der Klick durch.
        if (TalentButton.Contains(x, y) && Game.Finance(Manager).TalentSearch is null)
        {
            _dialog = TransferDialog.ForTalent(Manager, Game.Finances.TalentSearchPrice(Manager));
            return;
        }

        if (EntryAt(x, y, listings.Count) is var entry and >= 0)
            ClickEntry(actions, listings[entry], loan: x > LastBuyX);
        else if (SquadRowAt(x, y, rows.Count) is var row and >= 0)
            ClickSquad(actions, rows[row]);
        else if (y < LeaveBelowY)
            Leave(actions);
    }

    /// <summary>
    /// Rechtsklick auf einen Spieler: Spielerdaten-Fenster 0x041AC (Kader Datei 0x46DA7, Transferliste Datei 0x46CFD–0x46D06) mit Sichtbarkeit
    /// nach Verein: In der Transferliste öffnet es wie in der Rangliste als Satz 4 ohne Verein, das Gehalt bleibt also auch beim selbst angebotenen
    /// Spieler verborgen (<see cref="Statistics.PlayerStatisticsScreen.OpenPlayerData"/>). False, wenn dort kein Spieler steht.
    /// </summary>
    private bool ShowPlayerData(IReadOnlyList<Player> rows, IReadOnlyList<TransferListing> listings, int x, int y)
    {
        if (SquadRowAt(x, y, rows.Count) is var row and >= 0)
            return Statistics.PlayerStatisticsScreen.OpenPlayerData(_info, Game, rows[row]);
        if (EntryAt(x, y, listings.Count) is var entry and >= 0)
        {
            var l = listings[entry];
            _info.Show(l.Player, l.Price,
                PlayerDataContext.Create(Game, l.Player, l.IsFreeAgent ? null : l.From, Club, Manager.Level) with { SameClub = false });
            return true;
        }
        return false;
    }

    /// <summary>
    /// Linksklick auf einen Eintrag der Transferliste. Der eigene Markt-Platz steht außerhalb des Kaders: [ORIGINAL] Datei 0x47331 mit offenem
    /// Gebot (+0x09 Bit 0x80) das Angebotsfenster, sonst zurück in den Kader (0x474E4 → 0x477A9, <c>TransferMarket.Withdraw</c>). Bei fremden
    /// Plätzen prüft das Anklicken die Sperre nach einem abgelehnten Gebot (Datei 0x47140, Meldung 0x47B01).
    /// </summary>
    private void ClickEntry(GameActions actions, TransferListing l, bool loan)
    {
        if (l.Seller == Manager)
        {
            if (Market.Bids.FirstOrDefault(b => b.Listing == l) is { } bid)
                OpenBid(actions, bid);
            else if (actions.Transfers.Withdraw(l) is var back && back != TransferResult.Accepted)
                Say(TransferMarket.Message(back));
        }
        else if (TransferMarket.IsLocked(Game, Manager, l))
            Say(TransferMarket.Message(TransferResult.AlreadyRejected));
        else
            _dialog = TransferDialog.ForBuy(l, loan);
    }

    /// <summary>
    /// Linksklick auf einen Spieler des eigenen Kaders. [ORIGINAL] Datei 0x46DEF: Ruhestand angekündigt (Kaderplatz +0x18 Bit 0x80) → nur die
    /// Kurzmeldung. Datei 0x46E04: mit unaufgefordertem Angebot (+0x09 Bit 0x40) das Angebotsfenster. Sonst geht der Spieler ohne Rückfrage auf
    /// den Transfermarkt (Datei 0x46FD4–0x470DE) oder die Kurzmeldung nennt den Grund dagegen.
    /// </summary>
    private void ClickSquad(GameActions actions, Player p)
    {
        if (ShortMessageTexts.AnnouncedRetirement(p))
        {
            var text = ShortMessageTexts.PlayerRetires;
            _message.ShowShort(text.Line1, text.Line2);
        }
        else if (p.UnsolicitedOffer is not null && actions.Transfers.OpenUnsolicitedOffer(p) is { } offer)
            _dialog = TransferDialog.ForUnsolicited(offer);
        else if (Market.ListingOf(p) is { } listing)
            _dialog = TransferDialog.ForSale(listing);
        else if (actions.Transfers.Offer(p) is var result && result != TransferResult.Accepted)
            Say(TransferMarket.Message(result));
    }

    /// <summary>
    /// [ORIGINAL] Ende der Transferliste Datei 0x465F1 (Datei 0x47BB5): vor der Rückkehr Neuaufstellung 0x426BC (Stub
    /// 0x108:0x4D) mit der Einstellung „automatisch aufstellen“ (<see cref="Club.ApplyAutoLineup"/>).
    /// </summary>
    private void Leave(GameActions actions)
    {
        actions.Squads.ApplyAutoLineup();
        Host.Show(_back);
    }

    private void Confirm(GameActions actions, TransferDialog d)
    {
        _dialog = null;
        switch (d.Kind)
        {
            case TransferDialog.DialogKind.Buy or TransferDialog.DialogKind.Loan:
                var (listing, amount, loan) = (d.Listing!, d.Amount, d.Kind == TransferDialog.DialogKind.Loan);
                var (bid, purchase, subsidy, question) = actions.Transfers.Bid(listing, amount, loan);
                if (question is not null)
                    _dialog = TransferDialog.ForSeller(question); // [ORIGINAL] 0x47655: Frage an den verkaufenden Manager
                else if (bid == TransferResult.Unfair && listing.Seller is not null)
                    _dialog = TransferDialog.ForUnfair(listing);
                else
                    ShowBidResult(bid, purchase, subsidy);
                break;
            case TransferDialog.DialogKind.Seller:
                var (answer, sold, soldSubsidy) = actions.Transfers.AnswerSeller(d.Question!, accept: true);
                ShowBidResult(answer, sold, soldSubsidy);
                break;
            case TransferDialog.DialogKind.Unfair:
                SayRejected();
                break;
            case TransferDialog.DialogKind.Sale:
                break; // „Verkaufen“ bei einem Spieler auf dem Markt: bleibt auf dem Markt
            case TransferDialog.DialogKind.Bid:
                var accepted = actions.Transfers.AcceptBid(d.Bid!);
                if (accepted != TransferResult.Accepted)
                    Say(TransferMarket.Message(accepted)); // „Der Transfer findet nicht statt.“
                break;
            case TransferDialog.DialogKind.Talent:
                Say(TalentScout.Message(actions.Transfers.SearchTalent()));
                break;
            case TransferDialog.DialogKind.Offer:
                if (actions.Transfers.AcceptUnsolicitedOffer(d.Offer!) != TransferResult.Accepted)
                    Say(TransferMarket.Message(TransferResult.Impossible));
                break;
            case TransferDialog.DialogKind.Subsidy:
                AnswerSubsidy(actions, d.Subsidy!, accept: true);
                break;
        }
    }

    /// <summary>Ergebnis eines Gebots: Verhandlung beim Kauf, Abschluss der Leihe oder Meldung.</summary>
    private void ShowBidResult(TransferResult bid, TransferPurchase? purchase, SponsorSubsidyOffer? subsidy)
    {
        if (purchase is not null)
            OpenContract(purchase);
        else if (bid == TransferResult.Accepted)
            ShowAccepted(subsidy); // Leihe
        else
            Say(TransferMarket.Message(bid));
    }

    /// <summary>[ORIGINAL] Datei 0x4764E–0x47AAE: Nach „nicht erlaubt (unfair) !“ folgt „Ihr Angebot wurde abgelehnt.“, ohne Sperre (0x47AC6).</summary>
    private void SayRejected() => Say(TransferMarket.Message(TransferResult.Rejected));

    /// <summary>
    /// Abschluss eines Kaufs bzw. einer Leihe: zuerst die Frage nach dem Sponsorzuschuss, falls gewürfelt (Datei 0x47A34),
    /// dann die Meldung. [REMAKE] Die Meldung „Ihr Angebot wurde angenommen !“ zeigt das Remake zusätzlich: Der Text steht in em.exe (Datei
    /// 0x19CAB, Zeiger DGROUP 0xDCC), aber kein Befehl liest den Zeiger. Sie schließt deshalb auch mit Enter und Escape. Der Zuschuss lebt nur
    /// im Fenster (kein Spielstandsfeld).
    /// </summary>
    private void ShowAccepted(SponsorSubsidyOffer? subsidy)
    {
        if (subsidy is not null)
            _dialog = TransferDialog.ForSubsidy(subsidy);
        else
            SayAccepted();
    }

    private void SayAccepted() => _message.ShowOwn(TransferMarket.Message(TransferResult.Accepted));

    private void AnswerSubsidy(GameActions actions, SponsorSubsidyOffer subsidy, bool accept)
    {
        if (accept)
            actions.Transfers.AcceptSponsorSubsidy(subsidy);
        SayAccepted();
    }

    /// <summary>
    /// Verhandlungsfenster nach der Annahme. [ORIGINAL] Datei 0x4785D: Aufruf mit y = 0 (oben); der neue Kaderplatz ist frisch,
    /// Laufzeit und Gehalt sind die des Wechsels (<see cref="TransferPurchase"/>).
    /// </summary>
    private void OpenContract(TransferPurchase purchase)
    {
        _purchase = purchase;
        // Die Abfragen des Dialogs lesen Spielstand und Kauf bei jedem Aufruf neu (nur lesen, keine Aktion).
        _contract = new ContractDialog(purchase.Player, ContractDialog.Top, purchase.Fields, insurance: 0,
            () => Contracts.InsuranceOffer(Host.View.Game, _purchase!),
            (fields, years) => Contracts.EnterYears(Host.View.Game, _purchase!, fields, years),
            () => null);
    }

    private void UpdateContract(InputState input, GameActions actions)
    {
        var d = _contract!;
        var outcome = d.Update(input);
        if (outcome == ContractDialog.Outcome.None)
            return;
        var purchase = _purchase!;
        _contract = null;
        _purchase = null;
        if (outcome == ContractDialog.Outcome.Cancel)
        {
            actions.Transfers.Sign(purchase, null, insured: false); // Sperre wie nach einem abgelehnten Gebot
            Say([.. TransferMarket.NotTakingPlace]); // 0x47874 → 0x47A3E
            return;
        }
        var (result, subsidy) = actions.Transfers.Sign(purchase, d.Fields, d.Insured);
        if (result == NegotiationResult.Accepted)
        {
            ShowAccepted(subsidy);
            return;
        }
        Say(Contracts.Message(result ?? NegotiationResult.Unfair, purchase.Player));
        _messages.Enqueue([.. TransferMarket.NotTakingPlace]);
    }

    private void Cancel(GameActions actions, TransferDialog d)
    {
        _dialog = null;
        if (d.Kind == TransferDialog.DialogKind.Sale && d.Listing is { } listing)
            actions.Transfers.Withdraw(listing); // „Behalten“
        else if (d.Kind == TransferDialog.DialogKind.Bid)
            actions.Transfers.DeclineBid(d.Bid!);
        else if (d.Kind == TransferDialog.DialogKind.Subsidy)
            AnswerSubsidy(actions, d.Subsidy!, accept: false);
        else if (d.Kind == TransferDialog.DialogKind.Seller) // „Nein !“: abgelehnt und gesperrt (0x47AC8)
            Say(TransferMarket.Message(actions.Transfers.AnswerSeller(d.Question!, accept: false).Result));
        else if (d.Kind == TransferDialog.DialogKind.Unfair) // „Nein“ wirkt wie „Nie“
            SayRejected();
    }

    public override void Draw(Surface s, GameView view)
    {
        Reattach(view);
        var mini = Assets.Mini;
        var game = view.Game;
        var club = TeamUi.OwnClub(view);
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);

        // Eigener Kader
        Widgets.Frame(s, Assets, SquadWindow, FrameStyle.Orange);
        const byte h = TeamUi.HeaderColor;
        s.Text(mini, 7, HeaderY, "ART", h);
        s.Text(mini, 27, HeaderY, "NAME", h);
        s.Text(mini, 83, HeaderY, "SP", h);
        s.Text(mini, 97, HeaderY, "STÄRKEN", h);
        s.Text(mini, 134, HeaderY, "TO", h);
        s.Text(mini, 147, HeaderY, "E", h);
        s.HLine(7, 25, 146, TeamUi.LineColor); // [ORIGINAL] x 7–152 (`pixel_transfer`)
        s.HLine(7, 209, 146, TeamUi.LineColor);

        var rows = TeamUi.Rows(club);
        var hover = WindowOpen ? -1 : SquadRowAt(_mouseX, _mouseY, rows.Count); // siehe TeamUi.HoverRow
        for (var i = 0; i < rows.Count; i++)
        {
            var p = rows[i];
            var y = FirstRowY + i * RowPitch;
            var c = TeamUi.TransferRowColor(p);
            if (i == hover)
                TeamUi.HoverRow(s, PlayerListLayout.TransferList(rows.Count), i);
            // [ORIGINAL] Strich links neben einem Verletzten (Datei 0x41F5D–0x41F9E, nur Spaltenmaske 0x90C6).
            if (p.InjuredGames > 0)
                s.VLine(5, y, 5, TeamUi.PenaltyColor);
            s.Text(mini, 7, y, p.RoleShort, TeamUi.KindColor(p, c));
            s.Text(mini, 25, y, p.Name, c); // A380: Spieler auf der Transferliste stehen nicht im Kader (kein „*“)
            // [ORIGINAL] Rechte Kanten der Zahlenspalten vermessen an DOSBox `pixel_transfer`; „-“ der Torhüter steht 1 Pixel
            // links der Ziffernkante.
            s.TextRight(mini, 92, y, p.Games.ToString(), c);
            s.TextRight(mini, 106, y, p.Condition.ToString(), c);
            s.TextRight(mini, 118, y, p.Technique.ToString(), c);
            s.TextRight(mini, 130, y, p.Form.ToString(), c);
            if (p.Role == PlayerRole.Goalkeeper)
                s.TextRight(mini, 141, y, "-", c);
            else
                s.TextRight(mini, 142, y, p.Goals.ToString(), c);
            // [ORIGINAL] Spalte E = Belastung · 10 / 15, Farbe 0x10 über 130 wie in der Nationalaufstellung (Datei 0x42335–0x4236D;
            // A184).
            s.TextRight(mini, 154, y, TrainingRules.ExhaustionDisplay(p).ToString(),
                TrainingRules.ExhaustionWarning(p) ? Competitions.NationalLineupScreen.ExhaustionColor : c);
        }

        // Transferliste
        Widgets.Frame(s, Assets, ListWindow, FrameStyle.Orange);
        TeamUi.DialogTitle(s, Assets, 246, 19, "Transferliste"); // Pixelvergleich oberflaeche_1102: (−1 | +2)
        const byte lh = TeamUi.DimColor; // Video: Kopfzeile der Transferliste gedämpft
        s.Text(mini, ListLeft, ListHeaderY, "ART", lh);
        s.Text(mini, 201, ListHeaderY, "NAME", lh);
        s.Text(mini, 251, ListHeaderY, "STÄRKEN", lh);
        s.Text(mini, 292, ListHeaderY, "ALTER", lh);
        // [ORIGINAL] Datei 0x46693: Kopflinie getrennt von den Eintragslinien, Linie 0x0B7B5 mit (0xB4 | 0x24)–(0x139 | 0x24), Farbe
        // 0x1F, also x 180–313 (`file40_03`–`05`); nach Markierung von Eintrag 0 wie dessen Linien 180–314 (Datei 0x46AFE).
        if (_repaintedLines.Contains(36))
            EntryLine(s, 36, repainted: true);
        else
            s.HLine(ListLeft - 1, 36, ListRight - ListLeft + 2, SeparatorColor);

        var listings = game.Transfers.TransferMarket.Listings;
        var hoverEntry = HoveredEntry(listings);
        for (var i = 0; i < listings.Count; i++)
        {
            var l = listings[i];
            var p = l.Player;
            var y = FirstEntryY + EntryPitch * i;
            // [ORIGINAL] Datei 0x4606B–0x4610B: Der eigene Spieler mit offenem Gebot steht in Farbe 0; der Buchstabe der Art in 0x16 bei einem
            // Spieler eines Managers (Pool +0x1A ≠ 4), sonst in 0x10 beim Satz eines Landes.
            var hasBid = l.Seller == game.ActiveManager && game.Transfers.TransferMarket.Bids.Any(b => b.Listing == l);
            var c = hasBid ? Colors.Black : TeamUi.RoleColor(p.Role);
            var letter = l.Seller is not null ? (byte)0x16 : game.Transfers.TransferMarket.HasNationRecord(l) ? (byte)0x10 : c;
            s.Text(mini, ListLeft, y, p.RoleLetter.ToString(), letter);
            s.Text(mini, 189, y, p.Name, c);
            // Pixelvergleich oberflaeche_1102: rechtsbündige Spalten 3 Pixel weiter rechts
            s.TextRight(mini, 262, y, p.Condition.ToString(), c);
            s.TextRight(mini, 274, y, p.Technique.ToString(), c);
            s.TextRight(mini, 286, y, p.Form.ToString(), c);
            s.TextRight(mini, 313, y, p.Age + " J.", c);
            s.Text(mini, ListLeft, y + 6, GameState.FormatMoney(l.Price) + " (K)", TeamUi.DimColor);
            s.TextRight(mini, 315, y + 6, GameState.FormatMoney(l.LoanFee) + " (L)", TeamUi.DimColor);
            EntryLine(s, y + 12, _repaintedLines.Contains(y + 12));
        }
        for (var i = 0; i < listings.Count; i++)
            if (i == hoverEntry || _dialog?.Listing == listings[i])
                HoverEntry(s, FirstEntryY + EntryPitch * i);

        if ((WindowOpen ? _statusBehindWindow : StatusUnderMouse(club, rows, listings)) is { } status)
            CompetitionWidgets.Centered(s, mini, status.X1, status.X2, StatusBaseline, status.Text, status.Color, 0);
        DrawAccountBar(s, game);

        _dialog?.Draw(s, Assets);
        _contract?.Draw(s, Assets);
        _info.Draw(s, Assets);
        _message.Draw(s, Assets);
    }

    /// <summary>Zeile unter dem Kader mit Rändern und Farbe, Schatten 0.</summary>
    private readonly record struct StatusLine(string Text, int X1, int X2, byte Color)
    {
        /// <summary>[ORIGINAL] Herkunft: x 1 … 168, Farbe 7 (Datei 0x46CA9–0x46CC8), <c>file40_08</c>.</summary>
        public static StatusLine Origin(string text) => new(text, 1, 0xA8, Colors.White);

        /// <summary>[ORIGINAL] Hinweiszeile 0x41683: x 7 … 155, Farbe 1 (Datei 0x46A70, 0x46A7F, 0x41BD6–0x41BF2).</summary>
        public static StatusLine Hint(string text) => new(text, 7, 0x9B, 1);
    }

    private StatusLine? StatusUnderMouse(Club club, IReadOnlyList<Player> rows, IReadOnlyList<TransferListing> listings)
    {
        if (HoveredEntry(listings) is var entry and >= 0)
            return StatusLine.Origin(OriginText(Market, listings[entry]));
        if (SquadWindow.Contains(_mouseX, _mouseY))
        {
            // [ORIGINAL] Hinweiszeile 0x41683, Aufruf 0x46A83: Ursprung 7 | 29, Maske 0x90C6, Rand 155.
            var layout = PlayerListLayout.TransferList(rows.Count);
            var row = PlayerHintLine.Row(layout, _mouseY);
            var column = PlayerHintLine.Column(layout, _mouseX);
            if (row >= 0 && row < rows.Count && column >= 0)
                return PlayerHintLine.Text(rows[row], column, new PlayerHintInfo(club.IsDressed(rows[row]), LineOf(club, rows[row])),
                    showExhaustion: false) is { } hint ? StatusLine.Hint(hint) : null;
        }
        return null;
    }

    /// <summary>
    /// Statuszeile zur Herkunft eines Eintrags: „von EV LANDSHUT“ (`file40_06`) bzw. bei Nationalspielern des Pools „aus FRANKREICH“. [ORIGINAL] Datei
    /// 0x46BB2–0x46C70: „von “ (DGROUP 0xD70) oder „aus “ (0xD7C), danach der Verein; bietet ein Manager den Spieler an, steht dort sein
    /// Name in Großbuchstaben (0x4BD7E, „von JOERG“ `file40_05`).
    /// </summary>
    public static string OriginText(TransferMarket market, TransferListing listing) =>
        (market.IsNationalPlayer(listing) ? "aus " : "von ") + (listing.Seller?.Name.ToUpperInvariant() ?? listing.From.Name);

    /// <summary>Reihe (1–4), in der der Spieler aufgestellt ist, sonst 0 (Kaderplatz +0x15 &amp; 0x7F).</summary>
    private static int LineOf(Club club, Player p)
    {
        foreach (var slot in LineupSlot.All)
            if (club.Lineup[slot] == p)
                return slot.Block + 1;
        return 0;
    }

    /// <summary>Kontoleiste unten (ohne Schatten), siehe <see cref="DrawAccountBar"/>.</summary>
    public static readonly Rect AccountBar = new(0, 223, 318, 15);

    /// <summary>Schrift „Saldo:“ und Betrag in der Kontoleiste. [ORIGINAL] (6 | 9 | 18) = Index 240, `file40_04`.</summary>
    public const byte SaldoColor = 240;

    /// <summary>
    /// Leiste unten: Kontostand, Schulden, Anlagen, Saldo. [ORIGINAL] Werte nach Datei 0x463CC
    /// (<see cref="TransferModule.TransferAccount"/>, A381). [ORIGINAL] Beschriftung bei
    /// x = 3 + 65 · k, Grundlinie 0xE5 = 229 (Datei 0x46533–0x4657A; oberste Zeile y 225, `file40_03`/`file40_04`),
    /// Betrag Grundlinie 0xEC = 236 (Datei 0x465B3–0x465CA). [APPROX] Das Original zeichnet den Betrag bei derselben x wie die
    /// Beschriftung; im Bild `file40_04` beginnt er 1 (Kontostand, Saldo) bzw. 5 Pixel (Schulden, Anlagen) weiter rechts – die
    /// Einrückung kommt aus der Zahlformatierung (Datei 0x46582–0x465AB, nicht gelesen). Das Remake rückt wie bisher fest ein.
    /// </summary>
    private void DrawAccountBar(Surface s, GameState game)
    {
        var account = game.Transfers.TransferAccount(game.ActiveManager);
        // [ORIGINAL] Leiste wie ein Dialogfenster (0 | 223)–(317 | 237): Füllung 4, oben und links hell (Index 1), unten und rechts
        // dunkel (Index 29), Ecke rechts unten schwarz, Schatten Index 6 in x 318–319 und y 238–239. DOSBox-Sitzung 2, `file40_03`,
        // `file40_04`, `file35_1`; vorher eine Zeile tiefer und unten 6/29/6.
        // [APPROX] Die drei äußeren Schattenecken (319 | 225), (2 | 239), (319 | 239) zeigen in den Bildern wechselnde Farben
        // ((60 | 60 | 60) bzw. (16 | 25 | 29)), nicht die Füllfarbe der Dialoge; das Remake lässt dort den Hintergrund stehen.
        var bar = AccountBar;
        var corners = new[] { (bar.X + bar.W + 1, bar.Y + 2), (bar.X + 2, bar.Y + bar.H + 1), (bar.X + bar.W + 1, bar.Y + bar.H + 1) }
            .Select(c => (c.Item1, c.Item2, s.Pixels[c.Item2 * Surface.Width + c.Item1])).ToArray();
        TeamUi.DialogFrame(s, bar);
        foreach (var (x0, y0, c0) in corners)
            s.Set(x0, y0, c0);
        (string Label, long Value, int X)[] fields =
        [
            ("Kontostand:", account.Money, 3),
            ("Schulden:", account.Debts, 68),
            ("Anlagen:", account.Assets, 133),
            ("Saldo:", account.Balance, 198),
        ];
        foreach (var (label, value, x) in fields)
        {
            var saldo = x == 198; // Video: Saldo dunkel und ohne Einrückung
            if (saldo)
            {
                // [ORIGINAL] „Saldo:“ und Betrag (6 | 9 | 18) = Index 240, `file40_04` (vorher Index 29).
                s.Text(Assets.Mini, x, 225, label, SaldoColor);
                s.Text(Assets.Mini, x, 232, GameState.FormatMoney(value), SaldoColor);
            }
            else
            {
                TeamUi.Label(s, Assets, x, 225, label, Colors.White, TeamUi.DialogShadow);
                s.Text(Assets.Mini, x + 5, 232, GameState.FormatMoney(value), Colors.White);
            }
        }
        // [ORIGINAL] em.exe Datei 0x46704: Knopf „Talent“ nur bei Zähler 0 (keine laufende Suche).
        if (game.Finance(game.ActiveManager).TalentSearch is null)
            TeamUi.DialogButton(s, Assets, TalentButton.X, TalentButton.Y, "Talent");
    }

    /// <summary>
    /// Markierung des Eintrags unter der Maus: Die beiden Trennlinien über und unter dem Eintrag werden Index 16. [ORIGINAL]
    /// DOSBox-Sitzung 2, `file40_05` (Eintrag 6: Zeilen 132 und 148, x 180–314) und `file40_06` (Zeilen 164 und 180); Index 16
    /// (97 | 0 | 16), A382 widerlegte das frühere geschätzte Index 201.
    /// </summary>
    private static void HoverEntry(Surface s, int y)
    {
        s.HLine(ListLeft - 1, y - 4, ListRight - ListLeft + 3, HoverEntryColor);
        s.HLine(ListLeft - 1, y + 12, ListRight - ListLeft + 3, HoverEntryColor);
    }

    /// <summary>Farbe der Trennlinien um den markierten Eintrag der Transferliste (siehe <see cref="HoverEntry"/>).</summary>
    public const byte HoverEntryColor = 16;

    /// <summary>
    /// Normale Trennlinie: **eine** Zeile Index 31 (243 | 195 | 113), darunter Hintergrund 4. [ORIGINAL] DOSBox-Sitzung 2,
    /// `file40_04`: Zeilen 52 + 16 · k (A382; vorher 93 mit 198 darunter).
    /// </summary>
    public const byte SeparatorColor = 31;

    /// <summary>
    /// Trennlinie zeichnen. [ORIGINAL] Der Aufbau der Liste zieht sie von x 181 bis 313 (Datei 0x46386–0x463AB, Linie 0x0B7B5 mit
    /// (0xB5 | 16 · k + 0x34)–(0x139 | …), Farbe 0x1F); die Markierung (Datei 0x46B58–0x46BAF, Farbe 0x10) und ihr Zurücksetzen
    /// beim Verlassen des Eintrags (Datei 0x46AFE–0x46B55, Farbe 0x1F) ziehen sie von x 180 bis 314. Nach einer Markierung bleibt die
    /// Linie also zwei Pixel länger, bis die Liste neu aufgebaut wird (`file40_04`: 181–313; `file40_05`–`07`: einzelne Linien
    /// 180–314).
    /// </summary>
    private static void EntryLine(Surface s, int y, bool repainted)
    {
        if (repainted)
            s.HLine(ListLeft - 1, y, ListRight - ListLeft + 3, SeparatorColor);
        else
            s.HLine(ListLeft, y, ListRight - ListLeft + 1, SeparatorColor);
    }

    /// <summary>Eintrag der Transferliste unter der Maus, −1 ohne (auch bei offenem Fenster).</summary>
    private int HoveredEntry(IReadOnlyList<TransferListing> listings)
    {
        if (_dialog is not null || _info.Visible)
            return -1;
        return EntryAt(_mouseX, _mouseY, listings.Count);
    }

    /// <summary>
    /// Merkt die Trennlinien, die eine Markierung schon einmal überzeichnet hat (siehe <see cref="EntryLine"/>).
    /// [APPROX] Das Original baut die Liste nach Kauf, Leihe oder Angebot neu auf; das Remake vergisst die Linien, sobald sich die
    /// Einträge der Liste ändern.
    /// </summary>
    private void TrackHoverEntry()
    {
        var listings = Market.Listings;
        if (!listings.SequenceEqual(_drawnListings))
        {
            _drawnListings = [.. listings];
            _repaintedLines.Clear();
            _lastHoverEntry = -1;
        }
        var hover = HoveredEntry(listings);
        if (hover == _lastHoverEntry)
            return;
        foreach (var entry in new[] { _lastHoverEntry, hover })
            if (entry >= 0)
            {
                _repaintedLines.Add(FirstEntryY + EntryPitch * entry - 4);
                _repaintedLines.Add(FirstEntryY + EntryPitch * entry + 12);
            }
        _lastHoverEntry = hover;
    }

    private readonly HashSet<int> _repaintedLines = [];
    private TransferListing[] _drawnListings = [];
    private int _lastHoverEntry = -1;
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class TransferMenuEntries
{
    [MenuEntry("Transfer")]
    private static Screen Open(ScreenHost host, Screen back) => new TransferScreen(host, back);
}
